using System;
using System.Reflection;
using Arena;

// The skill rewards (Docs/SkillRewards.md, Game/SkillLook.cs), staged on a clean floor; mode hud, wave 7, 2 players.
//   SKILL=dodge,<s>    your perfect dodge that long ago: the split afterimage, you a dash away.
//   SKILL=counter,<s>  your counter hit on a glowing shooter that long ago.
//   SKILL=open         a Grunt, a Thug and the Warden's size left open by a perfect parry.
//   FLOW=<0-100>[,<seen>]  the Flow bar's fill (and the part a hit just took, still lingering); works with any hud shot.
//   GRADE=C|B|A|S|Flawless  your grade on the Wave cleared card, its banner and report (with WAVECLEARED=beaten; WCINTRO=1.6 the banner, WCREPORT=1 the report).
static partial class Shot {
  /// GRADE: the wave report's grades (Shot.cs, WAVECLEARED).
  static void GradeScene(WaveSummary rep) {
    string grade = Environment.GetEnvironmentVariable("GRADE");
    if (grade == null) return;
    int k = 0;
    foreach (var l in rep.Lines)
      l.Grade = l.Id == me.Id ? (BossGrade)Enum.Parse(typeof(BossGrade), grade) : k++ == 0 ? BossGrade.B : BossGrade.Flawless;
  }

  static void SkillScene() {
    var gm = host.Game;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    string flow = Environment.GetEnvironmentVariable("FLOW");
    if (flow != null) {
      var fp = flow.Split(',');
      me.Flow = me.FlowSeen = float.Parse(fp[0], inv);
      if (fp.Length > 1) me.FlowSeen = float.Parse(fp[1], inv);
    }
    string s = Environment.GetEnvironmentVariable("SKILL");
    if (s == null) return;
    var parts = s.Split(',');
    float t = parts.Length > 1 ? float.Parse(parts[1], inv) : 0f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    foreach (var e in gm.Enemies.Values) e.Pos = e.Disp = new V2(1500f, 950f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 900f);
    Func<EnemyType, V2, Enemy> put = (type, at) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.FireT = 99f; e.Facing = (float)Math.PI;
      return e;
    };
    V2 home = new V2(560f, 420f);
    me.InvulnT = 0f; me.Aim = 0f; me.LevelFlash = 0f;
    if (parts[0] == "dodge") {
      me.Pos = me.Disp = home + new V2(0f, -Game.DodgeDist);
      gm.Effects.Add(new Effect { Kind = FxKind.PerfectDodge, Pos = home, Pos2 = new V2(me.Id, 0f), Color = me.Def.Color, T = t, Dur = Game.PerfectDodgeFxTime });
    } else if (parts[0] == "counter") {
      me.Pos = me.Disp = home + new V2(-130f, 0f);
      var e = put(EnemyType.Grunt, home);
      e.Dazed = true; e.Hp = e.MaxHp * 0.7f;
      gm.Effects.Add(new Effect { Kind = FxKind.CounterHit, Pos = home, Pos2 = new V2(me.Id, 0f), Color = me.Def.Color, Radius = e.Radius, T = t, Dur = Game.CounterFxTime });
    } else {
      me.Pos = me.Disp = home + new V2(-130f, 0f);
      put(EnemyType.Grunt, home + new V2(0f, -50f)).Open = true;
      put(EnemyType.Thug, home + new V2(30f, 50f)).Open = true;
      put(EnemyType.Brute, home + new V2(130f, 0f)).Open = true;
    }
  }
}
