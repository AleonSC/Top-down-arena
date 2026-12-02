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

        /// Every sealed door and every reveal under way, over the walls (after DrawGates).
        void DrawMysteryDoors()
        {
            if (!game.ExpandingOn)
                return;
            float t = game.AnimT;
            for (int i = 0; i < game.MysteryDoors.Count; i++)
                DrawMysteryDoor(game.MysteryDoors[i], t, i * 1.7f, 0f);
            foreach (var rv in game.MysteryOpened)
            {
                float age = t - rv.At;
                if (age >= 0f && age < Game.RevealTime)
                    DrawMysteryReveal(rv, age);
            }
        }

        /// One door: the Hologram look the owner picked (Nov 17), made to stand out from the cyan walls: a dark plate that hides the wall
        /// behind it, a bright magenta-violet field with drifting scan lines, corner brackets that reach past the wall, a soft halo and a
        /// white "?" (lime instead of violet once someone saved it). open (0-1): how far the plate has slid apart (the reveal).
        void DrawMysteryDoor(MysteryDoor d, float t, float seed, float open)
        {
            V2 c = d.Pos, along = d.Vertical ? new V2(0f, 1f) : new V2(1f, 0f), across = d.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            float half = Rooms.DoorW / 2f, wt = Rooms.WallT / 2f + 4f;
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * 3f + seed);
            float flick = 0.88f + 0.12f * Mathf.Sin(t * 23f + seed * 3f);
            var ink = d.Saver != 0 ? MysterySaved : MysteryHolo;
            float shut = 1f - open;
            if (open <= 0f)
            {
                SetColor(ink.WithAlpha(0.16f * pulse));  // the halo
                Quad(c - along * (half + 18f) - across * (wt + 18f), c + along * (half + 18f) - across * (wt + 18f), c + along * (half + 18f) + across * (wt + 18f), c - along * (half + 18f) + across * (wt + 18f));
                float b = 14f, ob = wt + 7f;  // the corner brackets, past the wall on both sides
                foreach (int sa in new[] { -1, 1 })
                    foreach (int sc in new[] { -1, 1 })
                    {
                        V2 corner = c + along * (sa * (half + 4f)) + across * (sc * ob);
                        Line(corner, corner - along * (sa * b), 3f, ink.WithAlpha(0.95f));
                        Line(corner, corner - across * (sc * b), 3f, ink.WithAlpha(0.95f));
                    }
            }
            for (int s = -1; s <= 1; s += 2)  // two halves, sliding apart into the wall as it opens
            {
                float lo = s < 0 ? -half - open * half : open * half, hi = s < 0 ? -open * half : half + open * half;
                float clipLo = Mathf.Max(lo, -half), clipHi = Mathf.Min(hi, half);  // (only the part still in the doorway shows)
                if (clipHi <= clipLo)
                    continue;
                V2 a0 = c + along * clipLo, a1 = c + along * clipHi;
                SetColor(MysteryDark.WithAlpha(0.92f));  // (hides the wall's cyan stripes)
                Quad(a0 - across * wt, a1 - across * wt, a1 + across * wt, a0 + across * wt);
                SetColor(ink.WithAlpha(0.32f * flick));
                Quad(a0 - across * wt, a1 - across * wt, a1 + across * wt, a0 + across * wt);
                for (int k = 0; k < 5; k++)  // scan lines drifting along the door
                {
                    float u = Mathf.Repeat(t * 0.35f + k / 5f, 1f);
                    float at = -half + 2f * half * u + (s < 0 ? -open * half : open * half);
                    if (at > clipLo + 1f && at < clipHi - 1f)
                        Line(c + along * at - across * wt, c + along * at + across * wt, 1.5f, MysteryHot2.WithAlpha(0.45f * flick));
                }
                Line(a0 - across * wt, a1 - across * wt, 2.5f, ink.WithAlpha(0.95f));
                Line(a0 + across * wt, a1 + across * wt, 2.5f, ink.WithAlpha(0.95f));
            }
            if (shut <= 0.05f)
                return;
            DrawQuestionMark(c, 15f * shut, ink.WithAlpha(0.6f), 6f);  // (a coloured glow under the white mark)
            DrawQuestionMark(c, 15f * shut, new Rgba(1f, 0.97f, 1f, 0.95f * (0.85f + 0.15f * pulse)), 3f);
        }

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

        /// The reveal: the halves slide apart into the wall, a ring goes out from the doorway and the floor beyond flashes; then the
        /// new room's outline draws itself in (the Twin Trace).
        void DrawMysteryReveal(MysteryReveal rv, float age)
        {
            var d = rv.Door;
            float u = Mathf.Clamp01(age / 0.5f);
            float open = 1f - (1f - u) * (1f - u);  // eases out
            if (open < 1f)
                DrawMysteryDoor(d, game.AnimT, 0f, open);
            float k = Mathf.Clamp01(age / 1.2f);
            var ink = MysteryHolo;
            if (k < 1f)
                Arc(d.Pos, 30f + 220f * k, 4f * (1f - k) + 1f, ink.WithAlpha(0.8f * (1f - k)), 40);
            if (age < 0.25f)
                Circle(d.Pos, 50f, MysteryHot2.WithAlpha(0.5f * (1f - age / 0.25f)), 20);
            var tr = MysteryTraceOf(rv);
            if (tr != null)
                DrawTwinTrace(tr, age);
        }

        // ---- The Twin Trace (owner's pick, Dec 2 2026; claude.ai artifact "Mystery Room Openings", option A): two violet sparks leave
        // the doorway and race round the new room's outline in opposite ways, meet at the far side in a flash, and the line cools into
        // the wall colour while the room's own walls (hidden till then, LayoutLook.cs) fade in. Only the new room animates.
        const float TraceFrom = 0.3f, TraceTime = 1f, TraceCool = 0.5f;  // (ends by 1.8 s, inside Game.RevealTime)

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

        /// How far area `area`'s floor has faded in (1: as usual): a room a mystery door just added comes in with its trace, from the
        /// sparks setting off to the walls being in (RoomsLook.cs: its tint, its grid and its owner's line).
        float MysteryFloorIn(int area)
        {
            if (FxCalm || area < 1 || game.MysteryOpened.Count == 0)
                return 1f;
            foreach (var rv in game.MysteryOpened)
                if (area - 1 >= rv.RoomsFrom && area - 1 < rv.RoomsTo)
                {
                    float age = game.AnimT - rv.At;
                    if (age < 0f || age >= Game.RevealTime)
                        return 1f;
                    float k = Mathf.Clamp01((age - TraceFrom) / (TraceTime + TraceCool));
                    return k * k * (3f - 2f * k);
                }
            return 1f;
        }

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
            for (int i = 0; i < game.MysteryDoors.Count; i++)
            {
                var d = game.MysteryDoors[i];
                V2 at = ToUi(d.Pos);
                bool saved = d.Saver != 0, mine = d.Saver == game.MyId;
                bool afford = game.SpendableVectors(me) >= d.Price;
                if (i == near)
                {
                    string open = Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant(), save = Keybinds.KeyName(Keybinds.Get(KeyAction.DiscardItem)).ToUpperInvariant();
                    string text = open + "  OPEN  " + d.Price + " VECTORS   ·   " + save + (mine ? "  UNSAVE" : saved ? "  SAVED" : "  SAVE");
                    V2 over = ToUi(me.Disp);  // (over you, not over the door it would hide)
                    var r = new Rect(over.X - 130f, over.Y - 78f, 260f, 22f);
                    Ui.Pill(r, afford ? new Color(0.95f, 0.35f, 1f, 0.92f) : new Color(0f, 0f, 0f, 0.65f));
                    Ui.Label(r, text, 11, afford ? new Color(0.1f, 0.03f, 0.12f) : new Color(1f, 0.45f, 0.42f), TextAnchor.MiddleCenter, true);
                    if (!afford)
                        Ui.Label(new Rect(r.x, r.yMax + 2f, r.width, 14f), "NEED " + (d.Price - game.SpendableVectors(me)) + " MORE", 9, new Color(1f, 0.45f, 0.42f, 0.9f), TextAnchor.MiddleCenter, true);
                }
                else
                {
                    string text = "?  " + d.Price + (saved ? "  · SAVED" : "");
                    var r = new Rect(at.X - 42f, at.Y - 40f, 84f, 18f);
                    Ui.Pill(r, new Color(0f, 0f, 0f, 0.6f));
                    Ui.Label(r, text, 10, saved ? new Color(0.6f, 1f, 0.35f) : afford ? new Color(0.98f, 0.55f, 1f) : new Color(1f, 0.55f, 0.45f, 0.85f), TextAnchor.MiddleCenter, true);
                }
            }
        }

        /// The minimap (RoomsLook.cs): an amber diamond-ish mark on each sealed door (teal once saved).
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
                MapRect(c.X - 1.5f, c.Y - 1.5f, 3f, 3f, new Rgba(0.02f, 0.03f, 0.06f, 0.9f));
            }
        }

        /// The build map (BuildMapLook.cs): a sealed door is an amber bar across its doorway with a diamond, and its price.
        /// `hover`: the door under the mouse (a click buys it, ExpansionUi.cs): bigger, lit, with a ring.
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
                SetColor(ink);
                Quad(c - al * s, c - ac * s, c + al * s, c + ac * s);
                SetColor(MysteryDark);
                Quad(c - al * (s - 2.5f), c - ac * (s - 2.5f), c + al * (s - 2.5f), c + ac * (s - 2.5f));
            }
        }
    }
}
