using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Flak Cannon with the whole body, in the 3D view (rules: Core/FlakCannon.cs; what was picked: Docs/FlakCannonRework.md).
    ///   - The moves are KatanaMoves.cs's pose clips (FkBody: h b the gun's grip and the way it points, l the left hand when it's off the carry handle): the guard at the
    ///     hip; Skip Shot, one-handed, side-arm and then backhand; Fire for Effect, the gun stood on its butt and three shells dropped down it.
    ///   - Each shell out kicks the gun and the body (FkFired, from TankGunLooks.cs FlakCannonShot; FkUpShot).
    ///   - FkDraw, in both passes: the light, air and smoke at the muzzle (no flash: the tank guns have none), the arc the barrel leaves, the spent case, the shells skimming,
    ///     going up and coming down, the marks they come down on, and every burst (FxKind.FlakBurst).
    /// The view from above (retired) keeps TankGunLooks.cs.
    public partial class ArenaApp
    {
        const string FkH0 = "7 9 21", FkB0 = "0 0", FkL0 = "18 -6 30", FkR0 = "-10 9 0", FkF0 = "10 -8 0";
        const float FkSide = 0.42f, FkBack = 1.2f, FkSideDone = 0.8f, FkSkipEnd = 1.95f, FkWind = 0.14f;  // s into Skip Shot's clip: the two shots, the first one's swing over, the guard again; where it winds up from
        const float FkDrop = 0.24f, FkRise = 0.3f, FkSky = 300f;                                         // s a shell is seen coming down, going up; px, from how high

        /// 0 the guard, 1 Skip Shot (both shots), 2 Fire for Effect (from the press).
        static readonly string[] FkBody =
        {
            "h 0 " + FkH0 + "|b 0 " + FkB0 + "|g 0 1|l 0 " + FkL0 + "|w 0 30|n 0 6|c 0 3|R 0 " + FkR0 + "|L 0 " + FkF0,
            "h 0 " + FkH0 + ",.14 0 14 20,.3 -7 17 17,.42 15 12 12,.5 18 1 14,.58 15 -6 17,.8 12 -7 19,1.08 4 -13 18,1.2 18 1 12,1.3 14 13 15,1.4 8 16 18,1.6 7 14 20,1.95 " + FkH0
                + "|b 0 " + FkB0 + ",.14 50 -4,.3 104 -6,.42 0 -4,.5 -44 0,.58 -66 6,.8 -66 8,1.08 -96 0,1.2 0 -4,1.29 48 2,1.4 72 8,1.6 60 8,1.95 0 0|g 0 1,.03 1,.1 0,1.72 0,1.88 1|l 0 " + FkL0 + ",.14 12 -14 26,.3 15 -11 27,.5 -6 -20 24,.8 -4 -18 22,1.08 -10 -14 26,1.3 6 -20 28,1.6 12 -12 24"
                + "|w 0 30,.3 62,.42 18,.58 -34,.8 -34,1.08 -52,1.2 8,1.4 52,1.6 46,1.95 30|n 0 6,.3 14,.42 30,.58 26,.8 16,1.08 18,1.2 32,1.4 24,1.95 6|c 0 3,.3 9,.42 14,.6 12,.85 7,1.08 10,1.2 14,1.45 10,1.95 3|s .3 8,.44 12,.8 0,1.08 -8,1.2 4,1.95 0"
                + "|R 0 " + FkR0 + ",.86 " + FkR0 + ",.98 4 10 7,1.1 15 10 0,1.6 15 10 0,1.78 2 9 6,1.95 " + FkR0 + "|L 0 " + FkF0 + ",.24 9 -8 0,.32 15 -9 6,.4 21 -9 0,.86 21 -9 0,1.0 0 -9 0,1.1 -8 -9 0,1.7 -8 -9 0,1.8 4 -8 5,1.95 " + FkF0
                + "|e .3 0,.35 1,.5 1,.6 0,1.1 0,1.14 1,1.32 1,1.42 0",
            "h 0 " + FkH0 + ",.14 10 8 24,.28 14 4 13,1.5 14 4 13,1.72 9 8 24,1.95 " + FkH0 + "|b 0 " + FkB0 + ",.14 0 50,.28 0 80,1.5 0 80,1.72 0 40,1.95 0 0|g 0 1,.14 1,.24 0,1.52 0,1.68 1"
                + "|l 0 " + FkL0 + ",.26 4 -12 16,.34 4 -12 16,.5 14 -3 46,.56 17 1 47,.62 17 2 42,.66 6 -12 34,.72 4 -12 16,.78 4 -12 16,.88 14 -3 46,.93 17 1 47,.98 17 2 42,1.02 6 -12 34,1.08 4 -12 16,1.14 4 -12 16,1.24 14 -3 46,1.29 17 1 47,1.34 17 2 42,1.38 4 -14 36,1.5 6 -12 30"
                + "|w 0 30,.28 12,1.5 12,1.95 30|n 0 6,.28 20,.56 6,.67 24,.78 16,.93 6,1.03 24,1.14 16,1.29 6,1.4 26,1.55 10,1.72 -8,1.95 6|c 0 3,.28 13,.56 9,.67 14,.93 9,1.03 14,1.29 9,1.4 15,1.6 8,1.9 3"
                + "|R 0 " + FkR0 + ",.1 -12 9 4,.2 -14 9 0,1.6 -14 9 0,1.85 " + FkR0 + "|L 0 " + FkF0 + ",.14 12 -10 4,.26 13 -11 0,1.6 13 -11 0,1.85 " + FkF0
                + "|E 0 0,.32 0,.34 1,.62 1,.63 0,.76 0,.78 1,.98 1,.99 0,1.12 0,1.14 1,1.34 1,1.35 0",
        };
        static readonly KtClip[] fkClips = new KtClip[FkBody.Length];
        static KtClip FkClip(int i) => fkClips[i] ?? (fkClips[i] = new KtClip(FkBody[i]));

        static readonly Rgba FkInk = new Rgba(0.03f, 0.03f, 0.05f), FkFire = new Rgba(1f, 0.5f, 0.16f), FkSpark = new Rgba(1f, 0.55f, 0.16f), FkSteel = new Rgba(0.3f, 0.34f, 0.4f), FkSteelHi = new Rgba(0.52f, 0.57f, 0.64f),
            FkAmber = new Rgba(1f, 0.72f, 0.3f);

        // --- A player's pose now -----------------------------------------------------------------------------------------------

        /// A shell it has just sent off: where the muzzle was (the arena's px), which way round and up (radians), and the case thrown out after it.
        sealed class FkShot { public float T, Dir, Up, Kick; public Vector3 Muzzle, Case; public V2 Fwd; public bool Cased; public int Seed; }

        sealed class FkState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public int Clip;
            public float T, Into = 0.2f, Clock = -9f, Ffe, Fired = -9f, Heat = 0.1f;  // s into the clip; how long it takes to get into it; Player.FfeT as last seen; its last Skip Shot; the bands' heat
            public bool Backhand;
            public readonly List<FkShot> Shots = new List<FkShot>();
            public V2 Butt; public float ButtT = -9f;                    // where and when the gun was stood on the floor
            public Vector3 Tip; public bool Tipped;                      // the barrel's end in the guard, px from its feet
        }
        readonly Dictionary<int, FkState> fkStates = new Dictionary<int, FkState>();

        /// One stretch of a Skip Shot between two bursts, or a shell going up.
        sealed class FkHop { public int Id; public float T, Dur, Lift, Size; public Vector3 From, To; }
        readonly List<FkHop> fkHops = new List<FkHop>();

        void ClearFlakLooks() { fkStates.Clear(); fkHops.Clear(); }

        bool FkOn(Player p) => WpReady && FkHas(p);

        /// Its body is this file's: also asked while the effects catch up (FkFired), before the 3D pass begins and WpReady is true.
        bool FkHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.FlakCannon && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        static void FkGo(FkState s, int clip, float from, float now, float into)
        {
            System.Array.Copy(s.K.Now, s.K.From, KtN);
            foreach (int k in KtRound)
                s.K.From[k] -= 360f * Mathf.Round(s.K.From[k] / 360f);
            s.Clip = clip; s.T = from; s.Into = into; s.K.At = now; s.K.Stepped = clip > 0;
        }

        FkState FkOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!fkStates.TryGetValue(key, out var s))
                fkStates[key] = s = new FkState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            var b = s.K;
            b.Weapon = p.Weapon.Id;
            if (now - s.Clock > 0.3f || now < s.Clock)  // (out of sight till now)
            {
                s.Shots.Clear(); s.ButtT = s.Fired = -9f; s.Ffe = 0f; s.Heat = 0.1f; b.LegsOn = 0f;
                FkGo(s, 0, 0f, now - 9f, 0.2f);
                FkShown(s, now);
            }
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.1f), ffe = PwLone ? 0f : p.FfeT, was = s.T;
            s.Heat = 0.1f + (s.Heat - 0.1f) * Mathf.Exp(-1.2f * dt);
            if (ffe > 0f)
            {
                float at = Game.FfeUp - ffe;
                s.T += dt;
                if (s.Clip != 2 || ffe > s.Ffe + 0.3f)
                {
                    FkGo(s, 2, at, now, 0.08f);
                    was = at;
                }
                else if (Mathf.Abs(s.T - at) > 0.12f)
                    s.T = at;
                if (was < 0.28f && s.T >= 0.28f)  // down on its butt
                {
                    Vector3 o = TgArena(p, TgPx(b.Now, KtV(b.Now, KtHand) - Vector3.forward * 10f, p.Def.BodyR / 18f * MsHeroU));
                    s.Butt = new V2(o.x, o.y); s.ButtT = now;
                    if (p == game.Me)
                        ClipBlow(0.02f, 3f);  // (ClipFeel.cs)
                }
                FkShown(s, now);
                foreach (float go in Game.FfeShot)
                    if (was < go && s.T >= go)
                        FkUpShot(p, s, now);
            }
            else if (s.Clip == 2)
                FkGo(s, 0, 0f, now, 0.2f);  // (over, or cut short)
            else if (s.Clip == 1)
                FkSwing(p, s, dt, now);
            s.Ffe = ffe;
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, s.Clip > 0 ? 1f : 0f, dt / 0.1f);
            b.Loose = 1f - b.LegsOn;
            s.Shots.RemoveAll(q => now - q.T > 1.7f || q.T > now);
            FkShown(s, now);
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return s;
        }

        /// On through Skip Shot's clip: from one shot into the wind-up of the next while Fire is held, else back to the guard.
        void FkSwing(Player p, FkState s, float dt, float now)
        {
            bool more = SdFiring(p) && !p.Parrying && p.StunT <= 0f;
            float rate = game.FireRate(p), was = s.T;
            s.T += dt * Mathf.Max(0.6f, rate);
            if (was >= FkBack)
            {
                float left = p.Weapon.FireInterval / rate - (now - s.Fired);
                if (more && left < (FkSide - FkWind) / rate)
                    FkGo(s, 1, FkWind, now, 0.12f);  // (round to the side-arm again)
                else if (s.T > FkSkipEnd)
                    FkGo(s, 0, 0f, now, 0.1f);
            }
            else if (!more && (was < FkSide || s.T > FkSideDone) || p.Parrying || p.StunT > 0f)
                FkGo(s, 0, 0f, now, 0.22f);
            else
                s.T = Mathf.Min(s.T, (was < FkSide ? FkSide : FkBack) - 0.02f);  // (waiting to fire)
        }

        static void FkShown(FkState s, float now)
        {
            var clip = FkClip(s.Clip);
            float into = KtSoft((now - s.K.At) / s.Into), calm = Mathf.Sin(now * 2.4f);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
                v[k] = Mathf.Lerp(s.K.From[k], clip.At(k, s.T, 0f), into);
            v[KtHand + 2] += 0.35f * calm * into; v[KtLeft + 2] += 0.35f * calm * into; v[KtCrouch] += 0.35f * calm * into;
            foreach (var q in s.Shots)  // (thrown back by each shot)
            {
                float a = now - q.T, life = 0.13f + 0.05f * q.Kick;
                if (a < 0f || a > life)
                    continue;
                float k = Mathf.Sqrt(q.Kick) * (1f - a / life) * (1f - a / life);
                Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]);
                v[KtHand] -= way.x * 5f * k; v[KtHand + 1] -= way.y * 5f * k; v[KtHand + 2] -= way.z * 5f * k - 1.4f * k;
                v[KtBlade + 1] += 11f * k; v[KtLean] -= 9f * k; v[KtTwist] += 7f * k; v[KtCrouch] += 1.6f * k;
            }
        }

        const float FkMuzzle = 26f * SdK, FkFore = 9.6f * SdK, FkOver = 8.6f * SdK;  // from the grip: to the barrel's end; to the carry handle, ahead and over

        /// The gun's top: it turns over with the barrel (`round`, `up` in degrees).
        static Vector3 FkTop(float round, float up)
        {
            round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up));
        }

        /// A place on the gun in pose `v` (`along` from its grip, `right` of it, `over` it), in the arena.
        static Vector3 FkGunAt(Player p, float[] v, float along, float over = 0f, float right = 0f)
        {
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = FkTop(v[KtBlade], v[KtBlade + 1]);
            return TgArena(p, TgPx(v, KtV(v, KtHand) + way * along + up * over + Vector3.Cross(up, way) * right, p.Def.BodyR / 18f * MsHeroU));
        }

        /// A Skip Shot has just left it: the swing is at that shot, side-arm and backhand in turn. False: this isn't the one drawing it.
        bool FkFired(Player p)
        {
            if (!FkHas(p))
                return false;
            var s = FkOf(p);
            float now = KtClock;
            s.Backhand = now - s.Fired < Game.SkipSwap && !s.Backhand;
            s.Fired = now;
            float at = s.Backhand ? FkBack : FkSide;
            FkGo(s, 1, at, now, 0.045f);
            var v = fkPose;
            for (int k = 0; k < KtN; k++)
                v[k] = FkClip(1).At(k, at, 0f);
            FkSent(p, s, v, 0f, -0.05f, now, true);
            s.Heat = Mathf.Max(s.Heat, s.Backhand ? 1f : 0.6f);
            FkShown(s, now);
            return true;
        }
        readonly float[] fkPose = new float[KtN];

        /// One of Fire for Effect's three goes up.
        void FkUpShot(Player p, FkState s, float now)
        {
            FkSent(p, s, s.K.Now, 0f, 80f * Mathf.Deg2Rad, now, false);
            s.Heat = Mathf.Min(1f, s.Heat + 0.35f);
            var q = s.Shots[s.Shots.Count - 1];
            fkHops.Add(new FkHop { T = now, Dur = FkRise, Size = 1.1f, From = q.Muzzle, To = q.Muzzle + new Vector3(q.Fwd.X * 30f, q.Fwd.Y * 30f, FkSky) });
            if (p == game.Me)
                FlakOut(q.Fwd, false);  // ClipFeel.cs
        }

        static void FkSent(Player p, FkState s, float[] v, float dir, float up, float now, bool cased) =>
            s.Shots.Add(new FkShot { T = now, Dir = p.Aim + dir, Up = up, Kick = 1.1f, Fwd = V2.FromAngle(p.Aim), Cased = cased, Muzzle = FkGunAt(p, v, FkMuzzle, 2.4f * SdK), Seed = p.Id * 31 + (int)(now * 97f) % 9973 });

        /// Juice, a shot first seen: a Skip Shot's next stretch (`first`: the one out of the gun, after FkFired).
        void FkHopSeen(Bullet b, bool first)
        {
            if (!In3D)
                return;
            float flown = Mathf.Max(0f, b.Life0 - b.Life);
            V2 from = b.Pos - b.Vel * flown, to = b.Pos + b.Vel * b.Life;
            Vector3 o = new Vector3(from.X, from.Y, first ? 16f : 5f);
            if (first && game.Players.TryGetValue(b.Owner, out var p) && fkStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) && s.Shots.Count > 0)
                o = s.Shots[s.Shots.Count - 1].Muzzle;
            fkHops.Add(new FkHop { Id = b.Id, T = KtClock - flown, Dur = Mathf.Max(0.02f, b.Life0), Lift = first ? 0f : 20f, Size = 1.05f, From = o, To = new Vector3(to.X, to.Y, 5f) });
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier: the figure in its pose, the gun, the shell in its left hand (PvSoldier3D).
        bool FkSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var s = FkOf(p);
            var v = s.K.Now;
            int role = Mathf.Min((int)p.Role, 2);
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = FkTop(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arm goes)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            float grip = Mathf.Clamp01(v[KtGrip]), fore = FkFore;  // the left hand on the handle, as far out along the gun as its arm goes
            if (body.L.sqrMagnitude > 1f)
                while (fore > 9f && (rh + way * fore + up * FkOver - body.L).magnitude > 27f)
                    fore -= 0.25f;
            Vector3 lh = Vector3.Lerp(KtV(v, KtLeft), rh + way * fore + up * FkOver, grip), free = Vector3.zero;
            float acting = s.Clip == 2 ? 0f : SdGesture(p, false, rh / SdK, lh / SdK, 0f, out free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
            if (acting > 0f)
            {
                if (sdMoveNow != null)
                    SdOwnTurn(v[KtTwist] * Mathf.Deg2Rad, acting);
                lh = Vector3.Lerp(lh, free * SdK, acting); grip *= 1f - acting;
            }
            if (body.L.sqrMagnitude > 1f)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, grip).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            HaGun(body, grip, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            OaPart("FlakCannon", rh, way, up, SdK, 1f);
            Rgba band = new Rgba(1f, 0.62f, 0.23f).Mix(new Rgba(1f, 0.95f, 0.75f), s.Heat * 0.7f).WithAlpha(0.25f + 0.75f * s.Heat);
            OaPart("FlakBand", rh + way * (9.4f * SdK), way, up, SdK, 1f, band); OaPart("FlakBand", rh + way * (16.4f * SdK), way, up, SdK, 1f, band);
            if (s.Clip == 2 && FkClip(2).At(TmCut, s.T, 0f) > 0.5f)
                FkRound(lh + new Vector3(1.5f, 0f, -1f), new Vector3(0.45f, 0f, 0.9f));
            if (!s.Tipped || s.Clip == 0 && KtClock - s.K.At > 0.25f)
            {
                s.Tip = TgPx(v, rh + way * FkMuzzle + up * (2.4f * SdK), u);
                s.Tipped = true;
            }
            V2.Axes(p.Aim, out V2 dir, out _);
            MarkGunTip(p, 1, new Vector3(p.Disp.X + dir.X * s.Tip.x - dir.Y * s.Tip.y, p.Disp.Y + dir.Y * s.Tip.x + dir.X * s.Tip.y, s.Tip.z));  // (the aim line stays put while the gun swings)
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        /// A flak shell in the hand, solid (inside the figure): its body along `way`, an amber band, a pointed nose.
        void FkRound(Vector3 at, Vector3 way)
        {
            way = way.normalized; msGloss = 0.8f;
            MsLimb(at - way * 5f, at + way * 3f, 2.9f, 2.9f, FkSteel, 10); MsLimb(at + way * 3f, at + way * 8f, 2.8f, 0.5f, FkSteelHi, 10);
            MsLimb(at - way * 0.6f, at + way * 1.2f, 3.2f, 3.2f, FkAmber, 10); MsLimb(at - way * 6f, at - way * 4.6f, 3.3f, 3.3f, OaGold, 10);
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        /// KtTrails: everything of the Flak Cannon's in the air and on the floor; `glow`: the additive pass.
        void FkDraw(bool glow)
        {
            float now = KtClock;
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.FlakRound && Game.FfeLeft(z) > 0f)
                    FkComing(z, glow);
            foreach (var p in game.Players.Values)
            {
                if (!FkOn(p))
                    continue;
                var s = FkOf(p);
                if (s.Clip == 1)
                    FkTrail(p, s, now, glow);
                foreach (var q in s.Shots)
                    FkMuzzleBlast(p, s, q, now - q.T, glow);
                if (now - s.ButtT < 0.9f)
                {
                    oaCol = OaGold;
                    EfBegin(s.Butt, 6f);
                    FkThump(s.Butt, 22f, now - s.ButtT, p.Id * 17, glow);
                    EfEnd();
                }
            }
            if (!glow)
                fkHops.RemoveAll(h => now - h.T > h.Dur + 0.5f || now < h.T - 0.1f);
            foreach (var h in fkHops)
                FkShell(h.From, h.To, h.Lift, h.Size, now - h.T, h.Dur, h.Id == 0 || game.Bullets.ContainsKey(h.Id), (int)(h.T * 811f) % 9973, glow);
            foreach (var fx in FxOf(FxKind.FlakBurst))
                FkBoom(fx, glow);
        }

        /// One of Fire for Effect's coming down: the ring closing on the spot, then the shell.
        void FkComing(Zone z, bool glow)
        {
            float left = Game.FfeLeft(z), all = Mathf.Max(0.1f, z.Duration - (z.T - left)), u = Mathf.Clamp01(1f - left / all), on = Mathf.Clamp01(u * 5f);
            if (!glow)
            {
                EfBegin(z.Pos, 2f); EfDown();
                float q = z.Radius * (0.42f - 0.28f * u);
                Circle(z.Pos, z.Radius, FkFire.WithAlpha(0.05f * on), 40); Arc(z.Pos, z.Radius, 1.4f, FkFire.WithAlpha(0.35f * on), 48); Arc(z.Pos, q, 2f, FkAmber.WithAlpha(0.8f * on), 32);
                for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 4f); Line(z.Pos + d * (q * 0.7f), z.Pos + d * (q * 1.4f), 2.2f, FkFire.WithAlpha(0.9f * on)); }
                EfUp(); EfEnd();
            }
            if (left < FkDrop)
            {
                V2 back = V2.FromAngle(z.Aim) * -46f; Vector3 to = new Vector3(z.Pos.X, z.Pos.Y, 5f);
                FkShell(to + new Vector3(back.X, back.Y, FkSky), to, 0f, 1.5f, FkDrop - left, FkDrop, true, z.Id * 37 % 9973, glow);
            }
        }

        readonly List<KtPath> fkPath = new List<KtPath>();

        /// What the barrel leaves in the air on its way round.
        void FkTrail(Player p, FkState s, float now, bool glow)
        {
            const float dt = 1f / 240f, life = 0.15f;
            var clip = FkClip(1); var v = fkPose; float rate = Mathf.Max(0.6f, game.FireRate(p));
            fkPath.Clear();
            for (int i = Mathf.CeilToInt(life / dt); i >= 0; i--)
            {
                float age = i * dt, t = s.T - age * rate, lit = clip.At(KtCut, t, 0f);
                if (t < 0f || lit <= 0.02f && fkPath.Count == 0)
                    continue;
                for (int k = 0; k < KtN; k++)
                    v[k] = clip.At(k, t, 0f);
                Vector3 a = FkGunAt(p, v, 12f), b = FkGunAt(p, v, FkMuzzle);
                if (i > 0 && fkPath.Count > 0 && (b - fkPath[fkPath.Count - 1].Tip).sqrMagnitude < 9f)
                    continue;
                fkPath.Add(new KtPath { In = a, Tip = b, T = now - age, E = lit });
            }
            if (fkPath.Count < 2)
                return;
            EfBegin(new V2(fkPath[0].In.x, fkPath[0].In.y));
            Rgba col = OaGold, deep = new Rgba(0.6f, 0.22f, 0.04f);
            for (int i = 1; i < fkPath.Count; i++)
            {
                KtPath a = fkPath[i - 1], b = fkPath[i];
                float x = a.E * Mathf.Clamp01(1f - (now - a.T) / life), y = b.E * Mathf.Clamp01(1f - (now - b.T) / life);
                if (x + y < 0.01f)
                    continue;
                KtSlice(a, b);
                if (glow)
                {
                    TmStrip(a.In, b.In, b.Tip, a.Tip, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.3f * y), col.WithAlpha(0.3f * x));
                    continue;
                }
                TmStrip(a.In, b.In, b.Tip, a.Tip, deep.WithAlpha(0.04f * x), deep.WithAlpha(0.04f * y), col.WithAlpha(0.6f * y), col.WithAlpha(0.6f * x));
                TmStrip(Vector3.Lerp(a.In, a.Tip, 0.9f), Vector3.Lerp(b.In, b.Tip, 0.9f), b.Tip, a.Tip, OaPale.WithAlpha(0.2f * x), OaPale.WithAlpha(0.2f * y), OaPale.WithAlpha(0.95f * y), OaPale.WithAlpha(0.95f * x));
            }
            EfEnd();
        }

        /// `a` s after a shot: light round the muzzle (no flash drawn), a front of air, sparks and smoke; then its case thrown out of the gun's side.
        void FkMuzzleBlast(Player p, FkState s, FkShot b, float a, bool glow)
        {
            Vector3 at = b.Muzzle; V2 c = new V2(at.x, at.y); int seed = b.Seed;
            float dir = b.Dir, half = 15f * Mathf.Deg2Rad, k = Mathf.Sqrt(b.Kick), ce = Mathf.Cos(b.Up), se = Mathf.Sin(b.Up);
            if (a < 0.9f)
            {
                EfBegin(c, Mathf.Max(6f, at.z));
                if (glow)
                {
                    float u = a / 0.13f;
                    if (u < 1f)
                        EfPuff(c, at.z, 60f * k * (1f - 0.3f * u), new Rgba(1f, 0.72f, 0.36f, 0.55f * (1f - u)));
                    EfEnd();
                    return;
                }
                float w = a / 0.2f;
                if (w < 1f && b.Up < 0.8f)
                    EfWave(c - V2.FromAngle(dir) * 18f, 22f + 74f * k * KnUp(w), 26f * k * (1f - w), new Rgba(1f, 0.88f, 0.66f, 0.55f * (1f - w)), 22, dir - half - 0.18f, 2f * half + 0.36f, 0.2f);
                for (int i = 0; i < 9; i++)  // smoke
                {
                    float v = Mathf.Clamp01((a - 0.02f) / (0.55f + 0.3f * Mathf.Abs(EfNoise(seed + i * 5)))), g = dir + (half * 0.8f + 0.1f) * EfNoise(seed + i * 3), far = (14f + 62f * k * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v);
                    if (v > 0f && v < 1f)
                        EfPuff(c + V2.FromAngle(g) * (far * ce), Mathf.Max(3f, at.z + far * se + 18f * v), 5f + 13f * k * v, new Rgba(0.62f, 0.62f, 0.66f, 0.3f * (1f - v)));
                }
                for (int i = 0; i < 12 && a < 0.32f; i++)  // sparks
                {
                    float g = dir + (half + 0.15f) * EfNoise(seed + i * 17), sp = (300f + 260f * Mathf.Abs(EfNoise(seed + i * 19))) * k, u = a / 0.32f, l = sp * a * (1f - 0.6f * u), z = at.z + l * se + 26f * EfNoise(seed + i * 23) * u - 60f * u * u;
                    if (z < 1f)
                        continue;
                    V2 e = V2.FromAngle(g), q = c + e * (l * ce);
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - e.X * 11f * ce, q.Y - e.Y * 11f * ce, z - 11f * se), 2.2f * (1f - u), 0.3f, new Rgba(1f, 0.9f, 0.6f), FkSpark.WithAlpha(0f));
                }
                EfEnd();
            }
            if (!b.Cased || glow || a < 0.15f)
                return;
            if (b.Case.z == 0f)
                b.Case = FkGunAt(p, s.K.Now, 9f, 2f, 2f);
            FkCase(b.Case, b.Fwd, a - 0.15f, seed);
        }

        /// An empty case: out of the gun's side, over and over, a bounce, and it rolls.
        void FkCase(Vector3 o, V2 fwd, float a, int seed)
        {
            if (a > 1.5f)
                return;
            float vz = 150f + 30f * EfNoise(seed), land = (vz + Mathf.Sqrt(vz * vz + 2f * 620f * o.z)) / 620f, z = o.z + vz * a - 310f * a * a, run = Mathf.Min(a, land) + 0.35f * Mathf.Max(0f, a - land) * Mathf.Clamp01(2f - (a - land));
            if (a > land) { float q = a - land, hop = 0.17f; z = q < hop ? 108f * q * (1f - q / hop) : 0f; }
            V2 side = fwd.Orthogonal(), w = new V2(o.x, o.y) + fwd * ((-18f + 16f * EfNoise(seed + 5)) * run) + side * ((74f + 14f * EfNoise(seed + 9)) * run);
            Vector3 at = new Vector3(w.X, w.Y, Mathf.Max(2.2f, z + 2.2f));
            float g = 17f * Mathf.Min(a, land + 0.12f) + seed, lie = a > land + 0.15f ? 0f : 1f, fade = Mathf.Clamp01((1.5f - a) * 4f);
            Vector3 d = new Vector3(Mathf.Cos(g) * 0.8f, 0.6f * Mathf.Cos(g * 0.7f), Mathf.Sin(g) * lie).normalized;
            EfBegin(w, at.z);
            EfBar(at - d * 5f, at + d * 5f, 5.4f, 5.4f, new Rgba(0.8f, 0.58f, 0.22f, fade), new Rgba(0.95f, 0.75f, 0.35f, fade));
            EfBar(at - d * 6.4f, at - d * 3.4f, 5.8f, 5.8f, OaGold.WithAlpha(fade), OaGold.WithAlpha(fade));
            EfEnd();
        }

        /// A shell on its way, `since` s of `life` in: dark steel with a hot tail, smoke behind it. `here`: still flying.
        void FkShell(Vector3 from, Vector3 to, float lift, float size, float since, float life, bool here, int seed, bool glow)
        {
            float len = (to - from).magnitude, now = Mathf.Clamp01(since / life); int n = Mathf.Clamp((int)(len / 13f), 3, 24);
            if (!glow)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n, a = since - u * life, v = a / 0.42f;
                    if (a < 0f || v >= 1f)
                        continue;
                    Vector3 q = FkAlong(from, to, lift, u);
                    EfPuff(new V2(q.x + 2f * EfNoise(seed + i), q.y), q.z + 7f * v, (3.4f + 6f * v) * size, new Rgba(0.56f, 0.54f, 0.56f, 0.3f * (1f - v)));
                }
            if (!here || since >= life || since < 0f)
                return;
            Vector3 c = FkAlong(from, to, lift, now), d = (FkAlong(from, to, lift, Mathf.Min(1f, now + 0.02f)) - FkAlong(from, to, lift, Mathf.Max(0f, now - 0.02f))).normalized; V2 g = new V2(c.x, c.y);
            EfBegin(g, c.z);
            if (glow)
                EfPuff(g, c.z, 20f * size, FkFire.WithAlpha(0.6f));
            else
            {
                float back = Mathf.Min(62f * size, now * len);
                EfBar(c, c - d * back, 6.5f * size, 0.6f, FkFire.WithAlpha(0.9f), FkFire.WithAlpha(0f)); EfBar(c, c - d * (back * 0.55f), 3.4f * size, 0.4f, new Rgba(1f, 0.93f, 0.72f), FkFire.WithAlpha(0f));
                EfBar(c - d * (6f * size), c + d * (4f * size), 7.6f * size, 7.6f * size, FkSteel, FkSteelHi); EfBar(c + d * (4f * size), c + d * (11f * size), 7.4f * size, 0.8f, FkSteelHi, FkSteelHi);
                EfBar(c - d * (2f * size), c + d * size, 8.4f * size, 8.4f * size, FkAmber, FkAmber);
            }
            EfEnd();
        }

        static Vector3 FkAlong(Vector3 from, Vector3 to, float lift, float u)
        {
            Vector3 q = from + (to - from) * u;
            q.z += lift * 4f * u * (1f - u);
            return q;
        }

        /// FxKind.FlakBurst: a white pop, fire rolling out of it and going black, shrapnel every way, a ring as wide as it hurts; the black puff hangs.
        void FkBoom(Effect fx, bool glow)
        {
            const float life = 0.36f;
            float a = fx.T, r = fx.Radius, hang = fx.Pos2.Y >= Game.FlakEffect ? 1f : 0.7f, z = 10f, u = Mathf.Clamp01(a / life), grow = KnUp(u), fade = 1f - u; V2 c = fx.Pos; int seed = (int)Mathf.Abs(c.X * 7f + c.Y * 13f) % 9973;
            if (a > hang + 0.5f)
                return;
            EfBegin(c, z);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, z, r * (0.5f + 0.4f * grow), FkFire.WithAlpha(0.75f * fade));
                    EfPuff(c, 3f, r * 0.9f, FkFire.WithAlpha(0.35f * fade));
                }
                EfEnd();
                return;
            }
            float cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.6f);
            EfDown(); Circle(c, r * 0.4f * KnUp(a / 0.08f), FkInk.WithAlpha(0.55f * cool), 28); EfUp();
            if (u < 1f)
            {
                EfWave(c, r * grow, 24f * fade + 3f, FkFire.WithAlpha(0.9f * fade));
                EfWave(c, r * grow * 0.95f, 11f * fade + 2f, OaPale.WithAlpha(fade));
            }
            EfEnd();
            const int n = 6;  // (most of what the gun costs a frame: with Multishot and Barrage a dozen bursts are up at once)
            float going = Mathf.Clamp01(1f - (a - 0.35f * hang) / (0.65f * hang));
            for (int i = 0; i < n && going > 0f; i++)  // fire, then the black puff
            {
                float g = i * 2.39996f + seed, h = EfNoise(seed + i * 9), o = r * 0.34f * (0.45f + 0.55f * Mathf.Sqrt((i + 0.5f) / n)) * (0.35f + 0.65f * KnUp(a / 0.22f)), size = r * 0.235f * (0.6f + 0.4f * KnUp(a / 0.2f)) * (1f + 0.22f * h) * (1f + 0.25f * a / hang);
                EfBillow(new Vector3(c.X + Mathf.Cos(g) * o, c.Y + Mathf.Sin(g) * o, Mathf.Max(size * 0.6f, z + r * 0.24f * EfNoise(seed + i * 5) + 9f * a)), size, Mathf.Clamp01(1f - a / (life * (0.7f + 0.5f * Mathf.Abs(h)))), 0.8f * going, KtClock, i * 1.7f + seed, true);
            }
            EfBegin(c, z);
            if (a < 0.1f)
                EfPuff(c, z, r * 0.55f * (1f - a / 0.13f), OaPale.WithAlpha(1f - a / 0.12f));
            for (int i = 0; i < 26 && u < 1f; i++)  // shrapnel
            {
                float g = i * 2.39996f + seed, e = 0.15f + 0.8f * Mathf.Abs(EfNoise(seed + i * 13)), far = r * (0.2f + 0.8f * grow) * (0.8f + 0.25f * EfNoise(seed + i * 7));
                Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), at = new Vector3(c.X, c.Y, z), q = at + d * far, w = at + d * (far - r * 0.34f * fade);
                if (q.z > 1f && w.z > 1f)
                    EfBar(q, w, 3.2f * fade + 0.4f, 0.3f, new Rgba(1f, 0.95f, 0.8f, fade), FkFire.WithAlpha(0f));
            }
            EfEnd();
        }

        /// The gun's butt on the floor: a small wave, a dent and dust.
        void FkThump(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u;
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), OaGold.WithAlpha(0.5f * fade * fade));
                return;
            }
            EfDown(); Circle(at, r * 0.4f * KnUp(a / 0.08f), FkInk.WithAlpha(0.5f * Mathf.Clamp01(1f - (a - 0.4f) / 0.5f)), 24); EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 16f * fade + 3f, OaGold.WithAlpha(0.7f * fade));
                EfWave(at, r * grow * 0.97f, 7f * fade + 2f, OaPale.WithAlpha(0.8f * fade));
            }
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.7f * KnUp(v))), 4f + 10f * v, r * (0.12f + 0.16f * v), new Rgba(0.55f, 0.57f, 0.64f, 0.28f * (1f - v)));
            }
        }
    }
}
