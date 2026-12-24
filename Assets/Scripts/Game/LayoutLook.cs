using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The look of the arena's floor plans (Layouts.cs, LayoutRules.cs): steel walls and pillars, the edge wall with
    /// its teal player gates and enemy gates (drawn as plain wall), the Bunker's hold point, and the HUD chip.
    public partial class ArenaApp
    {
        // Slate look (cyan palette by default, the boss's colour as a run nears it): dark slabs with a faint hologram and
        // one crisp outline (SlateSlab), teal chevrons, enemy gates drawn as plain wall.
        static readonly Rgba Cyan = new Rgba(0.373f, 0.941f, 1f), GateTeal = new Rgba(0.247f, 0.839f, 0.769f);
        Rgba Ink = Cyan, WallFill = Cyan, NeonCore = Cyan;  // NeonCore: the white-hot line down the middle of each outline

        public static EnemyType? WallBossOverride;  // previews: the boss the walls are themed for

        /// Each boss's wall colour: picked to suit its faction rather than its body colour (several bosses are pink).
        static Rgba BossWallInk(EnemyType b)
        {
            switch (b)
            {
                case EnemyType.Warden: return new Rgba(1f, 0.55f, 0.12f);         // the Warden: sodium prison lamps
                case EnemyType.HiveQueen: return new Rgba(1f, 0.88f, 0.15f);    // honey
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                case EnemyType.DualReaper: return new Rgba(1f, 0.3f, 0.9f); // dusk
                case EnemyType.Singularity: return new Rgba(0.68f, 0.35f, 1f);   // void violet
                case EnemyType.Colossus: return new Rgba(1f, 0.72f, 0.38f);  // sandstone
                case EnemyType.Duelist: return new Rgba(0.9f, 0.92f, 1f);       // silver
                case EnemyType.Lich: return new Rgba(0.25f, 1f, 0.5f);          // grave green
                case EnemyType.StormHerald: return new Rgba(0.35f, 0.58f, 1f);   // storm blue
                case EnemyType.Devourer: return new Rgba(1f, 0.2f, 0.35f);     // raw red
                case EnemyType.Eclipse: return new Rgba(1f, 0.84f, 0.3f);      // corona gold
                default: return Cyan;
            }
        }

        public static float FloorTintAmt = 0.04f;  // how strongly the floor takes the boss colour (previews: FLOORTINT)

        Rgba wallInkNow = Cyan;  // eased toward the target so walls that stay up (the Rooms hub) shift colour gently

        /// This frame's Ink (outlines) and WallFill (fill and hatching), themed for the boss this cycle leads to.
        void WallInk()
        {
            var b = WallBossOverride ?? game.ApproachBossAt(Mathf.Max(1, game.Wave));
            var target = game.SurvivalOn && WallBossOverride == null ? Cyan : BossWallInk(b);  // (Survival has no boss to colour the walls and floor for: the clock's "wave" would keep changing it)
            if (arNow != null && ArFxOn && ArAllHolo && (ArOwn || ArCrashAge > 1.5f))
                target = Cyan;  // (crashed to a hologram: Views/Arena/ArenaGlitch.cs)
            float k = WallBossOverride != null ? 1f : Mathf.Clamp01(Time.deltaTime * (ArLoadAge >= 0f ? 8f : 2f));
            wallInkNow = wallInkNow.Mix(target, game.LayoutAge < 0.9f ? 1f : k);
            Ink = WallFill = wallInkNow;
            NeonCore = Ink.Mix(new Rgba(1f, 1f, 1f), 0.7f);
            PropHoloCyan = Ink;
        }

        /// How bright the walls, pillars and edge gates draw (1 = full): under, so the fight reads over them (owner's pick: 0.45 Nov 2026, 0.65 with the vivid walls Dec 2; previews: WALLGLOW).
        public static float WallBrightness = 0.65f;

        /// How strongly the floor grid and the walls' light on the floor (WallSpillLook.cs) draw: lowered with the Slate walls (Dec 2026) so the floor stays quiet.
        public static float FloorGridAmt = 0.5f, WallSpillAmt = 0.35f;

        /// Under the props: walls and pillars (they rise out of the floor when a new cycle starts), then the edge gates.
        void DrawLayout(float t)
        {
            var d = game.ActiveLayout;
            if (d == null)
                return;
            float rise = Mathf.Clamp01(game.LayoutAge / 0.9f), a = Mathf.Clamp01(game.LayoutAge / 0.35f);
            float lift = (1f - rise * rise) * 22f;
            if (d.HasHold)
                DrawHoldPoint(d.HoldPos, d.HoldR, t, a);
            a *= WallBrightness;
            WallView();
            if (ArOwn)  // (a boss's own arena stands on bare dark ground: Views/Arena)
            {
                ArUnderWalls();
                if (game.EdgesGated)
                    DrawEdgeGates(d, t, a);
                return;
            }
            float gates = a;
            if (ArPlain)
                a *= arNeon;  // (crashed: gone with its neon, Views/Arena/ArenaCrash.cs)
            foreach (var s in d.Solids)  // discs one by one; boxes merged below so corners and crossings read as one solid
                if (s.Round && (!s.Edge || !game.Walled) && WallSeen(s.Pos.X - s.R, s.Pos.Y - s.R - lift, s.Pos.X + s.R, s.Pos.Y + s.R))
                    DrawSolid(s, s.Edge ? 0f : lift, s.Edge, a);
            if (!game.Walled)
                DrawSolidUnion(SolidUnion.For(d.Solids, true, ref edgeUnion), 0f, true, a);
            MysteryWallHides(wallHide);  // a mystery room tracing in: its own walls held back (MysteryDoorLook.cs)
            DrawSolidUnion(SolidUnion.For(d.Solids, false, ref wallUnion), lift, false, a);
            wallHide.Clear();
            if (game.EdgesGated)
                DrawEdgeGates(d, t, gates);
        }

        /// One wall, pillar or stretch of edge wall: a slate slab with a faint hologram in the wall colour, one crisp outline.
        void DrawSolid(Solid s, float lift, bool edge, float a)
        {
            V2 c = s.Pos - new V2(0f, lift);
            float lw = edge ? 1.5f : 2f;
            if (s.Round)
            {
                Circle(c, s.R, Slate.WithAlpha(a), 24);
                Circle(c, s.R, Ink.WithAlpha(WallHoloTint * a), 24);
                for (float y = Mathf.Ceil((c.Y - s.R) / WallScanStep) * WallScanStep; y < c.Y + s.R; y += WallScanStep)
                {
                    float dy = y - c.Y, hw = Mathf.Sqrt(Mathf.Max(0f, s.R * s.R - dy * dy));
                    FillRect(c.X - hw, y, 2f * hw, 1f, Ink.WithAlpha(WallHoloScan * a));
                }
                Arc(c, s.R - 4f, 8f, Ink.WithAlpha(WallHoloRim * a), 28);
                Arc(c, s.R, lw + 8f, Ink.WithAlpha(0.10f * a), 28);
                Arc(c, s.R, lw, Ink.WithAlpha(0.85f * a), 28);
                return;
            }
            float x = c.X - s.HW, y0 = c.Y - s.HH, w = s.HW * 2f, h = s.HH * 2f;
            SlateSlab(x, y0, w, h, a);
            OutlineRect(x + 4f, y0 + 4f, w - 8f, h - 8f, 8f, Ink.WithAlpha(WallHoloRim * a));
            OutlineRect(x, y0, w, h, lw + 8f, Ink.WithAlpha(0.10f * a));
            OutlineRect(x, y0, w, h, lw, Ink.WithAlpha(0.85f * a));
        }

        SolidUnion wallUnion, edgeUnion;  // cached: rebuilt only when the boxes change

        // What of the walls is near the view: following you round a grown map, only that is drawn (a big Expanding map has
        // hundreds of wall boxes, each slab a scanline every 4 px: building them all every frame was most of a frame's cost).
        const float WallViewPad = 120f;  // past the screen's edge: outlines, the lift, the camera lean
        float wvX0, wvY0, wvX1, wvY1;

        /// Sets the wall view for this frame: the camera's view when it follows you (CameraZoom.cs), else everything.
        void WallView()
        {
            if (CamZoomed && !pvView)
            {
                V2 vh = ViewHalf();  // (the turned screen's reach, CameraRotate.cs)
                wvX0 = camFocus.X - vh.X - WallViewPad; wvX1 = camFocus.X + vh.X + WallViewPad;
                wvY0 = camFocus.Y - vh.Y - WallViewPad; wvY1 = camFocus.Y + vh.Y + WallViewPad;
            }
            else
            {
                wvX0 = wvY0 = -1e9f;
                wvX1 = wvY1 = 1e9f;
            }
        }

        bool WallSeen(float x0, float y0, float x1, float y1) => x1 >= wvX0 && x0 <= wvX1 && y1 >= wvY0 && y0 <= wvY1;

        bool WallSeenAt(V2 p, float r) => WallSeen(p.X - r, p.Y - r, p.X + r, p.Y + r);

        /// The boxes as one solid: each spot filled once (the scanlines lined up across them), and the outline only
        /// round the outside, so corners, T-joins and crossings have no seams.
        void DrawSolidUnion(SolidUnion u, float lift, bool edge, float a)
        {
            if (u == null || u.Fills.Length == 0)
                return;
            float lw = edge ? 1.5f : 2f;
            var f = u.Fills;
            for (int i = 0; i < f.Length; i += 4)
            {
                // Cut to the view (the scanlines sit on a world-fixed grid, so what shows is drawn the same).
                float x0 = Mathf.Max(f[i], wvX0), y0 = Mathf.Max(f[i + 1] - lift, wvY0);
                float x1 = Mathf.Min(f[i] + f[i + 2], wvX1), y1 = Mathf.Min(f[i + 1] - lift + f[i + 3], wvY1);
                if (x1 > x0 && y1 > y0)
                {
                    if (wallHide.Count == 0)
                        SlateSlab(x0, y0, x1 - x0, y1 - y0, a);
                    else
                        HiddenSlab(x0, y0, x1, y1, a, 0);
                }
            }
            UnionOutline(u, lift, 10f, Ink.WithAlpha(WallHoloRim * a));  // (half of it falls inside: the hologram's brighter rim)
            UnionOutline(u, lift, lw + 8f, Ink.WithAlpha(0.10f * a));
            UnionOutline(u, lift, lw, Ink.WithAlpha(0.85f * a));
        }

        // The Slate look (owner's pick, Dec 2026; claude.ai artifact "Arena redesign"): a dark slab, and over it a faint
        // hologram in the wall colour (a tint, 1 px scanlines every 4 px on a world-fixed grid, a soft rim inside the edge).
        static readonly Rgba Slate = new Rgba(0.07f, 0.11f, 0.15f);
        const float WallScanStep = 4f;
        /// How much wall colour the slab takes (1 = the first Slate look's faint hologram; 3 = the vivid walls, owner's pick Dec 2; previews: WALLCOLOUR).
        public static float WallColourAmt = 3f;
        static float WallHoloTint => 0.07f * WallColourAmt;
        static float WallHoloScan => 0.10f * WallColourAmt;
        static float WallHoloRim => 0.06f * WallColourAmt;

        /// A wall box's slab and hologram (no outline).
        void SlateSlab(float x, float y, float w, float h, float a)
        {
            FillRect(x, y, w, h, Slate.WithAlpha(a));
            FillRect(x, y, w, h, Ink.WithAlpha(WallHoloTint * a));
            for (float yy = Mathf.Ceil(y / WallScanStep) * WallScanStep; yy < y + h; yy += WallScanStep)
                FillRect(x, yy, w, Mathf.Min(1f, y + h - yy), Ink.WithAlpha(WallHoloScan * a));
        }

        /// The outside edges; the horizontal ones run half a width past their ends to square off every corner.
        void UnionOutline(SolidUnion u, float lift, float width, Rgba c)
        {
            float e = width * 0.5f;
            var g = u.Edges;
            for (int i = 0; i < g.Length; i += 4)
            {
                bool flat = g[i + 1] == g[i + 3];
                float ext = flat ? e : 0f;
                if (!WallSeen(Mathf.Min(g[i], g[i + 2]) - ext, Mathf.Min(g[i + 1], g[i + 3]) - lift, Mathf.Max(g[i], g[i + 2]) + ext, Mathf.Max(g[i + 1], g[i + 3]) - lift))
                    continue;
                V2 p0 = new V2(g[i] - ext, g[i + 1] - lift), p1 = new V2(g[i + 2] + ext, g[i + 3] - lift);
                if (wallHide.Count == 0)
                    Line(p0, p1, width, c);
                else
                    HiddenLine(p0, p1, width, c, 0);
            }
        }

        /// Wall stretches held back for now (x0, y0, x1, y1, alpha each; MysteryDoorLook.cs): what of a slab or an outline falls in
        /// one draws at that alpha, the rest as usual. Empty nearly always.
        readonly List<float> wallHide = new List<float>();

        /// A slab cut by the held-back boxes from `from` on: each part inside one draws at its alpha, the parts outside go on to the next.
        void HiddenSlab(float x0, float y0, float x1, float y1, float a, int from)
        {
            for (int h = from; h < wallHide.Count; h += 5)
            {
                float hx0 = Mathf.Max(x0, wallHide[h]), hy0 = Mathf.Max(y0, wallHide[h + 1]), hx1 = Mathf.Min(x1, wallHide[h + 2]), hy1 = Mathf.Min(y1, wallHide[h + 3]);
                if (hx1 <= hx0 || hy1 <= hy0)
                    continue;
                if (wallHide[h + 4] > 0f)
                    SlateSlab(hx0, hy0, hx1 - hx0, hy1 - hy0, a * wallHide[h + 4]);
                int next = h + 5;  // the rest: above, below, left and right of the cut
                if (hy0 > y0) HiddenSlab(x0, y0, x1, hy0, a, next);
                if (hy1 < y1) HiddenSlab(x0, hy1, x1, y1, a, next);
                if (hx0 > x0) HiddenSlab(x0, hy0, hx0, hy1, a, next);
                if (hx1 < x1) HiddenSlab(hx1, hy0, x1, hy1, a, next);
                return;
            }
            SlateSlab(x0, y0, x1 - x0, y1 - y0, a);
        }

        /// An outline line (flat or upright) cut the same way.
        void HiddenLine(V2 p0, V2 p1, float width, Rgba c, int from)
        {
            bool flat = Mathf.Abs(p0.Y - p1.Y) < 0.01f;
            float lo = flat ? Mathf.Min(p0.X, p1.X) : Mathf.Min(p0.Y, p1.Y), hi = flat ? Mathf.Max(p0.X, p1.X) : Mathf.Max(p0.Y, p1.Y), at = flat ? p0.Y : p0.X;
            for (int h = from; h < wallHide.Count; h += 5)
            {
                float alo = flat ? wallHide[h] : wallHide[h + 1], ahi = flat ? wallHide[h + 2] : wallHide[h + 3];
                float blo = flat ? wallHide[h + 1] : wallHide[h], bhi = flat ? wallHide[h + 3] : wallHide[h + 2];
                if (at < blo || at > bhi || ahi <= lo || alo >= hi)
                    continue;
                float clo = Mathf.Max(lo, alo), chi = Mathf.Min(hi, ahi);
                if (wallHide[h + 4] > 0f)
                    Line(flat ? new V2(clo, at) : new V2(at, clo), flat ? new V2(chi, at) : new V2(at, chi), width, c.WithAlpha(c.A * wallHide[h + 4]));
                if (clo > lo) HiddenLine(flat ? new V2(lo, at) : new V2(at, lo), flat ? new V2(clo, at) : new V2(at, clo), width, c, h + 5);
                if (chi < hi) HiddenLine(flat ? new V2(chi, at) : new V2(at, chi), flat ? new V2(hi, at) : new V2(at, hi), width, c, h + 5);
                return;
            }
            Line(p0, p1, width, c);
        }

        void OutlineRect(float x, float y, float w, float h, float width, Rgba c)
        {
            float e = width * 0.5f;
            Line(new V2(x - e, y), new V2(x + w + e, y), width, c);
            Line(new V2(x - e, y + h), new V2(x + w + e, y + h), width, c);
            Line(new V2(x, y), new V2(x, y + h), width, c);
            Line(new V2(x + w, y), new V2(x + w, y + h), width, c);
        }

        /// A dashed segment; phase shifts the dashes along it.
        void PhosDash(V2 a, V2 b, float dash, float gap, float phase, float width, Rgba c)
        {
            float len = (b - a).Length;
            if (len < 0.01f)
                return;
            V2 dir = (b - a) * (1f / len);
            float period = dash + gap, at = -(((phase % period) + period) % period);
            for (; at < len; at += period)
            {
                float s0 = Mathf.Max(0f, at), s1 = Mathf.Min(len, at + dash);
                if (s1 > s0)
                    Line(a + dir * s0, a + dir * s1, width, c);
            }
        }

        /// The gaps (teal chevrons pointing into the arena, bracketed) and the enemy gates (drawn as plain wall).
        void DrawEdgeGates(LayoutDef d, float t, float a)
        {
            foreach (var g in d.PlayerGates)
            {
                bool alongX = g.Side < 2;
                V2 mid = EdgeAt(g.Side, g.Mid, Layouts.EdgeT / 2f), dir = EdgeIn(g.Side);
                V2 across = alongX ? new V2(1f, 0f) : new V2(0f, 1f);
                int n = Mathf.FloorToInt(g.Len / 44f);
                for (int i = 0; i < n; i++)
                {
                    V2 cp = mid + across * ((i - (n - 1) * 0.5f) * 44f);
                    V2 tip = cp + dir * 5f;
                    for (int pass = 0; pass < 2; pass++)  // glow, then the line
                    {
                        var col = GateTeal.WithAlpha((pass == 0 ? 0.2f : 1f) * a);
                        float wd = pass == 0 ? 8f : 3f;
                        Line(cp - across * 9f - dir * 5f, tip, wd, col);
                        Line(cp + across * 9f - dir * 5f, tip, wd, col);
                    }
                }
                V2 e0 = alongX ? new V2(g.From, mid.Y) : new V2(mid.X, g.From), e1 = alongX ? new V2(g.To, mid.Y) : new V2(mid.X, g.To);
                V2 thick = dir * (Layouts.EdgeT / 2f);
                Line(e0 - thick, e0 + thick, 2f, GateTeal.WithAlpha(a));
                Line(e1 - thick, e1 + thick, 2f, GateTeal.WithAlpha(a));
            }
            for (int gi = 0; gi < d.EnemyGates.Length; gi++)
            {
                var g = d.EnemyGates[gi];
                if (!d.SpawnSide[g.Side])
                    continue;
                bool alongX = g.Side < 2;
                float thick = Layouts.EdgeT;
                float cx = g.Side == 2 ? thick / 2f : g.Side == 3 ? Game.Width - thick / 2f : g.Mid, cy = g.Side == 0 ? thick / 2f : g.Side == 1 ? Game.Height - thick / 2f : g.Mid;
                float w = alongX ? g.Len : thick, h = alongX ? thick : g.Len;
                float x = cx - w / 2f, y = cy - h / 2f;
                // Drawn as plain edge wall (red is the breaches' colour; enemies show where they come in with portals):
                // the same slab and hologram as its neighbours, the long sides outlined, no end caps, so it joins them.
                SlateSlab(x, y, w, h, a);
                V2 s0 = new V2(x, y), s1 = alongX ? new V2(x + w, y) : new V2(x, y + h);
                V2 q0 = alongX ? new V2(x, y + h) : new V2(x + w, y), q1 = new V2(x + w, y + h);
                Line(s0, s1, 9.5f, Ink.WithAlpha(0.10f * a));
                Line(q0, q1, 9.5f, Ink.WithAlpha(0.10f * a));
                Line(s0, s1, 1.5f, Ink.WithAlpha(0.85f * a));
                Line(q0, q1, 1.5f, Ink.WithAlpha(0.85f * a));
            }
        }

        /// The point on an edge (along = x for top and bottom, y for left and right), in from it by inset.
        static V2 EdgeAt(int side, float along, float inset)
        {
            return side == 0 ? new V2(along, inset) : side == 1 ? new V2(along, Game.Height - inset) : side == 2 ? new V2(inset, along) : new V2(Game.Width - inset, along);
        }

        /// Which way is into the arena from an edge.
        static V2 EdgeIn(int side)
        {
            return side == 0 ? new V2(0f, 1f) : side == 1 ? new V2(0f, -1f) : side == 2 ? new V2(1f, 0f) : new V2(-1f, 0f);
        }

        void DrawHoldPoint(V2 at, float r, float t, float a)
        {
            int n = 24;
            for (int i = 0; i < n; i++)
            {
                float st = MathX.Tau * i / n;
                Arc(at, r, 6f, Ink.WithAlpha(0.15f * a), 3, st, MathX.Tau / n * 0.55f);
                Arc(at, r, 2f, Ink.WithAlpha(a), 3, st, MathX.Tau / n * 0.55f);
            }
            Line(at - new V2(14f, 0f), at + new V2(14f, 0f), 2f, Ink.WithAlpha(a));
            Line(at - new V2(0f, 14f), at + new V2(0f, 14f), 2f, Ink.WithAlpha(a));
            float s3 = Mathf.Sin(t * 3f);
            Arc(at, r + 10f + 4f * s3, 2f, Ink.WithAlpha((0.5f + 0.3f * s3) * a), 40);
        }

    }
}
