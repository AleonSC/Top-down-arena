using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Paper Crane: a whole new Fire chain for the Twin Tessen (a mockup: Docs/TessenRework.md; tesmock.sh, ShotTesMock.cs). Each move leaves one big thing of folded paper, silk or petals in the
// arena: unfurl (a giant fan), ribbons (two silks), lotus (a flower out of the floor), cranes (a flock), greatcrane (the finisher); spare: wave (a paper sea), moon (a moon cut in two).
namespace Arena
{
    public static partial class TesMocks
    {
        public const float UnX = 46f, UnFrom = 0.17f, UnTo = 0.35f, UnBreak = 0.4f, LoAt = 0.46f, LoX = 128f, GcBeat = 0.66f, GcGo = 0.7f, GcTo = 1.12f, WvFrom = 0.24f, WvTo = 0.78f, MoCut = 0.6f, MoX = 112f;
        public const int Flock = 10;
        public static float CraneAt(int i) => 0.56f + 0.042f * i;
        /// The great crane: how far ahead it is, and how high.
        public static Vector3 GcAt(float t) { float u = Mathf.Clamp01((t - GcGo) / (GcTo - GcGo)), e = u * u * (1.6f - 0.6f * u), up = 76f * Soft((t - 0.14f) / 0.36f); return new Vector3(6f + 262f * e, 0f, t < GcGo ? 34f + up * 0.9f : Mathf.Lerp(102f, 46f, Soft(u * 1.7f)) + 90f * Mathf.Max(0f, u - 0.62f)); }
        public static float WvAt(float t) => 74f + 121f * Mathf.Clamp01((t - WvFrom) / (WvTo - WvFrom));

        static TesMove Paper(string id)
        {
            TesMove m;
            switch (id)
            {
                case "unfurl":  // in on a turn, and a fan as tall as a house opens leaf by leaf across them; then its leaves let go
                    m = New(id, "Great Unfurl", 0.78f, 0.78f, "0 0 0,.07 0 0,.26 46 0,.46 46 0,.72 0 0", ".07 -8 22 24 130 -6 0 .3,.16 10 25 32 70 4 10 1.1,.27 23 10 36 10 14 0 1.25,.4 24 4 36 -14 12 0 1.25,.56 21 2 38 -30 24 0 1.1,.74 9 12 26 55 0 0 .25",
                        ".07 8 -18 26 -20 0 0 .3,.16 -4 -26 32 -90 6 -10 1.1,.27 -15 -21 42 -142 26 0 1.2,.4 -16 -20 44 -146 32 0 1.2,.56 -12 -22 38 -130 20 0 1,.74 9 -12 26 -55 0 0 .25",
                        "y 0 0,.07 -30,.26 360|c 0 4,.07 12,.17 1,.28 11,.44 12,.74 1|n 0 8,.07 20,.17 2,.28 16,.44 14,.74 3|w 0 0,.07 20,.28 -14,.44 -18,.74 0|s 0 0|u .07 0,.17 16,.27 0|R 0 -4 4 0,.07 -8 7 0,.17 -2 4 9,.28 14 7 0,.5 14 7 0,.74 0 1.5 0|L 0 5 -4 4,.07 7 -6 0,.17 2 -4 12,.28 -16 -7 0,.5 -16 -7 0,.74 5 -4 10.5");
                    m.Big = 1.35f; m.LitFrom = 0.06f; m.LitTo = 0.34f; m.Reach = 20f; for (int i = 0; i < 3; i++) Hit(m, 0.21f + 0.06f * i, i == 2 ? 10f : 6f, 168f, 100f, knock: i == 2 ? 26f : 0f, shake: 0.06f + 0.05f * i);
                    m.Air = (a, o, t, glow) => a.TpUnfurl(o, t, glow); m.Floor = (a, o, t) => a.TesRing(o + new V2(UnX, 0f), t - 0.2f, 172f, Game.TtPaper, 0.4f); return m;
                case "ribbons":  // up and round three times, a long silk off each fan
                    m = New(id, "Silk Whirl", 0.96f, 0.9f, null, ".08 -4 -12 24 -60 -10 0 .6,.2 2 27 33 90 8 0 1.15,.66 2 27 33 90 8 0 1.15,.76 20 18 26 40 -8 0 1.2,.96 9 12 26 55 0 0 .25", ".08 -4 12 24 60 -10 0 .6,.2 2 -27 33 -90 8 0 1.15,.66 2 -27 33 -90 8 0 1.15,.76 20 -18 26 -40 -8 0 1.2,.96 9 -12 26 -55 0 0 .25",
                        "y 0 0,.08 -50,.2 120,.66 980,.78 1080|c 0 4,.08 14,.2 0,.62 0,.76 14,.84 11,.96 0|n 0 6,.08 22,.2 -4,.6 -6,.76 22,.96 3|r .1 0,.26 12,.44 -12,.62 8,.74 0|w 0 0|s 0 0|u .08 0,.24 40,.44 52,.62 36,.74 0|R 0 -4 4 0,.08 -6 8 0,.24 -3 1 0,.62 -3 1 0,.76 -12 10 0,.96 0 1.5 0|L 0 5 -4 4,.08 6 -8 0,.24 4 -2 9,.62 4 -2 9,.76 12 -10 0,.96 5 -4 10.5");
                    m.Big = 1.35f; m.Hold = true; m.LitFrom = 0.1f; m.LitTo = 0.76f; m.Reach = 12f; for (int i = 0; i < 4; i++) Hit(m, 0.24f + 0.12f * i, 5f, 150f, shake: 0.05f); Hit(m, 0.75f, 12f, 170f, knock: 20f, shake: 0.18f);
                    m.Tick = (g, me, o, t, foes) => g.TpDraw(o, t, foes); m.Air = (a, o, t, glow) => a.TpRibbons(o, t, glow); m.Floor = (a, o, t) => { a.TpSwirl(o, t); a.TesRing(o, t - 0.74f, 176f, Game.TtPetal, 0.4f); }; return m;
                case "lotus":  // over in a somersault, both fans into the floor: it opens under them
                    m = New(id, "Lotus", 1.14f, 1.08f, "0 0 0,.1 0 0,.45 38 0,.72 38 0,1.05 0 0", ".1 -8 18 22 130 -30 0 .8,.24 4 20 46 60 60 0 1.1,.38 12 16 50 30 60 0 1.1,.46 22 9 9 16 -40 0 1.2,.68 22 10 10 20 -36 0 1.2,.84 10 22 46 70 40 0 1.2,1.14 9 12 26 55 0 0 .25", "=",
                        "c 0 3,.1 13,.2 0,.4 0,.47 16,.68 15,.84 1,1.14 0|n 0 8,.1 28,.22 20,.4 30,.47 42,.68 38,.84 -8,1.14 3|p .1 0,.16 20,.4 350,.44 360,1.14 360|w 0 0|s 0 0|u .1 0,.26 54,.34 52,.46 0|R 0 -4 4 0,.1 -7 7 0,.24 0 3 9,.38 -4 5 6,.47 -13 9 0,.7 -13 9 0,.86 -6 6 0,1.14 0 1.5 0|L 0 5 -4 4,.1 7 -7 0,.24 3 -3 11,.38 4 -5 8,.47 12 -9 0,.7 12 -9 0,.86 6 -5 0,1.14 5 -4 10.5");
                    m.Big = 1.35f; m.LitFrom = 0.3f; m.LitTo = 0.5f; m.Reach = 20f; Hit(m, LoAt + 0.03f, 16f, 122f, launch: 0.6f, shake: 0.24f, x: LoX); Hit(m, LoAt + 0.2f, 8f, 122f, shake: 0.08f, x: LoX, petals: 3);
                    m.Air = (a, o, t, glow) => a.TpLotus(o + new V2(LoX, 0f), t - LoAt, glow); m.Floor = (a, o, t) => a.TpPond(o + new V2(LoX, 0f), t - LoAt); return m;
                case "cranes":  // folded out of the fans, up and round, and down on them one after another
                    m = New(id, "Thousand Cranes", 1.16f, 1.1f, null, ".08 10 -8 24 -60 -10 0 .2,.2 4 25 44 80 40 0 1.2,.34 -4 24 52 100 62 0 1.2,.5 22 10 36 8 14 0 1.2,.62 10 22 46 50 40 0 1.1,.74 23 6 34 0 6 0 1.2,.92 20 12 32 20 4 0 1,1.16 9 12 26 55 0 0 .25", ".08 10 8 24 60 -10 0 .2,.2 4 -25 44 -80 40 0 1.2,.34 -4 -24 52 -100 62 0 1.2,.5 10 -22 46 -50 40 0 1.1,.62 23 -8 36 -6 10 0 1.2,.74 10 -22 44 -50 36 0 1.1,.86 23 -8 34 -4 6 0 1.2,1.16 9 -12 26 -55 0 0 .25",
                        "y 0 0,.08 -30,.34 360|c 0 3,.08 11,.2 0,.34 -2,.5 6,.74 7,1.16 0|n 0 6,.08 22,.2 -6,.34 -14,.5 12,.74 15,1.16 3|w 0 0,.34 0,.5 -24,.62 24,.74 -24,.86 20,1.16 0|s 0 0|u .08 0,.2 14,.32 16,.42 0|R 0 -4 4 0,.08 -6 7 0,.2 -2 3 3,.42 -11 7 0,.92 -11 7 0,1.16 0 1.5 0|L 0 5 -4 4,.08 6 -7 0,.2 4 -4 10,.42 11 -7 0,.92 11 -7 0,1.16 5 -4 10.5");
                    m.Big = 1.35f; m.LitFrom = 0.1f; m.LitTo = 0.9f; m.Reach = 10f; m.Tick = (g, me, o, t, foes) => g.TpFlock(me, o, t, foes); m.Air = (a, o, t, glow) => a.TpCranes(o, t, glow); return m;
                case "greatcrane":  // up, the fans its wings; one beat, and it goes through them
                    m = New(id, "Great Crane", 1.72f, 1.62f, "0 0 0,.68 0 0,.8 26 0,1.3 26 0,1.62 0 0", ".12 8 -12 20 -70 -20 0 .3,.28 2 26 34 88 -10 0 1.2,.48 -3 25 54 96 52 0 1.25,.58 -3 25 54 96 54 0 1.25,.68 6 26 16 84 -34 0 1.25,.8 24 8 32 8 2 0 1.25,1.24 24 9 33 10 6 0 1.2,1.44 14 7 30 12 10 60 .08,1.72 9 12 26 55 0 0 .25", "=",
                        "c 0 3,.12 15,.26 0,.56 -2,.68 2,.8 13,1.24 11,1.72 0|n 0 6,.12 32,.28 -10,.56 -16,.68 14,.8 34,1.24 26,1.72 3|w 0 0|s 0 0|u .12 0,.34 62,.5 74,.6 72,.68 50,.8 0|R 0 -4 4 0,.12 -7 7 0,.3 -6 3 -3,.58 -10 3 2,.8 -17 8 0,1.3 -17 8 0,1.72 0 1.5 0|L 0 5 -4 4,.12 7 -7 0,.3 5 -3 8,.58 2 -4 12,.8 13 -9 0,1.3 13 -9 0,1.72 5 -4 10.5");
                    m.Big = 1.5f; m.Hold = true; m.LitFrom = 0.14f; m.LitTo = 0.84f; m.Reach = 22f; Hit(m, GcBeat, 12f, 130f, shake: 0.16f); m.Hits.Add(new TesHitAt { T = 1.2f, Petals = 8 });
                    m.Tick = (g, me, o, t, foes) => g.TpSwoop(me, o, t, foes); m.Air = (a, o, t, glow) => a.TpGreat(o, t, glow); m.Floor = (a, o, t) => a.TpFurrow(o, t); return m;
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
        /// The silks draw them in and a little round.
        public void TpDraw(V2 o, float t, List<Enemy> foes) { if (t < 0.22f || t > 0.72f) return; foreach (var e in foes) { V2 d = e.Pos - o; float l = d.Length; if (l > 215f || l < 1f) continue; e.Pos += d / l * Mathf.Clamp(72f - l, -3f, 3f) + (d / l).Orthogonal() * 1.1f; } }

        public static readonly V2[] TpMark = new V2[TesMocks.Flock];
        public void TpFlock(Player p, V2 o, float t, List<Enemy> foes)
        {
            for (int i = 0; i < TesMocks.Flock; i++) { float a = TesMocks.CraneAt(i); var e = foes[i * 5 % foes.Count]; if (t <= a) TpMark[i] = e.Pos; if (t >= a && t < a + 1f / 60f - 0.0001f) { TesHurt(p, e, 7f, V2.Zero, null); KnockEnemy(e, (e.Pos - o).Normalized() * 6f); } }
        }

        readonly HashSet<int> tpTook = new HashSet<int>();
        /// The great crane's way: each as it gets there, up and aside.
        public void TpSwoop(Player p, V2 o, float t, List<Enemy> foes) { if (t < TesMocks.GcGo) { tpTook.Clear(); return; } if (t > TesMocks.GcTo) return; float x = TesMocks.GcAt(t).x + 30f; foreach (var e in foes) { V2 d = e.Pos - o; if (d.X > x || Math.Abs(d.Y) > 125f || !tpTook.Add(e.Id)) continue; TesHurt(p, e, 44f, new V2(1f, 0f), new TesHitAt { Launch = 0.7f, Knock = 20f }); } }
        /// The wave carries them along in front of it.
        public void TpSurge(Player p, V2 o, float t, List<Enemy> foes) { if (t < TesMocks.WvFrom) { tpTook.Clear(); return; } if (t > TesMocks.WvTo) return; float x = TesMocks.WvAt(t); foreach (var e in foes) { V2 d = e.Pos - o; if (d.X > x + 14f || d.X < x - 70f || Math.Abs(d.Y) > 104f) continue; if (tpTook.Add(e.Id)) TesHurt(p, e, 14f, new V2(1f, 0f), null); e.Pos = new V2(Math.Max(e.Pos.X, o.X + x + 8f), e.Pos.Y); } }
    }

    public partial class ArenaApp
    {
        static readonly Rgba TpRose = new Rgba(0.9f, 0.33f, 0.47f), TpInk = new Rgba(0.13f, 0.13f, 0.2f), TpSea = new Rgba(0.1f, 0.24f, 0.44f), TpFoam = new Rgba(0.97f, 0.98f, 1f);

        /// Paper lets some of the light through: lit by how far it's turned to it, either side.
        Rgba TpLit(Vector3 n, Rgba col) { float w = Vector3.Dot(n, EfToLight); w = w > 0f ? w : -0.45f * w; float k = 0.6f + 0.5f * w; return new Rgba(Mathf.Min(1f, col.R * k), Mathf.Min(1f, col.G * k), Mathf.Min(1f, col.B * k), col.A); }
        Vector3 TpFace(Vector3 a, Vector3 b, Vector3 c) { Vector3 n = Vector3.Cross(b - a, c - a).normalized; return Vector3.Dot(n, pvCam - a) < 0f ? -n : n; }
        void TpSheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ab, Rgba cd) { Vector3 n = TpFace(a, b, (c + d) * 0.5f), m = (a + b + c + d) * 0.25f; EfSliceAt(new V2(m.x, m.y)); Rgba p = TpLit(n, ab), q = TpLit(n, cd); TmStrip(a, b, c, d, p, p, q, q); }
        void TpTri(Vector3 a, Vector3 b, Vector3 c, Rgba col) => TpSheet(a, b, c, c, col, col);

        /// A giant fan: its leaves folded, a red sun painted on them, lacquered sticks, a gold rim. From `from` to `to` (radians from X to S); `loose`: seconds since its leaves let go; `dark`: a crane's wing.
        void TpFan(Vector3 at, Vector3 X, Vector3 S, float R, float from, float to, float al, bool glow, float loose = -1f, bool dark = false)
        {
            if (to - from < 0.02f || al < 0.02f) return; Vector3 up = Vector3.Cross(X, S).normalized; if (up.z < 0f) up = -up; int n = Mathf.Max(1, Mathf.CeilToInt((to - from) / 0.165f)); float mid = (from + to) * 0.5f; var order = Enumerable.Range(0, n).OrderByDescending(i => { Vector3 w = X * Mathf.Cos(Mathf.Lerp(from, to, (i + 0.5f) / n)) + S * Mathf.Sin(Mathf.Lerp(from, to, (i + 0.5f) / n)); return w.x * pvFwd.x + w.y * pvFwd.y; });
            foreach (int i in order)
            {
                float a0 = Mathf.Lerp(from, to, i / (float)n), a1 = Mathf.Lerp(from, to, (i + 1f) / n), am = (a0 + a1) * 0.5f, a = al; Vector3 w0 = X * Mathf.Cos(a0) + S * Mathf.Sin(a0), w1 = X * Mathf.Cos(a1) + S * Mathf.Sin(a1), wm = X * Mathf.Cos(am) + S * Mathf.Sin(am), off = Vector3.zero; float h = R * 0.03f * (i % 2 == 0 ? 1f : -1f);
                if (loose >= 0f) { float b = loose - 0.007f * i; if (b > 0f) { float v = b / 0.3f; if (v >= 1f) continue; a *= 1f - v * v; off = wm * (R * 0.55f * TesOut(v)) + Vector3.forward * (34f * v - 20f * v * v); Vector3 side = Vector3.Cross(up, wm); float q = 5f * v * (i % 2 == 0 ? 1f : -1f); Vector3 s2 = side * Mathf.Cos(q) + up * Mathf.Sin(q); float half = (a1 - a0) * 0.5f; w0 = wm * Mathf.Cos(half) - s2 * Mathf.Sin(half); w1 = wm * Mathf.Cos(half) + s2 * Mathf.Sin(half); } }
                float len = dark ? R * (1f - 0.5f * Mathf.Pow((i + 0.5f) / n, 1.3f)) : R; Func<Vector3, float, float, Vector3> pt = (w, r, k) => at + off + w * (len * r) + up * (h * r * k);
                if (!glow)
                {
                    EfSliceAt(new V2(pt(wm, 0.6f, 0f).x, pt(wm, 0.6f, 0f).y)); if (!dark) EfBar(pt(w0, 0.03f, -1f), pt(w0, 0.42f, -1f), R * 0.012f, R * 0.02f, TpInk.WithAlpha(a), (dark ? TpInk : TpRose.Mix(TpInk, 0.45f)).WithAlpha(a));
                    float[] rs = { dark ? 0.1f : 0.34f, 0.5f, 0.68f, 0.86f, 1f }; Rgba[] cs = dark ? new[] { Game.TtPetal, Game.TtPaper, TpFoam, TpFoam, TpInk.Mix(TpFoam, 0.25f) } : new[] { TpRose, TpRose.Mix(Game.TtPetal, 0.6f), Game.TtPetal.Mix(Game.TtPaper, 0.35f), Game.TtPaper, TpFoam };
                    Vector3 f = TpFace(pt(w0, 0.5f, -1f), pt(w1, 0.5f, 1f), pt(w1, 1f, 1f)); for (int k = 0; k < 4; k++) { Rgba p = TpLit(f, cs[k]).WithAlpha(a), q = TpLit(f, cs[k + 1]).WithAlpha(a); TmStrip(pt(w0, rs[k], -1f), pt(w1, rs[k], 1f), pt(w1, rs[k + 1], 1f), pt(w0, rs[k + 1], -1f), p, p, q, q); }
                    if (dark) TpTri(pt(w0, 1f, -1f), pt(w1, 1f, 1f), pt(w1, 1.16f, 1f), TpInk.WithAlpha(a)); else { float sr = 0.185f, sc = 0.68f; const int m = 5; for (int k = 0; k < m; k++) { float b0 = Mathf.Lerp(a0, a1, k / (float)m), b1 = Mathf.Lerp(a0, a1, (k + 1f) / m), d0 = (b0 - mid) * sc, d1 = (b1 - mid) * sc; if (Mathf.Abs(d0) >= sr && Mathf.Abs(d1) >= sr) continue; float g0 = Mathf.Sqrt(Mathf.Max(0f, sr * sr - d0 * d0)), g1 = Mathf.Sqrt(Mathf.Max(0f, sr * sr - d1 * d1)); Vector3 v0 = Vector3.Lerp(w0, w1, k / (float)m), v1 = Vector3.Lerp(w0, w1, (k + 1f) / m); float j0 = -1f + 2f * k / m, j1 = -1f + 2f * (k + 1f) / m; Rgba red = TpLit(f, Game.TtSun).WithAlpha(a); TmStrip(pt(v0, sc - g0, j0), pt(v1, sc - g1, j1), pt(v1, sc + g1, j1), pt(v0, sc + g0, j0), red, red, red, red); } }
                    EfBar(pt(w0, 0.34f, -1f), pt(w0, 1f, -1f), 0.8f, 1.2f, TpInk.WithAlpha(0.3f * a), TpInk.WithAlpha(0.3f * a)); EfBar(pt(w0, 1f, -1f), pt(w1, 1f, 1f), R * 0.017f, R * 0.017f, (dark ? TpInk : Game.TtGold).WithAlpha(dark ? 0f : a), (dark ? TpInk : Game.TtGold).WithAlpha(dark ? 0f : a));
                }
                else EfBar(pt(w0, 1f, -1f), pt(w1, 1f, 1f), R * 0.06f, R * 0.06f, (dark ? Game.TtPaper : Game.TtPetal).WithAlpha(0.3f * a), (dark ? Game.TtPaper : Game.TtPetal).WithAlpha(0.3f * a));
            }
            if (loose < 0f && !glow && !dark) for (int s = 0; s < 2; s++) { float g = s == 0 ? from : to; Vector3 w = X * Mathf.Cos(g) + S * Mathf.Sin(g); EfBar(at, at + w * R, R * 0.035f, R * 0.045f, TpInk.Mix(Game.TtWind, 0.25f).WithAlpha(al), Game.TtWind.Mix(Rgba.White, 0.3f).WithAlpha(al)); }
        }

        /// A folded paper crane, `s` a wing long, heading `d` (pitched), its wings `flap` up (radians).
        void TpCrane(Vector3 at, Vector3 d, float s, float flap, float al, Rgba tint, bool red = true)
        {
            d = d.normalized; Vector3 y = Vector3.Cross(Vector3.forward, d).normalized, z = Vector3.Cross(d, y); if (z.z < 0f) z = -z; Func<float, float, float, Vector3> P = (a, b, c) => at + (d * a + y * b + z * c) * s; Rgba pale = tint.Mix(Rgba.White, 0.55f).WithAlpha(al), deep = tint.Mix(TpInk, 0.12f).WithAlpha(al); tint = tint.WithAlpha(al);
            bool near = y.x * pvFwd.x + y.y * pvFwd.y < 0f;
            for (int k = 0; k < 2; k++)
            {
                float g = k == 0 == near ? -1f : 1f, c = Mathf.Cos(flap), n = Mathf.Sin(flap), c2 = Mathf.Cos(flap * 0.55f), n2 = Mathf.Sin(flap * 0.55f);
                if (k == 1)
                {
                    for (int j = -1; j <= 1; j += 2) { TpTri(P(-0.12f, 0.13f * j, 0.02f), P(-0.16f, 0f, 0.14f), P(-0.95f, 0f, 0.34f), j < 0 ? pale : deep); TpTri(P(0.1f, 0.13f * j, 0.02f), P(0.14f, 0f, 0.14f), P(0.84f, 0f, 0.42f), j < 0 ? pale : deep); TpTri(P(0.78f, 0.05f * j, 0.36f), P(0.76f, 0f, 0.46f), P(1.12f, 0f, 0.3f), red ? Game.TtSun.WithAlpha(al) : tint); }
                }
                Vector3 rf = P(0.24f, 0.03f * g, 0.08f), rb = P(-0.24f, 0.03f * g, 0.08f), mf = P(0.26f, 0.5f * c2 * g, 0.1f + 0.5f * n2), mb = P(-0.26f, 0.5f * c2 * g, 0.1f + 0.5f * n2), tip = P(-0.12f, c * g, 0.1f + n); Vector3 rm = (rf + rb) * 0.5f, mm = (mf + mb) * 0.5f + z * (0.05f * s);
                TpSheet(rb, rm, mm, mb, deep, tint); TpSheet(rm, rf, mf, mm, pale, pale); TpTri(mb, mm, tip, tint); TpTri(mm, mf, tip, pale);
            }
        }

        // --- The moves ------------------------------------------------------------------------------------------------------------------------
        public void TpUnfurl(V2 o, float t, bool glow)
        {
            float a = t - TesMocks.UnFrom; if (a < 0f || t > 1.3f) return; V2 c = o + new V2(TesMocks.UnX + 4f, 0f); float open = TesMocks.Out(a / (TesMocks.UnTo - TesMocks.UnFrom)), loose = t - TesMocks.UnBreak; Vector3 X = new Vector3(0.985f, 0f, 0.17f), S = new Vector3(0f, 1f, 0f); const float half = 1.5f;
            EfBegin(c, 22f); TpFan(Tv(c, 20f), X, S, 164f, -half, -half + 2f * half * open, 0.74f * Mathf.Clamp01(a / 0.05f), glow, loose);
            if (loose < 0f) { float g = -half + 2f * half * open, f = 1f - open * 0.6f; for (int i = 0; i < 9; i++) { float w = g - 0.1f * i, v = g - 0.1f * (i + 1); if (v < -half - 0.4f) break; for (int k = 0; k < 3; k++) { float r = 120f + 24f * k; EfBar(Tv(c + V2.FromAngle(w) * r, 32f + 0.17f * r), Tv(c + V2.FromAngle(v) * r, 32f + 0.17f * r), (glow ? 9f : 3.5f) * (1f - i / 9f), (glow ? 9f : 3.5f) * (1f - (i + 1) / 9f), (k == 1 ? Game.TtWind : Rgba.White).WithAlpha((glow ? 0.3f : 0.8f) * f * (1f - i / 9f)), Game.TtWind.WithAlpha(0f)); } } } EfEnd();
            if (!glow) { TesDust(c + new V2(70f, 0f), a - 0.05f, 1.1f, 110f); for (int i = 0; i < 4; i++) TesBurst(c + V2.FromAngle(-1.1f + 0.73f * i) * 110f, loose - 0.04f * i, 12, 62f, 40f, 0.55f, i * 41); }
        }

        /// A strip of silk through `at`, `wide` across, turning on itself.
        void TpSilk(Func<float, Vector3> at, Func<float, float> wide, int n, Rgba col, Rgba edge, float al, float turn, bool glow)
        {
            Vector3 p = at(0f), pw = Vector3.zero; for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n; Vector3 q = at(u), d = (at(Mathf.Min(1f, u + 0.01f)) - at(Mathf.Max(0f, u - 0.01f))).normalized, s = Vector3.Cross(d, Vector3.forward).normalized; float g = 0.5f + 0.75f * Mathf.Sin(turn + 8f * u); Vector3 w = (Vector3.forward * Mathf.Cos(g) + s * Mathf.Sin(g)) * (wide(u) * 0.5f); if (i > 0)
                {
                    float f = al * Mathf.Min(1f, 7f * (1f - u)); Vector3 m = (p + q) * 0.5f; EfSliceAt(new V2(m.x, m.y)); if (glow) TmStrip(p - pw, q - w, q + w, p + pw, col.WithAlpha(0.16f * f), col.WithAlpha(0.16f * f), col.WithAlpha(0.16f * f), col.WithAlpha(0.16f * f));
                    else { Vector3 nn = TpFace(p - pw, q - w, q + w); Rgba c0 = TpLit(nn, col).WithAlpha(f), c1 = TpLit(nn, col.Mix(Rgba.White, 0.5f)).WithAlpha(f); TmStrip(p - pw, q - w, q + w, p + pw, c0, c0, c1, c1); EfBar(p + pw, q + w, 2.2f, 2.2f, edge.WithAlpha(f), edge.WithAlpha(f)); EfBar(p - pw, q - w, 1.6f, 1.6f, edge.WithAlpha(0.8f * f), edge.WithAlpha(0.8f * f)); }
                }
                p = q; pw = w;
            }
        }
        static float TpYaw(float t) => t < 0.2f ? 2.1f * TesMocks.Soft((t - 0.06f) / 0.14f) : 2.1f + 15f * Mathf.Min((t - 0.2f) / 0.46f, 1.28f);
        static float TpUp(float t) => 50f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((t - 0.08f) / 0.66f));
        public void TpRibbons(V2 o, float t, bool glow)
        {
            if (t < 0.12f || t > 1.35f) return; float crack = t - 0.72f, big = 30f + 128f * TesOut((t - 0.12f) / 0.42f) + (crack > 0f ? 40f * TesOut(crack / 0.12f) : 0f), al = crack > 0f ? 1f - Mathf.Clamp01(crack / 0.26f) : Mathf.Clamp01((t - 0.12f) / 0.06f), head = TpYaw(t), long_ = 7.4f * TesMocks.Soft((t - 0.1f) / 0.3f) + 0.4f; if (al > 0f)
            {
                EfBegin(o, 30f); for (int s = 0; s < 2; s++) { int s0 = s; Func<float, Vector3> at = u => { float r = 27f + (big - 27f) * Mathf.Pow(u, 0.62f); return Tv(o + V2.FromAngle(head + MathX.Pi * (s0 + 0.5f) - long_ * u) * r, Mathf.Lerp(34f + TpUp(t), 24f + 15f * Mathf.Sin(10f * u - 15f * t + s0 * 2f), Mathf.Pow(u, 0.6f))); }; TpSilk(at, u => 8f + 20f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.15f + 0.05f)), 60, s == 0 ? TpRose.Mix(Game.TtPetal, 0.45f) : Game.TtWind.Mix(TpSea, 0.22f), s == 0 ? Game.TtGold : Rgba.White, al, 9f * t, glow); } EfEnd();
            }
            if (crack >= 0f && crack < 0.35f) { float u = crack / 0.35f; EfBegin(o, 10f); EfWave(o, 178f * TesOut(u), (glow ? 46f : 36f) * (1f - u), Game.TtPetal.WithAlpha((glow ? 0.35f : 0.75f) * (1f - u))); if (!glow) EfWave(o, 174f * TesOut(u), 12f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd(); }
            if (!glow) { if (t < 0.9f) { EfBegin(o, 24f); for (int i = 0; i < 46; i++) { float v = Mathf.Repeat(t * 1.5f + i * 0.618f, 1f), r = (0.35f + 0.75f * Mathf.Abs(EfNoise(i * 3))) * big; TesPetal(Tv(o + V2.FromAngle(head * 0.55f + i * 2.4f) * r, 8f + 72f * v), i + 9f * t, 4.8f, TesPink(i).WithAlpha(al * Mathf.Sin(MathX.Pi * v))); } EfEnd(); } TesBurst(o, crack, 44, 170f, 46f, 0.55f, 5); TesDust(o, t - 0.1f, 1f, 50f); TesDust(o, crack, 1.2f, 110f); }
        }
        public void TpSwirl(V2 o, float t) { float on = Mathf.Clamp01((t - 0.15f) / 0.15f) * (1f - Mathf.Clamp01((t - 0.7f) / 0.2f)); if (on <= 0f) return; for (int k = 0; k < 8; k++) Arc(o, 62f + 15f * k, 3f, (k % 2 == 0 ? Game.TtPetal : Game.TtWind).WithAlpha(0.42f * on), 24, TpYaw(t) * (1f - 0.05f * k) + k * 2.1f, 1.3f); }

        /// One lotus petal from `at`, the way `d`, tipped `lean` out of upright: two halves folded at the middle.
        void TpPetal(Vector3 at, V2 d, float lean, float L, float W, float al, bool glow, Rgba root, Rgba tip)
        {
            Vector3 D = new Vector3(d.X, d.Y, 0f), S = new Vector3(-d.Y, d.X, 0f), p = at; float pw = 0f; Vector3 pu = Vector3.zero; const int n = 7; for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, g = lean * (1.25f - 0.75f * u), w = W * 0.5f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Pow(Mathf.Min(1f, u * 0.97f + 0.03f), 1.15f)), 0.8f); Vector3 q = p + (D * Mathf.Sin(g) + Vector3.forward * Mathf.Cos(g)) * (L / n), cup = (Vector3.forward * Mathf.Sin(g) - D * Mathf.Cos(g)) * (w * 0.5f); Rgba c0 = root.Mix(tip, Mathf.Pow((i - 1f) / n, 1.4f)).WithAlpha(al), c1 = root.Mix(tip, Mathf.Pow(u, 1.4f)).WithAlpha(al);
                for (int s = -1; s <= 1; s += 2) { Vector3 e0 = p + S * (pw * s) + pu, e1 = q + S * (w * s) + cup; if (glow) { if (i > 2) EfBar(e0, e1, 5f, 5f, tip.WithAlpha(0.22f * al), tip.WithAlpha(0.22f * al)); } else { TpSheet(p, e0, e1, q, c0, c1); EfBar(e0, e1, 1.5f, 1.5f, Rgba.White.WithAlpha(0.75f * al), Rgba.White.WithAlpha(0.75f * al)); } }
                if (!glow) EfBar(p, q, 1f, 1f, TpRose.WithAlpha(0.4f * al), TpRose.WithAlpha(0.4f * al)); p = q; pw = w; pu = cup;
            }
        }
        public void TpLotus(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.95f) return; float gone = Mathf.Clamp01((a - 0.4f) / 0.3f), al = 1f - gone; int[] many = { 10, 8, 5 }; float[] far = { 26f, 17f, 8f }, tall = { 98f, 84f, 62f }, wide = { 52f, 42f, 30f }, lean = { 1.24f, 0.78f, 0.36f };
            if (al > 0.01f)
            {
                var all = new List<Vector3>(); for (int k = 0; k < 3; k++) for (int i = 0; i < many[k]; i++) all.Add(new Vector3(k, MathX.Tau * (i + 0.5f * (k % 2)) / many[k] + 0.2f, 0f)); EfBegin(c, 20f);
                foreach (var q in all.OrderByDescending(v => { V2 d = V2.FromAngle(v.y) * (far[(int)v.x] + 24f * lean[(int)v.x]); return d.X * pvFwd.x + d.Y * pvFwd.y; }))
                {
                    int k = (int)q.x; float b = a - 0.035f * (2 - k), g = TesOut(b / 0.14f), op = TesOut(b / 0.26f), bounce = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(b / 0.34f) * MathX.Pi); if (b <= 0f) continue; V2 d = V2.FromAngle(q.y); TpPetal(Tv(c + d * (far[k] * op + 40f * gone), 2f + 16f * gone), d, 0.06f + lean[k] * op * bounce + 0.35f * gone, tall[k] * g, wide[k] * g, 0.96f * al, glow, k == 2 ? Game.TtPaper : TpFoam, k == 0 ? TpRose.Mix(Game.TtPetal, 0.35f) : Game.TtPetal);
                }
                EfPuff(c, 22f, 30f * (1f - 0.5f * gone), (glow ? Game.TtGold : Game.TtGold.Mix(Rgba.White, 0.5f)).WithAlpha((glow ? 0.5f : 0.35f) * al)); if (!glow) for (int i = 0; i < 16; i++) { V2 d = V2.FromAngle(i * 2.4f); float h = 32f + 9f * EfNoise(i); EfBar(Tv(c + d * 4f, 10f), Tv(c + d * (9f + 6f * Mathf.Abs(EfNoise(i * 3))), h * TesOut(a / 0.2f)), 1.5f, 3.5f, Game.TtGold.WithAlpha(al), Game.TtGold.Mix(Rgba.White, 0.4f).WithAlpha(al)); } EfEnd();
            }
            if (a < 0.4f) { float u = a / 0.4f; EfBegin(c, 8f); EfWave(c, 136f * TesOut(u), (glow ? 40f : 30f) * (1f - u), Game.TtPetal.WithAlpha((glow ? 0.35f : 0.7f) * (1f - u))); if (!glow) EfWave(c, 132f * TesOut(u), 11f * (1f - u), Rgba.White.WithAlpha(0.9f * (1f - u))); EfEnd(); }
            if (!glow) { TesDust(c, a, 1.3f, 108f); TesBurst(c, a - 0.03f, 30, 120f, 96f, 0.7f, 7); TesBurst(c, a - 0.42f, 34, 120f, 40f, 0.5f, 77); }
        }
        public void TpPond(V2 c, float a) { if (a < 0f || a > 0.95f) return; float f = 1f - Mathf.Clamp01((a - 0.4f) / 0.4f), g = TesOut(a / 0.2f); Circle(c, 122f * g, new Rgba(0.05f, 0.09f, 0.14f, 0.5f * f), 40); for (int k = 0; k < 4; k++) { float v = Mathf.Repeat(a * 1.6f + k * 0.25f, 1f); Arc(c, 30f + 104f * v * g, 2.5f, Game.TtWind.WithAlpha(0.6f * f * (1f - v)), 36); } Arc(c, 122f * g, 3f, Game.TtGold.WithAlpha(0.7f * f), 40); }

        static Vector3 TpBez(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { float v = 1f - u; return a * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + d * (u * u * u); }
        public void TpCranes(V2 o, float t, bool glow)
        {
            if (t < 0.1f || t > 1.7f) return; EfBegin(o + new V2(60f, 0f), 50f);
            var ids = Enumerable.Range(0, TesMocks.Flock).Select(i => { float from = 0.13f + 0.016f * i, to = TesMocks.CraneAt(i), u = (t - from) / (to - from), s = i % 2 == 0 ? 1f : -1f, w = Mathf.Abs(EfNoise(i * 7 + 2)); V2 d = V2.FromAngle(s * (2.5f - 0.23f * i)); Vector3 a = Tv(o + new V2(4f, s * 22f), 46f), b = Tv(o + d * (128f + 44f * w), 84f + 34f * w), m = Tv(Game.TpMark[i], 26f), c = m + Tv(new V2(-40f + 30f * w, s * 92f), 84f); u = Mathf.Clamp01(u) * 0.55f + 0.45f * Mathf.Clamp01(u) * Mathf.Clamp01(u); Func<float, Vector3> at = v => TpBez(a, b, c, m, Mathf.Clamp01(v)); return new { i, t0 = t - from, hit = t - to, u, at, m, s }; }).ToList();
            foreach (var k in ids.OrderByDescending(k => { Vector3 p = k.at(k.u); return p.x * pvFwd.x + p.y * pvFwd.y; }))
            {
                if (k.t0 < 0f) continue; Rgba col = k.i % 3 == 0 ? Game.TtPetal : k.i % 3 == 1 ? Game.TtPaper : Game.TtWind.Mix(Rgba.White, 0.3f);
                float fade = k.hit < 0f ? 1f : 1f - k.hit / 0.18f; if (fade > 0f) { Vector3 was = k.at(k.u); for (int j = 1; j <= 12; j++) { float v = k.u - 0.026f * j, f = (1f - j / 12f) * fade; if (v < 0f) break; Vector3 q = k.at(v); if (glow) EfBar(was, q, 10f * f, 9f * f, col.WithAlpha(0.3f * f), col.WithAlpha(0.25f * f)); else EfBar(was, q, 5f * f, 4f * f, Rgba.White.WithAlpha(0.75f * f), col.WithAlpha(0.6f * f)); was = q; } }
                if (k.hit < 0f) { Vector3 p = k.at(k.u), d = k.at(k.u + 0.03f) - k.at(k.u - 0.03f); d.z *= 0.6f; float fold = TesOut(k.t0 / 0.12f); if (!glow) TpCrane(p, d, 35f * fold, 0.2f + 0.5f * Mathf.Sin(t * 24f + k.i), 1f, col); }
                else if (k.hit < 0.2f) { float h = TesOut(k.hit / 0.12f), f = 1f - k.hit / 0.2f; for (int j = -1; j <= 1; j += 2) { Vector3 e = new Vector3(30f * h, 14f * j * h, 26f * j * h); TesLens(k.m - e, k.m + e, (glow ? 15f : 7f) * f, Game.TtSun.Mix(Game.TtPetal, 0.3f).WithAlpha((glow ? 0.45f : 0.9f) * f)); if (!glow) TesLens(k.m - e, k.m + e, 3.4f * f, Rgba.White.WithAlpha(f)); } EfHoop(new V2(k.m.x, k.m.y), 26f, 30f * h, 3.5f * f, Rgba.White.WithAlpha(0.8f * f), 22); }
            }
            EfEnd(); if (!glow) { foreach (var k in ids) if (k.hit > 0f) TesBurst(new V2(k.m.x, k.m.y), k.hit, 9, 44f, 44f, 0.5f, k.i * 29); TesBurst(o, t - 0.14f, 20, 60f, 60f, 0.5f, 3); }
        }

        public void TpGreat(V2 o, float t, bool glow)
        {
            float a = t - 0.18f; if (a < 0f || t > 2.4f) return; float gone = Mathf.Clamp01((t - TesMocks.GcTo + 0.06f) / 0.3f), al = TesMocks.Soft(a / 0.14f) * (1f - gone), big = 0.35f + 0.65f * TesOut(a / 0.3f); Vector3 at = TesMocks.GcAt(t) + new Vector3(o.X, o.Y, 0f); V2 c = new V2(at.x, at.y); bool go = t > TesMocks.GcGo;
            float flap = t < 0.56f ? Mathf.Lerp(-0.3f, 0.95f, TesMocks.Soft((t - 0.2f) / 0.34f)) : t < 0.7f ? Mathf.Lerp(0.95f, -0.42f, TesOut((t - 0.56f) / 0.12f)) : t < 0.95f ? Mathf.Lerp(-0.42f, 0.22f, TesMocks.Soft((t - 0.72f) / 0.2f)) : Mathf.Lerp(0.22f, -0.3f, TesMocks.Soft((t - 0.95f) / 0.16f));
            if (al > 0.01f)
            {
                EfBegin(c, at.z); Vector3 d = go ? TesMocks.GcAt(t + 0.02f) - TesMocks.GcAt(t) : new Vector3(1f, 0f, 0.12f); d.z *= 0.6f; d = d.normalized; Vector3 y = Vector3.Cross(Vector3.forward, d).normalized, z = Vector3.Cross(d, y); Func<float, float, float, Vector3> P = (x, r, h) => at + (d * x + y * r + z * h) * big; float R = 142f * big, sp = 0.35f + 0.65f * TesOut((t - 0.22f) / 0.26f); bool near = y.x * pvFwd.x + y.y * pvFwd.y < 0f;
                for (int k = 0; k < 2; k++)
                {
                    float g = k == 0 == near ? -1f : 1f; Vector3 wing = y * (g * Mathf.Cos(flap)) + z * Mathf.Sin(flap);
                    if (k == 1 && !glow)
                    {
                        for (int i = -2; i <= 2; i++) TpTri(P(-30f, 3f * i, 2f), P(-30f, 3f * i + 7f, 2f), P(-104f, 15f * i + 3f, 6f - 3f * Mathf.Abs(i)), (i % 2 == 0 ? TpInk : TpFoam).WithAlpha(al));  // its tail
                        for (int j = -1; j <= 1; j += 2)
                        {
                            Rgba lit = (j < 0 ? TpFoam : Game.TtPaper).WithAlpha(al), ink = (j < 0 ? TpInk.Mix(Game.TtWind, 0.3f) : TpInk.Mix(Game.TtWind, 0.12f)).WithAlpha(al); TpSheet(P(-46f, 0f, 6f), P(-4f, 19f * j, 5f), P(40f, 9f * j, 10f), P(8f, 0f, 24f), lit, lit); TpTri(P(8f, 0f, 24f), P(40f, 9f * j, 10f), P(46f, 0f, 22f), lit);  // its back
                            TpSheet(P(36f, 0f, 25f), P(38f, 9f * j, 14f), P(70f, 7f * j, 24f), P(70f, 0f, 34f), lit, ink); TpSheet(P(70f, 0f, 34f), P(70f, 7f * j, 24f), P(104f, 6f * j, 38f), P(102f, 0f, 47f), ink, ink); TpSheet(P(102f, 0f, 48f), P(102f, 8f * j, 38f), P(122f, 6f * j, 38f), P(122f, 0f, 46f), lit, lit);  // its neck, its head
                            TpSheet(P(104f, 0f, 53f), P(103f, 7f * j, 46f), P(119f, 5f * j, 45f), P(119f, 0f, 49f), Game.TtSun.WithAlpha(al), Game.TtSun.WithAlpha(al)); TpTri(P(121f, 0f, 46f), P(121f, 5f * j, 38f), P(156f, 0f, 34f), Game.TtGold.WithAlpha(al));
                        }
                    }
                    TpFan(P(8f, 6f * g, 8f), wing, -d, R * 1.12f, -0.5f * sp, 1.42f * sp, al * 0.96f, glow, -1f, true);
                }
                if (go) for (int i = 0; i < 16; i++) { float yy = 118f * EfNoise(i * 3), f = 1f - gone, l = 40f + 50f * Mathf.Abs(EfNoise(i * 5)); Vector3 q = at + new Vector3(-30f - 20f * Mathf.Abs(EfNoise(i * 7)), yy, 12f * EfNoise(i)); EfBar(q, q - d * l, glow ? 7f : 3f, 0.3f, (i % 2 == 0 ? Game.TtPetal : Rgba.White).WithAlpha((glow ? 0.25f : 0.75f) * f), Game.TtWind.WithAlpha(0f)); }
                EfEnd();
            }
            float b = t - TesMocks.GcBeat; if (b >= 0f && b < 0.45f) { float u = b / 0.45f; EfBegin(o, 6f); EfWave(o, 136f * TesOut(u), (glow ? 46f : 36f) * (1f - u), Game.TtWind.WithAlpha((glow ? 0.35f : 0.7f) * (1f - u))); if (!glow) EfWave(o, 131f * TesOut(u), 12f * (1f - u), Rgba.White.WithAlpha(0.9f * (1f - u))); EfEnd(); }
            if (glow) return; TesDust(o, b, 1.5f, 120f); for (int i = 0; i < 5; i++) { float x = 50f + 46f * i, w = t - TesMocks.GcGo - (TesMocks.GcTo - TesMocks.GcGo) * Mathf.Sqrt((x + 20f) / 300f); TesBurst(o + new V2(x, 0f), w, 18, 96f, 62f, 0.75f, i * 53); TesDust(o + new V2(x, 0f), w, 1.1f, 90f); }
            float fall = t - TesMocks.GcTo + 0.1f; if (fall > 0f && fall < 1.1f) { EfBegin(o + new V2(150f, 0f), 50f); for (int i = 0; i < 26; i++) { float v = fall / (0.8f + 0.3f * Mathf.Abs(EfNoise(i))); if (v >= 1f) continue; V2 q = o + new V2(150f + 130f * EfNoise(i * 3) + 12f * Mathf.Sin(5f * fall + i), 100f * EfNoise(i * 5)); Vector3 m = Tv(q, 110f * (1f - v) + 8f); float r = i + 2.5f * Mathf.Sin(4f * fall + i); Vector3 w = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0.35f * Mathf.Sin(3f * fall + i)) * 11f; TesLens(m - w, m + w, 6f, (i % 4 == 0 ? TpInk : TpFoam).WithAlpha(Mathf.Clamp01((1f - v) * 3f) * Mathf.Clamp01(fall / 0.15f))); } EfEnd(); }
        }
        public void TpFurrow(V2 o, float t) { float a = t - TesMocks.GcGo; if (a < 0f || a > 1.1f) return; float x = Mathf.Min(TesMocks.GcAt(t).x, 262f), f = 1f - Mathf.Clamp01((a - 0.4f) / 0.7f); for (int i = -3; i <= 3; i++) { float y = 15f * i, w = 1f - Mathf.Abs(i) / 4f; Line(o + new V2(20f, y * 0.6f), o + new V2(20f + (x - 20f) * (0.75f + 0.25f * w), y * 1.5f), 2f + 4f * w, (i % 2 == 0 ? Game.TtPetal : Game.TtPaper).WithAlpha(0.5f * f)); } TesRing(o, t - TesMocks.GcBeat, 130f, Game.TtWind, 0.4f); }

        public void TpWave(V2 o, float t, bool glow)
        {
            float a = t - TesMocks.WvFrom + 0.04f; if (a < 0f || t > 1.7f) return; float crash = t - TesMocks.WvTo, al = 1f - Mathf.Clamp01((crash - 0.04f) / 0.2f), rise = TesMocks.Out(a / 0.22f), x = TesMocks.WvAt(t), fall = Mathf.Clamp01((crash + 0.1f) / 0.16f); const int cols = 22, n = 15;
            if (al > 0.01f)
            {
                EfBegin(o + new V2(x, 0f), 40f); Func<float, float, Vector3> at = (v, s) =>
                {
                    float edge = Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.5f), H = (112f * edge + 9f * Mathf.Sin(v * 9f + 7f * t) * edge) * rise * (1f - 0.72f * fall), cx = x - 26f * v * v + 8f * Mathf.Sin(v * 5f - 6f * t), px, pz, r = 0.27f * H;
                    if (s < 0.58f) { float u = s / 0.58f; px = cx - 70f * (1f - u) * (0.5f + 0.5f * rise) - 4f; pz = H * (0.06f + 0.94f * TesMocks.Soft(u * 0.95f) * (0.4f + 0.6f * u)); } else { float g = MathX.Pi * 0.5f - (s - 0.58f) / 0.42f * (3.5f + 0.5f * fall); px = cx + r * 1.25f * Mathf.Cos(g); pz = H - r + r * Mathf.Sin(g); } return Tv(o + new V2(px, 112f * v), Mathf.Max(1f, pz));
                };
                for (int i = 0; i < cols; i++)
                {
                    float v0 = -1f + 2f * i / cols, v1 = -1f + 2f * (i + 1f) / cols; if (glow) { EfBar(at(v0, 0.66f), at(v1, 0.66f), 16f, 16f, Game.TtWind.WithAlpha(0.28f * al), Game.TtWind.WithAlpha(0.28f * al)); continue; }
                    for (int k = 0; k < n; k++) { float s0 = k / (float)n, s1 = (k + 1f) / n; Func<float, Rgba> col = s => (s < 0.5f ? TpSea.Mix(Game.TtWind, 0.02f + 0.55f * s + (i % 3 == 0 ? 0.16f : 0f)) : s < 0.64f ? TpSea.Mix(Game.TtWind, 0.45f).Mix(TpFoam, (s - 0.5f) / 0.14f) : TpFoam).WithAlpha(al * (s < 0.08f ? 0.5f : 0.96f)); TpSheet(at(v0, s0), at(v1, s0), at(v1, s1), at(v0, s1), col(s0), col(s1)); }
                    if (i % 2 == 0) for (int k = 1; k < 10; k++) EfBar(at(v0, k / 15f), at(v0, (k + 1f) / 15f), 2f, 2f, TpFoam.WithAlpha(0.55f * al), TpFoam.WithAlpha(0.55f * al));
                    for (int j = 0; j < 2; j++) { float vt = Mathf.Lerp(v0, v1, j * 0.5f + 0.25f); Vector3 k0 = at(vt, 0.57f + 0.03f * j), k1 = k0 + new Vector3(15f + 7f * EfNoise(i * 3 + j), 7f * EfNoise(i + 9 * j), 12f + 8f * EfNoise(i * 5 + j)) * rise; TpTri(k0 - Vector3.up * 4.5f, k0 + Vector3.up * 4.5f, k1, TpFoam.WithAlpha(al)); float v = Mathf.Lerp(v0, v1, j * 0.5f + 0.2f); Vector3 q = at(v, 1f), h = at(v, 0.86f); Vector3 w = (q - h).normalized; TpTri(q - Vector3.up * 3.5f, q + Vector3.up * 3.5f, q + w * (10f + 5f * EfNoise(i * 2 + j)) + new Vector3(5f, 0f, -3f), TpFoam.WithAlpha(al)); }
                }
                EfEnd();
            }
            if (!glow)
            {
                EfBegin(o + new V2(x, 0f), 60f); for (int i = 0; i < 44; i++) { float v = Mathf.Repeat(t * 2.2f + i * 0.618f, 1f), y = EfNoise(i * 3); TesPetal(Tv(o + new V2(x + 6f + 60f * v, 100f * y), (1f - y * y) * 112f * rise * (1f - v * v) * (1f - 0.7f * fall) + 8f), i + 9f * t, 3.5f + 2.5f * Mathf.Abs(EfNoise(i)), (i % 4 == 0 ? Game.TtWind : TpFoam).WithAlpha(al * (1f - v))); } for (int i = 0; i < 22; i++) { float v = Mathf.Repeat(t * 1.7f + i * 0.381f, 1f); TesPetal(Tv(o + new V2(x - 60f + 90f * v, 96f * EfNoise(i * 7)), 30f + 84f * v), i + 8f * t, 4.6f, TesPink(i).WithAlpha(al * (1f - v))); } EfEnd();
                if (crash > -0.02f) { V2 c = o + new V2(196f, 0f); TesDust(c, crash + 0.02f, 1.3f, 120f); TesBurst(c, crash + 0.02f, 34, 120f, 80f, 0.6f, 11); EfBegin(c, 20f); for (int i = 0; i < 40; i++) { float v = (crash + 0.02f) / (0.45f + 0.1f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + new V2(70f * EfNoise(i * 3) + 50f * v, 104f * EfNoise(i * 5)); TesPetal(Tv(q, 8f + 170f * v * (1f - v) * (0.6f + Mathf.Abs(EfNoise(i * 7)))), i + 9f * t, 6f, (i % 3 == 0 ? Game.TtWind : TpFoam).WithAlpha(1f - v)); } EfEnd(); }
            }
            if (crash >= 0f && crash < 0.4f) { float u = crash / 0.4f; V2 c = o + new V2(196f, 0f); EfBegin(c, 8f); EfWave(c, 124f * TesOut(u), (glow ? 44f : 34f) * (1f - u), Game.TtWind.WithAlpha((glow ? 0.35f : 0.75f) * (1f - u))); if (!glow) EfWave(c, 120f * TesOut(u), 12f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd(); }
        }

        public void TpMoon(V2 o, float t, bool glow)
        {
            if (t < 0.08f || t > 1.9f) return; V2 c = o + new V2(TesMocks.MoX, -34f); Vector3 R3 = new Vector3(1f, 0f, 0f), U3 = new Vector3(pvUp.x, pvUp.y, pvUp.z), m = Tv(c, 66f); const float R = 78f; float cut = t - TesMocks.MoCut, draw = TesMocks.Soft((t - 0.08f) / 0.32f), fill = TesMocks.Soft((t - 0.32f) / 0.14f), gone = Mathf.Clamp01((cut - 0.28f) / 0.3f), al = 1f - gone; const float slash = 0.42f; Vector3 L3 = R3 * Mathf.Cos(slash) + U3 * Mathf.Sin(slash), N3 = U3 * Mathf.Cos(slash) - R3 * Mathf.Sin(slash);
            if (al > 0.01f)
            {
                EfBegin(c, 84f); float part = cut > 0f ? TesOut(cut / 0.3f) : 0f; const int n = 30;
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
                    if (!glow && fill > 0f) { for (int k = 0; k < 4; k++) { float rr = new[] { 0.5f, 0.6f, 0.34f, 0.74f }[k], gg = new[] { 0.9f, 2.2f, 1.6f, 1.5f }[k] * h, s = new[] { 15f, 11f, 9f, 7f }[k]; Vector3 q = at(rr, gg); const int z = 14; for (int i = 0; i < z; i++) { Vector3 e0 = q + (R3 * Mathf.Cos(MathX.Tau * i / z) + U3 * Mathf.Sin(MathX.Tau * i / z)) * s, e1 = q + (R3 * Mathf.Cos(MathX.Tau * (i + 1f) / z) + U3 * Mathf.Sin(MathX.Tau * (i + 1f) / z)) * s; Rgba g = Game.TtPaper.Mix(TpInk, 0.18f).WithAlpha(0.7f * fill * al); TmStrip(q, e0, e1, q, g, g.WithAlpha(0.45f * fill * al), g.WithAlpha(0.45f * fill * al), g); } } if (cut > 0f) EfBar(at(1f, 0f), at(1f, h * MathX.Pi), 3f, 3f, Game.TtSun.WithAlpha(al), Game.TtSun.WithAlpha(al)); }
                }
                EfEnd();
            }
            if (cut > -0.03f && cut < 0.24f) { float f = 1f - Mathf.Clamp01(cut / 0.24f), g = TesOut((cut + 0.03f) / 0.07f); EfBegin(c + new V2(0f, 30f), 60f); Vector3 e = L3 * (150f * g); TesLens(m - e, m + e, (glow ? 34f : 16f) * f, Game.TtSun.Mix(Game.TtPetal, 0.3f).WithAlpha((glow ? 0.5f : 0.9f) * f)); if (!glow) TesLens(m - e, m + e, 7f * f, Rgba.White.WithAlpha(f)); EfEnd(); }
            float hit = cut - 0.14f; V2 x = o + new V2(TesMocks.MoX, 0f); if (hit >= 0f && hit < 0.4f) { float u = hit / 0.4f; EfBegin(x, 8f); EfWave(x, 152f * TesOut(u), (glow ? 54f : 44f) * (1f - u), Game.TtPaper.WithAlpha((glow ? 0.35f : 0.75f) * (1f - u))); if (!glow) EfWave(x, 148f * TesOut(u), 14f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd(); }
            if (!glow) { TesDust(x, hit, 1.5f, 124f); TesBurst(x, hit, 46, 150f, 84f, 0.75f, 9); if (gone > 0f) { EfBegin(c, 84f); for (int i = 0; i < 60; i++) { float v = (cut - 0.28f) / 0.6f; if (v >= 1f) break; float r = R * Mathf.Sqrt(Mathf.Abs(EfNoise(i * 3))); Vector3 q = m + (R3 * Mathf.Cos(i * 2.4f) + U3 * Mathf.Sin(i * 2.4f)) * (r * (1f + 0.5f * v)) - Vector3.forward * (70f * v * v); TesPetal(q, i + 7f * t, 5.5f, (i % 2 == 0 ? Game.TtPaper : TesPink(i)).WithAlpha(1f - v)); } EfEnd(); } }
        }
    }
}
