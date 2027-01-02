using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Knight's Rapier (Docs/RapierRework.md): two stances, each a chain of four, and the switch between them is a move of its own.
    ///   Fire plays the next step of the stance you're in (Player.RapierStance; the step in Player.Combo's low 3 bits, a count above them, as the Halberd):
    ///     Point (0), for one foe or a boss, all of it down one line: Thrust, High and Low (two stabs), Envelop (a touch, then a flick that throws the
    ///     foe up, stunned) and Heartseeker (a lunge through everyone on the line). A stab takes the nearest and skewers shots on its line, big ones too.
    ///     Edge (1), for a crowd, on the move: Crossing Cut, Moulinet, Pirouette (two turns, all round) and Flourish (four crescents, then a big one: RapierWave).
    ///     The next step counts once the last has played (Move.Len); RapierChainWindow after it without one, the chain starts over (TwinBlades.cs runs Combo's clock).
    ///     Raising the parry starts it over and takes back what hasn't landed (ResetRapierChain).
    ///   Alt (one tap of the weapon-action key, Msg.WeaponDash WeaponAlt.RapierStance) changes stance with a move, each every RapierAltCd s:
    ///     Passata, into Edge: a spin straight through them, untouchable; whoever it goes past is marked, and every mark opens at once (RapierSlip).
    ///     Riposte, into Point: the blade wheels round and sends shots back (RapierWheel), then a lunge.
    ///     While that one cools down the stance changes without it.
    ///   Tempo: every blow that hits somebody adds a stack, in both stances (to RapierTempoMax). The more Tempo, the quicker the chain's moves: RapierQuick times
    ///     at full. After the last hit it holds for RapierGrace s, then drains RapierDrain a second.
    ///   Every hit is timed from the move's own poses (RapierMotion.cs), and lands the way you're aiming by then.
    ///   Extra projectiles: a stab takes one more enemy, everything else hits 10% harder.
    ///   Each move is one effect (FxKind.RapierStep: Radius = id * 100 + the move, Dur = its length + RapierFxTail), each enemy struck another (RapierHit: Pos2 = (id,
    ///   code), Radius the way it went), each one marked a RapierMark, each crescent a RapierWave: Game/RapierLook.cs, Game/Views/Models/RapierMoves.cs.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        // the Thrust; Tempo makes every move quicker (Rapier.cs)
        static WeaponDef RapierDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = 0.36f, Reach = 130f,
            Id = WeaponId.Rapier, Kit = Kit.Knight, Role = Role.Dps, Choice = 2, Melee = true,
            BotAlt = RapierBotAlt,
            Name = "Rapier",
            Desc = "Primary Fire: A chain of four by stance. Point stabs down one line, Edge cuts all round you. Every hit builds Tempo, which speeds you up.\n\nAlternative Fire: Change stance with a move. Passata spins straight through the crowd, Riposte sends shots back and lunges.",
            ExtraDesc = "+1 enemy for every stab of Point, and +10% damage on every other move",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef RapierCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Rapier }, MaxStacks = 2, Name = "Duelist's Edge", Desc = "Each stab skewers 1 more bullet, and Tempo holds 0.5 s longer",
            Apply = s => { s.SkewerBonus += 1; s.TempoHoldBonus += 0.5f; } };

        /// Swings slice small enemy bullets out of the air (the Rapier's skewer stops big orbs too).
        /// Bosses' red aimed shots always get through.
        public const float RapierSkewerWidth = 14f;
        public const int RapierSkewerMax = 3;

        public const int RapierTempoMax = 20;
        public const float RapierQuick = 2.3f, RapierGrace = 1.2f, RapierDrain = 2f;
        public const float RapierChainWindow = 0.9f, RapierFxTail = 1f, RapierAltCd = 5f, RapierSwitchGap = 0.25f;
        public const float RapierBaseReach = 130f, RapierWaveStep = 36f;  // a crescent lands in boxes this long, each as it gets there
        public const int RapierHitMore = 200;  // RapierHit's code: the move * 10 + which of its hits; + this: not the first it struck
        public const float RapierWheelR = 62f, RapierWheelBand = 14f, RapierWheelHalf = 70f * MathX.Pi / 180f, RapierReturnSpeed = 520f, RapierReturnDmg = 12f;
        public static readonly string[] RapierStanceNames = { "Point", "Edge" };
        public static readonly Rgba RapierViolet = new Rgba(0.72f, 0.6f, 1f), RapierRose = new Rgba(1f, 0.42f, 0.56f);

        /// One blow of a move, shared by every slice it lands in.
        public class RapierBlow
        {
            public RpMove Move;
            public int Hit, Play;  // which of the move's hits; which move it was (Player.RapierPlayed)
            public bool Struck;
        }

        enum RpDue : byte { Sound, Lunge, Wave, Slip, Wheel }

        class RpEvent
        {
            public int Owner, Play, Index;   // Index: which hit (Wave, Slip) or step (Lunge)
            public float Wait, Left, Mult, Far, Rate;  // Left: how long a Slip or the Wheel goes on; Mult: the damage against the moves' own; Far: the reach against the base
            public RpDue Kind;
            public RapierMotion.Move Move;
            public Sfx Sound;
            public readonly HashSet<int> Marked = new HashSet<int>();
        }

        readonly List<RpEvent> rpEvents = new List<RpEvent>();
        readonly List<int> guardStopped = new List<int>();  // (shots the Riposte's wheel met this tick)
        float passataLocalCd, riposteLocalCd, rapierSwitchLocalCd;  // your own game: until the switches are ready again, and the key switches again

        /// How much quicker Tempo makes the chains.
        public static float RapierTempoRate(int tempo) => 1f + (RapierQuick - 1f) * Math.Min(1f, Math.Max(0, tempo) / (float)RapierTempoMax);
        float RapierRate(Player p) => Math.Max(0.2f, FireRate(p)) * RapierTempoRate(p.RapierTempo);

        /// A blow hit somebody.
        void RapierGainTempo(Player p)
        {
            p.RapierTempoF = Math.Min(RapierTempoMax, (float)Math.Floor(p.RapierTempoF) + 1f);
            p.RapierTempo = (int)p.RapierTempoF;
            p.RapierHitAgo = 0f;
            p.RapierGraceLeft = 255;
        }

        /// Host: one press of Fire with the Rapier: the next step of the stance's chain.
        void FireRapier(Player p, float dmg, int extra)
        {
            int last = TwinBladesMotion.StepOf(p.Combo);
            int step = last >= 1 && last < 4 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            float dur = RapierPlay(p, RapierMotion.Of(p.RapierStance, step), p.Weapon.Damage / 18f * dmg, extra, RapierRate(p));
            p.FireCd = dur;
            p.ComboT = dur + RapierChainWindow;
        }

        /// Host: a move starts: its effect, its hits and what else it does on their way. Returns how long it lasts.
        float RapierPlay(Player p, RapierMotion.Move m, float mult, int extra, float rate)
        {
            float far = MeleeReach(p, p.Weapon.Reach) / RapierBaseReach, dur = m.Len / rate, all = mult * (1f + 0.1f * extra);
            p.RapierMove = (byte)m.Id;
            p.RapierPlayed++;
            BroadcastFx(FxKind.RapierStep, p.Pos, p.Pos + V2.FromAngle(p.Aim) * (RapierBaseReach * far), m.To == 1 ? RapierRose : RapierViolet, p.Id * 100 + (int)m.Id, dur + RapierFxTail, Sfx.None);
            Func<RpDue, float, RpEvent> due = (kind, at) =>
            {
                var e = new RpEvent { Owner = p.Id, Play = p.RapierPlayed, Move = m, Kind = kind, Wait = at / rate, Mult = all, Far = far, Rate = rate };
                rpEvents.Add(e);
                return e;
            };
            float lunge = 99f;
            for (int i = 0; i < m.Steps.Length; i++)
                if (m.Steps[i].Lunge)
                {
                    lunge = m.Steps[i].At;
                    due(RpDue.Lunge, lunge).Index = i;
                }
            if (m.GlintFrom > 0f)
                due(RpDue.Sound, m.GlintFrom).Sound = Sfx.RapierGuard;
            if (m.Id == RpMove.Riposte)
            {
                due(RpDue.Wheel, RapierMotion.WheelFrom).Left = (RapierMotion.WheelTo - RapierMotion.WheelFrom) / rate;
                due(RpDue.Sound, 0.06f).Sound = Sfx.RapierFlourish;
            }
            for (int i = 0; i < m.Hits.Length; i++)
            {
                var h = m.Hits[i];
                if (h.Kind == RpHit.Wave)
                    due(RpDue.Wave, h.At).Index = i;
                else if (h.Kind == RpHit.Marks)
                {
                    var e = due(RpDue.Slip, h.At);
                    e.Index = i;
                    e.Left = (h.To - h.At) / rate;
                }
                else if (h.Kind == RpHit.Cut)
                {
                    due(RpDue.Sound, h.At).Sound = Sfx.RapierFlourish;
                    int group = ++sweepCount;
                    var blow = new RapierBlow { Move = m.Id, Hit = i, Play = p.RapierPlayed };
                    float side = 0.35f * Math.Sign(m.Bearing(h.To) - m.Bearing(h.At));
                    bool first = true;
                    foreach (var q in m.Slices(h.At, h.To))
                    {
                        var s = RapierSwing(p, h, blow, all, q.T / rate);
                        s.Aim = q.Mid;
                        s.FollowAim = true;
                        s.Reach = h.Reach * far;
                        s.HalfArc = q.Half;
                        s.Sweep = group;
                        s.Slice = i > 0 || !first;
                        s.RapierSide = side;
                        QueueSwing(s);
                        first = false;
                    }
                }
                else if (h.At < lunge)  // (a lunge's own stab goes with it: RapierLunge)
                {
                    due(RpDue.Sound, h.At - 0.03f).Sound = h.Push > 0f ? Sfx.RapierThrust : Sfx.RapierParry;
                    var s = RapierStab(p, h, new RapierBlow { Move = m.Id, Hit = i, Play = p.RapierPlayed }, mult, far, h.At / rate);
                    s.FollowAim = true;
                    s.MaxTargets = 1 + extra;
                    s.Slice = i > 0;
                    QueueSwing(s);
                }
            }
            return dur;
        }

        static Swing RapierSwing(Player p, RapierMotion.Hit h, RapierBlow blow, float mult, float delay)
        {
            return new Swing { Owner = p.Id, Dmg = h.Dmg * mult, Delay = delay, NoFx = true, Rapier = blow, LaunchAgain = true, Knock = h.Push, NoKnock = h.Push <= 0f,
                Launch = h.Up >= 10f ? HbAir(h.Up) : 0f, Heavy = h.Up >= 10f, Stun = h.Stun, StarStun = h.Stun > 0f };
        }

        static Swing RapierStab(Player p, RapierMotion.Hit h, RapierBlow blow, float mult, float far, float delay)
        {
            var s = RapierSwing(p, h, blow, mult, delay);
            s.Reach = h.Reach * far;
            s.HalfWidth = h.Half;
            s.Thrust = true;
            s.Skewer = true;
            s.RapierSide = h.Through ? 0.35f : 0f;
            return s;
        }

        /// Which way a blow sends `e`: a cut outward and a little along its swing, a stab or a crescent ahead (one that goes through, a little to either side).
        static V2 RapierKnockDir(Swing s, V2 away, V2 rel, V2 dir)
        {
            V2 across = s.HalfWidth > 0f ? dir.Orthogonal() : away.Orthogonal();
            return (s.HalfWidth > 0f ? dir : away) + across * (s.RapierSide * (s.HalfWidth > 0f && Dot(rel, across) < 0f ? -1f : 1f));
        }

        /// Host, from LandSwing: a blow struck `hits`: a mark on the nearest few, Tempo for the first of them. True: the first the move has struck.
        bool RapierLands(Player p, Swing s, List<Enemy> hits)
        {
            var b = s.Rapier;
            bool first = !b.Struck, news = p.RapierHitPlay != b.Play;
            b.Struck = true;
            p.RapierHitPlay = b.Play;
            if (first)
                RapierGainTempo(p);
            float way = s.HalfWidth > 0f ? s.Aim : s.Aim + MathX.Pi / 2f * Math.Sign(s.RapierSide);
            for (int i = 0; i < hits.Count && i < 8; i++)
            {
                float w = s.Only != null ? (hits[i].Pos - p.Pos).Angle : way;
                BroadcastFx(FxKind.RapierHit, hits[i].Pos - V2.FromAngle(w) * (hits[i].Radius * 0.4f), new V2(p.Id, (int)b.Move * 10 + b.Hit + (first && i == 0 ? 0 : RapierHitMore)),
                    RapierMotion.Of(b.Move).Stance == 1 ? RapierRose : RapierViolet, w, 0.6f, Sfx.None);
            }
            return news;
        }

        /// A lunge: the host carries you along your aim, short of a foe in the way unless it's the Passata, and its stab lands from where it ends.
        void RapierLunge(Player p, RpEvent e)
        {
            var step = e.Move.Steps[e.Index];
            bool through = e.Move.Id == RpMove.Passata;
            V2 dir = V2.FromAngle(p.Aim);
            float x = through ? step.X : RapierRoom(p, dir, step.X), time = step.Time / e.Rate;
            V2 to = ClampToArena(p.Pos + dir * x, p.Def.BodyR);
            if (to.DistanceTo(p.Pos) > 2f)
                CarryPlayer(p, to, time);
            if (e.Move.Stance != e.Move.To)
                p.InvulnT = Math.Max(p.InvulnT, time + 0.12f);
            BroadcastSound(Sfx.Blink);
            for (int i = 0; i < e.Move.Hits.Length; i++)
            {
                var h = e.Move.Hits[i];
                if (h.Kind != RpHit.Line || h.At < step.At)
                    continue;
                var s = RapierStab(p, h, new RapierBlow { Move = e.Move.Id, Hit = i, Play = e.Play }, e.Mult, e.Far, (h.At - step.At) / e.Rate);
                s.Aim = p.Aim;
                s.FromSet = true;
                s.From = to;
                s.Sound = Sfx.RapierThrust;
                QueueSwing(s);
            }
        }

        /// How far of `x` px along `dir` there is before the first foe's body.
        float RapierRoom(Player p, V2 dir, float x)
        {
            foreach (var e in Enemies.Values)
            {
                V2 d = e.Pos - p.Pos;
                float along = Dot(d, dir), off = Math.Abs(Dot(d, dir.Orthogonal()));
                if (e.Hp > 0f && along > 0f && off < e.Radius + p.Def.BodyR)
                    x = Math.Min(x, along - e.Radius - p.Def.BodyR - 2f);
            }
            return Math.Max(0f, x);
        }

        /// A crescent leaves the blade: it lands in boxes, each as it gets there, everyone hit once.
        void RapierWave(Player p, RpEvent e)
        {
            var h = e.Move.Hits[e.Index];
            V2 from = p.Pos + V2.FromAngle(p.Aim) * RapierMotion.WaveFrom, dir = V2.FromAngle(p.Aim + h.Lean);
            float far = h.Reach * e.Far;
            BroadcastFx(FxKind.RapierWave, from, from + dir * far, RapierRose, e.Index, far / RapierMotion.WaveSpeed + 0.2f, Sfx.RapierFlourish);
            int group = ++sweepCount, n = (int)Math.Ceiling(far / RapierWaveStep);
            var blow = new RapierBlow { Move = e.Move.Id, Hit = e.Index, Play = e.Play };
            for (int i = 0; i < n; i++)
            {
                var s = RapierSwing(p, h, blow, e.Mult, (i + 0.5f) * RapierWaveStep / RapierMotion.WaveSpeed);
                s.Aim = dir.Angle;
                s.FromSet = true;
                s.From = from + dir * (RapierWaveStep * i);
                s.Reach = Math.Min(RapierWaveStep, far - RapierWaveStep * i);
                s.HalfWidth = h.Half;
                s.Thrust = true;
                s.Sweep = group;
                s.Slice = e.Index > 0 || i > 0;
                QueueSwing(s);
            }
        }

        /// The Passata going past: whoever is near enough is marked.
        void RapierSlip(Player p, RpEvent e)
        {
            var h = e.Move.Hits[e.Index];
            foreach (var f in AllFoes(by: p.Id))
            {
                if (f.Hp <= 0f || e.Marked.Contains(f.Id) || f.Pos.FartherThan(p.Pos, h.Reach * e.Far + f.Radius * 0.5f))
                    continue;
                e.Marked.Add(f.Id);
                float left = (h.Lands - h.To) / e.Rate + Math.Max(0f, e.Left + e.Wait);
                BroadcastFx(FxKind.RapierMark, f.Pos, new V2((f.Pos - p.Pos).Angle + 1.1f, left), RapierRose, f.Id, left + 0.25f, Sfx.None);
            }
        }

        /// ...and every mark opens at once.
        void RapierOpen(Player p, RpEvent e)
        {
            var h = e.Move.Hits[e.Index];
            var s = RapierSwing(p, h, new RapierBlow { Move = e.Move.Id, Hit = e.Index, Play = e.Play }, e.Mult, (h.Lands - h.To) / e.Rate);
            s.Only = e.Marked;
            s.Circle = 900f;  // (wherever they've got to)
            s.HalfArc = MathX.Pi;
            s.NoCut = true;
            s.FollowAim = true;
            s.Sound = Sfx.RapierFlourish;
            QueueSwing(s);
        }

        /// The Riposte's blade going round in front of you: it stops shots and sends them back as your own.
        void RapierWheel(Player p)
        {
            guardStopped.Clear();
            CollectShotsInArc(p.Pos, p.Aim, RapierWheelR, RapierWheelBand, RapierWheelHalf, guardStopped);
            foreach (int id in guardStopped)
            {
                Bullet b;
                if (!Bullets.TryGetValue(id, out b))
                    continue;
                AddFx(FxKind.Spark, b.Pos, RapierViolet, 8f, 0.2f);
                V2 back = b.Vel.IsZero ? V2.FromAngle(p.Aim) : -b.Vel.Normalized();
                KillBullet(id);
                SpawnBullet(Defs.ArcaneShot, b.Pos, back * RapierReturnSpeed, 0f, 1f, RapierReturnDmg * p.Stats.DmgMult, p.Id);
            }
            if (guardStopped.Count > 0)
                BroadcastSound(Sfx.RapierParry);
        }

        /// What hasn't landed yet never does (a crescent already thrown flies on).
        void CancelRapier(Player p)
        {
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Rapier != null && !s.FromSet && s.Delay > 0f);
            rpEvents.RemoveAll(e => e.Owner == p.Id);
        }

        /// Raising the parry starts the chain over at its first step. Tempo is earned: it stays.
        void ResetRapierChain(Player p)
        {
            p.Combo &= ~7;
            p.ComboT = 0f;
            p.FireCd = 0f;
            CancelRapier(p);
        }

        /// Host: the weapon-action key with the Rapier: the other stance, by Passata or Riposte if it's ready.
        void HostRapierSwitch(Player p)
        {
            if (p.Weapon.Id != WeaponId.Rapier || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.RapierSwitchCd > 0f || State == MatchState.GameOver)
                return;
            ResetRapierChain(p);
            p.TapQueued = false;
            p.RapierStance ^= 1;
            bool passata = p.RapierStance == 1, ready = (passata ? p.PassataCd : p.RiposteCd) <= 0f;
            p.RapierSwitchCd = RapierSwitchGap - 0.05f;  // (slack for a guest's trip, which keeps the real cooldowns)
            if (!ready)
            {
                BroadcastFx(FxKind.Ring, p.Pos, passata ? RapierRose : RapierViolet, 40f, 0.3f, Sfx.RapierFlourish);
                return;
            }
            if (passata) p.PassataCd = RapierAltCd - 0.05f;
            else p.RiposteCd = RapierAltCd - 0.05f;
            float dur = RapierPlay(p, RapierMotion.Of(passata ? RpMove.Passata : RpMove.Riposte), p.Weapon.Damage / 18f * p.Stats.DmgMult, ExtraShots(p), 1f);
            p.FireCd = dur;
            p.RapierSwitchCd = dur - 0.05f;
        }

        /// Host, every tick for every player: the switch's cooldowns, Tempo's grace period and drain, and what's due of the move playing.
        void TickRapier(Player p, float dt)
        {
            p.RapierSwitchCd = Math.Max(0f, p.RapierSwitchCd - dt);
            p.PassataCd = Math.Max(0f, p.PassataCd - dt);
            p.RiposteCd = Math.Max(0f, p.RiposteCd - dt);
            if (p.Weapon.Id != WeaponId.Rapier)
            {
                p.RapierTempo = 0;
                p.RapierTempoF = 0f;
                p.RapierGraceLeft = 0;
                p.RapierStance = 0;
            }
            if (p.Weapon.Id != WeaponId.Rapier || p.Downed)
            {
                if (rpEvents.Count > 0)
                    rpEvents.RemoveAll(e => e.Owner == p.Id);
                if (p.Weapon.Id != WeaponId.Rapier)
                    return;
            }
            p.RapierHitAgo += dt;
            float grace = RapierGrace + p.Stats.TempoHoldBonus;  // Duelist's Edge: Tempo holds longer
            if (p.RapierTempoF > 0f && p.RapierHitAgo > grace)
                p.RapierTempoF = Math.Max(0f, p.RapierTempoF - RapierDrain * dt);
            p.RapierTempo = (int)p.RapierTempoF;
            p.RapierGraceLeft = p.RapierTempo > 0 && p.RapierHitAgo < grace ? (byte)(255f * (1f - p.RapierHitAgo / grace)) : (byte)0;

            string was = CreditTo("weapon");
            for (int i = rpEvents.Count - 1; i >= 0; i--)
            {
                var e = rpEvents[i];
                if (e.Owner != p.Id || (e.Wait -= dt) > 0f)
                    continue;
                if (e.Kind == RpDue.Slip)
                    RapierSlip(p, e);
                else if (e.Kind == RpDue.Wheel)
                {
                    RapierWheel(p);
                    p.RapierHitAgo = Math.Min(p.RapierHitAgo, 0.01f);  // (Tempo holds while it turns)
                }
                if (e.Left + e.Wait > 0f)
                    continue;  // (still going on)
                rpEvents.RemoveAt(i);
                if (e.Kind == RpDue.Slip)
                    RapierOpen(p, e);
                else if (e.Kind == RpDue.Lunge)
                    RapierLunge(p, e);
                else if (e.Kind == RpDue.Wave)
                    RapierWave(p, e);
                else if (e.Kind == RpDue.Sound)
                    BroadcastSound(e.Sound);
            }
            dmgSrc = was;
        }

        // --- Your own game ------------------------------------------------------------------------------------------

        int rapierCountSeen = -1, rapierStepNext;
        float rapierStepT, rapierStepRate, rapierStepSpeed;  // (the speed of the small step carrying you, 0 none)
        RapierMotion.Move rapierStepOf;

        /// Your own game, every tick: the weapon-action key changes stance, and a step carries you a little if you're standing still.
        /// True while the Rapier is out (nothing else uses the key then).
        bool LocalRapier(Player me, V2 move, V2 aimAt, bool pressed, float dt)
        {
            rapierSwitchLocalCd = Math.Max(0f, rapierSwitchLocalCd - dt);
            passataLocalCd = Math.Max(0f, passataLocalCd - dt);
            riposteLocalCd = Math.Max(0f, riposteLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Rapier)
            {
                rapierCountSeen = -1;
                rapierStepOf = null;
                return false;
            }
            LocalRapierSteps(me, move, dt);
            if (!pressed || rapierSwitchLocalCd > 0f || me.Downed || me.StunT > 0f || me.Parrying)
                return true;
            bool passata = me.RapierStance == 0, ready = (passata ? passataLocalCd : riposteLocalCd) <= 0f;
            rapierSwitchLocalCd = ready ? RapierMotion.Of(passata ? RpMove.Passata : RpMove.Riposte).Len : RapierSwitchGap;
            if (ready && passata) passataLocalCd = RapierAltCd;
            else if (ready) riposteLocalCd = RapierAltCd;
            rapierStepOf = null;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.RapierStance, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.RapierStance);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// The host counts the steps (Combo): a change in the count is a new one. Its small steps go only as far as the first foe, and not while you walk.
        void LocalRapierSteps(Player me, V2 move, float dt)
        {
            if (rapierStepSpeed > 0f && (DashT <= 0f || dashSpeed != rapierStepSpeed))  // (over, or something else carries you now)
                rapierStepSpeed = 0f;
            else if (rapierStepSpeed > 0f && !move.IsZero)  // you walk: it lets go of you
                DashT = rapierStepSpeed = 0f;
            int count = me.Combo >> 3, step = TwinBladesMotion.StepOf(me.Combo);
            bool news = rapierCountSeen >= 0 && count != rapierCountSeen && step >= 1 && step <= 4;
            rapierCountSeen = count;
            if (news)
            {
                rapierStepOf = RapierMotion.Of(me.RapierStance, step);
                rapierStepNext = 0;
                rapierStepT = 0f;
                rapierStepRate = RapierRate(me);
            }
            if (rapierStepOf == null || rapierStepNext >= rapierStepOf.Steps.Length)
                return;
            rapierStepT += dt * rapierStepRate;
            var s = rapierStepOf.Steps[rapierStepNext];
            if (rapierStepT < s.At)
                return;
            rapierStepNext++;
            if (s.Lunge || !move.IsZero || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying)
                return;
            V2 dir = V2.FromAngle(me.Aim);
            float x = s.X > 0f ? RapierRoom(me, dir, s.X) : s.X;
            if (Math.Abs(x) < 2f)
                return;
            DashDir = x > 0f ? dir : -dir;
            dashSpeed = rapierStepSpeed = Math.Abs(s.X) * rapierStepRate / s.Time;
            DashT = ClampToArena(me.Pos + dir * x, me.Def.BodyR).DistanceTo(me.Pos) / dashSpeed;
        }

        /// Your own game: until the switch's next move (Passata or Riposte) is ready, s.
        public float RapierAltLocalCd(Player me) => me.RapierStance == 0 ? passataLocalCd : riposteLocalCd;

        // --- Network: the player's Rapier fields (SyncPlayer) ---

        void SyncRapier(NetSync s, Player p)
        {
            s.Byte(ref p.RapierTempo);  // the Rapier's Tempo and its grace period, drawn as diamonds behind you (Game/MeleeLooks.cs)
            s.Byte(ref p.RapierGraceLeft);
            s.Byte(ref p.RapierStance);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Passata through a crowd in front, Riposte into shots or at the last one left; with one thing to hit it stays on Point.
        static bool RapierBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || v.ShootAt == null || g.rapierSwitchLocalCd > 0f)
                return false;
            int round = g.EnemiesNear(v.Me.Pos, 170f);
            bool ready = g.RapierAltLocalCd(v.Me) <= 0f;
            return g.Tap(v.Me.RapierStance == 0 ? ready && round >= 3 && g.EnemiesAhead(v.Me, 150f, 0.8f) >= 1 : round <= 1 || ready && v.Incoming >= 2, 1.2f);
        }
    }
}
