using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A pit in the 3D view (from DrawPits, PitLook.cs): a real shaft under the floor, seen through its opening (Projection/Holes.cs), so what shows of it
    /// is what the camera would see: the walls across from it, deeper as it leans over them, never the near one.
    ///   walls    the floor's cut edge (`PitSlab`), then the shaft: a boss's own masonry (Arena/ArenaPits.cs), or the plain arena's slate with the floor's
    ///            lines folding over it and running down
    ///   glitch   further down that breaks up, in blocks and torn rows (`TdPitBreak`), into the hologram under every arena (`TdPitHolo`; owner, Dec 26), which
    ///            sinks into the dark: there's no bottom to see. Where on the wall goes by how wide the hole is, so a narrow one shows it too
    ///   light    shots, blasts and fire near the edge light the walls under it (PvWallLight); flecks of the wall sink, turning to light
    ///   lip      the thin gold line every pit has, so it reads as one whatever the floor
    /// From above (Top-down) a pit keeps its painted look (PitLook.cs, PitGroupLook.cs). What falls in: ThreeDFalls.cs.
    /// Preview: `VIEW=3d PITCELL=1|2 GPU=1 [WALLBOSS=<boss> ARGLITCH=off] ZOOM=1.6 EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`.
    public partial class ArenaApp
    {
        const float PitSlab = 6f;        // the floor's own thickness, at the lip
        const float PitDark = 100f;      // how far down the light is a third of what it was
        const float PitCorner = 15f;     // how far the shade of a shaft's corner reaches along its walls
        const float PitCellW = 6f, PitCellH = 4f;  // the blocks a wall breaks up into
        static readonly Color PitDeep = new Color(0.006f, 0.014f, 0.020f, 1f);  // what it all sinks into
        static readonly float[] PitRows = { 0f, 12f, 24f, 44f, 72f, 104f, 144f, 216f, 288f };  // where a wall's rows part, down from the lip (a picture's 72 px panels part there too)

        /// A hole's walls, cut in stretches a half panel wide.
        sealed class PitShaft
        {
            public PitEdge[] Edges;
            public readonly List<PitFace> Faces = new List<PitFace>();
            public float From, To;  // how far down its walls begin to break up, and are gone
            public int Laid = -1;  // its pictures are for this laying of the arena (arLays)
        }

        sealed class PitFace
        {
            public V2 P, Q, Face;         // left to right as you look at it, and which way it looks
            public bool EndP, EndQ;       // it ends in the shaft's corner there
            public float Far;             // from the camera, this frame
            public ArPiece Slab, Wall;    // a boss's own (ArenaPits.cs): the floor's cut edge, the shaft's panels
            public float[] Dice;          // when each block of it goes (TdPitBreak)
        }

        static readonly System.Comparison<PitFace> pitFarFirst = (a, b) => b.Far.CompareTo(a.Far);

        static float PitLit(float down) => Mathf.Exp(-down / PitDark);

        PitShaft PitShaftOf(PitGroup g)
        {
            if (g.Shaft != null)
                return g.Shaft;
            var s = g.Shaft = new PitShaft { Edges = g.Edges };
            if (s.Edges == null)
            {
                float x0 = g.Box.Pos.X - g.Box.HW, y0 = g.Box.Pos.Y - g.Box.HH, x1 = g.Box.Pos.X + g.Box.HW, y1 = g.Box.Pos.Y + g.Box.HH;
                V2 a = new V2(x0, y0), b = new V2(x1, y0), c = new V2(x1, y1), d = new V2(x0, y1);
                s.Edges = new[]
                {
                    new PitEdge { A = a, B = b, Face = new V2(0f, 1f), ConvexA = true, ConvexB = true }, new PitEdge { A = b, B = c, Face = new V2(-1f, 0f), ConvexA = true, ConvexB = true },
                    new PitEdge { A = c, B = d, Face = new V2(0f, -1f), ConvexA = true, ConvexB = true }, new PitEdge { A = d, B = a, Face = new V2(1f, 0f), ConvexA = true, ConvexB = true },
                };
            }
            float span = 0f;
            foreach (var b in g.In)
                span = Mathf.Max(span, 2f * Mathf.Min(b.HW, b.HH));
            span = Mathf.Clamp(span, 48f, 130f);
            s.From = Mathf.Round(span * 0.26f / PitCellH) * PitCellH;
            s.To = Mathf.Round(span * 0.84f / PitCellH) * PitCellH;
            foreach (var e in s.Edges)
            {
                bool alongX = Mathf.Abs(e.Face.Y) > 0.5f;
                float at = alongX ? e.A.X : e.A.Y, end = alongX ? e.B.X : e.B.Y, way = end > at ? 1f : -1f, lat = alongX ? ArLatX : ArLatY, line = alongX ? e.A.Y : e.A.X;
                for (bool first = true; (end - at) * way > 0.5f; first = false)
                {
                    float next = (Mathf.Floor((at - lat) * way / ArHalf + 0.02f) + 1f) * ArHalf * way + lat;  // (the floor's slabs and lines part there too)
                    if ((end - next) * way < 3f)
                        next = end;
                    s.Faces.Add(new PitFace { P = alongX ? new V2(at, line) : new V2(line, at), Q = alongX ? new V2(next, line) : new V2(line, next), Face = e.Face,
                        EndP = first && e.ConvexA, EndQ = next == end && e.ConvexB });
                    at = next;
                }
            }
            return s;
        }

        /// A hole and all that shows down it, over the floor.
        void TdPit(PitGroup g, float t)
        {
            TdPitShaft(g, t);
            PvHoleEnd();
            TdPitLip(g.Shaft, 1f);
        }

        /// The shaft alone; what's drawn from here to PvHoleEnd is down in it too (a trapdoor's leaves).
        void TdPitShaft(PitGroup g, float t)
        {
            var s = PitShaftOf(g);
            if (ArOwn && s.Laid != arLays)
                ArLayShaft(s);
            var dark = new Rgba(PitDeep.r, PitDeep.g, PitDeep.b);
            if (g.Rect)
                FillRect(g.Box.Pos.X - g.Box.HW, g.Box.Pos.Y - g.Box.HH, g.Box.HW * 2f, g.Box.HH * 2f, dark);
            else
                foreach (var r in PitBoxes(g))
                    FillRect(r.X0, r.Y0, r.X1 - r.X0, r.Y1 - r.Y0, dark);
            PvHoleBegin(g);
            foreach (var f in s.Faces)
            {
                V2 m = (f.P + f.Q) * 0.5f;
                f.Far = (pvCam.x - m.X) * (pvCam.x - m.X) + (pvCam.y - m.Y) * (pvCam.y - m.Y);
            }
            if (!g.Rect)
                s.Faces.Sort(pitFarFirst);  // (round a corner of the hole a nearer wall stands before a further one)
            foreach (var f in s.Faces)
                TdPitFace(g, s, f);
            TdPitFlecks(g, s, t);
        }

        /// How far down a wall shows: the way in over the hole's other side.
        float TdPitReach(PitGroup g, V2 p)
        {
            float dx = pvCam.x - p.X, dy = pvCam.y - p.Y, far = Mathf.Sqrt(dx * dx + dy * dy);
            if (far < 1f)
                return 999f;
            dx /= far; dy /= far;
            float tx = dx > 1e-4f ? (g.Box.Pos.X + g.Box.HW - p.X) / dx : dx < -1e-4f ? (g.Box.Pos.X - g.Box.HW - p.X) / dx : 9999f;
            float ty = dy > 1e-4f ? (g.Box.Pos.Y + g.Box.HH - p.Y) / dy : dy < -1e-4f ? (g.Box.Pos.Y - g.Box.HH - p.Y) / dy : 9999f;
            float over = Mathf.Min(tx, ty);
            return over >= far ? 999f : over * pvCam.z / (far - over);
        }

        void TdPitFace(PitGroup g, PitShaft s, PitFace f)
        {
            if ((pvCam.x - f.P.X) * f.Face.X + (pvCam.y - f.P.Y) * f.Face.Y <= 0f)
                return;  // (its back: the floor hides it)
            float down = Mathf.Min(PitRows[PitRows.Length - 1], Mathf.Max(TdPitReach(g, f.P), TdPitReach(g, f.Q)) + 2f);
            if (down <= 2f || PvOffScreen(Mathf.Min(f.P.X, f.Q.X), Mathf.Min(f.P.Y, f.Q.Y), -down, Mathf.Max(f.P.X, f.Q.X), Mathf.Max(f.P.Y, f.Q.Y), 0f, 0.05f))
                return;
            V2 m = (f.P + f.Q) * 0.5f;
            var st = arNow != null && ArFxOn ? ArStageAt(m.X, m.Y, true) : new ArStage { Kind = ArKind.Made, Dim = 1f };
            if (st.Kind == ArKind.Holo || st.Kind == ArKind.Torn)
                TdPitHolo(f, 0f, down);
            else
            {
                float whole = Mathf.Min(down, s.From);
                if (down > whole)
                {
                    TdPitHolo(f, whole, down);
                    TdPitBreak(s, f, down, st);
                }
                if (st.Kind == ArKind.Clay)
                    PvWallQuad(f.P, f.Q, 0f, -whole, PitClay);
                else if (ArOwn)
                {
                    arDim = st.Dim;
                    ArPutShaft(f, whole);
                    arDim = 1f;
                }
                else
                    TdPitPlain(f, whole);
                PvWallLight(f.P, f.Q, f.Face, 0f, -Mathf.Min(down, 80f));
                TdPitShade(f, whole);
            }
            if (st.Flash > 0.02f)
            {
                bool was = ArGlow();
                PvWallQuad(f.P, f.Q, 0f, -Mathf.Min(down, 72f), ArGlass.WithAlpha(0.4f * st.Flash));
                pvGlowNow = was;
            }
            // its corners
            V2 u = (f.Q - f.P).Normalized();
            Color shade = new Color(0f, 0f, 0f, 0.42f), gone = new Color(0f, 0f, 0f, 0f);
            if (f.EndP)
                TdPitCorner(f.P, f.P + u * PitCorner, down, shade, gone);
            if (f.EndQ)
                TdPitCorner(f.Q, f.Q - u * PitCorner, down, shade, gone);
        }
        static readonly Color PitClay = new Color(0.30f, 0.32f, 0.35f, 1f);

        /// The dark a wall sinks into, and the floor's own shadow right under the lip.
        void TdPitShade(PitFace f, float down)
        {
            for (int i = 0; i + 1 < PitRows.Length && PitRows[i] < down; i++)
            {
                float a = PitRows[i], b = Mathf.Min(down, PitRows[i + 1]);
                PvGradQuad(f.P, f.Q, -a, -b, PitDeep.WithAlpha(1f - PitLit(a)), PitDeep.WithAlpha(1f - PitLit(b)), false);
            }
            if (down > PitSlab)
                PvGradQuad(f.P, f.Q, -PitSlab, -Mathf.Min(down, PitSlab + 10f), new Color(0f, 0f, 0f, 0.38f), new Color(0f, 0f, 0f, 0f), false);
        }

        /// A strip of a wall `near` dark, fading out toward `off`.
        void TdPitCorner(V2 near, V2 off, float down, Color dark, Color gone)
        {
            Vector3 a = PvToCam(near.X, near.Y, 0f), b = PvToCam(off.X, off.Y, 0f), c = PvToCam(off.X, off.Y, -down), d = PvToCam(near.X, near.Y, -down);
            glCur = dark; PvVtx(a); glCur = gone; PvVtx(b); PvVtx(c);
            glCur = dark; PvVtx(a); glCur = gone; PvVtx(c); glCur = dark; PvVtx(d);
        }

        // --- The glitch ---------------------------------------------------------------------------------------------------------------------

        /// A wall breaking up on its way down, over the hologram that's under it: fewer and fewer blocks of it, some flickering as they go, now and then
        /// a row torn sideways with its colours apart. Reduced effects: the blocks hold still.
        void TdPitBreak(PitShaft s, PitFace f, float down, in ArStage st)
        {
            bool calm = arCalm || FxCalm, own = ArOwn && st.Kind == ArKind.Made;
            V2 u = (f.Q - f.P).Normalized();
            bool alongX = Mathf.Abs(f.Face.Y) > 0.5f;
            float len = (f.Q - f.P).Length, at0 = alongX ? f.P.X * u.X : f.P.Y * u.Y, side = alongX ? f.P.Y : f.P.X;  // (how far along its line it begins, left to right)
            int n = Mathf.Max(1, Mathf.RoundToInt(len / PitCellW));
            float w = len / n;
            Color plain = st.Kind == ArKind.Clay ? PitClay : TdPitSlate(f);
            float contrast = own ? 1f / arNow.Deep : 1f;
            if (f.Dice == null)
            {
                f.Dice = new float[n * (Mathf.CeilToInt((s.To - s.From) / PitCellH) + 1)];
                for (int i = 0; i < f.Dice.Length; i++)
                    f.Dice[i] = -9f;
            }
            int k = 0;
            for (float z = s.From; z < s.To && z < down; z += PitCellH)
            {
                float left = 1f - ArSmooth(s.From - PitCellH, s.To, z + PitCellH * 0.5f), row = Mathf.Round(z / PitCellH), lit = PitLit(z + PitCellH * 0.5f);
                // the whole row slips, for a moment, a stretch of wall at a time
                float off = 0f;
                if (!calm)
                {
                    float slip = ArBeat(Mathf.Floor((at0 + 1f) / 108f) * 37f + side, row * 19f, 5f, 131, out _);
                    if (slip < 0.07f + 0.09f * (1f - left))
                        off = (ArDice(row * 7f, Mathf.Floor(Time.time * 5f), 133) - 0.5f) * 22f;
                }
                int from = -1;
                for (int i = 0; i <= n; i++)
                {
                    float there = 2f;
                    if (i < n)
                    {
                        float x = Mathf.Round((at0 + (i + 0.5f) * w) / PitCellW);
                        there = f.Dice[k++];
                        if (there < -8f)  // (thrown once)
                            f.Dice[k - 1] = there = (0.55f * ArDice(Mathf.Floor(x / 3f) * 13f + side, Mathf.Floor(row / 2f) * 29f, 135) + 0.45f * ArDice(x * 11f, row * 23f + side, 137) - 0.5f) * 1.25f + 0.5f;  // (two together keep to the middle)
                        if (!calm && there > left - 0.15f && there < left + 0.24f)  // (the rest are clear of the edge either way)
                            there += 0.30f * (ArBeat(x * 17f, row * 31f + side, 1.6f, 139, out _) - 0.5f);
                    }
                    if (there < left)
                    {
                        from = from < 0 ? i : from;
                        continue;
                    }
                    if (from >= 0)
                    {
                        float a = from * w, b = i * w;
                        if (own)
                        {
                            arDim = st.Dim * Mathf.Pow(lit, contrast);
                            ArPutBlock(f, a, b, len, z, z + PitCellH, off);
                            arDim = 1f;
                        }
                        else
                            TdPitBlock(f, u, a + off, b + off, z, new Color(plain.r * lit, plain.g * lit, plain.b * lit, 1f));
                        if (off != 0f)
                        {
                            bool was = ArGlow();
                            TdPitBlock(f, u, a + off * 1.5f, b + off * 1.5f, z, ArGlass.WithAlpha(0.24f));
                            TdPitBlock(f, u, a - off * 0.6f, b - off * 0.6f, z, ArFringe.WithAlpha(0.20f));
                            pvGlowNow = was;
                        }
                        from = -1;
                    }
                    if (i < n && there < left + 0.09f)  // (going, or just gone: a block of light)
                    {
                        bool was = ArGlow();
                        TdPitBlock(f, u, i * w, (i + 1) * w, z, there < left + 0.06f ? ArGlass.WithAlpha(0.36f * lit + 0.06f) : ArFringe.WithAlpha(0.28f * lit + 0.04f));
                        pvGlowNow = was;
                    }
                }
            }
        }

        /// A block's row of a wall, a..b along it, from z down.
        void TdPitBlock(PitFace f, V2 u, float a, float b, float z, Color c) => PvWallQuad(f.P + u * a, f.P + u * b, -z, -z - PitCellH, c);

        // --- What it's made of --------------------------------------------------------------------------------------------------------------

        /// How much of the light (from the south-west: CastShadows.cs) falls on a wall that looks this way, 0..1.
        static float TdPitSide(V2 face) => 0.55f + 0.45f * Mathf.Clamp(-(face.X * 0.8f) + face.Y * 0.6f, -1f, 1f);

        Color TdPitSlate(PitFace f)
        {
            var ink = Ink.ToColor();
            Color wall = Color.Lerp(new Color(0.06f, 0.08f, 0.13f), new Color(0.19f, 0.24f, 0.36f), TdPitSide(f.Face));
            return Color.Lerp(wall, new Color(ink.r * 0.35f, ink.g * 0.35f, ink.b * 0.35f), 0.3f).WithAlpha(1f);
        }

        /// The plain arena's: smooth slate, the floor's lines running on down it and round it.
        void TdPitPlain(PitFace f, float down)
        {
            float lit = TdPitSide(f.Face);
            Color wall = TdPitSlate(f);
            PvWallQuad(f.P, f.Q, 0f, -down, wall);
            var line = Ink.ToColor().WithAlpha(0.2f + 0.16f * lit);
            V2 u = (f.Q - f.P).Normalized();
            float sq = game.FloorGridAt((f.P + f.Q) * 0.5f + f.Face, out V2 go);
            bool alongX = Mathf.Abs(f.Face.Y) > 0.5f;
            float p = alongX ? f.P.X : f.P.Y, q = alongX ? f.Q.X : f.Q.Y, o = alongX ? go.X : go.Y;
            float at = o + Mathf.Ceil((Mathf.Min(p, q) - o) / sq - 0.01f) * sq;  // (the one floor line that can meet a stretch this short)
            if (at < Mathf.Max(p, q) - 0.5f && down > PitSlab)
            {
                V2 on = f.P + u * Mathf.Abs(at - p);
                PvWallQuad(on - u * 0.6f, on + u * 0.6f, -PitSlab, -down, line);
            }
            PvWallQuad(f.P, f.Q, 0f, -Mathf.Min(down, PitSlab), Color.Lerp(wall, new Color(0.42f, 0.5f, 0.66f), 0.25f + 0.4f * lit).WithAlpha(1f));  // (the floor's cut edge)
        }

        /// The hologram under it all (ArPutHolo's look), from `top` to `down`: dark glass, its lines sinking, a bar of light rolling down it now and then.
        void TdPitHolo(PitFace f, float top, float down)
        {
            bool calm = arCalm || FxCalm;
            float on = calm ? 0.92f : 0.9f + 0.1f * Mathf.Sin(Time.time * 5f + f.P.X * 0.03f + f.P.Y * 0.05f), side = 0.7f + 0.3f * TdPitSide(f.Face);
            Color fill = new Color(ArVoid.r * 1.3f * side, ArVoid.g * 1.75f * side, ArVoid.b * 1.75f * side, 1f);
            PvWallQuad(f.P, f.Q, -top, -down, PitDeep);
            for (int i = 0; i + 1 < PitRows.Length && PitRows[i] < down; i++)
            {
                float a = Mathf.Max(top, PitRows[i]), b = Mathf.Min(down, PitRows[i + 1]);
                if (b > a)
                    PvGradQuad(f.P, f.Q, -a, -b, fill.WithAlpha(TdHoloLit(a)), fill.WithAlpha(TdHoloLit(b)), false);
            }
            const float step = 6f;
            float run = calm ? 0f : Mathf.Repeat(Time.time * 9f, step);
            for (float z = Mathf.Ceil((top - run) / step) * step + run; z < Mathf.Min(down, 200f); z += step)
                PvWallQuad(f.P, f.Q, -z, -z - 1.6f, ArGlass.WithAlpha(0.30f * on * side * TdHoloLit(z)));
            V2 u = (f.Q - f.P).Normalized();
            Color seam = ArGlass.WithAlpha(0.34f * on * TdHoloLit(top)), low = ArGlass.WithAlpha(0.34f * on * TdHoloLit(down));
            PvGradQuad(f.P, f.P + u * 0.9f, -top, -down, seam, low, false);
            for (float z = Mathf.Ceil(top / ArHalf + 0.01f) * ArHalf; z < down; z += ArHalf)
                PvWallQuad(f.P, f.Q, -z, -z - 1.2f, ArGlass.WithAlpha(0.42f * on * TdHoloLit(z)));
            if (!calm)
            {
                float bar = Mathf.Repeat(Time.time * 46f + (f.P.X + f.P.Y) * 0.02f, 260f);
                if (bar > top && bar - 14f < down)
                {
                    bool was = ArGlow();
                    PvWallQuad(f.P, f.Q, -Mathf.Max(top, bar - 14f), -Mathf.Min(down, bar), ArGlass.WithAlpha(0.16f * TdHoloLit(bar)));
                    pvGlowNow = was;
                }
            }
            if (top <= 0f)
                PvWallQuad(f.P, f.Q, 0f, -2.2f, ArGlass.WithAlpha(0.7f * on));
        }

        /// The hologram is its own light: it goes further down than the lit walls do.
        static float TdHoloLit(float down) => Mathf.Exp(-down / 135f);

        /// Flecks off the walls sinking down the shaft, turning from the wall's colour to the hologram's light.
        void TdPitFlecks(PitGroup g, PitShaft s, float t)
        {
            if (FxCalm)
                return;
            Color own = PitStoneHi.ToColor();
            if (ArOwn && arPics.TryGetValue(arNow.ShaftAt(g.Box.Pos.X, g.Box.Pos.Y, 0) ?? "", out var pic))
                own = Color.Lerp(pic.Mid, Color.white, 0.25f);
            bool was = ArGlow();
            const float deep = 150f;
            foreach (var b in g.In)
            {
                uint seed = (uint)(b.Pos.X * 7f + b.Pos.Y * 13f);
                int flecks = Mathf.Clamp((int)(b.HW * b.HH / 420f), 5, 26);
                for (int i = 0; i < flecks; i++)
                {
                    float h1 = Hash01(seed + (uint)i * 3u), h2 = Hash01(seed + (uint)i * 3u + 1u), h3 = Hash01(seed + (uint)i * 3u + 2u), d = (t * (0.08f + 0.07f * h1) + h3) % 1f, z = 2f + deep * d;
                    var at = PvToCam(b.Pos.X + (h1 * 2f - 1f) * b.HW * 0.95f, b.Pos.Y + (h2 * 2f - 1f) * b.HH * 0.95f, -z);
                    float r = 0.8f + 0.7f * h3;
                    ArTri2(at + new Vector3(-r, -r, 0f), at + new Vector3(r, -r, 0f), at + new Vector3(r, r, 0f), at + new Vector3(-r, r, 0f),
                        Color.Lerp(own, ArGlass, ArSmooth(s.From, s.To, z)).WithAlpha(0.6f * Mathf.Sin(d * Mathf.PI) * TdHoloLit(z)));
                }
            }
            pvGlowNow = was;
        }

        /// The line round it: gold, brightest on the far side where it catches the light.
        void TdPitLip(PitShaft s, float on)
        {
            float k = ArOwn ? 0.42f : 0.55f;
            foreach (var e in s.Edges)
            {
                bool far = (pvCam.x - e.A.X) * e.Face.X + (pvCam.y - e.A.Y) * e.Face.Y > 0f;
                PitEdgeLine(e, 0.6f, 0.6f, 1.3f, PitGold.WithAlpha((far ? k + 0.15f : k) * on));
            }
        }
    }
}
