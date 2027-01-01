using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Elementalist's casting in the 3D view: its whole body throws, shoves, stamps and conducts, its hands open, and its element runs off them
    /// (Docs/SpellMoves3D.md). The moves are lines in SpellClips.cs, run through as the Katana's are (KtClip, KatanaMoves.cs). A player's pose is
    ///   how it carries its weapon (CmCarries), eased into what it holds Fire for (CmHolds: a charge, a beam, a cone, ...), kept alive by CmLive,
    ///   and over that the last thing it cast: an ability (CmCasts) or a shot, a slam, a burst (CmMoves), seen from what every screen has (CmWatch).
    /// The body takes it in BmHero and HeroLean on top of its walk; the hands in PvFigureArms, and what they hold goes with them (CmStance). A weapon in
    /// both hands stays in them (CmGrip.Gun, Own): only the left lets go of it, for an ability.
    /// Nothing here is sent, and nothing in the game waits for it. Reduced effects keeps the moves, without the light and the shaking.
    public partial class ArenaApp
    {
        const int CmPalm = TmBlade, CmHead = KtGrip;  // two channels read another way (SpellClips.cs)
        const float CmLeave = 0.14f;                  // s: a hold's own hands, let go of
        const float CmIn = 0.05f;                     // s: out of the pose it was in
        static readonly Vector3 CmShoulder = new Vector3(0f, 10.4f, 31.5f);

        sealed class CmBody
        {
            public readonly float[] Rest = new float[KtN], Base = new float[KtN], From = new float[KtN], Now = new float[KtN];
            public WeaponId Weapon;
            public float Clock = -99f;
            public KtClip Clip;                 // the last move, since At; null: none
            public float At = -9f, Out = 0.2f;
            public CmEl El;
            public CmMove Move;
            public bool Cast;                   // it's an ability's
            public CmHold Hold;
            public float HeldAt;
            public readonly float[] Lived = new float[KtN], Left0 = new float[KtN];  // what it never stops doing, as it was shown; what of the last hold's is still to go
            public CmHold LivedIn;              // the hold that was in
            public float LivedAt = -9f;         // when it changed
            public float Free = 0f, Step = 0f;  // how far the left hand is off a weapon of both hands; how much the feet are the move's
            public float Gone = -9f;            // when what floats over its palm was last thrown
            // what it had seen (CmWatch)
            public readonly float[] Ages = new float[5];
            public int Shot, Orbs, Lob;
            public bool Left, Tagged, Gale, Ball, Lift;  // (Lift: holding a Meteor up)
            public float BallAt = -9f;
            public V2 Stood;                    // where it was at Clock
            public readonly List<KnTrail>[] Trails = { new List<KnTrail>(), new List<KnTrail>() };
        }
        readonly Dictionary<int, CmBody> cmBodies = new Dictionary<int, CmBody>();

        /// Casting this way: an Elementalist's weapon in hand, in the 3D view (a menu's preview too).
        bool CmHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && !p.Downed && CmCarries.ContainsKey(p.Weapon.Id) && !Game.FoamOn(p) && !Game.RocketOn(p) && HeroOf(p.Kit) != null;

        /// Its pose this frame; null: it stands as every other figure does.
        CmBody CmOf(Player p)
        {
            if (!CmHas(p) || !WpReady)
                return null;
            return cmBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Clock == KtClock && b.Weapon == p.Weapon.Id ? b : CmTick(p);
        }

        CmBody CmTick(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!cmBodies.TryGetValue(key, out var b))
                cmBodies[key] = b = new CmBody();
            var c = CmCarries[p.Weapon.Id];
            float now = KtClock, dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f);
            bool fresh = b.Weapon != p.Weapon.Id || now - b.Clock > 0.25f || now < b.Clock;
            CmRest(p, c, b.Rest);
            if (fresh)
            {
                b.Weapon = p.Weapon.Id; b.Clip = null; b.Hold = CmHold.None; b.Free = b.Step = 0f; b.Gone = now - 9f;
                b.Trails[0].Clear(); b.Trails[1].Clear();
                System.Array.Copy(b.Rest, b.Base, KtN);
            }
            if (!PwLone && game != null)
                CmWatch(p, b, now, fresh);

            // what it holds Fire for, eased into and out of
            var hold = b.Hold == CmHold.None ? null : CmHolds[b.Hold].Clip;
            float ease = 1f - Mathf.Exp(-dt * (hold == null ? 9f : 16f));
            for (int k = 0; k < KtN; k++)
                b.Base[k] += ((hold == null ? b.Rest[k] : hold.At(k, now - b.HeldAt, b.Rest[k])) - b.Base[k]) * ease;
            var v = b.Now;
            System.Array.Copy(b.Base, v, KtN);
            CmLive(p, b, c, now, v);
            CmLetGo(b, now, fresh, v);

            // the last thing it cast, over that
            float s = now - b.At, free = 0f;
            bool steps = hold != null && hold.T[KtFootR] != null;
            if (b.Clip != null)
            {
                float back = KtSoft((s - b.Clip.End) / b.Out), into = KtSoft(s / CmIn);
                if (back >= 1f)
                    b.Clip = null;
                else
                {
                    CmOver(b, c, s, back, v);
                    if (into < 1f)
                        for (int k = 0; k < KtN; k++)
                            v[k] = b.From[k] + (v[k] - b.From[k]) * into;
                    steps |= b.Clip.T[KtFootR] != null && back <= 0f;
                    free = b.Cast && c.Grip >= CmGrip.Gun ? into * (1f - back) : 0f;
                }
            }
            b.Free = free;
            b.Step = Mathf.MoveTowards(b.Step, steps ? 1f : 0f, dt / 0.09f);
            b.Clock = now;
            V2 walked = p.Disp - b.Stood;
            b.Stood = p.Disp;
            foreach (var path in b.Trails)  // (the light is the hands' own path: it walks along)
                for (int i = 0; i < path.Count; i++)
                {
                    var q = path[i];
                    q.At += new Vector3(walked.X, walked.Y, 0f);
                    path[i] = q;
                }
            CmTrail(p, b, 0, v[KtCut], KtV(v, KtHand)); CmTrail(p, b, 1, v[TmCut], KtV(v, KtLeft));
            return b;
        }

        /// Out of a hold (its palms round a charged ball, say) its hands leave from where the hold had them.
        static void CmLetGo(CmBody b, float now, bool fresh, float[] v)
        {
            if (fresh)
                b.LivedAt = now - 9f;
            else if (b.Hold != b.LivedIn)
            {
                b.LivedAt = now;
                for (int k = 0; k < KtN; k++)
                    b.Left0[k] = b.Lived[k] - v[k];
            }
            b.LivedIn = b.Hold;
            float left = 1f - KtSoft((now - b.LivedAt) / CmLeave);
            for (int k = 0; k < KtN; k++)
            {
                if (left > 0f)
                    v[k] += b.Left0[k] * left;
                b.Lived[k] = v[k];
            }
        }

        /// How it carries its weapon, in every channel.
        void CmRest(Player p, CmCarry c, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = 0f;
            CmPut(v, KtFootR, -4f, 6.5f, 0f); CmPut(v, KtFootL, 5f, -6f, 0f);
            v[KtBlade] = c.Grip == CmGrip.Gun ? 0f : -8f; v[KtBlade + 1] = c.Grip == CmGrip.Gun ? 0f : 40f;
            if (c.Grip == CmGrip.Gun)  // (both on it, where the flat model has them: DrawPlayerModel)
            {
                HoldOf(p.Weapon.Id, out _, out float off);
                float u = p.Def.BodyR / 18f;
                CmPut(v, KtHand, 13f / MsHeroU, 4.5f / MsHeroU, MsHeldZ); CmPut(v, KtLeft, (13f + off * (0.8f + 0.2f * u) / u) / MsHeroU, 4.5f / MsHeroU, MsHeldZ);
            }
            for (int k = 0; k < KtN; k++)
                v[k] = c.Rest.At(k, 0f, v[k]);
        }

        static void CmPut(float[] v, int k, float x, float y, float z)
        {
            v[k] = x; v[k + 1] = y; v[k + 2] = z;
        }

        static void CmAdd(float[] v, int k, float x, float y, float z)
        {
            v[k] += x; v[k + 1] += y; v[k + 2] += z;
        }

        /// The move at `s`, into `v`, `back` of the way out of it.
        static void CmOver(CmBody b, CmCarry c, float s, float back, float[] v)
        {
            var clip = b.Clip;
            for (int k = 0; k < KtN; k++)
            {
                if (clip.T[k] == null || c.Grip >= CmGrip.Gun && b.Cast && (k < CmHead || k == KtCut))  // (that hand doesn't let go of its weapon)
                    continue;
                float at = clip.At(k, s, v[k]), rest = v[k];
                if (k == KtYaw || k == KtPitch || k == KtRoll)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                v[k] = at + (rest - at) * back;
            }
            if (c.Grip == CmGrip.Rod && clip.T[KtHand] != null && clip.T[KtBlade] == null)  // a rod goes up as its hand does, and down with it
            {
                float z = v[KtHand + 2], up = z > 27f ? Mathf.Lerp(40f, 84f, (z - 27f) / 23f) : Mathf.Lerp(40f, -25f, (25f - z) / 14f);
                v[KtBlade + 1] = up + (v[KtBlade + 1] - up) * back;
            }
        }

        /// What it never stops doing: breathing, its arms going with its steps, and what each hold keeps moving.
        void CmLive(Player p, CmBody b, CmCarry c, float t, float[] v)
        {
            float breath = Mathf.Sin(t * 2.4f + p.Id), on = b.Hold == CmHold.None ? 0f : KtSoft((t - b.HeldAt) / 0.2f);
            v[KtCrouch] += 0.3f * breath;
            if (c.Grip != CmGrip.Own)
            {
                v[KtHand + 2] += 0.4f * breath;
                v[KtLeft + 2] += c.Grip == CmGrip.Gun ? 0.4f * breath : 0.6f * Mathf.Sin(t * 2.4f + p.Id - 0.7f);
            }
            var walk = drawingStatue ? null : WalkOf(p);
            if (walk != null && c.Grip < CmGrip.Gun)
            {
                float swing = walk.Swing * Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef) * (1f - on);
                CmAdd(v, KtLeft, 5f * swing, 0f, 1.2f * Mathf.Abs(swing)); CmAdd(v, KtHand, -1.6f * swing, 0f, 0.6f * Mathf.Abs(swing));
            }
            if (b.Move == CmMove.GunKick && b.Clip != null)  // the gun jumps back in its hands
            {
                float s = Mathf.Max(0f, t - b.At), kick = 5f * Mathf.Min(1f, s / 0.03f) * Mathf.Exp(-9f * Mathf.Max(0f, s - 0.03f));
                CmAdd(v, KtHand, -kick, 0f, 0.35f * kick); CmAdd(v, KtLeft, -kick, 0f, 0.6f * kick);
            }
            float shake = 0f;
            switch (b.Hold)
            {
                case CmHold.None:
                    if (c.El == CmEl.Wind && c.Grip == CmGrip.Palm)  // the wind rolled from palm to palm
                    {
                        float a = t * 1.9f;
                        CmAdd(v, KtHand, 1.6f * Mathf.Cos(a), 0f, 2f * Mathf.Sin(a)); CmAdd(v, KtLeft, -1.6f * Mathf.Cos(a), 0f, -2f * Mathf.Sin(a));
                    }
                    else if (p.Weapon.Id == WeaponId.StaticShock)
                        shake = 0.18f;
                    break;
                case CmHold.Charge:  // its palms round the ball it winds up (DrawBallOrbit has it there), further apart as it grows
                {
                    float full = Game.IsBall(p.Weapon.Id) ? game.BowCharge(p, p.DrawT) : 0f, u = HammerUnit(p);
                    float r = BoShotR(Defs.BulletRadius(Game.BallShotOf(p.Weapon.Id)) * p.Stats.ShotSizeMult * Game.BallScale(full)) / u;
                    Vector3 hold = new Vector3(Mathf.Min(21f, 17f + 0.5f * r), Mathf.Min(19f, r + 3.5f), 20f / u + 0.3f * r);
                    for (int s = 0; s < 2; s++)
                    {
                        int k = s == 0 ? KtHand : KtLeft;
                        float turn = 0.9f * Mathf.Sin(t * 3.1f + 1.6f * s);
                        CmPut(v, k, Mathf.Lerp(v[k], hold.x + turn, on), Mathf.Lerp(v[k + 1], s == 0 ? hold.y : -hold.y, on), Mathf.Lerp(v[k + 2], hold.z + 2.2f * (s == 0 ? turn : -turn), on));
                    }
                    shake = 0.15f + 0.45f * full * full;
                    break;
                }
                case CmHold.Fork: shake = 0.25f + 0.08f * p.ArcTags.Count; break;
                case CmHold.Chain: shake = 0.2f + 0.14f * p.LiveLinks.Count; break;
                case CmHold.Cone:
                    shake = 0.55f;
                    break;
                case CmHold.Conduct:  // the wand led round in loops, the other hand answering
                {
                    float a = t * 5.2f;
                    CmAdd(v, KtHand, 0f, 4.5f * Mathf.Sin(a) * on, 3.5f * Mathf.Cos(a) * on); CmAdd(v, KtLeft, 0f, 3f * Mathf.Sin(a * 0.5f) * on, 4f * Mathf.Cos(a * 0.5f) * on);
                    v[KtBlade] += 16f * Mathf.Sin(a + 0.6f) * on; v[KtBlade + 1] += 12f * Mathf.Cos(a + 0.6f) * on;
                    v[KtSide] += 2.5f * Mathf.Sin(a * 0.5f) * on;
                    break;
                }
                case CmHold.Spin:  // the arms swept round with the ring
                {
                    float a = t * 8f, x = 11f * Mathf.Sin(a) * on;
                    CmAdd(v, KtHand, x, 0f, 3f * Mathf.Cos(a) * on); CmAdd(v, KtLeft, -x, 0f, -3f * Mathf.Cos(a) * on);
                    v[KtTwist] -= 15f * Mathf.Sin(a) * on; v[KtSide] += 4f * Mathf.Cos(a) * on;
                    break;
                }
                case CmHold.Tempest:
                {
                    float a = t * 6f;
                    CmAdd(v, KtHand, 5f * Mathf.Cos(a) * on, 2f * Mathf.Sin(a) * on, 3f * Mathf.Sin(a) * on); CmAdd(v, KtLeft, -5f * Mathf.Cos(a) * on, 2f * Mathf.Sin(a) * on, -3f * Mathf.Sin(a) * on);
                    v[KtTwist] += 9f * Mathf.Sin(a) * on;
                    break;
                }
                case CmHold.Gather:  // leant into the push of it, weaving
                    CmAdd(v, KtHand, -1.6f * on, 0f, 0f); CmAdd(v, KtLeft, -1.6f * on, 0f, 0f);
                    v[KtTwist] += 4f * Mathf.Sin(t * 2.6f) * on; v[KtSide] += 2f * Mathf.Sin(t * 1.9f + 1f) * on;
                    shake = 0.5f * on;
                    break;
            }
            if (shake <= 0f || fxReduced)
                return;
            float n = Mathf.Sin(t * 71f) + 0.6f * Mathf.Sin(t * 113f + 1f), m = Mathf.Sin(t * 83f + 2f) + 0.6f * Mathf.Sin(t * 97f);
            bool gun = c.Grip == CmGrip.Gun;
            CmAdd(v, KtHand, gun ? shake * n : 0.4f * shake * m, gun ? 0f : 0.5f * shake * n, shake * m); CmAdd(v, KtLeft, gun ? shake * n : -0.4f * shake * n, gun ? 0f : 0.5f * shake * m, gun ? shake * m : shake * n);
            v[KtLean] += shake * n;
        }

        // --- What it's seen doing -------------------------------------------------------------------------------------------------

        void CmPlay(CmBody b, KtClip clip, CmEl el, CmMove move, float age, bool cast, float gone = -1f)
        {
            float now = KtClock;
            if (!cast && (b.Lift || b.Cast && b.Clip != null && now - b.At < Mathf.Min(b.Clip.End, 0.6f)))
                return;  // (an ability is seen through first; both arms are under a Meteor)
            System.Array.Copy(b.Now, b.From, KtN);
            foreach (int k in KtRound)
                b.From[k] -= 360f * Mathf.Round(b.From[k] / 360f);
            b.Clip = clip; b.El = el; b.Move = move; b.Cast = cast; b.At = now - age; b.Out = cast ? 0.32f : 0.2f;
            if (gone >= 0f)
                b.Gone = now + gone;
        }

        void CmPlay(CmBody b, CmMove move, float age = 0f, bool other = false, float gone = -1f)
        {
            var s = CmOfMove(move);
            CmPlay(b, other ? s.Other : s.Clip, CmCarries[b.Weapon].El, move, age, false, gone);
        }

        /// The newest effect of that kind that's `p`'s, by where the kind says whose it is.
        Effect CmFx(FxKind kind, Player p, int by)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
            {
                if (fx.Kind != kind || best != null && fx.T >= best.T)
                    continue;
                bool mine = by == 0 ? (int)fx.Pos2.X == p.Id : by == 1 ? (int)fx.Radius == p.Id : by == 2 ? fx.Pos.DistanceTo(p.Disp) < 60f : by == 3 ? fx.Pos2.DistanceTo(p.Disp) < 60f :
                    by == 4 ? (int)fx.Pos2.Y / 4 == p.Id : by == 5 ? FlOwner(fx) == p.Id : by == 6 ? (int)fx.Pos2.Y == p.Id : true;
                if (mine)
                    best = fx;
            }
            return best;
        }

        /// Whether that's one it hasn't seen (`i`: which of its kinds; an effect only gets older).
        static bool CmNew(CmBody b, int i, Effect fx, bool fresh)
        {
            float was = b.Ages[i];
            b.Ages[i] = fx == null ? 99f : fx.T;
            return !fresh && fx != null && fx.T < was && fx.T < 0.3f;
        }

        /// What `p` has just cast and what it holds, from what's on every screen.
        void CmWatch(Player p, CmBody b, float now, bool fresh)
        {
            var hold = CmHold.None;
            bool firing = game.HoldingFire(p);
            switch (p.Weapon.Id)
            {
                case WeaponId.Fireball: case WeaponId.Waterball: case WeaponId.Earthball:
                {
                    var rig = BallRigOf(p.Id);
                    bool aiming = p.Id == game.MyId && game.BallLobAimT >= 0f;
                    hold = aiming ? CmHold.LobAim : p.DrawT >= Game.BowMinDraw ? CmHold.Charge : CmHold.None;
                    if (rig.CastT > b.BallAt && !fresh)
                    {
                        if (rig.Big > 0.2f)
                            CmPlay(b, CmMove.BigThrow, 0f, false, 0.12f);
                        else
                            CmPlay(b, CmMove.Throw, 0f, rig.Left, rig.Left ? -1f : 0f);
                    }
                    b.BallAt = rig.CastT;
                    int lob = 0;
                    foreach (var z in game.Zones.Values)
                        if (z.Kind == ZoneKind.BallLob && z.Owner == p.Id)
                            lob = Mathf.Max(lob, z.Id);
                    if (lob > b.Lob && !fresh)
                        CmPlay(b, CmMove.LobThrow, 0f, false, 0.1f);
                    b.Lob = lob;  // (the newest in the air, as in CmShot)
                    break;
                }
                case WeaponId.ArcLightning:
                {
                    bool tagged = p.ArcTags.Count > 0;
                    hold = tagged || firing ? CmHold.Fork : CmHold.None;
                    if (b.Tagged && !tagged)
                        CmPlay(b, CmMove.ForkThrust);
                    b.Tagged = tagged;
                    if (CmNew(b, 1, CmFx(FxKind.ArcFork, p, 2), fresh) && !(b.Move == CmMove.ForkVolley && now - b.At < 0.3f))
                        CmPlay(b, CmMove.ForkVolley);
                    break;
                }
                case WeaponId.RadiantOrb:
                {
                    var swing = CmFx(FxKind.OrbSwing, p, 0);
                    if (CmNew(b, 1, swing, fresh))
                    {
                        int step = (int)swing.Pos2.Y;
                        if (step == Game.OrbBroken)
                            b.Clip = b.Cast ? b.Clip : null;  // (dropped for a parry)
                        else  // (begun so far in that the hand meets the ball when the host's does)
                            CmPlay(b, step == Game.OrbServe ? CmMove.OrbServe : step == Game.OrbBackhand ? CmMove.OrbBackhand : CmMove.OrbSpike, OrbMeets[step] - swing.Radius + swing.T);
                    }
                    if (CmNew(b, 2, OrbNewest(FxKind.Supernova, p.Id), fresh))
                        CmPlay(b, CmMove.OrbNova);
                    if (OrbAway(p))
                        b.Gone = now;
                    break;
                }
                case WeaponId.ChainLight:
                {
                    bool wheel = ChainWheelNow(p) != null, held = !wheel && (firing || p.LiveLinks.Count > 0), lashing = b.Move == CmMove.LiveLash && b.Clip != null && now - b.At < Game.LiveWind + Game.LiveRest;
                    var spin = CmFx(FxKind.ChainWheel, p, 0);
                    if (CmNew(b, 1, spin, fresh))
                    {
                        if (spin.Pos2.Y > 0.5f)
                            b.Clip = b.Cast ? b.Clip : null;  // (broken off)
                        else
                            CmPlay(b, CmMove.ChainWheel, spin.T);
                    }
                    var run = OrbNewest(FxKind.LiveRun, p.Id);
                    if (CmNew(b, 2, run, fresh))
                        CmPlay(b, CmMove.LiveLash, run.T + 0.03f);
                    else if (held && !b.Tagged && !lashing && !fresh)
                        CmPlay(b, CmMove.LiveCast);
                    b.Tagged = held && !lashing;
                    hold = b.Tagged ? CmHold.Chain : CmHold.None;
                    break;
                }
                case WeaponId.Nimbus:
                    hold = firing ? CmHold.Conduct : CmHold.None;
                    if (CmNew(b, 1, firing ? CmFx(FxKind.NimbusStrike, p, 7) : null, fresh))
                        CmPlay(b, CmMove.Strike);
                    if (CmNew(b, 2, CmFx(FxKind.NimbusStorm, p, 6), fresh))
                        CmPlay(b, CmMove.Storm);
                    break;
                case WeaponId.StaticShock:
                    hold = p.StaticOn ? CmHold.Cone : CmHold.None;
                    if (CmNew(b, 1, CmFx(FxKind.ArcBall, p, 1), fresh))
                        CmPlay(b, CmMove.CannonOut, 0f, false, 0.2f);
                    break;
                case WeaponId.IceShards:
                    hold = p.ShardSpin ? CmHold.Spin : CmHold.None;
                    if (CmShot(p, b, fresh) && firing || p.Orbiters > b.Orbs && !fresh)
                    {
                        b.Left = !b.Left;
                        CmPlay(b, CmMove.ShardFlick, 0f, b.Left);
                    }
                    b.Orbs = p.Orbiters;
                    break;
                case WeaponId.Stonespear:
                {
                    hold = p.SsLock != 0 ? CmHold.Volley : CmHold.None;
                    var slam = CmFx(FxKind.StoneSlam, p, 6);
                    if (CmNew(b, 1, slam, fresh) && slam.Pos2.X < 0.5f)
                        CmPlay(b, CmMove.StoneSlam, slam.T, false, 0.62f);
                    else if (CmShot(p, b, fresh) && !(b.Move == CmMove.StoneSlam && now - b.At < 0.5f))
                    {
                        b.Left = !b.Left;
                        CmPlay(b, CmMove.StoneThrow, 0f, b.Left);
                    }
                    break;
                }
                case WeaponId.WindClash:
                {
                    hold = p.WcTempestT > 0f ? CmHold.Tempest : CmHold.None;
                    var wave = CmFx(FxKind.WindWave, p, 4);
                    if (CmNew(b, 1, wave, fresh))
                    {
                        int step = System.Math.Abs((int)wave.Pos2.Y) % 4;
                        CmPlay(b, step < 2 ? CmMove.WindSwipe : step == 2 ? CmMove.WindLance : CmMove.WindRing, wave.T, step == 1, 0.1f);
                    }
                    break;
                }
                case WeaponId.Flamethrower: case WeaponId.WaterGun: case WeaponId.GaleGun:
                    hold = p.FtOn || p.FtBallOn ? CmHold.Gather : CmHold.None;
                    if (CmShot(p, b, fresh) && !p.FtOn && !p.FtBallOn || p.FtBallOn && !b.Ball && !fresh)
                        CmPlay(b, CmMove.GunKick);
                    b.Ball = p.FtBallOn;
                    break;
                case WeaponId.StormHammer:
                {
                    var swing = CmFx(FxKind.HammerThrow, p, 1);
                    if (CmNew(b, 1, swing, fresh))
                        CmPlay(b, swing.Pos2.X < 0.5f ? CmMove.HammerThrow : CmMove.HammerSlam, swing.T);
                    break;
                }
                case WeaponId.FrostLance:
                {
                    var step = CmFx(FxKind.FrostStep, p, 5);
                    if (CmNew(b, 1, step, fresh))
                    {
                        int n = FlStepOf(step) % Game.FlSteps;
                        CmPlay(b, n < 2 ? CmMove.LanceSweep : n == 2 ? CmMove.LanceStab : CmMove.LanceQuake, FlAge(step), n == 1);
                    }
                    break;
                }
            }
            if (b.Gale && p.GaleT <= 0f)
                CmPlay(b, CmOfMove(CmMove.GaleBlast).Clip, CmEl.Wind, CmMove.GaleBlast, 0f, true);
            b.Gale = p.GaleT > 0f;
            var call = CmFx(FxKind.Callout, p, 0);
            if (CmNew(b, 0, call, fresh) && CmCasts.TryGetValue((AbilityId)Mathf.RoundToInt(call.Pos2.Y), out var spell))
                CmPlay(b, spell.Clip, spell.El, CmMove.None, call.T, true);
            bool lift = game.HeldMeteor(p.Id) != null;
            if (b.Lift && !lift && !fresh)
                CmPlay(b, CmOfMove(CmMove.MeteorDrop).Clip, CmEl.Fire, CmMove.MeteorDrop, 0f, true);  // let go of (MeteorLook.cs)
            b.Lift = lift;
            if (hold != b.Hold)
            {
                b.Hold = hold;
                b.HeldAt = now;
            }
        }

        /// A shot of `p`'s that wasn't there a frame ago: newer than the newest in the air then (each run counts its shots from 1 again).
        bool CmShot(Player p, CmBody b, bool fresh)
        {
            int last = 0;
            foreach (var s in game.Bullets.Values)
                if (s.Owner == p.Id && s.Id > last && (p.Weapon.Id != WeaponId.Stonespear || s.Kind == Defs.StoneSpear))
                    last = s.Id;
            bool on = last > b.Shot && !fresh;
            b.Shot = last;
            return on;
        }

        // --- The figure takes it --------------------------------------------------------------------------------------------------

        // How open each hand is and which way its palm looks while this figure's arms are drawn (the B channel); under -0.5 a fist
        float heroOpenR = -1f, heroOpenL = -1f;

        /// Before a figure's arms are drawn: its open hands (none, for anyone who isn't casting).
        void CmPalms(Player p)
        {
            heroOpenR = heroOpenL = -1f;
            if (sdOn && sdMoveNow != null)
            {
                if (sdMirror) heroOpenR = sdPose.Palm; else heroOpenL = sdPose.Palm;  // (SoldierCasts.cs)
            }
            var b = CmOf(p);
            if (b == null)
                return;
            var grip = CmCarries[b.Weapon].Grip;
            if (grip == CmGrip.Palm)
                heroOpenR = b.Now[CmPalm];
            if (grip < CmGrip.Gun || b.Free > 0.35f)
                heroOpenL = b.Now[CmPalm + 1];
        }

        /// The way a palm looks: 0 up, 1 pushing along the arm, 2 down, 3 to the other hand (`s` 1 the right's, -1 the left's; `d` the arm's way).
        static Vector3 CmFacing(float code, Vector3 d, int s)
        {
            code = Mathf.Clamp(code, 0f, 3f);
            int i = Mathf.Min(2, (int)code);
            Vector3 v = Vector3.Lerp(CmFace(i, d, s), CmFace(i + 1, d, s), code - i);
            return v.sqrMagnitude < 0.01f ? Vector3.forward : v.normalized;
        }

        static Vector3 CmFace(int i, Vector3 d, int s) => i == 0 ? Vector3.forward : i == 1 ? d : i == 2 ? new Vector3(0.12f, 0f, -1f) : new Vector3(0.1f, -s, 0.1f);

        /// An open hand at the end of an arm that runs along `d`: its fingers' way and its back.
        static void CmOpen(float code, Vector3 d, int s, out Vector3 fingers, out Vector3 back)
        {
            Vector3 n = CmFacing(code, d, s), f = d + new Vector3(0.25f, 0f, 0.4f);
            back = -n;
            fingers = (f - n * Vector3.Dot(f, n)).normalized;
        }

        /// PvFigureArms: the hands where the move has them.
        void CmHands(Player p)
        {
            var b = CmOf(p);
            if (b == null)
                return;
            var v = b.Now;
            var grip = CmCarries[b.Weapon].Grip;
            if (grip == CmGrip.Own)
            {
                if (b.Move == CmMove.HammerThrow && b.Clip != null && HammerMoves(p, out var q) && q.Mode == 0 && q.Age >= Game.HammerThrowRelease)  // empty, on their way down from it
                {
                    float k = KtSoft((q.Age - Game.HammerThrowRelease) / 0.05f) * (1f - KtSoft((q.Age - Game.HammerThrowHide + 0.1f) / 0.12f));
                    figR = Vector3.Lerp(figR, KtV(v, KtHand), k); figL = Vector3.Lerp(figL, KtV(v, KtLeft), k);
                }
                figL = Vector3.Lerp(figL, KtV(v, KtLeft), b.Free);
                heroRodL = Vector3.Lerp(heroRodL, Vector3.forward, b.Free).normalized;
                return;
            }
            figR = KtV(v, KtHand); figL = KtV(v, KtLeft);
            heroRodR = KtWay(v[KtBlade], v[KtBlade + 1]);
            heroRodL = grip == CmGrip.Gun ? heroRodR : new Vector3(0.3f, 0.25f, 0.92f);
            if (grip == CmGrip.Palm)
                heroRodR = new Vector3(0.3f, -0.25f, 0.92f);  // (a fist of its own, when it makes one)
        }

        /// WpStanceOf: what it holds, carried by its right hand. False: held some other way.
        bool CmStance(Player p, out WpStanceAt st)
        {
            st = default(WpStanceAt);
            var b = CmOf(p);
            if (b == null)
                return false;
            var grip = CmCarries[b.Weapon].Grip;
            if (grip == CmGrip.Own)
                return false;
            var v = b.Now;
            Vector3 hand = KtV(v, KtHand), way = KtWay(v[KtBlade], v[KtBlade + 1]);
            if (grip == CmGrip.Palm)  // (it floats off the palm, a little ahead)
                way = v[CmPalm] < -0.5f ? new Vector3(0.6f, 0f, 0.8f) : (CmFacing(v[CmPalm], (hand - CmShoulder).normalized, 1) + new Vector3(0.45f, 0f, 0.1f)).normalized;
            st = new WpStanceAt { R = hand, L = hand + way * 12f, One = true };
            return true;
        }

        /// How big what floats over the palm is: gone as it's thrown, and gathered again.
        float CmFloat(Player p)
        {
            var b = CmOf(p);
            if (b == null || CmCarries[b.Weapon].Grip != CmGrip.Palm)
                return 1f;
            float k = KtSoft((KtClock - b.Gone - 0.06f) / 0.22f);
            if (b.Hold == CmHold.Charge)
                k *= 1f - KtSoft((KtClock - b.HeldAt) / 0.15f);
            if (b.Clip != null && b.Cast)  // (the hand is wanted for something else)
                k *= 1f - KtSoft((KtClock - b.At) / 0.08f) * (1f - KtSoft((KtClock - b.At - b.Clip.End) / b.Out));
            if (b.Move == CmMove.StoneSlam && b.Clip != null)
                k *= 1f - KtSoft((KtClock - b.At) / 0.08f) * (1f - KtSoft((KtClock - b.At - 0.6f) / 0.2f));
            return k;
        }

        /// WpHeld, over a palm: the parts waiting from `had` on, `k` of their size.
        void CmShrink(int had, Vector3 hand, float k)
        {
            if (k < 0.04f)
            {
                wpItems.RemoveRange(had, wpItems.Count - had);
                WpNothing();
                return;
            }
            for (int i = had; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                w.At = hand + (w.At - hand) * k; w.Px *= k;
                wpItems[i] = w;
            }
        }

        /// The left arm waiting with a weapon that has its own (the Frost Lance), off it to cast.
        void CmFreeArm(Player p)
        {
            var b = CmOf(p);
            if (b == null || b.Free <= 0f)
                return;
            Vector3 l = KtV(b.Now, KtLeft), to = WpStancePx(l, p.Aim, HammerUnit(p)), off = l - new Vector3(0f, -CmShoulder.y, CmShoulder.z);
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (w.Arm >= 0)
                    continue;
                KtAxes(p.Aim, out V2 dir, out V2 right);
                w.At = Vector3.Lerp(w.At, to, b.Free);
                w.X = Vector3.Lerp(w.X, KtArena(off.normalized, dir, right), b.Free).normalized;  // (WpReach draws it in along its arm)
                wpItems[i] = w;
            }
        }

        /// HeroLean: the whole of it turned, tipped or lifted by the move. False: it isn't.
        bool CmBodyLean(Player p)
        {
            var b = CmOf(p);
            if (b == null)
                return false;
            var v = b.Now;
            float turn = v[KtYaw] - 360f * Mathf.Round(v[KtYaw] / 360f);
            if (Mathf.Abs(turn) + Mathf.Abs(v[KtPitch]) + Mathf.Abs(v[KtRoll]) + Mathf.Abs(v[KtUp]) < 0.05f || DodgeK(p, out _, out _))
                return false;
            KtAxes(p.Aim, out V2 dir, out V2 right);
            KtLeanBy(v, dir, right, HammerUnit(p));
            return true;
        }

        /// A number that changes when its pose does (the figure is built again then: MsAgain).
        int CmPose(Player p)
        {
            var b = CmOf(p);
            if (b == null)
                return 0;
            int n = 17;
            foreach (int k in CmSeen)
                n = unchecked(n * 31 + Mathf.RoundToInt(b.Now[k] * (k == CmPalm || k == CmPalm + 1 ? 8f : k < KtYaw || k == KtCrouch ? 2f : 0.7f)));
            return n;
        }
        static readonly int[] CmSeen = { KtHand, KtHand + 1, KtHand + 2, KtLeft, KtLeft + 1, KtLeft + 2, CmHead, KtCrouch, KtLean, KtTwist, KtSide, CmPalm, CmPalm + 1 };

        // --- The light off its hands ------------------------------------------------------------------------------------------------

        const float CmTrailLife = 0.17f;

        static Rgba CmMid(CmEl e) => e == CmEl.Fire ? new Rgba(1f, 0.5f, 0.12f) : e == CmEl.Water ? new Rgba(0.2f, 0.62f, 1f) : e == CmEl.Ice ? new Rgba(0.52f, 0.86f, 1f) : e == CmEl.Wind ? new Rgba(0.55f, 0.95f, 0.8f) :
            e == CmEl.Stone ? new Rgba(0.82f, 0.56f, 0.3f) : e == CmEl.Spark ? new Rgba(0.45f, 0.64f, 1f) : new Rgba(1f, 0.84f, 0.38f);
        static Rgba CmHot(CmEl e) => e == CmEl.Fire ? new Rgba(1f, 0.92f, 0.62f) : e == CmEl.Water ? new Rgba(0.86f, 0.97f, 1f) : e == CmEl.Ice ? new Rgba(0.94f, 1f, 1f) : e == CmEl.Wind ? new Rgba(0.93f, 1f, 0.97f) :
            e == CmEl.Stone ? new Rgba(1f, 0.86f, 0.56f) : e == CmEl.Spark ? new Rgba(0.93f, 0.96f, 1f) : new Rgba(1f, 0.99f, 0.86f);

        CmEl CmElOf(CmBody b) => b.Clip != null && b.Cast ? b.El : CmCarries[b.Weapon].El;

        /// A hand's place in the arena, for the light behind it.
        void CmTrail(Player p, CmBody b, int i, float lit, Vector3 hand)
        {
            var path = b.Trails[i];
            if (path.Count > 0 && path[path.Count - 1].T > b.Clock)
                path.Clear();
            while (path.Count > 0 && b.Clock - path[0].T > CmTrailLife)
                path.RemoveAt(0);
            if (lit < 0.02f && (path.Count == 0 || path[path.Count - 1].E <= 0f) || i == 0 && CmCarries[b.Weapon].Grip >= CmGrip.Gun || i == 1 && CmCarries[b.Weapon].Grip >= CmGrip.Gun && b.Free <= 0f)
                return;
            Vector3 sh = new Vector3(0f, i == 0 ? CmShoulder.y : -CmShoulder.y, CmShoulder.z), d = hand - sh;
            if (d.magnitude > 28f)
                hand = sh + d.normalized * 28f;
            if (path.Count == 0 || path[path.Count - 1].T < b.Clock)
            {
                KtAxes(p.Aim, out V2 dir, out V2 right);
                path.Add(new KnTrail { At = KtAt(b.Now, p.Disp, dir, right, HammerUnit(p), hand), T = b.Clock, E = Mathf.Clamp01(lit) });
            }
        }

        /// With the Katana's trails (KtTrails): each hand's path and what its element leaves round it; `glow`: the pass that shines.
        void CmDraw(bool glow)
        {
            if (FxCalm)
                return;
            foreach (var p in game.Players.Values)
            {
                var b = CmOf(p);
                if (b == null || p.VanishT > 0f || PvHidesMe(p))
                    continue;
                var el = CmElOf(b);
                for (int i = 0; i < 2; i++)
                {
                    var path = b.Trails[i];
                    if (path.Count == 0)
                        continue;
                    EfBegin(p.Disp);
                    KnRibbon(path, glow, CmMid(el), CmHot(el), 0.4f, CmTrailLife);
                    var q = path[path.Count - 1];
                    if (q.T == b.Clock && q.E > 0.05f)
                        CmMotes(el, q.At, q.E, p.Id * 13 + i * 57, b.Clock, glow);
                    EfEnd();
                }
            }
        }

        /// What an element does round a hand at `o`: a new one of each thing as the last is spent, the same on every screen.
        void CmMotes(CmEl el, Vector3 o, float lit, int seed, float t, bool glow)
        {
            Rgba mid = CmMid(el), hot = CmHot(el);
            if (glow)
            {
                EfPuff(new V2(o.x, o.y), o.z, 7f + 3f * lit, mid.WithAlpha(0.32f * lit));
                EfPuff(new V2(o.x, o.y), o.z, 3f + 1.5f * lit, hot.WithAlpha(0.36f * lit));
                if (el == CmEl.Light)
                    for (int i = 0; i < 5; i++)  // rays, turning
                    {
                        float a = t * 1.3f + i * MathX.Tau / 5f, r = 11f + 3f * Mathf.Sin(t * 7f + i * 2f);
                        Vector3 d = EfRound(a);
                        EfStick(o + d * 3f, o + d * r * lit, 2.4f, 0.3f, hot.WithAlpha(0.5f * lit), mid.WithAlpha(0f));
                    }
                return;
            }
            int n = el == CmEl.Fire ? 7 : el == CmEl.Spark ? 3 : 6;
            for (int i = 0; i < n; i++)
            {
                float rate = el == CmEl.Fire ? 2.6f : el == CmEl.Wind ? 1.9f : 1.5f, k = t * rate + Hash01(seed + i * 7), u = k - Mathf.Floor(k);
                int one = seed + i * 31 + (int)Mathf.Floor(k) * 101;
                float a = Hash01(one) * MathX.Tau, h = Hash01(one + 1), fade = lit * Mathf.Sin(u * MathX.Pi);
                Vector3 out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                switch (el)
                {
                    case CmEl.Fire:  // licks of flame, drawn up and thin
                    {
                        Vector3 at = o + out_ * (4.5f * (1f - 0.6f * u)) + Vector3.forward * (15f * u - 2f);
                        EfStick(at, at + Vector3.forward * (6f * (1f - u) + 2f) - out_ * (2f * u), 3.4f * (1f - u) + 0.6f, 0.3f, hot.Mix(mid, u).WithAlpha(0.95f * lit * (1f - u * u)), new Rgba(0.95f, 0.2f, 0.06f).WithAlpha(0.2f * lit * (1f - u)));
                        break;
                    }
                    case CmEl.Water:  // drops led round, some of them falling off
                    {
                        float turn = a + t * 6f, fall = h > 0.6f ? 16f * u * u : 0f;
                        Vector3 at = o + EfRound(turn) * (5f + 2.5f * h) - Vector3.forward * fall;
                        EfBall(new V2(at.x, at.y), at.z, 1.1f + 0.9f * h, mid.Mix(hot, 0.35f).WithAlpha(0.9f * fade), 6);
                        break;
                    }
                    case CmEl.Ice:  // slivers, turning as they sink
                    {
                        Vector3 at = o + out_ * (3f + 6f * u) + Vector3.forward * (4f - 11f * u), d = (EfRound(a + t * 5f) + out_ * 0.4f) * (2.2f + 1.8f * h);
                        EfStick(at - d, at, 0.3f, 1.8f, hot.WithAlpha(0.2f * fade), hot.WithAlpha(0.95f * fade)); EfStick(at, at + d, 1.8f, 0.3f, hot.WithAlpha(0.95f * fade), mid.WithAlpha(0.2f * fade));
                        break;
                    }
                    case CmEl.Wind:  // threads of it, wound round the hand
                    {
                        float r = 5f + 5f * h + 3f * u, from = a + u * 5f, tilt = (h - 0.5f) * 1.6f;
                        Vector3 was = Vector3.zero;
                        for (int j = 0; j <= 6; j++)
                        {
                            float b = from - j * 0.3f;
                            Vector3 at = o + new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, Mathf.Sin(b + a) * r * tilt + 7f * u - 2f);
                            if (j > 0)
                                EfStick(was, at, 1.7f * (1f - j / 7f) + 0.2f, 1.7f * (1f - (j + 1) / 7f) + 0.2f, hot.WithAlpha(0.85f * fade * (1f - j / 7f)), mid.WithAlpha(0.85f * fade * (1f - (j + 1) / 7f)));
                            was = at;
                        }
                        break;
                    }
                    case CmEl.Stone:  // grit lifted off the floor to it
                    {
                        Vector3 at = o + out_ * (4f + 5f * (1f - u)) - Vector3.forward * (9f * (1f - u) - 3f);
                        Rgba rock = new Rgba(0.5f, 0.4f, 0.3f).Mix(new Rgba(0.3f, 0.25f, 0.21f), h);
                        EfBall(new V2(at.x, at.y), at.z, 1.2f + 1.3f * h, rock.WithAlpha(Mathf.Clamp01(3f * fade)), 5);
                        if (i < 2)
                            EfPuff(new V2(at.x, at.y), at.z, 4f + 4f * u, new Rgba(0.62f, 0.52f, 0.4f, 0.22f * fade));
                        break;
                    }
                    case CmEl.Spark:  // arcs off the fingers, struck again 16 times a second
                    {
                        int strike = seed + i * 17 + (int)(t * 16f) * 7;
                        Vector3 d = EfRound(Hash01(strike) * MathX.Tau) + Vector3.forward * (Hash01(strike + 1) - 0.4f);
                        EfBolt(o, o + d * (6f + 9f * Hash01(strike + 2)) * lit, 0.8f, 2.2f, mid.WithAlpha(0.7f * lit), hot.WithAlpha(lit), strike, 4);
                        break;
                    }
                    default:  // motes, floating up
                    {
                        Vector3 at = o + out_ * (3f + 5f * h) + Vector3.forward * (15f * u - 2f);
                        EfBall(new V2(at.x, at.y), at.z, 0.7f + 0.8f * h, hot.WithAlpha(fade), 5);
                        break;
                    }
                }
            }
        }

        /// A way round the camera's own circle (so a ring round a hand is seen as one).
        Vector3 EfRound(float a) => new Vector3(Mathf.Cos(a), 0.55f * Mathf.Sin(a), 0.85f * Mathf.Sin(a));
    }
}
