using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MELEECLIP=<WeaponId>,<from frame>,<to frame>[,<every>]: you with that weapon, Fire held, three grunts in front of you, the real game run from its first
// swing; each frame (60 a second) as it goes to the graphics card: x-000.gpu, ... (GPU=1 VIEW=3d; melee.sh runs it, draws them and lays them side by side).
//   MELEEFOE=<EnemyType> (default Grunt), MELEEHP=<health> (default: they don't die), MELEEAIM=<deg>, MELEEZOOM=<z> (default 2.6)
//   MELEEALT=<frame> (the weapon's Alt pressed then), MELEEDIST=<px> (how far the grunts are: 64, a gun's 150), MELEEWALL=<px> (a wall this far behind them), MELEEBLAST=<frame> (a barrel goes off by them then; no Fire), MELEEHOLD=<frames> (then Fire is let go: a charge)
//   MELEEDODGE=<frame>,<deg> (you Dodge that way then; no Fire; MELEEDIST=900 keeps the grunts out of the picture)
//   MELEEFREE=1 (the grunts stay where they're knocked and the picture goes with you: an Alt that carries you)
//   MELEELOOK=<step>,<flinch>,<kill 0-2>[,<flow 0-1>] (Bodies.cs: how far you step, how far they tip, how a kill ends; MeleeFlow.cs: the moves run
//   into each other; default 1,1,2,1; 0,0,0: as before)
static partial class Shot {
  static bool MeleeClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("MELEECLIP"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); var w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), q[0], true)); int from = int.Parse(q[1]), to = int.Parse(q[2]), every = q.Length > 3 ? int.Parse(q[3]) : 1;
    var look = var_("MELEELOOK", "1,1,2").Split(','); var st = BindingFlags.NonPublic | BindingFlags.Static; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    typeof(ArenaApp).GetField("lungeK", st).SetValue(null, F(look[0])); typeof(ArenaApp).GetField("flinchK", st).SetValue(null, F(look[1])); typeof(ArenaApp).GetField("killLook", st).SetValue(null, int.Parse(look[2])); ArenaApp.MeleeFlowOff = look.Length > 3 && look[3] == "0";
    float hp = F(var_("MELEEHP", "0")), aim = F(var_("MELEEAIM", "0")) * MathX.Pi / 180f, zoom = F(var_("MELEEZOOM", "2.6"));
    var type = (EnemyType)Enum.Parse(typeof(EnemyType), var_("MELEEFOE", "Grunt"), true);
    var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f), ahead = V2.FromAngle(aim);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = aim; me.Combo = 0; me.FireCd = 0f;
    float dist = F(var_("MELEEDIST", w.Melee ? "64" : "150")); bool free = var_("MELEEFREE", "0") == "1"; V2 eye = home; int alt = int.Parse(var_("MELEEALT", "-99")), hold = int.Parse(var_("MELEEHOLD", "99999")), blast = int.Parse(var_("MELEEBLAST", "-99"));
    if (var_("MELEEWALL", "") != "") {
      float gap = F(var_("MELEEWALL", "45"));
      g.Layout = Layouts.Add("Wall", "", EdgeGates.Open, new List<Solid> { new Solid { Pos = home + new V2(dist + gap + 25f, 0f), HW = 25f, HH = 150f } }, new List<LayoutCrate>());
    }
    var foes = new Dictionary<Enemy, V2>();
    float fan = (float)Math.Asin(Math.Min(1f, 33.5f / dist)); foreach (float a in new[] { -fan, 0f, fan }) {
      V2 at = home + V2.FromAngle(aim + a) * dist; var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; if (hp > 0f) e.Hp = e.MaxHp = hp; else e.Hp = e.MaxHp = 1e6f; foes[e] = at;
    }
    { V2 far = new V2(1500f, 80f); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, far, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = far; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = far; }  // (the wave goes on)
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); int n = 0;
    Input.mousePosition = new Vector3(640f, 360f, 0f);
    for (int i = -30; i < to; i++) {
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp;
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes.Keys) { e.FireT = 99f; if (hp <= 0f) { e.Hp = e.MaxHp; if (!free || i < alt) e.Pos += (foes[e] - e.Pos) * 0.05f; } }
      if (w.Melee || blast >= 0) g.Bullets.Clear();
      if (i == blast) typeof(Game).GetMethod("ExplodeBarrel", inst).Invoke(g, new object[] { new Prop { Pos = home + ahead * (dist + F(var_("MELEEBLASTAT", "-30"))), LitBy = me.Id } });
      g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); var dq = var_("MELEEDODGE", "-99,0").Split(','); int dodge = int.Parse(dq[0]), now = i; V2 dway = V2.FromAngle(F(dq[1]) * MathX.Pi / 180f);
      HostInput = () => dodge > -99 ? new PlayerInput { AimAt = home + ahead * 220f, Move = now >= dodge - 8 && now < dodge + 9 ? dway : V2.Zero, Dodge = now == dodge, DodgeHeld = now == dodge } : new PlayerInput { AimAt = (free ? me.Pos : home) + ahead * 220f, Fire = i >= 0 && i < hold && blast < 0, WeaponAction = i == alt };
      Step(host); me.Disp = me.Pos; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", (dodge > -99 ? me.Disp : free ? eye += (me.Disp - eye) * 0.12f : home) + (dodge > -99 ? V2.Zero : ahead * (w.Melee ? 34f : dist * 0.6f))); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) GpuRecord(name + "-" + n++.ToString("000"), true, frame);
      else { Graphics.Card = (m, a, b, c) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames, home {1} {2} you {3} {4}", n, home.X, home.Y, me.Pos.X, me.Pos.Y);
    Environment.Exit(0); return true;
  }
}
