using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// Spares of the Paper Crane chain (Docs/TessenRework.md; the chain itself is in the game: TwinTessenFxLook.cs), for tesmock.sh (ShotTesMock.cs): wave (a paper sea), moon (a moon cut in two).
namespace Arena
{
    public static partial class TesMocks
    {
        public const float WvFrom = 0.24f, WvTo = 0.78f, MoCut = 0.6f, MoX = 112f;
        public static float WvAt(float t) => 74f + 121f * Mathf.Clamp01((t - WvFrom) / (WvTo - WvFrom));

        static TesMove Paper(string id)
        {
            TesMove m;
            switch (id)
            {
                case "wave":  // scooped up from behind with both: a sea of paper breaks over them
                    m = New(id, "Paper Wave", 1.08f, 1.02f, "0 0 0,.12 -8 0,.32 24 0,.7 24 0,1.02 0 0", ".12 -16 18 12 150 -30 0 1.1,.22 8 18 10 40 -30 0 1.2,.32 22 12 44 12 44 0 1.25,.66 21 13 48 16 50 0 1.25,.78 23 10 24 10 -12 0 1.2,1.08 9 12 26 55 0 0 .25", ".12 -18 -4 12 190 -30 0 1.1,.22 10 -14 10 -30 -30 0 1.2,.32 21 -14 44 -14 44 0 1.25,.66 20 -15 48 -18 50 0 1.25,.78 23 -10 24 -10 -12 0 1.2,1.08 9 -12 26 -55 0 0 .25",
                        "c 0 4,.12 15,.22 13,.34 0,.66 0,.78 11,1.08 0|n 0 8,.12 28,.22 32,.34 -12,.66 -14,.78 26,1.08 3|w 0 0,.12 42,.24 -6,.34 0|s 0 0|u .24 0,.34 8,.44 0|R 0 -4 4 0,.12 -10 8 0,.34 -12 7 0,.8 -12 7 0,1.08 0 1.5 0|L 0 5 -4 4,.12 9 -7 0,.34 12 -7 0,.8 12 -7 0,1.08 5 -4 10.5");
                    m.Big = 1.35f; m.Hold = true; m.LitFrom = 0.08f; m.LitTo = 0.36f; m.Reach = 24f; m.Wake = Game.TtWind; Hit(m, WvTo + 0.02f, 12f, 120f, shake: 0.24f, x: 190f, stun: 0.5f); m.Tick = (g, me, o, t, foes) => g.TpSurge(me, o, t, foes); m.Air = (a, o, t, glow) => a.TpWave(o, t, glow); return m;
                case "moon":  // drawn in the air with both, hung there, and cut in two on the way through
                    m = New(id, "Split Moon", 1.5f, 1.42f, "0 0 0,.52 0 0,.6 196 0,.84 196 0,1.16 0 0", ".1 2 12 12 30 -50 0 1,.24 8 26 32 90 10 0 1.15,.38 4 10 54 10 84 0 1.15,.5 -12 20 36 140 10 0 1.1,.6 22 -10 24 -70 -10 0 1.2,.8 20 -14 24 -80 -10 0 1.2,.96 8 20 40 80 40 0 1.1,1.5 9 12 26 55 0 0 .25", "=",
                        "c 0 5,.1 11,.38 -2,.5 13,.6 9,.8 12,.9 4,1.18 11,1.5 0|n 0 14,.1 26,.38 -12,.5 30,.6 32,.8 26,.94 0,1.18 14,1.5 3|p .86 0,1.1 -340,1.16 -360,1.5 -360|w 0 0|s 0 0|u .84 0,1 52,1.16 0|R 0 -4 4 0,.1 -7 7 0,.5 -11 8 0,.6 -18 6 4,.72 -14 9 0,.84 -14 9 0,1 0 4 6,1.18 -9 8 0,1.5 0 1.5 0|L 0 5 -4 4,.1 7 -7 0,.5 9 -8 0,.6 13 -5 8,.72 13 -9 0,.84 13 -9 0,1 4 -4 10,1.18 9 -8 0,1.5 5 -4 10.5");
                    m.Big = 1.4f; m.LitFrom = 0.06f; m.LitTo = 0.72f; m.Reach = 24f; m.Wake = Game.TtPaper; Hit(m, 0.57f, 14f, 205f, line: 46f, shake: 0.1f); Hit(m, MoCut + 0.14f, 30f, 150f, launch: 0.55f, shake: 0.32f, x: MoX, petals: 8); m.Air = (a, o, t, glow) => a.TpMoon(o, t, glow); return m;
            }
            return null;
        }
    }

    public partial class Game
    {
        readonly HashSet<int> tpTook = new HashSet<int>();
        /// The wave carries them along in front of it.
        public void TpSurge(Player p, V2 o, float t, List<Enemy> foes) { if (t < TesMocks.WvFrom) { tpTook.Clear(); return; } if (t > TesMocks.WvTo) return; float x = TesMocks.WvAt(t); foreach (var e in foes) { V2 d = e.Pos - o; if (d.X > x + 14f || d.X < x - 70f || Math.Abs(d.Y) > 104f) continue; if (tpTook.Add(e.Id)) TesHurt(p, e, 14f, new V2(1f, 0f), null); e.Pos = new V2(Math.Max(e.Pos.X, o.X + x + 8f), e.Pos.Y); } }
    }

    public partial class ArenaApp
    {
        public void TpWave(V2 o, float t, bool glow)
        {
            float a = t - TesMocks.WvFrom + 0.04f; if (a < 0f || t > 1.7f) return; float crash = t - TesMocks.WvTo, al = 1f - Mathf.Clamp01((crash - 0.04f) / 0.2f), rise = Game.TtEase(a / 0.22f), x = TesMocks.WvAt(t), fall = Mathf.Clamp01((crash + 0.1f) / 0.16f); const int cols = 22, n = 15;
            if (al > 0.01f)
            {
                EfBegin(o + new V2(x, 0f), 40f); Func<float, float, Vector3> at = (v, s) =>
                {
                    float edge = Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.5f), H = (112f * edge + 9f * Mathf.Sin(v * 9f + 7f * t) * edge) * rise * (1f - 0.72f * fall), cx = x - 26f * v * v + 8f * Mathf.Sin(v * 5f - 6f * t), px, pz, r = 0.27f * H;
                    if (s < 0.58f) { float u = s / 0.58f; px = cx - 70f * (1f - u) * (0.5f + 0.5f * rise) - 4f; pz = H * (0.06f + 0.94f * TessenPoses.Soft(u * 0.95f) * (0.4f + 0.6f * u)); } else { float g = MathX.Pi * 0.5f - (s - 0.58f) / 0.42f * (3.5f + 0.5f * fall); px = cx + r * 1.25f * Mathf.Cos(g); pz = H - r + r * Mathf.Sin(g); } return TtUp(o + new V2(px, 112f * v), Mathf.Max(1f, pz));
                };
                for (int i = 0; i < cols; i++)
                {
                    float v0 = -1f + 2f * i / cols, v1 = -1f + 2f * (i + 1f) / cols; if (glow) { EfBar(at(v0, 0.66f), at(v1, 0.66f), 16f, 16f, Game.TtWind.WithAlpha(0.28f * al), Game.TtWind.WithAlpha(0.28f * al)); continue; }
                    for (int k = 0; k < n; k++) { float s0 = k / (float)n, s1 = (k + 1f) / n; Func<float, Rgba> col = s => (s < 0.5f ? TtSea.Mix(Game.TtWind, 0.02f + 0.55f * s + (i % 3 == 0 ? 0.16f : 0f)) : s < 0.64f ? TtSea.Mix(Game.TtWind, 0.45f).Mix(TtFoam, (s - 0.5f) / 0.14f) : TtFoam).WithAlpha(al * (s < 0.08f ? 0.5f : 0.96f)); TtSheet(at(v0, s0), at(v1, s0), at(v1, s1), at(v0, s1), col(s0), col(s1)); }
                    if (i % 2 == 0) for (int k = 1; k < 10; k++) EfBar(at(v0, k / 15f), at(v0, (k + 1f) / 15f), 2f, 2f, TtFoam.WithAlpha(0.55f * al), TtFoam.WithAlpha(0.55f * al));
                    for (int j = 0; j < 2; j++) { float vt = Mathf.Lerp(v0, v1, j * 0.5f + 0.25f); Vector3 k0 = at(vt, 0.57f + 0.03f * j), k1 = k0 + new Vector3(15f + 7f * EfNoise(i * 3 + j), 7f * EfNoise(i + 9 * j), 12f + 8f * EfNoise(i * 5 + j)) * rise; TtFold(k0 - Vector3.up * 4.5f, k0 + Vector3.up * 4.5f, k1, TtFoam.WithAlpha(al)); float v = Mathf.Lerp(v0, v1, j * 0.5f + 0.2f); Vector3 q = at(v, 1f), h = at(v, 0.86f); Vector3 w = (q - h).normalized; TtFold(q - Vector3.up * 3.5f, q + Vector3.up * 3.5f, q + w * (10f + 5f * EfNoise(i * 2 + j)) + new Vector3(5f, 0f, -3f), TtFoam.WithAlpha(al)); }
                }
                EfEnd();
            }
            if (!glow)
            {
                EfBegin(o + new V2(x, 0f), 60f); for (int i = 0; i < 44; i++) { float v = Mathf.Repeat(t * 2.2f + i * 0.618f, 1f), y = EfNoise(i * 3); TtLeaf(TtUp(o + new V2(x + 6f + 60f * v, 100f * y), (1f - y * y) * 112f * rise * (1f - v * v) * (1f - 0.7f * fall) + 8f), i + 9f * t, 3.5f + 2.5f * Mathf.Abs(EfNoise(i)), (i % 4 == 0 ? Game.TtWind : TtFoam).WithAlpha(al * (1f - v))); } for (int i = 0; i < 22; i++) { float v = Mathf.Repeat(t * 1.7f + i * 0.381f, 1f); TtLeaf(TtUp(o + new V2(x - 60f + 90f * v, 96f * EfNoise(i * 7)), 30f + 84f * v), i + 8f * t, 4.6f, TtPink(i).WithAlpha(al * (1f - v))); } EfEnd();
                if (crash > -0.02f) { V2 c = o + new V2(196f, 0f); TtPuffs(c, crash + 0.02f, 1.3f, 120f); TtBurst(c, crash + 0.02f, 34, 120f, 80f, 0.6f, 11); EfBegin(c, 20f); for (int i = 0; i < 40; i++) { float v = (crash + 0.02f) / (0.45f + 0.1f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + new V2(70f * EfNoise(i * 3) + 50f * v, 104f * EfNoise(i * 5)); TtLeaf(TtUp(q, 8f + 170f * v * (1f - v) * (0.6f + Mathf.Abs(EfNoise(i * 7)))), i + 9f * t, 6f, (i % 3 == 0 ? Game.TtWind : TtFoam).WithAlpha(1f - v)); } EfEnd(); }
            }
            if (crash >= 0f && crash < 0.4f) { float u = crash / 0.4f; V2 c = o + new V2(196f, 0f); EfBegin(c, 8f); EfWave(c, 124f * Game.TtEase(u), (glow ? 44f : 34f) * (1f - u), Game.TtWind.WithAlpha((glow ? 0.35f : 0.75f) * (1f - u))); if (!glow) EfWave(c, 120f * Game.TtEase(u), 12f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd(); }
        }

        public void TpMoon(V2 o, float t, bool glow)
        {
            if (t < 0.08f || t > 1.9f) return; V2 c = o + new V2(TesMocks.MoX, -34f); Vector3 R3 = new Vector3(1f, 0f, 0f), U3 = new Vector3(pvUp.x, pvUp.y, pvUp.z), m = TtUp(c, 66f); const float R = 78f; float cut = t - TesMocks.MoCut, draw = TessenPoses.Soft((t - 0.08f) / 0.32f), fill = TessenPoses.Soft((t - 0.32f) / 0.14f), gone = Mathf.Clamp01((cut - 0.28f) / 0.3f), al = 1f - gone; const float slash = 0.42f; Vector3 L3 = R3 * Mathf.Cos(slash) + U3 * Mathf.Sin(slash), N3 = U3 * Mathf.Cos(slash) - R3 * Mathf.Sin(slash);
            if (al > 0.01f)
            {
                EfBegin(c, 84f); float part = cut > 0f ? Game.TtEase(cut / 0.3f) : 0f; const int n = 30;
                for (int h = -1; h <= 1; h += 2)
                {
                    Vector3 off = N3 * (h * 15f * part) + L3 * (h * 24f * part) + U3 * (-h * 0f - 26f * gone); float turn = h * 0.1f * part + h * 0.25f * gone; Func<float, float, Vector3> at = (r, g) => { float q = g + turn; return m + off + (L3 * Mathf.Cos(q) + N3 * (Mathf.Sin(q))) * (R * r); };
                    for (int i = 0; i < n; i++)
                    {
                        float g0 = h * MathX.Pi * i / n, g1 = h * MathX.Pi * (i + 1f) / n, da = draw * 2f * n, on = h > 0 ? da - i : da - n - i; float f = al * Mathf.Clamp01(on); if (f <= 0f) continue;
                        if (glow) { EfBar(at(1f, g0), at(1f, g1), 15f, 15f, Game.TtGold.WithAlpha(0.26f * f), Game.TtGold.WithAlpha(0.26f * f)); TmStrip(at(1f, g0), at(1f, g1), at(1.35f, g1), at(1.35f, g0), Game.TtPaper.WithAlpha(0.2f * f * fill), Game.TtPaper.WithAlpha(0.2f * f * fill), Game.TtPaper.WithAlpha(0f), Game.TtPaper.WithAlpha(0f)); continue; }
                        if (fill > 0f) { Rgba core = Game.TtPaper.Mix(Rgba.White, 0.6f).WithAlpha(0.8f * fill * al), rim = Game.TtPaper.Mix(Game.TtGold, 0.3f).WithAlpha(0.86f * fill * al); TmStrip(at(0f, 0f), at(0f, 0f), at(0.7f, g1), at(0.7f, g0), core, core, core, core); TmStrip(at(0.7f, g0), at(0.7f, g1), at(1f, g1), at(1f, g0), core, core, rim, rim); }
                        EfBar(at(1f, g0), at(1f, g1), 5f, 5f, Game.TtGold.WithAlpha(f), Game.TtGold.WithAlpha(f));
                    }
                    if (!glow && fill > 0f) { for (int k = 0; k < 4; k++) { float rr = new[] { 0.5f, 0.6f, 0.34f, 0.74f }[k], gg = new[] { 0.9f, 2.2f, 1.6f, 1.5f }[k] * h, s = new[] { 15f, 11f, 9f, 7f }[k]; Vector3 q = at(rr, gg); const int z = 14; for (int i = 0; i < z; i++) { Vector3 e0 = q + (R3 * Mathf.Cos(MathX.Tau * i / z) + U3 * Mathf.Sin(MathX.Tau * i / z)) * s, e1 = q + (R3 * Mathf.Cos(MathX.Tau * (i + 1f) / z) + U3 * Mathf.Sin(MathX.Tau * (i + 1f) / z)) * s; Rgba g = Game.TtPaper.Mix(TtDark, 0.18f).WithAlpha(0.7f * fill * al); TmStrip(q, e0, e1, q, g, g.WithAlpha(0.45f * fill * al), g.WithAlpha(0.45f * fill * al), g); } } if (cut > 0f) EfBar(at(1f, 0f), at(1f, h * MathX.Pi), 3f, 3f, Game.TtSun.WithAlpha(al), Game.TtSun.WithAlpha(al)); }
                }
                EfEnd();
            }
            if (cut > -0.03f && cut < 0.24f) { float f = 1f - Mathf.Clamp01(cut / 0.24f), g = Game.TtEase((cut + 0.03f) / 0.07f); EfBegin(c + new V2(0f, 30f), 60f); Vector3 e = L3 * (150f * g); TtLens(m - e, m + e, (glow ? 34f : 16f) * f, Game.TtSun.Mix(Game.TtPetal, 0.3f).WithAlpha((glow ? 0.5f : 0.9f) * f)); if (!glow) TtLens(m - e, m + e, 7f * f, Rgba.White.WithAlpha(f)); EfEnd(); }
            float hit = cut - 0.14f; V2 x = o + new V2(TesMocks.MoX, 0f); if (hit >= 0f && hit < 0.4f) { float u = hit / 0.4f; EfBegin(x, 8f); EfWave(x, 152f * Game.TtEase(u), (glow ? 54f : 44f) * (1f - u), Game.TtPaper.WithAlpha((glow ? 0.35f : 0.75f) * (1f - u))); if (!glow) EfWave(x, 148f * Game.TtEase(u), 14f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd(); }
            if (!glow) { TtPuffs(x, hit, 1.5f, 124f); TtBurst(x, hit, 46, 150f, 84f, 0.75f, 9); if (gone > 0f) { EfBegin(c, 84f); for (int i = 0; i < 60; i++) { float v = (cut - 0.28f) / 0.6f; if (v >= 1f) break; float r = R * Mathf.Sqrt(Mathf.Abs(EfNoise(i * 3))); Vector3 q = m + (R3 * Mathf.Cos(i * 2.4f) + U3 * Mathf.Sin(i * 2.4f)) * (r * (1f + 0.5f * v)) - Vector3.forward * (70f * v * v); TtLeaf(q, i + 7f * t, 5.5f, (i % 2 == 0 ? Game.TtPaper : TtPink(i)).WithAlpha(1f - v)); } EfEnd(); } }
        }
    }
}
