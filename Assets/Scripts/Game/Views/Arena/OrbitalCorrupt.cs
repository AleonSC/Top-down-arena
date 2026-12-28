using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What an Orbital Laser leaves (Core/OrbitalLaser.cs): the whole circle it hit is corrupted, down to the hologram under the arena, in the look of a
    /// weapon's slam (GroundRippleLook.cs: its squares, the walls' colour). The slam's ring runs out from the strike and everything behind it stays that way:
    /// its lines glowing hot while it burns, squares lit and heaving, rows of bad signal, light running along the lines. Walls and crates in it go too
    /// (`OcStage`, asked by `ArStageAt`, ArenaGlitch.cs). Once it stops burning it slowly mends, block by block from the rim in, over OrbHealT s.
    /// A mastered one corrupts all the way the beam ploughed. Everything comes from the effect's age, so every screen shows the same. Reduced effects:
    /// it holds still and fades in and out. Drawing only: the walls stand and stop shots all along.
    /// Preview: `Tools/Preview/orbital.sh`.
    public partial class ArenaApp
    {
        const float OcMend = 0.4f;       // seconds a square takes to come back
        const float OcBurnt = Game.OrbBeamT + Game.OrbScorchT;  // seconds after the strike it stops burning, and starts to mend
        const float OcHeave = 13f;       // px a square of it lifts now and then
        const float OcReach = 26f;       // px outside its rim a wall still goes with it

        /// One strike's circle in squares of the floor (GrCell): when each goes and comes back, seconds after the strike.
        sealed class OcPatch
        {
            public Effect Fx;
            public float R;
            public int X0, Y0, W, H;
            public float[] In, Out, Edge, Hot;  // In below 0: not in it; Edge: px inside its rim; Hot: 1 in the middle of what burns, 0 at its rim
            public bool[] Hole;                 // no floor there (a pit, a trap)
            public byte[] Now;                  // this frame: OcNone, OcDark, OcLit, OcBack
            public float HoleAt = -9f;
        }
        const byte OcNone = 0, OcDark = 1, OcLit = 2, OcBack = 3;
        readonly List<OcPatch> ocPatches = new List<OcPatch>();
        bool ocNow;  // a strike has landed and isn't mended yet

        /// Has an Orbital Laser corrupted some of the arena?
        bool OcOn => ocNow;

        /// Which strikes have corrupted what now (ArPick, before the frame asks; the lobby's preview draws another game's).
        void OcGather()
        {
            ocNow = false;
            for (int i = ocPatches.Count - 1; i >= 0; i--)
                if (!game.Effects.Contains(ocPatches[i].Fx))
                    ocPatches.RemoveAt(i);
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.OrbitalLaser || fx.T < Game.OrbHitT)
                    continue;
                ocNow = true;
                if (!ocPatches.Exists(p => p.Fx == fx))
                    ocPatches.Add(OcBuild(fx));
            }
        }

        static OcPatch OcBuild(Effect fx)
        {
            float r = OrbR(fx), way = fx.Pos.DistanceTo(fx.Pos2);
            V2 lo = new V2(Mathf.Min(fx.Pos.X, fx.Pos2.X) - r, Mathf.Min(fx.Pos.Y, fx.Pos2.Y) - r), hi = new V2(Mathf.Max(fx.Pos.X, fx.Pos2.X) + r, Mathf.Max(fx.Pos.Y, fx.Pos2.Y) + r);
            var p = new OcPatch { Fx = fx, R = r, X0 = Mathf.FloorToInt(lo.X / GrCell), Y0 = Mathf.FloorToInt(lo.Y / GrCell) };
            p.W = Mathf.CeilToInt(hi.X / GrCell) - p.X0;
            p.H = Mathf.CeilToInt(hi.Y / GrCell) - p.Y0;
            int n = p.W * p.H;
            p.In = new float[n]; p.Out = new float[n]; p.Edge = new float[n]; p.Hot = new float[n]; p.Hole = new bool[n]; p.Now = new byte[n];
            const int steps = 24;  // (along the way the beam ploughs)
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++)
                {
                    int i = y * p.W + x;
                    V2 m = new V2((p.X0 + x + 0.5f) * GrCell, (p.Y0 + y + 0.5f) * GrCell);
                    float d = m.DistanceTo(fx.Pos), near = d;
                    p.In[i] = -1f;
                    if (d <= r)
                        p.In[i] = GrRun * (1.5f - Mathf.Sqrt(2.25f - 2f * d / (r * GrPast)));  // (as the ring's front passes: GrAt)
                    if (way > 4f)
                        for (int k = 1; k <= steps; k++)
                        {
                            float t = Game.OrbBeamT * k / steps, off = m.DistanceTo(Game.OrbCentre(fx.Pos, fx.Pos2, Game.OrbHitT + t));
                            near = Mathf.Min(near, off);
                            if (off <= r && p.In[i] < 0f)
                                p.In[i] = t;
                        }
                    if (p.In[i] < 0f)
                        continue;
                    float end = m.DistanceTo(fx.Pos2), bx = Mathf.Floor((p.X0 + x) / (float)GrLine), by = Mathf.Floor((p.Y0 + y) / (float)GrLine);
                    p.Edge[i] = r - near;
                    p.Hot[i] = Mathf.Clamp01(1f - end / r);
                    // Back from the rim in, but each block of nine when it likes, its squares one after another.
                    float turn = 0.5f * (1f - end / (r + way)) + 0.43f * ArDice(bx, by, 401) + 0.07f * ArDice(p.X0 + x, p.Y0 + y, 403);
                    p.Out[i] = OcBurnt + (Game.OrbHealT - OcMend) * turn;
                }
            return p;
        }

        /// How much of the hologram there is with Reduced effects: it fades in, holds still and fades out.
        static float OcCalm(float age) => ArSmooth(0f, 0.3f, age) * (1f - ArSmooth(OcBurnt, OcBurnt + Game.OrbHealT * 0.9f, age));

        /// How a wall, a crate or a pit's side at x, y looks: false if no strike reaches it.
        bool OcStage(float x, float y, float dice, ref ArStage s)
        {
            foreach (var p in ocPatches)
            {
                // (a wall the rim runs under goes whole: its far side is asked for a little further in)
                V2 at = new V2(x, y), way = p.Fx.Pos2 - at;
                at += way.Normalized() * Mathf.Min(OcReach, way.Length);
                int ix = Mathf.FloorToInt(at.X / GrCell) - p.X0, iy = Mathf.FloorToInt(at.Y / GrCell) - p.Y0;
                if (ix < 0 || iy < 0 || ix >= p.W || iy >= p.H || p.In[iy * p.W + ix] < 0f)
                    continue;
                float age = p.Fx.T - Game.OrbHitT, a = age - p.In[iy * p.W + ix], back = age - p.Out[iy * p.W + ix];
                s.Inked = true;
                if (FxCalm)
                {
                    float there = OcCalm(age);
                    s.Kind = there > 0.5f ? ArKind.Holo : ArKind.Made;
                    s.Dim = Mathf.Abs(there * 2f - 1f);
                    return true;
                }
                if (a < 0f)
                    continue;
                if (back < 0f)
                {
                    s.Kind = a < 0.1f + 0.25f * dice || back > -0.14f ? ArKind.Torn : ArKind.Holo;
                    s.Flash = Mathf.Max(0.9f * (1f - ArSmooth(0f, 0.3f, a)), 0.5f * ArSmooth(-0.14f, 0f, back));
                    return true;
                }
                if (back > 0.9f)
                    continue;
                s.Flash = 0.5f * (1f - ArSmooth(0f, 0.2f, back));  // it renders back in: grey, then its pictures, then its lamps
                if (back < 0.35f && !ArPlain) s.Kind = ArKind.Clay;
                else s.Dim = Mathf.Lerp(0.5f, 1f, ArSmooth(0.35f, 0.9f, back));
                return true;
            }
            return false;
        }

        // --- The floor ----------------------------------------------------------------------------------------------------------------------

        /// On the floor, under everyone and under the ring that runs out over it (DrawArenaContents).
        void DrawOrbitalCorrupt()
        {
            foreach (var fx in FxOf(FxKind.OrbitalLaser))
                if (fx.T >= Game.OrbLockT && fx.T < Game.OrbHitT && !FxCalm)
                    OcSlips(fx);
            OcGather();
            if (!ocNow)
                return;
            foreach (var p in ocPatches)
                OcFloor(p, p.Fx.T - Game.OrbHitT);
        }

        /// The squares' colours, the slam's (GroundRipple).
        static Rgba OcDarkOf(Rgba ink) => new Rgba(0.03f, 0.045f, 0.06f).Mix(ink, 0.05f);
        /// Hot lines: the walls' colour, orange, then almost white (0..1).
        static Rgba OcHeat(Rgba ink, float hot) => hot < 0.5f ? ink.Mix(OrbMolten, hot * 2f) : OrbMolten.Mix(new Rgba(1f, 0.95f, 0.8f), (hot - 0.5f) * 1.6f);

        /// While it locks on, blocks of the floor under the lasers already slip to the hologram, more and more of them.
        void OcSlips(Effect fx)
        {
            float lk = OrbLock(fx.T), r = OrbR(fx), side = GrCell * GrLine, reach = r * CavEaseOut((fx.T - Game.OrbLockT) / 0.35f) - side * 0.7f;
            Rgba ink = Ink.WithAlpha(1f), dark = OcDarkOf(ink);
            int n = Mathf.CeilToInt(r / side), cx = Mathf.FloorToInt(fx.Pos.X / side), cy = Mathf.FloorToInt(fx.Pos.Y / side);
            for (int y = cy - n; y <= cy + n; y++)
                for (int x = cx - n; x <= cx + n; x++)
                {
                    V2 m = new V2((x + 0.5f) * side, (y + 0.5f) * side);
                    if (!m.CloserThan(fx.Pos, reach) || ArBeat(m.X, m.Y, 5f, 405, out float u) > 0.02f + 0.3f * lk * lk || FloorTileOnHole(m.X, m.Y, side * 0.5f))
                        continue;
                    float a = 1f - ArSmooth(0.5f, 1f, u);
                    OcTile(x * side, y * side, side, dark.Mix(ink, u < 0.2f ? 0.5f : 0.12f).WithAlpha(0.9f * a), ink.WithAlpha(0.7f * a));
                }
        }

        void OcTile(float x, float y, float side, Rgba fill, Rgba edge)
        {
            FillRect(x, y, side, side, fill);
            FillRect(x, y, side, 1.4f, edge); FillRect(x, y + side - 1.4f, side, 1.4f, edge);
            FillRect(x, y, 1.4f, side, edge); FillRect(x + side - 1.4f, y, 1.4f, side, edge);
        }

        void OcFloor(OcPatch p, float age)
        {
            bool calm = FxCalm;
            if (Mathf.Abs(age - p.HoleAt) > 0.25f)  // (a floor can move or crumble: MovingFloorLook.cs)
            {
                p.HoleAt = age;
                for (int i = 0; i < p.Hole.Length; i++)
                    p.Hole[i] = p.In[i] >= 0f && FloorTileOnHole((p.X0 + i % p.W + 0.5f) * GrCell, (p.Y0 + i / p.W + 0.5f) * GrCell, GrCell * 0.5f);
            }
            float all = calm ? OcCalm(age) : 1f, heat = 1f - Mathf.Clamp01(age / OcBurnt), beat = calm ? 0f : Mathf.Floor(age * 3f);
            Rgba ink = Ink.WithAlpha(1f), dark = OcDarkOf(ink), lit = dark.Mix(ink, 0.24f), flash = ink.Mix(Rgba.White, 0.35f);

            // How each square is now.
            for (int y = 0, i = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++, i++)
                {
                    p.Now[i] = OcNone;
                    if (p.In[i] < 0f || p.Hole[i] || !calm && (age < p.In[i] || age >= p.Out[i] + OcMend))
                        continue;
                    if (!calm && age >= p.Out[i]) { p.Now[i] = OcBack; continue; }
                    int gx = p.X0 + x, gy = p.Y0 + y, bx = Mathf.FloorToInt(gx / (float)GrLine), by = Mathf.FloorToInt(gy / (float)GrLine);
                    if (!calm && p.Edge[i] < GrCell * 1.2f && ArBeat(gx * 3f, gy * 3f, 3f, 407, out _) < 0.3f)
                        continue;  // (its rim is never still)
                    p.Now[i] = Hash01(bx * 73 + by * 419 + (int)beat * 13, 5) < 0.2f ? OcLit : OcDark;
                }

            // The squares, a row's alike in one go.
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W;)
                {
                    int i = y * p.W + x, to = x + 1;
                    byte k = p.Now[i];
                    if (k == OcBack)
                    {
                        float b = (age - p.Out[i]) / OcMend, a = 1f - b;
                        FillRect((p.X0 + x) * GrCell, (p.Y0 + y) * GrCell, GrCell, GrCell, dark.Mix(flash, 0.75f * (1f - ArSmooth(0f, 0.7f, b))).WithAlpha(0.95f * a * a));
                    }
                    else if (k != OcNone)
                    {
                        while (to < p.W && p.Now[y * p.W + to] == k)
                            to++;
                        FillRect((p.X0 + x) * GrCell, (p.Y0 + y) * GrCell, (to - x) * GrCell, GrCell, (k == OcLit ? lit : dark).WithAlpha(0.97f * all));
                    }
                    x = to;
                }

            // Its lines, every third square, hot where it burns; and its edge.
            for (int y = 0, i = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++, i++)
                {
                    if (p.Now[i] != OcDark && p.Now[i] != OcLit)
                        continue;
                    int gx = p.X0 + x, gy = p.Y0 + y;
                    float x0 = gx * GrCell, y0 = gy * GrCell;
                    bool lineX = gx % GrLine == 0, lineY = gy % GrLine == 0;
                    if (lineX || lineY)
                    {
                        float hot = Mathf.Clamp01(heat * 1.5f - 0.75f * (1f - p.Hot[i])) * (p.Hot[i] > 0f ? 1f : 0f), w = 1.3f + 1.3f * hot;
                        var line = OcHeat(ink, hot).WithAlpha((0.42f + 0.5f * hot) * all);
                        if (lineX) FillRect(x0 - (w - 1.3f) * 0.5f, y0, w, GrCell, line);
                        if (lineY) FillRect(x0, y0 - (w - 1.3f) * 0.5f, GrCell, w, line);
                    }
                    var edge = OcHeat(ink, Mathf.Min(0.6f, heat)).WithAlpha(0.85f * all);
                    if (OcOff(p, x, y - 1)) FillRect(x0, y0, GrCell, 1.7f, edge);
                    if (OcOff(p, x, y + 1)) FillRect(x0, y0 + GrCell - 1.7f, GrCell, 1.7f, edge);
                    if (OcOff(p, x - 1, y)) FillRect(x0, y0, 1.7f, GrCell, edge);
                    if (OcOff(p, x + 1, y)) FillRect(x0 + GrCell - 1.7f, y0, 1.7f, GrCell, edge);
                }
            if (calm)
                return;
            OcRuns(p, age, heat, ink);
            OcRows(p, age, ink);
            if (pvProject)
                OcBlocks(p, age, heat, ink, dark);
        }

        static bool OcOff(OcPatch p, int x, int y) => x < 0 || y < 0 || x >= p.W || y >= p.H || p.Now[y * p.W + x] == OcNone || p.Now[y * p.W + x] == OcBack;

        /// Is the floor corrupted at this place (and not on its way back)?
        static bool OcAt(OcPatch p, float x, float y)
        {
            int ix = Mathf.FloorToInt(x / GrCell) - p.X0, iy = Mathf.FloorToInt(y / GrCell) - p.Y0;
            return !OcOff(p, ix, iy);
        }

        /// Light running out along its lines from the middle, the beam's charge going to ground.
        void OcRuns(OcPatch p, float age, float heat, Rgba ink)
        {
            const float side = GrCell * GrLine, len = 54f;
            V2 c = p.Fx.Pos2;
            float each = 0.75f;
            var head = OcHeat(ink, heat).Mix(Rgba.White, 0.45f);
            for (int i = 0; i < 16; i++)
            {
                float t = age / each + i / 16f, n = Mathf.Floor(t), u = t - n;
                if (ArDice(i, n, 411) > 0.35f + 0.65f * heat)
                    continue;  // (fewer as it cools)
                bool along = ArDice(i, n, 413) < 0.5f;
                float way = ArDice(i, n, 415) < 0.5f ? -1f : 1f, line = Mathf.Round(((ArDice(i, n, 417) - 0.5f) * 1.5f * p.R + (along ? c.Y : c.X)) / side) * side, at = p.R * 1.1f * u;
                for (int k = 0; k < 5; k++)
                {
                    float s = (along ? c.X : c.Y) + way * (at - k * len / 5f);
                    if (at - k * len / 5f < 0f || !OcAt(p, along ? s : line + 1f, along ? line + 1f : s))
                        continue;
                    var col = head.WithAlpha((1f - k / 5f) * (1f - 0.6f * u));
                    if (along) FillRect(s - len * 0.1f, line - 0.9f, len / 5f, 3.2f, col);
                    else FillRect(line - 0.9f, s - len * 0.1f, 3.2f, len / 5f, col);
                }
            }
        }

        /// The bad signal: rows of it torn out, their two colours apart (as GcRows).
        void OcRows(OcPatch p, float age, Rgba ink)
        {
            if (age > OcBurnt + Game.OrbHealT * 0.6f)
                return;
            V2 c = p.Fx.Pos2;
            for (int i = 0; i < 8; i++)
            {
                float t = age * 1.6f + i * 0.37f, n = Mathf.Floor(t), u = t - n;
                if (ArDice(i, n, 421) > 0.6f || u > 0.4f)
                    continue;
                V2 at = c + V2.FromAngle(ArDice(i, n, 423) * MathX.Tau) * (p.R * (0.15f + 0.6f * ArDice(i, n, 425)));
                float w = 50f + 110f * ArDice(i, n, 427), y = at.Y + Mathf.Floor(u * 12f) * 3f, a = 0.3f + 0.4f * ArBeat(i, 3f, 9f, 429, out _);
                if (!OcAt(p, at.X - w * 0.5f, y) || !OcAt(p, at.X + w * 0.5f, y))
                    continue;
                GgBar(at.X - w * 0.5f, y, w, 5f, ink.Mix(Rgba.White, 0.25f).WithAlpha(a));
                GgBar(at.X - w * 0.5f + 7f, y + 5f, w, 3f, GgPink.WithAlpha(a * 0.8f));
            }
        }

        /// Blocks of it heaving up and sinking back, now here, now there; and as it mends, each a moment before it goes (the 3D view).
        void OcBlocks(OcPatch p, float age, float heat, Rgba ink, Rgba dark)
        {
            int b0 = Mathf.FloorToInt(p.X0 / (float)GrLine), b1 = Mathf.CeilToInt((p.X0 + p.W) / (float)GrLine), c0 = Mathf.FloorToInt(p.Y0 / (float)GrLine), c1 = Mathf.CeilToInt((p.Y0 + p.H) / (float)GrLine);
            const float side = GrCell * GrLine;
            for (int by = c0; by < c1; by++)  // (far to near)
                for (int bx = b0; bx < b1; bx++)
                {
                    float x0 = bx * side, y0 = by * side;
                    if (!OcAt(p, x0 + 1f, y0 + 1f) || !OcAt(p, x0 + side - 1f, y0 + side - 1f) || !OcAt(p, x0 + side - 1f, y0 + 1f) || !OcAt(p, x0 + 1f, y0 + side - 1f))
                        continue;
                    int m = (by * GrLine + 1 - p.Y0) * p.W + bx * GrLine + 1 - p.X0;
                    float z = 0f, up = 0f;
                    if (ArBeat(bx * 17f, by * 23f, 1.1f, 431, out float u) < 0.03f + 0.05f * heat)
                        z = OcHeave * Mathf.Sin(u * Mathf.PI) * (0.6f + 0.4f * ArDice(bx, by, 433));
                    float left = p.Out[m] - age;
                    if (left < 0.35f)
                        z = Mathf.Max(z, 7f * (up = ArSmooth(0.35f, 0f, left)));
                    if (z < 0.6f)
                        continue;
                    float hot = Mathf.Clamp01(heat * 1.5f - 0.75f * (1f - p.Hot[m]));
                    OcBlock(x0, y0, side, z, dark.Mix(ink, 0.2f + 0.4f * up), dark.Mix(ink, 0.18f), OcHeat(ink, hot));
                }
        }

        /// A block of the floor lifted `z` off it: its top and the sides toward you, their edges lit.
        void OcBlock(float x, float y, float side, float z, Rgba top, Rgba face, Rgba edge)
        {
            Color ct = top.WithAlpha(1f).ToColor(), cf = face.WithAlpha(1f).ToColor(), ce = edge.WithAlpha(0.85f).ToColor();
            for (int k = 0; k < 4; k++)
            {
                V2 a = k == 0 ? new V2(x, y + side) : k == 1 ? new V2(x + side, y + side) : k == 2 ? new V2(x + side, y) : new V2(x, y);
                V2 b = k == 0 ? new V2(x + side, y + side) : k == 1 ? new V2(x + side, y) : k == 2 ? new V2(x, y) : new V2(x, y + side);
                V2 mid = (a + b) * 0.5f, o = mid - new V2(x + side * 0.5f, y + side * 0.5f);
                if ((pvCam.x - mid.X) * o.X + (pvCam.y - mid.Y) * o.Y <= 0f)
                    continue;
                PvWallQuad(a, b, 0f, z, cf);
                PvWallQuad(a, b, Mathf.Max(0f, z - 1.4f), z, ce);
            }
            ArFlat(x, y, x + side, y + side, z, ct);
            ArFlat(x, y, x + side, y + 1.5f, z, ce); ArFlat(x, y + side - 1.5f, x + side, y + side, z, ce);
            ArFlat(x, y, x + 1.5f, y + side, z, ce); ArFlat(x + side - 1.5f, y, x + side, y + side, z, ce);
        }
    }
}
