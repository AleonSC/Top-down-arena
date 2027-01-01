using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Hemomancer's body in the 3D view (Docs/HemomancerMoves3D.md): each swing, shot, Alt, ability and ultimate thrown with all of it, and the blood
    /// that runs to its hands and off them. The effects themselves are their own looks' (BloodBlastLook.cs, ...); the poses are HemoClips.cs's.
    /// Each frame (HmTick, from UpdateJuice) a player's pose is made in three layers: how it stands with that weapon (HmGuardOf), what it's holding on to
    /// (HmHoldNow: a tether, a drawn mortar, a spray), and the move it's in (HmPlay), each from wherever the last one left it.
    /// What starts a move is only what every screen can see: an effect or a cast's name (HmSee), a shot (HmShot), a replicated state (HmWatch).
    /// The pose is the Katana's kind (KtBody), so BmHero and HeroLean take it as theirs; the hands are given in PvFigureArms and what they hold is
    /// turned with them in WpHeld. Not from above, not in first person.
    public partial class ArenaApp
    {
        struct HmDrop { public Vector3 At, Go; public float Born, Life, Size; }

        sealed class HmBody
        {
            public readonly KtBody K = new KtBody();          // its pose, as BmHero asks for it
            public readonly float[] Rest = new float[KtN];    // how it stands under its moves: the guard or a hold, easing from one to the next
            public WeaponId Weapon;
            public HmMove Move;
            public float At = -9f, Began = -9f, Pace = 1f;    // the move: since when (its own time), when it was seen, how fast it plays
            public HmHold Hold;
            public float Held = 0f, HeldBy = 0f;              // since when; the Charge's: how far
            public float Clock = -99f, Feet = 0f;
            public V2 Disp;
            // as last seen
            public readonly int[] Es = new int[2];
            public int Combo, Stage, Beats;
            public float DrawT, ShotAt = -9f, CollapseAt = -9f;
            public bool Grasp, Wall, Spray, Sunk, Leash;
            public V2 Mark;                                   // Implosion: where its target last was
            // the blood
            public readonly List<KnTrail>[] Trails = { new List<KnTrail>(), new List<KnTrail>() };
            public readonly List<HmDrop> Drops = new List<HmDrop>();
            public readonly float[] Shed = new float[2];      // px each hand has moved since its last drop
            public int Seed;
        }
        readonly Dictionary<int, HmBody> hmBodies = new Dictionary<int, HmBody>();

        /// A figure that moves this way: a Hemomancer's weapon in hand, in the 3D view.
        bool HmHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && p.Weapon.Kit == Kit.Hemomancer && !p.Downed;

        bool HmOn(Player p) => HmHas(p) && WpReady;

        /// The same inside an effect (where WpReady is off: the weapons aren't drawn there).
        bool HmPosed(Player p) => HmHas(p) && pvProject && PvHeroes && HeroBlender && !pvEye;

        HmBody HmBodyOf(Player p) => hmBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Clock == KtClock && b.Weapon == p.Weapon.Id ? b : HmTick(p);

        // --- What starts a move -------------------------------------------------------------------------------------------------

        /// `p` starts a move, `age` s into it already, `pace` times as fast as it's written. What a cast needs its hands for isn't cut short by its weapon.
        void HmPlay(Player p, HmMove move, float age = 0f, float pace = 1f, bool weapon = true)
        {
            if (!HmHas(p) || !hmBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || b.Weapon != p.Weapon.Id)
                return;
            float now = KtClock;
            var was = HmClipOf(b.Move);
            if (weapon && was != null && (now - b.At) * b.Pace < was.Firm && b.Move >= HmMove.Shell)
                return;
            System.Array.Copy(b.K.Now, b.K.From, KtN);
            foreach (int k in KtRound)
                b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
            b.Move = move; b.At = now - age; b.Began = now; b.Pace = Mathf.Max(0.2f, pace);
        }

        static readonly Dictionary<AbilityId, HmMove> HmCasts = new Dictionary<AbilityId, HmMove>
        {
            [AbilityId.Exsanguinate] = HmMove.Exsanguinate, [AbilityId.BloodTotem] = HmMove.TotemPlant, [AbilityId.BloodGift] = HmMove.Gift, [AbilityId.BloodFreeze] = HmMove.Freeze,
            [AbilityId.Martyr] = HmMove.Martyr, [AbilityId.ClotCrystals] = HmMove.Crystals, [AbilityId.BloodDebt] = HmMove.Debt, [AbilityId.ThornBloom] = HmMove.ThornBloom,
            [AbilityId.BloodShell] = HmMove.Shell, [AbilityId.BloodWall] = HmMove.WallRaise, [AbilityId.ArterialSpray] = HmMove.SprayOpen,
            [AbilityId.VeinTithe] = HmMove.Tithe, [AbilityId.Bloodbath] = HmMove.Bath, [AbilityId.BloodGolem] = HmMove.Golem, [AbilityId.SacrificialRitual] = HmMove.Rite,
            [AbilityId.SanguineRain] = HmMove.Rain, [AbilityId.BloodGarden] = HmMove.Garden, [AbilityId.HeartOfTheSwarm] = HmMove.SwarmHeart, [AbilityId.Heartbeat] = HmMove.HeartWind,
            [AbilityId.BloodRavager] = HmMove.Ravager, [AbilityId.BloodBoil] = HmMove.Boil, [AbilityId.BloodRitual] = HmMove.Ritual, [AbilityId.CrimsonHarvest] = HmMove.Harvest,
        };

        /// What changed about `p` since the last frame (`first`: nothing to compare it with yet).
        void HmWatch(Player p, HmBody b, bool first)
        {
            bool wall = p.BloodWallOn, spray = p.SprayOn, sunk = p.VeinPoolT > 0f, leash = p.LeashOn;
            if (!first)
            {
                if (b.Wall && !wall) HmPlay(p, HmMove.WallSet, 0f, 1f, false);
                if (b.Spray && !spray) HmPlay(p, HmMove.SprayClose, 0f, 1f, false);
                if (b.Sunk && !sunk) HmPlay(p, HmMove.VeinSurface, 0f, 1f, false);
                if (!b.Leash && leash) HmPlay(p, HmMove.LeashCast);
            }
            b.Wall = wall; b.Spray = spray; b.Sunk = sunk; b.Leash = leash;

            int beats = Game.HbOn(p) ? HmBeats(p.HbT, Game.HbBeatAt) : Game.HsOn(p) ? HmBeats(p.HsT, Game.HsBeatAt) : 0;
            if (!first && beats > b.Beats)
                HmPlay(p, Game.HbOn(p) ? HmMove.HeartBeat : HmMove.SwarmBeat, 0f, 1f, false);
            b.Beats = beats;

            switch (p.Weapon.Id)
            {
                case WeaponId.BloodLash:
                    if (!first && p.Combo != b.Combo && Game.LashStepOf(p.Combo) != 0)
                        HmPlay(p, HmMove.LashCrack + Mathf.Clamp(Game.LashStepOf(p.Combo) - 1, 0, 3));
                    b.Combo = p.Combo;
                    break;
                case WeaponId.GoreMortar:
                    if (!first && p.DrawT <= 0f && b.DrawT > 0f)
                        HmPlay(p, HmMove.Lob);
                    b.DrawT = p.DrawT;
                    break;
                case WeaponId.LeechTendrils:
                {
                    bool on = game.GraspOn(p);
                    if (!first && b.Grasp && !on)
                        HmPlay(p, HmMove.Yank);
                    b.Grasp = on;
                    break;
                }
                case WeaponId.Implosion:
                    if (game.Enemies.TryGetValue(p.ClTarget, out var e))
                        b.Mark = e.Disp;
                    if (!first && p.ClStage > b.Stage)
                        HmPlay(p, p.ClStage < 3 ? HmMove.Clench : HmMove.Crush);
                    if (p.ClStage < b.Stage)
                        b.CollapseAt = KtClock;
                    b.Stage = p.ClStage;
                    break;
                case WeaponId.EmbolusSpears:
                    for (int i = 0; i < 2; i++)  // (0 its left, 1 its right)
                    {
                        int was = b.Es[i], st = p.EsSt[i];
                        b.Es[i] = st;
                        if (first || st == was)
                            continue;
                        if (was == Game.EsInHand && Game.EsOut(st))
                            HmPlay(p, i == 1 ? HmMove.SpearR : HmMove.SpearL);
                        else if (st == Game.EsReturning)
                            HmPlay(p, HmMove.Recall);
                        else if (was == Game.EsReturning)
                            HmPlay(p, i == 1 ? HmMove.CatchR : HmMove.CatchL);
                    }
                    break;
            }
        }

        static int HmBeats(float t, System.Func<int, float> at)
        {
            int n = 0;
            while (n < 12 && t >= at(n))
                n++;
            return n;
        }

        /// A new effect (JuiceNewEffects): what it shows a Hemomancer doing.
        void HmSee(Effect fx)
        {
            if (!In3D)
                return;
            switch (fx.Kind)
            {
                case FxKind.Callout:  // (an ability or the ultimate: its name comes up, AbilityLooks.cs)
                    if (HmCasts.TryGetValue((AbilityId)(int)fx.Pos2.Y, out var cast))
                        HmPlay(BlbOwner((int)fx.Pos2.X), cast, fx.T, 1f, false);
                    break;
                case FxKind.BlastCut: case FxKind.BlastTide: case FxKind.BlastHit: case FxKind.BlastDrink:
                    VbSee(fx);  // (and its move: BloodBlastFxLook.cs)
                    break;
                case FxKind.HemoAlt:
                {
                    int what = Mathf.RoundToInt(fx.Pos2.X);
                    var p = BlbOwner(what / 16);
                    var move = what % 16 == Game.HaPool ? HmMove.PoolBurst : what % 16 == Game.HaReel ? HmMove.HaulIn : what % 16 == Game.HaBond ? HmMove.Bond
                        : what % 16 == Game.HaOutpour ? HmMove.Outpour : HmMove.TetherSnap;
                    if (p != null && HmHas(p) && !(HmBodyOf(p).Move == move && KtClock - HmBodyOf(p).Began < 0.1f))  // (one for each it takes in)
                        HmPlay(p, move, fx.T);
                    break;
                }
                case FxKind.NeedleSwarm:
                    if ((int)fx.Pos2.Y == Game.NsFxMaiden)
                        HmPlay(BlbOwner((int)fx.Pos2.X), HmMove.IronMaiden, fx.T);
                    break;
                case FxKind.ImplosionBlast: case FxKind.Hemorrhage:  // (they don't say whose: the one who was just at it, else the nearest)
                {
                    Player best = null;
                    float near = 900f;
                    foreach (var p in game.Players.Values)
                    {
                        if (!HmHas(p) || p.Weapon.Id != WeaponId.Implosion)
                            continue;
                        var b = HmBodyOf(p);
                        float d = p.Disp.DistanceTo(fx.Pos) * (b.Mark.DistanceTo(fx.Pos) < 60f && (b.Stage > 0 || KtClock - b.CollapseAt < 0.6f) ? 0.01f : 1f);
                        if (d < near)
                        {
                            near = d;
                            best = p;
                        }
                    }
                    HmPlay(best, fx.Kind == FxKind.ImplosionBlast ? HmMove.Implode : HmMove.Hemorrhage, fx.T);
                    break;
                }
                case FxKind.BsBlow:
                {
                    int c = Mathf.RoundToInt(fx.Radius);
                    var p = BlbOwner((int)fx.Pos2.Y);
                    if (c >= 1 && c <= Game.BfSteps)
                        HmPlay(p, HmMove.Jab + (c - 1), fx.T, Game.BsFxDur(c) / Mathf.Max(0.05f, fx.Dur));
                    else if (c == Game.BfCodeGrab)  // (as many rounds as its length says: Core/BloodBrawlerPuppet.cs)
                        HmPlay(p, fx.Dur < Game.PuppetOver(1) - 0.1f ? HmMove.Hammer : HmMove.Flail2 + Mathf.Clamp(Mathf.RoundToInt((fx.Dur - Game.PuppetOver(2)) / Game.PuppetRound), 0, 2), fx.T);
                    break;
                }
                case FxKind.EmbolusBlast:
                    HmPlay(BlbOwner((int)fx.Pos2.X), HmMove.SpearBurst, fx.T);
                    break;
                case FxKind.ShellPop:
                    if (fx.Pos2.Y != 2f)
                        HmPlay(BlbOwner((int)fx.Pos2.X), fx.Pos2.Y == 1f ? HmMove.ShellBurst : HmMove.ShellDrop, fx.T, 1f, false);
                    break;
                case FxKind.DebtSettle:
                    if (fx.Pos2.Y != 2f)
                        HmPlay(BlbOwner((int)fx.Pos2.X), fx.Pos2.Y == 1f ? HmMove.DebtPaid : HmMove.DebtForfeit, fx.T);
                    break;
                case FxKind.HarvestThrow:
                {
                    Player best = null;
                    foreach (var p in game.Players.Values)
                        if (HmHas(p) && (best == null || p.Pos.DistanceTo(fx.Pos) < best.Pos.DistanceTo(fx.Pos)))
                            best = p;
                    HmPlay(best, HmMove.HarvestThrow, fx.T, 1f, false);
                    break;
                }
            }
        }

        /// A new shot of its own (SeeShot): the syringe kicks, the orb is thrown, faster the faster they come.
        void HmShot(Player p, Bullet b)
        {
            if (!HmHas(p) || p.Weapon.Id != WeaponId.TransfusionDarts && p.Weapon.Id != WeaponId.SanguineOrb)
                return;
            var h = HmBodyOf(p);
            float now = KtClock, gap = now - h.ShotAt;
            if (gap < 0.03f)
                return;  // (one of a fan)
            h.ShotAt = now;
            bool dart = p.Weapon.Id == WeaponId.TransfusionDarts;
            HmPlay(p, dart ? HmMove.Dart : HmMove.OrbThrow, 0f, Mathf.Clamp((dart ? 0.18f : 0.42f) / Mathf.Max(0.05f, gap), 1f, 3f));
        }

        /// What it's holding on to now, and (the Charge's) how far.
        HmHold HmHoldNow(Player p, out float by)
        {
            by = 0f;
            if (p.VeinPoolT > 0f) return HmHold.Sunk;
            if (Game.HarvestHolding(p)) return HmHold.Ball;
            if (p.SprayOn) return HmHold.Spray;
            if (p.BloodWallOn) return HmHold.Wall;
            if (p.ShellOn) return HmHold.Shell;
            switch (p.Weapon.Id)
            {
                case WeaponId.BloodLash: if (p.LeashOn) return HmHold.Leash; break;
                case WeaponId.GoreMortar:
                    if (p.DrawT > 0f)
                    {
                        by = Mathf.Clamp01(game.BowCharge(p, p.DrawT));
                        return HmHold.Charge;
                    }
                    break;
                case WeaponId.LeechTendrils: if (game.GraspOn(p)) return HmHold.Grasp; break;
                case WeaponId.VeinTether: if (game.BeamOn(p)) return HmHold.Tether; break;
                case WeaponId.NeedleSwarm: if (p.FlockT > 0f) return HmHold.Swarm; break;
                case WeaponId.Implosion: if (p.ClStage > 0) return HmHold.Collapse; break;
            }
            return Game.HsOn(p) ? HmHold.Heart : Game.RavagerOn(p) ? HmHold.Ravager : Game.BoilOn(p) ? HmHold.Boil : Game.TitheActive(p) ? HmHold.Tithe : game.ActiveBath(p) != null ? HmHold.Bath : HmHold.None;
        }

        // --- Its pose now ---------------------------------------------------------------------------------------------------------

        HmBody HmTick(Player p)
        {
            int id = unchecked(p.Id + pwSalt);
            if (!hmBodies.TryGetValue(id, out var b))
                hmBodies[id] = b = new HmBody { Seed = p.Id * 131 };
            float now = KtClock, dt = now - b.Clock, u = p.Def.BodyR / 18f * MsHeroU;
            bool first = b.Weapon != p.Weapon.Id || dt > 0.3f || dt < 0f;
            var v = b.K.Now;
            var guard = HmGuardOf(p.Weapon.Id);
            if (first)
            {
                b.Weapon = p.Weapon.Id; b.Move = HmMove.None; b.At = b.Began = now - 9f; b.Pace = 1f; b.Hold = HmHold.None; b.Feet = 0f; b.Disp = p.Disp; b.ShotAt = b.CollapseAt = -9f;
                foreach (var path in b.Trails)
                    path.Clear();
                b.Drops.Clear();
                for (int k = 0; k < KtN; k++)
                    b.Rest[k] = v[k] = guard.At(k, 0f, 0f);
                dt = 0f;
            }
            b.Clock = now;
            HmWatch(p, b, first);

            // under it all: the guard, or what it's holding on to, easing over
            var hold = HmHoldNow(p, out b.HeldBy);
            if (hold != b.Hold)
            {
                b.Hold = hold;
                b.Held = now;
            }
            var held = HmHoldOf(hold);
            float ht = hold == HmHold.Charge ? b.HeldBy : now - b.Held;
            if (held != null && hold != HmHold.Charge && ht > held.C.End && held.C.End > held.From)
                ht = held.From + Mathf.Repeat(ht - held.From, held.C.End - held.From);
            float ease = hold == HmHold.Charge ? 26f : 15f, near = first ? 1f : 1f - Mathf.Exp(-ease * dt), quiet = 1f;
            for (int k = 0; k < KtN; k++)
            {
                float to = guard.At(k, 0f, 0f);
                if (held != null)
                    to = held.C.At(k, ht, to);
                b.Rest[k] += (to - b.Rest[k]) * near;
            }

            // the move: out of the pose before it, on to that rest once it's over
            var clip = HmClipOf(b.Move);
            float t = (now - b.At) * b.Pace, over = 1f, into = 1f;
            if (clip != null)
            {
                over = KtSoft((t - clip.C.End) / 0.24f);
                into = clip.Flows ? 1f : KtSoft((now - b.Began) / 0.05f);
                quiet = over;
                if (over >= 1f)
                    b.Move = HmMove.None;
            }
            for (int k = 0; k < KtN; k++)
            {
                float rest = b.Rest[k], at = clip == null ? rest : clip.Flows ? clip.C.From(k, t, rest, HmFromFor(b, clip.C, k, rest)) : clip.C.At(k, t, rest);
                if (k == KtYaw || k == KtPitch || k == KtRoll)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                at += (rest - at) * over;
                v[k] = into >= 1f ? at : b.K.From[k] + (at - b.K.From[k]) * into;
            }

            // always: breathing, its weight going from foot to foot, the run in its shoulders, straining against what it holds
            float breath = Mathf.Sin(now * 2.3f + p.Id), sway = Mathf.Sin(now * 0.9f + p.Id * 1.7f);
            v[KtHand + 2] += 0.45f * breath * quiet; v[KtLeft + 2] += 0.55f * breath * quiet; v[KtLeft + 1] += 0.6f * sway * quiet;
            v[KtCrouch] -= 0.3f * breath * quiet; v[KtSide] += 1.4f * sway * quiet;
            var walk = WalkOf(p);
            if (walk != null)
            {
                float amt = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef);
                V2 way = V2.FromAngle(walk.Heading - p.Aim);
                v[KtTwist] -= 5f * walk.Swing * amt; v[KtLean] += 7f * way.X * amt; v[KtSide] += 4f * way.Y * amt;
                v[KtLeft] += 3.5f * walk.Swing * amt * quiet; v[KtHand] -= 1.2f * walk.Swing * amt * quiet;
            }
            if (held != null && held.Shake > 0f && !FxCalm)
            {
                float k = held.Shake * (hold == HmHold.Charge ? b.HeldBy * b.HeldBy * 1.4f : 1f) * quiet;
                v[KtHand + 1] += 0.5f * k * Mathf.Sin(now * 47f); v[KtHand + 2] += 0.5f * k * Mathf.Sin(now * 61f + 1f);
                v[KtLeft + 1] += 0.5f * k * Mathf.Sin(now * 53f + 2f); v[KtLeft + 2] += 0.5f * k * Mathf.Sin(now * 43f); v[KtLean] += 0.7f * k * Mathf.Sin(now * 37f);
            }
            float tuck = DodgeTuck(p);
            v[KtLean] += 43f * tuck; v[KtCrouch] += 2f * tuck;
            HmFlail(p, v, quiet);
            if (b.Move >= HmMove.Flail2 && b.Move <= HmMove.Flail4)
                HmSpin(p, v, t);

            // its feet: the move's or the hold's, unless it's walking
            if (dt > 0f)
            {
                bool walks = p.Disp.DistanceTo(b.Disp) > 40f * dt, own = clip != null && t < clip.C.End || hold != HmHold.None && held.C.T[KtFootR] != null, air = v[KtUp] > 0.8f && clip != null && clip.C.T[KtFootR] != null;
                b.Feet = Mathf.MoveTowards(b.Feet, air || own && !walks ? 1f : 0f, dt / 0.1f);
            }
            b.K.Stepped = true;
            b.K.At = now - 0.45f - 0.12f * (1f - b.Feet);  // (BmHero lets the feet go from .45 s on)
            HmBleed(p, b, dt, u);
            b.Disp = p.Disp;
            return b;
        }

        /// Where a move that flows takes channel `k` on from: as it was when the move began, a turn the short way round to its first pose.
        static float HmFromFor(HmBody b, KtClip c, int k, float rest)
        {
            float was = b.K.From[k];
            if (k == KtYaw || k == KtPitch || k == KtRoll || k == KtBlade || k == TmBlade)
                was -= 360f * Mathf.Round((was - (c.V[k] == null ? rest : c.V[k][0])) / 360f);
            return was;
        }

        /// The weapons whose looks move its arms: its chest turned after them, and (the Heart Flail) leant back against the heart it swings.
        void HmFlail(Player p, float[] v, float quiet)
        {
            if (!LookDrawsArms(p))
                return;
            v[KtTwist] = Mathf.Lerp(v[KtTwist], 57.3f * HeroSwing(WpBodyOf(p.Id)), p.Weapon.Id == WeaponId.HeartFlail ? quiet : 0.75f);
            if (p.Weapon.Id != WeaponId.HeartFlail)
                return;
            V2 pull = FlailPull(p);
            float ahead = pull.Dot(V2.FromAngle(p.Aim)), aside = pull.Dot(V2.FromAngle(p.Aim + MathX.Pi / 2f));
            v[KtLean] = Mathf.Lerp(v[KtLean], 5f - 26f * ahead, quiet); v[KtSide] -= 10f * aside * quiet; v[KtCrouch] += 2f * pull.Length * quiet;
        }

        /// The Puppet Flail: it spins with the puppet, and comes round to face where it slams it.
        void HmSpin(Player p, float[] v, float t)
        {
            if (!bfFists.TryGetValue(p.Id, out var st) || BfFlailOf(st) == null)
                return;
            var u = st.Puppet;
            float spun = Game.PuppetSpun(u.Turns), to = (u.Arc + Game.PuppetTurn(Mathf.Min(t, spun), u.Turns) - p.Aim) * Mathf.Rad2Deg;
            float k = t < spun ? KtSoft(t / Game.PuppetGrab) : 1f - KtSoft((t - spun) / 0.2f);
            v[KtYaw] = (Mathf.Repeat(to + 180f, 360f) - 180f) * k;
        }

        /// A hand of `p`'s in the arena now, px (z up): `s` 1 its right, -1 its left.
        Vector3 HmHand(Player p, HmBody b, int s, float ahead = 0f)
        {
            var v = b.K.Now;
            Vector3 h = KtV(v, s > 0 ? KtHand : KtLeft) + KtWay(v[s > 0 ? KtBlade : TmBlade], v[s > 0 ? KtBlade + 1 : TmBlade + 1]) * ahead;
            return KtAt(v, p.Disp, p.Aim, p.Def.BodyR / 18f * MsHeroU, h);
        }

        /// For a look that draws out of a Hemomancer's hand (`s` 1 its right, -1 its left): the floor under it, and how high it is. `flat`, at an
        /// effect's own height, where it doesn't move this way.
        V2 HmFrom(Player p, int s, V2 flat, out float z, float ahead = 4f)
        {
            z = EfHand;
            if (!HmPosed(p))
                return flat;
            Vector3 at = HmHand(p, HmBodyOf(p), s, ahead);
            z = at.z;
            return new V2(at.x, at.y);
        }

        /// PvFigureArms: its hands where the move has them.
        void HmHands(Player p)
        {
            if (!HmOn(p))
                return;
            var v = HmBodyOf(p).K.Now;
            figR = KtV(v, KtHand); figL = KtV(v, KtLeft);
            heroRodR = KtWay(v[KtBlade], v[KtBlade + 1]); heroRodL = KtWay(v[TmBlade], v[TmBlade + 1]);
        }

        /// WpHeld: the parts from `from` on, given at the hand's place in the flat model, carried to the hand and turned as it holds them.
        void HmCarry(Player p, int from)
        {
            var v = HmBodyOf(p).K.Now;
            bool left = p.Weapon.Id == WeaponId.EmbolusSpears && mHeldTube == 0;
            Vector3 hand = KtV(v, left ? KtLeft : KtHand), way = KtWay(v[left ? TmBlade : KtBlade], v[left ? TmBlade + 1 : KtBlade + 1]);
            V2 g = MW(0f, 0f) - wpO, x = MW(1f, 0f) - MW(0f, 0f);
            WpTurn(new WpStanceAt { R = hand, L = hand + way * 10f, One = true }, new Vector3(g.X, g.Y, 0f), new Vector3(x.X, x.Y, 0f), mAim, mU * MsHeroU, false, 1f, from);
        }

        // --- The blood -------------------------------------------------------------------------------------------------------------

        const float HmTrailLife = 0.17f;
        static readonly Rgba HmWet = new Rgba(0.8f, 0.05f, 0.11f), HmDeep = new Rgba(0.33f, 0.012f, 0.05f), HmShine = new Rgba(1f, 0.52f, 0.52f), HmGlow = new Rgba(1f, 0.12f, 0.16f);

        /// Where its hands have been while they trail, and the drops they shed: flung on the way the hand was going, then falling.
        void HmBleed(Player p, HmBody b, float dt, float u)
        {
            var v = b.K.Now;
            for (int i = 0; i < 2; i++)
            {
                var path = b.Trails[i];
                while (path.Count > 0 && b.Clock - path[0].T > HmTrailLife)
                    path.RemoveAt(0);
                float lit = Mathf.Clamp01(v[i == 0 ? KtCut : TmCut]);
                if (i == 0 && LookDrawsArms(p))
                    lit = 0f;  // (that hand is its look's)
                if (lit < 0.02f && path.Count == 0)
                    continue;
                Vector3 at = HmHand(p, b, i == 0 ? 1 : -1, 3f), was = path.Count > 0 ? path[path.Count - 1].At : at;
                path.Add(new KnTrail { At = at, T = b.Clock, E = lit });
                float went = (at - was).magnitude;
                b.Shed[i] += went * lit;
                if (dt <= 0f || FxCalm)
                    continue;
                while (b.Shed[i] > 9f && b.Drops.Count < 46)
                {
                    b.Shed[i] -= 9f;
                    int s = ++b.Seed;
                    Vector3 go = HmCap((at - was) / dt, 420f) * (0.16f + 0.24f * Hash01(s * 1.7f));
                    go += new Vector3(Hash01(s * 2.3f) - 0.5f, Hash01(s * 3.1f) - 0.5f, Hash01(s * 4.7f) - 0.2f) * 70f;
                    b.Drops.Add(new HmDrop { At = Vector3.Lerp(was, at, Hash01(s * 5.9f)), Go = go, Born = b.Clock, Life = 0.34f + 0.3f * Hash01(s * 6.1f), Size = (0.9f + 1.5f * Hash01(s * 7.3f)) * u });
                }
                b.Shed[i] = Mathf.Min(b.Shed[i], 9f);
            }
            for (int i = b.Drops.Count - 1; i >= 0; i--)
                if (b.Clock - b.Drops[i].Born > b.Drops[i].Life || b.Clock < b.Drops[i].Born)
                    b.Drops.RemoveAt(i);
        }

        /// With the Katana's trails: the blood off its hands and to them, the world's pass (what covers), then the glow's (what shines).
        void HmDraw(bool glow)
        {
            VbDraw3D(glow);  // (the Blood Blast's weapons and what they throw up: BloodBlastFxLook.cs)
            foreach (var p in game.Players.Values)
            {
                if (!HmOn(p) || FormHides(p))
                    continue;
                var b = HmBodyOf(p);
                float gather = Mathf.Clamp01(b.K.Now[KtGrip]);
                if (gather < 0.03f && b.Trails[0].Count < 2 && b.Trails[1].Count < 2 && b.Drops.Count == 0)
                    continue;
                EfBegin(p.Disp);
                for (int i = 0; i < 2; i++)
                    HmRibbon(b.Trails[i], glow);
                foreach (var d in b.Drops)
                {
                    float s = b.Clock - d.Born, left = 1f - s / d.Life;
                    Vector3 at = d.At + d.Go * s + new Vector3(0f, 0f, -210f * s * s), go = d.Go + new Vector3(0f, 0f, -420f * s);
                    if (at.z < 0.6f || glow)
                        continue;
                    EfBar(at, at - HmCap(go * 0.022f, 7f), d.Size * (0.5f + 0.5f * left), d.Size * 0.3f, HmWet, HmDeep);
                }
                if (gather >= 0.03f)
                    HmGather(p, b, gather, glow);
                EfEnd();
            }
        }

        static Vector3 HmCap(Vector3 d, float most) => d.magnitude > most ? d * (most / d.magnitude) : d;

        /// A sheet of wet blood along a hand's path: deep at its edges, a run of light down it, thinning and tearing at its tail.
        void HmRibbon(List<KnTrail> path, bool glow)
        {
            HmSmooth(path);
            if (knSmooth.Count < 2)
                return;
            if (glow)
            {
                HmStrip(15f, HmGlow, 0.2f, 0f, 0f);
                return;
            }
            HmStrip(9.5f, HmDeep, 0.95f, 0f, 0.55f);
            HmStrip(6.4f, HmWet, 1f, 0f, 0.35f);
            HmStrip(1.7f, HmShine, 0.85f, 1.5f, 0.2f);
        }

        void HmSmooth(List<KnTrail> path)
        {
            knSmooth.Clear();
            int n = path.Count;
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 p0 = path[Mathf.Max(0, i - 1)].At, p1 = path[i].At, p2 = path[i + 1].At, p3 = path[Mathf.Min(n - 1, i + 2)].At;
                for (int k = 0; k < (i + 2 == n ? 4 : 3); k++)
                {
                    float u = k / 3f, u2 = u * u, u3 = u2 * u;
                    knSmooth.Add(new KnTrail
                    {
                        At = (p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f,
                        T = Mathf.Lerp(path[i].T, path[i + 1].T, u), E = Mathf.Lerp(path[i].E, path[i + 1].E, u),
                    });
                }
            }
        }

        /// One layer of it: `wide` px at the hand, moved `off` px toward its upper edge; `ragged`: how much its width comes and goes along it.
        void HmStrip(float wide, Rgba col, float alpha, float off, float ragged)
        {
            Vector3 l = Vector3.zero, r = Vector3.zero, side = Vector3.zero;
            float was = 0f, gone = 0f, all = 0f;
            for (int i = 1; i < knSmooth.Count; i++)
                all += (knSmooth[i].At - knSmooth[i - 1].At).magnitude;
            for (int i = 0; i < knSmooth.Count; i++)
            {
                KnTrail q = knSmooth[i];
                Vector3 d = knSmooth[Mathf.Min(knSmooth.Count - 1, i + 1)].At - knSmooth[Mathf.Max(0, i - 1)].At;
                float left = Mathf.Clamp01(1f - (KtClock - q.T) / HmTrailLife), a = alpha * Mathf.Clamp01(q.E * 1.4f) * Mathf.Clamp01(left * 2.4f);
                if (d.sqrMagnitude > 0.02f)
                {
                    Vector3 s = EfAcross(d);
                    side = Vector3.Dot(s, side) < 0f ? -s : s;
                }
                float run = 1f - ragged * (0.5f + 0.5f * Mathf.Sin(q.T * 190f + i * 0.35f)) * (1f - left * 0.6f);
                if (i > 0)
                    gone += (q.At - knSmooth[i - 1].At).magnitude;
                float ends = Mathf.Sqrt(Mathf.Clamp01(gone / Mathf.Min(26f, 0.6f * all + 0.1f))) * Mathf.Sqrt(Mathf.Clamp01(0.12f + (all - gone) / 7f));  // (a point at its tail, round at the hand)
                Vector3 c = EfCam(q.At) + side * (off * left), h = side * (wide * 0.5f * (0.15f + 0.85f * left) * run * ends);
                if (i > 0 && a + was > 0.01f)
                {
                    EfSliceAt(new V2(q.At.x, q.At.y));
                    Color ca = EfInk(col.WithAlpha(was)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; was = a;
            }
        }

        /// Blood drawn to its hands: beads winding in from the floor and the air, a wet knot of it growing in the palm (one between them, close together).
        void HmGather(Player p, HmBody b, float much, bool glow)
        {
            float t = b.Clock, u = p.Def.BodyR / 18f * MsHeroU;
            Vector3 right = HmHand(p, b, 1, 4f), left = HmHand(p, b, -1, 4f);
            bool own = LookDrawsArms(p), joined = !own && (right - left).magnitude < 17f * u;
            for (int h = 0; h < 2; h++)
            {
                if (h == 0 && own || h == 1 && joined || h == 0 && HmFull(p.Weapon.Id) && !joined && b.Move < HmMove.Shell)
                    continue;  // (that one has its weapon's own blood in it)
                Vector3 at = joined ? (right + left) * 0.5f : h == 0 ? right : left;
                float r = (joined ? 4.6f : 3f) * u * much * (1f + 0.12f * Mathf.Sin(t * 9f + h * 2f));
                V2 c = new V2(at.x, at.y);
                if (glow)
                {
                    EfGlow(c, r * 3.4f, HmGlow.WithAlpha(0.32f * much));
                    continue;
                }
                EfBall(c, at.z, r + 0.9f, HmDeep, 12);
                EfBall(c, at.z + 0.2f, r, HmWet, 12);
                EfBall(c + new V2(-r * 0.2f, 0f), at.z + r * 0.35f, r * 0.34f, HmShine.WithAlpha(0.9f), 8);
                int n = joined ? 9 : 6;
                for (int i = 0; i < n; i++)
                {
                    float seed = i * 1.37f + h * 4.1f + p.Id, k = MathX.Fmod(t * (1.5f + 0.5f * Hash01(seed)) + Hash01(seed * 3.3f), 1f), pull = k * k;  // (slow at first, then snatched in)
                    Vector3 q = HmBead(at, seed, pull, u), back = HmBead(at, seed, Mathf.Max(0f, pull - 0.05f), u) - q;
                    float size = (1f + 1.1f * Hash01(seed * 5.1f)) * u * Mathf.Clamp01(k * 5f) * Mathf.Clamp01(0.4f + much);
                    EfBar(q, q + HmCap(back, 6f * u), size * 1.7f, size * 0.5f, HmWet, HmDeep.WithAlpha(0.8f));
                }
            }
        }

        /// A bead on its way in: a turn and a half round the hand from up to 25 units out.
        static Vector3 HmBead(Vector3 to, float seed, float k, float u)
        {
            float far = (17f + 8f * Hash01(seed * 2.9f)) * u * (1f - k), a = seed * 2.4f + k * 7f;
            return new Vector3(to.x + Mathf.Cos(a) * far, to.y + Mathf.Sin(a) * far, Mathf.Max(1f, to.z + far * 0.55f * (Hash01(seed * 7.7f) * 1.7f - 1.1f)));
        }

        /// Whether its right hand's weapon is itself a ball of blood.
        static bool HmFull(WeaponId w) =>
            w == WeaponId.SanguineOrb || w == WeaponId.Implosion || w == WeaponId.NeedleSwarm || w == WeaponId.GoreMortar || w == WeaponId.VeinTether || w == WeaponId.LeechTendrils || w == WeaponId.TransfusionDarts;
    }
}
