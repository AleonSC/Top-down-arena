using UnityEngine;

namespace Arena
{
    /// The Twin Reapers' arena in the 3D view: their chapel at twilight (the owner's pick, Dec 24; the mockup: Tools/Blender/ArenaMockup,
    /// `LOOK=cathedral`). Dressed stone between half columns, stained glass lit from behind, niches of candles, banners; slate on the tops and the
    /// floor, the outer walls in iron cresting, a moon and a sun in brass in the middle, reliquary chests for crates (heavy ones: stone tombs).
    /// West of the middle is Dusk's, in rose under the moon; east of it Dawn's, in blue under the sun: the sides the two take in their fight.
    public partial class ArenaApp
    {
        sealed class CathedralTheme : ArTheme
        {
            const float GlassShare = 0.44f, ShrineShare = 0.16f, BannerShare = 0.16f, SignShare = 0.09f;  // of whole panels; of the floor's slabs
            const float LampEvery = 216f, LampRun = 100f, ArmZ = 38.4f, ArmOut = 8f;
            const float FootOut = 2.6f, FootIn = 0.4f, FootHigh = 8.4f, LedgeOut = 3.2f, LedgeLow = 62.6f, LedgeHigh = 70.4f, CopeIn = 4.6f;
            const float ColumnHalf = 5.5f, ColumnLow = 7f, ColumnHigh = 60f;
            const float RimRun = 108f, CrestHigh = 17f, ClusterShare = 0.07f;
            const float RoundelR = 108f;
            static readonly string[] Bricks = { "brick0", "brick1", "brick2" }, Lids = { "lid0", "lid1", "lid2", "lid3" }, Tapers = { "taper0", "taper1", "taper2" }, Clusters = { "cluster0", "cluster1", "cluster2" };
            static readonly string[] Glass = { "glass0_moon", "glass1_moon", "glass0_sun", "glass1_sun" };
            static readonly Color Iron = new Color(0.15f, 0.14f, 0.17f), Stone = new Color(0.50f, 0.465f, 0.51f), Brass = new Color(0.50f, 0.40f, 0.26f, 0.9f), Tallow = new Color(0.95f, 0.84f, 0.62f);
            static readonly Color Shine = new Color(0.64f, 0.64f, 0.64f, 1f), Flame = new Color(0.58f, 0.55f, 0.48f, 1f);  // (lit by themselves; a half is as they were made)
            static readonly Color Rose = new Color(0.44f, 0.11f, 0.22f), Blue = new Color(0.13f, 0.21f, 0.50f), Candle = new Color(0.62f, 0.38f, 0.16f);
            static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            enum Dress { None, Glass, Shrine, Banner }

            public CathedralTheme()
            {
                Kit = "Cathedral";
                Slabs = new[] { "slate0", "slate1", "slate2", "slate3", "slate4", "slate5", "slate6", "slate7", "slate8", "slate9" };
                Tops = Lids;
                South = new Color(0.72f, 0.68f, 0.78f);
                West = new Color(0.64f, 0.60f, 0.70f);
                East = new Color(0.54f, 0.51f, 0.61f);
                North = new Color(0.49f, 0.46f, 0.56f);
                Up = new Color(0.78f, 0.75f, 0.86f);
                Floor = new Color(0.66f, 0.65f, 0.76f);
                LampLight = new Color(0.86f, 0.53f, 0.26f);
                LampReach = 190f;
                LampZ = 50f;
                Beyond = new Color(0.055f, 0.048f, 0.072f);
            }

            bool Dusk(float x) => x < Middle.X;
            string Sided(string of, float x) => of + (Dusk(x) ? "_moon" : "_sun");

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// What a whole panel from `s` bears.
            static Dress On(ArRun r, float s)
            {
                if (s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return Dress.None;  // (what's left over at an end)
                var at = r.At(s + ArHalf, 0f);
                float d = ArDice(at.x, at.y, 3);
                return d < GlassShare ? Dress.Glass : d < GlassShare + ShrineShare ? Dress.Shrine : d > 1f - BannerShare ? Dress.Banner : Dress.None;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var on = whole ? On(r, s) : Dress.None;
                var at = r.At(s + w * 0.5f, 0f);
                return on == Dress.Glass ? "openings" : on == Dress.Shrine ? "recess" : ArOneOf(Bricks, at.x, at.y, 4);
            }

            /// How a moulding ends at a run's end: 1 it goes round an outer corner, -1 into an inner one, 0 the wall goes on.
            static float Turn(ArenaApp a, ArRun r, bool start)
            {
                float s = start ? -3f : r.Len + 3f;
                Vector3 past = r.At(s, 0f, 3f), under = r.At(s, 0f, -3f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// Lit by itself.
            static ArQuad Lit(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = c;
                return q;
            }

            /// A picture `w` wide and z0..z1 high round `mid` on the wall, `off` it: what of it lies in s0..s1.
            static ArQuad Hung(ArenaApp a, string pic, ArRun r, float mid, float w, float z0, float z1, float off, float s0, float s1)
            {
                float a0 = Mathf.Max(s0, mid - w * 0.5f), a1 = Mathf.Min(s1, mid + w * 0.5f);
                return a.ArOf(pic, r.At(a0, z0, off), r.At(a1, z0, off), r.At(a1, z1, off), r.At(a0, z1, off), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, (a0 - mid) / w + 0.5f, 0f, (a1 - mid) / w + 0.5f, 1f);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                float at = Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First, mid = at + ArHalf, x = r.At(mid, 0f).x;
                // what the panel bears
                switch (On(r, at))
                {
                    case Dress.Glass:
                        float c = s0 < mid - 1f ? mid - 15f : mid + 15f;
                        var place = r.At(c, 0f);
                        p.Quads.Add(Lit(Hung(a, Glass[(Dusk(x) ? 0 : 2) + (ArDice(place.x, place.y, 5) < 0.5f ? 0 : 1)], r, c, 22f, 14f, 55f, 0.1f, s0, s1), Shine));
                        break;
                    case Dress.Shrine:
                        p.Quads.Add(Lit(Hung(a, Sided("shrine", x), r, mid, 28f, 15f, 57f, 0.1f, s0, s1), Shine));
                        break;
                    case Dress.Banner:
                        p.Quads.Add(Hung(a, Sided("banner", x), r, mid, 30f, 15f, 61f, 2.4f, s0, s1));
                        break;
                }
                // the foot and the cornice, standing out from it
                float e0 = s0 < 0.5f ? Turn(a, r, true) : 0f, e1 = s1 > r.Len - 0.5f ? Turn(a, r, false) : 0f, u = ArPart(s0 - r.First, s1 - s0, ArPanel, out float u1);
                p.Quads.Add(a.ArOf("foot", r.At(s0 - e0 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootIn, FootHigh, FootIn), r.At(s0 - e0 * FootIn, FootHigh, FootIn), face, Color.white, u, 0f, u1, 1f));
                p.Quads.Add(a.ArOf("cornice", r.At(s0 - e0 * LedgeOut, LedgeLow, LedgeOut), r.At(s1 + e1 * LedgeOut, LedgeLow, LedgeOut), r.At(s1 + e1 * LedgeOut, LedgeHigh, LedgeOut), r.At(s0 - e0 * LedgeOut, LedgeHigh, LedgeOut),
                    face, Color.white, u, (LedgeLow - 59f) / 13f, u1, (LedgeHigh - 59f) / 13f));
                // half columns on the joints, each side of one with its own panel, so neither is drawn over
                if (Joint(r, s0))
                    Column(a, p, r, s0, 1f);
                if (Joint(r, s1))
                    Column(a, p, r, s1, -1f);
            }

            static bool Joint(ArRun r, float s) => s > 6f && s < r.Len - 6f && Mathf.Abs(Mathf.Repeat(s - r.First + ArHalf, ArPanel) - ArHalf) < 0.5f;

            static void Column(ArenaApp a, ArPiece p, ArRun r, float s, float way)
            {
                float own = (way < 0f ? 1.1f : 0.9f), end = s + way * ColumnHalf;
                Vector3 m0 = r.At(s, ColumnLow, 4f), m1 = r.At(s, ColumnHigh, 4f), e0 = r.At(end, ColumnLow, 0.8f), e1 = r.At(end, ColumnHigh, 0.8f), face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var c = new Color(own, own, own, 1f);
                var q = way < 0f ? a.ArOf("column", e0, m0, m1, e1, face, c, 0f, 0f, 0.5f, 1f) : a.ArOf("column", m0, e0, e1, m1, face, c, 0.5f, 0f, 1f, 1f);
                q.Side = true;
                p.Quads.Add(q);
            }

            /// The light of the glass and the niches; iron brackets of three candles over the joints.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                {
                    var on = On(r, s);
                    if (on == Dress.Glass)
                    {
                        var light = Dusk(r.At(s + ArHalf, 0f).x) ? Rose : Blue;
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, 36f, 14f), Out = r.Out, Light = light, Reach = 160f, Down = 2.6f });
                        a.arPieces.Add(new ArPiece { Mid = r.At(s + ArHalf, 33f, 1f), R = 48f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true, Halo = light.WithAlpha(0.22f), HaloR = 50f });
                    }
                    else if (on == Dress.Shrine)
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, 30f, 12f), Out = r.Out, Light = Candle, Reach = 130f });
                }
                if (r.Len < LampRun)
                    return;
                int n = Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery));
                for (int i = 0; i < n; i++)
                {
                    float s = r.First + Mathf.Round(((i + 0.5f) * r.Len / n - r.First) / ArPanel) * ArPanel;
                    if (s < 14f || s > r.Len - 14f)
                        continue;
                    a.arLamps.Add(new ArLamp { At = r.At(s, LampZ, 14f), Out = r.Out });
                    for (int k = -1; k <= 1; k++)  // (each candle its own piece: the wall beside a joint is drawn after the joint when it's nearer)
                    {
                        float at = s + k * 8f;
                        var p = new ArPiece { Mid = r.At(at, LampZ, ArmOut), R = 24f, Near = 4.5f, Out = r.Out, Solid = true, Glow = k == 0 };
                        if (k == 0)
                            Bar(p, r, s - 0.8f, s + 0.8f, 0f, ArmOut);
                        else
                            Bar(p, r, Mathf.Min(s, at), Mathf.Max(s, at), ArmOut - 0.6f, ArmOut + 0.6f);
                        Vector3 foot = r.At(at, ArmZ - 1.4f, ArmOut);
                        Stand(a, p, ArOneOf(Tapers, foot.x, foot.y, 7), foot, 4f, 22f);
                        a.arPieces.Add(p);
                    }
                }
            }

            /// A thin bar of a bracket: what's seen of it from above, its top and its front.
            static void Bar(ArPiece p, ArRun r, float s0, float s1, float d0, float d1)
            {
                const float lo = ArmZ - 0.7f, hi = ArmZ + 0.7f;
                p.Quads.Add(new ArQuad { A = r.At(s0, hi, d1), B = r.At(s1, hi, d1), C = r.At(s1, hi, d0), D = r.At(s0, hi, d0), Out = Sky, Own = Iron });
                p.Quads.Add(new ArQuad { A = r.At(s0, lo, d1), B = r.At(s1, lo, d1), C = r.At(s1, hi, d1), D = r.At(s0, hi, d1), Out = new Vector3(r.Out.X, r.Out.Y, 0f), Own = Iron });
            }

            /// Candles from `foot` up, turned to the camera.
            static void Stand(ArenaApp a, ArPiece p, string pic, Vector3 foot, float half, float high)
            {
                if (a.pvGpu)
                    p.Wires = new[] { new ArWire { A = foot, B = foot + new Vector3(0f, 0f, high), Half = half, Pic = pic, Col = Flame, U1 = 1f } };
                else
                    a.ArBoxQuads(p.Quads, foot.x - half * 0.4f, foot.y - half * 0.4f, foot.z, foot.x + half * 0.4f, foot.y + half * 0.4f, foot.z + high * 0.6f, Tallow);
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// `t` along the line y = `line` (alongX) or x = `line`.
            static Vector3 Along(bool alongX, float line, float t, float z) => alongX ? new Vector3(t, line, z) : new Vector3(line, t, z);

            /// How a top's edge ends, 2 past its end at `t`: 1 the wall ends there, -1 another stands out from it, 0 it goes on.
            static float Ends(ArenaApp a, bool alongX, float line, float way, float t)
            {
                Vector3 past = Along(alongX, line + 2f * way, t, 0f), under = Along(alongX, line - 2f * way, t, 0f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// The cornice from above, its edge out over the wall's face.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                float e0 = Ends(a, alongX, line, way, from - 2f), e1 = Ends(a, alongX, line, way, to + 2f), i0 = Mathf.Max(0f, e0), i1 = Mathf.Max(0f, e1);
                float u = ArPart(from - (alongX ? ArLatX : ArLatY), to - from, ArPanel, out float u1);
                Vector3 a0 = Along(alongX, line + LedgeOut * way, from - e0 * LedgeOut, LedgeHigh), a1 = Along(alongX, line + LedgeOut * way, to + e1 * LedgeOut, LedgeHigh);
                Vector3 b0 = Along(alongX, line - CopeIn * way, from + i0 * CopeIn, PvWallH + 0.3f), b1 = Along(alongX, line - CopeIn * way, to - i1 * CopeIn, PvWallH + 0.3f);
                bool turned = alongX == way < 0f;  // (left to right as you look at it from outside)
                top.Quads.Add(turned ? a.ArOf("cope", a1, a0, b0, b1, Sky, Color.white, u, 0f, u1, 0.94f) : a.ArOf("cope", a0, a1, b1, b0, Sky, Color.white, u, 0f, u1, 0.94f));
                return true;
            }

            /// Slabs of slate, candles left on them here and there; the cresting where there's no floor behind the wall.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                bool thin = length > 0f;
                top.Quads.RemoveAt(0);
                int n = 0;
                for (float y = y0; y < y1 - 0.5f;)
                {
                    float ny = thin && alongX ? y1 : ArNext(y, y1, ArHalf);
                    for (float x = x0; x < x1 - 0.5f;)
                    {
                        float nx = thin && !alongX ? x1 : ArNext(x, x1, ArHalf), u = 0f, v = 0f, u1 = 1f, v1 = 1f;
                        if (!(thin && !alongX)) u = ArPart(x - ArLatX, nx - x, ArHalf, out u1);
                        if (!(thin && alongX)) v = ArPart(y - ArLatY, ny - y, ArHalf, out v1);
                        const float z = PvWallH;
                        top.Quads.Insert(n++, a.ArOf(ArOneOf(Lids, x, y, 11), new Vector3(x, ny, z), new Vector3(nx, ny, z), new Vector3(nx, y, z), new Vector3(x, y, z), Sky, Color.white, u, 1f - v1, u1, 1f - v));
                        x = nx;
                    }
                    y = ny;
                }
                for (int i = 0; i < 4; i++)  // the cornice's own corner, where two walls meet
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    if (a.ArInWall(cx + sx * 2f, cy + sy * 2f) || !a.ArInWall(cx + sx * 2f, cy - sy * 2f) || !a.ArInWall(cx - sx * 2f, cy + sy * 2f))
                        continue;
                    float ax = Mathf.Min(cx, cx - sx * CopeIn), ay = Mathf.Min(cy, cy - sy * CopeIn), z = PvWallH + 0.3f;
                    top.Quads.Add(a.ArOf("cope", new Vector3(ax, ay + CopeIn, z), new Vector3(ax + CopeIn, ay + CopeIn, z), new Vector3(ax + CopeIn, ay, z), new Vector3(ax, ay, z), Sky, Color.white, 0.1f, 0.45f, 0.16f, 0.94f));
                }
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, off = 44f;
                if (length >= RimRun && (alongX ? !a.ArOnFloor(mx, my - off) || !a.ArOnFloor(mx, my + off) : !a.ArOnFloor(mx - off, my) || !a.ArOnFloor(mx + off, my)))
                {
                    Crest(a, top, x0, y0, x1, y1, alongX);
                    return;
                }
                if (Mathf.Min(x1 - x0, y1 - y0) < 34f || ArDice(x0, y0, 23) > ClusterShare)
                    return;
                a.arLamps.Add(new ArLamp { At = new Vector3(mx, my, PvWallH + 22f), Light = Candle, Reach = 100f });
                var p = new ArPiece { Mid = new Vector3(mx, my, PvWallH + 15f), R = 30f, Near = 4f, Solid = true, Glow = true };
                Stand(a, p, ArOneOf(Clusters, mx, my, 24), new Vector3(mx, my, PvWallH - 1f), 14f, 22f);
                a.arPieces.Add(p);
            }

            /// Iron cresting down the middle of an outer wall, a stone pinnacle on every second slab.
            static void Crest(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX)
            {
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = (alongX ? y0 + y1 : x0 + x1) * 0.5f, first = (alongX ? ArLatX : ArLatY) + ArHalf * 0.5f;
                top.R += 24f;
                for (float s = s0; s < s1 - 0.05f;)  // (the picture begins again at each pinnacle)
                {
                    float next = Mathf.Min(s1, (Mathf.Floor((s - first) / ArPanel + 0.001f) + 1f) * ArPanel + first), from = Mathf.Repeat((s - first) / ArPanel + 0.0005f, 1f), to = Mathf.Min(1f, from + (next - s) / ArPanel);
                    Vector3 l0 = Along(alongX, line, s, PvWallH), r0 = Along(alongX, line, next, PvWallH), l1 = Along(alongX, line, s, PvWallH + CrestHigh), r1 = Along(alongX, line, next, PvWallH + CrestHigh), way = alongX ? new Vector3(0f, 1f, 0f) : new Vector3(-1f, 0f, 0f);
                    top.Quads.Add(a.ArOf("crest", l0, r0, r1, l1, way, Iron, from, 0f, to, 1f));
                    top.Quads.Add(a.ArOf("crest", r0, l0, l1, r1, way * -1f, Iron, to, 0f, from, 1f));
                    s = next;
                }
                float hx = alongX ? (x1 - x0) * 0.5f : 0.8f, hy = alongX ? 0.8f : (y1 - y0) * 0.5f, mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, rail = PvWallH + 9f;  // (its rail from above, for a wall that runs away from you)
                top.Quads.Add(new ArQuad { A = new Vector3(mx - hx, my + hy, rail), B = new Vector3(mx + hx, my + hy, rail), C = new Vector3(mx + hx, my - hy, rail), D = new Vector3(mx - hx, my - hy, rail), Out = Sky, Own = Iron });
                float at = Mathf.Ceil((s0 - first) / ArPanel - 0.001f) * ArPanel + first;
                if (at < s0 + 7f || at > s1 - 7f)
                    return;
                var c = Along(alongX, line, at, 0f);
                a.ArBoxQuads(top.Quads, c.x - 5f, c.y - 5f, PvWallH, c.x + 5f, c.y + 5f, PvWallH + 7f, Stone);
                a.ArBoxQuads(top.Quads, c.x - 6f, c.y - 6f, PvWallH + 7f, c.x + 6f, c.y + 6f, PvWallH + 9f, Stone);
                Spire(top, c, 4.6f, PvWallH + 9f, 1.5f, PvWallH + 21f);
                Spire(top, c, 2.3f, PvWallH + 21f, 0f, PvWallH + 27f);
            }

            /// Four sides leaning in from `r0` at z0 to `r1` at z1.
            static void Spire(ArPiece top, Vector3 c, float r0, float z0, float r1, float z1)
            {
                for (int i = 0; i < 4; i++)
                {
                    float ox = i == 0 ? 0f : i == 1 ? 1f : i == 2 ? 0f : -1f, oy = i == 0 ? 1f : i == 1 ? 0f : i == 2 ? -1f : 0f;  // (south, east, north, west)
                    float tx = oy, ty = -ox;  // (left to right as you look at it)
                    top.Quads.Add(new ArQuad { A = new Vector3(c.x + (ox - tx) * r0, c.y + (oy - ty) * r0, z0), B = new Vector3(c.x + (ox + tx) * r0, c.y + (oy + ty) * r0, z0),
                        C = new Vector3(c.x + (ox + tx) * r1, c.y + (oy + ty) * r1, z1), D = new Vector3(c.x + (ox - tx) * r1, c.y + (oy - ty) * r1, z1), Out = new Vector3(ox, oy, 0f), Own = Stone });
                }
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            /// Now and then the side's sign, worn into a slab.
            public override string Rare(float x, float y, float dice) => dice < SignShare ? Sided("slate", x) : null;

            /// The moon and the sun in brass, as near the middle as there's room.
            public override void DressFloor(ArenaApp a)
            {
                float bx = 0f, by = 0f, best = 320f;
                for (int j = -8; j <= 8; j++)
                    for (int i = -8; i <= 8; i++)
                    {
                        float x = Middle.X + i * ArHalf, y = Middle.Y + j * ArHalf, far = Mathf.Sqrt(i * i + j * j) * ArHalf;
                        if (far < best && Clear(a, x, y)) { best = far; bx = x; by = y; }
                    }
                if (best >= 320f)
                    return;
                var p = new ArPiece { Mid = new Vector3(bx, by, 0f), R = RoundelR * 1.42f };
                for (int j = 0; j < 6; j++)
                    for (int i = 0; i < 6; i++)  // (in squares: the lamps' light falls off across it)
                    {
                        float x = bx - RoundelR + i * ArHalf, y = by - RoundelR + j * ArHalf;
                        p.Quads.Add(a.ArOf("roundel", new Vector3(x, y + ArHalf, 0f), new Vector3(x + ArHalf, y + ArHalf, 0f), new Vector3(x + ArHalf, y, 0f), new Vector3(x, y, 0f), Sky, Brass, i / 6f, 1f - (j + 1) / 6f, (i + 1) / 6f, 1f - j / 6f));
                    }
                a.arPaint.Add(p);
            }

            static bool Clear(ArenaApp a, float x, float y)
            {
                for (int i = 0; i < 3; i++)
                {
                    float w = i == 0 ? RoundelR : i == 1 ? RoundelR * 0.71f : RoundelR * 0.4f, h = i == 0 ? RoundelR * 0.4f : i == 1 ? RoundelR * 0.71f : RoundelR;
                    if (!a.ArFree(x - w, y - h, x + w, y + h))
                        return false;
                }
                return true;
            }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = Sided(heavy ? "tombtop" : "chesttop", p.Pos.X);
                side = Sided(heavy ? "tombside" : "chestside", p.Pos.X);
                h = heavy ? 34f : 33f;
            }
        }
    }
}
