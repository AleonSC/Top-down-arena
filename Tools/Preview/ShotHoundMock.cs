using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUP (preview only): Rescue Hounds (Docs/RescueHounds.md), the ultimate to take Hazard Foam's place for the Healer Soldier. houndmock.sh runs it: HOUNDCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d, 3 players).
// Ids: `hounds` (the whole ultimate, its 12 s cut to 9), `model` (one dog turning round). The dogs' moves, who they bite and who they help are acted here (HhMock); deaths, heals and standing up are the game's own.
static partial class Shot {
  static bool HoundClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HOUNDCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, inv); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, stat = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static; var q = env.Split(','); bool model = q[0] == "model"; int every = q.Length > 1 ? int.Parse(q[1]) : 2; NetPeer.PeerTimeout = 1e9;
    ((System.Collections.IDictionary)typeof(BmModel).GetField("loaded", stat).GetValue(null))["RescueHound"] = Activator.CreateInstance(typeof(BmModel), inst, null, new object[] { File.ReadAllBytes("hound/RescueHound.bytes") }, null);
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4)); V2 mid = new V2(700f, 450f); var s = new HhMock { Model = model };
    foreach (var p in g.Players.Values) { p.DevGod = true; foreach (var sl in p.Slots) sl.Id = AbilityId.None; }
    me.Kit = Kit.Soldier; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 1); me.MaxHp = me.Hp = 140f; me.Pos = me.Disp = mid; me.Aim = 0f;
    var pals = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList(); var post = new[] { mid + new V2(-30f, 118f), mid + new V2(96f, -132f) };
    for (int k = 0; k < 2; k++) { var p = pals[k]; p.Kit = k == 0 ? Kit.Engineer : Kit.Ninja; p.Role = Role.Dps; p.Def = Defs.Get(Role.Dps); p.Weapon = Defs.Weapon(Role.Dps, p.Kit, 1); p.MaxHp = 120f; p.Hp = k == 0 ? 26f : 0f; p.Pos = p.Disp = post[k]; p.Aim = k == 0 ? 0.2f : 2.6f; p.Downed = k == 1; }
    Func<EnemyType, float, float, Enemy> put = (type, x, y) => { V2 at = mid + new V2(x, y); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = type == EnemyType.Brute ? 420f : 75f; return e; };
    if (!model) foreach (var v in new[] { new V2(168f, -30f), new V2(150f, 62f), new V2(205f, 18f), new V2(222f, 112f), new V2(252f, -72f), new V2(-150f, -84f), new V2(292f, 40f), new V2(-190f, 60f), new V2(-215f, -20f), new V2(120f, 168f) }) s.Foes.Add(put(EnemyType.Grunt, v.X, v.Y)); if (!model) s.Foes.Add(put(EnemyType.Brute, 262f, -8f));
    var all = s.Foes.ToList(); s.Me = me; s.Pals = pals; s.Start(mid); var heal = typeof(Game).GetMethod("Heal", inst, null, new[] { typeof(Player), typeof(float), typeof(Player), typeof(string) }, null); var revive = typeof(Game).GetMethod("RevivePlayer", inst); var fire = typeof(Game).GetMethod("SpawnBullet", inst);
    s.Mends = (p, v) => heal.Invoke(g, new object[] { p, v, me, null }); s.Raises = p => { revive.Invoke(g, new object[] { p, 0.6f, me }); };
    float zoom = num("HHZOOM", model ? 7f : 2.75f); int from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : model ? 240 : (int)(HhMock.Len * 60f), n = 0; var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>();
    ArenaApp.HhNow = s; ArenaApp.HhBody(); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true); V2 cam = mid; Graphics.Card = (m, x, y, z) => { };
    for (int i = -40; i < to; i++) {
      float t = i / 60f; g.State = MatchState.Fighting; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (int k in g.Enemies.Keys.ToList()) if (!all.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      if (i == 6 && !model) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = me.Pos, Pos2 = new V2(me.Id, (float)AbilityId.Lifeline), Color = new Rgba(1f, 1f, 1f), Dur = Game.CalloutTime });
      if (i >= 0) s.Tick(t, 1f / 60f);
      foreach (var e in all) { e.FireT = 99f; e.Flash = Mathf.Min(e.Flash, 0.06f); if (!s.Pinned.ContainsKey(e.Id) && e.Hp > 0f) { V2 prey = e.Pos.DistanceTo(pals[0].Pos) < e.Pos.DistanceTo(me.Pos) ? pals[0].Pos : me.Pos, off = prey - e.Pos; if (i >= 0 && off.Length > 92f) e.Pos += off.Normalized() * ((e.Type == EnemyType.Brute ? 20f : 30f) / 60f); e.Ang = e.Facing = off.Angle; } }
      if (!model && t > 0.1f && t < 6f && i % 26 == 0) { var gun = all.Where(e => e.Hp > 0f && !s.Pinned.ContainsKey(e.Id) && g.Enemies.ContainsKey(e.Id)).Skip(i / 26 % 2).FirstOrDefault(); if (gun != null) { V2 a = gun.Pos, d = (pals[0].Pos + new V2(0f, i % 52 == 0 ? 26f : -20f) - a).Normalized(); fire.Invoke(g, new object[] { Defs.SmallShot, a + d * 16f, d * 260f, 0f, 2f, 1f, 0, false, 0f }); } }
      var held = new[] { me.Pos, pals[0].Pos, pals[1].Pos }; if (t < s.HurtTill) pals[0].Hp = 26f;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = me.Pos + new V2(230f, 10f) }); g.Update(1f / 60f); me.Pos = me.Disp = held[0]; for (int k = 0; k < 2; k++) { pals[k].Pos = pals[k].Disp = model ? new V2(150f, 820f) : held[k + 1]; pals[k].Firing = false; pals[k].FireCd = 9f; pals[k].Flash = 0f; } me.Flash = 0f; foreach (var p in g.Players.Values) p.Xp = 0f; if (model) me.Pos = me.Disp = new V2(150f, 820f);
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (mid + new V2(model ? 0f : 30f, 0f) - cam) * 0.1f; s.Shake *= 0.86f; set("camZoom", zoom); set("camFocus", cam + new V2(0f, model ? 0f : -14f) + new V2(Mathf.Sin(i * 2.1f), Mathf.Cos(i * 2.9f)) * (s.Shake * 0.5f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i == from) Graphics.Card = null;
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("HHLABEL") == "1" ? t.ToString("0.00", inv) : ""); }
      else { if (i > from) Graphics.Card = (m, x, y, z) => { }; frame(); if (i > from) Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} enemies left", n, all.Count(e => g.Enemies.ContainsKey(e.Id))); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// The pack, acted: each dog works through its own list of orders.
    public sealed class HhMock
    {
        public const float Len = 8.2f, HowlAt = 6.1f;
        public enum Do { Wait, Run, Kill, Mend, Haul, Howl, Off }
        public sealed class Order { public Do Act; public Enemy Foe; public Player Pal; public V2 At; public float For; }
        public sealed class Dog
        {
            public int Id; public V2 Pos, Vel, From; public float Face, Z, Phase, T, Gait, Jaw, Pitch, Nod, Shake, Rear, Needle, Howl, Low, Brace, Wag, LeapT = -1f, LeapFor, Bank; public int Stage; public bool There;
            public readonly Queue<Order> Todo = new Queue<Order>(); public Order Now; public readonly List<Vector3> Path = new List<Vector3>();
        }
        public sealed class Fx { public int Kind, Seed; public float T, Ang, Size; public Vector3 At; public Func<Vector3> On; }  // 0 a landing, 1 a bite, 2 a heal, 3 a take-off, 4 stood up, 5 a skid, 6 the last rip, 7 howl
        public bool Model; public float T, Shake, HurtTill = 9f; public V2 Mid; public Player Me; public List<Player> Pals; public readonly List<Enemy> Foes = new List<Enemy>(); public readonly List<Dog> Dogs = new List<Dog>(); public readonly List<Fx> Seen = new List<Fx>();
        public readonly Dictionary<int, Vector2> Pinned = new Dictionary<int, Vector2>();  // an enemy on its back: how far over, how much it thrashes
        public Action<Player, float> Mends; public Action<Player> Raises;

        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float To(float a, float b, float rate, float dt) => a + (b - a) * (1f - Mathf.Exp(-rate * dt));
        static float Turn(float a) => Mathf.Repeat(a + MathX.Pi, MathX.Tau) - MathX.Pi;
        void See(int kind, Vector3 at, float size = 1f, float ang = 0f, Func<Vector3> on = null) => Seen.Add(new Fx { Kind = kind, At = at, T = T, Size = size, Ang = ang, Seed = Seen.Count * 17 + 3, On = on });

        public void Start(V2 mid)
        {
            Mid = mid; if (Model) { Dogs.Add(new Dog { Pos = mid, There = true }); return; }
            Func<Enemy, float, Order> kill = (e, t) => new Order { Act = Do.Kill, Foe = e, For = t }; Func<float, float, Order> run = (x, y) => new Order { Act = Do.Run, At = mid + new V2(x, y) }; Func<float, Order> wait = t => new Order { Act = Do.Wait, For = t }, howl = t => new Order { Act = Do.Howl, For = t }; Func<V2, Order> off = v => new Order { Act = Do.Off, At = mid + v };
            var lists = new[] {
                new[] { wait(0.5f), run(-52f, -34f), kill(Foes[0], 0.85f), kill(Foes[10], 1.5f), run(57f, -33f), howl(1.1f), off(new V2(900f, -60f)) },
                new[] { wait(0.58f), run(-44f, 36f), kill(Foes[1], 0.9f), kill(Foes[3], 0.9f), run(57f, 33f), howl(1.1f), off(new V2(900f, 90f)) },
                new[] { wait(0.72f), kill(Foes[5], 0.85f), new Order { Act = Do.Haul, Pal = Pals[1] }, run(0f, -66f), howl(1.1f), off(new V2(700f, -520f)) },
                new[] { wait(0.66f), new Order { Act = Do.Mend, Pal = Pals[0], For = 1f }, kill(Foes[7], 0.9f), kill(Foes[8], 0.9f), run(-57f, 33f), howl(1.1f), off(new V2(-900f, 90f)) },
                new[] { wait(0.85f), run(20f, -46f), kill(Foes[2], 0.8f), kill(Foes[10], 1.5f), run(-57f, -33f), howl(1.1f), off(new V2(900f, 10f)) },
                new[] { wait(0.92f), run(30f, 52f), kill(Foes[6], 0.9f), kill(Foes[4], 1f), kill(Foes[9], 0.9f), run(0f, 66f), howl(1.1f), off(new V2(500f, 620f)) } };
            for (int i = 0; i < 6; i++) { var d = new Dog { Id = i, Pos = mid + new V2(-430f - 14f * (i % 3), new[] { -46f, 42f, -96f, 100f, -12f, 70f }[i]), Phase = i * 1.3f }; foreach (var o in lists[i]) d.Todo.Enqueue(o); Dogs.Add(d); }
        }

        V2 HowlSpot(Dog d) => Mid + V2.FromAngle(new[] { -0.52f, 0.52f, -1.57f, 2.62f, -2.62f, 1.57f }[d.Id]) * 66f;

        void Next(Dog d) { d.Now = d.Todo.Count > 0 ? d.Todo.Dequeue() : null; d.T = 0f; d.Stage = 0; }

        /// Runs at `at`; how far it still has to go.
        float Chase(Dog d, V2 at, float speed, float near, float dt)
        {
            V2 off = at - d.Pos; float far = off.Length, want = speed * Mathf.Clamp01((far - near * 0.4f) / 60f + 0.12f); V2 go = off.Normalized();
            foreach (var o in Dogs) if (o != d && o.There) { V2 v = d.Pos - o.Pos; if (v.Length < 34f && v.Length > 0.1f) go += v.Normalized() * (0.9f * (1f - v.Length / 34f)); }
            V2 meOff = d.Pos - Me.Pos; if (meOff.Length < 34f) go += meOff.Normalized() * 0.9f;
            V2 was = d.Vel; d.Vel += (go.Normalized() * want - d.Vel) * (1f - Mathf.Exp(-9f * dt)); d.Pos += d.Vel * dt; if (d.Vel.Length > 30f) { float turn = Turn(d.Vel.Angle - d.Face); d.Face += turn * (1f - Mathf.Exp(-14f * dt)); d.Bank = To(d.Bank, Mathf.Clamp(turn * 1.4f, -0.4f, 0.4f), 10f, dt); }
            return far;
        }

        public void Tick(float t, float dt)
        {
            T = t; if (Model) { var m = Dogs[0]; m.Face = 0.5f + t * 1.6f; m.Jaw = t > 2f ? 0.6f : 0.1f; m.Needle = t > 2.6f ? S(t, 2.6f, 3f) : 0f; m.Gait = t > 1f && t < 2f ? 1f : 0f; m.Phase += dt * 12f * m.Gait; return; }
            foreach (var d in Dogs)
            {
                if (d.Now == null) { if (d.Todo.Count == 0) continue; Next(d); }
                var o = d.Now; d.T += dt; float jaw = 0.15f, pitch = 0f, nod = 0f, shake = 0f, rear = 0f, needle = 0f, howl = 0f, low = 0f, brace = 0f, z = 0f; bool still = true; V2 at = d.Pos;
                switch (o.Act)
                {
                    case Do.Wait: if (d.T >= o.For) { d.There = true; Next(d); } break;
                    case Do.Run: still = false; if (Chase(d, o.At, 520f, 26f, dt) < 30f) Next(d); break;
                    case Do.Off: still = false; if (Chase(d, o.At, 620f, 10f, dt) < 40f) { d.There = false; Next(d); } break;
                    case Do.Howl:
                    {
                        float face = Turn((d.Pos - Me.Pos).Angle - d.Face); d.Pos += (HowlSpot(d) - d.Pos) * (1f - Mathf.Exp(-6f * dt)); d.Face += face * (1f - Mathf.Exp(-8f * dt)); if (T < HowlAt) { d.T = 0f; d.Vel = V2.Zero; d.Wag = 0.6f; break; } howl = S(d.T, 0.1f + 0.05f * d.Id, 0.3f + 0.05f * d.Id) * (1f - S(d.T, o.For - 0.2f, o.For)); jaw = 0.8f * howl; d.Wag = 1f;
                        if (d.Stage == 0 && d.T > 0.3f + 0.05f * d.Id) { d.Stage = 1; See(7, new Vector3(d.Pos.X + 10f * Mathf.Cos(d.Face), d.Pos.Y + 10f * Mathf.Sin(d.Face), 46f)); } if (d.T >= o.For) { d.Wag = 0f; Next(d); } break;
                    }
                    case Do.Kill:
                    {
                        var e = o.Foe; bool big = e.Type == EnemyType.Brute; float body = big ? 30f : 21f;
                        if (d.Stage == 0)
                        {
                            if (e.Hp <= 0f) { Next(d); break; }
                            still = false; float far = Chase(d, e.Pos, 560f, 10f, dt); jaw = 0.5f * (1f - Mathf.Clamp01(far / 200f));
                            if (far < 128f) { low = 1f; } if (far < 104f) { d.Stage = 1; d.T = 0f; d.From = d.Pos; d.LeapFor = 0.3f; See(3, new Vector3(d.Pos.X, d.Pos.Y, 2f)); d.Face = (e.Pos - d.Pos).Angle; }
                        }
                        else if (d.Stage == 1)  // in the air
                        {
                            float u = d.T / d.LeapFor; V2 way = V2.FromAngle(d.Face), end = e.Pos - way * (big ? 16f : 9f); d.Pos = d.From + (end - d.From) * Mathf.Min(1f, u); z = 4f * (big ? 40f : 30f) * u * (1f - u) + (big ? 20f : 12f) * u; pitch = -0.62f * (1f - 1.9f * u); jaw = 1f; still = false; d.Vel = way * 340f; brace = -1f;
                            if (!Pinned.ContainsKey(e.Id)) e.Ang = e.Facing = way.Angle + MathX.Pi;
                            if (u >= 1f) { d.Stage = 2; d.T = 0f; d.Shake = 0f; if (!Pinned.ContainsKey(e.Id)) Pinned[e.Id] = new Vector2(0f, 0f); e.Flash = 0.06f; Vector3 h = new Vector3(e.Pos.X + way.X * 12f, e.Pos.Y + way.Y * 12f, 4f); See(0, h, big ? 1.7f : 1.1f, way.Angle); Shake = Mathf.Max(Shake, big ? 11f : 6f); d.From = d.Pos; }
                        }
                        else  // on its chest: bites, and shakes what it has
                        {
                            V2 way = V2.FromAngle(d.Face), on = big ? e.Pos + way.Orthogonal() * (d.Id == 0 ? -17f : 17f) + way * 6f : e.Pos - way * 7f; d.Pos += (on - d.Pos) * (1f - Mathf.Exp(-16f * dt)); d.Vel = V2.Zero; z = To(d.Z, 7f, 18f, dt); rear = S(d.T, 0f, 0.1f); still = true; if (big && !Pinned.ContainsKey(e.Id)) { Next(d); break; }
                            float beat = Mathf.Repeat(d.T, 0.42f), bite = S(beat, 0f, 0.07f) * (1f - S(beat, 0.34f, 0.42f)); nod = 0.35f + 0.55f * bite; jaw = 1f - 0.85f * bite; shake = bite * S(beat, 0.08f, 0.13f) * Mathf.Sin(d.T * 46f); var p = Pinned[e.Id]; Pinned[e.Id] = new Vector2(p.x, 1f);
                            int k = (int)(d.T / 0.42f); if (k + 3 > d.Stage && beat > 0.06f) { d.Stage = k + 3; See(1, new Vector3(e.Pos.X + way.X * body, e.Pos.Y + way.Y * body, 15f), big ? 1.3f : 1f, d.Id % 2 == 0 ? 0.7f : 2.4f); e.Flash = 0.06f; Shake = Mathf.Max(Shake, 2.5f); }
                            if (d.T >= o.For) { if (e.Hp > 0f) { Pinned.Remove(e.Id); See(6, new Vector3(e.Pos.X + way.X * body * 0.6f, e.Pos.Y + way.Y * body * 0.6f, 16f), big ? 1.8f : 1.1f); e.Hp = 0f; Shake = Mathf.Max(Shake, big ? 12f : 6f); } Next(d); }
                        }
                        break;
                    }
                    case Do.Mend:
                    {
                        V2 side = o.Pal.Pos + new V2(-31f, -7f);
                        if (d.Stage == 0) { still = false; if (Chase(d, side, 640f, 16f, dt) < 26f) { d.Stage = 1; d.T = 0f; See(5, new Vector3(d.Pos.X, d.Pos.Y, 2f), 1f, d.Face); } break; }
                        d.Pos += (side - d.Pos) * (1f - Mathf.Exp(-9f * dt)); d.Vel = V2.Zero; d.Face += Turn((o.Pal.Pos - d.Pos).Angle - d.Face) * (1f - Mathf.Exp(-14f * dt)); brace = 1f - S(d.T, 0.1f, 0.3f); needle = S(d.T, 0.12f, 0.3f) * (1f - S(d.T, o.For + 0.05f, o.For + 0.25f)); d.Wag = needle;
                        if (d.Stage == 1 && d.T > 0.34f) { d.Stage = 2; HurtTill = -1f; var pal = o.Pal; See(2, new Vector3(pal.Pos.X, pal.Pos.Y, 0f), 1f); Mends(pal, 60f); } if (d.Stage == 2 && d.T > 0.72f) { d.Stage = 3; See(2, new Vector3(o.Pal.Pos.X, o.Pal.Pos.Y, 0f), 0.7f); Mends(o.Pal, 40f); }
                        if (d.T > o.For + 0.25f) { d.Wag = 0f; Next(d); } break;
                    }
                    case Do.Haul:  // takes them by the collar, backs off with them, then heaves them onto their feet
                    {
                        var pal = o.Pal; V2 to = pal.Pos + (Me.Pos - pal.Pos).Normalized() * 27f;
                        if (d.Stage == 0) { still = false; if (Chase(d, to, 620f, 16f, dt) < 24f) { d.Stage = 1; d.T = 0f; See(5, new Vector3(d.Pos.X, d.Pos.Y, 2f), 1f, d.Face); } break; }
                        d.Vel = V2.Zero; V2 look = (pal.Pos - d.Pos).Normalized(); d.Face += Turn(look.Angle - d.Face) * (1f - Mathf.Exp(-16f * dt)); nod = 0.62f * S(d.T, 0.05f, 0.25f); jaw = 0.9f * (1f - S(d.T, 0.22f, 0.3f));
                        if (d.Stage == 1) { float tug = S(d.T, 0.32f, 0.5f) * (0.55f + 0.45f * Mathf.Sin(d.T * 17f)); V2 back = look * (-62f * tug * dt); d.Pos += back; pal.Pos += back; d.Phase -= dt * 10f * tug; brace = S(d.T, 0.3f, 0.45f); shake = 0.25f * tug * Mathf.Sin(d.T * 17f); if (d.T > 1.15f) { d.Stage = 2; Raises(pal); See(4, new Vector3(pal.Pos.X, pal.Pos.Y, 0f)); Shake = Mathf.Max(Shake, 5f); } }
                        else { nod = Mathf.Lerp(0.6f, -0.5f, S(d.T, 1.15f, 1.28f)) * (1f - S(d.T, 1.5f, 1.7f)); pitch = -0.3f * S(d.T, 1.15f, 1.28f) * (1f - S(d.T, 1.45f, 1.65f)); d.Wag = 1f; if (d.T > 1.95f) { d.Wag = 0f; Next(d); } }
                        break;
                    }
                }
                float fast = still ? 0f : d.Vel.Length; d.Gait = To(d.Gait, Mathf.Clamp01(fast / 300f), 12f, dt); d.Phase += fast * dt / 17f; if (still) d.Bank = To(d.Bank, 0f, 10f, dt);
                d.Z = z > 0f ? z : To(d.Z, 0f, 20f, dt); d.Jaw = To(d.Jaw, jaw, 40f, dt); d.Pitch = To(d.Pitch, pitch, 26f, dt); d.Nod = To(d.Nod, nod, 30f, dt); d.Shake = To(d.Shake, shake, 60f, dt); d.Rear = To(d.Rear, rear, 24f, dt); d.Needle = needle; d.Howl = howl; d.Low = To(d.Low, low, 16f, dt); d.Brace = To(d.Brace, brace, 16f, dt);
                if (d.There) { d.Path.Add(new Vector3(d.Pos.X, d.Pos.Y, d.Z)); if (d.Path.Count > 13) d.Path.RemoveAt(0); }
            }
            foreach (int id in Pinned.Keys.ToList()) { var p = Pinned[id]; Pinned[id] = new Vector2(Mathf.Min(1f, p.x + dt / 0.14f), p.y * Mathf.Exp(-6f * dt)); }
        }
    }

    public partial class ArenaApp
    {
        public static HhMock HhNow; static readonly Rgba HhGreen = new Rgba(0.3f, 1f, 0.6f), HhPale = new Rgba(0.85f, 1f, 0.92f), HhHot = new Rgba(1f, 0.62f, 0.25f);

        /// Two fingers to the lips, chest full, and the whistle blown; then the arm thrown out: get them.
        public static void HhBody()
        {
            SdMoves[AbilityId.Lifeline] = SdStep(Sk(0f, 0f, 0f, 1f, 0f, 12f, -8f, 28f), Sk(0.1f, -0.1f, -0.1f, 0.6f, -0.1f, 11.5f, -4f, 41f), Sk(0.2f, -0.12f, -0.16f, 0.2f, -0.22f, 11.5f, -3.4f, 42f), Sk(0.28f, 0.05f, 0.14f, 1.8f, 0.05f, 12.5f, -3.4f, 41f), Sk(0.52f, 0.05f, 0.12f, 1.8f, 0.02f, 12.5f, -3.4f, 41f),
                Sk(0.64f, -0.35f, -0.08f, 1f, 0f, 2f, -19f, 46f, 1f), Sk(0.78f, 0.55f, 0.2f, 3f, 0f, 29f, -6f, 37f, 1f), Sk(1.02f, 0.5f, 0.18f, 2.8f, 0f, 28f, -6f, 36f, 1f), Sk(1.1f, 0.1f, 0.03f, 0.6f, 0f, 12f, -6f, 24f, -1f, 0f));
        }

        // --- Enemies on their backs: every piece of one drawn is turned over with it --------------------------------------------------------

        BmBone hhTip; bool hhTips;
        bool HhOver(Enemy e, float t, Func<Enemy, float, bool> draw)
        {
            if (HhNow == null || !HhNow.Pinned.TryGetValue(e.Id, out var p)) return draw(e, t);
            float u = p.x * p.x * (3f - 2f * p.x), jerk = p.y * Mathf.Sin(t * 39f + e.Id); hhTip = BmBone.Root.Turn(Vector3.zero, -1.47f * u + 0.05f * jerk, 0f, 0.1f * jerk, V3(0f, 0f, 9f * u + 1.2f * Mathf.Abs(jerk))); hhTips = true;
            bool made = draw(e, t); hhTips = false; return made;
        }
#if HOUNDMOCK // (in the place of the game's own, renamed in houndmock.sh's copies; every other preview tool compiles this file with the game's)
        bool BmGrunt(Enemy e, float t) => HhOver(e, t, BmGrunt0);
        bool BmBrute(Enemy e, float t) => HhOver(e, t, BmBrute0);
        void BmDraw(BmPart part, float sx = 1f, float bias = 0f)
        {
            if (!hhTips) { BmDraw0(part, sx, bias); return; }
            Vector3 o = bmO, x = bmX, y = bmY, z = bmZ; bmO = hhTip.At(o); bmX = hhTip.Way(x); bmY = hhTip.Way(y); bmZ = hhTip.Way(z); BmDraw0(part, sx, bias); bmO = o; bmX = x; bmY = y; bmZ = z;
        }
#endif

        // --- The dog -------------------------------------------------------------------------------------------------------------------------

        const float HhUnit = 1.12f;
        static readonly AbGait hhGait = new AbGait { Fore = V3(7.4f, 5.4f, 16.4f), Hind = V3(-9.6f, 4.8f, 17f), ForeA = 7.4f, ForeB = 7.6f, HindA = 7.8f, HindB = 8.2f, Ankle = 2f };

        void HhThings()
        {
            var s = HhNow; if (s == null) return;
            foreach (var d in s.Dogs)
            {
                if (!d.There || !MsThingBegin(990000 + d.Id, d.Pos, d.Face, HhUnit, new Rgba(0.12f, 0.5f, 0.32f), 44f, ++cfPose & 0xffffff, 1f, 0f, d.Z)) continue;
                if (BmAb("RescueHound")) { msGloss = 0.6f; HhPose(d, s.T); } MsThingEnd();
            }
        }

        void HhPose(HhMock.Dog d, float t)
        {
            float run = d.Gait, air = d.Brace < 0f ? -d.Brace : 0f, ph = d.Phase, bound = run * (1f - air) * Mathf.Sin(ph + 0.6f), still = 1f - run, breath = Mathf.Sin(t * 4f + d.Id) * still, brace = Mathf.Max(0f, d.Brace), sit = d.Howl;
            var body = BmBone.Root.Turn(V3(-4f, 0f, 16f), d.Pitch + 0.19f * bound - 0.16f * brace + 0.14f * d.Rear - 0.36f * sit + 0.05f * d.Low, 0.12f * d.Shake, -d.Bank * run, V3(-1.5f * brace, 0f, 0.3f * breath + run * (0.6f + 1.6f * Mathf.Cos(ph * 2f)) * (1f - air) - 3.4f * d.Low - 2.4f * brace - 3.6f * sit));
            BmHang("body", body); var g = hhGait;
            for (int i = 0; i < 4; i++)
            {
                bool fore = i < 2; float s = i % 2 == 0 ? 1f : -1f, p = ph + s * 0.4f + (fore ? 0f : 2.6f), up = Mathf.Max(0f, Mathf.Sin(p)) * run; Vector3 j = fore ? g.Fore : g.Hind, foot = V3(j.x - Mathf.Cos(p) * 8.4f * run, s * j.y, g.Ankle + up * 5f); float toes = up * 0.9f;
                if (run < 0.05f) foot.x += (i == 0 || i == 3 ? 1f : -1f) * 0.8f;
                if (brace > 0f) foot = Vector3.Lerp(foot, V3(j.x + (fore ? 7f : 5f), s * (j.y + 2.4f), g.Ankle), brace);
                if (sit > 0f && !fore) foot = Vector3.Lerp(foot, V3(j.x + 5f, s * (j.y + 1.6f), g.Ankle), sit);
                if (d.Rear > 0f) { foot = Vector3.Lerp(foot, fore ? V3(j.x + 3.5f, s * (j.y + 1.2f), 7.4f) : V3(j.x - 3f, s * (j.y + 4.6f), -3.6f), d.Rear); }
                if (air > 0f) { foot = Vector3.Lerp(foot, body.At(fore ? V3(j.x + 12f, s * (j.y + 1f), 12.5f) : V3(j.x - 11.5f, s * j.y, 7.5f)), air); toes = Mathf.Lerp(toes, fore ? -0.2f : 1.3f, air); }
                if (fore) AbLeg("foreU", "foreL", "paw", g.ForeA, g.ForeB, body.At(V3(j.x, s * j.y, j.z)), foot, V3(-1f, 0f, 0.1f), g.Ankle, toes); else AbLeg("hindU", "hindL", "paw", g.HindA, g.HindB, body.At(V3(j.x, s * j.y, j.z)), foot, V3(1f, 0f, 0.1f), g.Ankle, toes);
            }
            float look = still * (1f - sit) * (1f - d.Rear) * 0.3f * Mathf.Sin(t * 1.9f + d.Id * 2f);
            var neck = body.Turn(V3(7.5f, 0f, 20f), 0.3f * run * (1f - air) - 0.18f * bound + 0.75f * d.Nod + 0.16f * d.Low - 0.35f * sit, 0.5f * d.Shake + 0.5f * look, 0f); BmHang("neckF", neck);
            var head = neck.Turn(V3(13.5f, 0f, 26f), 0.02f + 0.5f * d.Nod - 0.12f * d.Jaw - 0.25f * run * (1f - air) - 0.5f * sit, 0.55f * d.Shake + 0.5f * look, 0.5f * d.Shake); BmHang("head", head, 0.3f); BmHang("jaw", head.Turn(V3(14.6f, 0f, 24.6f), 0.06f + 0.62f * d.Jaw), 0.3f);
            float wag = Mathf.Sin(t * 26f + d.Id) * 5f * d.Wag + 2.2f * Mathf.Sin(ph) * run; abC[0] = body.At(V3(-13.2f, 0f, 19.4f)); abC[1] = abC[0] + V3(-4f, 0.3f * wag, 3.2f - 2f * run); abC[2] = abC[0] + V3(-7.6f, 0.8f * wag, 8f - 4f * run); abC[3] = abC[0] + V3(-9.4f - 3f * run, 1.4f * wag, 13.4f - 6f * run); AbAlong("tail", 4, 16f, Vector3.forward);
            if (d.Needle > 0.02f) { Vector3 from = body.At(V3(0f, 6f, 24f)), tip = V3(18f + 1.4f * Mathf.Sin(t * 30f) * d.Needle, 9.5f, 29f), mid = Vector3.Lerp(from, tip, 0.45f * d.Needle) + V3(-2f, 3f * d.Needle, 9f * d.Needle), end = Vector3.Lerp(from, tip, d.Needle); MsLimb(from, mid, 1.5f, 1.3f, CfIron, 8); MsLimb(mid, end, 1.3f, 1.1f, CfSteel, 8); MsBlob(mid, Vector3.right, Vector3.up, Vector3.forward, 2f, 2f, 2f, HhGreen); BmHang("needle", BmBone.Along(end, V3(1f, 0f, -0.35f), Vector3.forward), 0.3f); }
        }

        // --- Light and air ----------------------------------------------------------------------------------------------------------------------

        void HhAir(bool glow)
        {
            var s = HhNow; if (s == null || s.Model) return; float t = s.T;
            CfFrame(s.Me.Disp, 0f); for (int i = 0; i < 3; i++) { float a = t - 0.4f - 0.07f * i; CfWave(Vector3.zero, a, 210f + 40f * i, 0.55f, 9f, HhGreen, 0.9f, glow); }  // the whistle
            float w = t - 0.38f; if (w > 0f && w < 0.3f) { CfFlash(new Vector3(13f, 0f, 43f), w, 22f, new Vector3(1f, 0f, 0f), HhPale, glow); }
            foreach (var d in s.Dogs)
            {
                if (!d.There) continue; CfFrame(V2.Zero); float fast = d.Gait;
                if (d.Path.Count > 3 && fast > 0.25f) for (int j = 0; j < 3; j++)  // light off its packs and eyes, where it has run
                {
                    float off = (j - 1) * 9f, z = j == 1 ? 30f : 20f; var path = d.Path; int n = path.Count - 1; CfStroke(u => { float x = u * n; int k = Mathf.Min((int)x, n - 1); Vector3 a = path[k], b = path[k + 1], p = Vector3.Lerp(a, b, x - k); V2 v = new V2(b.x - a.x, b.y - a.y).Normalized().Orthogonal() * off; return new Vector3(p.x + v.X, p.y + v.Y, p.z + z); }, j == 1 ? 4.4f : 3f, HhGreen, 0.6f * fast, glow, 14, 0.35f);
                }
                if (fast > 0.5f && d.Z < 2f && !glow) for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(t * 3.2f + i / 3f + d.Id * 0.17f, 1f); int k = Mathf.Clamp((int)((1f - u) * (d.Path.Count - 1)), 0, d.Path.Count - 1); EfBegin(new V2(d.Path[k].x, d.Path[k].y), 5f); EfPuff(new V2(d.Path[k].x, d.Path[k].y) + V2.FromAngle(i * 2.4f + d.Id) * 7f, 4f + 8f * u, 4f + 7f * u, CfDust.WithAlpha(0.32f * (1f - u) * fast)); EfEnd(); }
                if (glow) { V2 f = V2.FromAngle(d.Face); CfGlow(new Vector3(d.Pos.X, d.Pos.Y, d.Z + 26f), 17f, HhGreen, 0.3f, true); CfGlow(new Vector3(d.Pos.X + f.X * 23f, d.Pos.Y + f.Y * 23f, d.Z + 31f), 7f, HhGreen, 0.4f, true); }
                if (d.Needle > 0.5f) { var o = d.Now; if (o != null && o.Pal != null) { Vector3 a = new Vector3(d.Pos.X, d.Pos.Y, 33f), b = new Vector3(o.Pal.Pos.X, o.Pal.Pos.Y, 27f); CfGlow(Vector3.Lerp(a, b, 0.82f), 11f + 3f * Mathf.Sin(t * 30f), HhGreen, 0.8f * d.Needle, glow); } }
            }
            foreach (var q in s.Seen)
            {
                float a = t - q.T; if (a < 0f || a > 1.4f) continue; CfFrame(new V2(q.At.x, q.At.y), q.Ang); Vector3 up = new Vector3(0f, 0f, q.At.z);
                switch (q.Kind)
                {
                    case 0: CfSlam(Vector3.zero, 46f * q.Size, a, CfDust, q.Seed, glow, q.Size > 1.5f); if (!glow) CfFlash(up + new Vector3(0f, 0f, 10f), a, 16f * q.Size, new Vector3(1f, 0f, 0f), HhPale, glow); if (!glow) CfSparks(up + new Vector3(0f, 0f, 8f), a, 0.5f, 16, 190f, 150f, HhHot, q.Seed); break;
                    case 1: if (!glow) CfFlash(up, a, 9f * q.Size, new Vector3(0f, 0.3f, 1f), HhHot, glow); if (!glow) for (int j = -1; j <= 1; j++) CfCut(up + new Vector3(0f, 7f * j, 9f + 3f * j), a - 0.015f * (j + 1), 30f * q.Size, q.Ang, 3.4f * q.Size, HhHot, false); if (!glow) CfSparks(up, a, 0.42f, 12, 170f, 170f, HhHot, q.Seed); break;
                    case 2: CfPower(Vector3.zero, a, HhGreen, HhPale, q.Seed, glow); CfWave(Vector3.zero, a, 74f * q.Size, 0.5f, 16f, HhGreen, 1f, glow); HhCrosses(a, q.Seed, 7, glow); break;
                    case 3: CfPuff(Vector3.zero, a, 32f, q.Seed, glow); break;
                    case 4: CfPower(Vector3.zero, a, HhGreen, HhPale, q.Seed, glow); CfSlam(Vector3.zero, 84f, a, HhGreen, q.Seed, glow, false); CfFlash(new Vector3(0f, 0f, 28f), a, 26f, new Vector3(0f, 0f, 1f), HhGreen, glow); HhCrosses(a, q.Seed, 12, glow); break;
                    case 5: CfPuff(new Vector3(12f, 0f, 0f), a, 34f, q.Seed, glow); if (!glow) CfSparks(new Vector3(6f, 0f, 2f), a, 0.35f, 14, 210f, 70f, HhHot, q.Seed, 0f, 0.6f); break;
                    case 6: if (!glow) CfFlash(up, a, 22f * q.Size, new Vector3(0.3f, 0f, 1f), HhHot, glow); if (!glow) for (int j = -1; j <= 1; j++) CfCut(up + new Vector3(0f, 10f * j, 8f + 4f * j), a, 54f * q.Size, 0.5f, 4.4f * q.Size, HhHot, false); if (!glow) CfSparks(up, a, 0.7f, 26, 240f, 230f, HhHot, q.Seed); break;
                    case 7: if (!glow) { CfFrame(V2.Zero); EfBegin(new V2(q.At.x, q.At.y), q.At.z); for (int j = 0; j < 3; j++) { float u = (a - 0.14f * j) / 0.6f; if (u > 0f && u < 1f) CfHoop(q.At + new Vector3(0f, 0f, 34f * u), new Vector3(0f, 0f, 1f), 4f + 22f * u, 3f * (1f - u), HhGreen.WithAlpha(0.9f * (1f - u)), 24); } EfEnd(); } break;
                }
            }
        }

        /// Small crosses rising off somebody healed.
        void HhCrosses(float a, int seed, int n, bool glow)
        {
            if (a > 1f) return; EfAir(30f);
            for (int i = 0; i < n; i++)
            {
                float late = 0.05f * i, u = (a - late) / 0.7f; if (u <= 0f || u >= 1f) continue; float g = i * 2.4f + seed, r = 12f + 10f * CfRnd(seed + i), k = Mathf.Min(1f, u * 6f) * (1f - u * u), z = 4f + 5f * CfRnd(seed + i * 5); Vector3 p = CfPut(new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 12f + 62f * u));
                if (glow) { EfPuff(CfFlat(p), p.z, z * 1.5f, HhGreen.WithAlpha(0.4f * k)); continue; }
                for (int j = 0; j < 2; j++) { Vector3 v = MdcFace(j * MathX.Pi * 0.5f) * (z * 0.75f); EfStick(p - v, p + v, z * 0.62f, z * 0.62f, HhGreen.WithAlpha(k), HhGreen.WithAlpha(k)); EfStick(p - v * 0.7f, p + v * 0.7f, z * 0.28f, z * 0.28f, Rgba.White.WithAlpha(k), Rgba.White.WithAlpha(k)); }
            }
            EfEnd();
        }
    }
}
