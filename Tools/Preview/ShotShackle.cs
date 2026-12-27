using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;

// MOCKUP: the Warden's opener, the Ball and Chain (Tools/Preview only; nothing in Core/ yet). shackle.sh runs it and makes the videos.
// SHACKLECLIP=<look 0-2>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d): he slams his baton down, an iron ball drops in beside you, its shackle snaps onto your ankle; you
// drag it about, slowed, then shoot it apart. The ball and the chain are simulated (weight, friction, the chain's pull); your shots are the game's.
static partial class Shot {
  static bool ShackleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SHACKLECLIP"); if (env == null) return false;
    var q = env.Split(',').Select(int.Parse).ToArray(); int every = q.Length > 1 ? q[1] : 2, from = q.Length > 2 ? q[2] : 0, to = q.Length > 3 ? q[3] : 530;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("SHACKLEZOOM") ?? "2.7", System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; var me = g.Players.Values.First(p => p.Id == host.Game.Me.Id); g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    V2 mid = Game.ArenaMid, home = mid + new V2(-40f, 90f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    var gun = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("SHACKLEGUN") ?? "BurstSmg")); me.Kit = gun.Kit; me.Role = gun.Role; me.Def = Defs.Get(gun.Role); me.Weapon = gun; me.FireCd = 0f;
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    me.Pos = me.Disp = home; me.MaxHp = me.Hp = 500f; me.ShieldHp = me.ShieldT = me.DomeT = me.AegisT = me.UltT = 0f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Warden, mid, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Speed = 0f; V2 stand = mid + new V2(0f, -70f);
    var w = e.Warden = new WardenState { Stage = WardenStage.Count, Turn = WardenTurn.Rest, TurnLen = 99f };
    var k = ArenaApp.shackle = new ShackleMock { Look = q[0] }; ArenaApp.yardMock = (a, t) => a.DrawShackleMock(t);
    var set = new Action<string, object>((f, v) => typeof(ArenaApp).GetField(f, f2).SetValue(app, v)); var steps = new List<string>(); int n = 0;
    V2 cam = home;
    for (int i = -40; i < to; i++) {
      float T = i / 60f;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
      foreach (var id in g.Enemies.Keys.ToList()) if (g.Enemies[id] != e) g.Enemies.Remove(id);
      // you: stand, run off with it, turn back round it, then stop and shoot it
      V2 go = V2.Zero; bool fire = T > 5.3f && k.Hp > 0f;
      if (T > 0.5f && T < 1.3f) go = new V2(0.55f, 0.1f);
      else if (T > 2.2f && T < 3.5f) go = new V2(1f, 0.12f);
      else if (T >= 3.5f && T < 4.3f) go = new V2(-0.15f, 1f);
      else if (T >= 4.3f && T < 5.2f) go = new V2(-1f, -0.1f);
      else if (T > 7.6f) go = new V2(-0.9f, -0.5f);
      if (go.Length > 1f) go = go.Normalized();
      V2 aim = k.On || k.Falling ? k.Pos : me.Pos + (go.Length > 0.1f ? go : new V2(0f, -1f)) * 200f;
      HostInput = () => new PlayerInput { AimAt = aim, Move = go, Fire = fire };
      w.Turn = WardenTurn.Rest; w.TurnT = 1f; w.TurnLen = 99f; e.FireT = 99f; e.Pos = e.Disp = stand; e.Hp = e.MaxHp;
      V2 was = me.Pos;
      Step(host);
      if (k.On) me.Pos = was + (me.Pos - was) * ShackleMock.Slow;  // the weight on your ankle
      k.Tick(me, T, g.Bullets); me.Disp = me.Pos; e.Pos = e.Disp = stand; e.Facing = (me.Pos - stand).Angle;
      g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      if (T >= 0f && T < 2.4f) { w.Turn = WardenTurn.Cross; w.TurnT = 0.62f + T; w.Dashing = T > 0.2f; }  // his baton slam (Cross's clip)
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 want = (me.Pos * 3f + stand + k.Pos * 2f) / 6f + new V2(0f, 8f); if (!k.On && (k.Gone == 0f || k.Gone > 0.9f)) want = (me.Pos * 1.2f + stand) / 2.2f + new V2(0f, 14f); cam += (want - cam) * 0.07f; if (i <= 0) cam = want;
      set("camZoom", zoom); set("camFocus", cam); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) {
        GpuRecord(name + "-" + n++.ToString("000"), true, frame);
        steps.Add(T < ShackleMock.Land - 0.55f ? "Slams his baton" : T < ShackleMock.Land ? "Ball drops in" : T < ShackleMock.Latch ? "Shackle whips out" : T < 2.1f ? "Snaps on" : k.Hp <= 0f ? "Broken: free" : fire ? "Shoot the ball" : "Dragging it: slowed");
      } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// The ball and its chain, simulated: the ball rolls with weight and friction, the chain lies slack or goes taut and hauls it after you.
    sealed class ShackleMock
    {
        public const float Slow = 0.62f, Reach = 105f, R = 17f, Land = 1.5f, Latch = 1.95f, MaxHp = 110f;  // (your speed with it on; the chain's length; its size; when it lands and snaps shut)
        public const int N = 13;
        public int Look;
        public float Hp = MaxHp, T, Hit = 9f, Gone, Z = 400f, Vz;
        public V2 Pos, Vel, Ankle;
        public bool On, Falling;
        public Vector3 Bx = Vector3.right, By = Vector3.up, Bz = Vector3.forward;  // which way up it has rolled
        public readonly V2[] C = new V2[N], P = new V2[N];
        public readonly List<V2> Track = new List<V2>();
        public float Taut;

        public void Tick(Player me, float t, Dictionary<int, Bullet> shots)
        {
            const float dt = 1f / 60f;
            T = t; Hit += dt;
            V2 f = V2.FromAngle(me.Aim);
            Ankle = me.Pos + new V2(0f, 3f);
            if (t < Land - 0.55f) { Pos = me.Pos + new V2(-78f, 26f); return; }
            if (Hp <= 0f) { Gone += dt; On = Falling = false; return; }
            if (t < Land) { Falling = true; float u = (Land - t) / 0.55f; Z = 420f * u * (0.35f + 0.65f * u); return; }
            if (Falling) { Falling = false; Vz = 95f; Vel = (me.Pos - Pos).Normalized() * 46f; for (int i = 0; i < N; i++) C[i] = P[i] = Pos; }
            Z += Vz * dt; Vz -= 620f * dt;
            if (Z < 0f) { Z = 0f; Vz = Vz < -40f ? -Vz * 0.32f : 0f; }
            bool on = t >= Latch;
            On = on;
            // the ball
            V2 to = Ankle - Pos; float far = to.Length;
            if (on && far > Reach)
            {
                V2 d = to / far; float along = Vel.Dot(d), need = (far - Reach) / dt;
                Vel += d * (Mathf.Max(0f, Mathf.Min(need, 300f) - along) * 0.22f);
                Pos += d * ((far - Reach) * 0.16f);
                if (far > Reach * 1.12f) Pos = Ankle - d * Reach * 1.12f;
            }
            Taut += (Mathf.Clamp01((far - Reach * 0.86f) / (Reach * 0.14f)) - Taut) * 0.2f;
            V2 go = Vel * dt; Pos += go;
            float sp = Vel.Length; if (Z <= 0.5f) Vel *= Mathf.Max(0f, 1f - (0.9f * dt + (sp > 0.01f ? 34f * dt / sp : 1f)));
            float roll = go.Length / R;
            if (roll > 1e-4f) { var ax = new Vector3(-go.Y, go.X, 0f).normalized; Bx = Turn(Bx, ax, roll); By = Turn(By, ax, roll); Bz = Turn(Bz, ax, roll); }
            if (on && (Track.Count == 0 || Track[Track.Count - 1].DistanceTo(Pos) > 5f)) { Track.Add(Pos); if (Track.Count > 40) Track.RemoveAt(0); }
            // the chain
            float reach = Mathf.Clamp01((t - Land - 0.05f) / (Latch - Land - 0.05f)), seg = Reach / (N - 1);
            V2 end = on ? Ankle : Pos + (Ankle - Pos) * (reach * reach);
            for (int i = 1; i < N - 1; i++) { V2 v = (C[i] - P[i]) * 0.86f; P[i] = C[i]; C[i] += v; }
            for (int it = 0; it < 24; it++)
            {
                C[0] = Pos + (C[1] - Pos).Normalized() * (R * 0.75f); C[N - 1] = end;
                for (int i = 0; i < N - 1; i++)
                {
                    V2 d = C[i + 1] - C[i]; float l = d.Length; if (l <= seg || l < 0.01f) continue;
                    d *= (l - seg) / l * 0.5f;
                    if (i > 0) C[i] += i + 1 == N - 1 ? d * 2f : d;
                    if (i + 1 < N - 1) C[i + 1] -= i == 0 ? d * 2f : d;
                }
            }
            // your shots
            foreach (int id in shots.Keys.ToList())
            {
                var b = shots[id];
                if (b.Pos.DistanceTo(Pos) < R + 9f) { shots.Remove(id); Hp -= Mathf.Max(3f, b.Dmg); Hit = 0f; Vel += b.Vel.Normalized() * 7f; }
            }
        }

        static Vector3 Turn(Vector3 v, Vector3 ax, float a) => (v * Mathf.Cos(a) + Vector3.Cross(ax, v) * Mathf.Sin(a) + ax * (Vector3.Dot(ax, v) * (1f - Mathf.Cos(a)))).normalized;
    }

    public partial class ArenaApp
    {
        internal static ShackleMock shackle;
        static readonly Rgba SkIron = new Rgba(0.2f, 0.215f, 0.26f), SkBand = new Rgba(0.46f, 0.5f, 0.59f), SkHeat = new Rgba(1f, 0.5f, 0.16f), SkRed = new Rgba(1f, 0.24f, 0.2f), SkNavy = new Rgba(0.13f, 0.17f, 0.34f);

        internal void DrawShackleMock(float t)
        {
            var k = shackle; float R = ShackleMock.R;
            if (k == null || k.T < ShackleMock.Land - 0.55f) return;
            var shade = new Rgba(0.01f, 0.01f, 0.03f);
            Rgba edge = k.Look == 0 ? new Rgba(0.62f, 0.7f, 0.86f) : k.Look == 1 ? SkHeat : new Rgba(1f, 0.25f, 0.5f), metal = k.Look == 1 ? new Rgba(0.4f, 0.36f, 0.36f) : k.Look == 2 ? YardGold : SkBand;
            if (k.Hp <= 0f) { ShackleBurst(k, edge, metal); return; }
            float worn = 1f - k.Hp / ShackleMock.MaxHp, down = Mathf.Clamp01(1f - k.Z / 420f);
            if (k.Falling)
            {
                Circle(k.Pos, 30f * (0.4f + 0.6f * down), shade.WithAlpha(0.5f * down), 32);
                Arc(k.Pos, 26f + 34f * (1f - down), 3f, SkRed.WithAlpha(0.9f), 40);
            }
            else
            {
                for (int i = 1; i < k.Track.Count; i++) Line(k.Track[i - 1], k.Track[i], 13f, shade.WithAlpha(0.34f * i / k.Track.Count));  // the groove it leaves
                float land = k.T - ShackleMock.Land;
                if (land < 0.5f) { GlowDisc(k.Pos, 90f, SkHeat, 0.7f * (1f - land * 2f)); Arc(k.Pos, 20f + 120f * land, 5f * (1f - land * 2f), SkHeat.WithAlpha(1f - land * 2f), 40); }
                float snap = k.T - ShackleMock.Latch;
                if (snap > 0f && snap < 0.45f) Arc(k.Ankle, 14f + 60f * snap, 5f * (1f - snap / 0.45f), SkRed.WithAlpha(1f - snap / 0.45f), 32);
                Circle(k.Pos, R * 1.25f, shade.WithAlpha(0.5f), 28);
                if (worn > 0f) { Arc(k.Pos, R + 13f, 6f, shade.WithAlpha(0.75f), 48); Arc(k.Pos, R + 13f, 4f, YardGold.WithAlpha(0.95f), 48, -MathX.Pi / 2f, MathX.Tau * (1f - worn)); }
                if (k.Look == 2) GlowDisc(k.Pos, R * 2.6f, edge, 0.35f);
                if (k.T > ShackleMock.Land + 0.05f) ShackleChain(k, edge, metal);
            }
            if (!PvModelBegin(k.Pos)) return;
            MsBegin(k.Pos, 0f, 1f, edge, 40f);
            mWhite = 0.32f * Mathf.Clamp01(1f - k.Hit / 0.09f);
            Vector3 c = V3(0f, 0f, R + k.Z);
            ShackleBall(k, c, metal, worn, t);
            MsEnd(MsYardIds + 300, 0f, Time.frameCount);
            PvModelEnd();
        }

        /// On the ball: out along the way it has rolled.
        Vector3 SkOut(ShackleMock k, float x, float y, float z) => SkUp(k.Bx * x + k.By * y + k.Bz * z).normalized;
        static Vector3 SkUp(Vector3 v) => new Vector3(v.x, -v.y, v.z);  // (a figure's side runs against the arena's)

        void ShackleBall(ShackleMock k, Vector3 c, Rgba metal, float worn, float t)
        {
            float R = ShackleMock.R;
            msGloss = 0.7f;
            MsBlob(c, Vector3.right, Vector3.up, Vector3.forward, R, R, R, k.Look == 2 ? SkNavy : SkIron);
            msGloss = 1f;
            for (int ring = 0; ring < (k.Look == 2 ? 2 : 1); ring++)  // the bands, riveted
                for (int i = 0; i < 20; i++)
                {
                    float a = i * MathX.Tau / 20f, b = (i + 1) * MathX.Tau / 20f;
                    Vector3 p = ring == 0 ? SkOut(k, Mathf.Cos(a), Mathf.Sin(a), 0f) : SkOut(k, Mathf.Cos(a), 0f, Mathf.Sin(a)), n = ring == 0 ? SkOut(k, Mathf.Cos(b), Mathf.Sin(b), 0f) : SkOut(k, Mathf.Cos(b), 0f, Mathf.Sin(b));
                    MsLimb(c + p * (R * 0.99f), c + n * (R * 0.99f), 1.9f, 1.9f, metal, 6);
                    if (i % 4 == 0 && k.Look == 0) MsBlob(c + p * (R * 1.08f), Vector3.right, Vector3.up, Vector3.forward, 2f, 2f, 2f, Rgba.White.Mix(metal, 0.5f));
                }
            if (k.Look == 1)  // spikes all over
                for (int i = 0; i < 18; i++)
                {
                    float z = 1f - 2f * (i + 0.5f) / 18f, a = i * 2.39996f, r = Mathf.Sqrt(1f - z * z); Vector3 d = SkOut(k, r * Mathf.Cos(a), r * Mathf.Sin(a), z);
                    MsSpike(c + d * (R * 0.88f), c + d * (R * 1.5f), 4f, new Rgba(0.68f, 0.66f, 0.68f));
                }
            if (k.Look == 2)  // a red lamp in a gold ring on each cheek, and a seam of red light between the bands
                for (int s = 0; s < 8; s++)
                {
                    Vector3 d = SkOut(k, s % 2 == 0 ? 1f : -1f, s / 2 % 2 == 0 ? 1f : -1f, s < 4 ? 1f : -1f), u = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(d, u);
                    MsBlob(c + d * (R * 0.95f), u, v, d, 4.6f, 4.6f, 1.6f, metal);
                    MsBlob(c + d * (R * 1.02f), u, v, d, 2.7f, 2.7f, 1.5f, new Rgba(1f, 0.22f, 0.2f).Mix(Rgba.White, 0.15f + 0.15f * Mathf.Sin(t * 8f)), false);
                }
            for (int i = 0; i < 9; i++)  // cracks, hotter and longer as it wears
            {
                if (worn * 9f < i + 0.2f) break;
                float a = i * 2.39996f, z = 0.8f - 1.6f * ((i * 5) % 9) / 8f, r = Mathf.Sqrt(1f - z * z); Vector3 p = SkOut(k, r * Mathf.Cos(a), r * Mathf.Sin(a), z);
                for (int s = 1; s < 5; s++)
                {
                    float j = (s % 2 == 0 ? 0.2f : -0.14f); Vector3 d = SkOut(k, r * Mathf.Cos(a + s * 0.17f), r * Mathf.Sin(a + s * 0.17f), z + j);
                    Vector3 m = (p + d) * 0.5f, way = (d - p).normalized; Vector3 up = m.normalized;
                    MsBlob(c + up * (R * 0.99f), way, Vector3.Cross(up, way).normalized, up, (d - p).magnitude * R * 0.55f, 0.9f + worn * 0.7f, 1.2f, SkHeat.Mix(Rgba.White, 0.25f + 0.2f * Mathf.Sin(t * 14f + i)), false);
                    p = d;
                }
            }
            msGloss = 0.25f;
        }

        void ShackleChain(ShackleMock k, Rgba edge, Rgba metal)
        {
            int N = ShackleMock.N; V2 at = (k.Pos + k.Ankle) * 0.5f;
            if (!PvModelBegin(at)) return;
            MsBegin(at, 0f, 1f, edge.WithAlpha(0.7f), 40f);
            msGloss = 1f;
            Func2 z = i => { float u = i / (N - 1f), sag = 1f - 0.8f * k.Taut; return Mathf.Lerp(Mathf.Lerp(ShackleMock.R + k.Z, 6f, u), 2.6f, Mathf.Clamp01(Mathf.Sin(u * MathX.Pi) * 2.2f) * sag); };
            Rgba link = k.Look == 2 ? new Rgba(0.62f, 0.5f, 0.24f) : SkBand; float px = k.Look == 1 ? 1.35f : 1f; int count = (N - 1) * 2;
            Vector3[] on = new Vector3[count + 1];
            for (int i = 0; i <= count; i++) { int a = Mathf.Min(i / 2, N - 2); float u = i / 2f - a; V2 p = k.C[a] + (k.C[a + 1] - k.C[a]) * u - at; on[i] = V3(p.X, -p.Y, z(i / 2f)); }
            for (int i = 0; i < count; i++)
            {
                Vector3 d = on[i + 1] - on[i]; float len = d.magnitude; if (len < 1.2f) continue;
                d /= len; Vector3 side = Vector3.Cross(Vector3.forward, d).normalized, up = Vector3.Cross(d, side);
                Vector3 wide = i % 2 == 0 ? side : up, a = on[i] - d * 1.2f, b = on[i + 1] + d * 1.2f; float h = 2.3f * px;
                MsLimb(a + wide * h, b + wide * h, 1.15f * px, 1.15f * px, link, 6); MsLimb(a - wide * h, b - wide * h, 1.15f * px, 1.15f * px, link, 6);
                MsLimb(a + wide * h, a - wide * h, 1.15f * px, 1.15f * px, link, 6); MsLimb(b + wide * h, b - wide * h, 1.15f * px, 1.15f * px, link, 6);
            }
            V2 end = k.C[N - 1] - at; end.Y = -end.Y; float open = k.On ? 0f : 0.9f;  // the shackle, open until it snaps shut
            for (int i = 0; i < 12; i++)
            {
                float a = open + i * (MathX.Tau - 2f * open) / 12f, b = open + (i + 1) * (MathX.Tau - 2f * open) / 12f;
                MsLimb(V3(end.X + 9f * Mathf.Cos(a), end.Y + 9f * Mathf.Sin(a), 6f), V3(end.X + 9f * Mathf.Cos(b), end.Y + 9f * Mathf.Sin(b), 6f), 2.4f, 2.4f, metal, 7);
            }
            msGloss = 0.25f;
            MsEnd(MsYardIds + 301, 0f, Time.frameCount);
            PvModelEnd();
        }

        delegate float Func2(float i);

        /// It bursts: pieces, a flash, the chain left falling apart.
        void ShackleBurst(ShackleMock k, Rgba edge, Rgba metal)
        {
            float a = k.Gone, fade = Mathf.Clamp01(1.6f - a), R = ShackleMock.R;
            if (fade <= 0f) return;
            if (a < 0.45f) { float u = a / 0.45f; GlowDisc(k.Pos, 120f, SkHeat, 0.9f * (1f - u)); Arc(k.Pos, 16f + 90f * u, 7f * (1f - u), SkHeat.Mix(Rgba.White, 0.4f).WithAlpha(1f - u), 48); }
            if (!PvModelBegin(k.Pos)) return;
            MsBegin(k.Pos, 0f, 1f, edge, 40f); mAlpha = fade; msGloss = 0.7f;
            for (int i = 0; i < 16; i++)
            {
                float an = i * 2.39996f, v = 50f + 70f * ((i * 7) % 16) / 16f, up = 130f + 14f * ((i * 5) % 11), land = up / 260f, s = Mathf.Min(a, land), sz = 3f + (i * 3) % 5;
                float z = Mathf.Max(sz * 0.5f, R + up * a - 330f * a * a), spin = s * (5f + i % 4); Vector3 x = V3(Mathf.Cos(spin), 0f, Mathf.Sin(spin)), y = Vector3.up;
                MsBox(V3(Mathf.Cos(an) * v * s, Mathf.Sin(an) * v * s, z), x, y, Vector3.Cross(x, y), V3(sz, sz * 0.8f, sz * 0.6f), 1f, i % 3 == 0 ? metal : k.Look == 2 ? SkNavy : SkIron);
            }
            for (int i = 1; i < ShackleMock.N; i++)
            {
                V2 p = k.C[i] - k.Pos; p.Y = -p.Y; float an = i * 1.9f; Vector3 d = V3(Mathf.Cos(an), Mathf.Sin(an), 0f), s = V3(-d.y, d.x, 0f), c = V3(p.X, p.Y, 2f + 60f * Mathf.Max(0f, a * (0.35f - a))) + d * Mathf.Min(a, 0.35f) * 30f;
                MsLimb(c + d * 4f + s * 2.4f, c - d * 4f + s * 2.4f, 1.2f, 1.2f, SkBand, 6); MsLimb(c + d * 4f - s * 2.4f, c - d * 4f - s * 2.4f, 1.2f, 1.2f, SkBand, 6);
                MsLimb(c + d * 4f + s * 2.4f, c + d * 4f - s * 2.4f, 1.2f, 1.2f, SkBand, 6); MsLimb(c - d * 4f + s * 2.4f, c - d * 4f - s * 2.4f, 1.2f, 1.2f, SkBand, 6);
            }
            msGloss = 0.25f;
            MsEnd(MsYardIds + 300, 0f, Time.frameCount);
            PvModelEnd();
        }
    }
}
