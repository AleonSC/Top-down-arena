using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Deployable Cover in the 3D view (rules: Core/DeployableCover.cs; "Rampart", Docs/CoverRework.md), as its picked clip had it.
    ///   - The moves are KatanaMoves.cs's pose clips (CvBody, cut in three): off the floor and the left fist down into it; then, for each march, a palm
    ///     shoved at the row. Each goes by the age of its FxKind.CoverRise (CvOf), set off from and handed back to the gun's own moves the way
    ///     Bulldoze's are (DzTake, DzGive; the figure: DzSoldier), and sooner if it shoots or walks off.
    ///   - CvDraw, in both passes: the fist's blow on the floor or the palm's wave, a lit crack running under the floor to each plate, the floor bursting
    ///     where it comes up, a blow on everyone thrown (FxKind.CoverToss), sparks off a plate that's hit, one flying to pieces, and, in front of the
    ///     row your key would march on, an arrow for each march it has left.
    ///   - CvFeel: the hit-stop and shake of your own fist or palm. The plates themselves: DeployableCoverLook.cs.
    public partial class ArenaApp
    {
        const string CvBody = "l 0 11 -10 23,.14 2 -14 52,.2 4 -13 52,.3 20 -7 9,.5 20 -7 9,.74 15 -6 29,1.06 14 -8 28,1.18 -6 -18 30,1.3 24 -10 44,1.5 22 -8 40,1.7 15 -6 30,1.92 12 -8 28,2.02 -6 -18 30,2.14 25 -10 46,2.4 22 -8 40,2.9 11 -10 23"
            + "|h 0 9 12 21,.14 5 15 23,.3 0 17 22,.5 0 17 22,.74 5 14 22,1.18 8 13 22,1.3 0 16 22,1.7 5 14 22,2.02 8 13 22,2.14 0 16 22,2.9 9 12 21"
            + "|b 0 -14 -14,.3 32 -20,.5 32 -20,.74 6 6,1.18 -10 0,1.3 20 -8,1.7 6 6,2.02 -10 0,2.14 20 -8,2.9 -14 -14"
            + "|n 0 4,.14 -16,.3 44,.5 40,.74 12,1.18 4,1.3 20,1.5 16,1.7 11,2.02 2,2.14 22,2.4 16,2.9 4|c 0 2,.14 0,.3 14,.5 14,.74 6,1.18 9,1.3 6,1.7 6,2.02 9,2.14 6,2.9 2"
            + "|w 0 0,.14 -26,.3 32,.5 28,.74 20,1.18 -36,1.3 26,1.7 18,2.02 -38,2.14 28,2.4 22,2.9 0|u 0 0,.17 11,.22 10,.3 0"
            + "|R 0 -7 7 0,.14 -7 7 3,.3 -14 8 0,.62 -14 8 0,.74 -10 8 0,2.9 -7 7 0"
            + "|L 0 7 -7 0,.14 6 -7 4,.3 12 -9 0,1.1 12 -9 0,1.2 11 -9 8,1.3 14 -9 0,1.94 14 -9 0,2.04 12 -9 8,2.14 15 -9 0,2.9 7 -7 0";
        /// Each one's part of it: the fist, the first palm, the second; each lands CvLands s in, just before the middle plate.
        static readonly float[] CvFrom = { 0.17f, 1.17f, 2.01f }, CvTo = { 0.92f, 1.82f, 2.72f };
        const float CvLands = 0.13f, CvHold = 0.24f;  // (and it may be cut short from CvHold on)
        static readonly KtClip[] cvClips = new KtClip[Game.CoverMarches + 1];
        static KtClip CvClip(int march) => cvClips[march] ?? (cvClips[march] = new KtClip(CvBody).Part(CvFrom[march], CvTo[march]));

        sealed class CvState
        {
            public readonly KtBody K = new KtBody { Legs = 9f };
            public Effect Rise;         // the one it's raising, or was last
            public bool Over = true;    // its body is its gun's own again
            public float Clock = -9f;
        }
        readonly Dictionary<int, CvState> cvStates = new Dictionary<int, CvState>();
        readonly List<Effect> cvPalms = new List<Effect>();      // the marches whose palm has landed...
        readonly List<Vector3> cvPalmAt = new List<Vector3>();   // ...and where, and which way
        Effect cvFelt;  // your last one you've felt

        void ClearCoverLooks() { cvStates.Clear(); cvPalms.Clear(); cvPalmAt.Clear(); cvFelt = null; }

        /// The last row `p` set off, or null.
        Effect CvRiseOf(Player p)
        {
            Effect last = null;
            foreach (var fx in FxOf(FxKind.CoverRise))
                if (Game.CoverRiseOwner(fx) == p.Id && (last == null || fx.T < last.T))
                    last = fx;
            return last;
        }
        static int CvMarch(Effect fx) => Mathf.Clamp(Game.CoverRiseMarch(fx), 0, Game.CoverMarches);

        /// In one of the moves, its whole body this file's.
        bool CvOn(Player p) => WpReady && fxOn && !PwLone && game != null && p != null && p.Kit == Kit.Soldier && p.Weapon != null && DzGun(p.Weapon.Id) && !p.Downed && !IsChicken(p)
            && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p) && !CvOf(p).Over;

        /// Bulldoze takes the body over from it: where it was goes into `v`. False: it wasn't in one.
        bool CvCut(Player p, float[] v)
        {
            if (!cvStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) || s.Over)
                return false;
            System.Array.Copy(s.K.Now, v, KtN);
            s.Over = true;
            return true;
        }

        CvState CvOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!cvStates.TryGetValue(key, out var s))
                cvStates[key] = s = new CvState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            s.Clock = now;
            var b = s.K;
            var fx = CvRiseOf(p);
            if (fx != null && fx != s.Rise && fx.T < CvHold)
            {
                if (s.Over)
                    DzTake(p, b.Now);
                System.Array.Copy(b.Now, b.From, KtN);
                s.Rise = fx; s.Over = false;
            }
            if (s.Over)
                return s;
            int march = CvMarch(s.Rise);
            float t = s.Rise.T, end = CvTo[march] - CvFrom[march];
            var walk = WalkOf(p);
            float going = walk != null ? Mathf.Clamp01(walk.Going) : 0f;
            if (t >= end || t > CvHold && (p.Firing || going > 0.5f))
            {
                DzGive(p, b.Now);
                s.Over = true;
                return s;
            }
            var clip = CvClip(march);
            float into = KtSoft(t / 0.05f), back = KtSoft((t - end + 0.2f) / 0.2f), face = MathX.WrapPi((s.Rise.Pos2 - s.Rise.Pos).Angle - p.Aim) * Mathf.Rad2Deg;
            for (int k = 0; k < KtN; k++)
            {
                float to = k == KtYaw ? face * (1f - back) : clip.At(k, t, 0f), from = b.From[k];
                if (k == KtYaw || k == KtPitch || k == KtRoll || k == KtBlade)
                    from -= 360f * Mathf.Round((from - to) / 360f);
                b.Now[k] = Mathf.Lerp(from, to, into);
            }
            b.Weapon = p.Weapon.Id;
            b.Stepped = true; b.Walks = false; b.Loose = 0f;
            b.LegsOn = Mathf.Min(into, 1f - back) * (1f - going);  // (on the move its feet go on walking under it)
            b.At = now - 1f; b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            b.Path.Clear();
            return s;
        }

        // --- What it throws up -----------------------------------------------------------------------------------------------------

        /// KtTrails: every row setting off and what its plates stop; `glow`: the additive pass.
        void CvDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.CoverRise))
            {
                int march = CvMarch(fx), up = Game.CoverRisePlates(fx), seed = CvSeed(fx.Pos) + march * 31;
                float t = fx.T, aim = (fx.Pos2 - fx.Pos).Angle;
                V2 f = V2.FromAngle(aim), from = fx.Pos - f * (march == 0 ? Game.CoverAhead : Game.CoverStep), fist = from + f * 20f + new V2(-f.Y, f.X) * -7f;
                if (march == 0 && t >= CvLands)
                    BpSlam(fist, 62f, t - CvLands, seed, BpGold, glow);
                else if (march > 0)
                    CvPalm(fx, t - CvLands, glow);
                for (int i = 0; i < Game.CoverPlates; i++)
                {
                    if ((up & 1 << i) == 0)
                        continue;
                    V2 at = Game.CoverPlate(fx.Pos, aim, i, out float face);
                    float when = Game.CoverWhen(i), set = Game.CoverWind - 0.05f;
                    CvRunner(march == 0 ? fist : Game.CoverPlate(from, aim, i, out _), at, t - set, when - set + 0.02f, seed + i * 7, glow);
                    CvBurst(at, face, t - when, seed + i * 5, glow);
                }
            }
            foreach (var fx in FxOf(FxKind.CoverToss))
            {
                oaCol = BpGold;
                EfBegin(fx.Pos, 24f);
                OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), fx.Radius, 1.1f, fx.T, CvSeed(fx.Pos), glow);
                EfEnd();
            }
            foreach (var fx in FxOf(FxKind.CoverHit))
                CvRung(fx, glow);
            foreach (var fx in FxOf(FxKind.CoverBreak))
                CvBroken(fx, glow);
            CvLeft(glow);
        }
        static int CvSeed(V2 at) => Mathf.RoundToInt(at.X * 7f + at.Y) & 1023;

        /// A march's palm: a wave off it, left where it landed.
        void CvPalm(Effect fx, float a, bool glow)
        {
            if (a < 0f || a > 0.4f)
                return;
            int k = cvPalms.IndexOf(fx);
            if (k < 0)
            {
                if (!game.Players.TryGetValue(Game.CoverRiseOwner(fx), out var p))
                    return;
                float g = (fx.Pos2 - fx.Pos).Angle;
                V2 at = p.Disp + V2.FromAngle(g) * 26f + V2.FromAngle(g - 1.571f) * 9f;
                k = cvPalms.Count;
                if (k > 12)
                {
                    cvPalms.RemoveAt(0); cvPalmAt.RemoveAt(0);
                    k--;
                }
                cvPalms.Add(fx); cvPalmAt.Add(new Vector3(at.X, at.Y, g));
            }
            Vector3 w = cvPalmAt[k];
            V2 o = new V2(w.x, w.y);
            oaCol = BpGold;
            EfBegin(o, 36f);
            OaHit(new Vector3(o.X, o.Y, 36f), w.z, 0.9f, a, CvSeed(o), glow);
            EfEnd();
            EfBegin(o, 6f);
            OaWave(o, 46f, a, glow);
            EfEnd();
        }

        /// The crack running under the floor from `a` to where a plate comes up, there after `life` s.
        void CvRunner(V2 a, V2 b, float age, float life, int seed, bool glow)
        {
            if (age < 0f || age > life + 0.5f)
                return;
            float u = Mathf.Clamp01(age / life), cool = 1f - Mathf.Clamp01((age - life) / 0.5f);
            V2 c = V2.Lerp(a, b, u), d = (b - a) / 6f, n = new V2(-d.Y, d.X).Normalized(), was = a;
            EfBegin(c, 4f);
            if (glow)
            {
                EfPuff(c, 4f, 13f, BpGold.WithAlpha(0.55f * cool));
                EfEnd();
                return;
            }
            EfDown();
            for (int i = 1; i <= 6 && i / 6f <= u + 0.17f; i++)
            {
                V2 q = a + d * i + n * (i < 6 ? 5f * EfNoise(seed + i) : 0f);
                Line(was, q, 5f, DzInk.WithAlpha(0.85f * cool));
                Line(was, q, 2.2f, BpGold.Mix(OaPale, 0.4f).WithAlpha(cool));
                was = q;
            }
            EfUp();
            EfEnd();
        }

        /// A plate breaks out of the floor: cracks, dust, sparks and slabs, and a flash along its foot.
        void CvBurst(V2 at, float face, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f)
                return;
            EfBegin(at, 6f);
            if (glow)
            {
                EfPuff(at, 8f, 32f, BpGold.WithAlpha(0.65f * (1f - Mathf.Clamp01(a / 0.3f))));
                EfEnd();
                return;
            }
            V2 f = V2.FromAngle(face), s = new V2(-f.Y, f.X);
            float cool = 1f - Mathf.Clamp01((a - 0.5f) / 0.4f);
            EfDown();
            for (int i = 0; i < 6; i++)
                BpCrack(at, i * MathX.Tau / 6f + 0.5f * EfNoise(seed + i), CoverWide * (1f + 0.25f * EfNoise(seed + i * 3)) * KnUp(a / 0.08f), seed + i * 7, a, cool, BpGold);
            EfUp();
            CvDust(at, f, a / 0.55f, 6, seed, 14f);
            CvSparks(at + f * 3f, 4f, face, 1.3f, a, 0.4f, 9, seed, 150f);
            for (int i = 0; i < 6; i++)
            {
                float g = EfNoise(seed + i * 13) * 1.4f, sp = 60f + 40f * EfNoise(seed + i * 17);
                CvSlab(at + f * (4f + Mathf.Cos(g) * sp * a) + s * (CoverWide * EfNoise(seed + i * 19) + Mathf.Sin(g) * sp * a),
                    170f * (0.8f + 0.3f * EfNoise(seed + i * 23)) * a - 340f * a * a, 3f + 1.4f * EfNoise(seed + i * 29), seed + i, a);
            }
            EfEnd();
        }

        void CvSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), BpGold.WithAlpha(0.6f), 1f);
        }

        /// Dust rolling off a plate's foot, `u` of its life gone.
        void CvDust(V2 at, V2 f, float u, int n, int seed, float size)
        {
            if (u < 0f || u >= 1f)
                return;
            V2 s = new V2(-f.Y, f.X);
            float o = KnUp(u);
            for (int i = 0; i < n; i++)
                EfPuff(at + f * ((EfNoise(seed + i * 5) * 22f + 8f) * o) + s * (CoverWide * EfNoise(seed + i * 3) * (1f + 0.35f * o)), 4f + 12f * o, size * (0.5f + 0.8f * o) * (0.8f + 0.3f * EfNoise(seed + i * 7)), DzDirt.WithAlpha(0.34f * (1f - u)));
        }

        void CvSparks(V2 at, float z0, float dir, float wide, float a, float life, int n, int seed, float speed)
        {
            if (a < 0f || a >= life)
                return;
            float u = a / life;
            for (int i = 0; i < n; i++)
            {
                float sp = speed * (0.65f + 0.45f * EfNoise(seed + i * 5)), vz = speed * (0.55f + 0.4f * EfNoise(seed + i * 7)), z = z0 + vz * a - 420f * a * a;
                if (z < 0.6f)
                    continue;
                V2 d = V2.FromAngle(dir + wide * EfNoise(seed + i * 3)), p = at + d * (sp * a), q = p - d * (sp * 0.035f);
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, Mathf.Max(0.5f, z - (vz - 840f * a) * 0.035f)), 2f * (1f - u), 0.3f, OaPale.Mix(BpGold, Mathf.Clamp01(u * 1.6f)), BpGold.WithAlpha(0f));
            }
        }

        /// A shot ringing off a plate: a flash, and sparks back the way it came.
        void CvRung(Effect fx, bool glow)
        {
            float a = fx.T, face = 0f;
            if (a > 0.3f)
                return;
            if (game.Zones.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var z) && z.Kind == ZoneKind.Cover)
                Game.CoverPlate(z.Pos, z.Aim, Mathf.RoundToInt(fx.Pos2.Y), out face);
            EfBegin(fx.Pos, 20f);
            float u = Mathf.Clamp01(a / 0.12f), big = fx.Radius > 12f ? 2.2f : fx.Radius > 6f ? 1.4f : 1f;  // (the biggest: a boss walking into it)
            if (glow)
                EfPuff(fx.Pos, 20f, 13f * big, BpGold.WithAlpha(0.6f * (1f - u)));
            else
            {
                EfPuff(fx.Pos, 20f, 6f * big * (1f - 0.5f * u), OaPale.WithAlpha(0.9f * (1f - u)));
                CvSparks(fx.Pos, 20f, face, 1.1f, a, 0.3f, big > 1f ? 9 : 6, CvSeed(fx.Pos), 120f * big);
            }
            EfEnd();
        }

        /// A plate shot to pieces: a flash, and its steel flung in and up.
        void CvBroken(Effect fx, bool glow)
        {
            float a = fx.T;
            if (a > 0.9f)
                return;
            V2 f = (fx.Pos2 - fx.Pos).Normalized(), s = new V2(-f.Y, f.X), at = fx.Pos;
            int seed = (int)fx.Radius * 17 & 1023;
            EfBegin(at, 16f);
            if (glow)
            {
                EfPuff(at, 16f, 46f, BpGold.WithAlpha(0.7f * (1f - Mathf.Clamp01(a / 0.25f))));
                EfEnd();
                return;
            }
            if (a < 0.14f)
                EfPuff(at, 16f, 22f * (1f - a / 0.28f), OaPale.WithAlpha(0.9f * (1f - a / 0.14f)));
            CvDust(at, -f, a / 0.7f, 8, seed, 17f);
            CvSparks(at, 14f, f.Angle + MathX.Pi, 1.8f, a, 0.5f, 16, seed, 190f);
            for (int i = 0; i < 9; i++)
            {
                float side = EfNoise(seed + i * 19), sp = 60f + 55f * EfNoise(seed + i * 13), z = 10f + 10f * EfNoise(seed + i * 3) + (130f + 60f * EfNoise(seed + i * 23)) * a - 380f * a * a;
                if (z < 0f)
                    continue;
                EfUp(z + 2f);
                EfRock(at - f * (sp * a) + s * (CoverWide * side * (1f + 3f * a)), 4.4f + 1.8f * EfNoise(seed + i * 29), seed + i, CoverSide.Darkened(0.5f), CoverWorn, CoverTop, BpGold.WithAlpha(0.5f * (1f - a / 0.9f)), 1f);
            }
            EfEnd();
        }

        /// In front of the row your key would march on: an arrow for each march it has left, lit in turn.
        void CvLeft(bool glow)
        {
            var me = game.Me;
            if (me == null || me.Downed || me.Kit != Kit.Soldier)
                return;
            var z = game.CoverToMarch(me);
            if (z == null)
                return;
            float on = CoverPh(Game.CoverAge(z) - z.Marched, 0.5f, 0.75f);
            if (on <= 0f)
                return;
            V2 f = V2.FromAngle(z.Aim), s = new V2(-f.Y, f.X);
            EfBegin(z.Pos + f * 30f);
            EfDown();
            for (int i = 0; i < z.BoltsLeft; i++)
            {
                V2 tip = z.Pos + f * (30f + 17f * i);
                float lit = Mathf.Clamp01(1.3f - 2.6f * Mathf.Abs(Mathf.Repeat(KtClock * 1.1f - 0.22f * i, 1f) - 0.3f));
                for (int k = -1; k <= 1; k += 2)
                {
                    V2 q = tip + s * (15f * k) - f * 10f;
                    if (!glow)
                        Line(q, tip, 8f, DzInk.WithAlpha(0.5f * on));
                    Line(q, tip, glow ? 9f : 4.5f, BpGold.Mix(Rgba.White, 0.5f * lit).WithAlpha((glow ? 0.3f * lit : 0.5f + 0.5f * lit) * on));
                }
            }
            EfUp();
            EfEnd();
        }

        // --- How it feels ------------------------------------------------------------------------------------------------------------

        /// Juice, each frame: your fist or your palm landing.
        void CvFeel()
        {
            var fx = game.Me == null ? null : CvRiseOf(game.Me);
            if (fx == null || fx == cvFelt || fx.T < CvLands)
                return;
            cvFelt = fx;
            if (fx.T < CvLands + 0.2f)
                ClipBlow(CvMarch(fx) == 0 ? 0.05f : 0.03f, CvMarch(fx) == 0 ? 8f : 4f);
        }
    }
}
