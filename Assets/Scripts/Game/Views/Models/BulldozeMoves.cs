using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Bulldoze in the 3D view (rules: Core/Bulldoze.cs; "Three Downs", Docs/BulldozeRework.md), as its picked clip had it.
    ///   - The moves are KatanaMoves.cs's pose clips (DzBody, one run of them cut in three): the shoulder; the gun swung right round; both boots,
    ///     flying, and a landing. Each goes by the age of its FxKind.BullCharge (DzOf), starts from the pose its gun's own moves had it in
    ///     (DzTake) and hands it back to them (DzGive): sooner if it walks off or shoots. DzSoldier draws it, whatever gun it holds (DzGun).
    ///   - DzDraw, in both passes: the lane with its arrows, dust, the air piled up in front, the gun's wheel of light, the wave where a charge
    ///     ends, the floor the dropkick breaks, a blow on everyone hit (FxKind.BullHit), and over your head the charges you have left.
    ///   - DzFeel: your own landing's hit-stop and shake (a blow's: ClipFeel.cs).
    /// The flat look is TankLooks.cs's.
    public partial class ArenaApp
    {
        /// The whole string of three as it was picked, the turning left out (DzTurn).
        const string DzBody = "h 0 9 12 21,.18 -5 15 22,.5 -6 16 21,.66 -8 16 27,.78 -9 18 32,.86 10 22 32,1.0 14 22 32,1.12 11 14 24,1.3 2 15 21,1.46 -4 18 40,1.7 -4 18 42,1.84 2 16 18,2.1 4 15 20,2.7 9 12 21"
            + "|b 0 -14 -14,.2 30 -36,.5 30 -36,.66 90 4,.78 96 4,.86 80 0,1.04 74 0,1.14 10 -10,1.3 24 -20,1.46 60 30,1.7 60 34,1.84 40 -20,2.7 -14 -14"
            + "|l 0 11 -10 23,.18 9 2 24,.3 15 0 27,.5 15 0 27,.66 10 -10 26,.78 6 -14 28,.9 2 -25 33,1.04 4 -23 31,1.2 12 -8 26,1.3 2 -14 18,1.46 0 -24 38,1.7 0 -24 40,1.84 18 -12 9,2.1 16 -12 14,2.7 11 -10 23"
            + "|n 0 4,.16 2,.28 44,.48 40,.56 14,.74 18,.84 8,1.04 10,1.2 14,1.32 34,1.44 0,1.7 0,1.84 40,2.1 30,2.7 4|c 0 2,.16 10,.28 9,.48 11,.6 7,.74 12,.84 5,1.04 9,1.2 6,1.32 16,1.44 0,1.7 0,1.84 15,2.1 11,2.7 2"
            + "|w 0 0,.16 14,.28 52,.5 46,.66 20,.78 34,.9 -14,1.1 -6,1.3 0,2.7 0|u 0 0,1.34 0,1.5 20,1.66 18,1.8 0|p 0 0,1.34 0,1.48 -74,1.66 -80,1.8 0"
            + "|R 0 -7 7 0,.18 -11 7 0,.28 -14 7 3,.36 10 7 6,.46 13 8 0,.6 -8 8 0,.78 -9 9 0,.88 -4 10 5,1.02 -8 10 0,1.3 -10 8 0,1.36 -11 8 0,1.48 8 5 -8,1.7 9 5 -9,1.82 -10 11 0,2.1 -10 10 0,2.7 -7 7 0"
            + "|L 0 7 -7 0,.18 8 -7 0,.28 13 -7 4,.36 -10 -7 4,.46 -12 -8 0,.6 9 -8 0,.78 10 -9 0,.88 6 -10 0,1.02 9 -10 0,1.3 10 -8 0,1.36 10 -8 5,1.48 10 -4 -8,1.7 11 -4 -9,1.82 11 -11 0,2.1 10 -10 0,2.7 7 -7 0";
        /// Each charge's part of it, how fast it plays (so the boots land as the charge ends), and how long after the charge it may not be cut short, s.
        static readonly float[] DzFrom = { 0.21f, 0.76f, 1.32f }, DzTo = { 0.66f, 1.2f, 2.3f }, DzRate = { 1f, 1f, 1.15f }, DzHold = { 0.08f, 0.1f, 0.22f };
        static readonly KtClip[] dzClips = new KtClip[Game.BullDowns];
        static KtClip DzClip(int step) => dzClips[step - 1] ?? (dzClips[step - 1] = new KtClip(DzBody).Part(DzFrom[step - 1], DzTo[step - 1]));
        static readonly KtClip DzTurn = new KtClip("y 0 -40,.02 -50,.22 290,.34 360");  // the clothesline, right round
        static float DzEnd(int step) => (DzTo[step - 1] - DzFrom[step - 1]) / DzRate[step - 1];

        static readonly Rgba DzInk = new Rgba(0.03f, 0.03f, 0.05f), DzDirt = new Rgba(0.6f, 0.58f, 0.56f);

        sealed class DzState
        {
            public readonly KtBody K = new KtBody { Legs = 9f };
            public Effect Charge;       // the one it's in, or was last
            public bool Over = true;    // its body is its gun's own again
            public float Clock = -9f;
        }
        readonly Dictionary<int, DzState> dzStates = new Dictionary<int, DzState>();
        Effect dzFelt;  // your dropkick whose landing you've felt

        void ClearBulldozeLooks() { dzStates.Clear(); dzFelt = null; }

        static int DzOwner(Effect fx) => Mathf.RoundToInt(fx.Radius) / 10;
        static int DzStep(Effect fx) => Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, Game.BullDowns);

        /// The last charge of `p`'s, or null.
        Effect DzChargeOf(Player p)
        {
            Effect last = null;
            foreach (var fx in FxOf(FxKind.BullCharge))
                if (DzOwner(fx) == p.Id && (last == null || fx.T < last.T))
                    last = fx;
            return last;
        }

        /// The guns the figure swings for it (the others keep the plain ram: SoldierCasts.cs).
        static bool DzGun(WeaponId id) => SdTwo(id) || id == WeaponId.Revolver || id == WeaponId.TwinPistols;

        /// In one of the charges, its whole body this file's.
        bool DzOn(Player p) => WpReady && fxOn && !PwLone && game != null && p != null && p.Kit == Kit.Soldier && p.Weapon != null && DzGun(p.Weapon.Id) && !p.Downed && !IsChicken(p)
            && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p) && !DzOf(p).Over;

        DzState DzOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!dzStates.TryGetValue(key, out var s))
                dzStates[key] = s = new DzState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            s.Clock = now;
            var b = s.K;
            var fx = DzChargeOf(p);
            if (fx != null && fx != s.Charge && fx.T < DzEnd(DzStep(fx)))
            {
                if (s.Over)
                    DzTake(p, b.Now);
                System.Array.Copy(b.Now, b.From, KtN);
                s.Charge = fx; s.Over = false;
            }
            if (s.Over)
                return s;
            int step = DzStep(s.Charge);
            float t = s.Charge.T, end = DzEnd(step), over = t - Game.BullMoves[step - 1].Time;
            var walk = WalkOf(p);
            if (t >= end || over > DzHold[step - 1] && (p.Firing || walk != null && walk.Going > 0.5f))
            {
                DzGive(p, b.Now);
                s.Over = true;
                return s;
            }
            var clip = DzClip(step);
            float at = t * DzRate[step - 1], into = KtSoft(t / 0.06f), back = KtSoft((t - end + 0.14f) / 0.14f), face = MathX.WrapPi((s.Charge.Pos2 - s.Charge.Pos).Angle - p.Aim) * Mathf.Rad2Deg;
            for (int k = 0; k < KtN; k++)
            {
                float to = k == KtYaw ? (step == 2 ? DzTurn.At(k, at, 0f) : 0f) + face * (1f - back) : clip.At(k, at, 0f);
                float from = b.From[k];
                if (k == KtYaw || k == KtPitch || k == KtRoll || k == KtBlade)
                    from -= 360f * Mathf.Round((from - to) / 360f);
                b.Now[k] = Mathf.Lerp(from, to, into);
            }
            b.Weapon = p.Weapon.Id;
            b.Stepped = true; b.Walks = false; b.Loose = 0f;
            b.LegsOn = Mathf.Min(into, 1f - back);
            b.At = now - 1f; b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            b.Path.Clear();
            return s;
        }

        /// The pose its gun's own moves have it in, to set off from.
        void DzTake(Player p, float[] v)
        {
            if (CvCut(p, v))
                return;  // (out of its cover's move: RampartMoves.cs)
            if (MdcCut(p, v))
                return;  // (out of one of the Healer Soldier's: HealerSoldierMoves.cs)
            System.Array.Clear(v, 0, KtN);
            switch (p.Weapon.Id)
            {
                case WeaponId.FlakCannon: System.Array.Copy(FkOf(p).K.Now, v, KtN); return;
                case WeaponId.RiotRepeater: System.Array.Copy(RrOf(p).K.Now, v, KtN); return;
                case WeaponId.DoubleBarrel: System.Array.Copy(DqOf(p).K.Now, v, KtN); return;
            }
            var q = SdBodyOf(p).Now;
            v[KtHand] = q.R.x; v[KtHand + 1] = q.R.y; v[KtHand + 2] = q.R.z;
            v[KtLeft] = q.L.x; v[KtLeft + 1] = q.L.y; v[KtLeft + 2] = q.L.z;
            v[KtBlade] = q.Yaw * Mathf.Rad2Deg; v[KtBlade + 1] = q.Pitch * Mathf.Rad2Deg;
            v[KtTwist] = q.Twist * Mathf.Rad2Deg; v[KtLean] = q.Lean * Mathf.Rad2Deg; v[KtCrouch] = q.Crouch;
        }

        /// ...and back to them, from where it is now.
        void DzGive(Player p, float[] v)
        {
            float now = KtClock;
            switch (p.Weapon.Id)
            {
                case WeaponId.FlakCannon:
                {
                    var f = FkOf(p);
                    System.Array.Copy(v, f.K.Now, KtN);
                    FkGo(f, 0, 0f, now, 0.2f);
                    return;
                }
                case WeaponId.RiotRepeater:
                {
                    var r = RrOf(p);
                    System.Array.Copy(v, r.K.Now, KtN);
                    RrGo(r, 0, 0f, now);
                    return;
                }
                case WeaponId.DoubleBarrel:
                {
                    var d = DqOf(p);
                    System.Array.Copy(v, d.Base, KtN);
                    DqGo(d, 0, now);
                    foreach (int k in KtRound)
                        d.K.From[k] -= 360f * Mathf.Round(d.K.From[k] / 360f);
                    return;
                }
            }
            var b = SdBodyOf(p);
            b.Now = new SdPose
            {
                R = KtV(v, KtHand), L = KtV(v, KtLeft), Yaw = v[KtBlade] * Mathf.Deg2Rad, Pitch = v[KtBlade + 1] * Mathf.Deg2Rad, YawL = v[KtBlade] * Mathf.Deg2Rad,
                Twist = v[KtTwist] * Mathf.Deg2Rad, Lean = v[KtLean] * Mathf.Deg2Rad, Crouch = v[KtCrouch], Palm = -1f,
            };
            b.Clock = now;
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier in a charge, or raising its cover (RampartMoves.cs): the figure in the pose `v`, its gun in the right hand (PvSoldier3D), or on its
        /// back and what `hs` has in its hands (`slung`: nothing of his own, the Deployable Turret's grips).
        bool DzSoldier(Player p, float r, float t, Rgba col, float[] v, MdcState hs = null, bool slung = false)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            int role = Mathf.Min((int)p.Role, 2);
            var id = p.Weapon.Id;
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            mU = unit * MsHeroU;
            heroRodR = hs != null || slung ? new Vector3(0.3f, 0f, 0.95f) : way; heroRodL = id == WeaponId.TwinPistols && !slung ? way : new Vector3(0.3f, 0f, 0.95f); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            sdOn = false; sdMoveNow = null;
            HaGun(body, 0f, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            msGloss = 0.7f; m3Bias = 0f;
            if (hs != null)
                MdcHeld(p, hs, rh, lh);
            if (hs != null || slung)
            {
                rh = MdcSling; lh = MdcSlingL;
            }
            mU = unit * M3Scale;
            sdPose = new SdPose { R = rh, L = lh, Yaw = v[KtBlade] * Mathf.Deg2Rad, Pitch = v[KtBlade + 1] * Mathf.Deg2Rad, YawL = v[KtBlade] * Mathf.Deg2Rad, PitchL = v[KtBlade + 1] * Mathf.Deg2Rad };
            if (hs != null || slung)
            {
                sdPose.Yaw = MdcSlingYaw; sdPose.Pitch = MdcSlingPitch; sdPose.YawL = -MdcSlingYaw; sdPose.PitchL = MdcSlingPitch;
            }
            sdGun = true; sdOpen = sdAway = sdSpinR = sdSpinL = 0f; pmToss = -1;
            float glow = -1f;
            Vector3 glowAt = Vector3.zero;
            Rgba glowCol = MWhite;
            GnSoldier(p, id, rh / SdK, lh / SdK, rh / SdK, lh / SdK, 0f, 0f, t, 0f, 0.1f, -1, 0f, ref glow, ref glowAt, ref glowCol);
            sdGun = false;
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it throws up -----------------------------------------------------------------------------------------------------

        Vector3 dzA, dzB, dzF, dzS;  // the charge being drawn: from, to; its way, and that turned to its right
        float dzTime, dzAng;

        /// Where the charge is, `t` s into it.
        Vector3 DzAt(float t) => Vector3.Lerp(dzA, dzB, Mathf.Clamp01(t / dzTime));
        static V2 DzV(Vector3 q) => new V2(q.x, q.y);
        static Vector3 DzDir(float g) => new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f);

        /// KtTrails: every charge and everyone hit by one; `glow`: the additive pass.
        void DzDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.BullCharge))
            {
                int step = DzStep(fx);
                float t = fx.T, len = fx.Pos.DistanceTo(fx.Pos2);
                dzTime = Game.BullMoves[step - 1].Time;
                dzA = new Vector3(fx.Pos.X, fx.Pos.Y, 0f); dzB = new Vector3(fx.Pos2.X, fx.Pos2.Y, 0f);
                dzAng = (fx.Pos2 - fx.Pos).Angle; dzF = DzDir(dzAng); dzS = new Vector3(-dzF.y, dzF.x, 0f);
                int seed = Mathf.RoundToInt(fx.Pos.X * 7f + fx.Pos.Y) & 1023;
                if (len > 20f)
                {
                    DzLane(t, len, step, glow);
                    if (!glow)
                        DzDust(t);
                    if (step != 2 && t < dzTime + 0.06f)
                        DzBow(DzAt(t) + new Vector3(0f, 0f, step == 3 ? 8f : 0f), step == 3 ? 0.95f : 0.15f, KtSoft(t / 0.06f) * (1f - KtSoft((t - dzTime + 0.04f) / 0.1f)), glow);
                }
                if (step == 2)
                    DzWheel(t, glow);
                float land = t - dzTime;
                V2 end = fx.Pos2;
                if (land < 0f)
                    continue;
                if (step == Game.BullDowns)
                    BpSlam(end, Game.BullLandReach, land, seed, BpGold, glow);
                oaCol = step == 1 ? BpCyan : BpGold;
                EfBegin(end, 6f);
                OaWave(end, step == 1 ? 54f : step == 2 ? 68f : 130f, land, glow);
                EfEnd();
            }
            foreach (var fx in FxOf(FxKind.BullHit))
            {
                int step = Mathf.RoundToInt(fx.Pos2.Y);
                oaCol = step == 1 ? BpCyan : BpGold;
                EfBegin(fx.Pos, 26f);
                OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, 26f), fx.Radius, 0.75f + 0.25f * step, fx.T, Mathf.RoundToInt(fx.Pos.X * 7f + fx.Pos.Y) & 1023, glow);
                EfEnd();
            }
            DzLeft(glow);
        }

        /// Its lane on the floor, arrows running down it: bluer, paler, gold.
        void DzLane(float t, float len, int step, bool glow)
        {
            float on = 1f - Mathf.Clamp01((t - dzTime) / 0.5f);
            if (on <= 0f)
                return;
            Rgba col = BpLamp(0.3f * (step - 1));
            const float w = 26f;
            EfBegin(DzV((dzA + dzB) * 0.5f));
            EfDown();
            if (!glow)
            {
                SetColor(col.WithAlpha(0.1f * on));
                Quad(DzV(dzA + dzS * w), DzV(dzB + dzS * w), DzV(dzB - dzS * w), DzV(dzA - dzS * w));
                for (int i = -1; i <= 1; i += 2)
                    Line(DzV(dzA + dzS * (w * i)), DzV(dzB + dzS * (w * i)), 2f, col.WithAlpha(0.7f * on));
            }
            for (float x = 14f; x < len; x += 24f)
            {
                float lit = Mathf.Clamp01(1f - Mathf.Abs(x / len - t / dzTime) * 2.4f);
                Vector3 q = dzA + dzF * x;
                for (int i = -1; i <= 1; i += 2)
                    Line(DzV(q + dzS * (13f * i) - dzF * 10f), DzV(q), glow ? 7f : 4f, col.Mix(Rgba.White, 0.6f * lit).WithAlpha((glow ? 0.25f * lit : 0.35f + 0.6f * lit) * on));
            }
            EfUp();
            EfEnd();
        }

        /// The dust off its heels.
        void DzDust(float t)
        {
            int i = 0;
            for (float s = 0f; s < Mathf.Min(t, dzTime); s += 0.018f, i++)
            {
                float age = t - s, u = age / (0.55f + 0.2f * EfNoise(i * 3));
                if (u >= 1f)
                    continue;
                Vector3 q = DzAt(s) - dzF * (8f - 20f * u) + dzS * ((i % 2 == 0 ? 1f : -1f) * (16f * (0.8f + 0.35f * EfNoise(i * 5)) + 26f * KnUp(u)));
                EfPuff(DzV(q), 4f + 20f * u * (0.7f + 0.4f * EfNoise(i * 11)), 6f + 15f * u, DzDirt.WithAlpha(0.34f * (1f - u) * Mathf.Clamp01(u * 8f)));
            }
        }

        /// The air piled up in front of it: a shell of light swept back round it, hotter for the boots.
        void DzBow(Vector3 p, float heat, float on, bool glow)
        {
            if (on <= 0.02f)
                return;
            Vector3 o = p + dzF * (30f + 5f * heat) + new Vector3(0f, 0f, 24f);
            Rgba col = BpLamp(heat), hot = OaPale.Mix(col, 0.3f);
            float len = 56f + 44f * heat, r = 31f + 7f * heat, now = KtClock;
            V2 c = DzV(o);
            EfBegin(c, 24f);
            if (glow)
            {
                EfPuff(c, 24f, 26f + 16f * heat, col.WithAlpha((0.26f + 0.16f * heat) * on));
                EfEnd();
                return;
            }
            const int rings = 8, segs = 20;
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= segs; j++)
                {
                    float u = i / (float)rings, a = j * MathX.Tau / segs, wob = 1f + 0.05f * Mathf.Sin(j % segs * 3f + now * 40f) * u;
                    Vector3 q = o - dzF * (len * u * u) + (dzS * Mathf.Cos(a) + new Vector3(0f, 0f, 0.86f) * Mathf.Sin(a)) * (r * Mathf.Sqrt(u) * wob);
                    q.z = Mathf.Max(0.6f, q.z);
                    dzShell[i, j] = q;
                }
            for (int i = 0; i < rings; i++)
            {
                float u0 = i / (float)rings, u1 = (i + 1f) / rings;
                Rgba c0 = hot.Mix(col, u0).WithAlpha(on * 0.55f * (1f - u0) * (1f - u0)), c1 = hot.Mix(col, u1).WithAlpha(on * 0.55f * (1f - u1) * (1f - u1));
                for (int j = 0; j < segs; j++)
                    TmStrip(dzShell[i, j], dzShell[i, j + 1], dzShell[i + 1, j + 1], dzShell[i + 1, j], c0, c0, c1, c1);
            }
            for (int j = 0; j < segs; j += 2)
                for (int i = 1; i < 6; i++)
                {
                    float k = 1f - i / 6f, w = (1.6f + 1.4f * heat) * on;
                    EfBar(dzShell[i, j], dzShell[i + 1, j], w * k, w * (k - 0.16f), hot.WithAlpha(0.8f * k * on), col.WithAlpha(0.7f * (k - 0.16f) * on));
                }
            EfEnd();
        }
        readonly Vector3[,] dzShell = new Vector3[9, 21];

        /// The gun swung right round it at chest height.
        void DzWheel(float t, bool glow)
        {
            float end = dzTime + 0.06f, gone = Mathf.Clamp01((t - end) / 0.16f);
            if (gone >= 1f)
                return;
            float u = Mathf.Clamp01(t / dzTime), g0 = dzAng - 50f * Mathf.Deg2Rad + 1.5f, sweep = MathX.Tau * 0.95f;
            const int n = 30;
            Vector3 o = DzAt(t) + new Vector3(0f, 0f, 30f);
            Rgba c = BpLamp(0.45f);
            EfBegin(DzV(o), 30f);
            for (int i = 0; i < n; i++)
            {
                float a = u - 0.62f * i / n, b = u - 0.62f * (i + 1f) / n;
                if (b < 0f)
                    break;
                float fa = (1f - i / (float)n) * (1f - gone), fb = (1f - (i + 1f) / n) * (1f - gone), k = glow ? 0.3f : 0.75f;
                Vector3 p = DzDir(g0 + sweep * a), q = DzDir(g0 + sweep * b);
                TmStrip(o + p * 22f, o + q * 22f, o + q * 54f, o + p * 54f, c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha(k * fb), c.WithAlpha(k * fa));
                if (!glow)
                    TmStrip(o + p * 50f, o + q * 50f, o + q * 54f, o + p * 54f, OaPale.WithAlpha(0.3f * fa), OaPale.WithAlpha(0.3f * fb), OaPale.WithAlpha(fb), OaPale.WithAlpha(fa));
            }
            EfEnd();
        }

        /// The charges you have left: a light each over your head, one going out a press; they blink as the time to press runs out.
        void DzLeft(bool glow)
        {
            var me = game.Me;
            var fx = me == null || me.Downed ? null : DzChargeOf(me);
            if (fx == null)
                return;
            int step = DzStep(fx);
            float left = Game.BullMoves[step - 1].Time + Game.BullWindow - fx.T, pop = 1f - Mathf.Clamp01(fx.T / 0.18f);
            if (left <= 0f || step == Game.BullDowns && pop <= 0f)
                return;
            float on = Mathf.Clamp01(left / 0.15f) * (left < 0.5f && Mathf.Sin(left * 50f) < 0f ? 0.35f : 1f);
            for (int i = step - 1; i < Game.BullDowns; i++)
            {
                float burst = i == step - 1 ? pop : 0f;
                if (i == step - 1 && burst <= 0f)
                    continue;
                V2 c = me.Disp + new V2(12f * (i - 1), 0f);
                Rgba col = BpLamp(0.3f * i);
                EfBegin(c, 72f);
                if (glow)
                    EfPuff(c, 72f, 8f + 14f * burst, col.WithAlpha(0.5f * on));
                else
                {
                    EfBall(c, 71f, 5f * (1f + burst), DzInk.WithAlpha(0.7f * on * (i == step - 1 ? burst : 1f)), 12);
                    EfBall(c, 72f, 3.6f * (1f + burst), col.Mix(Rgba.White, 0.3f + 0.6f * burst).WithAlpha(on * (i == step - 1 ? burst : 1f)), 10);
                }
                EfEnd();
            }
        }

        // --- How it feels ------------------------------------------------------------------------------------------------------------

        /// You hit somebody (ClipEffect): harder with each charge.
        void DzBlow(int step) => ClipBlow(0.008f + 0.012f * step, 2f + 2f * step);

        /// Juice, each frame: your dropkick landing.
        void DzFeel()
        {
            var fx = game.Me == null ? null : DzChargeOf(game.Me);
            if (fx == null || fx == dzFelt || DzStep(fx) != Game.BullDowns || fx.T < Game.BullMoves[Game.BullDowns - 1].Time)
                return;
            dzFelt = fx;
            if (fx.T < Game.BullMoves[Game.BullDowns - 1].Time + 0.2f)
                ClipBlow(0.08f, 12f);
        }
    }
}
