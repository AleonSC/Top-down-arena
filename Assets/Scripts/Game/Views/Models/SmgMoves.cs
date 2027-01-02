using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Burst SMG with the whole body, in the 3D view (rules: Core/BurstSmg.cs, Core/MagDump.cs; what was picked: Docs/BurstSmgRework.md). Three clips in KatanaMoves.cs's
    /// pose language, played through the Soldier's own body (SdTick, SoldierPose3D.cs) as the Scattergun's are, so it still walks, casts and dodges as with any gun:
    ///   - SgStitch: from the hip, from the shoulder, then a step in and the muzzle climbing. Each burst (Player.SmgSeq) puts the clip where it belongs (SgBurstAt).
    ///   - SgDump: the lunge and grab, the magazine into the gut, the boot. Who's held stands where the hand has them (SgCarry), a little off the floor (SgLift).
    ///   - SgRide: Mag Dump on one too heavy to lift (Game.Anchors): up onto its front (SgBodyLean), and a backward flip off it with the boot.
    ///   - DrawSmgMoves: the seam up whoever the third burst hits, the pops (FxKind.SmgPop), Mag Dump's rounds out of its back, the air behind who's booted.
    /// The rounds are the real ones (ShotLooks.cs); a burst's fly as high as the gun pointed (SgRise). The barrels' heat, flash and brass: DpsGunLooks.cs.
    public partial class ArenaApp
    {
        // h the grip, b the way the barrels point, g the left hand on the gun, l where that hand is otherwise, w n c the body, R L the feet
        const string SgR0 = "-7 6.6 0", SgL0 = "6.8 -4.6 0";
        static readonly KtClip SgStitch = new KtClip("h 0 9 8 25,.09 8 10.5 18,.33 6 10.5 18,.5 10 7 29.5,.78 8.5 7 29.5,.9 4 10 20,.98 11 7 19,1.28 13 5 34,1.4 7 7.5 40,1.75 7 8 34,2.15 9 7 28"
            + "|b 0 0 0,.09 0 -6,.33 0 -4,.5 0 0,.78 0 0,.9 0 -24,.98 0 -15,1.28 0 24,1.4 0 62,1.75 0 48,2.15 0 0|g 0 1"
            + "|w 0 24,.09 8,.33 4,.5 42,.78 38,.9 0,.98 40,1.28 44,1.4 12,1.75 16,2.15 36|n 0 4,.09 14,.33 10,.5 9,.78 6,.9 24,.98 20,1.28 -2,1.4 -18,1.75 -8,2.15 4|c 0 2,.09 7,.33 7,.5 2,.78 2,.9 9,.98 7,1.28 0,1.4 0,2.15 2"
            + "|R 0 " + SgR0 + ",.84 " + SgR0 + ",.97 -13 8 0,1.85 -13 8 0,2.0 -10 7 4,2.15 " + SgR0
            + "|L 0 " + SgL0 + ",.36 " + SgL0 + ",.43 11 -5 6,.5 9 -5 0,.84 9 -5 0,.9 14 -6 7,.97 15 -7 0,1.95 15 -7 0,2.15 " + SgL0);
        static readonly KtClip SgDump = new KtClip("h 0 9 8 26,.1 -2 12 20,.22 11 8 21,.28 12 7 22,.8 12 7 26,.88 6 9 25,1.0 4 11 24,1.2 7 9 34,1.7 9 7 28|b 0 0 0,.1 0 -10,.22 0 14,.8 0 24,.88 0 10,1.0 0 6,1.2 0 60,1.4 0 52,1.7 0 0"
            + "|g 0 1,.05 1,.1 0,1.4 0,1.6 1|l 0 14 -6 24,.1 16 -8 32,.2 34 -5 35,.8 35 -4 39,.88 22 -8 38,1.0 -10 -13 30,1.2 -6 -12 24,1.7 13 -5 24"
            + "|w 0 28,.1 44,.22 -6,.8 -4,.88 20,.98 -30,1.2 0,1.7 34|n 0 4,.1 10,.22 16,.8 6,.88 2,.98 -22,1.1 -16,1.25 4,1.7 3|c 0 2,.1 6,.22 7,.8 4,.88 3,.98 1,1.2 3,1.7 2"
            + "|R 0 " + SgR0 + ",.8 -11 7 0,.88 2 7 17,.97 31 3 25,1.07 30 3 24,1.18 8 6 8,1.28 5 7 0,1.6 " + SgR0 + "|L 0 " + SgL0 + ",.1 7 -5 7,.2 11 -6 0,.85 4 -5 0,1.3 0 -5 0,1.6 " + SgL0);
        // on one too heavy to lift: as SgDump to the grab, then up onto it, a hand in its collar and both feet on its front, and off it backward (SgBodyLean turns the body)
        static readonly KtClip SgRide = new KtClip("h 0 9 8 26,.1 -2 12 20,.2 6 12 22,.3 15 8 27,.8 15 8 29,.9 7 9 27,1.0 5 14 36,1.16 4 9 25,1.34 6 10 24,1.5 8 8 27,1.7 9 7 28"
            + "|b 0 0 0,.1 0 -10,.22 0 8,.32 0 -24,.8 0 -12,.9 0 -20,1.0 -30 20,1.16 0 30,1.34 0 10,1.7 0 0|g 0 1,.05 1,.1 0,1.34 0,1.55 1"
            + "|l 0 14 -6 24,.1 16 -8 32,.2 32 -6 38,.3 31 -9 41,.8 32 -9 42,.9 30 -9 38,1.0 8 -20 40,1.16 7 -10 22,1.34 12 -14 20,1.5 12 -10 18,1.7 13 -5 24"
            + "|w 0 28,.1 44,.22 -4,.8 2,.9 10,1.0 -14,1.16 0,1.7 34|n 0 4,.1 10,.22 14,.34 24,.8 18,.9 34,1.0 -20,1.12 30,1.3 34,1.45 22,1.7 3|c 0 2,.1 6,.22 7,.34 6,.8 5,.9 11,.99 0,1.12 11,1.3 10,1.42 9,1.7 2"
            + "|R 0 " + SgR0 + ",.1 " + SgR0 + ",.2 -2 7 9,.3 8 9 8,.8 8 9 7,.9 6 9 9,.99 12 7 0,1.12 9 6 15,1.3 4 7 10,1.42 -7 8 0,1.7 " + SgR0
            + "|L 0 " + SgL0 + ",.1 7 -5 7,.2 10 -7 6,.3 11 -8 1,.8 11 -8 2,.9 8 -8 5,.99 13 -7 0,1.12 11 -5 16,1.3 8 -6 9,1.42 9 -6 0,1.7 " + SgL0);
        static readonly float[] SgBurstAt = { 0.12f, 0.55f, 0.98f };  // s into SgStitch each burst's first round goes
        const float SgStitchEnd = 2.15f, SgDumpEnd = 1.7f, SgHeld = 15f, SgSeamLife = 0.55f;  // (SgHeld: px off the floor at the end of the magazine)
        static readonly Rgba SgPale = new Rgba(0.9f, 1f, 0.93f);

        struct SgStitchAt { public float T; public int Foe, N; }

        sealed class SgState
        {
            public int Seq = -1, Num, Round;           // Player.SmgSeq as last seen; the burst it's on (1-3), and its rounds so far
            public float Began = -9f, Told = -9f, Rate = 1f, Feet, Clock = -9f;  // when that burst began, by its first round; when Seq last rose
            public bool Dump; public float DumpAt = -9f; public int Shot, Foe;   // Mag Dump: running, since when, its rounds so far, who's held (kept after)
            public float BootAt = -9f, Way;            // when Foe was booted, and which way
            public bool Ride, Flip; public bool Down; public float FlipAt, On, High, Back;  // on one too heavy to lift, and off it again; how far up onto it; how high it hangs; the way off it
            public readonly List<float> Shots = new List<float>();               // when each round went
            public readonly List<SgStitchAt> Seam = new List<SgStitchAt>();
        }
        readonly Dictionary<int, SgState> sgStates = new Dictionary<int, SgState>();
        readonly Dictionary<int, float> sgHigh = new Dictionary<int, float>();   // how high a round (its Bullet.Id) ends up

        SgState SgOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!sgStates.TryGetValue(key, out var s))
                sgStates[key] = s = new SgState();
            return s;
        }

        void ClearSmgLooks() { sgStates.Clear(); sgHigh.Clear(); }

        static bool SgHas(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.BurstSmg;

        /// Juice, each frame: the bursts and the Mag Dumps the game tells of.
        void UpdateSmgLooks()
        {
            if (sgHigh.Count > 200)
                sgHigh.Clear();
            foreach (var p in game.Players.Values)
            {
                if (!SgHas(p))
                    continue;
                var s = SgOf(p);
                bool cold = s.Seq < 0 || juiceClock - s.Clock > 0.5f;
                s.Clock = juiceClock;
                if (s.Seq != p.SmgSeq)
                {
                    s.Seq = p.SmgSeq;
                    if (!cold && p.SmgBurst > 0)
                    {
                        s.Told = juiceClock;
                        if (juiceClock - s.Began > 0.12f || s.Num != p.SmgBurst)
                            SgBegin(p, s, p.SmgBurst);
                    }
                }
                SgDumping(p, s);
                s.Shots.RemoveAll(t => juiceClock - t > 0.3f);
                s.Seam.RemoveAll(q => juiceClock - q.T > SgSeamLife);
            }
        }

        void SgBegin(Player p, SgState s, int num)
        {
            s.Num = num; s.Round = 0; s.Began = juiceClock; s.Rate = PwLone ? 1f : game.StitchRate(p); s.Dump = false;
            if (num == 1)
                s.Seam.Clear();
        }

        /// Mag Dump: when it began (yours by your own press, ahead of the host's word), its rounds, and the boot.
        void SgDumping(Player p, SgState s)
        {
            bool own = p == game.Me && game.MagNow >= 0f;
            float t = own ? game.MagNow : p.MagT;
            if (t > 0f)
            {
                if (!s.Dump || Mathf.Abs(juiceClock - s.DumpAt - t) > 0.15f)
                {
                    if (!s.Dump)
                    {
                        s.Shot = 0; s.Foe = 0; s.BootAt = -9f; s.Ride = s.Flip = s.Down = false; s.On = 0f;
                    }
                    s.DumpAt = juiceClock - t;
                }
                s.Dump = true;
            }
            else if (s.Dump && (juiceClock - s.DumpAt < Game.MagTime - 0.15f || p.Parrying || p.StunT > 0f))
                s.Dump = false;  // (cut short, or nobody there)
            if (!s.Dump)
                return;
            if (p.MagGrab != 0)
                s.Foe = p.MagGrab;
            float at = juiceClock - s.DumpAt;
            SgRiding(p, s, at);
            while (s.Shot < Game.MagRounds && at >= Game.MagFireFrom + Game.MagGap * s.Shot)
            {
                s.Shot++;
                if (p.MagGrab != 0)
                    SgGutShot(p, s);
            }
        }

        /// On one too heavy to lift: up onto it, and the flip.
        void SgRiding(Player p, SgState s, float at)
        {
            bool own = p == game.Me;
            if (!s.Flip)
            {
                Enemy e = null;  // (set here: Unity's compiler doesn't follow an `out` through `on`)
                bool on = p.MagGrab != 0 && game.Enemies.TryGetValue(p.MagGrab, out e) && e.Hp > 0f && Game.Anchors(e) && (!own || game.MagRiding);
                if (on)
                {
                    s.Ride = true;
                    float u = HeroUnit(p), top = MsLookOf(e.Type) != null ? MsLookOf(e.Type).Top * e.Radius / MsUnits : e.Radius * 1.4f;
                    s.High = Mathf.Clamp(top * 0.5f, 22f * u, 52f * u);
                    s.Back = (p.Disp - e.Disp).Angle;
                }
                else if (own ? game.MagFlipping : s.Ride && at > Game.MagBootAt - 0.08f)
                {
                    s.Flip = true;
                    s.FlipAt = own ? juiceClock : s.DumpAt + Game.MagBootAt;
                    if (own && !game.DashDir.IsZero)
                        s.Back = game.DashDir.Angle;
                }
                else
                    s.Ride = false;
            }
            s.On = Mathf.MoveTowards(s.On, s.Ride && !s.Flip ? 1f : 0f, Time.deltaTime / 0.11f);
            if (s.Flip && !s.Down && juiceClock - s.FlipAt > Game.MagFlipTime)
            {
                s.Down = true;
                Puff(p.Disp + new V2(0f, p.Def.BodyR * 0.4f), V2.FromAngle(s.Back + MathX.Pi), 9);
            }
        }

        /// Is it on a boss in a Mag Dump, or flipping off one? No dash streak and no blinking then: the move has its own light.
        bool SgOnOne(Player p) => SgHas(p) && !PwLone && sgStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) && s.Dump && (s.Ride || s.Flip) && juiceClock - s.Clock < 0.5f;

        const float SgHang = 0.8f, SgHop = 30f;  // how far back it leans off who it's on, radians; how much higher the flip goes

        /// HeroLean (Bodies.cs): the body hung on a boss's front, or going over backward off it.
        bool SgBodyLean(Player p)
        {
            if (FxCalm || p == null || p.Downed || PwLone || !SgHas(p) || !sgStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) || !s.Dump)
                return false;
            float u = HeroUnit(p), mid = 21f * u;
            V2 back = V2.FromAngle(s.Back);
            if (s.Flip)
            {
                float f = Mathf.Clamp01((juiceClock - s.FlipAt) / (Game.MagFlipTime * 1.04f));
                if (f >= 1f)
                    return false;
                float turn = Mathf.Lerp(SgHang, MathX.Tau, 1f - Mathf.Pow(1f - f, 1.7f)), tuck = Mathf.Sin(MathX.Pi * f);
                LeanAbout(back, turn, 0f, 1f - 0.16f * tuck, 1f, mid, Mathf.Lerp(s.High, mid, f) + SgHop * u * 4f * f * (1f - f));
                return true;
            }
            float on = OrbEase(s.On, 0f, 1f);
            if (on <= 0f)
                return false;
            float jolt = s.Shots.Count > 0 ? Mathf.Clamp01(1f - (juiceClock - s.Shots[s.Shots.Count - 1]) / 0.05f) : 0f;
            LeanAbout(back, (SgHang + 0.07f * jolt) * on, 0f, 1f, 1f, mid, Mathf.Lerp(mid, s.High, on) + SgHop * u * 0.6f * on * (1f - on));
            return true;
        }

        /// A round of it into who's held (the ones that miss are real rounds, and show themselves).
        void SgGutShot(Player p, SgState s)
        {
            s.Shots.Add(juiceClock);
            V2 dir = V2.FromAngle(p.Aim), at = p.Disp + dir * 30f;
            float z = 0f;
            if (s.Ride && seenEnemies.TryGetValue(s.Foe, out var foe))
                foe.RockV += dir * 0.55f;  // (RockBackLook.cs)
            if (GunTipOf(p, 1, out V2 tip, out float tz))
            {
                at = tip; z = tz;
            }
            partZ = z;
            BurstSmgShot(p, null, DpsOf(p.Id), new GunShot { Dir = dir, Side = dir.Orthogonal(), Bd = dir, At = at, Volley = true });  // DpsGunLooks.cs: the flash and the brass
            partZ = 0f;
            if (p == game.Me && s.Shot == Game.MagRounds / 2)
                OrbBlow(0f, 2f);  // ClipFeel.cs
        }

        /// A round has just left the muzzle (BurstSmgShot). On a guest it may be ahead of the word on which burst it is: the next, then.
        void SgFired(Player p, Bullet b)
        {
            var s = SgOf(p);
            if (s.Dump)
            {
                s.Shots.Add(juiceClock);
                return;
            }
            float last = s.Shots.Count > 0 ? s.Shots[s.Shots.Count - 1] : -9f;
            if (juiceClock - last > 0.15f / Mathf.Max(0.1f, s.Rate) && juiceClock - s.Told > 0.1f)
                SgBegin(p, s, s.Num % Game.StitchBursts + 1);
            s.Shots.Add(juiceClock);
            sgHigh[b.Id] = s.Num == 1 ? 9f : s.Num == 2 ? 27f : 8f + 6f * Mathf.Min(s.Round, 9);
            s.Round++;
        }

        /// How much higher (or lower) than other shots a round of its flies by now: it goes where the gun pointed.
        float SgRise(Bullet b) =>
            b.Kind == Defs.HealerShot && sgHigh.TryGetValue(b.Id, out float z) ? (z - PvShotLift) * Mathf.Clamp01((b.Life0 - b.Life) * b.Vel.Length / 130f) : 0f;

        /// ClipShotHit's neighbour: a round ended in an enemy: the third burst's leave a stitch in them.
        void SgHit(ShotSeen q)
        {
            if (q.Kind != Defs.HealerShot || !game.Players.TryGetValue(q.Owner, out var p) || !SgHas(p))
                return;
            var s = SgOf(p);
            if (s.Num != Game.StitchBursts || juiceClock - s.Began > 1f)
                return;
            Enemy on = null;
            float near = 60f;
            foreach (var e in game.Enemies.Values)
            {
                float d = e.Disp.DistanceTo(q.Pos) - e.Radius;
                if (d < near)
                {
                    near = d;
                    on = e;
                }
            }
            if (on != null)
                s.Seam.Add(new SgStitchAt { T = juiceClock, Foe = on.Id, N = s.Seam.Count % 10 });
        }

        // --- The body ------------------------------------------------------------------------------------------------------------

        /// Where in which clip it is; null: in none (aiming, standing by, running: SoldierPose3D.cs).
        KtClip SgClipOf(Player p, out float at)
        {
            at = 0f;
            if (PwLone || !sgStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) || juiceClock - s.Clock > 0.5f)
                return null;
            if (s.Dump)
            {
                at = juiceClock - s.DumpAt;
                return at < SgDumpEnd ? s.Ride || s.Flip ? SgRide : SgDump : null;
            }
            if (s.Num == 0)
                return null;
            float since = (juiceClock - s.Began) * s.Rate;
            at = SgBurstAt[s.Num - 1] + since;
            if (s.Num == Game.StitchBursts)
                return at < SgStitchEnd ? SgStitch : null;
            if (since > 0.4f && !(SdFiring(p) && since < 1f))
                return null;
            at = Mathf.Min(at, SgBurstAt[s.Num] - 0.02f);  // (waiting to fire)
            return SgStitch;
        }

        /// SdTick: its pose in that clip, `c` at `t`, kicked back by each round.
        SdPose SgPose(Player p, KtClip c, float t)
        {
            var s = SgOf(p);
            System.Func<int, Vector3> V = k => new Vector3(c.At(k, t, 0f), c.At(k + 1, t, 0f), c.At(k + 2, t, 0f));
            float bend = c.At(KtLean, t, 0f) * Mathf.Deg2Rad, kick = 0f;
            var q = new SdPose
            {
                R = V(KtHand), L = V(KtLeft), Yaw = c.At(KtBlade, t, 0f) * Mathf.Deg2Rad, Pitch = c.At(KtBlade + 1, t, 0f) * Mathf.Deg2Rad, On = c.At(KtGrip, t, 0f),
                Twist = c.At(KtTwist, t, 0f) * Mathf.Deg2Rad, Lean = bend / 1.35f, Nod = -0.5f * Mathf.Min(0f, bend) + 0.1f * bend, Crouch = c.At(KtCrouch, t, 0f), Bob = 0.5f, Sway = 0.15f,
            };
            foreach (float at in s.Shots)
                kick += Mathf.Pow(Mathf.Clamp01(1f - (juiceClock - at) / 0.1f), 2f);
            kick = Mathf.Min(1.5f, kick);
            q.R += SdWay(q.Yaw, q.Pitch) * (-3.4f * kick);
            q.Pitch += 0.09f * kick; q.Twist += 0.07f * kick; q.Lean -= 0.05f * kick;
            scFootR = V(KtFootR); scFootL = V(KtFootL);
            return q;
        }

        /// SdTick, whatever it's doing: its feet go into the clip's places and out of them (as ScStand: ScatterMoves.cs).
        void SgStand(Player p, bool on)
        {
            scFeet = 0f;
            if (PwLone)
                return;
            var s = SgOf(p);
            s.Feet = Mathf.MoveTowards(s.Feet, on ? 1f : 0f, Time.deltaTime / 0.1f);
            scFeet = KtSoft(s.Feet);
            if (!on)
            {
                scFootR = new Vector3(-7f, 6.6f, 0f); scFootL = new Vector3(6.8f, -4.6f, 0f);
            }
        }

        // --- Who it holds --------------------------------------------------------------------------------------------------------

        /// UpdateJuice, once the poses are in: who's held is where the hand has them now, jolted by each round.
        void SgCarry()
        {
            foreach (var p in game.Players.Values)
            {
                if (p.MagGrab == 0 || !SgHas(p) || !game.Enemies.TryGetValue(p.MagGrab, out var e) || e.Hp <= 0f || !OaLifts(e))
                    continue;
                var s = SgOf(p);
                float t = juiceClock - s.DumpAt, jolt = s.Shots.Count > 0 ? Mathf.Clamp01(1f - (juiceClock - s.Shots[s.Shots.Count - 1]) / 0.05f) : 0f;
                if (!s.Dump || t < Game.MagGrabAt)
                    continue;
                V2 to = p.Disp + V2.FromAngle(p.Aim) * (Game.MagHoldOut + e.Radius + 2.5f * jolt);
                e.Disp += (to - e.Disp) * OrbSoft(t, Game.MagGrabAt, Game.MagGrabAt + 0.08f);
            }
        }

        /// Is it in a Mag Dump's grip? Then only the grip says how high it is (on a guest the air it's kept in runs on between the host's words).
        bool SgGrips(Enemy e)
        {
            if (Pv3D)
                foreach (var p in game.Players.Values)
                    if (p.MagGrab == e.Id && SgHas(p))
                        return OaLifts(e);
            return false;
        }

        /// How high the grip has it (LiftOf), and coming down from it.
        float SgLift(Enemy e)
        {
            if (Pv3D)
                foreach (var s in sgStates.Values)
                    if (s.Foe == e.Id && OaLifts(e))
                    {
                        float t = juiceClock - s.DumpAt;
                        return s.Dump && t < 1.4f ? SgHeld * OrbSoft(t, 0.26f, 0.8f) * (1f - OrbSoft(t, Game.MagBootAt, Game.MagBootAt + 0.23f)) : 0f;
                    }
            return 0f;
        }

        // --- The light -----------------------------------------------------------------------------------------------------------

        static float SgTall(Enemy e) => e.Radius / 14f;

        /// Over the arena's contents, beside DrawOrbs (WorldRenderer.cs).
        void DrawSmgMoves()
        {
            foreach (var fx in FxOf(FxKind.SmgPop))
                if (fx.T < fx.Dur)
                    SgPopFx(fx);
            if (!Ef3D || !fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!SgHas(p) || !sgStates.TryGetValue(unchecked(p.Id + pwSalt), out var s))
                    continue;
                SgSeam(s);
                if (!game.Enemies.TryGetValue(s.Foe, out var e) || e.Hp <= 0f)
                    continue;
                float g = juiceClock - s.BootAt;
                if (g < 0.4f && OaLifts(e))
                    SgFlying(e, s.Way, g);
                else if (p.MagGrab == e.Id)
                    SgOutOfBack(p, s, e);
                if (s.Flip)
                    SgFlipping(p, s, juiceClock - s.FlipAt);
            }
        }

        void SgPopFx(Effect fx)
        {
            int code = (int)fx.Pos2.Y, seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            if (!Ef3D || !fxOn)
            {
                if (fx.T < 0.25f && code != Game.SmgFxGrab)
                    Arc(fx.Pos, 12f + 90f * fx.T, 3f, Game.SmgGreen.WithAlpha(1f - fx.T / 0.25f), 24);
                return;
            }
            if (code == Game.SmgFxStitch)
                SgPopAt(Orb3(fx.Pos, 50f), 46f, fx.T, seed);
            else if (code == Game.SmgFxBoot)
            {
                SgPopAt(Orb3(fx.Pos, 27f), 30f, fx.T, seed);
                if (sgStates.TryGetValue(unchecked((int)fx.Pos2.X + pwSalt), out var s) && s.Flip)
                    SgKickOff(Orb3(fx.Pos, s.High), V2.FromAngle(fx.Radius), fx.T, seed);
            }
            else
                SgGrabRing(Orb3(fx.Pos, 34f), 16f, fx.T);
        }

        /// The hand shuts on somebody.
        void SgGrabRing(Vector3 at, float r, float a)
        {
            float k = a / 0.18f;
            if (k < 1f)
                OrbHoop(at, r * (0.5f + 0.8f * OrbEase(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - k), SgPale.WithAlpha(1f - k), 18);
        }

        /// Green light going off, off the floor.
        void SgPopAt(Vector3 c, float r, float a, int seed)
        {
            float k = a / 0.4f, f = 1f - k, o = OrbEase(k, 0f, 1f);
            if (k >= 1f)
                return;
            Rgba col = Game.SmgGreen;
            EfPuff(OrbXY(c), c.z, r * 0.75f * f, col.WithAlpha(0.55f * f));
            if (r * 0.3f * f > 0.4f)
                OrbDisc(c, r * 0.3f * f, Rgba.White.WithAlpha(f), col.Mix(Rgba.White, 0.45f).WithAlpha(f), col.WithAlpha(f));
            OrbHoop(c, r * o, 0f, MathX.Pi / 2f - 0.64f, 4f * f + 0.4f, col.WithAlpha(f), 28);
            for (int i = 0; i < 14; i++)
            {
                Vector3 d = OrbFace((i + OrbRnd(seed + i)) * MathX.Tau / 14f);
                EfStick(c + d * (r * 0.7f * o), c + d * (r * (0.9f + 0.6f * OrbRnd(seed + i + 20)) * o), 3f * f, 0.4f, SgPale, col.WithAlpha(f));
            }
        }

        /// The seam up whoever the third burst is sewing: a stitch where each round went in, the thread between them.
        void SgSeam(SgState s)
        {
            float k = 1f - OrbLin((juiceClock - s.Began) * s.Rate, 0.36f, 0.48f);  // (it comes undone with the pop)
            if (k <= 0f || s.Num != Game.StitchBursts)
                return;
            foreach (var q in s.Seam)
            {
                if (!game.Enemies.TryGetValue(q.Foe, out var e) || e.Hp <= 0f)
                    continue;
                float step = 4.4f * SgTall(e);
                Vector3 p = Orb3(e.Disp + new V2(0f, e.Radius * 0.75f), LiftOf(e) + 7f + step * q.N), side = new Vector3(4.6f, 0f, 1.6f);  // (on the side the camera sees)
                EfStick(p - side, p + side, 2.6f, 2.6f, Game.SmgGreen.WithAlpha(k), SgPale.WithAlpha(k));
                if (q.N > 0)
                    EfStick(p, p - new Vector3(0f, 0f, step), 1.6f, 1.6f, SgPale.WithAlpha(k), Game.SmgGreen.WithAlpha(k));
            }
        }

        /// Mag Dump's rounds, out of the back of who's held.
        void SgOutOfBack(Player p, SgState s, Enemy e)
        {
            for (int i = 0; i < s.Shots.Count; i++)
            {
                float a = juiceClock - s.Shots[i];
                if (a > 0.14f)
                    continue;
                int seed = (int)(s.Shots[i] * 997f);
                float yaw = p.Aim + 0.28f * (2f * OrbRnd(seed) - 1f), up = 0.3f * (OrbRnd(seed + 1) - 0.3f), k = 1f - a / 0.14f;
                Vector3 o = Orb3(e.Disp + V2.FromAngle(p.Aim) * (e.Radius * 0.8f), (s.Ride ? s.High + 4f : 26f) + LiftOf(e)), d = new Vector3(Mathf.Cos(yaw), Mathf.Sin(yaw), up);
                Vector3 from = o + d * (900f * Mathf.Max(0f, a - 0.05f)), to = o + d * (900f * a + 8f);
                float w = 3.4f * k + 1f;
                Rgba col = Game.SmgGreen;
                EfStick(from, to, 0.6f, w * 2.3f, col.WithAlpha(0f), col.WithAlpha(0.4f));
                EfStick(from, to, 0.4f, w, col.WithAlpha(0.15f), col);
                EfStick(Vector3.Lerp(from, to, 0.45f), to, 0.3f, w * 0.55f, SgPale.WithAlpha(0f), Rgba.White);
            }
        }

        /// Both feet off a boss's front, `a` s ago: rings along the kick, and sparks thrown back past whoever kicked.
        void SgKickOff(Vector3 c, V2 dir, float a, int seed)
        {
            float k = a / 0.42f, f = 1f - k, o = OrbEase(k, 0f, 1f);
            if (k >= 1f)
                return;
            V2 side = dir.Orthogonal();
            for (int j = 0; j < 2; j++)
            {
                float r = (20f + 44f * o) * (1f - 0.35f * j);
                Vector3 at = c - Sg3(dir * (10f * j * o), 0f), was = default(Vector3);
                for (int i = 0; i <= 26; i++)
                {
                    float q = i * MathX.Tau / 26f;
                    Vector3 to = at + Sg3(side * (Mathf.Cos(q) * r), Mathf.Sin(q) * r);
                    if (i > 0)
                        EfStick(was, to, 4.5f * f + 0.4f, 4.5f * f + 0.4f, (j == 0 ? SgPale : Game.SmgGreen).WithAlpha(f), (j == 0 ? SgPale : Game.SmgGreen).WithAlpha(f));
                    was = to;
                }
            }
            for (int i = 0; i < 18; i++)
            {
                float q = (i + OrbRnd(seed + i)) * MathX.Tau / 18f, wide = 0.5f + 0.7f * OrbRnd(seed + i + 40), far = 34f + 60f * OrbRnd(seed + i + 80);
                Vector3 d = Sg3(dir * -0.8f + side * (Mathf.Cos(q) * wide), Mathf.Sin(q) * wide * 0.8f + 0.15f);
                EfStick(c + d * (far * o * 0.75f), c + d * (far * o + 8f), 0.4f, 3.2f * f, Game.SmgGreen.WithAlpha(0f), SgPale.WithAlpha(f));
            }
        }

        static Vector3 Sg3(V2 d, float z) => new Vector3(d.X, d.Y, z);

        /// The flip off a boss, `g` s into it: what its arc leaves in the air.
        void SgFlipping(Player p, SgState s, float g)
        {
            float f = g / Game.MagFlipTime, u = HeroUnit(p), mid = 21f * u, left = 1f - Mathf.Clamp01((f - 0.7f) / 0.5f);
            if (f > 1.2f)
                return;
            V2 back = V2.FromAngle(s.Back), side = back.Orthogonal();
            System.Func<float, Vector3> arc = q =>  // (where its hips were, as the dash carries it: Game.LocalMagRide)
            {
                float far = 0.6f * q + 0.4f * (1f - Mathf.Pow(1f - q, 3f)), now = 0.6f * Mathf.Min(1f, f) + 0.4f * (1f - Mathf.Pow(1f - Mathf.Min(1f, f), 3f));
                return Orb3(p.Disp - back * (Game.MagFlipFar * (now - far)), Mathf.Lerp(s.High, mid, q) + SgHop * u * 4f * q * (1f - q));
            };
            float to = Mathf.Min(1f, f), from = Mathf.Max(0f, to - 0.5f);
            for (int j = -1; j <= 1; j++)
            {
                Vector3 off = Sg3(side * (j * 7f * u), j == 0 ? 7f * u : 0f);
                Vector3 was = arc(from) + off;
                for (int i = 1; i <= 9; i++)
                {
                    float a0 = (i - 1) / 9f, a1 = i / 9f;
                    Vector3 at = arc(Mathf.Lerp(from, to, a1)) + off;
                    Rgba c = j == 0 ? SgPale : Game.SmgGreen;
                    EfStick(was, at, (j == 0 ? 4f : 2.6f) * a0 + 0.3f, (j == 0 ? 4f : 2.6f) * a1 + 0.3f, c.WithAlpha(0.6f * a0 * left), c.WithAlpha(0.6f * a1 * left));
                    was = at;
                }
            }
        }

        /// The air behind who's booted, `g` s after it.
        void SgFlying(Enemy e, float way, float g)
        {
            V2 dir = V2.FromAngle(way), side = dir.Orthogonal();
            float len = Mathf.Min(Game.MagFar / Game.MagFlight * 0.09f, Game.MagFar / Game.MagFlight * g), left = 1f - g / 0.4f;
            for (int i = 0; i < 6; i++)
            {
                V2 at = e.Disp + side * (27f * (OrbRnd(i) - 0.5f)) - dir * (e.Radius * 0.7f);
                float z = LiftOf(e) + 10f + 34f * OrbRnd(i + 7);
                EfStick(Orb3(at - dir * len, z), Orb3(at, z), 0.5f, 5f * left, SgPale.WithAlpha(0f), SgPale.WithAlpha(0.7f));
            }
        }

        /// Juice's new-effects pass: FxKind.SmgPop. The boot also starts who's booted on their way here.
        void SgEffect(Effect fx)
        {
            if (fx.Kind != FxKind.SmgPop || !game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                return;
            int code = (int)fx.Pos2.Y;
            if (code == Game.SmgFxBoot)
            {
                var s = SgOf(p);
                s.BootAt = juiceClock; s.Way = fx.Radius;
            }
            if (p != game.Me)
                return;
            switch (code)  // ClipFeel.cs
            {
                case Game.SmgFxStitch: OrbBlow(0.05f, 6f); break;
                case Game.SmgFxGrab: OrbBlow(0f, 3f); break;
                case Game.SmgFxBoot: OrbBlow(0.09f, 10f); break;
            }
        }
    }
}
