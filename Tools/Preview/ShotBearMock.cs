using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUP (Tools/Preview only: the hooks are in Game/BearLooks.cs): three reworks of the Bear Totem's claws, each its Fire chain and then its Alt, played on a
// timeline with the game's own models, camera and effects. BEARMOCK=grizzly|spirit|pack[,<from s>,<to s>,<every>] (GPU=1 VIEW=3d; bearmock.sh runs it).
//   grizzly  Fire: Swat, Swat, Maul (you and the Bear rear up and slam together); Alt: Stampede (on all fours beside the Bear)
//   spirit   Fire: a giant spirit paw follows each hand, both slam down; Alt: Great Bear (the Bear leaps into you and stands up over you)
//   pack     Fire: Rake, Rake, Toss (you throw one up, the Bear swats it down); Alt: Pounce (the Bear pins one, you leap in and cross your claws)
static partial class Shot {
  static bool BearClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BEARMOCK"); if (env == null) return false;
    var q = env.Split(','); int look = Array.IndexOf(new[] { "grizzly", "spirit", "pack" }, q[0]) + 1; if (look == 0) throw new Exception("BEARMOCK=grizzly|spirit|pack");
    float from = q.Length > 1 ? F(q[1]) : 0f, to = q.Length > 2 ? F(q[2]) : ArenaApp.BmkEnd[look]; int every = q.Length > 3 ? int.Parse(q[3]) : 2;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.BearTotem);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    V2 home = ArenaApp.BmkHome;
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0; me.FireCd = 0f;
    var foes = new List<Enemy>(); var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var hurt = typeof(Game).GetMethod("HurtEnemy", inst);
    for (int i = 0; i < 5; i++) {
      V2 at = i == 4 ? new V2(1500f, 80f) : home + ArenaApp.BmkFoe(look, i, 0f, out _);
      var e = (Enemy)spawn.Invoke(g, new object[] { i == 4 ? EnemyType.Brute : EnemyType.Grunt, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e);
    }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); int n = 0;
    Input.mousePosition = new Vector3(-90f, -90f, 0f); ArenaApp.bmkLook = look; var hits = ArenaApp.BmkHits[look];
    float zoom = F(Environment.GetEnvironmentVariable("BEARZOOM") ?? "4");
    for (int i = -20; i < to * 60f; i++) {
      float t = i / 60f; ArenaApp.bmkT = t;
      g.State = MatchState.Fighting; me.InvulnT = 0.5f; me.Hp = me.MaxHp; me.FireCd = 9f;
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      HostInput = () => new PlayerInput { AimAt = home + new V2(900f, 0f) };
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; g.Bullets.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      for (int k = 0; k < 4; k++) { float up; V2 at = home + ArenaApp.BmkFoe(look, k, Math.Max(0f, t), out up); foes[k].Pos = foes[k].Disp = at; foes[k].AirT = 0f;
        if (up > 0.5f) { foes[k].AirMax = 0.9f; float h = Mathf.Clamp01(up / (Game.LaunchHigh * 1.5f)), a = Mathf.Asin(h) / Mathf.PI; float up2; ArenaApp.BmkFoe(look, k, t + 0.02f, out up2); foes[k].AirT = 0.9f * (up2 >= up ? 1f - a : a); } }
      foreach (var hit in hits) if (t >= hit[0] && t - 1f / 60f < hit[0]) for (int k = 2; k < hit.Length; k++) hurt.Invoke(g, new object[] { foes[(int)hit[k]], hit[1], me.Id });
      me.Pos = me.Disp = home + ArenaApp.BmkYou(look, t); me.Aim = 0f;
      foreach (var m in g.Minions.Values) if (m.Kind == MinionKind.Bear) { V2 at = home + ArenaApp.BmkBearAt(look, t, out float face); m.Pos = m.Disp = at; m.Aim = face; m.Scale = 1.25f; m.Cd = 9f; }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      float jolt = 0f; foreach (var hit in hits) if (t >= hit[0]) jolt = Math.Max(jolt, hit[1] * 0.045f * Mathf.Exp(-(t - hit[0]) * 14f));
      V2 cam = home + ArenaApp.BmkCamAt(look, t); set("camZoom", zoom * ArenaApp.BmkZoom(look, t)); set("camFocus", cam + new V2(Mathf.Sin(t * 90f), Mathf.Cos(t * 77f)) * jolt); set("trauma", 0f);
      if (t >= from && i % every == 0) GpuRecord(name + "-" + n++.ToString("000"), true, frame);
      else { Graphics.Card = (m, a, b, c) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public partial class ArenaApp
    {
        internal static int bmkLook;  // 0 none, 1 grizzly, 2 spirit, 3 pack
        internal static float bmkT;
        internal static readonly V2 BmkHome = new V2(700f, 450f);
        internal static readonly float[] BmkEnd = { 0f, 3.9f, 4.4f, 3.7f };
        internal static V2 BmkCamAt(int look, float t) => look == 1 ? new V2(Bk("0 60,2.45 72,3.2 250,3.9 262", t), -46f) : look == 2 ? new V2(Bk("0 60,4.4 66", t), Bk("0 -48,2.3 -48,2.9 -78,4.4 -72", t)) : new V2(Bk("0 72,2.2 86,3 190,3.7 196", t), -46f);
        internal static float BmkZoom(int look, float t) => look == 2 ? Bk("0 1,2.3 1,2.9 .8,4.4 .8", t) : 1f;
        /// when, how hard, which enemies
        internal static readonly float[][][] BmkHits =
        {
            null,
            new[] { new[] { 0.52f, 45f, 0, 1, 2 }, new[] { 0.94f, 45f, 0, 1, 2 }, new[] { 1.62f, 110f, 0, 1, 2 }, new[] { 2.72f, 60f, 0, 1, 2 }, new[] { 2.92f, 60f, 3 }, new[] { 3.22f, 130f, 0, 1, 2, 3 } },
            new[] { new[] { 0.54f, 55f, 0, 1, 2 }, new[] { 0.98f, 55f, 0, 1, 2 }, new[] { 1.66f, 120f, 0, 1, 2 }, new[] { 3.86f, 190f, 0, 1, 2, 3 } },
            new[] { new[] { 0.48f, 35f, 0, 1, 2 }, new[] { 0.80f, 35f, 0, 1, 2 }, new[] { 1.24f, 70f, 1 }, new[] { 1.74f, 140f, 1 }, new[] { 2.62f, 80f, 3 }, new[] { 3.02f, 170f, 3 } },
        };

        static readonly Dictionary<string, KtClip> bmkKeys = new Dictionary<string, KtClip>();
        /// "time value, time value, ..." at `t`.
        static float Bk(string keys, float t)
        {
            if (!bmkKeys.TryGetValue(keys, out var c))
                bmkKeys[keys] = c = new KtClip("u" + keys);
            return c.At(KtUp, t, 0f);
        }

        // --- Where everyone is -------------------------------------------------------------------------------------------------

        internal static V2 BmkYou(int look, float t) => new V2(
            look == 1 ? Bk("0 0,.42 0,.54 20,.84 20,.96 38,1.45 34,1.62 50,2.3 50,2.5 44,2.62 70,3.1 235,3.24 252,3.6 252", t)
            : look == 2 ? Bk("0 0,.44 0,.56 14,.88 14,1 26,1.5 24,1.66 36,3.72 36,3.86 60,4.2 60", t)
            : Bk("0 0,.38 0,.5 24,.72 24,.82 42,1.1 40,1.26 54,2.5 54,2.66 50,2.98 178,3.6 178", t), 0f);

        internal static V2 BmkBearAt(int look, float t, out float face)
        {
            face = 0f;
            if (look == 1)
            {
                face = Bk("0 0,.7 0,1.1 .55,2.2 .55,2.45 0,3.8 0", t);
                return new V2(Bk("0 -8,.8 -8,1.2 40,1.5 44,1.64 62,2.2 62,2.5 44,2.62 72,3.1 246,3.24 258,3.8 258", t), Bk("0 -52,1.2 -62,2.2 -62,2.5 -54,3.8 -50", t));
            }
            if (look == 2)
            {
                face = Bk("0 0,1.9 0,2.15 1.9,2.6 1.9", t);
                return t > 2.62f ? new V2(2000f, 900f) : new V2(Bk("0 30,2 34,2.2 44,2.6 36", t), Bk("0 -74,2 -78,2.2 -80,2.6 -4", t));
            }
            face = Bk("0 .5,.9 .75,1.3 1.0,1.9 1.0,2.15 .28,2.7 .2,3.6 .2", t);
            return new V2(Bk("0 60,.9 82,1.3 84,1.66 88,1.8 96,2.1 96,2.26 88,2.6 206,3.6 206", t), Bk("0 -84,.9 -92,1.3 -92,1.66 -88,1.8 -78,2.26 -78,2.6 -22,3.6 -22", t));
        }

        internal static V2 BmkFoe(int look, int i, float t, out float up)
        {
            up = 0f;
            V2 at = i == 3 ? new V2(look == 1 ? 205f : look == 2 ? 118f : 232f, look == 1 ? 12f : look == 2 ? -52f : -6f) : new V2(i == 1 ? 72f : 66f, (i - 1) * 36f);
            float s = i - 1f;
            if (look == 1)
            {
                if (i < 3)
                {
                    at += new V2(Bk("0 0,.52 0,.62 12,.94 12,1.05 26,1.62 26,1.85 34,2.72 34,3.1 200,3.22 206,3.6 252", t), -s * Bk("0 0,1.62 0,1.8 8,2.6 8,3.1 14", t) * 0.6f + Bk("0 0,.52 0,.6 -9,.94 -9,1.02 6,1.7 2", t));
                    up = Bk("0 0,1.62 0,1.8 30,2 0,2.72 0,2.84 16,3.02 2,3.22 6,3.4 48,3.66 0", t);
                }
                else
                {
                    at += new V2(Bk("0 0,2.92 0,3.1 74,3.22 80,3.6 130", t), 0f);
                    up = Bk("0 0,2.92 0,3.02 12,3.22 4,3.42 54,3.7 0", t);
                }
            }
            else if (look == 2)
            {
                float far = i == 3 ? 0.6f : 1f;
                at += new V2(Bk("0 0,.54 0,.66 16,.98 16,1.1 30,1.66 30,1.9 40,3.1 40,3.3 58,3.86 58,4.2 104", t) * far, Bk("0 0,.54 0,.64 -14,.98 -14,1.08 4,1.66 0", t) * (i == 3 ? 0f : 1f));
                up = Bk("0 0,3.86 0,4.04 44,4.32 0", t) + (i == 3 ? 0f : Bk("0 0,1.66 0,1.84 34,2.06 0", t));
            }
            else if (i == 1)
            {
                at += new V2(Bk("0 0,.48 0,.56 10,.8 10,.9 20,1.24 20,1.7 58,1.86 74", t), Bk("0 0,1.24 0,1.7 -40,1.8 -14,1.95 4", t));
                up = Bk("0 0,1.24 0,1.5 56,1.68 50,1.82 0", t);
            }
            else if (i < 3)
                at += new V2(Bk("0 0,.48 0,.56 10,.8 10,.9 20,1.24 20,1.4 26", t), Bk("0 0,.48 0,.56 -6,.8 -6,.88 5,1.2 0", t) + s * Bk("0 0,1.24 0,1.4 10", t));
            else
                at += new V2(Bk("0 0,2.62 0,2.72 12,3.02 12,3.2 44", t), 0f);
            return at;
        }

        // --- Your body in it (KatanaMoves.cs has the letters) --------------------------------------------------------------------

        static readonly string[] BmkMoves =
        {
            null,
            // Swat, Swat, Maul; Stampede and the double uppercut
            "h 0 15 15 24,.32 15 15 24,.42 -4 25 33,.5 22 12 27,.56 22 -14 21,.68 16 -8 22,.84 13 17 25,1.1 12 16 26,1.4 4 13 55,1.54 6 11 57,1.62 26 9 12,1.9 24 10 12,2.2 15 15 24,2.46 6 15 24,2.62 24 12 16,2.74 6 14 14,2.86 26 11 14,2.98 6 14 14,3.08 18 12 6,3.14 12 13 8,3.24 26 9 38,3.34 14 10 56,3.6 15 14 26"
                + "|l 0 17 -14 24,.4 15 -15 25,.56 12 -17 26,.74 12 -17 26,.84 -4 -25 33,.92 22 -12 27,.98 22 14 21,1.1 16 8 22,1.4 4 -13 55,1.54 6 -11 57,1.62 26 -9 12,1.9 24 -10 12,2.2 17 -14 24,2.46 6 -15 24,2.6 8 -14 14,2.74 26 -11 14,2.86 6 -14 14,2.98 26 -11 14,3.08 18 -12 6,3.14 12 -13 8,3.24 26 -9 38,3.34 14 -10 56,3.6 17 -14 26"
                + "|b 0 0 0,.34 -20 0,.44 -90 0,.6 -90 0,.7 0 0,.84 0 90,1 0 90,1.15 0 0,2.4 0 0,3.08 -180 180,3.36 -180 180,3.6 -360 360|w 0 0,.34 0,.44 42,.54 -40,.68 -34,.84 -46,.96 40,1.1 34,1.35 0,3.8 0|n 0 13,.42 4,.54 26,.84 8,.96 28,1.1 20,1.5 -20,1.62 48,1.9 42,2.2 13,2.44 24,2.6 40,3.08 48,3.2 20,3.34 -18,3.7 12"
                + "|p 0 0,1.4 0,1.52 -12,1.62 10,2 0,2.4 0,2.6 34,3.08 34,3.24 -8,3.5 0|u 0 0,1.36 0,1.5 13,1.62 0,2.5 0,2.6 3,2.7 0,2.8 5,2.9 0,3 5,3.1 0,3.26 9,3.42 0|c 0 4,.42 7,.54 8,.7 6,.84 8,.96 8,1.35 3,1.5 0,1.62 13,1.95 11,2.2 4,2.46 12,2.62 5,3.06 7,3.12 12,3.26 1,3.6 4"
                + "|R 0 -6 8 0,.42 -9 9 0,.56 12 8 0,.84 -8 9 0,1.3 -8 9 0,1.5 -4 8 5,1.62 -10 11 0,2.4 -8 9 0,2.62 -18 7 5,2.74 10 6 2,2.86 -18 7 5,2.98 10 6 2,3.1 -8 9 0,3.7 -6 8 0|L 0 8 -7 0,.42 9 -8 0,.56 -8 -8 0,.84 -9 -9 0,.96 12 -8 0,1.3 8 -9 0,1.5 -4 -8 5,1.62 12 -11 0,2.4 8 -9 0,2.62 10 -6 2,2.74 -18 -7 5,2.86 10 -6 2,2.98 -18 -7 5,3.1 10 -9 0,3.7 8 -7 0"
                + "|e 0 0,.44 0,.47 1,.56 1,.6 0,1.55 0,1.57 1,1.63 1,1.66 0,3.13 0,3.16 1,3.32 1,3.36 0|E 0 0,.86 0,.89 1,.98 1,1.02 0,1.55 0,1.57 1,1.63 1,1.66 0,3.13 0,3.16 1,3.32 1,3.36 0",
            // the spirit's: wider, slower, from the shoulder; the Great Bear
            "h 0 13 15 25,.3 13 15 25,.44 -7 24 36,.52 21 15 30,.6 22 -13 24,.76 14 9 25,1.2 12 16 28,1.44 0 16 55,1.56 2 14 57,1.66 26 9 15,1.95 24 10 15,2.3 14 18 26,2.6 8 20 34,2.9 -2 24 52,3.5 -2 24 52,3.7 -6 22 54,3.86 26 6 18,4.15 24 8 18"
                + "|l 0 15 -14 25,.74 13 -16 26,.88 -7 -24 36,.96 21 -15 30,1.04 22 13 24,1.18 14 -9 25,1.44 0 -16 55,1.56 2 -14 57,1.66 26 -9 15,1.95 24 -10 15,2.3 14 -18 26,2.6 8 -20 34,2.9 -2 -24 52,3.5 -2 -24 52,3.7 -6 -22 54,3.86 26 -6 18,4.15 24 -8 18"
                + "|b 0 0 0,.34 0 0,.46 -90 0,.64 -90 0,.78 0 0,.88 0 90,1.06 0 90,1.2 0 0|w 0 0,.3 0,.44 46,.58 -42,.74 -30,.88 -46,1.02 42,1.2 20,1.4 0,4.4 0|n 0 10,.44 2,.58 22,.88 4,1.02 24,1.54 -18,1.66 40,1.95 34,2.3 6,2.9 -16,3.5 -14,3.72 -24,3.86 44,4.3 36"
                + "|u 0 0,1.4 0,1.54 9,1.66 0,2.5 0,2.9 20,3.5 22,3.7 26,3.86 0|c 0 4,.44 6,.58 7,.88 6,1.02 7,1.5 1,1.66 12,1.95 10,2.3 4,2.9 0,3.7 0,3.86 13,4.3 11|R 0 -6 8 0,.44 -9 9 0,.58 10 8 0,.9 -8 9 0,1.66 -10 11 0,2.4 -6 8 0,2.9 -5 7 6,3.7 -5 7 6,3.86 -10 11 0|L 0 8 -7 0,.44 9 -8 0,.58 -8 -8 0,.9 -9 -9 0,1.02 10 -8 0,1.66 12 -11 0,2.4 8 -7 0,2.9 5 -7 4,3.7 5 -7 4,3.86 12 -11 0"
                + "|e 0 0,.46 0,.49 1,.6 1,.66 0,1.57 0,1.59 1,1.67 1,1.7 0,3.74 0,3.77 1,3.87 1,3.92 0|E 0 0,.9 0,.93 1,1.04 1,1.1 0,1.57 0,1.59 1,1.67 1,1.7 0,3.74 0,3.77 1,3.87 1,3.92 0",
            // the pack's: low and quick; the toss from the floor; the leap and the cross
            "h 0 16 13 21,.3 16 13 21,.38 0 22 30,.45 22 11 27,.51 21 -15 18,.62 15 -9 20,.74 12 16 23,1 13 15 22,1.12 8 14 8,1.2 24 9 20,1.27 20 5 48,1.36 12 6 56,1.6 14 12 26,2.3 15 13 22,2.56 5 16 18,2.7 -2 20 42,2.86 -2 23 46,2.96 20 13 34,3.04 20 -16 16,3.3 18 -14 16,3.6 16 12 22"
                + "|l 0 18 -13 21,.5 12 -16 22,.64 12 -17 23,.7 0 -22 30,.77 22 -11 27,.83 21 15 18,.94 15 9 20,1.1 12 -14 12,1.12 8 -14 8,1.2 24 -9 20,1.27 20 -5 48,1.36 12 -6 56,1.6 16 -12 26,2.3 17 -13 22,2.56 5 -16 18,2.7 -2 -20 42,2.86 -2 -23 46,2.96 20 -13 34,3.04 20 16 16,3.3 18 14 16,3.6 18 -12 22"
                + "|b 0 0 0,.3 0 0,.4 -80 0,.54 -80 0,.64 0 0,.7 0 80,.86 0 80,1 0 0,1.12 -180 180,1.4 -180 180,1.62 -360 360,2.7 -360 360,2.9 -420 420,3.3 -420 420|w 0 0,.3 0,.38 44,.5 -44,.62 -34,.7 -44,.82 44,.96 30,1.12 0,3.8 0"
                + "|n 0 20,.38 12,.5 32,.7 16,.82 34,1.12 44,1.27 -8,1.4 -12,1.7 18,2.3 20,2.56 36,2.7 10,2.88 -10,3.02 40,3.3 34,3.7 20|p 0 0,2.56 0,2.7 12,2.86 4,3 0|u 0 0,1.18 0,1.32 10,1.46 0,2.56 0,2.76 40,2.96 8,3.02 0|c 0 7,.5 9,.7 7,.82 9,1.12 15,1.27 1,1.6 6,2.3 7,2.56 14,2.7 2,2.98 4,3.04 13,3.3 11,3.7 7"
                + "|R 0 -8 8 0,.38 -9 9 0,.5 13 7 0,.7 -8 8 0,1.12 -8 10 0,1.32 -3 7 4,1.46 -7 8 0,2.56 -11 9 0,2.7 -16 7 9,2.9 8 7 8,3.02 -12 10 0|L 0 9 -8 0,.38 10 -8 0,.5 -9 -8 0,.82 13 -7 0,1.12 9 -10 0,1.32 4 -7 6,1.46 8 -8 0,2.56 10 -9 0,2.7 -10 -7 6,2.9 10 -7 9,3.02 13 -10 0"
                + "|e 0 0,.4 0,.43 1,.51 1,.55 0,1.14 0,1.17 1,1.31 1,1.36 0,2.88 0,2.91 1,3.04 1,3.08 0|E 0 0,.72 0,.75 1,.83 1,.87 0,1.14 0,1.17 1,1.31 1,1.36 0,2.88 0,2.91 1,3.04 1,3.08 0",
        };
        static readonly KtClip[] bmkClips = new KtClip[4];

        static float[] BmkPose(float t, float[] v = null)
        {
            var c = bmkClips[bmkLook] ?? (bmkClips[bmkLook] = new KtClip(BmkMoves[bmkLook]));
            v = v ?? new float[KtN];
            for (int k = 0; k < KtN; k++)
                v[k] = c.At(k, t, 0f);
            float breath = Mathf.Sin(t * 5f) * 0.4f;
            v[KtHand + 2] += breath; v[KtLeft + 2] += breath;
            return v;
        }

        bool BmkOn(Player p) => bmkLook > 0 && p != null && p == game.Me && p.Weapon != null && p.Weapon.Id == WeaponId.BearTotem;
        KtBody bmkBody;

        partial void BearMockBody(Player p, ref KtBody body)
        {
            if (!BmkOn(p) || pwSalt != 0)
                return;
            body = bmkBody ?? (bmkBody = new KtBody());
            body.Stepped = true; body.At = juiceClock - 0.05f;  // (its feet are the move's own)
            BmkPose(bmkT, body.Now);
        }

        static readonly float[] BmkBig = { 1f, 1.62f, 1.18f, 1.08f }, BmkClaw = { 1f, 0.8f, 1.15f, 1.55f }, BmkWide = { 1f, 2f, 1.1f, 0.9f };
        static int BmkClaws => bmkLook == 3 ? 3 : 4;

        /// A hand, the way it points, across it and out of its back, in the figure's frame.
        static Vector3 BmkFist(float[] v, int s, out Vector3 way, out Vector3 across, out Vector3 back)
        {
            Vector3 at = KtV(v, s > 0 ? KtHand : KtLeft), sh = new Vector3(0f, 11.5f * s, 31.5f), d = at - sh;
            if (d.magnitude > 27f)
                at = sh + d.normalized * 27f;
            Vector3 elbow = Vector3.Lerp(sh, at, 0.45f) + new Vector3(-3f, 3f * s, -4f) * Mathf.Clamp01(1.3f - d.magnitude / 27f) * 2f;
            way = (at - elbow).normalized;
            float roll = v[s > 0 ? KtBlade : KtBlade + 1] * Mathf.Deg2Rad;
            Vector3 y = Vector3.Cross(Vector3.forward, way);
            y = y.magnitude < 0.15f ? Vector3.up : y.normalized;
            Vector3 z = Vector3.Cross(way, y);
            across = y * Mathf.Cos(roll) + z * Mathf.Sin(roll);
            back = z * Mathf.Cos(roll) - y * Mathf.Sin(roll);
            return at;
        }

        partial void BearMockHands(Player p, ref bool done)
        {
            if (!BmkOn(p) || !WpPose(p.Disp, 1f, "BearPaw", p))
                return;
            done = true;
            var v = BmkPose(bmkT);
            float u = p.Def.BodyR / 18f * MsHeroU, big = BmkBig[bmkLook];
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Rgba fur = bmkLook == 1 ? new Rgba(0.62f, 0.52f, 0.5f) : bmkLook == 2 ? new Rgba(0.95f, 0.9f, 0.85f) : new Rgba(0.8f, 0.74f, 0.7f);
            Rgba horn = bmkLook == 1 ? new Rgba(0.62f, 0.5f, 0.42f) : Rgba.White;
            var spirit = SpiritAmber;
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 at = BmkFist(v, s, out Vector3 way, out Vector3 across, out Vector3 back);
                float roll = v[s > 0 ? KtBlade : KtBlade + 1] * Mathf.Deg2Rad, lit = Mathf.Clamp01(v[s > 0 ? KtCut : TmCut]);
                KtArm(s, at, across, u, dir, side);
                Vector3 paw = at + way * (2.5f * big);
                BmkPart("BearPaw", paw, way, roll, big, 1f, u, dir, side, fur, default(Rgba));
                int n = BmkClaws;
                for (int k = 0; k < n; k++)
                {
                    float f = k - (n - 1) * 0.5f, fan = f * (0.10f + 0.06f * lit);
                    Rgba hot = bmkLook == 2 ? spirit.WithAlpha(1f) : bmkLook == 1 && lit > 0.2f ? new Rgba(1f, 0.45f, 0.2f) : default(Rgba);
                    BmkPart("BearClaw", paw + way * (3.6f * big) + across * (f * 3.1f * big) + back * (1.2f * big), (way + across * fan + back * 0.10f).normalized, roll, BmkWide[bmkLook] * 1.15f, BmkClaw[bmkLook] * (n == 4 && (k == 0 || k == 3) ? 0.86f : 1f), u, dir, side, horn, hot);
                }
            }
            var g = WpFind("BearMask", p.Kit);
            wpTint = Rgba.White;
            BmkPart("BearMask", KtUnturn0(new Vector3(-10.5f, 0f, 31f - v[KtCrouch])), Vector3.right, 0f, 1f, 1f, u, dir, side, bmkLook == 2 ? new Rgba(1.3f, 1.15f, 0.9f) : Rgba.White, default(Rgba));
            WpDone();
        }

        static Vector3 KtUnturn0(Vector3 d) => d;

        void BmkPart(string part, Vector3 at, Vector3 x, float roll, float size, float sx, float u, V2 dir, V2 side, Rgba tint, Rgba hot)
        {
            var g = WpFind(part, wpP.Kit);
            if (g != null)
                wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), Roll = roll, Px = u * size, Sx = sx, A = 1f, Tint = tint, Hot = hot });
        }

        static readonly Rgba SpiritAmber = new Rgba(1f, 0.66f, 0.2f), SpiritHot = new Rgba(1f, 0.93f, 0.72f);

        // --- The Bear -----------------------------------------------------------------------------------------------------------

        /// Its body: reared up by `rear` (rad), its fore paws out by `reach` and up by `lift`, its jaw, running, off the floor by `up`.
        void BmkBearBody(float rear, float reach, float lift, float jaw, float run, float phase, float up, Rgba hot, float tuck = 0f)
        {
            Vector3 hind = V3(-10.6f, 0f, 9f);
            var body = BmBone.Root.Turn(hind, -rear + 0.07f * run * Mathf.Sin(phase * 2f), 0f, 0.05f * run * Mathf.Sin(phase), V3(-4f * Mathf.Sin(Mathf.Max(0f, rear)), 0f, up + 5f * Mathf.Sin(Mathf.Max(0f, rear)) + run * 1.4f * Mathf.Abs(Mathf.Cos(phase))));
            bmHot = hot;
            BmHang("body", body);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, p = phase + (i < 2 ? 0f : 2.6f) + s * 0.35f, st = Mathf.Max(0f, Mathf.Sin(p));
                var j = i < 2 ? bearGait.Fore : bearGait.Hind;
                Vector3 hip = body.At(V3(j.x, s * j.y, j.z)), foot = V3(j.x - Mathf.Cos(p) * 8f * run, s * j.y * 1.1f, 2f + up + st * 3.6f * run);
                if (i < 2 && (rear > 0.05f || reach > 0f))
                    foot = Vector3.Lerp(foot, hip + body.Way(V3(4f + 8f * reach, s * 2f, -5f + 14f * lift)).normalized * 12.6f, Mathf.Clamp01(Mathf.Max(rear * 2.2f, reach)));
                if (tuck > 0f)
                    foot = Vector3.Lerp(foot, hip + V3(i < 2 ? 11f : -11f, s * 1.5f, i < 2 ? -2f : -5f), tuck);
                foot.z = Mathf.Max(2f, foot.z);
                AbLeg(i < 2 ? "foreU" : "hindU", i < 2 ? "foreL" : "hindL", "paw", 6.6f, 6.6f, hip, foot, V3(i < 2 ? -1f : 1f, 0f, 0.1f), 2f, i < 2 ? -0.6f * Mathf.Clamp01(rear) : 0f);
            }
            var neck = body.Turn(V3(8f, 0f, 18f), 0.5f * rear - 0.12f * jaw);
            BmHang("neckF", neck);
            var head = neck.Turn(V3(15f, 0f, 20f), 0.3f * rear - 0.25f * jaw);
            bmHot = jaw > 0.5f && hot.A < 0.01f ? BeastRage : hot;
            BmHang("head", head, 0.5f);
            bmHot = hot;
            BmHang("jaw", head.Turn(V3(17f, 0f, 17.8f), 0.08f + 0.75f * jaw), 0.5f);
            bmHot = default(Rgba);
        }

        partial void BearMockBear(Minion m, float t, ref bool done)
        {
            if (bmkLook == 0)
                return;
            done = true;
            float T = bmkT;
            if (bmkLook == 1)
                BmkBearBody(Bk("0 0,1.2 0,1.46 1.15,1.56 1.2,1.66 -.05,1.9 0,3.12 0,3.26 .7,3.5 0", T), Bk("0 0,1.2 0,1.46 .5,1.6 1,1.75 0,3.1 0,3.24 1,3.5 0", T), Bk("0 0,1.2 0,1.46 1,1.58 .8,1.66 -.3,3.1 0,3.26 1", T),
                    Bk("0 0,1.3 0,1.45 1,1.7 .6,1.9 0,2.3 0,2.45 1,3.3 .8,3.6 0", T), Bk("0 0,.8 0,.9 .7,1.15 .7,1.25 0,2.46 0,2.6 1,3.12 1,3.24 0", T), T * 15f, 0f, default(Rgba));
            else if (bmkLook == 2)
            {
                float turn = Mathf.Clamp01((T - 2.3f) / 0.25f);
                BmkBearBody(Bk("0 0,2.2 0,2.32 .5,2.6 .2", T), Bk("0 0,2.25 0,2.35 1", T), 0.6f, Bk("0 0,.6 0,.8 1,1 0,2.2 0,2.35 1", T), 0f, 0f, Bk("0 0,2.28 0,2.46 26,2.62 20", T), SpiritAmber.WithAlpha(turn), Bk("0 0,2.3 0,2.42 .8", T));
            }
            else
                BmkBearBody(Bk("0 0,1.2 0,1.45 1.15,1.64 1.2,1.78 .05,2.3 0,2.4 .3,2.6 0", T), Bk("0 0,1.2 0,1.45 .3,1.64 .4,1.74 1,1.9 0,2.26 0,2.4 1,2.7 .4", T), Bk("0 0,1.2 0,1.45 1.2,1.64 1.3,1.76 -.4,2.4 .3", T),
                    Bk("0 0,.7 0,.85 1,1 0,1.55 0,1.66 1,1.9 .2,2.2 .2,2.36 1,2.6 1,2.66 .2,2.8 .8,2.9 .2,3.1 1,3.5 0", T), 0f, 0f, Bk("0 0,2.28 0,2.46 30,2.6 3,2.7 2,3.2 0", T), default(Rgba), Bk("0 0,2.28 0,2.38 1,2.54 .9,2.64 0", T));
        }

        // --- What the claws leave ------------------------------------------------------------------------------------------------

        static readonly Rgba TearDark = new Rgba(0.33f, 0.02f, 0.03f), TearRed = new Rgba(0.86f, 0.09f, 0.08f), TearHot = new Rgba(1f, 0.82f, 0.55f), Ivory = new Rgba(1f, 0.97f, 0.88f), PackRed = new Rgba(0.95f, 0.16f, 0.2f);

        Vector3 BmkTip(float t, int s, float f, float u, float more, out float e)
        {
            var v = BmkPose(t, bmkTmp);
            e = Mathf.Clamp01(v[s > 0 ? KtCut : TmCut]);
            Vector3 at = BmkFist(v, s, out Vector3 way, out Vector3 across, out Vector3 back);
            float big = BmkBig[bmkLook];
            return KtAt(v, BmkHome + BmkYou(bmkLook, t), 0f, u, at + way * (6f * big + 10f * BmkClaw[bmkLook] * BmkWide[bmkLook] + more) + across * (f * (4.4f * big)) - back * 1.5f);
        }
        readonly float[] bmkTmp = new float[KtN];

        /// One claw's tear through the air: from its tip `life` s back along its path, `wide` px at its middle, sharp at both ends, ragged by `rag`.
        void BmkTear(int s, float f, float u, float life, float wide, float more, Rgba col, float alpha, float rag, int seed)
        {
            const int n = 34;
            Vector3 l = Vector3.zero, r = l, was = l, across = l;
            float before = 0f;
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n, at = bmkT - life * (1f - k);
                Vector3 q = BmkTip(at, s, f, u, more, out float e), next = BmkTip(at + 0.004f, s, f, u, more, out _);
                float taper = Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.04f + 0.9f * k)), 0.8f), a = alpha * e * Mathf.Clamp01(k * 2.2f);
                float w = wide * 0.5f * taper * (1f + rag * EfNoise(seed + (int)(at * 240f)));
                Vector3 d = next - q;
                if (d.sqrMagnitude > 1e-4f)
                {
                    Vector3 o = EfAcross(d);
                    across = Vector3.Dot(o, across) < 0f ? -o : o;
                }
                Vector3 c = EfCam(q), h = across * w;
                if (i > 0 && a + before > 0.01f)
                {
                    EfSliceAt(new V2(q.x, q.y));
                    Color ca = EfInk(col.WithAlpha(before)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; before = a; was = q;
            }
        }

        static float Bup(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        /// Four furrows torn in the floor from `at` along `ang`, `len` px, `a` s ago.
        void BmkFurrows(V2 at, float ang, float len, float a, float spread, Rgba heat, int claws = 4)
        {
            if (a < 0f || a > 1.7f)
                return;
            float cool = Mathf.Clamp01(1f - a / 0.55f), left = Mathf.Clamp01((1.7f - a) / 0.5f), grow = Bup(a / 0.1f);
            V2.Axes(ang, out V2 along, out V2 across);
            EfDown();
            for (int k = 0; k < claws; k++)
            {
                float f = k - (claws - 1) * 0.5f, L = len * (1f - 0.13f * Mathf.Abs(f)) * grow;
                for (int pass = 0; pass < (cool > 0.01f ? 3 : 2); pass++)  // the lip thrown up, the groove, its heat
                {
                    const int n = 16;
                    V2 l = V2.Zero, r = V2.Zero;
                    SetColor(pass == 0 ? new Rgba(0.56f, 0.56f, 0.6f, 0.6f * left) : pass == 1 ? new Rgba(0.05f, 0.045f, 0.05f, 0.95f * left) : heat.WithAlpha(0.95f * cool));
                    for (int i = 0; i <= n; i++)
                    {
                        float x = (float)i / n, w = 3.6f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.06f + 0.94f * x)), 0.7f) * (1f + 0.22f * EfNoise(k * 53 + i * 11));
                        w = Mathf.Max(0f, w) * (pass == 0 ? 1.55f : pass == 1 ? 1f : 0.45f);
                        V2 q = at + across * (f * spread * (1f + 0.3f * x) + 1.5f * Mathf.Sin(x * 7f + k * 2.1f) - (pass == 0 ? 0.8f : 0f)) + along * (L * x);
                        V2 q0 = q + across * w, q1 = q - across * w;
                        if (i > 0)
                            Quad(l, q0, q1, r);
                        l = q0; r = q1;
                    }
                }
            }
            EfUp();
        }

        /// A slam: dust rolling out, stones up, a low wave.
        void BmkSlam(V2 at, float r, float a, Rgba col, bool glow, int seed)
        {
            if (a < 0f || a > 0.9f)
                return;
            float u = Mathf.Clamp01(a / 0.32f), fade = 1f - u;
            if (glow)
            {
                EfPuff(at, 6f, r * (0.4f + 0.4f * Bup(u)), col.WithAlpha(0.55f * fade * fade));
                return;
            }
            if (u < 1f)
            {
                EfWave(at, r * Bup(u), 22f * fade + 3f, col.WithAlpha(0.75f * fade));
                EfWave(at, r * 0.8f * Bup(u), 10f * fade + 2f, Rgba.White.WithAlpha(0.6f * fade));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.85f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.3f + 0.75f * Bup(v))), 5f + 12f * v, r * (0.13f + 0.14f * v), new Rgba(0.5f, 0.47f, 0.45f, 0.34f * (1f - v)));
            }
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + EfNoise(seed + i * 3), v = a / (0.5f + 0.2f * EfNoise(seed + i * 11));
                if (v < 1f)
                {
                    V2 q = at + V2.FromAngle(g) * (r * (0.2f + (0.7f + 0.3f * EfNoise(seed + i)) * v));
                    EfShard(EfV(q, 2f + 4f * (28f + 14f * EfNoise(seed + i * 9)) * v * (1f - v)), 4.2f + 1.6f * EfNoise(seed + i * 17), a * 14f + i, new Rgba(0.4f, 0.4f, 0.44f), 0.55f);
                }
            }
        }

        /// A slash hanging in the air over a hit: `n` torn lines at angle `tilt` up the screen, `len` long.
        void BmkGash(V2 at, float z, float tilt, float len, float a, float life, int n, float gap, float wide, Rgba outer, Rgba core, bool glow)
        {
            if (a < 0f || a > life)
                return;
            float grow = Bup(a / 0.05f), fade = Mathf.Clamp01((life - a) / (life * 0.6f)), thin = 0.35f + 0.65f * fade;
            Vector3 mid = EfCam(EfV(at, z)), d = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f), o = new Vector3(-d.y, d.x, 0f);
            EfSliceAt(at + new V2(0f, 26f));
            for (int k = 0; k < n; k++)
            {
                float f = k - (n - 1) * 0.5f, L = len * (1f - 0.12f * Mathf.Abs(f));
                for (int pass = glow ? 2 : 0; pass < (glow ? 3 : 2); pass++)
                {
                    float w = wide * thin * (pass == 0 ? 1.5f : pass == 1 ? 0.7f : 3f);
                    Rgba c = (pass == 1 ? core : outer).WithAlpha((pass == 2 ? 0.28f : 0.96f) * fade);
                    Color ink = EfInk(c);
                    Vector3 p = Vector3.zero; float pw = 0f;
                    const int m = 12;
                    for (int i = 0; i <= m; i++)
                    {
                        float x = -1f + 2f * grow * i / m, bow = (1f - x * x) * len * 0.1f, ww = w * 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.7f) * (1f + (pass < 2 ? 0.28f : 0f) * EfNoise(k * 13 + i * 5));
                        Vector3 q = mid + d * (x * L * 0.5f) + o * (f * gap + bow);
                        if (i > 0)
                            EfQuadCam(p + o * pw, q + o * ww, q - o * ww, p - o * pw, ink, ink, ink, ink);
                        p = q; pw = ww;
                    }
                }
            }
        }

        void BmkSpray(V2 at, float z, float ang, float a, int seed, int n = 11)
        {
            float u = a / 0.45f;
            if (a < 0f || u > 1f)
                return;
            for (int i = 0; i < n; i++)
            {
                float g = ang + 0.8f * EfNoise(seed + i), far = (26f + 44f * (0.5f + 0.5f * EfNoise(seed + i * 3))) * Bup(u), up = z + 60f * u * (0.6f + 0.4f * EfNoise(seed + i * 7)) - 95f * u * u;
                if (up > 0f)
                    EfBall(at + V2.FromAngle(g) * far, up, 2.7f * (1f - 0.6f * u), new Rgba(0.78f, 0.04f, 0.08f), 7);
            }
        }

        partial void BearMockFx(bool glow)
        {
            if (bmkLook == 0 || !Ef3D || game.Me == null)
                return;
            float t = bmkT, u = game.Me.Def.BodyR / 18f * MsHeroU;
            V2 you = BmkHome + BmkYou(bmkLook, t);
            if (bmkLook == 2 && !glow)
                BmkSpirit(t, u, you);
            EfBegin(you);
            int n = BmkClaws;
            for (int s = 1; s >= -1; s -= 2)
                for (int k = 0; k < n; k++)
                {
                    float f = k - (n - 1) * 0.5f; int seed = k * 101 + s * 17;
                    if (bmkLook == 1)
                    {
                        if (glow) BmkTear(s, f, u, 0.11f, 20f, 5f, new Rgba(1f, 0.35f, 0.12f), 0.24f, 0f, seed);
                        else
                        {
                            BmkTear(s, f, u, 0.15f, 13f, 5f, TearDark, 0.92f, 0.45f, seed);
                            BmkTear(s, f, u, 0.13f, 8.5f, 5f, TearRed, 0.96f, 0.35f, seed + 3);
                            BmkTear(s, f, u, 0.08f, 4.2f, 5f, TearHot, 1f, 0.15f, seed + 5);
                        }
                    }
                    else if (bmkLook == 3)
                    {
                        if (glow) BmkTear(s, f, u, 0.12f, 13f, 9f, PackRed, 0.3f, 0f, seed);
                        else
                        {
                            BmkTear(s, f, u, 0.17f, 9f, 9f, PackRed, 0.9f, 0.1f, seed);
                            BmkTear(s, f, u, 0.15f, 5.4f, 9f, Ivory, 1f, 0f, seed);
                        }
                    }
                    else if (glow)
                        BmkTear(s, f, u, 0.12f, 14f, 5f, SpiritAmber, 0.4f, 0f, seed);
                }
            EfEnd();

            V2 h = BmkHome;
            if (bmkLook == 1)
            {
                BmkAt(h + new V2(86f, 2f), () => { BmkGash(h + new V2(84f, 0f), 26f, -0.35f, 96f, t - 0.5f, 0.24f, 4, 13f, 8f, TearRed, TearHot, glow); BmkGash(h + new V2(98f, 0f), 26f, MathX.Pi + 0.35f, 96f, t - 0.92f, 0.24f, 4, 13f, 8f, TearRed, TearHot, glow); });
                BmkAt(h + new V2(92f, 0f), () => {
                    if (!glow) { BmkFurrows(h + new V2(78f, 13f), 0.12f, 88f, t - 1.62f, 9f, new Rgba(1f, 0.42f, 0.12f)); BmkFurrows(h + new V2(78f, -13f), -0.12f, 88f, t - 1.62f, 9f, new Rgba(1f, 0.42f, 0.12f)); BmkFurrows(h + new V2(86f, -44f), 0.55f, 60f, t - 1.66f, 9f, new Rgba(1f, 0.42f, 0.12f)); }
                    BmkSlam(h + new V2(94f, 0f), 98f, t - 1.62f, new Rgba(1f, 0.66f, 0.36f), glow, 5); BmkSlam(h + new V2(106f, -34f), 66f, t - 1.66f, new Rgba(1f, 0.66f, 0.36f), glow, 41); });
                for (int k = 0; k < 7; k++)  // the stampede's dust and torn floor
                {
                    float at = 2.6f + k * 0.075f, a = t - at; if (a < 0f || a > 0.7f) continue;
                    V2 q = h + BmkYou(1, at), b = h + BmkBearAt(1, at, out _); int kk = k;
                    BmkAt(q, () => { if (!glow) for (int i = 0; i < 4; i++) { V2 c = (i < 2 ? q : b) + new V2(-14f - 26f * Bup(a / 0.7f), (i % 2 == 0 ? 9f : -9f) + 5f * EfNoise(kk * 9 + i)); EfPuff(c, 5f + 14f * a, 9f + 16f * a, new Rgba(0.5f, 0.47f, 0.45f, 0.4f * (1f - a / 0.7f))); } });
                }
                if (!glow) BmkAt(h + new V2(160f, 0f), () => { for (int k = 0; k < 4; k++) { float at = 2.64f + k * 0.12f; BmkFurrows(h + BmkYou(1, at) + new V2(12f, k % 2 == 0 ? 10f : -10f), 0f, 26f, t - at, 5f, new Rgba(1f, 0.42f, 0.12f), 3); BmkFurrows(h + BmkBearAt(1, at, out _) + new V2(14f, k % 2 == 0 ? 9f : -9f), 0f, 24f, t - at, 5f, new Rgba(1f, 0.42f, 0.12f), 3); } });
                BmkAt(h + new V2(300f, 0f), () => { BmkGash(h + new V2(302f, 0f), 40f, 1.35f, 120f, t - 3.2f, 0.3f, 4, 16f, 9f, TearRed, TearHot, glow); BmkSlam(h + new V2(288f, 0f), 62f, t - 3.2f, new Rgba(1f, 0.66f, 0.36f), glow, 77); });
            }
            else if (bmkLook == 3)
            {
                BmkAt(h + new V2(86f, 2f), () => { BmkGash(h + new V2(82f, 0f), 24f, -0.45f, 104f, t - 0.46f, 0.22f, 3, 11f, 6f, PackRed, Ivory, glow); BmkGash(h + new V2(92f, 0f), 24f, MathX.Pi + 0.45f, 104f, t - 0.78f, 0.22f, 3, 11f, 6f, PackRed, Ivory, glow); BmkGash(h + new V2(96f, 0f), 40f, 1.45f, 110f, t - 1.22f, 0.26f, 3, 12f, 6.5f, PackRed, Ivory, glow); });
                BmkAt(h + new V2(130f, -26f), () => { BmkGash(h + new V2(128f, -40f), 48f, -1.1f, 86f, t - 1.72f, 0.24f, 4, 12f, 7f, PackRed, TearHot, glow); BmkSlam(h + new V2(144f, -4f), 66f, t - 1.82f, new Rgba(1f, 0.72f, 0.5f), glow, 9); });
                BmkAt(h + new V2(226f, -8f), () => { BmkSlam(h + new V2(226f, -10f), 56f, t - 2.6f, new Rgba(1f, 0.72f, 0.5f), glow, 23); });
                BmkAt(h + new V2(246f, 0f), () => { BmkGash(h + new V2(246f, 0f), 30f, 0.72f, 158f, t - 2.98f, 0.42f, 3, 14f, 9f, PackRed, Ivory, glow); BmkGash(h + new V2(246f, 0f), 30f, MathX.Pi - 0.72f, 158f, t - 3.02f, 0.40f, 3, 14f, 9f, PackRed, Ivory, glow); if (!glow) BmkFurrows(h + new V2(200f, 0f), 0f, 76f, t - 3.02f, 8f, PackRed, 3); });
            }
            else
            {
                BmkAt(h + new V2(92f, 0f), () => { BmkGash(h + new V2(90f, 0f), 28f, -0.3f, 128f, t - 0.53f, 0.3f, 4, 16f, 9f, SpiritAmber, SpiritHot, glow); BmkGash(h + new V2(104f, 0f), 28f, MathX.Pi + 0.3f, 128f, t - 0.97f, 0.3f, 4, 16f, 9f, SpiritAmber, SpiritHot, glow);
                    if (!glow) { BmkFurrows(h + new V2(76f, 24f), 0.1f, 96f, t - 1.66f, 11f, SpiritAmber); BmkFurrows(h + new V2(76f, -24f), -0.1f, 96f, t - 1.66f, 11f, SpiritAmber); }
                    BmkSlam(h + new V2(104f, 0f), 112f, t - 1.66f, SpiritAmber, glow, 5); });
                float aura = Bk("0 0,2.6 0,2.9 1,4.15 1,4.4 0", t);
                if (glow && aura > 0.02f)
                    BmkAt(you, () => { EfPuff(you + new V2(-26f, -4f), 62f, 74f, SpiritAmber.WithAlpha(0.42f * aura)); EfPuff(you + new V2(6f, -4f), 108f, 52f, SpiritAmber.WithAlpha(0.3f * aura)); });
                BmkAt(you, () => {
                    float j = t - 2.6f;  // it goes into you
                    if (j > 0f && j < 0.5f) { float f = 1f - j / 0.5f; if (glow) { EfPillar(you, 90f * f, 190f, SpiritAmber.WithAlpha(0.8f * f)); EfPuff(you, 30f, 70f, SpiritAmber.WithAlpha(0.7f * f)); } else EfWave(you, 96f * Bup(j / 0.4f), 26f * f, SpiritAmber.WithAlpha(0.85f * f)); }
                    for (int k = 0; k < 4; k++)  // the roar
                    { float r = t - 3.1f - k * 0.09f; if (r > 0f && r < 0.5f && !glow) { float f = 1f - r / 0.5f; EfWave(you, 40f + 190f * Bup(r / 0.5f), 30f * f, SpiritAmber.WithAlpha(0.7f * f), 40, -0.75f, 1.5f, 0.35f, 26f); } }
                    if (!glow && t > 2.7f && t < 4.4f) for (int i = 0; i < 14; i++) { float a = (t * (0.7f + 0.2f * EfNoise(i)) + i * 0.37f) % 1f; EfShard(EfV(you + V2.FromAngle(i * 2.4f + t) * (22f + 18f * EfNoise(i * 3)), 8f + 100f * a), 3f * (1f - a), t * 6f + i, SpiritHot, 0.5f); } });
                BmkAt(h + new V2(140f, 0f), () => { if (!glow) { BmkFurrows(h + new V2(112f, 34f), 0.14f, 150f, t - 3.86f, 15f, SpiritAmber); BmkFurrows(h + new V2(112f, -34f), -0.14f, 150f, t - 3.86f, 15f, SpiritAmber); } BmkSlam(h + new V2(150f, 0f), 165f, t - 3.86f, SpiritAmber, glow, 61); });
            }
            foreach (var hit in BmkHits[bmkLook])
            {
                float a = t - hit[0]; if (a < 0f || a > 0.45f || glow) continue;
                for (int k = 2; k < hit.Length; k++) { V2 at = h + BmkFoe(bmkLook, (int)hit[k], hit[0], out float up); int seed = (int)(hit[0] * 100f) + k * 19; BmkAt(at, () => BmkSpray(at, 22f + up, 0f, a, seed)); }
            }
        }

        void BmkAt(V2 at, Action draw)
        {
            EfBegin(at);
            draw();
            EfEnd();
        }

        // --- The spirit ------------------------------------------------------------------------------------------------------------

        void BmkSpirit(float t, float u, V2 you)
        {
            float great = Bk("0 0,2.6 0,2.9 1,4.15 1,4.4 0", t);
            var v = BmkPose(t);
            if (great < 0.02f)
                for (int s = 1; s >= -1; s -= 2)  // a giant paw and its forearm round each hand as it strikes
                {
                    float show = s > 0 ? Bk("0 0,.36 0,.46 1,.62 1,.78 0,1.4 0,1.52 1,1.72 1,1.95 0", t) : Bk("0 0,.8 0,.9 1,1.06 1,1.22 0,1.4 0,1.52 1,1.72 1,1.95 0", t);
                    if (show < 0.03f)
                        continue;
                    Vector3 at = BmkFist(v, s, out Vector3 way, out Vector3 across, out Vector3 back), sh = new Vector3(-10f, 20f * s, 46f);
                    Vector3 hand = at * 1.25f + way * 26f; hand.z = Mathf.Max(12f, at.z * 1.1f);
                    BmkGhostPaw(you, u, hand, sh, (hand - sh).normalized, v[s > 0 ? KtBlade : KtBlade + 1] * Mathf.Deg2Rad, 3.3f, 0.62f * show, 700 + s);
                }
            else  // the Great Bear, standing over you
            {
                if (!MsThingBegin(9470, you + new V2(8f, -4f), 0f, 3.1f * (0.6f + 0.4f * great), SpiritHot, 46f, 1 + (int)(t * 60f), 0.5f * great))
                    return;
                if (BmAb("Bear"))
                {
                    bmTint = new Rgba(3f, 1.75f, 0.5f);
                    BmkBearBody(Bk("0 1,2.6 .7,3 1.1,3.7 1.25,3.86 .25,4.4 .2", t), Bk("0 .3,3.6 .4,3.74 .6,3.86 1", t), Bk("0 1,3.1 1.2,3.74 1.4,3.86 -.5", t), Bk("0 0,3 0,3.12 1,3.5 1,3.62 .2,3.74 1", t), 0f, 0f, 0f, SpiritAmber.WithAlpha(0.8f));
                    bmTint = Rgba.White;
                }
                MsThingEnd();
            }
        }

        void BmkGhostPaw(V2 you, float u, Vector3 hand, Vector3 shoulder, Vector3 way, float roll, float big, float alpha, int id)
        {
            var paw = WpFind("BearPaw", Kit.Summoner); var claw = WpFind("BearClaw", Kit.Summoner);
            if (paw == null || claw == null || !MsThingBegin(9400 + id, you, 0f, u, SpiritHot, 80f, 1 + (int)(bmkT * 60f), alpha))
                return;
            msGloss = 0.6f;
            MsLimb(shoulder, hand - way * 12f, 9f, 11f, new Rgba(1f, 0.6f, 0.18f), 12);
            WpDraw(new WpItem { G = paw, Roll = roll, Sx = 1f, Tint = new Rgba(3f, 1.75f, 0.5f), Hot = SpiritAmber.WithAlpha(0.7f) }, hand, way, big);
            Vector3 y = Vector3.Cross(Vector3.forward, way).normalized, z = Vector3.Cross(way, y), across = y * Mathf.Cos(roll) + z * Mathf.Sin(roll), back = z * Mathf.Cos(roll) - y * Mathf.Sin(roll);
            for (int k = 0; k < 4; k++)
            {
                float f = k - 1.5f;
                WpDraw(new WpItem { G = claw, Roll = roll, Sx = 1.15f, Tint = Rgba.White, Hot = SpiritHot.WithAlpha(1f) }, hand + way * (3.6f * big) + across * (f * 3f * big) + back * (1.1f * big), (way + across * (f * 0.12f)).normalized, big * 0.95f);
            }
            MsThingEnd();
        }
    }
}
