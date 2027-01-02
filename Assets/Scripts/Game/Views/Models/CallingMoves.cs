using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The reworked Calling weapons with the whole body, in the 3D view (rules: Core/CallingAlts.cs and a file per weapon; what was picked: Docs/CallingWeaponsRework.md).
    ///   - What they share: the body's pose (CwState, KatanaMoves.cs's pose clips: 0 the guard, 1 Fire, 2 the Alt by Player.CallT, 3 and up the weapon's own), the figure with the gun in its hands (CwSoldier), its
    ///     shots out of the barrel (CwFired), and the pieces their effects are made of (Cw*: px in the arena, z up).
    ///   - Each weapon: its clips in CwClipsOf, and its own effects in a file of its own (SiegeMoves.cs: the Siege Cannon; SlugMoves.cs: the Slug Breacher; BeatMoves.cs: the Defib Cannon; LocustMoves.cs: the Nano Sprayer; NailMoves.cs: the Railspike; CircusMoves.cs: the Rocket Pod; the shoulder mounts: MountMoves.cs), called from CwDraw.
    /// The view from above (retired) keeps SoldierCallingsLook.cs.
    public partial class ArenaApp
    {
        static readonly Rgba CwWhite = new Rgba(1f, 0.99f, 0.95f), CwAmber = new Rgba(1f, 0.74f, 0.3f), CwSmoke = new Rgba(0.62f, 0.62f, 0.66f);
        const string CwH0 = "7 9 21", CwL0 = "13 -10 25", CwR0 = "-10 9 0", CwF0 = "10 -8 0";
        const string CwGuard = "h 0 " + CwH0 + "|b 0 0 0|g 0 1|l 0 " + CwL0 + "|w 0 24|n 0 6|c 0 3|R 0 " + CwR0 + "|L 0 " + CwF0;
        const float CwFore = 12.5f * SdK;  // the left hand, along the gun from its grip

        sealed class CwShot { public float T, Kick; public Vector3 Muzzle, Way; public int Seed; }

        sealed class CwState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public int Clip;
            public float T, Into = 0.2f, Clock = -9f, Call, Pace;  // s into the clip; how long it takes to get into it; Player.CallT as last seen; how fast they walk, px/s
            public V2 Home;                                  // where the Alt began
            public Vector3 Tip; public bool Tipped;          // the barrel's end in the guard, px from its feet
            public readonly List<CwShot> Shots = new List<CwShot>();
        }
        readonly Dictionary<int, CwState> cwStates = new Dictionary<int, CwState>();

        void ClearCallingLooks() { cwStates.Clear(); cwMounts.Clear(); slPaths.Clear(); btLines.Clear(); lcBugs.Clear(); lcOn.Clear(); nlNails.Clear(); pdRockets.Clear(); spShots.Clear(); spThrown.Clear(); }

        static readonly Dictionary<WeaponId, KtClip[]> cwClips = new Dictionary<WeaponId, KtClip[]>();

        /// The weapon's clips, or null: it isn't one of these (yet).
        static KtClip[] CwClipsOf(WeaponId id)
        {
            if (cwClips.TryGetValue(id, out var made))
                return made;
            string[] text = id == WeaponId.SiegeCannon ? SgBody : id == WeaponId.SlugBreacher ? SlBody : id == WeaponId.DefibCannon ? BtBody : id == WeaponId.NanoSprayer ? LcBody : id == WeaponId.Railspike ? NlBody : id == WeaponId.RocketPod ? PdBody : null;
            return cwClips[id] = text == null ? null : System.Array.ConvertAll(text, q => new KtClip(q));
        }

        /// The gun's model and how far its barrel reaches (the gun's units).
        static string CwGunOf(WeaponId id, out float reach)
        {
            switch (id)
            {
                case WeaponId.SlugBreacher: reach = 32f; return "SlugBreacher";
                case WeaponId.DefibCannon: reach = 31f; return "DefibCannon";
                case WeaponId.NanoSprayer: reach = 30f; return "NanoSprayer";
                case WeaponId.Railspike: reach = 38f; return "Railspike";
                case WeaponId.RocketPod: reach = 20f; return "RocketPod";
                default: reach = 38f; return "SiegeCannon";
            }
        }

        /// A shot that draws itself here: no streak, halo or ending of the plain shots'.
        static bool CwDraws(byte kind) => kind == Defs.SiegeShell || kind == Defs.SlugRound || kind == Defs.CaughtShot || kind == Defs.DefibBolt || kind == Defs.RailSpikeShot || kind == Defs.PodRocket || kind == Defs.MinigunRound;

        /// Its body is this file's: also asked while the effects catch up (CwFired), before the 3D pass begins and WpReady is true.
        bool CwHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && CwClipsOf(p.Weapon.Id) != null && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        bool CwOn(Player p) => WpReady && CwHas(p);

        /// In one of their Alts that throws it (its own light and smoke behind it, not a dash's).
        bool CwLeaps(Player p) => p.CallT > 0f && CwHas(p);

        static void CwGo(CwState s, int clip, float from, float now, float into)
        {
            System.Array.Copy(s.K.Now, s.K.From, KtN);
            foreach (int k in KtRound)
                s.K.From[k] -= 360f * Mathf.Round(s.K.From[k] / 360f);
            s.Clip = clip; s.T = from; s.Into = into; s.K.At = now; s.K.Stepped = clip > 0 && clip < 3;
        }

        CwState CwOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!cwStates.TryGetValue(key, out var s))
                cwStates[key] = s = new CwState();
            float now = KtClock;
            if (now == s.Clock && s.K.Weapon == p.Weapon.Id)
                return s;
            var b = s.K;
            var clips = CwClipsOf(p.Weapon.Id);
            if (now - s.Clock > 0.3f || now < s.Clock || b.Weapon != p.Weapon.Id)  // (out of sight till now)
            {
                s.Shots.Clear(); s.Call = 0f; s.Tipped = false; b.LegsOn = 0f;
                CwGo(s, 0, 0f, now - 9f, 0.2f);
            }
            b.Weapon = p.Weapon.Id;
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.1f), call = PwLone ? 0f : p.CallT;
            if (call > 0f)
            {
                s.T += dt;
                if (s.Clip != 2 || call < s.Call - 0.3f)
                {
                    s.Home = p.Disp;
                    CwGo(s, 2, call, now, 0.06f);
                }
                else if (Mathf.Abs(s.T - call) > 0.12f)
                    s.T = call;
            }
            else if (s.Clip == 2)
                CwGo(s, 0, 0f, now, 0.2f);  // (over, or cut short)
            else
            {
                s.T += dt;
                bool coming = p.Weapon.Id == WeaponId.SlugBreacher && game.SlugComing(p, SlWatch) && !p.Parrying && p.StunT <= 0f || LcPours(p);
                if (coming && (s.Clip == 0 || s.Clip == 1 && s.T > 0.1f))
                    CwGo(s, 3, 0f, now, 0.05f);  // (the slug is on its way home: the gun up; a sprayer pouring)
                else if (s.Clip > 0 && !(s.Clip == 3 && coming) && (s.Clip == 3 || s.T >= clips[s.Clip].End || p.Parrying || p.StunT > 0f))
                    CwGo(s, 0, 0f, now, 0.14f);
                else if (coming && p.Weapon.Id == WeaponId.NanoSprayer && s.T >= clips[3].End)
                    s.T -= clips[3].End;
            }
            s.Call = call;
            if (dt > 0f)
                s.Pace = Mathf.Lerp(s.Pace, p.Disp.DistanceTo(b.Disp) / dt, Mathf.Clamp01(dt * 12f));
            bool planted = s.Clip == 2 && (p.Weapon.Id != WeaponId.NanoSprayer && p.Weapon.Id != WeaponId.RocketPod || s.Pace < 50f) || s.Clip == 1 && p.Weapon.Id == WeaponId.SiegeCannon && s.Pace < 50f;  // (else they walk through it)
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, planted ? 1f : 0f, dt / 0.1f);
            b.Loose = 1f - b.LegsOn;
            s.Shots.RemoveAll(q => now - q.T > 1.2f || q.T > now);
            CwShown(s, clips[s.Clip], now);
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return s;
        }

        static void CwShown(CwState s, KtClip clip, float now)
        {
            float into = KtSoft((now - s.K.At) / s.Into), calm = Mathf.Sin(now * 2.4f);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
                v[k] = Mathf.Lerp(s.K.From[k], clip.At(k, s.T, 0f), into);
            v[KtHand + 2] += 0.35f * calm * into; v[KtLeft + 2] += 0.35f * calm * into; v[KtCrouch] += 0.35f * calm * into;
            foreach (var q in s.Shots)  // (thrown back by each shot)
            {
                float a = now - q.T;
                if (a < 0f || a > 0.34f)
                    continue;
                float k = a < 0.03f ? a / 0.03f : 1f - (a - 0.03f) / 0.31f;
                k *= k * q.Kick;
                Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]);
                v[KtHand] -= way.x * 6f * k; v[KtHand + 1] -= way.y * 6f * k; v[KtHand + 2] += 1.5f * k;
                v[KtBlade + 1] += 11f * k; v[KtLean] -= 8f * k; v[KtCrouch] += 2.5f * k; v[KtTwist] += 5f * k;
            }
        }

        readonly float[] cwPose = new float[KtN];

        /// A place on the gun in pose `v` (`along` from its grip, the gun's units), in the arena.
        static Vector3 CwGunAt(Player p, float[] v, float along) =>
            TgArena(p, TgPx(v, KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * (along * SdK), p.Def.BodyR / 18f * MsHeroU));

        /// One of its shots is first seen: the swing is at that shot (Juice.cs). False: this isn't the one drawing it.
        bool CwFired(Player p, Bullet b)
        {
            if (!CwHas(p) || !LeavesGun(p.Weapon.Id, b.Kind))
                return false;
            if (p.Weapon.Id == WeaponId.Railspike && p.CallT > 0f)
                return true;  // (the Magnet's fan)
            if (b.Full && b.Kind == Defs.SlugRound)
                return true;  // (off the stock, not out of the barrel: SlSwung)
            var s = CwOf(p);
            float now = KtClock;
            CwGunOf(p.Weapon.Id, out float reach);
            CwGo(s, 1, 0f, now, 0.05f);
            var v = cwPose; var clip = CwClipsOf(p.Weapon.Id)[1];
            for (int k = 0; k < KtN; k++)
                v[k] = clip.At(k, 0f, 0f);
            V2 way = b.Vel.Normalized();
            if (s.Shots.Count > 0 && s.Shots[s.Shots.Count - 1].T == now)
                return true;  // (a salvo: one blast)
            s.Shots.Add(new CwShot { T = now, Kick = p.Weapon.Id == WeaponId.SiegeCannon ? 1.6f : p.Weapon.Id == WeaponId.DefibCannon || p.Weapon.Id == WeaponId.Railspike ? b.Full ? 1.3f : 0.6f : p.Weapon.Id == WeaponId.RocketPod ? 0.9f : 1.3f, Muzzle = CwGunAt(p, v, reach), Way = new Vector3(way.X, way.Y, 0f), Seed = b.Id * 31 % 9973 });
            CwShown(s, clip, now);
            if (p == game.Me)
            {
                float heavy = p.Weapon.Id == WeaponId.SiegeCannon ? 1.5f : p.Weapon.Id == WeaponId.DefibCannon || p.Weapon.Id == WeaponId.Railspike ? b.Full ? 1.1f : 0.5f : p.Weapon.Id == WeaponId.RocketPod ? 0.8f : 1.1f;
                Recoil(way, FlakPushPx * heavy, FlakPushTime, true);
                ClipHold(0.02f * heavy);
            }
            return true;
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier: the figure in its pose, the gun in its hands (PvSoldier3D).
        bool CwSoldier(Player p, float r, float t, Rgba col)
        {
            var s = CwOf(p);
            var v = s.K.Now;
            bool alt = s.Clip == 2, ball = alt && p.Weapon.Id == WeaponId.SiegeCannon, pads = alt && p.Weapon.Id == WeaponId.DefibCannon && BtBare(s.T), bare = ball && SgBare(s.T) || pads;
            if (ball && SgInside(s.T))
                return true;  // (in the barrel)
            V2.Axes(p.Aim, out V2 dir, out _);
            EngFrame(p.Disp + dir * (ball ? SgStepIn(s.T) : 0f), p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = FkTop(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arm goes)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            float grip = bare ? 0f : Mathf.Clamp01(v[KtGrip]);
            Vector3 lh = Vector3.Lerp(KtV(v, KtLeft), rh + way * CwFore + up * 0.5f, grip), free = Vector3.zero;
            float acting = alt ? 0f : SdGesture(p, false, rh / SdK, lh / SdK, 0f, out free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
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
            MsHero(p, Mathf.Min((int)p.Role, 2), rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            string gun = CwGunOf(p.Weapon.Id, out float reach);
            if (!bare)
                OaPart(gun, rh, way, up, SdK, 1f);
            if (pads)
                BtPaddles(rh, lh, body.R, body.L, s.T);  // (BeatMoves.cs)
            else if (p.Weapon.Id == WeaponId.DefibCannon)
            {
                float lit = Mathf.Clamp01((float)p.CallingN / Mathf.Max(1, Game.DefibEveryOf(p) - 1));
                for (int i = 0; i < 3; i++)  // (its coils fill as it charges)
                {
                    float on = Mathf.Clamp01(lit * 3f - i);
                    OaPart("DefibCoil", rh + way * ((8f + 5f * i) * SdK), way, up, SdK, 1f, new Rgba(0f, 0f, 0f).Mix(on >= 1f && lit >= 0.99f ? CwWhite.Mix(DefibCyan, 0.5f + 0.5f * Mathf.Sin(t * 40f)) : DefibCyan, 0.35f + 0.65f * on));
                }
            }
            else if (p.Weapon.Id == WeaponId.Railspike && (p.CallT <= 0f || p.CallT > Game.NailFan))  // (the next one between its rails, sliding on as it charges)
                OaPart("RailspikeSpike", rh + way * ((16f + 9f * (p.Id == game.MyId ? game.LiveDraw(p) : 0f)) * SdK), way, up, SdK, 1f);
            if (!s.Tipped || s.Clip == 0 && KtClock - s.K.At > 0.25f)
            {
                s.Tip = TgPx(v, rh + way * (reach * SdK), u);
                s.Tipped = true;
            }
            MarkGunTip(p, 1, new Vector3(p.Disp.X + dir.X * s.Tip.x - dir.Y * s.Tip.y, p.Disp.Y + dir.Y * s.Tip.x + dir.X * s.Tip.y, s.Tip.z));  // (the aim line stays put while the gun swings)
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- The effects -----------------------------------------------------------------------------------------------------------

        /// KtTrails: everything of theirs in the air and on the floor; `glow`: the additive pass.
        void CwDraw(bool glow)
        {
            float now = KtClock;
            foreach (var p in game.Players.Values)
            {
                if (WpReady && MtFigure(p))
                {
                    if (Game.CallingNow(p) == CallingId.LifelineTether)
                        WrDraw(p, now, glow);
                    else if (Game.CallingNow(p) == CallingId.FlakMount)
                        MtDraw(p, now, glow);
                }
                if (!CwOn(p))
                    continue;
                var s = CwOf(p);
                foreach (var q in s.Shots)
                    CwBlast(q.Muzzle, q.Way, q.Kick, p.Weapon.Id == WeaponId.DefibCannon ? BtCyan : p.Weapon.Id == WeaponId.Railspike ? NlBlue : CwAmber, now - q.T, q.Seed, glow);
                if (p.Weapon.Id == WeaponId.SiegeCannon)
                    SgDraw(p, s, now, glow);
                else if (p.Weapon.Id == WeaponId.SlugBreacher && s.Clip == 4)
                    CwArc(p, s, 0.005f, 0.3f, 6f, 34f, CwAmber, glow);
                else if (p.Weapon.Id == WeaponId.DefibCannon && s.Clip == 2)
                    BtAlt(p, s, glow);
            }
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.SiegeShell)
                    SgShell(b, glow);
            SlDraw(now, glow);
            BtDraw(now, glow);
            LcDraw(now, glow);
            NlDraw(now, glow);
            PdDraw(now, glow);
            SpDraw(now, glow);
            foreach (var fx in FxOf(FxKind.Calling))
                CwMoment(fx, glow);
        }

        /// One of FxKind.Calling's (Game.Call* codes).
        void CwMoment(Effect fx, bool glow)
        {
            switch (Mathf.RoundToInt(fx.Pos2.Y))
            {
                case Game.CallBat: case Game.CallBlastOff: case Game.CallBallLand: case Game.CallShell: SgMoment(fx, glow); break;
                case Game.CallMittCatch: case Game.CallMittWind: case Game.CallMittThrow: case Game.CallMittHit: MtMoment(fx, glow); break;
                case Game.CallBeatHeal: case Game.CallClear: BtMoment(fx, glow); break;
                case Game.CallStatue: case Game.CallShatter: LcMoment(fx, glow); break;
                case Game.CallWire: case Game.CallRope: WrMoment(fx, glow); break;
                case Game.CallNail: case Game.CallNailRip: case Game.CallNailFan: NlMoment(fx, glow); break;
                case Game.CallMark: case Game.CallCircusHit: PdMoment(fx, glow); break;
                case Game.CallTail: case Game.CallTailIn: case Game.CallTailOut: case Game.CallTailLand: SpMoment(fx, glow); break;
                default: SlMoment(fx, glow); break;
            }
        }

        /// Juice, a new FxKind.Calling: how it feels, and what it sets going.
        void CwFeel(Effect fx, Player me)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            bool mine = me != null && Mathf.RoundToInt(fx.Pos2.X) == me.Id;
            if (what <= Game.CallShell)
                SgFeel(fx, mine);
            else if (what <= Game.CallBoots)
                SlFeel(fx, mine);
            else if (what <= Game.CallMittHit)
                MtFeel(fx, mine);
            else if (what <= Game.CallClear)
                BtFeel(fx, mine);
            else if (what <= Game.CallShatter)
                LcFeel(fx, mine);
            else if (what >= Game.CallNail && what <= Game.CallNailFan)
                NlFeel(fx, mine);
            else if (what == Game.CallMark || what == Game.CallCircusHit)
                PdFeel(fx, mine);
            else if (what >= Game.CallTail && what <= Game.CallTailLand)
                SpFeel(fx, mine);
        }

        /// The arc the gun leaves through the air in the clip it's in, between `from` and `to` s of it: what's `root` to `tip` along the gun.
        void CwArc(Player p, CwState s, float from, float to, float root, float tip, Rgba col, bool glow)
        {
            var clip = CwClipsOf(p.Weapon.Id)[s.Clip];
            Vector3 in0 = Vector3.zero, tip0 = Vector3.zero;
            bool was = false;
            for (int i = 0; i < 15; i++)
            {
                float t = s.T - i * 0.011f;
                if (t < from)
                    break;
                if (t > to)
                    continue;
                var v = cwPose;
                for (int k = 0; k < KtN; k++)
                    v[k] = clip.At(k, t, 0f);
                Vector3 a = CwGunAt(p, v, root), b = CwGunAt(p, v, tip);
                if (was)
                    CwSlice(in0, tip0, a, b, col, 1f - i / 15f, glow);
                in0 = a; tip0 = b; was = true;
            }
        }

        // --- What they are made of: px in the arena, z up --------------------------------------------------------------------------

        static Vector3 Cw3(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static V2 Cw2(Vector3 p) => new V2(p.x, p.y);
        static float CwRnd(int seed) => 0.5f + 0.5f * EfNoise(seed);  // 0-1

        void CwLight(Vector3 at, float r, Rgba col, float a, bool glow)
        {
            if (!glow || a <= 0.01f)
                return;
            EfBegin(Cw2(at), at.z);
            EfPuff(Cw2(at), at.z, r, col.WithAlpha(Mathf.Clamp01(a)));
            EfEnd();
        }

        void CwPuff(Vector3 at, float r, Rgba col)
        {
            EfBegin(Cw2(at), at.z);
            EfPuff(Cw2(at), Mathf.Max(1f, at.z), r, col);
            EfEnd();
        }

        /// Sparks thrown from a point, `age` s after.
        void CwSparks(Vector3 at, float dir, float wide, int n, float speed, float age, float life, Rgba col, int seed, float up = 90f)
        {
            if (age < 0f || age > life)
                return;
            float u = age / life;
            EfBegin(Cw2(at), at.z);
            for (int i = 0; i < n; i++)
            {
                float sp = speed * (0.35f + 0.65f * CwRnd(seed + i * 3)), vz = up * (0.3f + 0.9f * CwRnd(seed + i * 5)), z = at.z + vz * age - 260f * age * age;
                if (z < 1f)
                    continue;
                V2 d = V2.FromAngle(dir + wide * EfNoise(seed + i * 7));
                float far = sp * age * (1f - 0.45f * u), back = sp * 0.03f;
                Vector3 p = new Vector3(at.x + d.X * far, at.y + d.Y * far, z);
                EfBar(p, p - new Vector3(d.X * back, d.Y * back, (vz - 520f * age) * 0.03f), 2.5f * (1f - u), 0.3f, CwWhite.Mix(col, u), col.WithAlpha(0f));
            }
            EfEnd();
        }

        /// The gun goes off, `a` s ago: light round the muzzle (no flash drawn), a front of air, smoke and sparks.
        void CwBlast(Vector3 at, Vector3 way, float power, Rgba col, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f)
                return;
            float k = Mathf.Sqrt(power), dir = Mathf.Atan2(way.y, way.x), flat = new Vector2(way.x, way.y).magnitude;
            V2 c = Cw2(at);
            EfBegin(c, Mathf.Max(6f, at.z));
            if (glow)
            {
                float u = a / 0.14f;
                if (u < 1f)
                    EfPuff(c, at.z, 58f * k * (1f - 0.3f * u), col.WithAlpha(0.6f * (1f - u)));
                EfEnd();
                return;
            }
            float q = a / 0.2f;
            if (q < 1f && flat > 0.6f)
                EfWave(c - V2.FromAngle(dir) * 18f, 22f + 70f * k * KnUp(q), 24f * k * (1f - q), CwWhite.Mix(col, 0.4f).WithAlpha(0.55f * (1f - q)), 22, dir - 0.44f, 0.88f, 0.2f);
            for (int i = 0; i < 9; i++)
            {
                float v = Mathf.Clamp01((a - 0.02f) / (0.5f + 0.3f * CwRnd(seed + i * 5))), g = dir + 0.3f * EfNoise(seed + i * 3), far = (12f + 56f * k * CwRnd(seed + i * 7)) * KnUp(v);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (far * flat), Mathf.Max(3f, at.z + far * way.z + 16f * v), 5f + 11f * k * v, CwSmoke.Mix(col, 0.25f * (1f - v)).WithAlpha(0.3f * (1f - v)));
            }
            EfEnd();
            CwSparks(at, dir, 0.4f, 12, 420f * k, a, 0.3f, col, seed, 60f);
        }

        /// Something flying: where it is `t` s in (0 to `end`), `now` s in.
        delegate Vector3 CwFly(float t);

        /// The smoke it leaves hanging.
        void CwTrail(CwFly at, float now, float end, float life, float size, Rgba col, float alpha)
        {
            const float step = 1f / 60f;
            for (int k = Mathf.CeilToInt(Mathf.Max(0f, now - life) / step); k * step <= Mathf.Min(now, end); k++)
            {
                float a = (now - k * step) / life;
                if (a < 0f || a >= 1f)
                    continue;
                Vector3 q = at(k * step) + new Vector3(1.6f * EfNoise(k * 3), 1.6f * EfNoise(k * 5), 8f * a);
                CwPuff(q, size * (0.5f + 1.1f * a), col.WithAlpha(alpha * (1f - a)));
            }
        }

        /// The streak of light close behind it, `back` s long.
        void CwStreak(CwFly at, float now, float end, float back, float w, Rgba col, bool glow, int n = 9)
        {
            float e = Mathf.Min(now, end), left = back - (now - e);
            if (now < 0f || left <= 0f)
                return;
            if (glow)
            {
                for (int i = 0; i < 5; i++)  // (soft all round: nothing with an edge)
                    if (e - left * i * 0.16f >= 0f)
                        CwLight(at(e - left * i * 0.16f), w * (1.5f - 0.2f * i), col, 0.26f - 0.045f * i, true);
                return;
            }
            Vector3 was = at(e);
            for (int i = 1; i <= n; i++)
            {
                float s = e - left * i / n, k0 = 1f - (i - 1f) / n, k1 = 1f - (float)i / n;
                if (s < 0f)
                    break;
                Vector3 q = at(s);
                EfStick(was, q, w * k0, w * k1, col.WithAlpha(0.85f * k0), col.WithAlpha(0.85f * k1));
                EfStick(was, q, w * 0.45f * k0, w * 0.45f * k1, CwWhite.WithAlpha(k0 * k0), CwWhite.WithAlpha(k1 * k1));
                was = q;
            }
        }

        /// A ring of air thrown out round a blow, facing you, `age` s after.
        void CwRipple(Vector3 at, float age, float r, Rgba col, bool glow)
        {
            float u = age / 0.3f;
            if (u < 0f || u >= 1f)
                return;
            CwLight(at, r * 0.6f, col, 0.4f * (1f - u), glow);
            if (glow)
                return;
            float q = r * KnUp(u), w = 1f - u;
            Vector3 was = at + new Vector3(q, 0f, 0f);
            EfBegin(Cw2(at), at.z);
            for (int i = 1; i <= 26; i++)
            {
                float a = i * MathX.Tau / 26f;
                Vector3 n = at + new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a)) * q;
                if (n.z > 0.5f && was.z > 0.5f)
                {
                    EfStick(was, n, 6f * w, 6f * w, col.WithAlpha(0.8f * w), col.WithAlpha(0.8f * w));
                    EfStick(was, n, 2.4f * w, 2.4f * w, CwWhite.WithAlpha(w), CwWhite.WithAlpha(w));
                }
                was = n;
            }
            EfEnd();
        }

        /// A slice of the air a swing passes through: from its root to its tip, now and a moment ago.
        void CwSlice(Vector3 in0, Vector3 tip0, Vector3 in1, Vector3 tip1, Rgba col, float k, bool glow)
        {
            EfBegin(Cw2(tip0), tip0.z);
            if (glow)
                TmStrip(in0, in1, tip1, tip0, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.3f * k), col.WithAlpha(0.3f * k));
            else
            {
                TmStrip(in0, in1, tip1, tip0, col.WithAlpha(0.03f * k), col.WithAlpha(0.03f * k), col.WithAlpha(0.6f * k), col.WithAlpha(0.6f * k));
                TmStrip(Vector3.Lerp(in0, tip0, 0.88f), Vector3.Lerp(in1, tip1, 0.88f), tip1, tip0, CwWhite.WithAlpha(0.2f * k), CwWhite.WithAlpha(0.2f * k), CwWhite.WithAlpha(0.9f * k), CwWhite.WithAlpha(0.9f * k));
            }
            EfEnd();
        }

        /// A part of the Soldier's guns on its own, pointing `way`.
        void CwLoose(string part, Vector3 at, Vector3 way, float size)
        {
            float flat = Mathf.Max(0.02f, new Vector2(way.x, way.y).magnitude);
            wpHot = default(Rgba); wpTint = Rgba.White;
            WpLoose(part, Cw2(at), Mathf.Atan2(way.y, way.x), at.z, 1f, size * M3Scale, 0f, way.z / flat);
        }
    }
}
