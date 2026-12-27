using System; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only: MysteryDoorLook.cs calls it through `mysteryMock`): the looks for the mystery door that weren't picked, beside the one in
    /// the game (`now`: Views/Models/MysteryVault.cs, whose parts they use), drawn by Tools/Preview/doorlooks.py. Solid (Tools/Blender/mystery_door_looks.py):
    ///   vault    the game's, in steel
    ///   chained  old planks in iron, chains to a great padlock (a chain more each tier)
    ///   blocks   a wall of cubes shifting in and out, a "?" standing out of them
    ///   keeper   a stone face, its eyes on you (as many open as its tier), the "?" burning in its mouth
    /// and in light, as the game's (Tools/Blender/mystery_door_holo.py):
    ///   signal   the arena's own wall not coming through: rows that slide and tear, a "?" of scan lines across them
    ///   hblocks, hkeeper   those two in light
    public partial class ArenaApp
    {
        internal static string doorLook;
        bool dmHolo;

        internal static bool DoorMock(ArenaApp app, MysteryDoor d, float t, float seed, float age) => app.DoorMockDraw(d, t, seed, age);

        bool DoorMockDraw(MysteryDoor d, float t, float seed, float age)
        {
            if (!pvProject || doorLook == null)
                return false;
            dmHolo = doorLook[0] == 'h' || doorLook == "signal"; string look = doorLook == "signal" ? doorLook : doorLook.Substring(dmHolo ? 1 : 0);
            V2 c = d.Pos, across = MvBegin(d, t, seed, age);
            MvFloorLight(c, across);
            float sink = look == "keeper" ? -84f * MvIn(MvK(0.16f, 0.68f)) : -84f * MvIn(MvK(0.46f, 0.7f));  // (the frame goes into the floor last)
            if (MvThing(c, across, sink, look == "keeper" ? 1f : 1f - MvK(0.6f, 0.7f)))
            {
                if (BmAb(look == "signal" ? "DoorSignal" : (dmHolo ? "DoorHolo" : "Door") + char.ToUpper(look[0]) + look.Substring(1)))
                    switch (look)
                    {
                        case "signal": DmSignal(c); break;
                        case "vault": MvVault(); break;
                        case "chained": DmChained(); break;
                        case "blocks": DmBlocks(); break;
                        default: DmKeeper(d); break;
                    }
                MsThingEnd();
            }
            if (dmHolo)
                MvStatic(c, across, look == "signal" ? 16.5f : look == "blocks" ? 15f : 21f);
            return true;
        }

        void DmHang(string group, BmBone b, float bias = 0f, float scale = 1f, float sx = 1f)
        {
            if (dmHolo) MvHang(group, b, bias, scale, sx); else BmHang(group, b, bias, scale, sx);
        }

        static readonly Rgba DmCyan = new Rgba(0.373f, 0.941f, 1f), DmPink = new Rgba(1f, 0.22f, 0.72f);

        /// How far a row at this height is torn sideways now (0: it isn't), as the arena's walls tear.
        float DmTear(V2 c, int row)
        {
            float d = ArBeat(c.X + row * 190f, c.Y, 1.5f, 121, out float u), jump = ArBeat(row * 7f, c.X, 11f, 81, out _);
            float open = mvAge < 0f ? 0f : MvK(0f, 0.08f);  // (all of them, as it opens)
            if (FxCalm) return 0f;
            if (open > 0f) return (jump - 0.5f) * 44f * open;
            return d < 0.17f && u < 0.45f ? (jump - 0.5f) * 34f : 0f;
        }

        /// The arena's own wall, not coming through.
        void DmSignal(V2 c)
        {
            DmHang("frame", BmBone.Root);
            const float z0 = 2.2f, pitch = 8.45f;
            for (int r = 0; r <= 8; r++)
            {
                float from = 0.13f + 0.045f * Mathf.Abs(r - 3.5f), k = MvIn(MvK(from, from + 0.3f)), tear = r == 8 ? 0f : DmTear(c, r), z = r == 8 ? 0f : z0 + (r + 0.5f) * pitch, push = tear != 0f ? 2.4f : 0f;
                if (k < 0.98f)
                    for (int s = -1; s <= 1; s += 2)  // each half, from the seam to its post: drawn in to the post as it opens
                    {
                        float wide = (94f - s * tear) / 94f * (1f - k);
                        var b = new BmBone { O = new Vector3(push, s * 94f * (1f - wide), z), X = new Vector3(s, 0f, 0f), Y = new Vector3(0f, s * wide, 0f), Z = Vector3.forward };
                        DmHang(r == 8 ? "cap" : r % 2 == 0 ? "rowa" : "rowb", b);
                    }
                if (r == 8 || !bmM.Has("q" + r))
                    continue;
                float there = 1f - MvK(0.10f + 0.02f * Mathf.Abs(r - 3.5f), 0.2f + 0.03f * Mathf.Abs(r - 3.5f));
                if (there < 0.03f)
                    continue;
                var at = BmBone.Root; at.O = new Vector3(0f, tear, z); at.Y = new Vector3(0f, 1f + 2.2f * (1f - there), 0f);
                float ghost = tear != 0f ? tear * 0.5f : 1.7f;  // its two colours apart
                at.O.y = tear + ghost; bmHot = DmCyan.Mix(MysteryDark, 0.35f); at.X = Vector3.right * 0.985f; BmHang("q" + r, at, 0.2f);
                at.O.y = tear - ghost; bmHot = DmPink.Mix(MysteryDark, 0.35f); at.X = Vector3.right * 0.992f; BmHang("q" + r, at, 0.4f);
                at.O.y = tear; bmHot = MvLight(1.75f * there * Mathf.Clamp01(mvGlow)); at.X = Vector3.right; BmHang("q" + r, at, 0.8f);
                bmHot = default(Rgba);
            }
            if (mvAge < 0f)
            {
                MvLamps(new Vector3(15.4f, 50f, 36f), new Vector3(0f, 13.5f, 0f), Vector3.right, 1.05f);
                MvLamps(new Vector3(0f, 41f, 74.2f), new Vector3(0f, 14.5f, 0f), Vector3.forward, 0.95f);
                MvLidMark(74.6f);
            }
        }

        void DmChain(Vector3 a, Vector3 b, float sag, int seed, float gone)
        {
            float len = (b - a).magnitude * (1f + sag * 0.004f), pitch = 9.4f; int n = Mathf.Max(2, Mathf.RoundToInt(len / pitch));
            float fall = MvK(0.1f, 0.62f), sway = Mathf.Sin(mvT * 1.7f + seed) * 0.6f;
            System.Func<float, Vector3> P = u => Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, -(sag + sway) * 4f * u * (1f - u));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n; Vector3 p = P(u), dir = (P(u + 0.01f) - P(u - 0.01f)).normalized, q = Vector3.Cross(dir, Vector3.right).normalized;
                float spin = 0f;
                if (fall > 0f)
                {
                    float ft = Mathf.Max(0f, (mvAge - 0.1f) - 0.06f * MathX.Tau * Mathf.Abs(Mathf.Sin(i * 12.9f + seed)) * 0.25f);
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
            DmHang("frame", BmBone.Root);
            float slide = 91f * MvIn(MvK(0.3f, 0.68f)), lit = 1f - MvK(0.3f, 0.42f);
            if (lit > 0.02f) { bmHot = MvLight(mvGlow * 1.1f * lit); DmHang("light", BmBone.Root); bmHot = default(Rgba); }
            for (int s = -1; s <= 1; s += 2)
                DmHang("leaf", MvSide(s, new Vector3(0f, s * slide, 0f)));
            float shake = mvAge >= 0f && mvAge < 0.12f ? Mathf.Sin(mvAge * 160f) * 1.6f : 0f, ft = Mathf.Max(0f, mvAge - 0.12f);
            float lz = Mathf.Max(8f, 31f + 70f * ft - 560f * ft * ft);
            var hang = new List<KeyValuePair<float, float>>();  // each chain's eyes: how high on the post, and where on the lock
            if (mvPips != 1) { hang.Add(new KeyValuePair<float, float>(60f, 8f)); hang.Add(new KeyValuePair<float, float>(11f, -9f)); }
            if (mvPips != 2) hang.Add(new KeyValuePair<float, float>(35f, 0f));
            foreach (int f in new[] { 1, -1 })
            {
                // (the far side's are gone before the leaves part: they'd lie on the dark outside)
                float gone = f * (pvFwd.x * mDir.X + pvFwd.y * mDir.Y) > 0.3f ? MvK(0.18f, 0.32f) : MvIn(MvK(0.5f, 0.69f));
                if (gone >= 1f)
                    continue;
                foreach (var h in hang)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var eye = new Vector3(f * 19.4f, s * 97.4f, h.Key);
                        DmHang("eye", MvSide(f, eye));
                        DmChain(eye + new Vector3(f * 5.4f, -s * 4f, 0f), new Vector3(f * 21f, s * 14f, 33f + h.Value), h.Value > 0f ? 5f : h.Value < 0f ? 1f : 3f, (int)h.Key + s * 7 + f * 3, gone);
                    }
                float size = 1.12f * (1f - gone) + 0.001f;
                var lk = MvSide(f, new Vector3(f * (22.5f + 60f * ft), shake, lz)).Turn(Vector3.zero, -2.2f * MvOut(MvK(0.14f, 0.45f)), 0f, 0.05f * Mathf.Sin(mvT * 1.3f) + 1.1f * MvK(0.14f, 0.5f));
                DmHang("lock", lk, 0.5f, size);
                DmHang("shackle", lk.Turn(new Vector3(0f, -10.6f, 13f), 0f, 0.9f * MvOut(MvK(0.05f, 0.14f)), 0f, new Vector3(0f, 0f, 8f * MvOut(MvK(0.03f, 0.1f)))), 0.4f, size);
                bmHot = MvLight(mvGlow * 0.75f); DmHang("lens", lk, 0.6f, size); bmHot = default(Rgba);
                DmHang("mark", lk, 0.9f, size);
            }
            MvLamps(new Vector3(17.6f, 27.5f, 70.4f), new Vector3(0f, 13f, 0f), Vector3.right, 0.86f);
            MvLamps(new Vector3(0f, 30f, 76.2f), new Vector3(0f, 14f, 0f), Vector3.forward, 1.05f);
            MvLidMark(78.8f);
        }

        // the "?" in blocks, from the top row down; and where the tier's stand
        static readonly string[] DmQ = { ".###.", "##.##", "...##", "..##.", ".....", "..##." };

        void DmBlocks()
        {
            DmHang("frame", BmBone.Root);
            float lit = dmHolo ? 0.35f * (1f - MvK(0.04f, 0.16f)) : 1f - MvK(0.18f, 0.36f);
            if (lit > 0.02f) { bmHot = dmHolo ? mvInk.Mix(MysteryDark, 1f - lit) : MvLight(mvGlow * 0.8f * lit); DmHang("light", BmBone.Root); bmHot = default(Rgba); }
            const float w = 11.75f, h = 11.6f;
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 16; i++)
                {
                    float y = (i - 7.5f) * w, z = 2.4f + (j + 0.5f) * h, r = Hash01(i * 3.7f + 1f, j * 9.1f + 2f), far = Mathf.Sqrt(y * y + (z - 36f) * (z - 36f)) / 100f;
                    float k = MvIn(MvK(0.06f + 0.36f * far, 0.3f + 0.36f * far));
                    if (dmHolo && mvAge >= 0f)  // (made of light, they blink out)
                    {
                        float off = 0.08f + 0.34f * far + 0.14f * r;
                        if (mvAge > off || mvAge > off - 0.09f && Mathf.Repeat(mvAge * 26f + r * 5f, 1f) < 0.5f)
                            continue;
                        k = 0f;
                    }
                    if (k >= 0.75f)
                        continue;  // (too small to be anything but its outline)
                    int qi = i - 5, row = 5 - j;
                    bool q = qi >= 0 && qi < 5 && DmQ[row][qi] == '#';  // (read from the camera's side)
                    bool gem = (i == 2 || i == 13) && j >= 1 && j <= 3, on = gem && j - 1 < mvPips;
                    bool by = qi >= -1 && qi <= 5; float shift = q ? 7.5f + 0.8f * Mathf.Sin(mvT * 2.2f + i) : gem ? 3f : 4.2f * Mathf.Sin(mvT * (0.35f + 0.4f * r) + r * 40f) * (r > 0.35f ? 1f : 0.35f) * (by ? 0.4f : 1f) - (by ? 2.6f : 1.2f);
                    shift += 26f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.2f));
                    var b = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 1.6f * k); b.O = new Vector3(shift, y, z);
                    if (q) bmHot = MvLight(mvGlow * 1.05f); else if (gem) bmHot = on ? mvTier : new Rgba(0.13f, 0.1f, 0.17f); else bmHot = default(Rgba);
                    DmHang(q ? "lit" : gem ? "gem" : "cube" + (int)(r * 2.99f), b, 0f, 1f - k);
                    bmHot = default(Rgba);
                }
            if (mvAge < 0f)
            {
                MvLidMark(72.4f, 1f, 5f);
                MvLamps(new Vector3(0f, 41f, 72.2f), new Vector3(0f, 14.5f, 0f), Vector3.forward, 0.95f);
            }
        }

        void DmKeeper(MysteryDoor d)
        {
            bmHot = mvInk.Mix(MysteryDark, 0.62f - 0.25f * mvGlow); DmHang("throat", BmBone.Root); bmHot = default(Rgba);
            DmHang("face", BmBone.Root); DmHang("crown", BmBone.Root);
            bmHot = MvLight(0.35f + 0.55f * mvGlow); DmHang("veins", BmBone.Root); bmHot = default(Rgba);
            DmHang("jaw", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, new Vector3(0f, 0f, -9.5f * MvOut(MvK(0f, 0.14f)) + 0.5f * Mathf.Sin(mvT * 1.1f))));
            V2 look = V2.Zero; float near = 1e9f;  // the nearest player, in its frame
            foreach (var p in game.Players.Values)
                if (p.Disp.DistanceTo(d.Pos) < near) { near = p.Disp.DistanceTo(d.Pos); V2 o = p.Disp - d.Pos; look = new V2(o.X * mDir.X + o.Y * mDir.Y, o.X * mSide.X + o.Y * mSide.Y); }
            Vector3[] eyes = { new Vector3(23.6f, 0f, 60.5f), new Vector3(15.4f, -59f, 43f), new Vector3(15.4f, 59f, 43f) }; float[] size = { 0.8f, 1.28f, 1.28f };
            foreach (int f in new[] { 1, -1 })
            {
                for (int i = 0; i < 3; i++)
                {
                    bool open = mvPips == 3 || (i == 0 ? mvPips == 1 : mvPips == 2);
                    var b = MvSide(f, new Vector3(f * eyes[i].x, f * eyes[i].y, eyes[i].z));
                    if (!open) { DmHang("lid", b, 0.4f, size[i]); continue; }
                    float blink = Mathf.Repeat(mvT * 0.21f, 1f), shut = mvAge < 0f && blink < 0.035f ? Mathf.Sin(blink / 0.035f * Mathf.PI) : 0f, wide = 1f + 0.25f * MvOut(MvK(0f, 0.12f));
                    b.Z = b.Z * ((1f - 0.92f * shut) * wide);
                    bmHot = mvTier.Mix(Rgba.White, 0.12f + 0.5f * MvK(0f, 0.12f)); DmHang("eyeball", b, 0.6f, size[i]); bmHot = default(Rgba);
                    float side = Mathf.Clamp(Mathf.Atan2(look.Y - f * eyes[i].y, Mathf.Max(30f, look.X * f)), -1.1f, 1.1f);
                    b.O += b.Y * (side * f * 6.2f * size[i]);
                    DmHang("pupil", b, 0.9f, size[i]);
                }
                DmHang("mark", MvSide(f, new Vector3(0f, 0f, 24.5f)), 0.6f, 1f + 0.05f * Mathf.Sin(mvT * 2.4f));
            }
            MvLidMark(78.5f);
            MvLamps(new Vector3(0f, 32f, 79f), new Vector3(0f, 21f, 0f), Vector3.forward, 1.0f);
        }
    }
}

// The mystery door's looks in one run (GPU=1 VIEW=3d ...; doorlooks.py sets the rest and draws them):
//   DOORSHOTS=<look>:<tier 1-3>:<saved 0|1>:<age, -1 sealed>:<camera deg>:<zoom>:<you: along>:<you: out>:<camera out>[:<clock>][,...]   a frame each, x-0000.gpu, ...
//   DOORCLIP=<look>:<tier>:<fps>[:<zoom>]   sealed, you walking up, then it opening for real (Game.OpenMysteryDoor, mid-wave: in the break its doorway stays walled) and the reveal
//   DOORN=<n> which door (default 1); `now`: the game's. REDUCED=1: Reduced effects. DOORHOLO=1: the arena still the hologram a run begins in (ArenaGlitch.cs).
static partial class Shot {
  static bool InsideMap(Game g, V2 p) { foreach (var a in g.CurrentWorld.Areas) if (a.Contains(p)) return true; return false; }
  static bool DoorClip(string name, Action frame) {
    string shots = Environment.GetEnvironmentVariable("DOORSHOTS"), clip = Environment.GetEnvironmentVariable("DOORCLIP"); if (shots == null && clip == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var g = host.Game; Func<string, float> F1 = s => float.Parse(s, ci);
    int which = int.Parse(Environment.GetEnvironmentVariable("DOORN") ?? "1") - 1; var door = g.MysteryDoors[Math.Min(which, g.MysteryDoors.Count - 1)];
    for (int i = g.MysteryDoors.Count - 1; i >= 0; i--) if (g.MysteryDoors[i].X != door.X || g.MysteryDoors[i].Y != door.Y) g.MysteryDoors.RemoveAt(i);
    Action<string, object> put = (f, v) => typeof(ArenaApp).GetField(f, f2 | BindingFlags.Static).SetValue(app, v);
    V2 into = door.Vertical ? new V2(1f, 0f) : new V2(0f, 1f); if (!InsideMap(g, door.Pos + into * 60f)) into = into * -1f; V2 along = new V2(-into.Y, into.X);
    if (along.X < 0f || along.Y < 0f) along = along * -1f;
    Player me0 = null; foreach (var p in g.Players.Values) { if (p.Id == g.MyId) me0 = p; else p.Pos = p.Disp = new V2(-9000f, -9000f); }
    Input.mousePosition = new Vector3(640f, 200f, 0f);
    if (Environment.GetEnvironmentVariable("REDUCED") != null) put("fxReduced", true);
    if (Environment.GetEnvironmentVariable("DOORHOLO") != null) { ArenaApp.ArByHand = true; ArenaApp.ArCrashAge = 10f; ArenaApp.ArCrashAt = door.Pos; }  // (the arena as the hologram a run begins in)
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
