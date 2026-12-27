using System; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only: MysteryDoorLook.cs calls it through `mysteryMock`): looks for the mystery door as a real model in the 3D view, made in
    /// Blender (Tools/Blender/mystery_door_looks.py), drawn by Tools/Preview/doorlooks.py:
    ///   vault    a bank's door: a wheel on a round lock, three bolts each way, two leaves into the wall
    ///   chained  old planks in iron, chains to a great padlock (a chain more each tier)
    ///   blocks   a wall of cubes shifting in and out, a "?" standing out of them
    ///   keeper   a stone face, its eyes on you (as many open as its tier), the "?" burning in its mouth
    public partial class ArenaApp
    {
        internal static string doorLook;
        const int DoorThings = 61000000;
        Rgba dmInk, dmTier;
        int dmPips;
        float dmT, dmAge, dmGo, dmGlow;

        internal static bool DoorMock(ArenaApp app, MysteryDoor d, float t, float seed, float age) => app.DoorMockDraw(d, t, seed, age);

        /// On a room's floor? (World.AreaAt gives the nearest room to a spot outside them all.)
        internal static bool DmInside(Game g, V2 p) { foreach (var a in g.CurrentWorld.Areas) if (a.Contains(p)) return true; return false; }

        /// `a` to `b` of the opening, 0 to 1.
        float DmK(float a, float b) => dmAge < 0f ? 0f : Mathf.Clamp01((dmAge - a) / (b - a));
        static float DmIn(float k) => k * k * k;
        static float DmOut(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        bool DoorMockDraw(MysteryDoor d, float t, float seed, float age)
        {
            if (!pvProject || doorLook == null)
                return false;
            V2 c = d.Pos, across = d.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            if ((pvCam.x - c.X) * across.X + (pvCam.y - c.Y) * across.Y < 0f)
                across = across * -1f;  // (its front toward the camera)
            dmT = t + seed; dmAge = age; dmGo = age < 0f ? 0f : 1f - Mathf.Clamp01(age / 0.7f);
            dmInk = d.Saver != 0 ? MysterySaved : MysteryHolo; dmTier = MysteryTierInk(d.Tier); dmPips = MysteryPips(d.Tier);
            dmGlow = age < 0f ? 0.82f + 0.18f * Mathf.Sin(dmT * 2.6f) : 1f + 0.8f * Mathf.Sin(Mathf.PI * DmK(0f, 0.3f)) - DmK(0.35f, 0.7f);
            PvFloor();
            foreach (int s in new[] { 1, -1 })  // its light on the floor
                if (DmInside(game, c + across * (s * 60f)))  // (not on the dark outside)
                    FanGradient(c + across * (s * 14f), 165f, dmInk.WithAlpha(0.3f * dmGlow), dmInk.WithAlpha(0f), 20, (across * s).Angle - Mathf.PI / 2f, Mathf.PI);
            float sink = doorLook == "keeper" ? -84f * DmIn(DmK(0.16f, 0.68f)) : -84f * DmIn(DmK(0.46f, 0.7f));  // (the frame goes into the floor last)
            if (!MsThingBegin(DoorThings + ((int)c.X * 31 + (int)c.Y) % 100000, c, across.Angle, 1f, dmInk.Mix(Rgba.White, 0.15f).WithAlpha(0.7f), 78f, (int)(dmT * 60f) & 0xffff, doorLook == "keeper" ? 1f : 1f - DmK(0.6f, 0.7f), 0f, sink))
                return true;
            string model = doorLook == "vault" ? "DoorVault" : doorLook == "chained" ? "DoorChained" : doorLook == "blocks" ? "DoorBlocks" : "DoorKeeper";
            if (BmAb(model))
                switch (doorLook)
                {
                    case "vault": DmVault(); break;
                    case "chained": DmChained(); break;
                    case "blocks": DmBlocks(); break;
                    default: DmKeeper(d); break;
                }
            MsThingEnd();
            return true;
        }

        Rgba DmLight(float k) => dmInk.Mix(MysteryDark, Mathf.Clamp01(1f - k)).Mix(Rgba.White, Mathf.Clamp01(k - 1f) * 0.8f);

        static BmBone DmSide(int s, Vector3 at) => new BmBone { O = at, X = new Vector3(s, 0f, 0f), Y = new Vector3(0f, s, 0f), Z = Vector3.forward };

        /// The tier's lamps along `step` from `at` (a face's: looking along x; the lid's: up), on both sides of the door.
        void DmPipRow(Vector3 at, Vector3 step, Vector3 look, float size)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = at + step * j; p.y *= s;
                    var b = BmBone.Along(p, look, Mathf.Abs(look.z) > 0.5f ? Vector3.right : Vector3.forward);
                    BmHang("seat", b, 0.4f, size);
                    bool on = j < dmPips && dmGlow > 0.3f;
                    bmHot = on ? dmTier : new Rgba(0.16f, 0.13f, 0.2f);
                    BmHang("pip", b, 0.8f, size);
                    bmHot = default(Rgba);
                }
        }

        void DmTop(float z, float k = 1f, float x = 0f)  // the "?" on its lid, upright on the screen whichever way the wall runs
        {
            if (k < 0.02f)
                return;
            float fx = pvFwd.x * mDir.X + pvFwd.y * mDir.Y, fy = pvFwd.x * mSide.X + pvFwd.y * mSide.Y;
            var up = Mathf.Abs(fx) >= Mathf.Abs(fy) ? new Vector3(Mathf.Sign(fx), 0f, 0f) : new Vector3(0f, Mathf.Sign(fy), 0f);
            BmHang("topmark", BmBone.Along(new Vector3(x, 0f, z), Vector3.forward, up), 0.8f, 1.15f * k);
        }

        void DmVault()
        {
            BmHang("frame", BmBone.Root);
            float lit = 1f - DmK(0.34f, 0.44f);
            if (lit > 0.02f) { bmHot = DmLight(dmGlow * lit); BmHang("light", BmBone.Root); bmHot = default(Rgba); }
            float slide = 86f * DmIn(DmK(0.34f, 0.68f)), thin = 1f - 0.24f * DmK(0.3f, 0.4f), back = DmOut(DmK(0.1f, 0.26f)) * 27f, inn = 16f * DmIn(DmK(0.24f, 0.36f));
            float turn = 0.25f * Mathf.Sin(dmT * 0.7f) * (dmAge < 0f ? 1f : 0f) + 5.5f * DmOut(DmK(0f, 0.28f));
            for (int s = -1; s <= 1; s += 2)
            {
                var leaf = DmSide(s, new Vector3(0f, s * slide, 0f));
                BmHang("leaf", leaf, 0f, 1f, thin);
                if (slide < 50f)
                    foreach (int f in new[] { 1, -1 })
                        for (int i = 0; i < 3; i++)
                            AbPut("bolt", new Vector3(f * 11.6f * thin, s * (33f - back + slide), 18.5f + 14.8f * i), new Vector3(s, 0f, 0f), new Vector3(0f, s, 0f), Vector3.forward);
            }
            if (inn < 15.5f)
                foreach (int f in new[] { 1, -1 })
                {
                    var hub = DmSide(f, new Vector3(-f * inn, 0f, 33.4f));
                    BmHang("hub", hub);
                    bmHot = DmLight(dmGlow); BmHang("groove", hub); BmHang("lens", hub); bmHot = default(Rgba);
                    BmHang("mark", hub, 0.5f);
                    BmHang("wheel", hub.Turn(Vector3.zero, 0f, 0f, turn));
                }
            DmPipRow(new Vector3(22.3f, 91.5f, 20f), new Vector3(0f, 0f, 17f), Vector3.right, 1.1f);
            DmPipRow(new Vector3(0f, 40f, 74.0f), new Vector3(0f, 12.5f, 0f), Vector3.forward, 0.95f);
            DmTop(77f);
        }

        void DmChain(Vector3 a, Vector3 b, float sag, int seed, float gone)
        {
            float len = (b - a).magnitude * (1f + sag * 0.004f), pitch = 9.4f; int n = Mathf.Max(2, Mathf.RoundToInt(len / pitch));
            float fall = DmK(0.1f, 0.62f), sway = Mathf.Sin(dmT * 1.7f + seed) * 0.6f;
            System.Func<float, Vector3> P = u => Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, -(sag + sway) * 4f * u * (1f - u));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n; Vector3 p = P(u), dir = (P(u + 0.01f) - P(u - 0.01f)).normalized, q = Vector3.Cross(dir, Vector3.right).normalized;
                float spin = 0f;
                if (fall > 0f)
                {
                    float ft = Mathf.Max(0f, (dmAge - 0.1f) - 0.06f * MathX.Tau * Mathf.Abs(Mathf.Sin(i * 12.9f + seed)) * 0.25f);
                    p += new Vector3(60f * ft * (0.6f + Mathf.Abs(Mathf.Sin(i * 3.1f + seed))), Mathf.Sin(i * 5.3f + seed) * 40f * ft, 60f * ft - 620f * ft * ft);
                    p.z = Mathf.Max(1.6f, p.z); spin = p.z > 1.7f ? ft * 14f : 0f;
                }
                Vector3 up = i % 2 == 0 ? Vector3.right : q, side = Vector3.Cross(up, dir);
                float cs = Mathf.Cos(spin), sn = Mathf.Sin(spin); Vector3 d2 = dir * cs + up * sn, u2 = up * cs - dir * sn;
                AbPut("link", p, d2, side, u2, 0f, 0f, 0f, 1.06f * (1f - gone) + 0.001f, 0.6f);
            }
        }

        void DmChained()
        {
            BmHang("frame", BmBone.Root);
            float slide = 91f * DmIn(DmK(0.3f, 0.68f)), lit = 1f - DmK(0.3f, 0.42f);
            if (lit > 0.02f) { bmHot = DmLight(dmGlow * 1.1f * lit); BmHang("light", BmBone.Root); bmHot = default(Rgba); }
            for (int s = -1; s <= 1; s += 2)
                BmHang("leaf", DmSide(s, new Vector3(0f, s * slide, 0f)));
            float shake = dmAge >= 0f && dmAge < 0.12f ? Mathf.Sin(dmAge * 160f) * 1.6f : 0f, ft = Mathf.Max(0f, dmAge - 0.12f);
            float lz = Mathf.Max(8f, 31f + 70f * ft - 560f * ft * ft);
            var hang = new List<KeyValuePair<float, float>>();  // each chain's eyes: how high on the post, and where on the lock
            if (dmPips != 1) { hang.Add(new KeyValuePair<float, float>(60f, 8f)); hang.Add(new KeyValuePair<float, float>(11f, -9f)); }
            if (dmPips != 2) hang.Add(new KeyValuePair<float, float>(35f, 0f));
            foreach (int f in new[] { 1, -1 })
            {
                // (the far side's are gone before the leaves part: they'd lie on the dark outside)
                float gone = f * (pvFwd.x * mDir.X + pvFwd.y * mDir.Y) > 0.3f ? DmK(0.18f, 0.32f) : DmIn(DmK(0.5f, 0.69f));
                if (gone >= 1f)
                    continue;
                foreach (var h in hang)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var eye = new Vector3(f * 19.4f, s * 97.4f, h.Key);
                        BmHang("eye", DmSide(f, eye));
                        DmChain(eye + new Vector3(f * 5.4f, -s * 4f, 0f), new Vector3(f * 21f, s * 14f, 33f + h.Value), h.Value > 0f ? 5f : h.Value < 0f ? 1f : 3f, (int)h.Key + s * 7 + f * 3, gone);
                    }
                float size = 1.12f * (1f - gone) + 0.001f;
                var lk = DmSide(f, new Vector3(f * (22.5f + 60f * ft), shake, lz)).Turn(Vector3.zero, -2.2f * DmOut(DmK(0.14f, 0.45f)), 0f, 0.05f * Mathf.Sin(dmT * 1.3f) + 1.1f * DmK(0.14f, 0.5f));
                BmHang("lock", lk, 0.5f, size);
                BmHang("shackle", lk.Turn(new Vector3(0f, -10.6f, 13f), 0f, 0.9f * DmOut(DmK(0.05f, 0.14f)), 0f, new Vector3(0f, 0f, 8f * DmOut(DmK(0.03f, 0.1f)))), 0.4f, size);
                bmHot = DmLight(dmGlow * 0.75f); BmHang("lens", lk, 0.6f, size); bmHot = default(Rgba);
                BmHang("mark", lk, 0.9f, size);
            }
            DmPipRow(new Vector3(17.6f, 27.5f, 70.4f), new Vector3(0f, 13f, 0f), Vector3.right, 0.86f);
            DmPipRow(new Vector3(0f, 30f, 76.2f), new Vector3(0f, 14f, 0f), Vector3.forward, 1.05f);
            DmTop(78.8f);
        }

        // the "?" in blocks, from the top row down; and where the tier's stand
        static readonly string[] DmQ = { ".###.", "##.##", "...##", "..##.", ".....", "..##." };

        void DmBlocks()
        {
            BmHang("frame", BmBone.Root);
            float lit = 1f - DmK(0.18f, 0.36f);
            if (lit > 0.02f) { bmHot = DmLight(dmGlow * 0.8f * lit); BmHang("light", BmBone.Root); bmHot = default(Rgba); }
            const float w = 11.75f, h = 11.6f;
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 16; i++)
                {
                    float y = (i - 7.5f) * w, z = 2.4f + (j + 0.5f) * h, r = Hash01(i * 3.7f + 1f, j * 9.1f + 2f), far = Mathf.Sqrt(y * y + (z - 36f) * (z - 36f)) / 100f;
                    float k = DmIn(DmK(0.06f + 0.36f * far, 0.3f + 0.36f * far));
                    if (k >= 0.75f)
                        continue;  // (too small to be anything but its outline)
                    int qi = i - 5, row = 5 - j;
                    bool q = qi >= 0 && qi < 5 && DmQ[row][qi] == '#';  // (read from the camera's side)
                    bool gem = (i == 2 || i == 13) && j >= 1 && j <= 3, on = gem && j - 1 < dmPips;
                    bool by = qi >= -1 && qi <= 5; float shift = q ? 7.5f + 0.8f * Mathf.Sin(dmT * 2.2f + i) : gem ? 3f : 4.2f * Mathf.Sin(dmT * (0.35f + 0.4f * r) + r * 40f) * (r > 0.35f ? 1f : 0.35f) * (by ? 0.4f : 1f) - (by ? 2.6f : 1.2f);
                    shift += 26f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.2f));
                    var b = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 1.6f * k); b.O = new Vector3(shift, y, z);
                    if (q) bmHot = DmLight(dmGlow * 1.05f); else if (gem) bmHot = on ? dmTier : new Rgba(0.13f, 0.1f, 0.17f); else bmHot = default(Rgba);
                    BmHang(q ? "lit" : gem ? "gem" : "cube" + (int)(r * 2.99f), b, 0f, 1f - k);
                    bmHot = default(Rgba);
                }
            if (dmAge < 0f)
            {
                DmTop(72.4f, 1f, 5f);
                DmPipRow(new Vector3(0f, 41f, 72.2f), new Vector3(0f, 14.5f, 0f), Vector3.forward, 0.95f);
            }
        }

        void DmKeeper(MysteryDoor d)
        {
            bmHot = dmInk.Mix(MysteryDark, 0.62f - 0.25f * dmGlow); BmHang("throat", BmBone.Root); bmHot = default(Rgba);
            BmHang("face", BmBone.Root); BmHang("crown", BmBone.Root);
            bmHot = DmLight(0.35f + 0.55f * dmGlow); BmHang("veins", BmBone.Root); bmHot = default(Rgba);
            BmHang("jaw", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, new Vector3(0f, 0f, -9.5f * DmOut(DmK(0f, 0.14f)) + 0.5f * Mathf.Sin(dmT * 1.1f))));
            V2 look = V2.Zero; float near = 1e9f;  // the nearest player, in its frame
            foreach (var p in game.Players.Values)
                if (p.Disp.DistanceTo(d.Pos) < near) { near = p.Disp.DistanceTo(d.Pos); V2 o = p.Disp - d.Pos; look = new V2(o.X * mDir.X + o.Y * mDir.Y, o.X * mSide.X + o.Y * mSide.Y); }
            Vector3[] eyes = { new Vector3(23.6f, 0f, 60.5f), new Vector3(15.4f, -59f, 43f), new Vector3(15.4f, 59f, 43f) }; float[] size = { 0.8f, 1.28f, 1.28f };
            foreach (int f in new[] { 1, -1 })
            {
                for (int i = 0; i < 3; i++)
                {
                    bool open = dmPips == 3 || (i == 0 ? dmPips == 1 : dmPips == 2);
                    var b = DmSide(f, new Vector3(f * eyes[i].x, f * eyes[i].y, eyes[i].z));
                    if (!open) { BmHang("lid", b, 0.4f, size[i]); continue; }
                    float blink = Mathf.Repeat(dmT * 0.21f, 1f), shut = dmAge < 0f && blink < 0.035f ? Mathf.Sin(blink / 0.035f * Mathf.PI) : 0f, wide = 1f + 0.25f * DmOut(DmK(0f, 0.12f));
                    b.Z = b.Z * ((1f - 0.92f * shut) * wide);
                    bmHot = dmTier.Mix(Rgba.White, 0.12f + 0.5f * DmK(0f, 0.12f)); BmHang("eyeball", b, 0.6f, size[i]); bmHot = default(Rgba);
                    float side = Mathf.Clamp(Mathf.Atan2(look.Y - f * eyes[i].y, Mathf.Max(30f, look.X * f)), -1.1f, 1.1f);
                    b.O += b.Y * (side * f * 6.2f * size[i]);
                    BmHang("pupil", b, 0.9f, size[i]);
                }
                BmHang("mark", DmSide(f, new Vector3(0f, 0f, 24.5f)), 0.6f, 1f + 0.05f * Mathf.Sin(dmT * 2.4f));
            }
            DmTop(78.5f);
            DmPipRow(new Vector3(0f, 32f, 79f), new Vector3(0f, 21f, 0f), Vector3.forward, 1.0f);
        }
    }
}

// The mystery door's looks in one run (GPU=1 VIEW=3d ...; doorlooks.py sets the rest and draws them):
//   DOORSHOTS=<look>:<tier 1-3>:<saved 0|1>:<age, -1 sealed>:<camera deg>:<zoom>:<you: along>:<you: out>:<camera out>[:<clock>][,...]   a frame each, x-0000.gpu, ...
//   DOORCLIP=<look>:<tier>:<fps>[:<zoom>]   sealed, you walking up, then it opening for real (Game.OpenMysteryDoor, mid-wave: in the break its doorway stays walled) and the reveal
//   DOORN=<n> which door (default 1); `now`: today's.
static partial class Shot {
  static bool DoorClip(string name, Action frame) {
    string shots = Environment.GetEnvironmentVariable("DOORSHOTS"), clip = Environment.GetEnvironmentVariable("DOORCLIP"); if (shots == null && clip == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var g = host.Game; Func<string, float> F1 = s => float.Parse(s, ci);
    int which = int.Parse(Environment.GetEnvironmentVariable("DOORN") ?? "1") - 1; var door = g.MysteryDoors[Math.Min(which, g.MysteryDoors.Count - 1)];
    for (int i = g.MysteryDoors.Count - 1; i >= 0; i--) if (g.MysteryDoors[i].X != door.X || g.MysteryDoors[i].Y != door.Y) g.MysteryDoors.RemoveAt(i);
    Action<string, object> put = (f, v) => typeof(ArenaApp).GetField(f, f2 | BindingFlags.Static).SetValue(app, v);
    V2 into = door.Vertical ? new V2(1f, 0f) : new V2(0f, 1f); if (!ArenaApp.DmInside(g, door.Pos + into * 60f)) into = into * -1f; V2 along = new V2(-into.Y, into.X);
    if (along.X < 0f || along.Y < 0f) along = along * -1f;
    Player me0 = null; foreach (var p in g.Players.Values) { if (p.Id == g.MyId) me0 = p; else p.Pos = p.Disp = new V2(-9000f, -9000f); }
    Input.mousePosition = new Vector3(640f, 200f, 0f);
    Action<string> look = l => { ArenaApp.doorLook = l == "now" ? null : l; ArenaApp.mysteryMock = l == "now" ? null : (Func<ArenaApp, MysteryDoor, float, float, float, bool>)ArenaApp.DoorMock; };
    Action<float, float, float, float, float> cam = (deg, zoom, a, o, co) => {
      if (deg < 1000f) { put("camRot", (int)Mathf.Round(deg / 90f) & 3); put("camAng", deg * 0.017453292f); }
      put("holdT", 0f); put("camFollow", true); put("camZoom", zoom); put("camFocus", door.Pos + into * co); put("tdLean", V2.Zero); put("cursorWantPointer", true);
      me0.InvulnT = 0f; me0.Pos = me0.Disp = door.Pos + along * a + into * o; me0.Aim = (door.Pos - me0.Pos).Angle;
    };
    Action<float> tick = dt => { Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; g.AnimT += dt; g.State = clip != null ? MatchState.Fighting : MatchState.Intermission; g.StateTimer = 20f; };
    Action<Action> unseen = f => { Graphics.Card = (m, a, b, d) => { }; f(); Graphics.Card = null; GL.Tris.Clear(); GUI.Log.Clear(); };
    for (int i = 0; i < 60; i++) { tick(1f / 30f); if (i % 4 == 0) { cam(0f, 1.7f, 70f, 95f, 25f); unseen(frame); } }  // (the room's light settles)
    int n = 0; var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    if (shots != null)
      foreach (var s in shots.Split(',')) {
        var q = s.Split(':'); look(q[0]); var d = door; d.Tier = (MysteryTier)(int.Parse(q[1]) - 1); d.Saver = q[2] == "1" ? g.MyId : 0; float age = F1(q[3]);
        g.MysteryDoors.Clear(); g.MysteryOpened.Clear(); if (age < 0f) g.MysteryDoors.Add(d);
        if (q.Length > 9) g.AnimT = F1(q[9]);
        for (int i = 0; i < 4; i++) { tick(1f / 30f); cam(F1(q[4]), F1(q[5]), F1(q[6]), F1(q[7]), F1(q[8])); if (age >= 0f) { g.MysteryOpened.Clear(); g.MysteryOpened.Add(new MysteryReveal { Door = d, At = g.AnimT - age }); } if (i < 3) unseen(frame); }
        GpuRecord(name + "-" + (n++).ToString("0000"), true, frame); GL.Tris.Clear(); GUI.Log.Clear();
      }
    else {
      var q = clip.Split(':'); look(q[0]); int fps = int.Parse(q[2]); float dt = 1f / fps, zoom = q.Length > 3 ? F1(q[3]) : 1.7f; var d = door; d.Tier = (MysteryTier)(int.Parse(q[1]) - 1); d.Saver = 0; g.MysteryDoors[0] = d; bool open = false;
      for (float t = -4 * dt; t < 4.4f; t += dt) {
        tick(dt); float at = Mathf.Max(0f, t);
        if (at >= 2f && !open) { open = true; me0.Pos = me0.Disp = d.Pos; me0.Vectors = 999; typeof(Game).GetMethod("OpenMysteryDoor", f2).Invoke(g, new object[] { me0, 0, false }); }
        float k = Mathf.Clamp01(at / 1.5f); k = k * k * (3f - 2f * k); cam(0f, zoom, 190f - 100f * k, 190f - 85f * k, 40f);
        while (System.IO.Directory.GetFiles(".", name + "-*.gpu").Length > 10) System.Threading.Thread.Sleep(10);
        if (t < 0f) unseen(frame); else GpuRecord(name + "-" + (n++).ToString("0000"), true, frame);
        GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
