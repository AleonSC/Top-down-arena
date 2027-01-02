using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Arena
{
    /// The Healer Soldier's Pill Mortar in the 3D view (rules: Core/PillMortar.cs; Docs/HealerSoldierRework.md).
    ///   - PilClip, as long as the pills last: the case slammed down, a pill dropped in and a duck for each, the giant one shaken out, lifted overhead and
    ///     stuffed in with a boot, and him blown over by it. He can walk off at any time: it fires on by itself.
    ///   - DrawPillMortarZone: the case, opened into a mortar that turns to each target and kicks.
    ///   - PilPills: the pills in the air (FxKind.MedPill); PilDraw: muzzle flash and smoke, their trails, the ring where each will land, the landing
    ///     (FxKind.MedPillLand).
    public partial class ArenaApp
    {
        static readonly Dictionary<int, KtClip> pilClips = new Dictionary<int, KtClip>();
        readonly Dictionary<int, float> pilTurn = new Dictionary<int, float>();  // which way each tube points, by its zone
        const float PilStuff = 0.1f;  // s before the giant one is fired that the boot is in

        /// The whole of it with `n` pills.
        static KtClip PilClip(int n)
        {
            n = Mathf.Clamp(n, 1, 20);
            if (pilClips.TryGetValue(n, out var clip))
                return clip;
            StringBuilder h = new StringBuilder("h 0 2 9 52,.06 2 9 52,.18 20 8 10,.26 20 8 12"), l = new StringBuilder("|l 0 2 -9 52,.06 2 -9 52,.18 20 -8 10,.26 20 -8 12"), c = new StringBuilder("|c 0 0,.06 0,.18 11,.3 5"), b = new StringBuilder("|n 0 -14,.06 -14,.18 34,.32 8");
            for (int i = 0; i < n; i++)
            {
                float f = Game.PillMortarFireAt(i, n);
                h.Append("," + MdcKeys("-.2 -3 15 22,-.13 24 4 47,-.08 23 5 46,-.01 6 8 38,.05 6 8 38", 0f, f));
                l.Append("," + MdcKeys("-.2 13 -11 28,-.1 9 -12 30,-.01 6 -8 38,.05 6 -8 38", 0f, f));
                c.Append("," + MdcKeys("-.13 0,-.01 13,.06 12", 0f, f));
                b.Append("," + MdcKeys("-.13 12,-.01 30,.06 28", 0f, f));
            }
            // the giant one: up to its shot at 2.24, then after it
            float from = Game.PillMortarFireAt(n - 1, n), shot = Game.PillMortarFireAt(n, n), k = (shot - from) / 0.84f;
            System.Func<string, string, string> big = (load, fly) => "," + MdcKeys(load, 1.4f, from, k) + "," + MdcKeys(fly, 2.24f, shot);
            h.Append(big("1.58 -8 15 24,1.68 -7 13 30,1.82 3 10 60,1.9 14 8 58,2 22 7 50,2.06 12 14 34,2.15 9 14 34", "2.24 12 13 30,2.36 20 20 40,2.56 -9 16 8,2.86 -9 16 8,3.04 12 12 24,3.24 9 12 21"));
            l.Append(big("1.58 -8 -15 24,1.68 -7 -13 30,1.82 3 -10 60,1.9 14 -8 58,2 22 -7 50,2.06 10 -16 36,2.15 8 -16 36", "2.24 12 -13 30,2.36 20 -20 40,2.56 -9 -16 8,2.86 -9 -16 8,3.04 8 -13 24,3.24 11 -10 23"));
            c.Append(big("1.56 4,1.66 10,1.82 0,2 1,2.08 0,2.15 6", "2.24 4,2.5 0,2.96 6,3.14 2"));
            b.Append(big("1.66 24,1.82 -14,1.98 22,2.08 -6,2.15 20", "2.24 0,2.36 20,2.6 20,2.92 16,3.14 4"));
            string u = "|u 0 0" + big("2.02 0,2.08 10,2.15 5,2.19 2", "2.24 4,2.38 24,2.56 -13,2.86 -13,3.06 0"), p = "|p 0 0" + big("2.02 0,2.1 0", "2.24 0,2.4 -40,2.56 -24,2.86 -20,3.06 0");
            string rf = "|R 0 -7 8 0" + big("1.98 -7 8 0,2.07 12 5 24,2.14 24 3 21", "2.24 20 4 22,2.38 18 9 12,2.56 20 9 4,2.86 20 9 4,3.06 -7 8 0"), lf = "|L 0 7 -8 0" + big("1.98 7 -8 0,2.1 -4 -7 0", "2.24 -4 -7 0,2.38 14 -9 12,2.56 20 -9 4,2.86 20 -9 4,3.06 7 -8 0");
            return pilClips[n] = new KtClip(h + l.ToString() + c + b + u + p + rf + lf);
        }

        static Rgba PilGreen => new Rgba(0.26f, 0.75f, 0.41f);

        /// DzSoldier: the case over his head, a pill for the tube, then the giant one in both hands.
        void PilHeld(MdcState s, float t, Vector3 r, Vector3 l)
        {
            int n = s.Pills;
            Vector3 mid = (r + l) * 0.5f;
            if (t < Game.PillMortarSlam)
            {
                if (BmAb("Gadgets"))
                    BmHang("medkit", new BmBone { O = mid + new Vector3(0f, 0f, -7f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 0f, 1.25f);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                float a = t - Game.PillMortarFireAt(i, n);
                if (a > -0.2f && a < -0.08f)
                    PilPill(r + new Vector3(3f, 0f, 2f), new Vector3(0.3f, 0.2f, 1f), 0.8f, PilGreen);
            }
            float from = Game.PillMortarFireAt(n - 1, n), k = (Game.PillMortarFireAt(n, n) - from) / 0.84f, m = 1.4f + (t - from) / k;  // (in the clip's own time, as PilClip has it)
            if (m > 1.6f && m < 1.97f)
                PilPill(mid + new Vector3(0f, 0f, 9f), Vector3.Lerp(new Vector3(0f, 1f, 0.1f), new Vector3(0.1f, 0f, 1f), KtSoft((m - 1.82f) / 0.14f)), 2.1f * KtSoft((m - 1.58f) / 0.1f), MdcYellow);
        }

        /// A capsule at `c`, half `col` and half white, `way` its length.
        void PilPill(Vector3 c, Vector3 way, float s, Rgba col)
        {
            Vector3 w = way.normalized * s;
            Vector3 x = Vector3.Cross(w, Mathf.Abs(w.y) > 0.9f * s ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(w, x).normalized;
            MsBlob(c - w * 4.6f, x, y, w / s, 5.3f * s, 5.3f * s, 5.3f * s, MdcWhite);
            MsBlob(c + w * 4.6f, x, y, w / s, 5.3f * s, 5.3f * s, 5.3f * s, col);
            MsLimb(c - w * 4.8f, c + w * 0.2f, 5.2f * s, 5.2f * s, MdcWhite, 14);
            MsLimb(c - w * 0.2f, c + w * 4.8f, 5.3f * s, 5.3f * s, col, 14);
            MsLimb(c - w * 0.5f, c + w * 0.5f, 5.55f * s, 5.55f * s, EfShade(col, 0.6f), 12);
        }

        /// WorldEnemies.cs: the case standing there.
        void DrawPillMortarZone(Zone z)
        {
            float age = Game.PillMortarAge(z);
            int n = Game.PillMortarPillsOf(z);
            if (age < Game.PillMortarSlam && game.Players.TryGetValue(z.Owner, out var p) && MdcOn(p))
                return;  // (it's in his hands)
            float kick = 0f;
            for (int i = 0; i <= n; i++)
            {
                float a = age - Game.PillMortarFireAt(i, n);
                if (a >= 0f)
                    kick = Mathf.Max(kick, (i == n ? 1.6f : 1f) * Mathf.Exp(-a * 11f));
            }
            float shot = Game.PillMortarFireAt(n, n), fat = KtSoft((age - shot + 0.24f) / 0.14f) * (1f - KtSoft((age - shot) / 0.06f));
            float gone = KtSoft((0.25f - z.T) / 0.25f), open = KtSoft((age - Game.PillMortarSlam - 0.02f) / 0.18f) * (1f - gone), drop = 60f * (1f - Mathf.Clamp01(age / Game.PillMortarSlam));
            if (!pilTurn.TryGetValue(z.Id, out float turn))
                turn = z.Aim;
            pilTurn[z.Id] = turn += MathX.WrapPi(z.Aim - turn) * (1f - Mathf.Exp(-Time.deltaTime * 30f));
            if (MsThings && MsThingBegin(z.Id, z.Pos, turn, 1.35f * (1f - 0.9f * gone), MdcGreen, 50f, Time.frameCount, 1f, 0f, drop * drop / 60f))
            {
                msGloss = 0.5f;
                PilMortar(open, kick, fat);
                bool stuffed = age > shot - 0.2f && age < shot;  // the giant one's end, sticking out of it
                if (stuffed)
                    PilPill(new Vector3(6f, 0f, 41f - 12f * KtSoft((age - shot + PilStuff + 0.05f) / 0.05f)), new Vector3(0.24f, 0f, 1f), 1.75f, MdcYellow);
                MsThingEnd();
            }
            PvFloor();
        }

        /// The case opened into a mortar: `open` 0-1, `kick` the tube driven down, `fat` swollen by what's stuffed in it.
        void PilMortar(float open, float kick, float fat)
        {
            Vector3 x = Vector3.right, y = Vector3.up, z = Vector3.forward, way = new Vector3(0.24f, 0f, 1f).normalized;
            MsBox(new Vector3(0f, 0f, 3f), x, y, z, new Vector3(9f, 11f, 3f), 1.2f, MdcWhite);
            MsBox(new Vector3(0f, 0f, 3.2f), x, y, z, new Vector3(9.3f, 11.3f, 0.8f), 0.4f, MdcIron);
            PilCross(new Vector3(9.2f, 0f, 3.2f), x, z, 2.4f);
            float g = -0.35f - 1.35f * (1f - open);
            Vector3 lu = new Vector3(Mathf.Sin(g), 0f, Mathf.Cos(g)), ln = new Vector3(Mathf.Cos(g), 0f, -Mathf.Sin(g)), lc = new Vector3(-9f, 0f, 6f) + lu * 8f;  // the lid, thrown back
            MsBox(lc, ln, y, lu, new Vector3(1.3f, 11f, 8f), 0.8f, MdcWhite);
            PilCross(lc + ln * 1.4f, ln, lu, 5f);
            if (open < 0.05f)
                return;
            float len = 27f * open - 5f * kick;
            Vector3 b = new Vector3(-1f, 0f, 5f - 2f * kick), e = b + way * len;
            MsLimb(b, e, 6f + 1.5f * fat, 6.2f + 3.6f * fat, MdcGreen.Mix(MdcIron, 0.62f), 16);
            MsHoop2(e, way, 6.6f + 3.8f * fat, 1.4f, MdcSteel, 18);
            MsHoop2(b + way * (len * 0.5f), way, 6.6f + 2.8f * fat, 1f, MdcYellow, 18);
            MsLimb(e - way * 0.4f, e + way * 0.15f, 5.2f + 3.6f * fat, 5.2f + 3.6f * fat, MdcIron, 16);
            for (int s = -1; s <= 1; s += 2)
                MsLimb(b + way * (len * 0.62f) + new Vector3(3f, s * 3f, 0f), new Vector3(13f, s * 12f, 0.5f), 1.2f, 0.9f, MdcSteel, 7);
        }
        /// A red cross on a face: `n` its way out, `u` its up.
        void PilCross(Vector3 c, Vector3 n, Vector3 u, float s)
        {
            Vector3 r = Vector3.Cross(u, n).normalized;
            MsBox(c, n, r, u, new Vector3(0.5f, s * 0.34f, s), 0.2f, MdcCross);
            MsBox(c, n, r, u, new Vector3(0.5f, s, s * 0.34f), 0.2f, MdcCross);
        }

        // --- The pills ------------------------------------------------------------------------------------------------------------

        static bool PilBig(Effect fx) => fx.Radius > Game.PillMortarPillR + 1f;
        static bool PilRed(Effect fx) => fx.Color.G < 0.5f;

        /// Where a pill is, `t` s into its flight.
        static Vector3 PilAt(Effect fx, float t)
        {
            float u = Mathf.Clamp01(t / fx.Dur);
            V2 from = fx.Pos + (fx.Pos2 - fx.Pos).Normalized() * 5f;
            return Mdc3(V2.Lerp(from, fx.Pos2, u), Mathf.Lerp(46f, 10f, u) + (PilBig(fx) ? 104f : 74f) * 4f * u * (1f - u));
        }

        void PilPills()
        {
            foreach (var fx in FxOf(FxKind.MedPill))
            {
                Vector3 at = PilAt(fx, fx.T);
                bool big = PilBig(fx);
                float s = fx.T * (big ? 9f : 15f);
                if (!MsThings || !MsThingBegin(KwId(), DzV(at), (fx.Pos2 - fx.Pos).Angle, big ? 2.9f : 1.45f, MdcWhite, big ? 30f : 16f, Time.frameCount, 1f, 0f, at.z))
                    continue;
                msGloss = 0.6f; msSeg = Mathf.Max(msSeg, 1f);  // (round, however small)
                PilPill(Vector3.zero, new Vector3(Mathf.Cos(s), 0.3f, Mathf.Sin(s)), 1f, big ? MdcYellow : PilRed(fx) ? MdcCross : PilGreen);
                MsThingEnd();
            }
        }

        void PilDraw(bool glow)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.PillMortar && Game.PillMortarAge(z) >= Game.PillMortarSlam)
                    BpSlam(z.Pos, 54f, Game.PillMortarAge(z) - Game.PillMortarSlam, MdcSeed(z.Pos), MdcGreen, glow);
            foreach (var fx in FxOf(FxKind.MedPill))
            {
                bool big = PilBig(fx);
                float k = big ? 1.9f : 1f;
                int seed = MdcSeed(fx.Pos2);
                Vector3 mouth = Mdc3(fx.Pos + (fx.Pos2 - fx.Pos).Normalized() * 10f, 46f);
                Rgba col = PilRed(fx) ? MdcRed : MdcGreen;
                MdcFlash(mouth, fx.T, 22f * k, new Vector3(0.2f, 0f, 1f), MdcYellow, glow);
                MdcPuff(mouth, fx.T, 20f * k, seed, glow);
                if (glow)
                    continue;
                MdcSparks(mouth, fx.T, 0.4f, (int)(10 * k), 90f * k, 170f, MdcYellow, seed);
                PilMark(fx, col);
                EfAir(40f);
                for (int q = 0; q <= 9; q++)
                {
                    mdcBand.Add(PilAt(fx, Mathf.Max(0f, fx.T - q * 0.022f)));
                    mdcBandCol.Add(col.WithAlpha(0.6f * (1f - q / 9f)));
                }
                if (fx.T > 0.02f)
                    MdcBand(big ? 15f : 7f, 0.5f);
                mdcBand.Clear(); mdcBandCol.Clear();
                EfEnd();
            }
            foreach (var fx in FxOf(FxKind.MedPillLand))
                PilLand(fx, glow);
        }

        /// Where one will land, a ring closing in on it.
        void PilMark(Effect fx, Rgba col)
        {
            float u = Mathf.Clamp01(fx.T / fx.Dur);
            EfBegin(fx.Pos2, 2f);
            EfDown();
            Circle(fx.Pos2, fx.Radius, col.WithAlpha(0.05f + 0.07f * u), 40);
            Arc(fx.Pos2, fx.Radius, 2f, col.WithAlpha(0.7f), 48);
            Arc(fx.Pos2, fx.Radius * (1f - u) + 3f, 2f, col.WithAlpha(0.9f), 40);
            EfUp();
            EfEnd();
        }

        void PilLand(Effect fx, bool glow)
        {
            V2 at = fx.Pos;
            float a = fx.T;
            int seed = MdcSeed(at);
            bool big = PilBig(fx);
            if (big)
            {
                BpSlam(at, fx.Radius, a, seed, MdcGreen, glow);
                MdcFlash(Mdc3(at, 20f), a, 80f, Vector3.up, MdcMint, glow);
                PilCloud(at, a, 96f, seed, glow);
            }
            else
            {
                MdcWave(at, fx.Radius, a, MdcGreen, glow);
                MdcFlash(Mdc3(at, 14f), a, 34f, Vector3.up, MdcYellow, glow);
            }
            if (!glow)
            {
                MdcPaper(Mdc3(at, 6f), a, big ? 130f : 54f, big ? 95f : 46f, big ? 46 : 20, seed, big ? 1f : 0.9f, MdcScraps);
                MdcSparks(Mdc3(at, 6f), a, big ? 0.6f : 0.5f, big ? 30 : 16, big ? 230f : 150f, big ? 170f : 140f, big ? MdcMint : MdcYellow, seed);
            }
            foreach (var p in game.Players.Values)
                if (!p.Downed && p.Disp.CloserThan(at, fx.Radius + 14f))
                {
                    MdcHealed(p.Disp, a, seed + p.Id, glow, big ? 1.5f : 1.3f);
                    if (!glow)
                        MdcSwirl(p.Disp, a, 0.8f, MdcMint, MdcGreen);
                }
        }

        /// A cloud of medicine standing up out of the giant one's burst.
        void PilCloud(V2 at, float a, float r, int seed, bool glow)
        {
            float u = a / 0.9f, f = 1f - u;
            if (f <= 0f)
                return;
            EfBegin(at, 20f);
            for (int i = 0; i < 16; i++)
            {
                float d = r * (0.15f + 0.8f * (i / 16f)) * KnUp(Mathf.Min(1f, u * 2.2f));
                EfPuff(at + V2.FromAngle(i * 2.4f) * d, 10f + (46f * (1f - i / 18f)) * KnUp(u) + 4f * EfNoise(seed + i), (glow ? 30f : 19f) * (0.5f + 0.7f * u), (i % 3 == 0 ? MdcMint : MdcGreen).WithAlpha((glow ? 0.22f : 0.3f) * f));
            }
            EfEnd();
        }

        /// WorldEffects.cs, with Visual effects off: where it lands, and the pill (PilPills draws it in the 3D view).
        void DrawMedPillFx(Effect fx)
        {
            if (!fxOn)
                PilMark(fx, PilRed(fx) ? MdcRed : MdcGreen);
        }
    }
}
