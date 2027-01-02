using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Elementalist's Wind Clash (Docs/WindClashRework.md): two stances, each a chain of four, and the switch between them is a move of its own.
    ///   Fire, held, plays the next step of the stance you're in (Player.WcStance; the step in Player.Combo's low 3 bits, a count above them, as the Halberd):
    ///     Gust (0), close: Twin Palms, Scythe Kick, Updraft (throws them up) and Point Blank (throws them back, stunned). Its hits daze (Daze.cs).
    ///     Whirl (1), medium areas: Drag Wind (pulls them in), Wind Wheel (two turns), Twister (stands ahead and spins them off their feet) and Downburst (flattens
    ///     everyone round you, stunned).
    ///     The next step counts once the last has played (Move.Len); WcChainWindow after it without one, the chain starts over (TwinBlades.cs runs Combo's clock).
    ///     Raising the parry starts it over and takes back what hasn't begun (ResetWindChain).
    ///   Alt (one tap of the weapon-action key, Msg.WeaponDash WeaponAlt.WcStance) changes stance with a move, each every WcAltCd s:
    ///     Tailwind, into Whirl: a dash through them that sets everyone it passes down round where you stop.
    ///     Thunderclap, into Gust: claps everyone round you into a stunned knot before you, and bursts small shots on their way in.
    ///     While that one cools down the stance changes without it. Heavies and bosses are hurt but not moved.
    ///   Each blow (WindClashMotion.Blow) starts from where you are and face when it begins, and hits an enemy once (the Twister four times): TickWindClashes.
    ///   Extra projectiles: +20% damage and 10% more size each. Homing Rounds make every move bigger (AreaDesc). Gale Force (Rare card): 20% farther, shoves 30% harder.
    ///   Each move is one effect (FxKind.WindStep: Radius = id * 100 + the move, Pos2 = WcUnit px along the aim x its size, Dur = its length + WcFxTail) and each enemy
    ///   struck another (WindHit: Pos2 = (id, the move, + WcHitMore: not the first), Radius the way it went): Game/WindClashLook.cs, Game/Views/Models/WindClashMoves.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WindClashDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = 0.34f, Reach = 150f, BotRange = 95f,
            Id = WeaponId.WindClash, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 3, Sound = Sfx.None,
            BotAlt = WindClashBotAlt,
            Name = "Wind Clash",
            Desc = "Primary Fire: Hold for a chain of four by stance. Gust strikes whoever is within arm's reach, throws them up, then back. Whirl pulls in and spins the crowd round you, then flattens it.\n\nAlternative Fire: Change stance with a move. Tailwind dashes through enemies and leaves them round you, Thunderclap claps them into a stunned knot in front of you (4 s each).",
            ExtraDesc = "+20% damage and every move 10% bigger",
            AreaDesc = "every move is 25% bigger",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef WindClashCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.WindClash }, MaxStacks = 2, Name = "Gale Force", Desc = "Wind Clash's moves reach 20% farther, and shove 30% harder",
            Apply = s => { s.WcReachMult += 0.2f; s.WcShoveMult += 0.3f; } };

        public const float WcChainWindow = 0.9f, WcFxTail = 1f, WcAltCd = 4f, WcSwitchGap = 0.25f, WcBaseInterval = 0.34f, WcUnit = 100f;
        public const float WcPullStop = 40f, WcSlide = 0.3f, WindCatchTime = 0.3f;  // Drag Wind leaves them this far out; how long a throw takes to travel
        public const byte WcHitMore = 20;  // WindHit's code: not the first that blow struck
        public static readonly string[] WcStanceNames = { "Gust", "Whirl" };
        public static readonly Rgba WcColor = new Rgba(0.56f, 0.89f, 0.95f);

        /// Someone going round in a Twister: where it stood, and its place in the wind.
        struct WcRider { public int Id; public V2 Stand; public float R0, A0, R1; }

        class WindBlow
        {
            public int Owner;
            public WindClashMotion.Move Move;
            public WindClashMotion.Blow Blow;
            public float Wait, Age, Rate, Mult, Scale, Aim;  // Age: s of the move since it began
            public bool On, Struck;
            public V2 O;
            public int Used, Ticks;                          // the spots taken, a bit each; the Twister's hits so far
            public readonly HashSet<int> Hit = new HashSet<int>();
            public readonly List<WcRider> Riders = new List<WcRider>();
        }

        struct WindCue { public int Owner; public float Wait; public Sfx Sound; }

        readonly List<WindBlow> windBlows = new List<WindBlow>();
        readonly List<WindCue> windCues = new List<WindCue>();
        readonly List<Enemy> wcGot = new List<Enemy>();
        readonly List<int> wcShots = new List<int>();

        /// The size of this player's moves: Homing Rounds' area, extra projectiles and Gale Force.
        float WcScale(Player p) => AreaMult(p) * (1f + 0.1f * ExtraShots(p)) * p.Stats.WcReachMult;

        /// Host, every tick Wind Clash is out (and you're up): the next step of the stance's chain while Fire is held.
        void TickWindClash(Player p, float dt)
        {
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            int last = TwinBladesMotion.StepOf(p.Combo), step = last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            float dur = WindPlay(p, WcChain(p.WcStance, step), Math.Max(0.2f, FireRate(p) * WcBaseInterval / p.Weapon.FireInterval));
            p.FireCd = dur;
            p.ComboT = dur + WcChainWindow;
            p.Run.ShotsFired++;
        }

        static WindClashMotion.Move WcChain(int stance, int step) => WindClashMotion.Of((stance == 1 ? (int)WcMove.DragWind : (int)WcMove.TwinPalms) + step - 1);

        /// Host: a move starts: its effect, its blows and sounds on their way. Returns how long it lasts.
        float WindPlay(Player p, WindClashMotion.Move m, float rate)
        {
            float dur = m.Len / rate, scale = WcScale(p), mult = p.Weapon.Damage / 18f * p.Stats.DmgMult * (1f + 0.2f * ExtraShots(p));
            p.WcMove = (byte)m.Id;
            p.WcPlayed++;
            BroadcastFx(FxKind.WindStep, p.Pos, p.Pos + V2.FromAngle(p.Aim) * (WcUnit * scale), WcColor, p.Id * 100 + (int)m.Id, dur + WcFxTail, Sfx.None);
            foreach (var b in m.Blows)
                windBlows.Add(new WindBlow { Owner = p.Id, Move = m, Blow = b, Wait = b.At / rate, Rate = rate, Mult = mult, Scale = scale });
            foreach (var c in m.Cues)
                windCues.Add(new WindCue { Owner = p.Id, Wait = c.At / rate, Sound = c.Sound });
            if (m.Id == WcMove.Tailwind || m.Id == WcMove.Downburst)
                p.MeleeGraceT = Math.Max(p.MeleeGraceT, m.Blows[0].At + m.Blows[0].Dur + MeleeContactGrace);  // (past them, or over their heads: bodies don't hurt)
            return dur;
        }

        // --- The blows ----------------------------------------------------------------------------------------------

        /// Host, every tick: the switch's cooldowns, the sounds due, each blow on its way and what it strikes.
        void TickWindClashes(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.WcSwitchCd = Math.Max(0f, p.WcSwitchCd - dt);
                p.WcDashCd = Math.Max(0f, p.WcDashCd - dt);
                p.WcClapCd = Math.Max(0f, p.WcClapCd - dt);
                if (p.Weapon.Id != WeaponId.WindClash)
                    p.WcStance = 0;
                if (p.Weapon.Id != WeaponId.WindClash || p.Downed)
                    CancelWindClash(p);
            }
            for (int i = windCues.Count - 1; i >= 0; i--)
            {
                var c = windCues[i];
                c.Wait -= dt;
                windCues[i] = c;
                if (c.Wait > 0f)
                    continue;
                windCues.RemoveAt(i);
                BroadcastSound(c.Sound);
            }
            for (int i = 0; i < windBlows.Count; i++)
            {
                var w = windBlows[i];
                Player p;
                if (!Players.TryGetValue(w.Owner, out p))
                {
                    WcLetDown(w);
                    windBlows.RemoveAt(i--);
                    continue;
                }
                if (!w.On)
                {
                    if ((w.Wait -= dt) > 0f)
                        continue;
                    w.On = true;
                    w.O = p.Pos;
                    w.Aim = p.Aim;
                    w.Age = -w.Wait * w.Rate;
                }
                else
                    w.Age += dt * w.Rate;
                if (w.Blow.Shape == WcShape.Catch)
                    WcCatch(p, w.Blow.Reach * w.Scale);
                else if (w.Blow.Shape == WcShape.Twister)
                    WcTwist(p, w);
                else
                    WcStrike(p, w);
                if (w.Age < w.Blow.Dur)
                    continue;
                WcLetDown(w);
                windBlows.RemoveAt(i--);
            }
        }

        /// Everyone the blow has got to since the last tick, nearest first.
        void WcStrike(Player p, WindBlow w)
        {
            wcGot.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (!w.Hit.Contains(e.Id) && WcReaches(p, w, e))
                    wcGot.Add(e);
            if (wcGot.Count == 0)
                return;
            V2 from = p.Pos;
            wcGot.Sort((a, b) => a.Pos.DistanceSq(from).CompareTo(b.Pos.DistanceSq(from)));
            foreach (var e in wcGot)
                WcHits(p, w, e, w.Blow.Dmg * w.Mult);
        }

        /// Whether the blow's front has got to `e`.
        static bool WcReaches(Player p, WindBlow w, Enemy e)
        {
            var b = w.Blow;
            V2 rel = e.Pos - (b.Shape == WcShape.Spin ? p.Pos : w.O), dir = V2.FromAngle(w.Aim + b.Turn), side = new V2(-dir.Y, dir.X);
            float d = rel.Length, r = e.Radius, front = WindClashMotion.Front(b, w.Age) * w.Scale, along = Dot(rel, dir), across = Math.Abs(Dot(rel, side));
            switch (b.Shape)
            {
                case WcShape.Ball:
                case WcShape.Ram:
                    return along > -r && along - r < front && across < b.Half * w.Scale + r;
                case WcShape.Blade:
                    return d - r < front && Math.Abs(MathX.WrapPi(rel.Angle - w.Aim)) < b.Half + (d > r ? r / d : MathX.Pi);
                case WcShape.Spout:
                    return along > b.From - r && along < b.Reach * w.Scale + r && across < b.Half * w.Scale + r;
                case WcShape.Spin:
                {
                    float turned = MathX.WrapPi(rel.Angle - w.Aim - MathX.Pi / 2f) + MathX.Pi;  // (it starts at your left)
                    return d - r < b.Reach * w.Scale && turned <= MathX.Tau * w.Age / b.Dur + 0.01f;
                }
                case WcShape.Dash:
                {
                    float gone = (float)MathX.Clamp01((w.Age + 0.03f) / b.Dur) * b.Reach + 24f;
                    return along > -r - 10f && across < b.Half * w.Scale + r && along < (w.Age >= b.Dur - 0.03f ? b.Reach + b.Half * w.Scale : gone) + r;
                }
                case WcShape.Clap:
                    return d - r < front;
                default:  // Pull, Burst
                    return d - r < b.Reach * w.Scale;
            }
        }

        /// One enemy struck: hurt, wound up in the wind (Wind.cs), and thrown the blow's way.
        void WcHits(Player p, WindBlow w, Enemy e, float dmg)
        {
            var b = w.Blow;
            bool first = w.Hit.Count == 0;
            w.Hit.Add(e.Id);
            V2 dir = V2.FromAngle(w.Aim + b.Turn), away = AwayFrom(e.Pos, p.Pos, dir), way = away;
            if (b.Shape == WcShape.Ball || b.Shape == WcShape.Ram)
                way = dir;
            else if (b.Shape == WcShape.Pull)
                way = away * -1f;
            else if (b.Shape == WcShape.Spin)
                way = (away + new V2(-away.Y, away.X) * 1.5f).Normalized();
            if (w.Hit.Count <= 6)
                BroadcastFx(FxKind.WindHit, e.Pos - way * (e.Radius * 0.4f), new V2(p.Id, (int)w.Move.Id + (first ? 0 : WcHitMore)), WcColor, way.Angle, 0.6f, Sfx.None);
            WeaponHurt(e, dmg, p.Id);
            WindHit(e, way);
            WcCounts(p, w);
            if (e.Hp <= 0f)
                return;
            if (w.Move.Stance == 0)
                Daze(e);
            if (b.Stun > 0f && !e.Def.IsBoss)
                Stun(e, b.Stun);
            float shove = p.Stats.WcShoveMult;
            if (StaysDown(e))
            {
                RockBack(e, (b.Shape == WcShape.Dash || b.Shape == WcShape.Clap ? way * RockHaul : way * (b.Push * shove)));
                return;
            }
            switch (b.Shape)
            {
                case WcShape.Ram:  // carried out on its nose
                    WcShove(e, dir * (Math.Max(34f, b.Push - Dot(e.Pos - w.O, dir)) * shove));
                    break;
                case WcShape.Pull:
                    WcShove(e, way * Math.Min(b.Push * shove, Math.Max(0f, e.Pos.DistanceTo(p.Pos) - WcPullStop)));
                    break;
                case WcShape.Spin:
                    WcShove(e, away * (b.Push * shove) + new V2(-away.Y, away.X) * 12f);
                    break;
                case WcShape.Dash:
                    WcPlace(e, w, PushOutOfSolids(ClampToArena(w.O + dir * b.Reach, p.Def.BodyR), p.Def.BodyR), 1);
                    break;
                case WcShape.Clap:
                    WcPlace(e, w, p.Pos, 0);
                    break;
                default:
                    WcShove(e, way * (b.Push * shove));
                    break;
            }
            if (b.Up >= 10f)
                Launch(e, HbAir(b.Up), true);
        }

        /// A blow counts as one shot that hit, however many it lands on.
        static void WcCounts(Player p, WindBlow w)
        {
            p.MeleeGraceT = Math.Max(p.MeleeGraceT, MeleeContactGrace);
            if (w.Struck || w.Blow != w.Move.Blows[w.Move.Blows.Length - 1])
                return;
            w.Struck = true;
            p.Run.ShotsHit++;
        }

        void WcShove(Enemy e, V2 by)
        {
            KnockEnemy(e, by);
            e.KnockSpeed = e.KnockLeft.Length / WcSlide;
        }

        /// To the nearest free spot of the crowd `stance` wants, round `at`; once they're taken, further out behind one.
        void WcPlace(Enemy e, WindBlow w, V2 at, int stance)
        {
            V2 dir = V2.FromAngle(w.Aim), side = new V2(-dir.Y, dir.X), rel = e.Pos - at;
            float x = Dot(rel, dir), y = Dot(rel, side), best = float.MaxValue;
            var spots = WindClashMotion.Spots[stance];
            int pick = -1;
            for (int i = 0; i < spots.Length; i++)
            {
                float d = (spots[i].X - x) * (spots[i].X - x) + (spots[i].Y - y) * (spots[i].Y - y) - (y * spots[i].Y > 0f ? 2000f : 0f);
                if ((w.Used >> i & 1) == 0 && d < best)
                {
                    best = d;
                    pick = i;
                }
            }
            V2 spot = spots[pick >= 0 ? pick : w.Hit.Count % spots.Length];
            if (pick >= 0)
                w.Used |= 1 << pick;
            else
                spot += spot.Normalized() * 36f;
            V2 to = ClampToArena(at + dir * spot.X + side * spot.Y, e.Radius);
            e.KnockLeft = V2.Zero;
            e.ImpactBy = 0;
            WcShove(e, to - e.Pos);
        }

        /// Small shots within `r` of you burst.
        void WcCatch(Player p, float r)
        {
            wcShots.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.WithinReach(p.Pos, r))
                    wcShots.Add(b.Id);
            foreach (int id in wcShots)
            {
                BroadcastFx(FxKind.WindCatch, Bullets[id].Pos, new V2(p.Id, 0f), WcColor, 0f, WindCatchTime, Sfx.None);
                KillBullet(id);
            }
        }

        // --- The Twister --------------------------------------------------------------------------------------------

        /// Who it caught as it stood up goes round in it off its feet, and is let down where it stood; everyone in it is hit as TwisterHits come due.
        void WcTwist(Player p, WindBlow w)
        {
            V2 c = w.O + V2.FromAngle(w.Aim) * (w.Blow.From * w.Scale);
            float reach = w.Blow.Reach * w.Scale;
            if (w.Ticks == 0 && w.Riders.Count == 0 && w.Age >= 0.05f && w.Hit.Count == 0)
            {
                foreach (var e in FoesInCircle(c, reach, by: p.Id))
                {
                    w.Hit.Add(e.Id);
                    if (!Skewerable(e) || windBlows.Exists(o => o != w && o.Riders.Exists(r => r.Id == e.Id)))
                        continue;  // (heavy, held by something else, or in another's)
                    V2 rel = e.Pos - c;
                    w.Riders.Add(new WcRider { Id = e.Id, Stand = e.Pos, R0 = rel.Length, A0 = rel.Angle, R1 = (20f + 7f * (w.Riders.Count % 3)) * w.Scale });
                    e.KnockLeft = V2.Zero;
                    Launch(e, (w.Blow.Dur - w.Age) / w.Rate, true);
                }
                w.Hit.Add(-1);  // (caught: once)
            }
            float u = MathX.Clamp01((w.Age - 0.05f) / (w.Blow.Dur - 0.05f));
            foreach (var r in w.Riders)
            {
                Enemy e;
                if (!TryFoe(r.Id, out e) || e.Hp <= 0f)
                    continue;
                float rad = r.R0 + (r.R1 - r.R0) * WcSoft(u / 0.3f);
                rad += (r.R0 - rad) * WcSoft((u - 0.8f) / 0.2f);
                e.Pos = ClampToArena(c + V2.FromAngle(r.A0 + 2f * MathX.Tau * u * (0.55f + 0.45f * u)) * rad, e.Radius);
                e.KnockLeft = V2.Zero;
            }
            while (w.Ticks < WindClashMotion.TwisterHits.Length && w.Age >= WindClashMotion.TwisterHits[w.Ticks])
            {
                w.Ticks++;
                bool any = false;
                foreach (var e in FoesInCircle(c, reach, by: p.Id))
                {
                    any = true;
                    WeaponHurt(e, w.Blow.Dmg * w.Mult, p.Id);
                    WindHit(e, V2.Zero);
                }
                if (any)
                    WcCounts(p, w);
            }
        }

        static float WcSoft(float u)
        {
            u = MathX.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        /// The Twister is over (or its owner's gone): everyone still in it stands where it stood, dizzy for a moment.
        void WcLetDown(WindBlow w)
        {
            foreach (var r in w.Riders)
            {
                Enemy e;
                if (!TryFoe(r.Id, out e) || e.Hp <= 0f)
                    continue;
                e.Pos = r.Stand;
                Stun(e, w.Blow.Stun);
            }
            w.Riders.Clear();
        }

        // --- The switch ---------------------------------------------------------------------------------------------

        /// What hasn't begun yet never does.
        void CancelWindClash(Player p)
        {
            if (windBlows.Count > 0)
                windBlows.RemoveAll(w => w.Owner == p.Id && !w.On);
            if (windCues.Count > 0)
                windCues.RemoveAll(c => c.Owner == p.Id);
        }

        /// Raising the parry starts the chain over at its first step.
        void ResetWindChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            CancelWindClash(p);
        }

        /// Host: the weapon-action key with Wind Clash: the other stance, by Tailwind or Thunderclap if it's ready.
        void HostWcSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.WindClash || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.WcSwitchCd > 0f || State == MatchState.GameOver)
                return;
            ResetWindChain(p);
            p.WcStance ^= 1;
            bool dash = p.WcStance == 1, ready = (dash ? p.WcDashCd : p.WcClapCd) <= 0f;
            p.WcSwitchCd = WcSwitchGap - 0.05f;  // (slack for a guest's trip, which keeps the real cooldowns)
            if (!ready)
            {
                BroadcastFx(FxKind.Ring, p.Pos, WcColor, 40f, 0.3f, Sfx.WindCrescent);
                return;
            }
            if (dash) p.WcDashCd = WcAltCd - 0.05f;
            else p.WcClapCd = WcAltCd - 0.05f;
            float dur = WindPlay(p, WindClashMotion.Of(dash ? WcMove.Tailwind : WcMove.Thunderclap), 1f);
            p.Run.ShotsFired++;
            p.FireCd = dur;
            p.WcSwitchCd = dur - 0.05f;
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int wcCountSeen = -1;
        float wcDashLocalCd, wcClapLocalCd, wcSwitchLocalCd;  // until Tailwind and Thunderclap are ready again, and the key switches again
        readonly List<WindClashMotion.Step> wcSteps = new List<WindClashMotion.Step>();  // what of the move's steps is still to come (At: until then)

        /// Your own game, every tick: the weapon-action key changes stance, and the moves carry you. True while Wind Clash is out (nothing else uses the key then).
        bool LocalWindClash(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            wcSwitchLocalCd = Math.Max(0f, wcSwitchLocalCd - dt);
            wcDashLocalCd = Math.Max(0f, wcDashLocalCd - dt);
            wcClapLocalCd = Math.Max(0f, wcClapLocalCd - dt);
            if (me.Weapon.Id != WeaponId.WindClash)
            {
                wcCountSeen = -1;
                wcSteps.Clear();
                return false;
            }
            LocalWindSteps(me, move, dt);
            if (!pressed || wcSwitchLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            bool dash = me.WcStance == 0, ready = (dash ? wcDashLocalCd : wcClapLocalCd) <= 0f;
            var m = WindClashMotion.Of(dash ? WcMove.Tailwind : WcMove.Thunderclap);
            wcSwitchLocalCd = ready ? m.Len : WcSwitchGap;
            wcSteps.Clear();
            if (ready)
            {
                wcSteps.AddRange(m.Steps);
                if (dash) wcDashLocalCd = WcAltCd;
                else wcClapLocalCd = WcAltCd;
            }
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.WcStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.WcStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// The host counts the steps of the chain (Combo): a change in the count is a new move. Its steps take you in only as far as the first of them, and not
        /// while you walk; Tailwind goes through them all.
        void LocalWindSteps(Player me, V2 move, float dt)
        {
            if (me.Downed || me.StunT > 0f || me.Parrying)
                wcSteps.Clear();
            for (int i = 0; i < wcSteps.Count; i++)
            {
                var s = wcSteps[i];
                s.At -= dt;
                wcSteps[i] = s;
                if (s.At > 0f)
                    continue;
                wcSteps.RemoveAt(i--);
                bool through = s.X >= WindClashMotion.DashFar;
                if (!through && (!move.IsZero || DashT > 0f))
                    continue;
                V2 dir = V2.FromAngle(me.Aim) * Math.Sign(s.X);
                float far = Math.Abs(s.X);
                if (!through)
                    foreach (var e in Enemies.Values)
                    {
                        V2 d = e.Pos - me.Pos;
                        float along = Dot(d, dir), off = Math.Abs(Dot(d, dir.Orthogonal()));
                        if (e.Hp > 0f && along > 0f && off < e.Radius + me.Def.BodyR)
                            far = Math.Min(far, along - e.Radius - me.Def.BodyR - 4f);
                    }
                if (far < 2f)
                    continue;
                DashDir = dir;
                dashSpeed = Math.Abs(s.X) / s.Time;
                DashT = ClampToArena(me.Pos + dir * far, me.Def.BodyR).DistanceTo(me.Pos) / dashSpeed;
            }
            int count = me.Combo >> 3, step = TwinBladesMotion.StepOf(me.Combo);
            bool news = wcCountSeen >= 0 && count != wcCountSeen && step >= 1 && step <= 4;
            wcCountSeen = count;
            if (!news)
                return;
            wcSteps.Clear();
            wcSteps.AddRange(WcChain(me.WcStance, step).Steps);
        }

        /// Your own game: until the switch's next move (Tailwind or Thunderclap) is ready, s.
        public float WcAltLocalCd(Player me) => me.WcStance == 0 ? wcDashLocalCd : wcClapLocalCd;

        // --- Network: the player's Wind Clash fields (SyncPlayer) ---

        void SyncWindClash(NetSync s, Player p)
        {
            s.Byte(ref p.WcStance);  // Wind Clash's stance
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Tailwind into two or more ahead; with at most one near, or in a barrage, Thunderclap back out of Whirl.
        static bool WindClashBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || v.ShootAt == null || g.wcSwitchLocalCd > 0f)
                return false;
            bool ready = g.WcAltLocalCd(v.Me) <= 0f;
            return g.Tap(v.Me.WcStance == 0 ? ready && g.EnemiesAhead(v.Me, 200f, 1f) >= 2 : g.EnemiesNear(v.Me.Pos, 170f) <= 1 || ready && v.Incoming >= 3, 1.2f);
        }
    }
}
