using System; using System.Collections.Generic; using System.Linq; using System.Text; using Arena; using UnityEngine;
// The abilities found as cards in a run, reworked, two ways each (Docs/CardAbilityRework.md). They play on the Healer Soldier mockups' stage (ShotHealMock.cs) and healmock.sh runs them by id. Here: the pieces they share.
// The moves: ShotCardPlain.cs (Blink, Overdrive, Shockwave, Starburst, Turret), ShotCardBossA.cs and ShotCardBossB.cs (the nine from bosses). Preview only: the game has nothing of it.
namespace Arena
{
    public static partial class HealMocks
    {
        static HealMock Card(string id) => CardPlain(id) ?? CardBossA(id) ?? CardBossB(id);

        /// A clip from whole poses, one a string: "<time> h 9 9 24;n 6;c 3" (KatanaMoves.cs has the letters). What a pose leaves out runs on to the next that has it.
        static ArenaApp.KtClip P(params string[] poses)
        {
            var ch = new SortedDictionary<char, StringBuilder>();
            foreach (var s in poses) { int i = s.IndexOf(' '); string t = s.Substring(0, i); foreach (var q in s.Substring(i + 1).Split(';')) { string c = q.Trim(); if (c.Length == 0) continue; if (!ch.TryGetValue(c[0], out var b)) ch[c[0]] = b = new StringBuilder(); else b.Append(','); b.Append(t + " " + c.Substring(1).Trim()); } }
            return C(string.Join("|", ch.Select(k => k.Key + " " + k.Value).ToArray()));
        }
        internal const string Armed = "h 9 9 24;b -4 -2;g 1;l 20 -4 26;n 6;c 3;w 14;s 0;u 0;p 0;y 0;R -8 8 0;L 8 -7 0", Loose = "g 0;b 0 0;w 0;s 0;u 0;p 0;y 0";
        static HealMock Stage(float len, float zoom, float x, float y = -8f) { var h = new HealMock { Caster = Role.Dps }; h.M.Len = len; h.M.Zoom = zoom; h.M.Look = new V2(x, y); h.Gun = t => true; return h; }
        static void Foes(HealMock h, params float[] xy) { for (int i = 0; i + 1 < xy.Length; i += 2) Foe(h, xy[i], xy[i + 1]); }
        static Vector3 Polar(float g, float r, float z = 0f) => V(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static Func<float, string> Say(params object[] k) => t => { string s = ""; for (int i = 0; i < k.Length; i += 2) if (t >= Convert.ToSingle(k[i])) s = (string)k[i + 1]; return s; };
        /// Enemy shots in flight: where each is at `t`, and when it goes (99: never).
        internal struct Shots_ { public Vector3 A, D; public float End; public Vector3 At(float t) => A + D * t; }
        static List<Shots_> Volley(int n, Vector3 to, float r0, float speed, float from, float wide, int seed) { var l = new List<Shots_>(); for (int i = 0; i < n; i++) { float g = from + wide * ((i + 0.5f) / n - 0.5f) + 0.06f * (Rnd(seed + i * 3) - 0.5f), r = r0 * (0.72f + 0.5f * Rnd(seed + i * 7)); l.Add(new Shots_ { A = to + Polar(g, r, 20f), D = Polar(g + MathX.Pi, speed), End = 99f }); } return l; }
        static void DrawShots(ArenaApp app, List<Shots_> l, float t, bool glow, Rgba pop) { foreach (var s in l) { if (t < s.End) app.CzOrb(s.At(t), s.D, glow); else app.CzPop(s.At(s.End), ArenaApp.Age(s.End), pop, glow); } }
    }

    public partial class ArenaApp
    {
        public static readonly Rgba CzVolt = new Rgba(0.45f, 0.82f, 1f), CzViolet = new Rgba(0.68f, 0.45f, 1f), CzLilac = new Rgba(0.93f, 0.78f, 1f), CzHoney = new Rgba(1f, 0.66f, 0.12f), CzBone = new Rgba(0.9f, 0.87f, 0.76f), CzSoul = new Rgba(0.35f, 1f, 0.72f), CzBile = new Rgba(0.66f, 0.95f, 0.2f),
            CzRose = new Rgba(1f, 0.3f, 0.5f), CzBlue = new Rgba(0.4f, 0.65f, 1f), CzStone = new Rgba(0.56f, 0.47f, 0.37f), CzLava = new Rgba(1f, 0.45f, 0.1f), CzNight = new Rgba(0.03f, 0.02f, 0.07f), CzCrimson = new Rgba(0.95f, 0.12f, 0.22f), CzBrass = new Rgba(0.95f, 0.72f, 0.3f), CzSteel = new Rgba(0.62f, 0.67f, 0.74f);

        /// An enemy's shot, and one put out.
        internal void CzOrb(Vector3 px, Vector3 go, bool glow) { Vector3 p = LkAt(px); EfBegin(Hq2(p), p.z); if (glow) EfPuff(Hq2(p), p.z, 12f, MmShotC.WithAlpha(0.45f)); else { Vector3 d = go.normalized; EfStick(p - d * 15f, p, 0.4f, 5.6f, MmShotC.WithAlpha(0f), MmShotC.WithAlpha(0.7f)); RoDisc(p, 5.2f, new Rgba(1f, 0.95f, 0.95f), MmShotC.Mix(Rgba.White, 0.25f), MmShotC); } EfEnd(); }
        internal void CzPop(Vector3 px, float a, Rgba col, bool glow) { if (a < 0f || a > 0.3f) return; HqFlash(px, a, 9f, new Vector3(0f, 0.5f, 0.8f), col, glow); if (!glow) HqSparks(px, a, 0.3f, 5, 70f, 60f, col, (int)px.x + (int)px.y * 7, 0f, MathX.Pi, 1.8f); }
        /// A wave standing round `px`, rolling out to `r` in `life` s.
        internal void CzWave(Vector3 px, float a, float r, float life, float tall, Rgba col, float k, bool glow)
        {
            if (a < 0f || a >= life) return; V2 c = Hq2(LkAt(px)); float u = a / life, f = 1f - u, q = 8f + (r - 8f) * KnUp(u); EfBegin(c, 6f); if (glow) { EfWave(c, q, tall * f + 6f, col.WithAlpha(0.45f * f * k)); EfEnd(); return; }
            EfDown(); Circle(c, q, col.WithAlpha(0.1f * f * k), 52); EfUp(); EfWave(c, q, tall * f + 3f, col.WithAlpha(0.85f * f * k), 52); EfWave(c, q * 0.97f, tall * 0.42f * f + 2f, Rgba.White.Mix(col, 0.25f).WithAlpha(f * k), 52); EfEnd();
        }
        /// A stroke through the air from way(0) to its head at way(1): thin at its tail.
        internal void CzStroke(Func<float, Vector3> way, float w, Rgba col, float k, bool glow, int n = 22, float heart = 0.4f)
        {
            if (k <= 0.02f) return; EfAir(26f); Vector3 p = LkAt(way(0f)); for (int i = 1; i <= n; i++) { float u = i / (float)n, v = (i - 1f) / n; Vector3 q = LkAt(way(u)); if (glow) { if (i % 2 == 0) EfPuff(Hq2(q), q.z, w * 1.5f * u + 2f, col.WithAlpha(0.3f * u * k)); } else { EfStick(p, q, w * v, w * u, col.WithAlpha(0.85f * v * k), col.WithAlpha(0.85f * u * k)); if (heart > 0f) EfStick(p, q, w * heart * v, w * heart * u, Rgba.White.Mix(col, 0.12f).WithAlpha(v * k), Rgba.White.Mix(col, 0.12f).WithAlpha(u * k)); } p = q; } EfEnd();
        }
        /// A cut left in the air at `px`, `len` long, lying along `g` (facing the camera): there at once, then thinning away.
        internal void CzCut(Vector3 px, float a, float len, float g, float w, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.32f) return; float u = a / 0.32f, f = 1f - u, l = len * (0.55f + 0.45f * KnUp(Mathf.Min(1f, a / 0.06f))); Vector3 c = LkAt(px), d = RoFace(g); EfBegin(Hq2(c), c.z); if (glow) { for (int i = -2; i <= 2; i++) { Vector3 q = c + d * (l * i / 5f); EfPuff(Hq2(q), Mathf.Max(1f, q.z), w * 2.4f * f + 2f, col.WithAlpha(0.45f * f)); } EfEnd(); return; }
            for (int s = -1; s <= 1; s += 2) { EfStick(c, c + d * (s * l * 0.5f), w * f, 0.3f, col.WithAlpha(f), col.WithAlpha(0.2f * f)); EfStick(c, c + d * (s * l * 0.42f), w * 0.45f * f, 0.2f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0.3f * f)); } EfEnd();
        }
        /// A shade over the floor out to `r`.
        internal void CzShade(Vector3 px, float r, Rgba col, float k) { if (k <= 0.01f || r < 2f) return; V2 c = Hq2(LkAt(px)); EfBegin(c, 2f); EfDown(); Circle(c, r, col.WithAlpha(k), 64); EfUp(); EfEnd(); }
        /// Spent cases thrown out to the right of somebody firing since `t0` every `every` s.
        internal void CzCases(Func<float, Vector3> from, float side, float t0, float t1, float every) { int n = (int)((Mathf.Min(LkT, t1) - t0) / every); EfAir(20f); for (int i = Mathf.Max(0, n - 22); i <= n; i++) { float q = t0 + i * every, a = LkT - q; if (a < 0f || a > 0.7f || q > t1) continue; Vector3 s = LkAt(from(q)); float sp = 46f + 26f * EfNoise(i * 3), z = s.z + 88f * a - 330f * a * a; if (z < 1f) z = 1f; Vector3 p = new Vector3(s.x - 14f * a * (1f + EfNoise(i * 5)), s.y + side * sp * a, z), d = new Vector3(Mathf.Cos(a * 24f + i), 0f, Mathf.Sin(a * 24f + i)) * 2.1f; EfStick(p - d, p + d, 2f, 2f, CzBrass.WithAlpha(1f - a / 0.7f), CzBrass.WithAlpha(1f - a / 0.7f)); } EfEnd(); }
        /// The figure of it, drawn again elsewhere as a shade of light: at `at`, looking along `aim`, as it stands at `t` in its clip.
        internal void CzDouble(int id, Vector3 at, float aim, float t, float alpha, Action more = null)
        {
            if (alpha <= 0.03f) return; var m = HqNow.M; var b = m.Base; var a = HqNow.Aim; var g = HqNow.Gone; float lt = LkT; m.Base = q => at; HqNow.Aim = q => aim; HqNow.Gone = q => false; LkT = t;
            foreach (var q in game.Players.Values) if (HqWho.TryGetValue(q.Id, out int w) && w == 0) HqFigure(q, q.Def.BodyR, LkReal, alpha, 0.0001f, 20 + id); more?.Invoke();
            m.Base = b; HqNow.Aim = a; HqNow.Gone = g; LkT = lt;
        }
        /// Floor slabs thrown up in a ring `r` px round `px`, `up` 0-1 how far they stand.
        internal void CzSlabs(int id, Vector3 px, float r, float up, int n, float size, Rgba lit) => HqThing(id, px, 0f, 1f, r + 40f, () =>
        {
            for (int i = 0; i < n; i++)
            {
                float g = (i + 0.5f * (id & 1)) * MathX.Tau / n + 0.05f * EfNoise(id + i), k = up * (0.75f + 0.35f * HealMocks.Rnd(id + i * 3)), tip = 0.95f * k; if (k < 0.04f) continue; Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), s = new Vector3(-o.y, o.x, 0f), x = o * Mathf.Cos(tip) + Vector3.forward * Mathf.Sin(tip), z = Vector3.Cross(x, s); float w = Mathf.Min(size, r * MathX.Pi / n * 0.9f);
                Vector3 c = o * r + Vector3.forward * (size * 0.75f * k); MsBox(c, x, s, z, new Vector3(size * 0.62f, w, 2.4f), 0.5f, new Rgba(0.2f, 0.23f, 0.29f)); MsBox(c - z * 1.6f, x, s, z, new Vector3(size * 0.56f, w * 0.9f, 1.4f), 0.3f, lit);
            }
        }, 1f, 0f, lit);
        /// A model of the game's own, its parts hung by `hang`.
        internal void CzModel(int id, string name, Vector3 at, float face, float size, float tall, Action hang, float alpha = 1f, float white = 0f, Rgba? edge = null) => HqThing(id, at, face, size, tall, () => { if (BmAb(name)) hang(); }, alpha, white, edge);
    }
}
