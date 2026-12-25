using UnityEngine;

namespace Arena
{
    /// The Colossus's arena in the 3D view: the deep it was cut from (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup, `LOOK=basalt`).
    /// Every wall is packed black columns, magma behind the broken ones and in some of the joints, throwing red light on the rock and the floor; amber
    /// crystals low on the walls and on top of them, taller columns along the outer walls, a floor of the same columns worn flat, and geodes for crates
    /// (heavy ones shut). It and its Rubble are pale sandstone, so everything here is darker than they are, and nothing on the floor glows, lies loose
    /// or makes a ring: those are its attacks.
    public partial class ArenaApp
    {
        sealed class BasaltTheme : ArTheme
        {
            const int Plain = 5, Vents = 3;                                    // wall0..4 whole, wall5..7 with columns broken off (basalt.py, WALLS)
            const float VentEvery = 216f, VentRun = 100f, GlowShare = 0.62f;   // plain panels whose joints glow
            const float HeadIn = 12f, HeadOut = 4f, HeadZ = PvWallH + 0.2f;
            const float PostAt = 5.6f, PostHalf = 7.6f, PostCut = 4.4f, KnobHalf = 8.5f, KnobZ = PvWallH + 0.6f;
            const float AmberShare = 0.36f, AmberTops = 0.2f, AmberRim = 0.2f;     // of half panels, of the tops' tiles, of the rim's places
            const float RimRun = 108f, RimStep = 18f, TallShare = 0.34f;
            static readonly string[] Posts = { "post0", "post1" }, Knobs = { "knob0", "knob1" }, WallAmber = { "amberwall0", "amberwall1", "amberwall2" }, TopAmber = { "ambertop0", "ambertop1", "ambertop2" };
            static readonly string[] Geodes = { "geodetop0", "geodetop1" }, GeodeSides = { "geodeside0", "geodeside1" };
            static readonly string[] Walls = new string[Plain + Vents], Lights = new string[Plain + Vents], Heads = new string[Plain + Vents];
            static readonly Color Shine = new Color(0.60f, 0.60f, 0.60f, 1f), Gem = new Color(0.52f, 0.52f, 0.52f, 1f);  // (lit by themselves; a half is as they were made)
            static readonly Color Magma = new Color(1.22f, 0.42f, 0.07f), Amber = new Color(0.42f, 0.27f, 0.08f);
            static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            public BasaltTheme()
            {
                Kit = "Basalt";
                Ground = "ground";
                GroundOver = 4;
                Crust = "crust";
                CrustOver = 2;
                Joined = true;
                for (int i = 0; i < Walls.Length; i++) { Walls[i] = "wall" + i; Lights[i] = "lit" + i; Heads[i] = "head" + i; }
                South = new Color(0.70f, 0.71f, 0.80f);
                West = new Color(0.62f, 0.63f, 0.72f);
                East = new Color(0.52f, 0.53f, 0.62f);
                North = new Color(0.47f, 0.48f, 0.57f);
                Up = new Color(0.84f, 0.86f, 0.98f);
                Floor = new Color(0.60f, 0.62f, 0.72f);
                LampLight = Magma;
                LampReach = 150f;
                LampZ = 40f;
                Edge = new Color(0.30f, 0.30f, 0.34f, 0.8f);
                Beyond = new Color(0.030f, 0.028f, 0.034f);
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            static int Holes(ArRun r) => r.Len < VentRun ? 0 : Mathf.Max(1, Mathf.RoundToInt(r.Len / VentEvery));

            /// Which wall stands from `s` of a run (where a whole panel would start; what's left over at the start is the end of one).
            static int Wall(ArRun r, float s)
            {
                int at = Mathf.RoundToInt((s - r.First) / ArPanel), whole = (int)((r.Len - r.First + 0.1f) / ArPanel), n = Mathf.Min(Holes(r), whole);
                var p = r.At(s + ArHalf, 0f);
                for (int i = 0; i < n; i++)
                    if ((int)((i + 0.5f) * whole / n) == at)
                        return Plain + (int)(ArDice(p.x, p.y, 5) * Vents);
                return (int)(ArDice(p.x, p.y, 4) * Plain);
            }

            static float Start(ArRun r, float s) => Mathf.Floor((s - r.First) / ArPanel + 0.01f) * ArPanel + r.First;

            static bool Alight(ArRun r, float s, int wall)
            {
                var p = r.At(s + ArHalf, 0f);
                return wall >= Plain || ArDice(p.x, p.y, 6) < GlowShare;
            }

            public override string Panel(ArRun r, float s, float w, bool whole) => r.Len <= 0f ? Walls[(int)(ArDice(r.P.X, r.P.Y, 4) * Plain)] : Walls[Wall(r, Start(r, s))];

            /// Lit by itself.
            static ArQuad Lit(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = c;
                return q;
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                float at = Start(r, s0), u0 = (s0 - at) / ArPanel, u1 = (s1 - at) / ArPanel, mid = (s0 + s1) * 0.5f;
                int wall = Wall(r, at);
                if (Alight(r, at, wall))
                    p.Quads.Add(Lit(a.ArOf(Lights[wall], r.At(s0, 0f, 0.1f), r.At(s1, 0f, 0.1f), r.At(s1, PvWallH, 0.1f), r.At(s0, PvWallH, 0.1f), face, Color.white, u0, 0f, u1, 1f), Shine));
                if (Grown(r, s0, s1, wall, out string gem, out float z, out float size))
                    p.Wires = new[] { new ArWire { A = r.At(mid, z, 5f), B = r.At(mid, z + 30f * size, 5f), Half = 17f * size, Pic = gem, Col = Gem, U1 = 1f } };
                if (s0 < 0.5f)
                    Post(a, p, r, 0f, 1f);
                if (s1 > r.Len - 0.5f)
                    Post(a, p, r, r.Len, -1f);
            }

            /// Is there amber on this half panel?
            static bool Grown(ArRun r, float s0, float s1, int wall, out string gem, out float z, out float size)
            {
                var p = r.At((s0 + s1) * 0.5f, 0f);
                gem = ArOneOf(WallAmber, p.x, p.y, 13);
                z = 4f + 16f * ArDice(p.x, p.y, 14);
                size = 0.72f + 0.34f * ArDice(p.x, p.y, 15);
                return wall < Plain && r.Len > 60f && s1 - s0 > ArHalf - 1f && s0 > 14f && s1 < r.Len - 14f && ArDice(p.x, p.y, 12) < AmberShare * 0.5f;
            }

            /// Does a run end on an outer corner?
            static bool Corner(ArenaApp a, ArRun r, float end, float into)
            {
                Vector3 past = r.At(end - into * 3f, 0f, 3f), under = r.At(end - into * 3f, 0f, -3f);
                return !a.ArInWall(past.x, past.y) && !a.ArInWall(under.x, under.y);
            }

            static int PostOf(Vector3 corner) => ArDice(corner.x, corner.y, 9) < 0.5f ? 0 : 1;

            /// This face's side of the column on an outer corner (end: where along the run, `into` it which way): half the corner it shares, its front, and back to the wall.
            static void Post(ArenaApp a, ArPiece p, ArRun r, float end, float into)
            {
                if (!Corner(a, r, end, into))
                    return;  // (the wall goes on, or another meets it)
                const float o = PostHalf - PostAt;  // (how far it stands out)
                string pic = Posts[PostOf(r.At(end, 0f))];
                for (int i = 0; i < 3; i++)
                {
                    float s0 = i == 0 ? 0f : i == 1 ? PostCut - o : 2f * PostAt + o - PostCut, d0 = i == 0 ? 0f : o, s1 = i == 0 ? PostCut - o : i == 1 ? 2f * PostAt + o - PostCut : 2f * PostAt + 2f * o - PostCut, d1 = i == 2 ? 0f : o;
                    float own = i == 0 ? 0.9f : i == 1 ? 1.08f : 0.72f;
                    if (into < 0f) { (s0, s1) = (s1, s0); (d0, d1) = (d1, d0); }
                    float u0 = (s0 + o) / (2f * PostHalf), u1 = (s1 + o) / (2f * PostHalf);
                    if (into < 0f) { u0 = 1f - u0; u1 = 1f - u1; }
                    s0 = end + into * s0; s1 = end + into * s1;
                    for (int j = 0; j < 3; j++)
                    {
                        float z0 = j * 24f, z1 = z0 + 24f;
                        var q = a.ArOf(pic, r.At(s0, z0, d0), r.At(s1, z0, d1), r.At(s1, z1, d1), r.At(s0, z1, d0), new Vector3(r.Out.X, r.Out.Y, 0f), new Color(own, own, own, 1f), u0, z0 / PvWallH, u1, z1 / PvWallH);
                        q.Side = true;
                        p.Quads.Add(q);
                    }
                }
            }

            /// The magma's light; the columns' tops out over the wall's edge.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First - (r.First > 0.5f ? ArPanel : 0f); s < r.Len - 0.5f; s += ArPanel)
                {
                    int wall = Wall(r, s);
                    if (wall >= Plain && s > -0.1f && s + ArPanel < r.Len + 0.1f)
                    {
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, LampZ, 13f), Out = r.Out });
                        a.arPieces.Add(new ArPiece { Mid = r.At(s + ArHalf, 38f, 1f), R = 48f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true, Halo = new Color(1f, 0.32f, 0.08f, 0.16f), HaloR = 46f });
                    }
                    for (int half = 0; half < 2; half++)
                    {
                        float s0 = Mathf.Max(0f, s + half * ArHalf), s1 = Mathf.Min(r.Len, s + (half + 1) * ArHalf);
                        if (s1 - s0 < 0.5f)
                            continue;
                        if (Grown(r, s0, s1, wall, out _, out float z, out _))
                            a.arLamps.Add(new ArLamp { At = r.At((s0 + s1) * 0.5f, z + 12f, 11f), Out = r.Out, Light = Amber, Reach = 90f });
                        if (!a.pvGpu)
                            continue;
                        var p = new ArPiece { Mid = r.At((s0 + s1) * 0.5f, PvWallH), R = 22f, Near = 24f, Solid = true };  // (nearer: it lies over the top and the face)
                        p.Quads.Add(a.ArOf(Heads[wall], r.At(s0, HeadZ, HeadOut), r.At(s1, HeadZ, HeadOut), r.At(s1, HeadZ, -HeadIn), r.At(s0, HeadZ, -HeadIn), Sky, Color.white, (s0 - s) / ArPanel, 0f, (s1 - s) / ArPanel, 1f));
                        if (s0 < 0.5f)
                            Knob(a, p, r, 0f, 1f);
                        if (s1 > r.Len - 0.5f)
                            Knob(a, p, r, r.Len, -1f);
                        a.arPieces.Add(p);
                        Taller(a, r, s0, s1, wall);
                    }
                }
            }

            /// Now and then a column that stands up over its neighbours.
            static void Taller(ArenaApp a, ArRun r, float s0, float s1, int wall)
            {
                for (int i = 0; i < 2; i++)
                {
                    float s = s0 + (i + 0.5f) * ArHalf * 0.5f;
                    var at = r.At(s, PvWallH, 1.6f - 6.6f);
                    if (s > r.Len - 14f || s < 14f || ArDice(at.x, at.y, 41) > TallShare)
                        continue;
                    Stub(a, at, 6.2f + 1.2f * ArDice(at.x, at.y, 42), 2f + 6f * ArDice(at.x, at.y, 43), 34f);
                }
            }

            static void Knob(ArenaApp a, ArPiece p, ArRun r, float end, float into)
            {
                if (!Corner(a, r, end, into))
                    return;
                var c = r.At(end + into * PostAt, KnobZ, -PostAt);
                Flat(a, p, Knobs[PostOf(r.At(end, 0f))], c, KnobHalf);
            }

            static void Flat(ArenaApp a, ArPiece p, string pic, Vector3 c, float half) =>
                p.Quads.Add(a.ArOf(pic, new Vector3(c.x - half, c.y + half, c.z), new Vector3(c.x + half, c.y + half, c.z), new Vector3(c.x + half, c.y - half, c.z), new Vector3(c.x - half, c.y - half, c.z), Sky, Color.white));

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// The columns' own tops are the edge (DressRun).
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way) => a.pvGpu;

            /// Amber here and there; along the outer walls columns that stand taller.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, line = alongX ? my : mx, end = (alongX ? x1 : y1) - 8f;
                int open = length < RimRun ? 0 : Open(a, alongX, mx, my, -44f) ? -1 : Open(a, alongX, mx, my, 44f) ? 1 : 0;  // (the side with no floor behind it)
                if (open != 0)
                    for (float s = alongX ? x0 : y0; s < end; s += RimStep)
                    {
                        float d = ArDice(s, line, 31), e = ArDice(s, line, 32), t = s + RimStep * 0.5f, at = line + open * (2f + 6f * ArDice(s, line, 33));
                        var c = alongX ? new Vector3(t, at, PvWallH) : new Vector3(at, t, PvWallH);
                        if (e < AmberRim && ArDice(s - RimStep, line, 32) >= AmberRim)
                            Standing(a, c, 1.05f, 34);
                        else
                            Stub(a, c, 7.4f + 2.4f * e, 4f + 22f * d * Mathf.Sqrt(d));
                    }
                else if (Mathf.Min(x1 - x0, y1 - y0) >= 34f && ArDice(mx, my, 21) < AmberTops)
                    Standing(a, new Vector3(mx + 8f * (ArDice(mx, my, 23) - 0.5f), my + 8f * (ArDice(mx, my, 24) - 0.5f), PvWallH), 0.62f + 0.3f * ArDice(mx, my, 25), 26);
            }

            static bool Open(ArenaApp a, bool alongX, float x, float y, float off) => alongX ? !a.ArOnFloor(x, y + off) : !a.ArOnFloor(x + off, y);

            /// A cluster of amber on a wall, turned to the camera.
            static void Standing(ArenaApp a, Vector3 at, float size, int salt)
            {
                if (!a.pvGpu)
                    return;
                a.arPieces.Add(new ArPiece { Mid = at, R = 30f, Near = 36f, Solid = true, Wires = new[] { new ArWire { A = at + Sky * (-5f * size), B = at + Sky * (21f * size), Half = 16f * size, Pic = ArOneOf(TopAmber, at.x, at.y, salt), Col = Gem, U1 = 1f } } });
            }

            /// An eight-sided column standing `high` over the wall's top.
            static void Stub(ArenaApp a, Vector3 at, float half, float high, float near = 25f)
            {
                var p = new ArPiece { Mid = at, R = half + high, Near = near, Solid = true };
                int k = PostOf(at);
                float cut = half * PostCut / PostHalf, z = at.z + high, v0 = 1f - high / PvWallH;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c0 = Ring(at, half, cut, i), c1 = Ring(at, half, cut, i + 1), o = new Vector3(c0.y - c1.y, c1.x - c0.x, 0f).normalized;
                    var q = a.ArOf(Posts[k], c0, c1, c1 + Sky * high, c0 + Sky * high, o, Color.white, i % 2 == 0 ? 0.3f : 0.02f, v0, i % 2 == 0 ? 0.7f : 0.28f, 1f);
                    p.Quads.Add(q);
                }
                Flat(a, p, a.pvGpu ? Knobs[k] : Posts[k], new Vector3(at.x, at.y, z), a.pvGpu ? half * KnobHalf / PostHalf : half * 0.9f);
                a.arPieces.Add(p);
            }

            /// The nth corner of an eight-sided column, left to right as you look at it (its south side first).
            static Vector3 Ring(Vector3 at, float half, float cut, int n)
            {
                float a = half, b = half - cut;
                n &= 7;
                float x = n == 0 ? -b : n == 1 ? b : n == 2 ? a : n == 3 ? a : n == 4 ? b : n == 5 ? -b : -a;
                float y = n == 0 ? a : n == 1 ? a : n == 2 ? b : n == 3 ? -b : n == 4 ? -a : n == 5 ? -a : n == 6 ? -b : b;
                return new Vector3(at.x + x, at.y + y, at.z);
            }

            public override void DressFloor(ArenaApp a) { }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "shuttop" : Geodes[(p.Seed & 0xffff) % Geodes.Length];
                side = heavy ? "shutside" : GeodeSides[(p.Seed & 0xffff) % GeodeSides.Length];
                h = heavy ? 31f : 30f;
            }

            /// An open geode's crystals.
            public override ArWire[] OnCrate(Prop p, float z)
            {
                if (p.Kind == PropKind.HeavyCrate)
                    return null;
                float size = Game.HalfW(p) / 23f, a = Mathf.Clamp01(p.Age / 0.15f);
                return new[] { new ArWire { A = new Vector3(p.Pos.X, p.Pos.Y, z - 10f * size), B = new Vector3(p.Pos.X, p.Pos.Y, z + 16f * size), Half = 20f * size, Pic = "ambergeode", Col = Gem.WithAlpha(a), U1 = 1f } };
            }
        }
    }
}
