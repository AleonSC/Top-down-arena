using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The Warden's phase of the fight, by its health: a prison riot in three phases, then a last stand.
    public enum WardenStage : byte { Count, Lockdown, Riot, LastStand }

    /// What the Warden is doing right now. Each phase loops through its turns, one mechanic at a time,
    /// with a short breather (Rest) between them.
    public enum WardenTurn : byte { Rest, Rings, Spiral, Fan, Light, Cross, Rioters, Charge, LastStand, Gas, Cage }  // Gas: the Lockdown's tear gas barrage; Cage: its cage drop (WardenCage.cs)

    /// The searchlight: off, hunting a player, locked on, or dark while its net flies and the one it caught is
    /// taken to a Holding Cell (HoldingCell.cs).
    public enum WardenLight : byte { Off, Follow, Lock, Net }

    /// A gate in the Lockdown: two rows of push bullets sweeping across the arena with two door gaps.
    /// You can't get through it: it shoves you back out the side you came from (each player's own game moves
    /// them; see WardenGatePush), and carries you along if it keeps coming.
    public class WardenGate
    {
        public float Front, Dir, Gap1, Gap2, Warn;            // replicated; the front row moves Dir (+1 down, -1 up)
        public float LockX;                                   // replicated: the gold lock in its middle stretch...
        public int LockHp;                                    // ...the hits it has left...
        public bool LockOpen;                                 // ...and, shot out, a third door where it was
        public readonly HashSet<int> Hit = new HashSet<int>();  // host: players it has hurt (once each)
    }

    /// Everything about the Warden's fight that its body doesn't already carry. The host runs it; clients get it
    /// in the snapshot (WriteWarden / ReadWarden) to draw the searchlight, gates, doors, shield and charge.
    public class WardenState : BossFight<WardenStage, WardenTurn>  // TransT: > 0 changing phase (can't be hurt), counting down
    {
        public WardenState() { Step = 0; }
        public V2 Light, LightDisp;      // the searchlight's pool (LightDisp is smoothed for drawing)
        public WardenLight LightMode;
        public float LightT;             // seconds in the current light mode
        public float Aux;                // the riot shield's facing, the baton charge's direction, or where the spiral's first arm points
        public bool Dashing;             // the cross: moving to its next plant (not firing)
        public float ExposedT;           // > 0: caught in its own searchlight: blinded, not firing, taking more damage
        public float StunT;              // > 0: hit by its own stun shot, parried back: frozen
        public float FanAim, FanWarn;    // the aimed fan: where the next volley goes, and its warning time left
        public readonly List<WardenGate> Gates = new List<WardenGate>();
        public readonly List<WardenCage> Cages = new List<WardenCage>();  // WardenCage.cs

        // Host only.
        public int Plant = -1, GatesSent, DoorsOpened;
        public bool GuardsCalled;        // the riot: rioters were left at 10 s, so the guards came
        public float Caught, RingT, GasTickT, ChargeLeft, ExposeHold, ExposeCd;
        public float StunShotAt;         // the last stand: when its next stun round fires (TurnT)
        public float Armor, ArmorMax;    // replicated: the armor it puts on for its last stand, which takes hits before its health
        public float RiotShield, RiotShieldMax;  // replicated: the riot shield's strength this riot turn (0 = broken: it's exposed)
        public float RioterDealt;        // host: what rioters have taken off it this riot turn (capped at RioterCap)
        public float GateSide = -1f;     // which edge this cross turn's gates all come from (+1 the top, -1 the bottom; flipped as each starts, so the first is the top)
        public int NetId;                // replicated: the player its net is on (0: none)...
        public float NetT;               // ...seconds since it was thrown...
        public V2 NetFrom;               // ...and where from
    }

    public partial class Game
    {
        // Health at which each phase starts.
        public const float LockdownAt = 0.65f, RiotAt = 0.3f, LastStandAt = 0.1f;

        // The last stand, in the middle: a pause (red lanes show where the next burst goes, and an orb ring goes out as it
        // starts), then a long "+" burst of straight streams; each burst turns 45 degrees from the last (+, x, +, ...).
        // Every LastStandStunEvery seconds, a stun round at you (much slower than the searchlight turn's StunEvery).
        // Going into the last stand it puts on armor (during its 5 s phase change, plates locking on at these seconds in), worth
        // WardenArmorFrac of its max health; hits wear the armor before its health. It makes the last stand last without
        // touching the rest of the fight.
        public const float WardenArmorFrac = 0.235f;  // half the old 0.47 (owner's call). Boss Lab (Good bots, Knight Tank + Elementalist DPS, LABLOG=1) at the old values: armor 0.3: ~19 s, 0.42: ~24 s, 0.47: ~30 s, 0.55: ~39 s (runs vary by +-8 s)
        public static readonly float[] ArmorPlateAt = { 1.2f, 1.75f, 2.3f, 2.85f, 3.4f };  // kneeling, through the 5 s change (WardenBodyLook.cs)

        public const float LastStandGap = 1f, LastStandBurst = 2.2f, LastStandCycle = LastStandGap + LastStandBurst, LastStandStunEvery = 3f;

        /// Which way the last stand's current (or next) burst faces: 0 for "+", 45 degrees for "x".
        public static float LastStandFacing(float turnT) => ((int)(turnT / LastStandCycle) % 2) * MathX.Pi / 4f;
        public const float WardenTransTime = 5f;  // a phase change: the Warden's 5 s set piece (WardenBodyLook.cs WardenShiftPose), a breather to regroup
        // Its own light: led across the Warden for ExposeHold seconds, it's blinded for ExposeTime (stops firing,
        // takes ExposedMult damage); then the light has to be on it afresh, after ExposeCooldown.
        public const float ExposeTime = 3f, ExposedMult = 1.5f;
        public const float WardenIntroTime = 2.9f;  // its entrance: it can't act or be hurt until its Lockdown cell breaks (Game/WardenIntro.cs)
        const float ExposeCatch = 0.3f, ExposeCooldown = 2f;
        // A perfect parry sends a stun shot back at it: hit, it's frozen for WardenStunTime.
        public const float WardenStunTime = 1.5f;
        // The aimed fan: red lines show where a volley will go FanWarnTime before it fires (aimed then, not when it
        // fires, so stepping aside dodges it); a volley every FanEvery seconds.
        public const float FanWarnTime = 0.35f;
        const float FanEvery = 0.8f;
        const float RingEvery = 1f, SpiralEvery = 0.07f, SpiralTurn = 0.19f, RiotShotEvery = 1.4f;
        // The searchlight (Count): follows its target at 150 px/s (slower than every class), the Warden fires a stun
        // shot every 0.75 s; standing in the bright middle for 0.25 s gets you caught: 0.6 s lock-on, then the Warden
        // throws a net at whoever is in the light: it flies NetFlight, wraps them (held, can't be hurt) and at NetMoveAt
        // they're in a Holding Cell (HoldingCell.cs). The light is dark until then.
        public const float LightRadius = 105f;
        const float LightSpeed = 150f, LightCatch = 0.25f, LightLock = 0.6f, StunEvery = 0.75f, StunShotSpeed = 280f;
        public const float StunTime = 1f;
        public const float NetFlight = 0.45f, NetMoveAt = 1.5f;
        // The gates (Lockdown): three per cross turn, 4 s apart, alternating top and bottom.
        public const int GateRows = 2;
        public const float GateRowGap = 16f, GateBulletR = 7f, GateSpeed = 180f, GateDoor = 90f, GateWarn = 0.8f;
        // Each gate slides GateHoldIn px in, stops for GateHold s (a moment to line up a door), then carries on.
        public const float GateHoldIn = 30f, GateHold = 0.3f;
        const float GateDamage = 12f, GateEvery = 4f;
        // Each gate's gold lock: LockHits of your shots break it, opening a third door LockDoor wide where it was.
        public const float LockDoor = 110f, LockW = 24f;
        public const int LockHits = 6;
        // The tear gas barrage (Lockdown): two volleys of canisters in a pattern with clear lanes between, while it
        // fires slow aimed bursts.
        public const float GasVolley1 = 0.3f, GasVolley2 = 4.3f;
        const float GasBurstEvery = 1.2f, GasBurstsAt = 1f, RiotShotsAt = 0.6f;
        const float GasArm = 0.55f;  // no burst this long either side of the second volley: that hand is throwing
        // Gas canisters: with the 1st and 3rd gate, near the target; a cloud 90 px wide for 5 s, 8 damage a second.
        const float GasRadius = 90f, GasFlight = 1f, GasLife = 5f, GasDps = 8f;
        // The riot: doors burst open, rioters pour out (nine a door); any left after RiotTime bring the guards, who
        // beat them down and then come for the players. Then the baton charge.
        const int RiotersPerDoor = 9;
        const float RiotTime = 10f, RiotOvertime = 10f;
        const float GuardHit = 25f, GuardSwing = 0.45f, GuardReach = 10f;
        const int GuardsMin = 3, GuardsMax = 8;
        const float RioterHit = 0.006f;  // a rioter that reaches the Warden takes this much of its health...
        const float RioterCap = 0.05f;   // ...up to this much a riot turn; past that it bats them away with its shield
        // Its riot shield soaks this much of its max health from the front, cracking as it wears; broken, it's exposed for
        // the rest of the riot turn, taking RiotBrokenMult (like a Riot Shield's guard). A fresh shield each riot turn.
        const float WardenShieldFrac = 0.07f;
        const float ShieldHalfArc = 1.05f, ShieldTurn = 1.05f;
        const float ChargeWarn = 0.9f, ChargeSpeed = 700f, ChargeLength = 620f;
        // Baited into a wall, the charge ends there: he's dazed for WardenCrashTime (StunT: no moving, no shots).
        public const float WardenCrashTime = 1.5f;

        // Each phase's loop of turns (seconds). A Rest is a breather between mechanics.
        static readonly WardenTurn[][] StageTurns =
        {
            new[] { WardenTurn.Rings, WardenTurn.Rest, WardenTurn.Fan, WardenTurn.Rest, WardenTurn.Light, WardenTurn.Rest, WardenTurn.Spiral, WardenTurn.Rest },
            new[] { WardenTurn.Cross, WardenTurn.Rest, WardenTurn.Gas, WardenTurn.Rest, WardenTurn.Cage, WardenTurn.Rest },
            new[] { WardenTurn.Rioters, WardenTurn.Rest, WardenTurn.Charge, WardenTurn.Rest },
            new[] { WardenTurn.LastStand },
        };
        static readonly float[][] StageTimes =
        {
            new[] { 5f, 1f, 4f, 2f, 18f, 1f, 6f, 1f },  // the light early (12 s in), so a strong party still sees it before the Lockdown; the fast fan just before it, so the arena is clear when it comes on; it hunts for 18 s
            new[] { 12f, 2f, 8f, 2f, 9f, 2f },  // (the last cage is open again by the next cross: CageFirst .. CageHold)
            new[] { 10f, 1f, ChargeWarn + ChargeLength / ChargeSpeed + 0.3f, 1f },
            new[] { 999f },
        };

        /// The doors along the arena's walls that burst open in the riot (left, right and bottom), in the hub's box: RiotDoorAt
        /// puts them on the walls of the box the boss fights in.
        public static readonly V2[] RiotDoors =
        {
            new V2(0f, 260f), new V2(0f, 640f), new V2(Width, 260f), new V2(Width, 640f), new V2(500f, Height), new V2(1100f, Height),
        };

        /// Riot door `i` on the walls of the boss's box (BossLo..BossHi, BossArenaGame.cs): the hub's door scaled into it, so a
        /// stretched arena keeps them spread along its walls (the hub's doors exactly when no arena is up).
        public V2 RiotDoorAt(int i) => InBossBox(RiotDoors[i]);

        /// The way into the arena from riot door `i`: right from the left wall, left from the right, up from the bottom.
        public static V2 RiotDoorInward(int i) => i < 2 ? new V2(1f, 0f) : i < 4 ? new V2(-1f, 0f) : new V2(0f, -1f);

        WardenState WardenOf(Enemy e) => e.Warden ?? (e.Warden = new WardenState { TurnLen = StageTimes[0][0], Turn = StageTurns[0][0] });

        /// The Warden in play, if any (there's only ever one).
        public Enemy TheWarden()
        {
            foreach (var e in EnemiesOf(EnemyType.Warden))  // (EnemyIndex.cs)
                if (StillIn(e))
                    return e;
            return null;
        }

        bool WardenImmune(Enemy e) => e.Type == EnemyType.Warden && e.Warden != null && e.Warden.TransT > 0f;

        /// The riot shield stops shots from the front (120 degrees).
        bool WardenShieldBlocks(Enemy e, V2 from)
        {
            var w = e.Warden;
            if (w == null || w.Turn != WardenTurn.Rioters || w.TransT > 0f || w.RiotShield <= 0f)
                return false;
            float diff = Math.Abs(MathX.WrapPi((from - e.Pos).Angle - w.Aux));
            return diff < ShieldHalfArc;
        }

        // --- Moving ---------------------------------------------------------------------------------

        /// Where the Warden walks. It holds still while firing a stream (the spiral, the cross's plants, the
        /// last stand), because a stream fired on the move smears; for everything else it keeps moving.
        V2 WardenMove(Enemy e, V2 tpos, ref float speed)
        {
            var w = WardenOf(e);
            V2 middle = ArenaMid;
            if (w.StunT > 0f)
                return V2.Zero;  // stunned by its own shot
            if (w.TransT > 0f || w.Turn == WardenTurn.LastStand)
            {
                speed = 420f;
                return e.Pos.FartherThan(middle, 6f) ? (middle - e.Pos).Normalized() : V2.Zero;
            }
            switch (w.Turn)
            {
                case WardenTurn.Spiral:
                    return V2.Zero;
                case WardenTurn.Cross:
                    speed = 340f;
                    return w.Dashing && e.Pos.FartherThan(e.Waypoint, 8f) ? (e.Waypoint - e.Pos).Normalized() : V2.Zero;
                case WardenTurn.Charge:
                    if (w.TurnT < ChargeWarn || w.ChargeLeft <= 0f)
                        return V2.Zero;
                    speed = ChargeSpeed;
                    return V2.FromAngle(w.Aux);
            }
            V2 goal;
            if (w.Stage == WardenStage.Count)  // sways back and forth through the middle of the arena
                goal = new V2(Width / 2f + (float)Math.Sin(e.T * 0.5f) * Width * 0.3f, Height / 2f + (float)Math.Sin(e.T * 0.8f) * 40f);
            else if (w.Stage == WardenStage.Lockdown)  // between crosses, near the middle
                goal = CageRoom(w, e.Pos, new V2(Width / 2f + (float)Math.Cos(e.T * 0.4f) * 120f, Height / 2f + (float)Math.Sin(e.T * 0.4f) * 80f));
            else  // the riot: works its way round its target, about 320 px out
                goal = tpos + V2.FromAngle(e.T * 0.25f) * 320f;
            return (goal - e.Pos) / 60f;
        }

        // --- The fight (host) -----------------------------------------------------------------------

        void WardenSpecial(Enemy e, V2 tpos, float dt)
        {
            var w = WardenOf(e);
            Player target;
            Players.TryGetValue(e.TargetId, out target);
            float frac = e.MaxHp > 0f ? e.Hp / e.MaxHp : 1f;

            TickWardenGates(w, dt);
            TickWardenGas(w, dt);
            TickWardenCages(w, dt);
            w.ExposedT = Math.Max(0f, w.ExposedT - dt);
            w.ExposeCd = Math.Max(0f, w.ExposeCd - dt);
            w.FanWarn = Math.Max(0f, w.FanWarn - dt);
            BossStage to;  // its stage table (BossStages.cs)
            bool crashed = w.StunT > 0f && w.Turn == WardenTurn.Charge && w.ChargeLeft <= 0f;  // dazed at a wall: that charge is over, so a phase change doesn't wait
            if (w.StunT > 0f && !(crashed && NextStage(e.Type, (byte)w.Stage, frac, out to)))
            {
                w.StunT = Math.Max(0f, w.StunT - dt);  // frozen: no turns, no light, no guns
                e.Phase = (byte)w.Turn;
                return;
            }

            if (w.TransT > 0f)
            {
                float was = WardenTransTime - w.TransT;
                w.TransT -= dt;
                if (w.TransTo == WardenStage.LastStand)
                    foreach (float at in ArmorPlateAt)  // a clang as each armor plate locks on
                        if (was < at && WardenTransTime - w.TransT >= at)
                            BroadcastSound(Sfx.Clang);
                if (w.TransT <= 0f)
                {
                    w.TransT = 0f;
                    EnterWardenStage(e, w.TransTo);
                    StageStartBurst(e, w.Stage == WardenStage.Riot ? new Rgba(1f, 0.5f, 0.2f) : new Rgba(0.35f, 0.65f, 1f));
                }
                e.Phase = (byte)w.Turn;
                return;
            }
            if (NextStage(e.Type, (byte)w.Stage, frac, out to) && (to.Stage != (byte)WardenStage.LastStand || w.Turn != WardenTurn.Charge || crashed))
            {
                StartWardenTransition(e, (WardenStage)to.Stage);  // (into the Last Stand it puts on its armor, a charge finishing first; the rioters scatter)
                return;
            }

            w.TurnT += dt;
            switch (w.Turn)
            {
                case WardenTurn.Light:
                    TickSearchlight(e, w, target, dt);
                    break;
                case WardenTurn.Cross:
                {
                    // Each 3 s: dash 1 s to a new spot in the middle of the arena, then plant and fire for 2 s.
                    int plant = (int)(w.TurnT / CrossPlant);
                    if (plant != w.Plant)
                    {
                        w.Plant = plant;
                        BroadcastSound(Sfx.BossWhoosh);  // dashes to its next plant
                        for (int tries = 0; tries < 8; tries++)
                        {
                            e.Waypoint = new V2(Rand(Width * 0.28f, Width * 0.72f), Rand(Height * 0.3f, Height * 0.7f));
                            float d = e.Waypoint.DistanceTo(e.Pos);
                            if (d > 160f && d < 330f) break;
                        }
                    }
                    bool wasDashing = w.Dashing;
                    w.Dashing = MathX.Fmod(w.TurnT, CrossPlant) < CrossDash;
                    if (wasDashing && !w.Dashing)
                        BroadcastSound(Sfx.BossPulse);  // plants its feet (softly: every 3 s through the turn)
                    // At the same time, the gates: three, 4 s apart, top then bottom then top; gas with the 1st and 3rd.
                    if (w.GatesSent < 3 && w.TurnT >= 0.2f + w.GatesSent * GateEvery)
                    {
                        AddWardenGate(w, w.GateSide);  // all from the same edge, so two can never close in on you
                        BroadcastSound(w.GatesSent == 0 ? Sfx.BossSiren : Sfx.BossLaserWarn);  // the lockdown alarm, then each gate's warning
                        if (w.GatesSent != 1)
                            LobGas(e, target);
                        w.GatesSent++;
                    }
                    break;
                }
                case WardenTurn.Gas:
                    // Two volleys of canisters in a pattern (a different one each time), with lanes of clear air between.
                    if ((w.GatesSent == 0 && w.TurnT >= GasVolley1) || (w.GatesSent == 1 && w.TurnT >= GasVolley2))
                    {
                        GasBarrage(e, w.GatesSent == 0 ? -1 : lastGasPattern);
                        w.GatesSent++;
                    }
                    break;
                case WardenTurn.Cage:
                    TickCageTurn(w);
                    break;
                case WardenTurn.Rioters:
                {
                    // Two doors burst open at once, two more 3 s later; the Warden holds its shield toward its target.
                    if (w.DoorsOpened == 0 || (w.DoorsOpened == 2 && w.TurnT >= 3f))
                        OpenRiotDoors(w, 2);
                    if (target != null)
                    {
                        float want = (target.Pos - e.Pos).Angle, diff = MathX.WrapPi(want - w.Aux);
                        w.Aux += Math.Max(-ShieldTurn * dt, Math.Min(ShieldTurn * dt, diff));
                    }
                    int left = CountRioters();
                    if (w.TurnT >= RiotTime && left > 0 && !w.GuardsCalled)
                    {
                        CallGuards(w, left);  // too slow: the guards come in to beat them down
                        w.TurnLen = RiotTime + RiotOvertime;
                    }
                    if (w.TurnT > 4f && left == 0)
                        w.TurnT = w.TurnLen;  // all dealt with: on to the charge
                    break;
                }
                case WardenTurn.Charge:
                    if (w.TurnT >= ChargeWarn && w.ChargeLeft > 0f)
                    {
                        if (w.TurnT - dt < ChargeWarn)
                            BroadcastSound(Sfx.BossWhoosh);  // off it goes
                        // MoveEnemy moves it; count the distance, and stop at a wall.
                        w.ChargeLeft -= ChargeSpeed * dt;
                        V2 next = e.Pos + V2.FromAngle(w.Aux) * ChargeSpeed * dt;
                        if (ClampToArena(next, e.Radius).DistanceTo(next) > 1f)
                        {
                            CrashWarden(e, w);
                        }
                    }
                    break;
                case WardenTurn.LastStand:
                    // The alarm: its searchlight hunts you through the dark (it can't catch you now), and can still
                    // be led across it.
                    if (target != null && !target.Downed)
                        w.Light += (target.Pos - w.Light).LimitLength(LightSpeed * dt);
                    break;
            }
            CheckExposed(e, w, dt);
            e.Phase = (byte)w.Turn;
            if (w.Turn == WardenTurn.Rioters || w.Turn == WardenTurn.Charge)
                e.Facing = w.Aux;
            RiotersReachWarden(e);
            GuardsBeatRioters(dt);

            bool waitForNet = w.Turn == WardenTurn.Light && (w.LightMode == WardenLight.Lock || w.LightMode == WardenLight.Net);
            if (w.Stage != WardenStage.LastStand && w.TurnT >= w.TurnLen && !waitForNet)
                NextWardenTurn(e, w, target);
        }

        /// A new phase starts with a bang: a flash and a wide ring from the boss, and a few small health orbs.
        void StageStartBurst(Enemy e, Rgba color)
        {
            BroadcastFx(FxKind.Boom, e.Pos, Rgba.White, e.Radius + 70f, 0.4f, Sfx.BigExplode);
            BroadcastFx(FxKind.Ring, e.Pos, color, 1100f, 0.9f, Sfx.None);
            StageOrbs(e.Pos, e.Radius);
        }

        /// A boss changing phase knocks a few small health orbs loose: StageOrbBase plus one per player, scattered in a
        /// ring just outside it (every boss's StageStartBurst, and the Twin Reapers fusing and splitting).
        void StageOrbs(V2 at, float radius)
        {
            int n = StageOrbBase + Players.Count;
            float turn = (float)orbRng.NextDouble() * MathX.Tau;
            for (int i = 0; i < n; i++)
            {
                float a = turn + MathX.Tau * i / n + ((float)orbRng.NextDouble() - 0.5f) * 0.5f;
                SpawnOrb(at + V2.FromAngle(a) * (radius + 70f + 70f * (float)orbRng.NextDouble()), false);
            }
        }

        Random orbRng => sideRng;  // its own rolls (Game.cs), so the orbs don't change the bosses' random choices (or seeded tests)

        void EnterWardenStage(Enemy e, WardenStage stage)
        {
            var w = WardenOf(e);
            w.Stage = stage;
            w.Step = -1;
            if (stage == WardenStage.LastStand)
            {
                ClearRioters();
                w.Armor = w.ArmorMax = e.MaxHp * WardenArmorFrac;
            }
            NextWardenTurn(e, w, null);
            if (stage == WardenStage.LastStand)
            {
                w.LightMode = WardenLight.Follow;  // the alarm: lights out, the searchlight comes on (WardenLook.cs)
                w.LightT = 0f;
                w.Light = w.LightDisp = new V2(Width / 2f, BossLo.Y + 110f);
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.15f, 0.1f), 1200f, 1f, Sfx.BossSiren);
            }
            DoLog("the Warden: " + stage);
        }

        void StartWardenTransition(Enemy e, WardenStage to)
        {
            var w = WardenOf(e);
            w.TransT = WardenTransTime;
            w.TransTo = to;
            w.LightMode = WardenLight.Off;
            w.ExposedT = w.StunT = w.FanWarn = 0f;
            w.Gates.Clear();
            w.Cages.Clear();
            w.NetId = 0;  // a net in the air drops (HoldNetted lets them go)
            ClearRioters();
            ClearWardenShields(e);  // WardenFaction.cs
            HostClearEnemyBullets();  // (and the gas)
            BroadcastFx(FxKind.Ring, e.Pos, to == WardenStage.Riot ? new Rgba(1f, 0.5f, 0.2f) : to == WardenStage.LastStand ? new Rgba(0.6f, 0.75f, 0.95f) : new Rgba(0.35f, 0.65f, 1f), 900f, 0.8f, Sfx.BossChime);
            if (to == WardenStage.Riot)
                for (int i = 0; i < RiotDoors.Length; i++)
                    BroadcastFx(FxKind.Boom, RiotDoorAt(i), new Rgba(1f, 0.55f, 0.2f), 90f, 0.6f, Sfx.None);
            DoLog("the Warden: changing to " + to);
        }

        void NextWardenTurn(Enemy e, WardenState w, Player target)
        {
            if (w.Turn == WardenTurn.Rioters)
                ClearRioters();  // whoever's left scatters
            w.NextTurn(this, StageTurns, StageTimes);
            w.Dashing = false;
            w.Plant = -1;
            w.StunShotAt = 1.5f;  // the last stand's first stun round
            w.GatesSent = 0;
            w.DoorsOpened = 0;
            w.GuardsCalled = false;
            w.LightMode = WardenLight.Off;
            w.FanWarn = 0f;
            fanPending = false;
            e.FireT = 0.3f;
            ClearTaserGuards(e);  // last turn's guards go; this turn's come in below (WardenFaction.cs)
            switch (w.Turn)
            {
                case WardenTurn.LastStand:
                    SendTaserGuards(e, WardenTaserStand);  // the stun rounds come from a guard in the dark
                    break;
                case WardenTurn.Light:
                    SendRiotShields(e);  // two Riot Shields to herd you into the light (WardenFaction.cs)
                    SendTaserGuards(e, WardenTaserLight);  // and two Taser Guards: the stun shots that get you caught
                    w.LightMode = WardenLight.Follow;
                    w.LightT = 0f;
                    w.Caught = 0f;
                    w.Light = w.LightDisp = new V2(Width / 2f, BossLo.Y + 110f);  // comes out of the watchtower at the top
                    break;
                case WardenTurn.Cross:
                    w.Dashing = true;
                    w.GateSide = -w.GateSide;  // the next cross turn's gates come from the other edge
                    break;
                case WardenTurn.Charge:
                {
                    var t = target ?? PlayerOrNull(e.TargetId);
                    w.Aux = t != null ? (t.Pos - e.Pos).Angle : (ArenaMid - e.Pos).Angle;
                    w.ChargeLeft = ChargeLength;
                    break;
                }
                case WardenTurn.Rioters:
                {
                    var t = target ?? PlayerOrNull(e.TargetId);
                    w.Aux = t != null ? (t.Pos - e.Pos).Angle : 0f;
                    w.RiotShield = w.RiotShieldMax = e.MaxHp * WardenShieldFrac;  // a fresh shield
                    w.RioterDealt = 0f;
                    break;
                }
            }
        }

        /// The Warden's guns, per turn (EnemyFire calls this when its timer runs out).
        void WardenFire(Enemy e, V2 tpos)
        {
            var w = WardenOf(e);
            float aim = (tpos - e.Pos).Angle;
            if (w.TransT > 0f || w.StunT > 0f || w.ExposedT > 0f)
            {
                e.FireT = 0.2f;  // changing phase, stunned, or blinded by its own light
                w.FanWarn = 0f;
                return;
            }
            switch (w.Turn)
            {
                case WardenTurn.Rings:  // slow rings of big orbs
                    e.FireT = RingEvery;
                    e.Ang += 0.12f;
                    EnemyRing(e, 26, e.Ang, 110f, Defs.BigShot);
                    break;
                case WardenTurn.Spiral:  // four-armed spiral, standing still
                    e.FireT = SpiralEvery;
                    e.Ang += SpiralTurn;
                    EnemyRing(e, 4, e.Ang, 150f, Defs.SmallShot);
                    break;
                case WardenTurn.Fan:  // aimed fan: red lines first (aimed then), the volley FanWarnTime later
                    if (!fanPending)
                    {
                        w.FanAim = aim;
                        w.FanWarn = FanWarnTime;
                        e.FireT = FanWarnTime;
                        fanPending = true;
                        if (w.TurnT < FanWarnTime + 0.5f)
                            BroadcastSound(Sfx.BossLaserWarn);  // the first red lines of the turn (not every volley)
                        break;
                    }
                    e.FireT = FanEvery - FanWarnTime;
                    fanPending = false;
                    for (int i = 0; i < 9; i++)
                        EnemyShot(e, w.FanAim + (i - 4) * 0.12f, 210f, Defs.PierceShot);
                    break;
                case WardenTurn.Light:  // no guns of its own: the Taser Guards it sends do the stunning (WardenFaction.cs)
                    e.FireT = StunEvery;
                    break;
                case WardenTurn.Gas:  // slow aimed bursts through the gas
                    if (Math.Abs(w.TurnT - GasVolley2) < GasArm)
                    {
                        e.FireT = 0.02f;  // (once it's thrown)
                        break;
                    }
                    e.FireT = GasBurstEvery;
                    if (w.TurnT > GasBurstsAt)
                        for (int i = -1; i <= 1; i++)
                            EnemyShot(e, aim + i * 0.14f, 200f, Defs.SmallShot);
                    break;
                case WardenTurn.Cage:  // the same between the cages
                    e.FireT = GasBurstEvery;
                    if (w.TurnT > CageShotsAt)
                        for (int i = -1; i <= 1; i++)
                            EnemyShot(e, aim + i * 0.14f, 200f, Defs.SmallShot);
                    break;
                case WardenTurn.Cross:  // planted: straight streams up, down, left and right
                    e.FireT = 0.075f;
                    if (!w.Dashing)
                        EnemyRing(e, 4, 0f, 240f, Defs.SmallShot);
                    break;
                case WardenTurn.Rioters:  // a slow shotgun from behind the shield
                    e.FireT = RiotShotEvery;
                    if (w.TurnT > RiotShotsAt)
                        for (int i = 0; i < 7; i++)
                            EnemyShot(e, w.Aux + (i - 3) * 0.11f, 230f, Defs.SmallShot);
                    break;
                case WardenTurn.Charge:  // a trail of shots to both sides as it charges
                    e.FireT = 0.035f;
                    if (w.TurnT >= ChargeWarn && w.ChargeLeft > 0f)
                    {
                        SpawnBullet(Defs.SmallShot, e.Pos, V2.FromAngle(w.Aux + MathX.Pi / 2f) * 90f, 0f, 8f, Defs.BulletDamage(Defs.SmallShot), 0, true).Source = e.Type;
                        SpawnBullet(Defs.SmallShot, e.Pos, V2.FromAngle(w.Aux - MathX.Pi / 2f) * 90f, 0f, 8f, Defs.BulletDamage(Defs.SmallShot), 0, true).Source = e.Type;
                    }
                    break;
                case WardenTurn.LastStand:  // in the middle: long "+" bursts turning 45 degrees each time, a ring per pause, stun rounds
                {
                    e.FireT = 0.075f;
                    if (e.Pos.FartherThan(ArenaMid, 8f))
                        break;
                    int cycle = (int)(w.TurnT / LastStandCycle);
                    float into = w.TurnT - cycle * LastStandCycle, facing = LastStandFacing(w.TurnT);
                    if (cycle != w.Plant)  // a pause begins: one orb ring
                    {
                        w.Plant = cycle;
                        EnemyRing(e, 26, facing + MathX.Pi / 4f, 110f, Defs.BigShot);
                    }
                    if (into >= LastStandGap)  // the burst: straight streams along its four faces
                        EnemyRing(e, 4, facing, 240f, Defs.SmallShot);
                    break;
                }
                default:  // a breather
                    e.FireT = 0.1f;
                    break;
            }
        }

        bool fanPending;  // host: a fan volley has been warned of and fires next

        /// The turn before (-1) or after (+1) this one in its phase's round.
        public static WardenTurn WardenTurnBeside(WardenState w, int by) => w.Beside(StageTurns, by);

        /// Every host tick: when its next volley leaves. It fires faster the later the wave and the harder the difficulty (`pace`: seconds of
        /// FireT a second), so its moves are timed by this (WardenMoves.cs), in the breather before a turn too.
        void WardenBeat(Enemy e, float pace)
        {
            var w = e.Warden;
            if (w == null || pace <= 0f)
                return;
            bool rest = w.Turn == WardenTurn.Rest;
            var turn = rest ? WardenTurnBeside(w, 1) : w.Turn;
            float every = turn == WardenTurn.Rings ? RingEvery : turn == WardenTurn.Fan ? FanEvery : turn == WardenTurn.Spiral ? SpiralEvery
                : turn == WardenTurn.Gas || turn == WardenTurn.Cage ? GasBurstEvery : turn == WardenTurn.Rioters ? RiotShotEvery : 0f;
            float at = rest ? 0f : w.TurnT, left = rest ? 0.3f : Math.Max(0f, e.FireT);  // (NextWardenTurn: its first is 0.3 in)
            if (turn == WardenTurn.Fan && (rest || !fanPending))
                left += FanWarnTime;
            w.ShotEvery = every / pace;
            left /= pace;
            float from = turn == WardenTurn.Gas ? GasBurstsAt : turn == WardenTurn.Cage ? CageShotsAt : turn == WardenTurn.Rioters ? RiotShotsAt : 0f;
            while (every > 0f && at + left <= from)
                left += w.ShotEvery;  // (that one is held back)
            if (turn == WardenTurn.Gas && Math.Abs(at + left - GasVolley2) < GasArm)
                left = GasVolley2 + GasArm - at;
            w.ShotIn = every <= 0f ? 0f : left + (rest ? Math.Max(0f, w.TurnLen - w.TurnT) : 0f);
            if (w.Turn == WardenTurn.Spiral)
                w.Aux = e.Ang + SpiralTurn * Math.Min(1f, Math.Max(0f, 1f - e.FireT / SpiralEvery));
        }

        // --- The searchlight ------------------------------------------------------------------------

        /// Its own searchlight held on it (the pool's middle over its body) for ExposeCatch seconds blinds it.
        void CheckExposed(Enemy e, WardenState w, float dt)
        {
            bool lit = (w.LightMode == WardenLight.Follow || w.LightMode == WardenLight.Lock) && w.ExposedT <= 0f && w.ExposeCd <= 0f
                && w.Light.CloserThan(e.Pos, LightRadius * 0.5f + e.Radius * 0.5f);
            w.ExposeHold = lit ? w.ExposeHold + dt : 0f;
            if (w.ExposeHold < ExposeCatch)
                return;
            w.ExposeHold = 0f;
            w.ExposedT = ExposeTime;
            w.ExposeCd = ExposeTime + ExposeCooldown;
            w.FanWarn = 0f;
            fanPending = false;
            BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.97f, 0.8f), e.Radius + 60f, 0.5f, Sfx.BossShift);
            DoLog("the Warden is caught in its own light");
        }

        /// A hit its riot shield stopped (WearShield, EnemyAI.cs): the shield wears, cracking in three steps, then breaks.
        void WearWardenShield(Enemy e, float amount)
        {
            var w = e.Warden;
            if (w == null || w.Turn != WardenTurn.Rioters || w.RiotShield <= 0f || w.RiotShieldMax <= 0f)
                return;
            int before = WardenShieldCrack(w);
            w.RiotShield = Math.Max(0f, w.RiotShield - amount);
            int after = WardenShieldCrack(w);
            if (after == before)
                return;
            V2 front = e.Pos + V2.FromAngle(w.Aux) * (e.Radius + 16f);
            if (w.RiotShield <= 0f)
            {
                BroadcastFx(FxKind.Boom, front, new Rgba(0.8f, 0.88f, 1f), e.Radius + 50f, 0.45f, Sfx.BossCrack);  // shattered
                DoLog("the Warden's riot shield breaks");
            }
            else
                BroadcastFx(FxKind.Spark, front, new Rgba(0.8f, 0.88f, 1f), 30f, 0.3f, Sfx.Clang);  // a crack
        }

        /// How cracked its riot shield is: 0 whole, 1-3 cracking, 4 broken.
        public static int WardenShieldCrack(WardenState w)
        {
            if (w.RiotShieldMax <= 0f)
                return 0;
            float f = w.RiotShield / w.RiotShieldMax;
            return f <= 0f ? 4 : f <= 0.25f ? 3 : f <= 0.5f ? 2 : f <= 0.75f ? 1 : 0;
        }

        /// Its riot shield broken this riot turn: it takes RiotBrokenMult (HurtEnemy).
        public static bool WardenShieldBroken(Enemy e) => e.Type == EnemyType.Warden && e.Warden != null && e.Warden.Turn == WardenTurn.Rioters
            && e.Warden.RiotShieldMax > 0f && e.Warden.RiotShield <= 0f && e.Warden.TransT <= 0f;

        /// Host, from HurtEnemy: the last stand's armor takes the hit first. True if it took all of it.
        bool WardenArmorTakes(Enemy e, ref float dmg)
        {
            var w = e.Warden;
            if (w == null || w.Armor <= 0f || dmg <= 0f)
                return false;
            float took = Math.Min(dmg, w.Armor);
            w.Armor -= took;
            dmg -= took;
            if (w.Armor <= 0f)
            {
                w.Armor = 0f;
                BroadcastFx(FxKind.Boom, e.Pos, new Rgba(0.6f, 0.75f, 0.95f), e.Radius + 80f, 0.5f, Sfx.BossCrack);  // the armor breaks
                DoLog("the Warden's armor breaks");
            }
            return dmg <= 0f;
        }

        public static bool WardenExposed(Enemy e) => e.Type == EnemyType.Warden && e.Warden != null && e.Warden.ExposedT > 0f && e.Warden.TransT <= 0f;

        /// A stun shot parried back at the Warden (Combat.cs): frozen for WardenStunTime.
        void StunWarden(Enemy e)
        {
            var w = WardenOf(e);
            if (w.TransT > 0f)
                return;
            w.StunT = WardenStunTime;
            w.FanWarn = 0f;
            fanPending = false;
            BroadcastFx(FxKind.Spark, e.Pos, Defs.BulletColor(Defs.StunShot), e.Radius + 30f, 0.5f, Sfx.SpellZap);
            DoLog("the Warden is stunned by its own shot");
        }

        /// His baton charge ran into a wall: he's dazed.
        void CrashWarden(Enemy e, WardenState w)
        {
            w.ChargeLeft = 0f;
            w.StunT = WardenCrashTime;
            BroadcastFx(FxKind.Boom, e.Pos + V2.FromAngle(w.Aux) * e.Radius, new Rgba(0.85f, 0.82f, 0.78f), e.Radius + 40f, 0.4f, Sfx.BossSlam);
            DoLog("the Warden charges into a wall");
        }

        void TickSearchlight(Enemy e, WardenState w, Player target, float dt)
        {
            w.LightT += dt;
            switch (w.LightMode)
            {
                case WardenLight.Follow:
                {
                    if (target != null && !target.Downed)
                        w.Light += (target.Pos - w.Light).LimitLength(LightSpeed * dt);
                    // Anyone standing in its bright middle gets caught (not someone already in a Holding Cell).
                    bool inside = false;
                    foreach (var p in Players.Values)
                        if (!p.Downed && !InCellZone(p.Pos) && p.Pos.CloserThan(w.Light, LightRadius * 0.6f))
                            inside = true;
                    w.Caught = inside ? w.Caught + dt : Math.Max(0f, w.Caught - dt * 1.5f);
                    if (w.Caught >= LightCatch)
                    {
                        w.LightMode = WardenLight.Lock;
                        w.LightT = 0f;
                        w.Caught = 0f;
                        BroadcastSound(Sfx.BossLaserWarn);  // lock-on
                        DoLog("the searchlight caught someone");
                    }
                    break;
                }
                case WardenLight.Lock:
                    if (target != null && !target.Downed)
                        w.Light += (target.Pos - w.Light).LimitLength(LightSpeed * dt);
                    if (w.LightT >= LightLock)
                    {
                        Player caught = null;  // whoever is nearest the middle of the light
                        foreach (var p in Players.Values)
                            if (!p.Downed && !InCellZone(p.Pos) && p.Pos.CloserThan(w.Light, LightRadius * 1.2f)
                                && (caught == null || p.Pos.DistanceSq(w.Light) < caught.Pos.DistanceSq(w.Light)))
                                caught = p;
                        w.LightT = 0f;
                        if (caught == null)
                        {
                            w.LightMode = WardenLight.Follow;  // they slipped out of it
                            break;
                        }
                        w.LightMode = WardenLight.Net;
                        w.NetId = caught.Id;
                        w.NetT = 0f;
                        w.NetFrom = e.Pos;
                        caught.InvulnT = Math.Max(caught.InvulnT, NetMoveAt + 0.2f);  // wrapped up: nothing else lands on them
                        BroadcastSound(Sfx.Throw);
                        DoLog("the Warden throws its net at player " + caught.Id);
                    }
                    break;
                case WardenLight.Net:
                {
                    // Dark while the net flies and wraps them; then they're taken to a Holding Cell (HoldingCell.cs).
                    Player p;
                    float was = w.NetT;
                    w.NetT += dt;
                    if (!Players.TryGetValue(w.NetId, out p) || p.Downed)
                        w.NetId = 0;
                    else
                    {
                        if (was < NetFlight && w.NetT >= NetFlight)
                            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.82f, 0.74f, 0.55f), 46f, 0.3f, Sfx.BossCage);  // it wraps round them
                        if (w.NetT >= NetMoveAt)
                        {
                            JailPlayer(p, p.Pos);
                            w.NetId = 0;
                        }
                    }
                    if (w.NetId == 0)
                    {
                        w.LightMode = WardenLight.Follow;
                        w.LightT = 0f;
                        w.Light = TowerLightStart;
                    }
                    break;
                }
            }
        }

        /// Where the light comes back on after a net: just out from the tower.
        static readonly V2 TowerLightStart = new V2(160f, 140f);

        // --- The gates and the gas ------------------------------------------------------------------

        void AddWardenGate(WardenState w, float dir)
        {
            var g = new WardenGate { Dir = dir, Front = GateStart(dir), Warn = GateWarn };
            // The door gaps sit near the side walls, outside where the cross ever plants (28-72% of the width),
            // so its vertical stream can never block one: every quadrant the cross makes has a way through. The lock
            // sits in the middle stretch, far from both doors. All three are rolled clear of any tear gas already
            // down or on its way.
            for (int tries = 0; tries < 12; tries++)
            {
                float x0 = BossLo.X, span = BossHi.X - x0;
                g.Gap1 = Rand(x0 + 70f, x0 + span * 0.28f - GateDoor - 40f);
                g.Gap2 = Rand(x0 + span * 0.72f + 40f, x0 + span - GateDoor - 70f);
                g.LockX = Rand(x0 + span * 0.36f, x0 + span * 0.64f);
                bool clear = true;
                foreach (var pt in Patches.Values)
                    if (pt.Kind == PatchKind.Gas && InGateLanes(g, pt.Pos.X, pt.Radius))
                        clear = false;
                if (clear)
                    break;
            }
            g.LockHp = LockHits;
            w.Gates.Add(g);
        }

        float GateStart(float dir) => dir > 0f ? BossLo.Y + 6f : BossHi.Y - 6f;

        /// How long a gate has moved for, this long after its warning ended: it stops once it's GateHoldIn px in.
        static float GateMoved(float since)
        {
            float stopAt = GateHoldIn / GateSpeed;
            return since < stopAt ? since : since < stopAt + GateHold ? stopAt : since - GateHold;
        }

        /// Where a gate's front row will be in `t` s (a bot reads ahead with it).
        public float GateFrontIn(WardenGate g, float t)
        {
            float since = t - g.Warn;
            return since <= 0f ? GateStart(g.Dir) : GateStart(g.Dir) + g.Dir * GateSpeed * GateMoved(since);
        }

        /// The gate has stopped just inside the arena, about to carry on.
        public static bool GateHolding(WardenGate g)
        {
            float since = -g.Warn, stopAt = GateHoldIn / GateSpeed;
            return since >= stopAt && since < stopAt + GateHold;
        }

        public static float GateBack(WardenGate g) => g.Front - g.Dir * (GateRows - 1) * GateRowGap;

        public static bool InGateGap(WardenGate g, float x) => (x > g.Gap1 + 4f && x < g.Gap1 + GateDoor - 4f) || (x > g.Gap2 + 4f && x < g.Gap2 + GateDoor - 4f)
            || (g.LockOpen && Math.Abs(x - g.LockX) < LockDoor / 2f - 4f);

        /// Is this point on a gate's gold lock (a moving gate's, still locked)?
        public static bool OnGateLock(WardenGate g, V2 p, float r)
        {
            if (g.Warn > 0f || g.LockOpen)
                return false;
            float back = GateBack(g), lo = Math.Min(g.Front, back) - GateBulletR - 3f, hi = Math.Max(g.Front, back) + GateBulletR + 3f;
            return Math.Abs(p.X - g.LockX) < LockW / 2f + r && p.Y > lo - r && p.Y < hi + r;
        }

        /// Host, in Collide: does one of your shots hit a gate's lock? Each takes a hit off it; the last opens a third
        /// door there.
        bool GateLockHit(Bullet b)
        {
            var e = TheWarden();
            if (e == null || e.Warden == null || e.Warden.Gates.Count == 0)
                return false;
            foreach (var g in e.Warden.Gates)
            {
                if (!OnGateLock(g, b.Pos, b.Radius))
                    continue;
                TakeLockHit(g);
                return true;
            }
            return false;
        }

        /// One hit off a gate's lock; the last opens the third door.
        void TakeLockHit(WardenGate g)
        {
            V2 at = new V2(g.LockX, (g.Front + GateBack(g)) / 2f);
            if (--g.LockHp <= 0)
            {
                g.LockOpen = true;
                BroadcastFx(FxKind.Boom, at, Rgba.Gold, 60f, 0.4f, Sfx.Clang);
                DoLog("a gate's lock was shot out");
            }
            else
                BroadcastFx(FxKind.Spark, at, new Rgba(1f, 0.85f, 0.4f), 14f, 0.15f, Sfx.Hit);
        }

        /// Host: something that isn't a plain bullet (a blast, a melee swing, a beam) reaches the lock if `reaches`
        /// says so for any point along it (the lock counts as a target LockW/2 wide). Each gate takes one hit per strike.
        void GateLockStrike(Func<V2, bool> reaches)
        {
            if (HoldingCells.Count > 0)
                CellLockStrike(reaches);  // a Holding Cell's padlock too (HoldingCell.cs)
            var e = TheWarden();
            if (e == null || e.Warden == null)
                return;
            CageStrike(e.Warden, reaches);  // a teammate's cage (WardenCage.cs)
            foreach (var g in e.Warden.Gates)
            {
                if (g.Warn > 0f || g.LockOpen)
                    continue;
                float back = GateBack(g), lo = Math.Min(g.Front, back), hi = Math.Max(g.Front, back);
                for (float y = lo; ; y += 16f)
                {
                    if (reaches(new V2(g.LockX, Math.Min(y, hi))))
                    {
                        TakeLockHit(g);
                        break;
                    }
                    if (y >= hi)
                        break;
                }
            }
        }

        /// Host: a blast (grenade, boulder, flak, bomblet) breaks the lock if it reaches it.
        void GateLockBlast(V2 at, float radius, int owner)
        {
            if (owner != 0)
                GateLockStrike(q => q.CloserThan(at, radius + LockW / 2f));
        }

        /// Moves the gates along (every game: the host, and clients between snapshots).
        void AdvanceGates(WardenState w, float dt)
        {
            // Warn keeps counting down past 0 (it's replicated), so -Warn is how long the gate has been live and
            // every game puts it in the same place, stop included.
            foreach (var g in w.Gates)
            {
                g.Warn -= dt;
                if (g.Warn <= 0f)
                    g.Front = GateStart(g.Dir) + g.Dir * GateSpeed * GateMoved(-g.Warn);
            }
            float gateTop = BossLo.Y, gateBottom = BossHi.Y;
            w.Gates.RemoveAll(g => g.Dir > 0f ? GateBack(g) > gateBottom + 20f : GateBack(g) < gateTop - 20f);
        }

        /// Host: move the gates and hurt whoever they touch: once per gate, and once more if it rolls over you
        /// against the edge. (The shove itself happens on each player's own game.)
        void TickWardenGates(WardenState w, float dt)
        {
            AdvanceGates(w, dt);
            foreach (var g in w.Gates)
            {
                if (g.Warn > 0f)
                    continue;
                float back = GateBack(g), lo = Math.Min(g.Front, back), hi = Math.Max(g.Front, back);
                foreach (var p in Players.Values)
                {
                    if (p.Downed)
                        continue;
                    float pad = GateBulletR + p.Def.HitR;
                    if (p.Pos.Y < lo - pad || p.Pos.Y > hi + pad || InGateGap(g, p.Pos.X))
                        continue;
                    if (g.Hit.Add(p.Id) && p.InvulnT <= 0f)  // invulnerable (revive, Lifeline, Leap Slam): it rolls over you
                        Damage(p, GateDamage, "The Warden (gate)");  // once a gate (pinned at the edge, it rolls over you without hurting again)
                }
            }
        }

        /// Your own game: a gate shoves you back out the side you came from, or carries you in front of it;
        /// pinned against the edge, it rolls over you and you end up behind it.
        void WardenGatePush(Player me, V2 before)
        {
            var e = TheWarden();
            if (e == null || e.Warden == null || me.Downed)
                return;
            foreach (var g in e.Warden.Gates)
            {
                if (g.Warn > 0f)
                    continue;
                float back = GateBack(g), pad = GateBulletR + me.Def.HitR;
                if (me.Pos.Y < Math.Min(g.Front, back) - pad || me.Pos.Y > Math.Max(g.Front, back) + pad || InGateGap(g, me.Pos.X))
                    continue;
                bool ahead = (before.Y - (g.Front + back) / 2f) * g.Dir > 0f;
                float y = ahead ? g.Front + g.Dir * (pad + 2f) : back - g.Dir * (pad + 2f);
                if (y < BossLo.Y + me.Def.HitR || y > BossHi.Y - me.Def.HitR)
                    y = back - g.Dir * (pad + 2f);  // pinned: it rolls over you
                me.Pos = new V2(me.Pos.X, y);
            }
        }

        /// A gas canister lobbed near the Warden's target: it lands after 1 s (marked), then a cloud for 5 s.
        void LobGas(Enemy e, Player target)
        {
            V2 near = target != null ? target.Pos : RandomInArena(120f);
            V2 at = near;
            for (int tries = 0; tries < 16; tries++)
            {
                at = ClampToArena(near + RandDir() * Rand(60f, 220f), 100f);
                if (at.CloserThan(e.Pos, GasRadius + e.Radius))
                    at = ClampToArena(at + (at - e.Pos).Normalized() * (GasRadius + e.Radius), 100f);  // not on the Warden
                if (!InDoorLane(e.Warden, at.X))
                    break;  // and never across a gate's door (or its lock), so the way through stays clear
            }
            float left = BossLo.X, right = BossHi.X;
            for (float d = 10f; InDoorLane(e.Warden, at.X) && d < right - left; d += 10f)  // every try fell in a lane: slide sideways to the nearest clear spot
                foreach (float x in new[] { at.X - d, at.X + d })
                    if (x >= left + 100f && x <= right - 100f && !InDoorLane(e.Warden, x))
                    {
                        at = new V2(x, at.Y);
                        break;
                    }
            SpawnPatchAt(PatchKind.Gas, at, GasFlight, GasFlight + GasLife, GasRadius, GasRadius);
            BroadcastFx(FxKind.Target, at, new Rgba(0.6f, 0.95f, 0.4f), GasRadius, GasFlight, Sfx.Throw);
        }

        /// Would a cloud here cover the newest gate's doors, or the lock that could become one? (Each gate's doors are
        /// rolled clear of the gas already down, in AddWardenGate, so older clouds keep out of the way too.)
        static bool InDoorLane(WardenState w, float x)
        {
            if (w == null || w.Gates.Count == 0)
                return false;
            return InGateLanes(w.Gates[w.Gates.Count - 1], x, GasRadius);
        }

        static bool InGateLanes(WardenGate g, float x, float pad) =>
            Math.Abs(x - (g.Gap1 + GateDoor / 2f)) < GateDoor / 2f + pad || Math.Abs(x - (g.Gap2 + GateDoor / 2f)) < GateDoor / 2f + pad
            || Math.Abs(x - g.LockX) < LockDoor / 2f + pad;

        // The barrage's patterns, as shares of the arena: canisters land on these spots, leaving lanes between.
        static readonly V2[][] GasPatterns =
        {
            new[] { new V2(0.22f, 0.3f), new V2(0.22f, 0.7f), new V2(0.5f, 0.3f), new V2(0.5f, 0.7f), new V2(0.78f, 0.3f), new V2(0.78f, 0.7f) },  // columns
            new[] { new V2(0.17f, 0.27f), new V2(0.5f, 0.27f), new V2(0.83f, 0.27f), new V2(0.33f, 0.73f), new V2(0.67f, 0.73f) },              // two rows, staggered
            new[] { new V2(0.2f, 0.22f), new V2(0.38f, 0.5f), new V2(0.56f, 0.78f), new V2(0.44f, 0.22f), new V2(0.62f, 0.5f), new V2(0.8f, 0.78f) },  // two diagonals
            null,  // a ring round the Warden
        };
        int lastGasPattern = -1;

        /// One volley of the barrage: canisters onto a pattern (not the one just used), each marked where it lands.
        void GasBarrage(Enemy e, int notThis)
        {
            int k;
            do k = rng.Next(GasPatterns.Length); while (k == notThis);
            lastGasPattern = k;
            bool flip = rng.Next(2) == 0;
            var spots = new List<V2>();
            if (GasPatterns[k] == null)
                for (int i = 0; i < 6; i++)
                    spots.Add(ClampToArena(e.Pos + V2.FromAngle(MathX.Tau * i / 6f + (float)rng.NextDouble()) * 270f, 100f));
            else
                foreach (var f in GasPatterns[k])
                    spots.Add(InBossBox(new V2((flip ? 1f - f.X : f.X) * Width, f.Y * Height)));  // (scaled into a stretched arena)
            foreach (var at in spots)
            {
                if (at.CloserThan(e.Pos, GasRadius + e.Radius))
                    continue;  // not on the Warden
                SpawnPatchAt(PatchKind.Gas, at, GasFlight, GasFlight + GasLife, GasRadius, GasRadius);
                BroadcastFx(FxKind.Target, at, new Rgba(0.6f, 0.95f, 0.4f), GasRadius, GasFlight, Sfx.None);
            }
            BroadcastSound(Sfx.Throw);
        }

        void TickWardenGas(WardenState w, float dt)
        {
            w.GasTickT -= dt;
            if (w.GasTickT > 0f)
                return;
            w.GasTickT = 0.25f;
            foreach (var pt in Patches.Values)
            {
                if (pt.Kind != PatchKind.Gas || !pt.Active)
                    continue;
                foreach (var p in Players.Values)
                    if (Hittable(p) && p.Pos.CloserThan(pt.Pos, pt.Radius + p.Def.HitR))
                        DamageOverTime(p, GasDps * 0.25f, "The Warden (gas)");
            }
        }

        // --- The riot -------------------------------------------------------------------------------

        void OpenRiotDoors(WardenState w, int count)
        {
            if (w.DoorsOpened == 0)
                BroadcastSound(Sfx.BossSiren);  // the riot alarm
            var doors = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int k = 0; k < count && doors.Count > 0; k++)
            {
                int pick = doors[rng.Next(doors.Count)];
                doors.Remove(pick);
                V2 d = RiotDoorAt(pick), inward = RiotDoorInward(pick);
                int perDoor = BossAdds(RiotersPerDoor);  // (the tier's summons: BossRules.cs)
                for (int i = 0; i < perDoor; i++)  // three rows of three, pouring in
                    SpawnEnemyAt(EnemyType.Rioter, d + inward * (40f + (i / 3) * 30f) + inward.Orthogonal() * ((i % 3 - 1) * 30f), 0.3f + (i / 3) * 0.25f, 0);
                BroadcastFx(FxKind.Boom, d + inward * 20f, new Rgba(1f, 0.55f, 0.2f), 70f, 0.5f, Sfx.BossCrack);
                w.DoorsOpened++;
            }
        }

        int CountRioters()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.Rioter)
                    n++;
            return n;
        }

        void ClearRioters()
        {
            var ids = new List<int>();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.Rioter)
                    ids.Add(e.Id);
            foreach (int id in ids)
                Enemies.Remove(id);
        }

        /// The guards: one for every four rioters left (3-8), through the doors.
        void CallGuards(WardenState w, int rioters)
        {
            w.GuardsCalled = true;
            int n = BossAdds(Math.Max(GuardsMin, Math.Min(GuardsMax, (rioters + 3) / 4)));  // (the tier's summons: BossRules.cs)
            for (int i = 0; i < n; i++)
            {
                int k = (i + rng.Next(RiotDoors.Length)) % RiotDoors.Length;
                V2 d = RiotDoorAt(k), inward = RiotDoorInward(k);
                SpawnEnemyAt(EnemyType.Guard, d + inward * 40f + inward.Orthogonal() * Rand(-30f, 30f), 0.4f, 0);
                BroadcastFx(FxKind.Ring, d + inward * 30f, Defs.Get(EnemyType.Guard).Color, 70f, 0.5f, Sfx.None);
            }
            BroadcastFx(FxKind.Ring, ArenaMid, Defs.Get(EnemyType.Guard).Color, 900f, 0.7f, Sfx.BossCage);
            DoLog("the Warden's guards come in: " + n);
        }

        /// Guards swing their batons at any rioter in reach.
        void GuardsBeatRioters(float dt)
        {
            foreach (var g in Enemies.Values)
            {
                if (g.Type != EnemyType.Guard || g.SpawnT > 0f)
                    continue;
                g.T2 -= dt;
                if (g.T2 > 0f)
                    continue;
                Enemy hit = null;
                foreach (var r in Enemies.Values)
                    if (r.Type == EnemyType.Rioter && Targetable(r) && r.Pos.CloserThan(g.Pos, g.Radius + r.Radius + GuardReach))
                    {
                        hit = r;
                        break;
                    }
                if (hit == null)
                    continue;
                g.T2 = GuardSwing;
                g.Facing = (hit.Pos - g.Pos).Angle;
                BroadcastFx(FxKind.Slash, g.Pos, g.Pos + V2.FromAngle(g.Facing) * (g.Radius + 26f), new Rgba(0.6f, 0.75f, 1f), 0.9f, 0.16f, Sfx.SwingLight);
                hit.Hp -= GuardHit;  // a beating, not a kill anyone earns
                hit.LastHitBy = 0;
                if (hit.Hp <= 0f)
                    BroadcastFx(FxKind.Spark, hit.Pos, new Rgba(1f, 0.6f, 0.3f), 20f, 0.3f, Sfx.Hit);
            }
        }

        /// Guards go for the nearest rioter while any are left, then for the players.
        V2 GuardMove(Enemy e, V2 tpos)
        {
            V2 goal = tpos;
            if (TheWarden() == null || InCellZone(e.Pos))  // (in a Holding Cell: straight for its prisoner)
                return RouteTo(e, goal);  // a boss approach (Approaches.cs): no riot to put down, just you
            float best = float.MaxValue;
            foreach (var r in EnemiesOf(EnemyType.Rioter))  // (EnemyIndex.cs)
                if (r.SpawnT <= 0f && StillIn(r))
                {
                    float d = r.Pos.DistanceSq(e.Pos);
                    if (d < best)
                    {
                        best = d;
                        goal = r.Pos;
                    }
                }
            return RouteTo(e, goal);  // round walls and crates (LayoutRules.cs)
        }

        void ClearGuards()
        {
            var ids = new List<int>();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.Guard && !InCellZone(e.Pos))  // (a Holding Cell's guards stay: HoldingCell.cs)
                    ids.Add(e.Id);
            foreach (int id in ids)
                Enemies.Remove(id);
        }

        /// A rioter that reaches the Warden lands a blow on it (unless it's changing phase) and is gone.
        void RiotersReachWarden(Enemy warden)
        {
            var ids = new List<int>();
            foreach (var r in Enemies.Values)
                if (r.Type == EnemyType.Rioter && r.SpawnT <= 0f && r.Pos.CloserThan(warden.Pos, warden.Radius + r.Radius))
                    ids.Add(r.Id);
            var w = WardenOf(warden);
            foreach (int id in ids)
            {
                var r = Enemies[id];
                float hit = warden.MaxHp * RioterHit;
                if (!WardenImmune(warden) && w.RioterDealt + hit <= warden.MaxHp * RioterCap)
                {
                    warden.Hp -= hit;
                    w.RioterDealt += hit;
                    BroadcastFx(FxKind.Spark, r.Pos, new Rgba(1f, 0.7f, 0.3f), 18f, 0.3f, Sfx.Hit);
                }
                else  // it's had enough of them: batted away with the shield, no harm done
                    BroadcastFx(FxKind.Ring, r.Pos, new Rgba(0.8f, 0.88f, 1f), 30f, 0.3f, Sfx.Clang);
                Enemies.Remove(id);
            }
        }

        /// Rioters run at whoever's nearest: a player, or the Warden.
        V2 RioterMove(Enemy e, V2 tpos)
        {
            V2 goal = tpos;
            var w = TheWarden();
            if (w != null && w.Pos.DistanceSq(e.Pos) < tpos.DistanceSq(e.Pos))
                goal = w.Pos;
            V2 dir = RouteTo(e, goal);  // round walls and crates (LayoutRules.cs)
            return dir + dir.Orthogonal() * (float)Math.Sin(e.T * 3f + e.Id) * 0.25f;
        }

        // --- Replication ----------------------------------------------------------------------------

        void SyncWarden(NetSync s, Enemy e)
        {
            bool has = e.Warden != null;
            s.Bool(ref has);
            if (!has)
                return;
            var w = e.Warden ?? (e.Warden = new WardenState());
            int stage = (int)w.Stage, turn = (int)w.Turn, transTo = (int)w.TransTo, mode = (int)w.LightMode;
            V2 light = w.Light;
            s.Byte(ref stage);
            s.Byte(ref turn);
            s.Float(ref w.TurnT);
            s.Float(ref w.TransT);
            s.Byte(ref transTo);
            s.Vec(ref light);
            s.Byte(ref mode);
            s.Float(ref w.Armor);
            s.Float(ref w.ArmorMax);
            s.Float(ref w.RiotShield);
            s.Float(ref w.RiotShieldMax);
            if (s.Reading)
            {
                w.Stage = (WardenStage)stage;
                w.Turn = (WardenTurn)turn;
                w.TransTo = (WardenStage)transTo;
                if ((WardenLight)mode == WardenLight.Follow && w.LightMode != WardenLight.Follow && w.LightMode != WardenLight.Lock)
                    w.LightDisp = light;  // just switched on: don't slide in from where it was
                w.Light = light;
                w.LightMode = (WardenLight)mode;
            }
            s.Float(ref w.LightT);
            s.Float(ref w.Aux);
            s.Bool(ref w.Dashing);
            s.Float(ref w.ExposedT);
            s.Float(ref w.StunT);
            s.Float(ref w.FanAim);
            s.Float(ref w.FanWarn);
            w.SyncBeat(s);  // (BossFight.cs)
            s.Int(ref w.NetId);
            s.Float(ref w.NetT);
            s.Vec(ref w.NetFrom);
            int n = w.Gates.Count;
            s.Byte(ref n);
            if (s.Reading)
            {
                w.Gates.Clear();
                for (int i = 0; i < n; i++)
                    w.Gates.Add(new WardenGate());
            }
            foreach (var g in w.Gates)
            {
                int dir = (int)g.Dir;
                s.Float(ref g.Front);
                s.SByte(ref dir);
                g.Dir = dir;
                s.Float(ref g.Gap1);
                s.Float(ref g.Gap2);
                s.Float(ref g.Warn);
                s.Float(ref g.LockX);
                s.Byte(ref g.LockHp);
                s.Bool(ref g.LockOpen);
            }
            SyncCages(s, w);  // (WardenCage.cs)
        }

        /// Every game, each frame: smooth the searchlight and (on clients) move the gates between snapshots.
        void UpdateWardenView(float dt)
        {
            var e = TheWarden();
            if (e == null || e.Warden == null)
                return;
            var w = e.Warden;
            if (!IsHost)
            {
                AdvanceGates(w, dt);
                foreach (var c in w.Cages)
                    AdvanceCage(c, dt);
                w.TurnT += dt;
                w.LightT += dt;
                w.ExposedT = Math.Max(0f, w.ExposedT - dt);
                w.StunT = Math.Max(0f, w.StunT - dt);
                w.FanWarn = Math.Max(0f, w.FanWarn - dt);
                w.CountDown(dt);
                if (w.Turn == WardenTurn.Spiral && w.ShotEvery > 0f)
                    w.Aux += SpiralTurn * dt / w.ShotEvery;
                if (w.NetId != 0)
                    w.NetT += dt;
            }
            w.LightDisp = V2.Lerp(w.LightDisp, w.Light, 1f - (float)Math.Exp(-14.0 * dt));
        }
    }
}
