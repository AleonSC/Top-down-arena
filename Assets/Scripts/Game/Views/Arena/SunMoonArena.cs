using UnityEngine;

namespace Arena
{
    /// The Eclipse's arena in the 3D view: the Penumbral Court's sun and moon temple (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup,
    /// `LOOK=temple`). North of the middle is the sun's half, limestone and gold with fire in its bowls; south of it the moon's, basalt, silver and pale
    /// fire. Carved suns, winged discs and writing between reeds bound into half columns, under a hollow cornice; gilded lines and small signs on the
    /// tops, obelisks and stepped stones round the rim, a dial in the middle of dark flags with its hours running out over the floor, sundials for crates
    /// (heavy ones: altars). On every sign the moon stands over the sun as far as the place is from the middle: clear of it at the sides, over it at the hub.
    public partial class ArenaApp
    {
        sealed class SunMoonTheme : ArTheme
        {
            const float SignShare = 0.34f, WingShare = 0.16f, WrittenShare = 0.20f;  // of whole panels with no bowl on them; the rest are great blocks
            const float LampEvery = 216f, LampRun = 100f, BowlOut = 10f, BowlLow = 25f, BowlHigh = 60f, BowlHalf = 10f;
            const float FootOut = 3.4f, FootIn = 0.4f, FootHigh = 7.6f;
            const float HollowOut = 0.6f, HollowLow = 55.6f, LipOut = 4.9f, LipLow = 68.2f, LipHigh = 71.8f, CopeIn = 3f;
            const float ReedHalf = 5.5f, ReedLow = 7f, ReedHigh = 56f;
            const float SunR = 12.2f, SunEdge = 13.6f, MoonEdge = 13f, SignHalf = 13.6f;  // the sign as it's drawn (sunmoon.py, sign): its sun, and how far the picture goes past its two discs
            const float RailOff = 9f, RailEnd = 8f, RailRun = 72f;
            const float DialR = 124f, RingIn = 236f, RingOut = 266f;
            const int Hours = 48;
            static readonly float[] Steps = { 0f, 0.38f, 0.68f, 1f, 1.35f };  // how far the moon stands from the sun, in its radii (sunmoon.py)
            static readonly string[][] Signs = Both("sign", 5), Blocks = Both("block", 3), Written = Both("written", 2), Lids = Both("lid", 3), Bowls = Both("bowl", 2);
            static readonly string[] Wanes = { "wane0", "wane1", "wane2", "wane3", "wane4", "wane5", "wane6", "wane7", "wane8", "wane9", "wane10", "wane11" };
            static readonly Color[] Leaf = { new Color(0.84f, 0.56f, 0.28f), new Color(0.70f, 0.75f, 0.86f) }, Trim = { new Color(0.62f, 0.52f, 0.39f), new Color(0.29f, 0.30f, 0.38f) };
            static readonly Color[] Fire = { new Color(1.00f, 0.62f, 0.42f), new Color(0.53f, 0.66f, 0.98f) }, Shine = { new Color(0.52f, 0.38f, 0.28f), new Color(0.42f, 0.50f, 0.66f) };
            static readonly Color[] Glow = { new Color(0.42f, 0.41f, 0.44f, 1f), new Color(0.55f, 0.58f, 0.62f, 1f) };  // lit by itself; a half is as it was made
            static readonly Color[] Lid = { Color.white, new Color(1.25f, 1.27f, 1.30f, 1f) };                           // (the basalt's tops: paler than its walls)
            static readonly Color Gilt = new Color(0.54f, 0.43f, 0.27f, 0.85f), Dark = new Color(0.12f, 0.115f, 0.14f);

            enum Dress { None, Sign, Wings, Written, Bowl }

            public SunMoonTheme()
            {
                Kit = "SunMoon";
                EaveLow = HollowLow; EaveOut = 2.4f; FootStands = FootOut;
                Slabs = new[] { "flag0", "flag1", "flag2", "flag3", "flag4", "flag5", "flag6", "flag7", "flag8", "flag9" };
                South = new Color(0.72f, 0.70f, 0.59f);
                West = new Color(0.64f, 0.62f, 0.53f);
                East = new Color(0.35f, 0.31f, 0.22f);
                North = new Color(0.32f, 0.29f, 0.21f);
                Up = new Color(0.91f, 0.95f, 0.99f);
                Floor = new Color(1.02f, 1.00f, 1.00f);
                LampLight = Fire[0];
                LampReach = 200f;
                LampZ = 54f;
                Beyond = new Color(0.050f, 0.044f, 0.056f);
               
                for (int i = 0; i < 3; i++) { Tints["lid" + i + "_sun"] = new Color(0.98f, 1f, 1.12f); Tints["lid" + i + "_moon"] = new Color(1f, 0.97f, 0.87f); }
                foreach (var gold in new[] { "cope_sun", "cornice_sun", "rail_sun", "wings_sun", "bezel_sun" })
                    Tints[gold] = new Color(0.95f, 0.95f, 1.02f);
                Tints["cope_moon"] = Tints["cornice_moon"] = new Color(1f, 0.98f, 0.88f);
                Tints["standtop_sun"] = Tints["altartop_sun"] = new Color(0.83f, 0.87f, 1.05f);
                Tints["standside_moon"] = Tints["altarside_moon"] = new Color(1.4f, 1.45f, 1.42f);
            }

            /// The names of a piece's sorts, the sun's and the moon's.
            static string[][] Both(string of, int n)
            {
                var both = new[] { new string[n], new string[n] };
                for (int i = 0; i < n; i++) { both[0][i] = of + i + "_sun"; both[1][i] = of + i + "_moon"; }
                return both;
            }

            /// 0: the sun's half; 1: the moon's.
            int Half(float y) => y < Middle.Y ? 0 : 1;
            string Sided(string of, float y) => of + (y < Middle.Y ? "_sun" : "_moon");

            // --- The sign ---------------------------------------------------------------------------------------------------------------------

            /// How far the moon stands from the sun at x, in the sun's radii: to its right before the middle, to its left after it.
            float Off(float x) => Mathf.Clamp((Middle.X - x) / Mathf.Max(1f, Wide) * 1.33f, -1.35f, 1.35f);

            static int Step(float off)
            {
                int k = 0;
                for (int i = 1; i < Steps.Length; i++)
                    if (Mathf.Abs(Mathf.Abs(off) - Steps[i]) < Mathf.Abs(Mathf.Abs(off) - Steps[k])) k = i;
                return k;
            }

            /// The sign's picture for `off`, how wide it is and where its middle lies from the sun's.
            static string Sign(int half, float off, out float w, out float mid)
            {
                int k = Step(off);
                w = SunEdge + Steps[k] * SunR + MoonEdge;
                mid = (w * 0.5f - SunEdge) * (off < 0f ? -1f : 1f);
                return Signs[half][k];
            }

            /// The sign lying at x, y, z, its sun `r` round.
            ArQuad Lying(ArenaApp a, float x, float y, float z, float r, Color own)
            {
                float off = Off(x), k = r / SunR;
                string pic = Sign(Half(y), off, out float w, out float mid);
                float x0 = x + (mid - w * 0.5f) * k, x1 = x0 + w * k, h = SignHalf * k;
                return a.ArOf(pic, new Vector3(x0, y + h, z), new Vector3(x1, y + h, z), new Vector3(x1, y - h, z), new Vector3(x0, y - h, z), Sky, own, off < 0f ? 1f : 0f, 0f, off < 0f ? 0f : 1f, 1f);
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            static int Lamps(ArRun r) => r.Len < LampRun ? 0 : Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery));

            /// Where the panel begins that a run's nth bowl hangs on.
            static float LampPanel(ArRun r, int i)
            {
                int whole = (int)((r.Len - r.First + 0.1f) / ArPanel);
                return r.First + Mathf.Clamp(Mathf.Floor(((i + 0.5f) * r.Len / Lamps(r) - r.First) / ArPanel), 0, whole - 1) * ArPanel;
            }

            /// What a whole panel from `s` bears.
            static Dress On(ArRun r, float s)
            {
                if (s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return Dress.None;  // (what's left over at an end)
                for (int i = Lamps(r) - 1; i >= 0; i--)
                    if (Mathf.Abs(LampPanel(r, i) - s) < 1f)
                        return Dress.Bowl;
                var at = r.At(s + ArHalf, 0f);
                float d = ArDice(at.x, at.y, 3);
                return d < SignShare ? Dress.Sign : d < SignShare + WingShare ? Dress.Wings : d < SignShare + WingShare + WrittenShare ? Dress.Written : Dress.None;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var on = whole ? On(r, s) : Dress.None;
                var at = r.At(s + w * 0.5f, 0f);
                return on == Dress.Sign ? Sided("bezel", at.y) : on == Dress.Wings ? Sided("wings", at.y) : ArOneOf((on == Dress.Written ? Written : Blocks)[Half(at.y)], at.x, at.y, 4);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                float at = Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First, mid = at + ArHalf;
                var on = On(r, at);
                if (on == Dress.None)
                    mid = (s0 + s1) * 0.5f;
                Vector3 place = r.At(mid, 0f), own = r.At((s0 + s1) * 0.5f, 0f);
                int half = Half(place.y);
                if (on == Dress.Sign || on == Dress.Wings)
                {
                    float off = Off(place.x) * (r.Along.X < -0.5f || r.Along.Y > 0.5f ? -1f : 1f);  // (the moon crosses the same way on both sides of a wall)
                    float k = on == Dress.Sign ? 1f : 0.705f, z = on == Dress.Sign ? 33f : 36f;
                    string pic = Sign(half, off, out float w, out float to);
                    if (mid + (to + w * 0.5f) * k > s0 && mid + (to - w * 0.5f) * k < s1)
                        p.Quads.Add(SelfLit(Hung(a, pic, r, mid + to * k, w * k, z - SignHalf * k, z + SignHalf * k, 0.15f, s0, s1, off < 0f), Glow[half]));
                }
                if (on == Dress.Bowl)
                    Bracket(a, p, r, mid, s0, s1, half);
                // the foot and the hollow cornice, standing out from it (the cornice matches the tops: its own place's half)
                Turns(a, r, s0, s1, out float e0, out float e1);
                Mould(a, p, r, Sided("foot", place.y), s0, s1, e0, e1, FootOut, 0f, FootIn, FootHigh, 0f, 1f);
                string cornice = Sided("cornice", own.y);
                Mould(a, p, r, cornice, s0, s1, e0, e1, HollowOut, HollowLow, LipOut, LipLow, (HollowLow - 55.2f) / 16.8f, (LipLow - 55.2f) / 16.8f);
                Mould(a, p, r, cornice, s0, s1, e0, e1, LipOut, LipLow, LipOut, LipHigh, (LipLow - 55.2f) / 16.8f, (LipHigh - 55.2f) / 16.8f);
                // reeds on the joints, each side of one with its own panel, so neither is drawn over
                if (Joint(r, s0))
                    Column(a, p, r, Sided("reeds", r.At(s0, 0f).y), s0, 1f, ReedHalf, ReedLow, ReedHigh);
                if (Joint(r, s1))
                    Column(a, p, r, Sided("reeds", r.At(s1, 0f).y), s1, -1f, ReedHalf, ReedLow, ReedHigh);
            }

            /// A bowl of fire on its bracket: the plate a half with each half panel, the bowl with both, so neither is drawn over it.
            static void Bracket(ArenaApp a, ArPiece p, ArRun r, float mid, float s0, float s1, int half)
            {
                const float wide = 5f, lo = 20f, hi = 38f, off = 1.4f;
                float a0 = Mathf.Max(s0, mid - wide), a1 = Mathf.Min(s1, mid + wide), b0 = Mathf.Max(s0, mid - 1.1f), b1 = Mathf.Min(s1, mid + 1.1f);
                if (a1 <= a0)
                    return;
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                p.Quads.Add(new ArQuad { A = r.At(a0, lo, off), B = r.At(a1, lo, off), C = r.At(a1, hi, off), D = r.At(a0, hi, off), Out = face, Own = Trim[half] });
                p.Quads.Add(new ArQuad { A = r.At(a0, hi, off), B = r.At(a1, hi, off), C = r.At(a1, hi, 0f), D = r.At(a0, hi, 0f), Out = Sky, Own = Trim[half] });
                p.Quads.Add(new ArQuad { A = r.At(b0, 23f, off), B = r.At(b1, 23f, off), C = r.At(b1, 30f, BowlOut), D = r.At(b0, 30f, BowlOut), Out = face, Own = Leaf[half] });
                Vector3 foot = r.At(mid, BowlLow, BowlOut);
                p.Wires = new[] { new ArWire { A = foot, B = r.At(mid, BowlHigh, BowlOut), Half = BowlHalf, Pic = ArOneOf(Bowls[half], foot.x, foot.y, 7), Col = Glow[half], U1 = 1f } };
            }

            /// The light of the signs, more the more of its sun shows, and of the bowls.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                {
                    var on = On(r, s);
                    var at = r.At(s + ArHalf, 0f);
                    int half = Half(at.y);
                    if (on == Dress.Sign || on == Dress.Wings)
                    {
                        float k = (0.45f + 0.55f * Mathf.Min(1f, Mathf.Abs(Off(at.x)))) * (on == Dress.Sign ? 1f : 0.6f);
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, 38f, 12f), Out = r.Out, Light = Shine[half] * k, Reach = 130f });
                        a.arPieces.Add(new ArPiece { Mid = r.At(s + ArHalf, 33f, 1f), R = 40f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true, Halo = Shine[half].WithAlpha(0.20f * k), HaloR = 34f });
                    }
                    else if (on == Dress.Bowl)
                    {
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, LampZ, 17f), Out = r.Out, Light = Fire[half], Reach = LampReach, Down = 1.5f });
                        a.arPieces.Add(new ArPiece { Mid = r.At(s + ArHalf, 47f, BowlOut), R = 34f, Near = 2f, Out = r.Out, Solid = true, Glow = true, Halo = Fire[half].WithAlpha(0.42f), HaloR = 27f });
                    }
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            public override string TopAt(float x, float y, float cx, float cy) => ArOneOf(Lids[Half(y)], cx, cy, 11);
            public override string ShaftAt(float x, float y, int row) => ArOneOf(Blocks[Half(y)], x + row * 31f, y - row * 17f, 71);

            /// The cornice from above, its edge out over the wall's face.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                Cope(a, top, Sided("cope", alongX ? line - way : (from + to) * 0.5f), alongX, line, from, to, way, LipOut, LipHigh, CopeIn, 0.0125f, 1f);
                return true;
            }

            /// Slabs; two gilded lines down a wall with small signs between them, or the rim's stones where there's no floor behind it.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                bool thin = length > 0f;
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                Slabbed(a, top, Lids[Half(my)], Lid[Half(my)], x0, y0, x1, y1, alongX, thin);
                CopeCorners(a, top, Sided("cope", my), x0, y0, x1, y1, CopeIn, 0.65f, 1f);
                if (!thin || length < RailRun)
                    return;
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = alongX ? my : mx, mid = (s0 + s1) * 0.5f;
                if (Outer(a, mx, my, alongX))
                {
                    if (s1 - s0 > 30f)
                        Rim(a, top, alongX, line, mid);
                    return;
                }
                const float z = PvWallH + 0.5f;
                Vector3 past = Along(alongX, line, s1 + 2f, 0f), before = Along(alongX, line, s0 - 2f, 0f);
                float r0 = a.ArInWall(before.x, before.y) ? s0 : s0 + RailEnd, r1 = a.ArInWall(past.x, past.y) ? s1 : s1 - RailEnd, u = ArPart(r0 - (alongX ? ArLatX : ArLatY), r1 - r0, ArPanel, out float u1);
                for (float o = -RailOff; o <= RailOff && r1 > r0; o += RailOff * 2f)
                    top.Quads.Add(a.ArOf(Sided("rail", my), Along(alongX, line + o + 1f, r0, z), Along(alongX, line + o + 1f, r1, z), Along(alongX, line + o - 1f, r1, z), Along(alongX, line + o - 1f, r0, z), Sky, Color.white, u, 0f, u1, 1f));
                if (s1 - s0 > 30f && (Mathf.FloorToInt((mid - (alongX ? ArLatX : ArLatY)) / ArHalf) & 1) == 0)
                    top.Quads.Add(Lying(a, mx, my, z, 6f, Color.white));
            }

            /// Every fourth slab of the rim an obelisk, counted from the middle; stepped stones between them.
            void Rim(ArenaApp a, ArPiece top, bool alongX, float line, float mid)
            {
                var c = Along(alongX, line, mid, 0f);
                int half = Half(c.y), k = Mathf.FloorToInt((mid - (alongX ? Middle.X : Middle.Y)) / ArHalf + 0.5f);
                top.R += 30f;
                if ((k & 3) == 0)
                {
                    Stone(a, top, c, 9f, 9f, PvWallH, PvWallH + 5f, half);
                    Stone(a, top, c, 7.4f, 7.4f, PvWallH + 5f, PvWallH + 9f, half);
                    Spire(a, top, c, 5.4f, PvWallH + 9f, 3.9f, PvWallH + 37f, Color.white, Sided("shaft", c.y));
                    Spire(a, top, c, 4.1f, PvWallH + 37f, 0f, PvWallH + 45f, Leaf[half]);
                    return;
                }
                for (int i = 0; i < 3; i++)
                {
                    float w = i == 0 ? 13f : i == 1 ? 8.6f : 4.4f;
                    Stone(a, top, c, alongX ? w : 7f, alongX ? 7f : w, PvWallH + i * 5f, PvWallH + 5f + i * 5f, half);
                }
            }

            /// A block round c, in the tops' stone.
            static void Stone(ArenaApp a, ArPiece top, Vector3 c, float hx, float hy, float z0, float z1, int half)
            {
                int first = top.Quads.Count;
                a.ArBoxQuads(top.Quads, c.x - hx, c.y - hy, z0, c.x + hx, c.y + hy, z1, Lid[half]);
                string pic = ArOneOf(Lids[half], c.x, z0, 23);
                for (int i = first; i < top.Quads.Count; i++)
                {
                    var q = top.Quads[i];
                    float w = Mathf.Abs(q.B.x - q.A.x) + Mathf.Abs(q.B.y - q.A.y), h = (q.D - q.A).magnitude;
                    top.Quads[i] = a.ArOf(pic, q.A, q.B, q.C, q.D, q.Out, q.Own, 0.1f, 0.1f, 0.1f + w / ArHalf, 0.1f + h / ArHalf);
                }
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            /// The dial as near the middle as there's room; round it a ring of suns, whole, bitten, gone and back, and its hours out to the walls.
            public override void DressFloor(ArenaApp a)
            {
                if (!Hub(a, DialR, out float x, out float y))
                    return;
                a.arPaint.Add(Round(a, "dial", x, y, DialR, Gilt));
                var hub = new V2(x, y);
                float far = Wide * 1.2f + Mathf.Abs(x - Middle.X);  // (Scratch stops at the floor's edge)
                for (int i = 0; i < Hours; i++)
                {
                    V2 way = V2.FromAngle(MathX.Tau * i / Hours);
                    float wide = i % 4 == 0 ? 2f : 1.3f;
                    if (i % 2 == 1)
                        Scratch(a, hub + way * 210f, hub + way * RingIn, wide);
                    else
                    {
                        Scratch(a, hub + way * 132f, hub + way * RingIn, wide);
                        Scratch(a, hub + way * (RingOut + 2f), hub + way * far, wide);
                    }
                }
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i < 48; i++)
                    {
                        float r = ring == 0 ? RingIn : RingOut;
                        Scratch(a, hub + V2.FromAngle(MathX.Tau * i / 48f) * r, hub + V2.FromAngle(MathX.Tau * (i + 1) / 48f) * r, 1.7f);
                    }
                for (int i = 0; i < 24; i++)
                {
                    V2 at = hub + V2.FromAngle(MathX.Tau * (i + 0.5f) / 24f) * ((RingIn + RingOut) * 0.5f + 0.8f);
                    if (!a.ArFree(at.X - 9f, at.Y - 9f, at.X + 9f, at.Y + 9f))
                        continue;
                    var p = new ArPiece { Mid = new Vector3(at.X, at.Y, 0f), R = 13f };
                    bool back = i < 12;  // (before the middle of its way round, bitten from the other side)
                    p.Quads.Add(a.ArOf(Wanes[back ? 11 - i : i - 12], new Vector3(at.X - 9f, at.Y + 9f, 0f), new Vector3(at.X + 9f, at.Y + 9f, 0f), new Vector3(at.X + 9f, at.Y - 9f, 0f), new Vector3(at.X - 9f, at.Y - 9f, 0f), Sky, Gilt, back ? 1f : 0f, 0f, back ? 0f : 1f, 1f));
                    a.arPaint.Add(p);
                }
            }

            /// A line let into the floor, in lengths: only where there's floor, and none that's all under a wall.
            static void Scratch(ArenaApp a, V2 from, V2 to, float wide)
            {
                const float most = 48f;
                V2 d = to - from;
                float len = d.Length;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / most));
                V2 way = d / len, side = new V2(-way.Y, way.X) * wide;  // (the picture's line is half as wide as the picture)
                ArPiece p = null;
                for (int i = 0; i < n; i++)
                {
                    V2 q = from + way * (len * i / n), t = from + way * (len * (i + 1) / n);
                    if (!a.ArOnFloor(q.X, q.Y) || !a.ArOnFloor(t.X, t.Y) || !Bare(a, q) && !Bare(a, t))
                        continue;
                    if (p == null || p.Quads.Count == 3)
                        a.arPaint.Add(p = new ArPiece { Mid = new Vector3(q.X, q.Y, 0f), R = most * 3f });
                    float u = ArDice(q.X, q.Y, 31) * (1f - most / ArPanel);
                    p.Quads.Add(a.ArOf("hour", new Vector3(q.X + side.X, q.Y + side.Y, 0f), new Vector3(t.X + side.X, t.Y + side.Y, 0f), new Vector3(t.X - side.X, t.Y - side.Y, 0f), new Vector3(q.X - side.X, q.Y - side.Y, 0f), Sky, Gilt, u, 0f, u + len / n / ArPanel, 1f));
                }
            }

            static bool Bare(ArenaApp a, V2 at) => a.ArFree(at.X - 1f, at.Y - 1f, at.X + 1f, at.Y + 1f);

            // --- Crates -----------------------------------------------------------------------------------------------------------------------

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = Sided(heavy ? "altartop" : "standtop", p.Pos.Y);
                side = Sided(heavy ? "altarside" : "standside", p.Pos.Y);
                h = heavy ? 34f : 32f;
            }

            /// The sign on it; a sundial's pointer.
            public override void DressCrate(ArenaApp a, ArPiece k, Prop p, float z)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                float x = p.Pos.X, y = p.Pos.Y, h = Game.HalfH(p);
                k.Quads.Add(SelfLit(Lying(a, x, y, z + 0.3f, heavy ? 8.4f : 6.4f, Color.white), Glow[Half(y)]));
                if (heavy)
                    return;
                float x0 = x - 0.9f, x1 = x + 0.9f, s = y + h * 0.56f, n = y - h * 0.60f, up = z + 12f;
                var gold = Leaf[Half(y)];
                k.Quads.Add(new ArQuad { A = new Vector3(x1, n, z), B = new Vector3(x0, n, z), C = new Vector3(x0, n, up), D = new Vector3(x1, n, up), Out = new Vector3(0f, -1f, 0f), Own = Dark });
                k.Quads.Add(new ArQuad { A = new Vector3(x1, n, z), B = new Vector3(x1, n, up), C = new Vector3(x1, s, z), D = new Vector3(x1, s, z), Out = new Vector3(1f, 0f, 0f), Own = Dark });
                k.Quads.Add(new ArQuad { A = new Vector3(x0, n, z), B = new Vector3(x0, s, z), C = new Vector3(x0, s, z), D = new Vector3(x0, n, up), Out = new Vector3(-1f, 0f, 0f), Own = Dark });
                k.Quads.Add(new ArQuad { A = new Vector3(x0, s, z), B = new Vector3(x1, s, z), C = new Vector3(x1, n, up), D = new Vector3(x0, n, up), Out = Sky, Own = gold });
            }
        }
    }
}
