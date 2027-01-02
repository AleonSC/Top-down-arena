using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Mystery doors (Core/MysteryDoors.cs, Docs/MysteryDoors.md step 3): the sealed door in the wall (the Hologram look), the reveal when one opens (the plate splits and slides into the wall, a ring and a flash), a price tag over each
    /// door and the keys by one (HUD), a violet mark on the minimap and the build map (lime once saved).
    public partial class ArenaApp
    {
        static readonly Rgba MysteryDark = new Rgba(0.06f, 0.03f, 0.08f),
            MysterySaved = new Rgba(0.6f, 1f, 0.35f), MysteryHolo = new Rgba(0.95f, 0.35f, 1f), MysteryHot2 = new Rgba(1f, 0.8f, 1f);

        /// A door's tier colour (owner Dec 3, Docs/MysteryDoors.md "Tiers"): I steel blue, II gold, III the HUD's danger red (fixed colours:
        /// CrtStyle.Ink follows a screen's accent, gold on the build map).
        internal static Color MysteryTierColor(MysteryTier t) => t == MysteryTier.I ? CrtStyle.Steel : t == MysteryTier.II ? CrtStyle.Gold : CrtStyle.HudDanger;
        static Rgba MysteryTierInk(MysteryTier t, float a = 1f) => MysteryTierColor(t).ToRgba(a);
        static string MysteryTierName(MysteryTier t) => t == MysteryTier.I ? "I" : t == MysteryTier.II ? "II" : "III";
        static int MysteryPips(MysteryTier t) => (int)t + 1;

        /// A red door's "?" and marks (Docs/OneCellRooms.md): the HUD's danger red, lit enough to read on the dark plate.
        static readonly Rgba MysteryRed = new Rgba(1f, 0.24f, 0.2f);

        /// The colour of a door's "?": white, or red on a red door.
        static Rgba MysteryMarkInk(MysteryDoor d, float a = 1f) => d.Red ? MysteryRed.WithAlpha(a) : new Rgba(1f, 0.97f, 1f, a);

        /// The middle of a door's mark on the maps: a red door's red, a tier's colour when the tiers are on, else dark.
        static Rgba MysteryCoreInk(MysteryDoor d) => d.Red ? MysteryRed : Mystery.Tiers ? MysteryTierInk(d.Tier) : MysteryDark;

        /// A tier's pips: n small diamonds in a row along `al`, centred on c (a dark rim under each so they read on any floor).
        void DrawTierPips(V2 c, V2 al, MysteryTier t, float s, float gap, float a)
        {
            int n = MysteryPips(t);
            V2 ac = new V2(-al.Y, al.X);
            var ink = MysteryTierInk(t, a);
            for (int j = 0; j < n; j++)
            {
                V2 p = c + al * ((j - (n - 1) / 2f) * gap);
                SetColor(MysteryDark.WithAlpha(0.9f * a));
                Quad(p - al * (s + 1.5f), p - ac * (s + 1.5f), p + al * (s + 1.5f), p + ac * (s + 1.5f));
                SetColor(ink);
                Quad(p - al * s, p - ac * s, p + al * s, p + ac * s);
            }
        }

        /// Every sealed door, over the walls (after DrawGates; the reveals: DrawMysteryInside).
        void DrawMysteryDoors()
        {
            if (!game.ExpandingOn)
                return;
            VaultReady();
            float t = game.AnimT;
            for (int i = 0; i < game.MysteryDoors.Count; i++)
                DrawMysteryDoor(game.MysteryDoors[i], t, i * 1.7f, -1f);
        }

        internal static System.Func<ArenaApp, MysteryDoor, float, float, float, bool> mysteryMock;  // (Tools/Preview/ShotDoorMock.cs: the looks that weren't picked)

        /// One door: the Hologram look the owner picked (Nov 17), made to stand out from the cyan walls: a dark plate that hides the wall
        /// behind it, a bright magenta-violet field with drifting scan lines, corner brackets that reach past the wall, a soft halo and a
        /// white "?" (lime instead of violet once someone saved it), a red door: a red "?" and red brackets. age: seconds into its reveal, or below 0 while sealed. The opening
        /// (the Slats, owner's pick Dec 2 2026, claude.ai artifact "Mystery Room Reveal", door 2): the brackets clamp in and fade, the
        /// "?" and the halo fade, and the plate splits into six slats that fold flat into the wall line, the middle ones first.
        void DrawMysteryDoor(MysteryDoor d, float t, float seed, float age)
        {
            if (mysteryMock != null && mysteryMock(this, d, t, seed, age))
                return;
            if (PvMysteryVault(d, t, seed, age))
                return;  // (the 3D view: the vault in light, Views/Models/MysteryVault.cs)
            V2 c = d.Pos, along = d.Vertical ? new V2(0f, 1f) : new V2(1f, 0f), across = d.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            float half = Rooms.DoorW / 2f, wt = Rooms.WallT / 2f + 4f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * 3f + seed);
            float flick = 0.88f + 0.12f * Mathf.Sin(t * 23f + seed * 3f);
            var ink = d.Saver != 0 ? MysterySaved : MysteryHolo;
            bool sealedNow = age < 0f;
            float halo = sealedNow ? 1f : 1f - Smooth(age / 0.45f), brackets = sealedNow ? 1f : 1f - Smooth((age - 0.05f) / 0.2f);
            float clamp = sealedNow ? 0f : 10f * MEaseOut(age / 0.15f), mark = sealedNow ? 1f : 1f - Smooth(age / 0.14f);
            if (halo > 0f)
            {
                SetColor(ink.WithAlpha(0.16f * pulse * halo));  // the halo
                Quad(c - along * (half + 18f) - across * (wt + 18f), c + along * (half + 18f) - across * (wt + 18f), c + along * (half + 18f) + across * (wt + 18f), c - along * (half + 18f) + across * (wt + 18f));
            }
            if (PvMysteryDoorModel(d, t, seed, age, ink, pulse, flick, brackets, clamp, mark))
                return;  // (a camera view without it: plain blocks, Views/Models/MysteryDoorModel.cs)
            if (brackets > 0f)
            {
                float b = 14f, ob = wt + 7f - clamp * 0.6f;  // the corner brackets, past the wall on both sides (clamping in as it opens)
                foreach (int sa in new[] { -1, 1 })
                    foreach (int sc in new[] { -1, 1 })
                    {
                        V2 corner = c + along * (sa * (half + 4f - clamp)) + across * (sc * ob);
                        var bink = d.Tier == MysteryTier.III && d.Saver == 0 ? MysteryTierInk(MysteryTier.III) : ink;  // (tier III: danger-red brackets)
                        Line(corner, corner - along * (sa * b), 3f, bink.WithAlpha(0.95f * brackets));
                        Line(corner, corner - across * (sc * b), 3f, bink.WithAlpha(0.95f * brackets));
                    }
            }
            if (sealedNow)
                DrawMysteryPlate(c, along, across, half, wt, ink, flick, t);
            else
            {
                const int n = 6;
                float sh = 2f * half / n;
                for (int i = 0; i < n; i++)  // the slats: each folds across to the wall line, a white seam down it as it goes
                {
                    float from = 0.12f + Mathf.Abs(i - (n - 1) / 2f) * 0.07f, k = MEaseIn((age - from) / 0.3f);
                    if (k >= 1f)
                        continue;
                    float lo = -half + i * sh + 1f, hi = lo + sh - 2f, w = wt * (1f - k), glow = Mathf.Sin(Mathf.PI * k);
                    V2 p0 = c + along * lo, p1 = c + along * hi;
                    SetColor(MysteryDark.WithAlpha(0.92f));
                    Quad(p0 - across * w, p1 - across * w, p1 + across * w, p0 + across * w);
                    SetColor(ink.WithAlpha(0.32f * flick + 0.4f * glow));
                    Quad(p0 - across * w, p1 - across * w, p1 + across * w, p0 + across * w);
                    Line(p0 - across * w, p1 - across * w, 2f, ink.WithAlpha(0.95f));
                    Line(p0 + across * w, p1 + across * w, 2f, ink.WithAlpha(0.95f));
                    if (k > 0f)
                        Line(p0, p1, 2f, new Rgba(1f, 1f, 1f, glow));
                }
            }
            if (mark > 0.02f)
                DrawMysteryMarks(d, c, along, half, ink, pulse, mark);
        }

        /// The sealed door's plate (hides the wall's cyan stripes): dark, washed with its colour, scan lines drifting along it, edges lit.
        void DrawMysteryPlate(V2 c, V2 along, V2 across, float half, float wt, Rgba ink, float flick, float t)
        {
            SetColor(MysteryDark.WithAlpha(0.92f));
            Quad(c - along * half - across * wt, c + along * half - across * wt, c + along * half + across * wt, c - along * half + across * wt);
            SetColor(ink.WithAlpha(0.32f * flick));
            Quad(c - along * half - across * wt, c + along * half - across * wt, c + along * half + across * wt, c - along * half + across * wt);
            for (int k = 0; k < 5; k++)  // scan lines drifting along the door
            {
                float at = -half + 2f * half * Mathf.Repeat(t * 0.35f + k / 5f, 1f);
                if (at > -half + 1f && at < half - 1f)
                    Line(c + along * at - across * wt, c + along * at + across * wt, 1.5f, MysteryHot2.WithAlpha(0.45f * flick));
            }
            Line(c - along * half - across * wt, c + along * half - across * wt, 2.5f, ink.WithAlpha(0.95f));
            Line(c - along * half + across * wt, c + along * half + across * wt, 2.5f, ink.WithAlpha(0.95f));
        }

        /// The door's marks: a white "?" (red on a red door; a coloured glow under it), with the tiers on its pips either side, faded by `mark`.
        void DrawMysteryMarks(MysteryDoor d, V2 c, V2 along, float half, Rgba ink, float pulse, float mark)
        {
            float pipAt = half * 0.58f;
            if (Mystery.Tiers)
            {
                DrawTierPips(c - along * pipAt, along, d.Tier, 5f, 14f, mark);
                DrawTierPips(c + along * pipAt, along, d.Tier, 5f, 14f, mark);
            }
            DrawQuestionMark(c, 15f, (d.Red ? MysteryDark : ink).WithAlpha(0.6f * mark), 6f);
            DrawQuestionMark(c, 15f, MysteryMarkInk(d, 0.95f * (0.85f + 0.15f * pulse) * mark), 3f);
        }

        // (clamped: PickIntro's EaseOut and LobbyEnter's EaseInOut take 0-1 only; PathsUi's Smooth clamps)
        static float MEaseOut(float k) => EaseOut(Mathf.Clamp01(k));
        static float MEaseIn(float k) => EaseInOut(Mathf.Clamp01(k));

        /// A "?" drawn with lines: a hook (an arc), a short stem and a dot.
        void DrawQuestionMark(V2 c, float size, Rgba col, float width)
        {
            float r = size * 0.42f;
            V2 hook = c + new V2(0f, -size * 0.35f);
            Arc(hook, r, width, col, 14, -Mathf.PI * 1.05f, Mathf.PI * 1.55f);
            V2 bend = hook + V2.FromAngle(Mathf.PI * 0.5f) * r;
            Line(bend, bend + new V2(0f, size * 0.32f), width, col);
            Circle(c + new V2(0f, size * 0.62f), width * 0.85f, col, 8);
        }

        /// The reveal (owner's order, Dec 2 2026, claude.ai artifact "Mystery Room Reveal"): the door folds away (its slats), a ring goes
        /// out from the doorway, the new room's outline draws itself in (the Twin Trace), then its inside materializes tile by tile (the
        /// Tile build, DrawMysteryInside) and its enemies warp in last (MysteryWarp).
        void DrawMysteryReveal(MysteryReveal rv, float age)
        {
            var d = rv.Door;
            if (age < 0.7f)
                DrawMysteryDoor(d, game.AnimT, 0f, age);
            float k = (age - 0.15f) / 0.85f;
            if (k > 0f && k < 1f)
                Arc(d.Pos, 20f + 160f * MEaseOut(k), 3f * (1f - k) + 1f, MysteryHolo.WithAlpha(0.55f * (1f - k)), 40);
        }

        /// After the props, under the players and enemies: each reveal's not-yet-built tiles hide the new room's floor, fog, layout and
        /// props, then its outline traces over them and its door folds away.
        void DrawMysteryInside()
        {
            if (!game.ExpandingOn || game.MysteryOpened.Count == 0)
                return;
            foreach (var rv in game.MysteryOpened)
            {
                float age = game.AnimT - rv.At;
                if (age < 0f || age >= Game.RevealTime)
                    continue;
                var tr = MysteryTraceOf(rv);
                if (tr != null)
                {
                    DrawTileBuild(tr, age);
                    DrawTwinTrace(tr, age);
                }
                DrawMysteryReveal(rv, age);
            }
        }

        // ---- The Tile build (owner's pick, Dec 2 2026, option B): the floor's 100 px tiles flip on in a ripple out from the door, a few
        // 50 px bits at a time with a violet outline flash, everything on them showing as they land.
        const float TileFrom = 1.35f, TileSpread = 0.65f, TileJitter = 0.12f, TileTime = 0.22f, TileStep = 100f;
        static readonly Rgba Unbuilt = new Rgba(0.05f, 0.06f, 0.09f);  // (the arena's backdrop past its walls)

        /// How far the tile at (x, y) (its middle) has come in, 0 to 1.
        static float TileIn(MysteryTrace tr, float x, float y, float age)
        {
            float d = (new V2(x, y) - tr.Door).Length / Mathf.Max(1f, tr.TileFar);
            return Mathf.Clamp01((age - TileFrom - d * TileSpread - Hash01(x, y) * TileJitter) / TileTime);
        }

        static float Hash01(float a, float b)
        {
            float h = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        void DrawTileBuild(MysteryTrace tr, float age)
        {
            if (age >= TileFrom + TileSpread + TileJitter + TileTime)
                return;
            float frame = Mathf.Floor(game.AnimT * 30f);
            foreach (var b in tr.Boxes)
            {
                if (!WallSeen(b.X0, b.Y0, b.X1, b.Y1))
                    continue;
                for (float x0 = Mathf.Floor(b.X0 / TileStep) * TileStep; x0 < b.X1; x0 += TileStep)
                    for (float y0 = Mathf.Floor(b.Y0 / TileStep) * TileStep; y0 < b.Y1; y0 += TileStep)
                    {
                        float x = Mathf.Max(x0, b.X0), y = Mathf.Max(y0, b.Y0), x1 = Mathf.Min(x0 + TileStep, b.X1), y1 = Mathf.Min(y0 + TileStep, b.Y1);
                        if (x1 - x < 1f || y1 - y < 1f)
                            continue;
                        float k = TileIn(tr, x0 + TileStep / 2f, y0 + TileStep / 2f, age);
                        if (k >= 1f)
                            continue;
                        FillRect(x, y, x1 - x, y1 - y, Unbuilt.WithAlpha(1f - Smooth(k)));
                        if (k <= 0f)
                            continue;
                        if (k < 0.5f)  // the bits flickering on
                            for (int sx = 0; sx < 2; sx++)
                                for (int sy = 0; sy < 2; sy++)
                                    if (Hash01(x0 + sx * 7f + frame, y0 + sy * 3f) < k * 2f)
                                    {
                                        float bx = x0 + sx * TileStep / 2f, by = y0 + sy * TileStep / 2f;
                                        float cx0 = Mathf.Max(bx, x), cy0 = Mathf.Max(by, y), cx1 = Mathf.Min(bx + TileStep / 2f, x1), cy1 = Mathf.Min(by + TileStep / 2f, y1);
                                        if (cx1 > cx0 && cy1 > cy0)
                                            FillRect(cx0, cy0, cx1 - cx0, cy1 - cy0, MysteryHolo.WithAlpha(0.3f));
                                    }
                        var edge = MysteryHolo.Mix(MysteryHot2, k).WithAlpha(1f - k);
                        Line(new V2(x + 1f, y + 1f), new V2(x1 - 1f, y + 1f), 2f, edge);
                        Line(new V2(x + 1f, y1 - 1f), new V2(x1 - 1f, y1 - 1f), 2f, edge);
                        Line(new V2(x + 1f, y + 1f), new V2(x + 1f, y1 - 1f), 2f, edge);
                        Line(new V2(x1 - 1f, y + 1f), new V2(x1 - 1f, y1 - 1f), 2f, edge);
                    }
            }
        }

        /// 1 unless `p` is in (or on a new wall of) a room a mystery door is still revealing: then how far the reveal has shown it
        /// (its new walls as the trace cools, its inside as its tile lands). For what draws past the Tile build's cover: the walls'
        /// light (WallSpillLook.cs).
        float MysteryShownAt(V2 p)
        {
            if (FxCalm || !game.ExpandingOn || game.MysteryOpened.Count == 0)
                return 1f;
            float shown = 1f;
            foreach (var rv in game.MysteryOpened)
            {
                float age = game.AnimT - rv.At;
                if (age < 0f || age >= Game.RevealTime)
                    continue;
                var tr = MysteryTraceOf(rv);
                if (tr == null)
                    continue;
                for (int i = 0; i < tr.Hide.Count; i += 4)
                    if (p.X >= tr.Hide[i] - 4f && p.X <= tr.Hide[i + 2] + 4f && p.Y >= tr.Hide[i + 1] - 4f && p.Y <= tr.Hide[i + 3] + 4f)
                        shown = Mathf.Min(shown, TraceWallsIn(age));
                foreach (var b in tr.Boxes)
                    if (p.X > b.X0 - 2f && p.X < b.X1 + 2f && p.Y > b.Y0 - 2f && p.Y < b.Y1 + 2f)
                    {
                        float x = Mathf.Floor(Mathf.Clamp(p.X, b.X0, b.X1 - 1f) / TileStep) * TileStep, y = Mathf.Floor(Mathf.Clamp(p.Y, b.Y0, b.Y1 - 1f) / TileStep) * TileStep;
                        shown = Mathf.Min(shown, Smooth(TileIn(tr, x + TileStep / 2f, y + TileStep / 2f, age)));
                    }
            }
            return shown;
        }

        /// Is any mystery reveal playing (with Visual effects on)?
        bool MysteryRevealOn()
        {
            if (FxCalm || !game.ExpandingOn)
                return false;
            foreach (var rv in game.MysteryOpened)
                if (game.AnimT >= rv.At && game.AnimT - rv.At < Game.RevealTime)
                    return true;
            return false;
        }

        // ---- The warp-in: a new room's enemies come last, each a red ring closing on its spot, a pop and a white flash.
        const float WarpFrom = 2.25f, WarpTime = 0.35f;

        /// For the enemy loop (WorldRenderer.cs): true if the enemy at `p` is still warping into a room a mystery door just opened (its
        /// ring drawn here; the enemy shows from partway through).
        bool MysteryWarp(V2 p, int id, float radius)
        {
            float k = MysteryWarpAt(p, id);
            if (k >= 1f)
                return false;
            if (k <= 0f)
                return true;
            var red = new Rgba(1f, 0.33f, 0.33f);
            Arc(p, radius + 6f + 40f * (1f - MEaseOut(k)), 2.5f, red.WithAlpha(0.9f * (1f - 0.6f * k)), 28);
            if (k > 0.45f)
                Circle(p, (radius + 8f) * (1f - k) / 0.55f, new Rgba(1f, 1f, 1f, 0.7f * (1f - k) / 0.55f), 18);
            return k < 0.45f;
        }

        /// 1 unless `p` is in a room a mystery door just opened: then how far its enemy has warped in.
        float MysteryWarpAt(V2 p, int id)
        {
            if (FxCalm || !game.ExpandingOn || game.MysteryOpened.Count == 0)
                return 1f;
            int area = game.CurrentWorld.AreaAt(p);
            foreach (var rv in game.MysteryOpened)
                if (area - 1 >= rv.RoomsFrom && area - 1 < rv.RoomsTo)
                {
                    float age = game.AnimT - rv.At;
                    if (age < 0f || age >= Game.RevealTime)
                        return 1f;
                    return Mathf.Clamp01((age - WarpFrom - (id % 5) * 0.05f) / WarpTime);
                }
            return 1f;
        }

        // ---- The Twin Trace (owner's pick, Dec 2 2026; claude.ai artifact "Mystery Room Openings", option A): two violet sparks leave
        // the doorway and race round the new room's outline in opposite ways, meet at the far side in a flash, and the line cools into
        // the wall colour while the room's own walls (hidden till then, LayoutLook.cs) fade in. Only the new room animates.
        const float TraceFrom = 0.35f, TraceTime = 0.9f, TraceCool = 0.3f;  // (the walls are solid by 1.55 s; then the Tile build)

        /// One opening's outline: its segments with their distance from the doorway along it (both ends), and the stretches of wall only
        /// the new rooms have (x0, y0, x1, y1 each), hidden until the trace has gone round.
        sealed class MysteryTrace
        {
            public float At;
            public V2 Door;
            public readonly List<V2> A = new List<V2>(), B = new List<V2>();
            public readonly List<float> DA = new List<float>(), DB = new List<float>();
            public readonly List<float> Hide = new List<float>();
            public float Far;   // the farthest point's distance (where the sparks meet)
            public V2 FarAt;
            public readonly List<Rect4> Boxes = new List<Rect4>();  // the new rooms' floor inside their walls (the Tile build)
            public float TileFar;  // the farthest tile corner from the door
        }

        readonly List<MysteryTrace> mysteryTraces = new List<MysteryTrace>();

        /// The trace for this opening (built once, kept while the reveal plays); null with Visual effects off or with no new rooms.
        MysteryTrace MysteryTraceOf(MysteryReveal rv)
        {
            if (FxCalm || rv.RoomsTo <= rv.RoomsFrom || rv.RoomsTo > game.Expanded.Count)
                return null;
            mysteryTraces.RemoveAll(o => game.AnimT - o.At > Game.RevealTime || game.AnimT < o.At);
            foreach (var o in mysteryTraces)
                if (o.At == rv.At && o.Door.CloserThan(rv.Door.Pos, 1f))
                    return o;
            var tr = BuildMysteryTrace(rv);
            mysteryTraces.Add(tr);
            return tr;
        }

        MysteryTrace BuildMysteryTrace(MysteryReveal rv)
        {
            var tr = new MysteryTrace { At = rv.At, Door = rv.Door.Pos };
            var fresh = new List<Rect4>();
            for (int i = rv.RoomsFrom; i < rv.RoomsTo; i++)
            {
                var r = game.Expanded[i];
                fresh.Add(new Rect4(r.X, r.Y, r.X1, r.Y1));
            }
            var old = new List<Rect4>();
            var areas = game.CurrentWorld.Areas;
            for (int i = 0; i < areas.Length; i++)
                if (i < rv.RoomsFrom + 1 || i >= rv.RoomsTo + 1)  // (area i is room i - 1; area 0 the hub)
                    old.Add(new Rect4(areas[i].Min.X, areas[i].Min.Y, areas[i].Max.X, areas[i].Max.Y));
            // Each new box's edges, less where another new box sits against it (no wall there): the outline. Less also where an old
            // area sits against it: the new walls (the rest was wall already).
            var newWalls = new List<V2>();  // pairs: each stretch's ends
            for (int bi = 0; bi < fresh.Count; bi++)
            {
                var b = fresh[bi];
                for (int e = 0; e < 4; e++)
                {
                    bool flat = e < 2;
                    float at = e == 0 ? b.Y0 : e == 1 ? b.Y1 : e == 2 ? b.X0 : b.X1;
                    float lo = flat ? b.X0 : b.Y0, hi = flat ? b.X1 : b.Y1;
                    var line = new List<float> { lo, hi };
                    for (int oi = 0; oi < fresh.Count; oi++)
                        if (oi != bi)
                            CutAgainst(line, fresh[oi], e, at);
                    for (int s = 0; s < line.Count; s += 2)
                    {
                        tr.A.Add(flat ? new V2(line[s], at) : new V2(at, line[s]));
                        tr.B.Add(flat ? new V2(line[s + 1], at) : new V2(at, line[s + 1]));
                    }
                    foreach (var o in old)
                        CutAgainst(line, o, e, at);
                    for (int s = 0; s < line.Count; s += 2)
                    {
                        newWalls.Add(flat ? new V2(line[s], at) : new V2(at, line[s]));
                        newWalls.Add(flat ? new V2(line[s + 1], at) : new V2(at, line[s + 1]));
                    }
                }
            }
            // The Tile build's boxes: each new box, in from every side that is wall (not a seam with another new box), so the walls stay clear.
            float inset = Rooms.WallT / 2f + 8f;  // (clear of the walls' rims too)
            foreach (var b in fresh)
            {
                float x0 = b.X0, y0 = b.Y0, x1 = b.X1, y1 = b.Y1;
                for (int e = 0; e < 4; e++)
                {
                    bool flat = e < 2;
                    float at = e == 0 ? b.Y0 : e == 1 ? b.Y1 : e == 2 ? b.X0 : b.X1;
                    var line = new List<float> { flat ? b.X0 : b.Y0, flat ? b.X1 : b.Y1 };
                    foreach (var o in fresh)
                        if (!o.Equals(b))
                            CutAgainst(line, o, e, at);
                    if (line.Count == 0)
                        continue;
                    if (e == 0) y0 += inset; else if (e == 1) y1 -= inset; else if (e == 2) x0 += inset; else x1 -= inset;
                }
                if (x1 > x0 && y1 > y0)
                    tr.Boxes.Add(new Rect4(x0, y0, x1, y1));
                foreach (var corner in new[] { new V2(b.X0, b.Y0), new V2(b.X1, b.Y0), new V2(b.X0, b.Y1), new V2(b.X1, b.Y1) })
                    tr.TileFar = Mathf.Max(tr.TileFar, (corner - rv.Door.Pos).Length);
            }
            // The hidden boxes: each new stretch's wall, squared off past an end where another new stretch turns the corner, held back
            // from an end where it meets an old wall (that wall's own box stays).
            float t = Rooms.WallT / 2f + 2f;
            for (int i = 0; i < newWalls.Count; i += 2)
            {
                V2 p = newWalls[i], q = newWalls[i + 1];
                bool flat = p.Y == q.Y;
                float ep = CornerOfNew(newWalls, i, p) ? -t : t, eq = CornerOfNew(newWalls, i, q) ? t : -t;
                if (flat)
                    AddHide(tr.Hide, p.X + ep, p.Y - t, q.X + eq, q.Y + t);
                else
                    AddHide(tr.Hide, p.X - t, p.Y + ep, q.X + t, q.Y + eq);
            }
            // The door splits the stretch it sits on; distances out from it along the outline (a few dozen points: plain relaxation).
            for (int i = 0; i < tr.A.Count; i++)
            {
                V2 a = tr.A[i], b = tr.B[i], dp = rv.Door.Pos;
                bool on = a.Y == b.Y ? Mathf.Abs(dp.Y - a.Y) < 2f && dp.X > a.X && dp.X < b.X : Mathf.Abs(dp.X - a.X) < 2f && dp.Y > a.Y && dp.Y < b.Y;
                if (!on)
                    continue;
                V2 m = a.Y == b.Y ? new V2(dp.X, a.Y) : new V2(a.X, dp.Y);
                tr.B[i] = m;
                tr.A.Add(m);
                tr.B.Add(b);
                tr.Door = m;
                break;
            }
            int n = tr.A.Count;
            for (int i = 0; i < n; i++)
            {
                tr.DA.Add(tr.A[i].CloserThan(tr.Door, 1f) ? 0f : float.MaxValue);
                tr.DB.Add(tr.B[i].CloserThan(tr.Door, 1f) ? 0f : float.MaxValue);
            }
            if (!tr.DA.Exists(v => v == 0f) && !tr.DB.Exists(v => v == 0f) && n > 0)  // (no door on the outline: start from the nearest end)
            {
                int best = 0;
                for (int i = 1; i < n; i++)
                    if ((tr.A[i] - rv.Door.Pos).Length < (tr.A[best] - rv.Door.Pos).Length)
                        best = i;
                tr.DA[best] = 0f;
                tr.Door = tr.A[best];
            }
            for (bool moved = true; moved;)
            {
                moved = false;
                for (int i = 0; i < n; i++)
                {
                    float len = (tr.B[i] - tr.A[i]).Length;
                    if (tr.DA[i] + len < tr.DB[i] - 0.01f) { tr.DB[i] = tr.DA[i] + len; moved = true; }
                    if (tr.DB[i] + len < tr.DA[i] - 0.01f) { tr.DA[i] = tr.DB[i] + len; moved = true; }
                    for (int j = 0; j < n; j++)  // (ends that meet share their distance)
                    {
                        if (j == i)
                            continue;
                        moved |= Share(tr, i, j);
                    }
                }
            }
            for (int i = 0; i < n; i++)
            {
                if (tr.DA[i] == float.MaxValue || tr.DB[i] == float.MaxValue)
                    continue;
                float len = (tr.B[i] - tr.A[i]).Length, meet = (tr.DA[i] + tr.DB[i] + len) / 2f;
                if (meet > tr.Far)
                {
                    tr.Far = meet;
                    tr.FarAt = tr.A[i] + (tr.B[i] - tr.A[i]) * ((meet - tr.DA[i]) / Mathf.Max(1f, len));
                }
            }
            return tr;
        }

        struct Rect4
        {
            public float X0, Y0, X1, Y1;
            public Rect4(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        }

        /// Takes out of `line` (pairs lo, hi along edge `e` of a box, at `at`) where box `o` sits against that edge from outside.
        static void CutAgainst(List<float> line, Rect4 o, int e, float at)
        {
            bool flat = e < 2;
            float face = e == 0 ? o.Y1 : e == 1 ? o.Y0 : e == 2 ? o.X1 : o.X0;  // (o's side that would touch this edge)
            if (Mathf.Abs(face - at) > 1f)
                return;
            float olo = flat ? o.X0 : o.Y0, ohi = flat ? o.X1 : o.Y1;
            for (int s = line.Count - 2; s >= 0; s -= 2)
            {
                float lo = line[s], hi = line[s + 1];
                if (ohi <= lo + 0.5f || olo >= hi - 0.5f)
                    continue;
                line.RemoveRange(s, 2);
                if (ohi < hi - 0.5f) line.InsertRange(s, new[] { ohi, hi });
                if (olo > lo + 0.5f) line.InsertRange(s, new[] { lo, olo });
            }
        }

        /// Does another new stretch (not pair i) end at p (a corner both are part of)?
        static bool CornerOfNew(List<V2> walls, int i, V2 p)
        {
            for (int j = 0; j < walls.Count; j += 2)
                if (j != i && (walls[j].CloserThan(p, 1f) || walls[j + 1].CloserThan(p, 1f)))
                    return true;
            return false;
        }

        static void AddHide(List<float> to, float x0, float y0, float x1, float y1)
        {
            if (x1 - x0 < 1f || y1 - y0 < 1f)
                return;
            to.Add(x0); to.Add(y0); to.Add(x1); to.Add(y1);
        }

        /// Ends of segments i and j at the same point take the shorter distance; true if one moved.
        static bool Share(MysteryTrace tr, int i, int j)
        {
            bool moved = false;
            for (int a = 0; a < 2; a++)
                for (int b = 0; b < 2; b++)
                {
                    V2 pi = a == 0 ? tr.A[i] : tr.B[i], pj = b == 0 ? tr.A[j] : tr.B[j];
                    if (!pi.CloserThan(pj, 1f))
                        continue;
                    float di = a == 0 ? tr.DA[i] : tr.DB[i], dj = b == 0 ? tr.DA[j] : tr.DB[j];
                    if (di < dj - 0.01f)
                    {
                        if (b == 0) tr.DA[j] = di; else tr.DB[j] = di;
                        moved = true;
                    }
                }
            return moved;
        }

        /// How far the new walls have come in (0: hidden, 1: drawn as usual) `age` seconds into a reveal.
        static float TraceWallsIn(float age) => Mathf.Clamp01((age - TraceFrom - TraceTime) / TraceCool);

        /// LayoutLook.cs, before the walls: the new rooms' own walls held back while their outline traces in (x0, y0, x1, y1, alpha each).
        void MysteryWallHides(List<float> to)
        {
            to.Clear();
            if (FxCalm || !game.ExpandingOn)
                return;
            foreach (var rv in game.MysteryOpened)
            {
                float age = game.AnimT - rv.At;
                if (age < 0f || age >= Game.RevealTime)
                    continue;
                var tr = MysteryTraceOf(rv);
                if (tr == null)
                    continue;
                float a = TraceWallsIn(age);
                if (a >= 1f)
                    continue;
                for (int i = 0; i < tr.Hide.Count; i += 4)
                {
                    to.Add(tr.Hide[i]); to.Add(tr.Hide[i + 1]); to.Add(tr.Hide[i + 2]); to.Add(tr.Hide[i + 3]); to.Add(a);
                }
            }
        }

        void DrawTwinTrace(MysteryTrace tr, float age)
        {
            if (tr.Far <= 0f)
                return;
            float u = Mathf.Clamp01((age - TraceFrom) / TraceTime), e = u < 0.5f ? 2f * u * u : 1f - 2f * (1f - u) * (1f - u);
            float front = e * tr.Far, cool = TraceWallsIn(age), a = 1f - cool;
            if (u <= 0f || a <= 0f)
                return;
            var col = MysteryHolo.Mix(Ink, cool);
            for (int i = 0; i < tr.A.Count; i++)
            {
                if (tr.DA[i] == float.MaxValue || tr.DB[i] == float.MaxValue)
                    continue;
                V2 p = tr.A[i], q = tr.B[i], dir = q - p;
                float len = dir.Length;
                if (len < 1f)
                    continue;
                dir = dir * (1f / len);
                float lp = Mathf.Clamp(front - tr.DA[i], 0f, len), lq = Mathf.Clamp(front - tr.DB[i], 0f, len);
                if (lp + lq >= len)
                {
                    TraceLine(p, q, col, a);
                    continue;
                }
                if (lp > 0f)
                {
                    TraceLine(p, p + dir * lp, col, a);
                    if (u < 1f) TraceSpark(p + dir * lp, i);
                }
                if (lq > 0f)
                {
                    TraceLine(q, q - dir * lq, col, a);
                    if (u < 1f) TraceSpark(q - dir * lq, i + 0.5f);
                }
            }
            float f = Mathf.Clamp01((age - TraceFrom - TraceTime + 0.05f) / 0.4f);  // the sparks meet: a flash and a ring
            if (f > 0f && f < 1f)
            {
                Arc(tr.FarAt, 10f + 70f * f, 5f * (1f - f) + 1f, MysteryHot2.WithAlpha(1f - f), 28);
                Circle(tr.FarAt, 26f * (1f - f), new Rgba(1f, 1f, 1f, 0.9f * (1f - f)), 20);
            }
        }

        /// The traced line: a wide faint glow, a narrower one and a bright core.
        void TraceLine(V2 a, V2 b, Rgba col, float alpha)
        {
            Line(a, b, 18f, col.WithAlpha(0.12f * alpha));
            Line(a, b, 8f, col.WithAlpha(0.3f * alpha));
            Line(a, b, 3f, col.Mix(new Rgba(1f, 1f, 1f), 0.4f).WithAlpha(alpha));
        }

        /// A spark at the head of a trace: a soft disc, a white core and bits flicking off it.
        void TraceSpark(V2 at, float seed)
        {
            Circle(at, 14f, MysteryHolo.WithAlpha(0.3f), 16);
            Circle(at, 6f, new Rgba(1f, 1f, 1f), 12);
            float frame = Mathf.Floor(game.AnimT * 30f);
            for (int k = 0; k < 5; k++)
            {
                float h = Mathf.Sin(frame * 12.9898f + seed * 78.233f + k * 37.719f) * 43758.5453f;
                h -= Mathf.Floor(h);
                float ang = h * MathX.Tau, dist = 6f + 14f * Mathf.Repeat(h * 7.13f, 1f);
                V2 o = at + V2.FromAngle(ang) * dist;
                Line(o, o + V2.FromAngle(ang) * 3f, 2.5f, MysteryHot2.WithAlpha(0.5f + 0.5f * Mathf.Repeat(h * 3.7f, 1f)));
            }
        }

        /// DrawHud: a price tag over every door, and by one the keys to open (G) or save (X) it.
        void DrawMysteryHint()
        {
            var me = game.Me;
            if (me == null || !game.ExpandingOn || game.MysteryDoors.Count == 0)
                return;
            int near = me.Downed ? -1 : game.MysteryNear(me.Pos);
            bool tall = pvView && pvCamReady && !pvEye;  // (the 3D view: the tags stand over the door, not on its face)
            for (int i = 0; i < game.MysteryDoors.Count; i++)
            {
                var d = game.MysteryDoors[i];
                V2 at = tall ? PvToUi(d.Pos, PvWallH + 6f) + new V2(0f, 8f) : ToUi(d.Pos);
                bool saved = d.Saver != 0, mine = d.Saver == game.MyId;
                bool afford = game.SpendableVectors(me) >= d.Price;
                if (i == near)
                {
                    string open = Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant(), save = Keybinds.KeyName(Keybinds.Get(KeyAction.DiscardItem)).ToUpperInvariant();
                    string text = open + "  OPEN  " + d.Price + " VECTORS   ·   " + save + (mine ? "  UNSAVE" : saved ? "  SAVED" : "  SAVE");
                    V2 over = ToUi(me.Disp);  // (over you, not over the door it would hide)
                    var r = new Rect(over.X - 130f, over.Y - 78f, 260f, 22f);
                    if (tall && !d.Vertical && at.Y < over.Y - 40f)  // (a door above you on the screen: over it)
                        r = new Rect(at.X - 130f, Mathf.Max(24f, at.Y - (afford ? 44f : 58f)), 260f, 22f);
                    if (Mystery.Tiers || d.Red)
                    {
                        var tr = new Rect(r.x, r.y - 18f, r.width, 15f);  // over the keys: a red door's warning, or its tier
                        Ui.Pill(new Rect(r.x + 24f, tr.y - 1f, r.width - 48f, tr.height + 1f), new Color(0f, 0f, 0f, 0.6f));
                        Ui.Label(tr, d.Red ? "RED DOOR  ·  ELITES GUARD A RELIC" : "TIER " + MysteryTierName(d.Tier) + "  ·  " + MysteryTierBlurb(d.Tier), 10,
                            d.Red ? MysteryRed.ToColor() : MysteryTierColor(d.Tier), TextAnchor.MiddleCenter, true);
                    }
                    Ui.Pill(r, afford ? new Color(0.95f, 0.35f, 1f, 0.92f) : new Color(0f, 0f, 0f, 0.65f));
                    Ui.Label(r, text, 11, afford ? new Color(0.1f, 0.03f, 0.12f) : new Color(1f, 0.45f, 0.42f), TextAnchor.MiddleCenter, true);
                    if (!afford)
                        Ui.Label(new Rect(r.x, r.yMax + 2f, r.width, 14f), "NEED " + (d.Price - game.SpendableVectors(me)) + " MORE", 9, new Color(1f, 0.45f, 0.42f, 0.9f), TextAnchor.MiddleCenter, true);
                }
                else
                {
                    string text = d.Price + (saved ? "  · SAVED" : "");
                    bool cell = Mystery.Tiers || d.Red;  // (a small cell at the tag's left: a red door's "?", or the tier)
                    float w = (saved ? 104f : 74f) - (cell ? 0f : 26f);
                    var r = new Rect(at.X - w / 2f, at.Y - 40f, w, 18f);
                    Ui.Pill(r, new Color(0f, 0f, 0f, 0.6f));
                    var tierCell = new Rect(r.x + 4f, r.y + 2f, cell ? 26f : 0f, r.height - 4f);
                    if (cell)
                    {
                        var ci = d.Red ? MysteryRed.ToColor() : MysteryTierColor(d.Tier);
                        Ui.Fill(tierCell, ci.WithAlpha(0.22f));
                        Ui.Label(tierCell, d.Red ? "?" : MysteryTierName(d.Tier), 10, ci, TextAnchor.MiddleCenter, true);
                    }
                    Ui.Label(new Rect(tierCell.xMax, r.y, r.xMax - tierCell.xMax, r.height), text, 10, saved ? new Color(0.6f, 1f, 0.35f) : afford ? new Color(0.98f, 0.55f, 1f) : new Color(1f, 0.55f, 0.45f, 0.85f), TextAnchor.MiddleCenter, true);
                }
            }
        }

        /// What a tier promises, in a few words (the door's tag and the build map's tip).
        internal static string MysteryTierBlurb(MysteryTier t) => t == MysteryTier.I ? "LOW RISK, SMALL LOOT" : t == MysteryTier.II ? "SOME RISK, SOME LOOT" : "HIGH RISK, SURE CHEST";

        /// The minimap (RoomsLook.cs): a violet mark on each sealed door (lime once saved), its middle dark (red on a red door).
        void DrawMysteryOnMap(System.Func<V2, V2> M)
        {
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f);
            foreach (var d in game.MysteryDoors)
            {
                V2 c = M(d.Pos);
                if (!InMap(c))
                    continue;
                var ink = d.Saver != 0 ? MysterySaved : MysteryHolo;
                MapRect(c.X - 4.5f, c.Y - 4.5f, 9f, 9f, new Rgba(0.02f, 0.03f, 0.06f, 0.9f));
                MapRect(c.X - 3.5f, c.Y - 3.5f, 7f, 7f, ink.WithAlpha(pulse));
                float core = d.Red ? 2.5f : 1.5f;
                MapRect(c.X - core, c.Y - core, 2f * core, 2f * core, MysteryCoreInk(d));
            }
        }

        /// The build map (BuildMapLook.cs): a sealed door is an amber bar across its doorway with a diamond, and its price.
        /// `hover`: the door under the mouse (a click buys it, ExpansionUi.cs): bigger, lit, with a ring. With the tiers on, its pips carry on
        /// along the wall line past the bar's end.
        void DrawHoloMystery(System.Func<V2, V2> M, float k, int hover = -1)
        {
            for (int i = 0; i < game.MysteryDoors.Count; i++)
            {
                var d = game.MysteryDoors[i];
                V2 c = M(d.Pos), al = d.Vertical ? new V2(0f, 1f) : new V2(1f, 0f), ac = new V2(al.Y, al.X);
                float half = Mathf.Max(6f, Rooms.DoorW / 2f * k);
                var ink = i == hover ? MysteryHot2 : d.Saver != 0 ? MysterySaved : MysteryHolo;
                Line(c - al * half, c + al * half, 4f, ink.WithAlpha(0.9f));
                float s = i == hover ? 9f : 6f;
                if (i == hover)
                    Arc(c, 13f + 1.5f * Mathf.Sin(Time.unscaledTime * 6f), 1.5f, MysteryHolo.WithAlpha(0.8f), 24);
                SetColor(d.Red && i != hover ? MysteryRed : ink);  // (a red door's whole diamond is red)
                Quad(c - al * s, c - ac * s, c + al * s, c + ac * s);
                SetColor(MysteryDark);
                Quad(c - al * (s - 2.5f), c - ac * (s - 2.5f), c + al * (s - 2.5f), c + ac * (s - 2.5f));
                SetColor(MysteryCoreInk(d));  // (the diamond's middle: dark, red on a red door)
                Quad(c - al * (s - 4.5f), c - ac * (s - 4.5f), c + al * (s - 4.5f), c + ac * (s - 4.5f));
                if (!Mystery.Tiers)
                    continue;
                int np = MysteryPips(d.Tier);
                float ps = i == hover ? 4.5f : 3.5f, pg = ps * 2.6f;
                DrawTierPips(c + al * (half + 6f + ps + (np - 1) * pg / 2f), al, d.Tier, ps, pg, 1f);  // (on the wall line, past the bar's end)
            }
        }
    }
}
