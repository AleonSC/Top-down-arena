using UnityEngine;

namespace Arena
{
    /// A room's traps (RoomTraps.cs), drawn as part of the Pressure grid (FloorGridLook.cs; owner's pick, Dec 2026, "grid-native"):
    /// a spike plate and a slow field are the floor's own squares lit up, bending with it (`FloorWarp`, via `WLine`/`WFill`):
    /// a spike plate's lines glow red, a light runs round its edge through the warning and a 25 px lattice of small pyramids
    /// stands up; a slow field's lines (the floor's every 50 px, halves between) glow violet and sag under players on it.
    /// A map turret is an embrasure set into its wall in neon outline (a half dome, one barrel through 75 degrees either side of
    /// straight out); a Dev Kit turret stands on the floor (feet, a ring, twin barrels tracking the nearest player). A shot-up
    /// turret is gone. Hidden while their room is dark. In the 3D view the traps are models instead (Views/Models/TrapModels.cs, TurretModels.cs).
    public partial class ArenaApp
    {
        static readonly Rgba RoomTrapRed = new Rgba(1f, 0.3f, 0.34f), RoomTrapSteel = new Rgba(0.82f, 0.85f, 0.92f), RoomTrapViolet = new Rgba(0.62f, 0.42f, 1f);

        void DrawRoomTraps(float t)
        {
            trapdoorsOpen.Clear();
            if (!game.TrapsLive)
                return;
            float clock = game.TrapClock;
            int li = 0;
            TrapsReady();  // (their 3D models: Views/Models/TrapModels.cs)
            WallView();  // (this frame's view box, for TrapInView)
            foreach (var tr in game.RoomTrapList)
            {
                if (game.FogHidesStill(tr.Pos))  // (a trap you've seen stays shown)
                    continue;
                if (!TrapInView(tr))
                    continue;  // (off screen: a big map, the Cell Editor mode's above all, has hundreds)
                if (tr.Kind == TrapKind.Laser) DrawLaserTrap(tr, clock, t, li++);
                else if (tr.Kind == TrapKind.Spike) DrawSpikePlate(tr.Pos, tr.HalfX, tr.HalfY, RoomTraps.SpikeCycleAt(clock, tr.Phase), t);
                else if (tr.Kind == TrapKind.Slow) DrawSlowField(tr.Pos, tr.HalfX, tr.HalfY, t);
                else if (tr.Kind == TrapKind.Trapdoor) DrawTrapdoor(tr, t);  // (TrapdoorLook.cs)
                else if (tr.Face.X != 0f || tr.Face.Y != 0f) DrawEmbrasureTurret(tr.Pos, tr.Face, t);
                else DrawTrapTurret(tr.Pos, t);
            }
        }

        /// Near the view (`WallView`'s box, set by DrawRoomsFloor each frame; everywhere when the camera doesn't follow): a laser by its
        /// whole reach, anything else by its size, with room for glows and a turret's pointer.
        bool TrapInView(RoomTrap tr)
        {
            const float pad = 260f;
            if (tr.Kind == TrapKind.Laser)
            {
                float reach = (tr.To - tr.Pos).Length * 0.5f + tr.Amount + pad;
                return WallSeenAt((tr.Pos + tr.To) * 0.5f, reach);
            }
            if (tr.Kind != TrapKind.Spike && tr.Kind != TrapKind.Slow && tr.Kind != TrapKind.Trapdoor)
                return WallSeenAt(tr.Pos, RoomTraps.TurretRange + pad);  // (a turret's laser pointer reaches out to its range)
            return WallSeen(tr.Pos.X - tr.HalfX - pad, tr.Pos.Y - tr.HalfY - pad, tr.Pos.X + tr.HalfX + pad, tr.Pos.Y + tr.HalfY + pad);
        }

        /// A set laser (Cell Editor): an emitter at each end, the beam between them on and off (`DrawLaserBeam`, LaserLook.cs).
        void DrawLaserTrap(RoomTrap tr, float clock, float t, int i)
        {
            var b = RoomTraps.LaserBeam(tr, clock);
            float pulse = 0.85f + 0.15f * Mathf.Sin(t * 18f);
            if (PvLaserTrap(tr, b, t, i, pulse))  // the 3D view: on its posts (Views/Models/TrapModels.cs)
                return;
            DrawLaserBeam(b, t, i, pulse);
            if (tr.Motion == CellLayout.LaserSweep)  // (the rails its emitters slide along)
                foreach (var end in new[] { tr.Pos, tr.To })
                {
                    V2 d = tr.To - tr.Pos, n = new V2(d.Y, -d.X) / Mathf.Max(d.Length, 0.01f);
                    Line(end, end + n * tr.Amount, 3f, LaserRed.WithAlpha(0.3f));
                }
            if (tr.Motion == CellLayout.LaserSpin)  // (its hub)
            {
                V2 hub = (tr.Pos + tr.To) * 0.5f;
                Circle(hub, 12f, new Rgba(0.08f, 0.1f, 0.14f, 0.95f), 16);
                Arc(hub, 13f, 2.5f, LaserRed.WithAlpha(b.Live ? 0.9f : 0.35f), 16);
            }
            foreach (var end in new[] { b.A, b.B })
            {
                Circle(end, 9f, new Rgba(0.08f, 0.1f, 0.14f, 0.95f), 14);
                Arc(end, 10f, 2.5f, LaserRed.WithAlpha(b.Live ? 0.9f : 0.35f + 0.5f * b.Warm), 14);
                Circle(end, 3.5f, LaserRed.WithAlpha(b.Live ? 1f : 0.4f), 10);
            }
        }

        /// Where a spike plate is in its cycle: warn 0-1 through the warning, up 0-1 how far the points stand, the warning's pulse.
        static void SpikeState(float ct, float t, out float warn, out float up, out float pulse)
        {
            warn = 0f; up = 0f;
            float w = ct - RoomTraps.SpikeDown;
            if (ct < 0.22f)
                up = 1f - ct / 0.22f;
            else if (w >= 0f && w < RoomTraps.SpikeWarn)
                warn = w / RoomTraps.SpikeWarn;
            else if (w >= RoomTraps.SpikeWarn)
            {
                float u = (w - RoomTraps.SpikeWarn) / 0.09f;
                up = u >= 1f ? 1f : 1f - (1f - u) * (1f - u);
            }
            pulse = warn > 0f ? 0.5f + 0.5f * Mathf.Sin(t * (7f + 18f * warn) * MathX.Pi) : 0f;
        }

        /// A spike plate: the floor's squares under it lit red, on a slow cycle (`ct` s into it, RoomTraps.SpikeCycleAt): down, a dim
        /// dot on each point; the warning, the lines glow and pulse faster and a light runs round the edge; up, the points stand.
        void DrawSpikePlate(V2 c, float hx, float hy, float ct, float t)
        {
            var hot = new Rgba(1f, 0.36f, 0.3f);
            SpikeState(ct, t, out float warn, out float up, out float pulse);
            float glow = Mathf.Max(up, warn * (0.35f + 0.65f * pulse));
            float x0 = c.X - hx, y0 = c.Y - hy, x1 = c.X + hx, y1 = c.Y + hy;
            float w = ct - RoomTraps.SpikeDown;
            float flash = up > 0.5f && w >= RoomTraps.SpikeWarn && w < RoomTraps.SpikeWarn + 0.25f ? 1f - (w - RoomTraps.SpikeWarn) / 0.25f : 0f;  // (the pop's)
            if (PvSpikePlate(c, hx, hy, warn, up, pulse, glow, flash, t))  // the 3D view: a steel plate and its spikes (Views/Models/TrapModels.cs)
                return;
            WFill(x0, y0, x1, y1, hot.WithAlpha(0.03f + 0.1f * glow));
            if (flash > 0f)
                WFill(x0, y0, x1, y1, hot.WithAlpha(0.16f * flash));
            // the floor's own lines through the plate, lit
            {
                var line = hot.WithAlpha(0.2f + 0.5f * glow);
                float sq = game.FloorGridAt(c, out _);  // (a grid piece's cell has its own grid: Game.FloorGridAt)
                for (float x = x0 + sq; x < x1 - 1f; x += sq)
                    WLine(new V2(x, y0), new V2(x, y1), 1.2f, line, false);
                for (float y = y0 + sq; y < y1 - 1f; y += sq)
                    WLine(new V2(x0, y), new V2(x1, y), 1.2f, line, false);
                WRect(x0, y0, x1, y1, 1.6f, hot.WithAlpha(0.5f + 0.45f * glow), true);
            }
            if (warn > 0f)  // the charge running round the edge (in place of the pipe's pulses)
            {
                float per = 4f * (hx + hy), run = t * (260f + 420f * warn);
                for (int k = 0; k < 2; k++)
                {
                    float s = run + k * per * 0.5f;
                    WLine(PerimPoint(x0, y0, 2f * hx, 2f * hy, s - 18f), PerimPoint(x0, y0, 2f * hx, 2f * hy, s), 2.4f, new Rgba(1f, 0.75f, 0.65f, 0.5f + 0.5f * warn), true);
                }
            }
            // The points: a 25 px lattice of small pyramids seen from above: a dim dot while down, swelling through the warning, a
            // bright steel point standing up.
            float sqp = game.FloorGridAt(c, out _);
            int nx = Mathf.Max(1, Mathf.RoundToInt(2f * hx / (sqp * 0.5f))), ny = Mathf.Max(1, Mathf.RoundToInt(2f * hy / (sqp * 0.5f)));
            float r = 2f + 2.5f * warn * pulse + 4.5f * up;
            var steel = RoomTrapSteel.Mix(hot, 0.35f - 0.2f * up);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    V2 p = TW(c + new V2((i + 0.5f - nx * 0.5f) * (hx * 2f / nx), (j + 0.5f - ny * 0.5f) * (hy * 2f / ny)));
                    if (up < 0.05f)
                    {
                        Circle(p, 1.6f + 1.2f * warn, hot.WithAlpha(0.25f + 0.6f * glow), 6);
                        continue;
                    }
                    V2 n = new V2(0f, -r), e = new V2(r, 0f);
                    var lit = steel.WithAlpha(0.95f * up);
                    Quad(p + n, p + e, p - n, p - e, hot.WithAlpha(0.22f * up));  // the base
                    Line(p + n, p + e, 1.2f, lit); Line(p + e, p - n, 1.2f, lit);
                    Line(p - n, p - e, 1.2f, lit); Line(p - e, p + n, 1.2f, lit);
                    Line(p + n * 0.9f, p - n * 0.9f, 1f, lit.WithAlpha(0.5f * up));  // (the ridges)
                    Line(p + e * 0.9f, p - e * 0.9f, 1f, lit.WithAlpha(0.5f * up));
                    Circle(p, 1.4f, new Rgba(1f, 0.95f, 0.9f, up), 6);  // the tip
                }
        }

        /// A violet gravity well: the floor's squares under it, every 25 px line drawn, sagging under every player standing on it.
        void DrawSlowField(V2 c, float hx, float hy, float t)
        {
            var vi = RoomTrapViolet;
            int nw = 0;
            foreach (var p in game.Players.Values)
                if (nw < wellAt.Length && RoomTraps.InRect(c, p.Pos, hx + SlowSagR, hy + SlowSagR))
                    wellAt[nw++] = p.Pos;
            float x0 = c.X - hx, y0 = c.Y - hy, x1 = c.X + hx, y1 = c.Y + hy;
            if (PvSlowField(c, hx, hy, nw, t))  // the 3D view: a plate, its anchors and a net (Views/Models/TrapModels.cs)
                return;
            WFill(x0, y0, x1, y1, vi.WithAlpha(0.05f));
            // The lines every 25 px: the floor's own (every 50) bright, the halves between them dim; all sag under players.
            float sq = game.FloorGridAt(c, out _), half = sq * 0.5f;  // (a grid piece's cell has its own grid: Game.FloorGridAt)
            for (int axis = 0; axis < 2; axis++)
            {
                float lo = axis == 0 ? x0 : y0, hi = axis == 0 ? x1 : y1, alo = axis == 0 ? y0 : x0, ahi = axis == 0 ? y1 : x1;
                int steps = Mathf.Max(4, Mathf.CeilToInt((ahi - alo) / 8f));
                for (float u = lo + half; u < hi - 1f; u += half)
                {
                    bool major = Mathf.Abs((u - lo) / sq - Mathf.Round((u - lo) / sq)) < 0.01f;  // (the plate's edges are on the grid)
                    V2 prev = default; float prevSag = 0f;
                    for (int s = 0; s <= steps; s++)
                    {
                        float a = alo + (ahi - alo) * s / steps;
                        V2 q = axis == 0 ? new V2(u, a) : new V2(a, u);
                        V2 at = SagPoint(c, hx, hy, q, nw, out float sag);
                        at = at + (TW(q) - q);  // (and bends with the floor round it)
                        if (s > 0)
                            Line(prev, at, major ? 1.4f : 1f, vi.WithAlpha((major ? 0.4f : 0.16f) + 0.45f * Mathf.Max(sag, prevSag)));
                        prev = at; prevSag = sag;
                    }
                }
            }
            for (int i = 0; i < nw; i++)  // a soft shadow in the dip
                if (RoomTraps.InRect(c, wellAt[i], hx, hy))
                    Circle(wellAt[i], SlowSagR * 0.6f, vi.WithAlpha(0.1f), 16);
            WRect(x0, y0, x1, y1, 1.6f, vi.WithAlpha(0.6f), true);
            float drift = (t * 0.5f) % 1f;  // a slow pull inward: a faint frame shrinking to the middle
            float g = 1f - drift;
            WRect(c.X - hx * g, c.Y - hy * g, c.X + hx * g, c.Y + hy * g, 1f, vi.WithAlpha(0.25f * drift * g), false);
        }

        const float SlowSagR = 54f;  // how far round a player the grid sags
        readonly V2[] wellAt = new V2[4];

        /// A grid point pulled toward the players on the well (fading to nothing at its rim, which stays square); sag 0-1 is how deep.
        V2 SagPoint(V2 c, float hx, float hy, V2 q, int nw, out float sag)
        {
            float rim = Mathf.Clamp01((hx - Mathf.Abs(q.X - c.X)) / 14f) * Mathf.Clamp01((hy - Mathf.Abs(q.Y - c.Y)) / 14f);
            V2 off = new V2(0f, 0f);
            sag = 0f;
            for (int i = 0; i < nw; i++)
            {
                V2 d = wellAt[i] - q;
                float k = Mathf.Exp(-d.LengthSq / (SlowSagR * SlowSagR)) * rim;
                off = off + d * (0.5f * k);
                sag = Mathf.Max(sag, k);
            }
            return q + off;
        }

        // A free-standing turret fits one floor tile (RoomTraps.Tile, 50 px): the plate's radius (its feet tucked inside) and the barrel's reach.
        const float FreeR = 20f, FreeBarrel = 22f;

        void DrawTrapTurret(V2 home, float t)
        {
            float hp = game.TurretHpFrac(home), ago = game.TurretHitAgo(home);
            float hit = Mathf.Clamp01(1f - ago / 0.2f);  // 1 at the moment of a hit, gone in 0.2 s
            V2 c = home + new V2(Mathf.Sin(ago * 95f + home.X), Mathf.Cos(ago * 83f + home.Y)) * (3.5f * hit);  // it shudders
            int ammo = game.TurretAmmoLeft(home);
            float aim = ammo > 0 ? t * 0.5f + home.X * 0.01f : home.X * 0.01f, best = RoomTraps.TurretRange * RoomTraps.TurretRange;
            bool locked = false;
            V2 target = home;
            foreach (var p in game.Players.Values)
            {
                float d = (p.Pos - c).LengthSq;
                if (ammo > 0 && !p.Downed && d < best && game.TurretSees(home, p.Pos)) { best = d; aim = (p.Pos - c).Angle; locked = true; target = p.Pos; }
            }
            var dir = V2.FromAngle(aim);
            var side = new V2(-dir.Y, dir.X);
            if (!PvTrapTurretModel(home, c, dir, hit, hp, ammo, t))  // a camera view: its 3D model instead (Views/Models/TurretModels.cs)
            {
                for (int k = 0; k < 4; k++)
                {
                    var f = c + V2.FromAngle(MathX.Tau / 8f + k * MathX.Tau / 4f) * 19f;
                    FillRect(f.X - 5f, f.Y - 5f, 10f, 10f, RoomTrapRed.WithAlpha(0.1f));
                    NodeFrame(f.X - 5f, f.Y - 5f, 10f, 10f, 1.5f, RoomTrapRed.WithAlpha(0.75f));
                }
                Circle(c, FreeR, RoomTrapRed.WithAlpha(0.07f), 24);  // see-through, the floor showing: a glowing rim
                Arc(c, FreeR, 5f, RoomTrapRed.WithAlpha(0.1f), 24);
                Arc(c, FreeR, 2f, RoomTrapRed.Mix(new Rgba(1f, 1f, 1f), hit).WithAlpha(0.95f), 24);
                for (int s = -1; s <= 1; s += 2)
                    GlowLine(c + side * (3.5f * s) + dir * 5f, c + side * (3.5f * s) + dir * FreeBarrel, 1.5f, RoomTrapRed.WithAlpha(0.95f));
                Circle(c, 9f, RoomTrapRed.WithAlpha(0.12f), 16);
                Arc(c, 9f, 2f, RoomTrapRed, 16);
                if (hit > 0f)  // a white flash over the plate
                    Circle(c, FreeR, new Rgba(1f, 1f, 1f, 0.55f * hit), 24);

                // Damage shows on the plate: cracks, then smoke, then sparks and a glow of heat.
                if (hp < 0.66f)
                {
                    Line(c + new V2(-11f, -7f), c + new V2(-2f, 1f), 1.5f, new Rgba(1f, 0.7f, 0.5f, 0.85f));
                    Line(c + new V2(-2f, 1f), c + new V2(2f, 10f), 1.5f, new Rgba(1f, 0.7f, 0.5f, 0.85f));
                }
                if (hp < 0.33f)
                {
                    Line(c + new V2(10f, -8f), c + new V2(4f, -1f), 1.5f, new Rgba(1f, 0.7f, 0.5f, 0.85f));
                    Line(c + new V2(4f, -1f), c + new V2(7f, 9f), 1.5f, new Rgba(1f, 0.7f, 0.5f, 0.85f));
                    Circle(c, FreeR, new Rgba(1f, 0.35f, 0.1f, 0.12f + 0.1f * Mathf.Sin(t * 12f)), 24);
                }
                if (hp < 0.5f)
                    for (int k = 0; k < 3; k++)  // smoke drifting up
                    {
                        float ph = (t * 0.7f + k / 3f) % 1f;
                        Circle(c + new V2(Mathf.Sin(ph * 6f + k * 2f) * 5f, -16f - ph * 30f), 3f + ph * 7f, new Rgba(0.55f, 0.55f, 0.6f, 0.38f * (1f - ph)), 10);
                    }
            }
            if (ago < 0.35f)  // sparks fly off the hit
                for (int k = 0; k < 7; k++)
                {
                    float a = (home.X * 0.37f + k * 0.9f + (k % 2) * 2.1f) * 1.7f;
                    float run = 14f + ago * 190f * (0.6f + 0.15f * (k % 3));
                    Line(c + V2.FromAngle(a) * run, c + V2.FromAngle(a) * (run + 8f), 2f, new Rgba(1f, 0.8f, 0.4f, 1f - ago / 0.35f));
                }

            if (ammo <= 0)  // out of ammo: dark, the barrel still
            {
                if (!pvView)
                    Circle(c, FreeR + 1f, new Rgba(0.02f, 0.01f, 0.03f, 0.55f), 24);
            }
            else
            {
                PvRaise(c, PvTurretGunZ, RoomTraps.TurretRange + 60f);  // (a camera view: the pointer at barrel height)
                DrawTurretLaser(c + dir * (FreeBarrel + 2f), dir, locked, target, t);
                PvFloor();
            }
            PvStandSprite(c, 0f, PvTurretBarsZ);  // (a camera view: the bars stand over it)
            DrawTurretGauges(pvView ? c : new V2(c.X, c.Y - 30f), hp, hit, ammo);
            PvFloor();
        }

        /// A turret's laser pointer: a thin red beam from the muzzle to the first wall or cover in its way, or to the player it has
        /// in sight (brighter, a dot on you and a pulsing muzzle: it fires only along a clear line).
        void DrawTurretLaser(V2 muzzle, V2 dir, bool locked, V2 target, float t)
        {
            V2 end = locked ? target : game.TurretLaserEnd(muzzle, dir, RoomTraps.TurretRange);
            float a = locked ? 1f : 0.55f;
            Line(muzzle, end, 3f, RoomTrapRed.WithAlpha(0.12f * a));
            Line(muzzle, end, 1f, RoomTrapRed.Mix(Rgba.White, 0.25f).WithAlpha(0.7f * a));
            float flash = 0.5f + 0.5f * Mathf.Sin(t * 20f);
            Circle(end, locked ? 3f + 1.5f * flash : 2.5f, RoomTrapRed.Mix(Rgba.White, 0.4f).WithAlpha(locked ? 0.9f : 0.6f), 10);
            Circle(end, locked ? 7f : 5f, RoomTrapRed.WithAlpha(0.15f * a), 12);
            if (locked && !AbThing("FloorTurret"))  // (its model's muzzles pulse themselves)
                Circle(muzzle, 3.5f + 2f * flash, new Rgba(1f, 0.8f, 0.7f, 0.35f + 0.4f * flash), 10);
        }

        /// A turret's bars, centred on `b`: its health (once hurt) and, under it, its ammo left (once it has fired; empty: a dark slot).
        void DrawTurretGauges(V2 b, float hp, float hit, int ammo)
        {
            const float bw = 28f, bh = 3.5f, ah = 2f;
            float x = b.X - bw / 2f, y = b.Y - bh / 2f;
            if (hp < 1f)
            {
                FillRect(x - 1f, y - 1f, bw + 2f, bh + 2f, new Rgba(0.02f, 0.01f, 0.02f, 0.9f));
                FillRect(x, y, bw * hp, bh, RoomTrapRed.Mix(Rgba.White, hit).WithAlpha(0.95f));
                NodeFrame(x - 1f, y - 1f, bw + 2f, bh + 2f, 1f, RoomTrapRed.WithAlpha(0.8f));
                y += bh + 3f;
            }
            if (ammo < RoomTraps.TurretAmmo)
            {
                var amber = new Rgba(1f, 0.72f, 0.25f);
                FillRect(x - 1f, y - 1f, bw + 2f, ah + 2f, new Rgba(0.02f, 0.01f, 0.02f, 0.9f));
                FillRect(x, y, bw * ammo / RoomTraps.TurretAmmo, ah, amber.WithAlpha(0.95f));
                NodeFrame(x - 1f, y - 1f, bw + 2f, ah + 2f, 1f, (ammo > 0 ? amber : RoomTrapRed).WithAlpha(0.6f));
            }
        }

        // A map turret fits one floor tile along its wall (RoomTraps.Tile, 50 px): the half dome's radius, the wall strip's half
        // length and the barrel's reach from the dome's middle.
        const float EmbR = 23f, EmbHalf = 24f, EmbBarrel = 32f;

        /// A map turret in its wall: the neon body (DrawEmbrasureBody), the barrel turning
        /// (clamped to its arc, locked on the nearest player in it, a thin sight line), then the same damage as the floor turret's.
        void DrawEmbrasureTurret(V2 home, V2 n, float t)
        {
            float hp = game.TurretHpFrac(home), ago = game.TurretHitAgo(home);
            float hit = Mathf.Clamp01(1f - ago / 0.2f);
            V2 shake = new V2(Mathf.Sin(ago * 95f + home.X), Mathf.Cos(ago * 83f + home.Y)) * (2.5f * hit);
            V2 f = home - n * RoomTraps.WallOut, c = f + shake;  // the dome's middle sits on the wall's face
            var tg = new V2(-n.Y, n.X);
            float baseAng = n.Angle;
            const float lim = 75f * Mathf.Deg2Rad;

            int ammo = game.TurretAmmoLeft(home);
            float ang = ammo > 0 ? Mathf.Sin(t * 0.8f + home.X * 0.01f) * 0.9f : 0.5f, best = RoomTraps.TurretRange * RoomTraps.TurretRange;
            bool locked = false;
            V2 target = home;
            foreach (var p in game.Players.Values)
            {
                float d = (p.Pos - home).LengthSq;
                if (ammo <= 0 || p.Downed || d >= best || !RoomTraps.InArc(home, n, p.Pos) || !game.TurretSees(home, p.Pos))
                    continue;
                best = d;
                var v = p.Pos - f;
                ang = Mathf.Atan2(v.Dot(tg), v.Dot(n));
                locked = true;
                target = p.Pos;
            }
            ang = Mathf.Clamp(ang, -lim, lim);
            V2 dir = n * Mathf.Cos(ang) + tg * Mathf.Sin(ang);
            var red = RoomTrapRed.Mix(Rgba.White, hit);
            System.Func<float, float, V2> P = (x, y) => f + tg * x + n * y;

            V2 dome = c + n * (EmbR * 0.53f);  // damage shows on the dome: cracks, then smoke, then sparks and a glow of heat
            if (!PvEmbrasureModel(home, c, n, dir, hit, hp, ammo, t))  // a camera view: its 3D model instead (Views/Models/TurretModels.cs)
            {
                DrawEmbrasureBody(c, n, dir, red);
                if (hit > 0f)
                    Arc(c, EmbR / 2f, EmbR, new Rgba(1f, 1f, 1f, 0.55f * hit), 24, baseAng - MathX.Pi / 2f, MathX.Pi);

                var crack = new Rgba(1f, 0.7f, 0.5f, 0.85f);
                if (hp < 0.66f)
                {
                    Line(P(-17f, 4f), P(-10f, 9f), 1.5f, crack);
                    Line(P(-10f, 9f), P(-12f, 16f), 1.5f, crack);
                }
                if (hp < 0.33f)
                {
                    Line(P(16f, 5f), P(10f, 10f), 1.5f, crack);
                    Line(P(10f, 10f), P(13f, 18f), 1.5f, crack);
                    Arc(c, EmbR / 2f, EmbR, new Rgba(1f, 0.35f, 0.1f, 0.12f + 0.1f * Mathf.Sin(t * 12f)), 24, baseAng - MathX.Pi / 2f, MathX.Pi);
                }
                if (hp < 0.5f)
                    for (int k = 0; k < 3; k++)  // smoke drifting up
                    {
                        float ph = (t * 0.7f + k / 3f) % 1f;
                        Circle(dome + new V2(Mathf.Sin(ph * 6f + k * 2f) * 4f, -6f - ph * 28f), 3f + ph * 6f, new Rgba(0.55f, 0.55f, 0.6f, 0.38f * (1f - ph)), 10);
                    }
            }
            if (ago < 0.35f)  // sparks fly off the hit
                for (int k = 0; k < 7; k++)
                {
                    float a = baseAng + Mathf.Sin(home.X * 0.37f + k * 1.9f) * 1.4f;
                    float run = 12f + ago * 190f * (0.6f + 0.15f * (k % 3));
                    Line(dome + V2.FromAngle(a) * run, dome + V2.FromAngle(a) * (run + 6f), 2f, new Rgba(1f, 0.8f, 0.4f, 1f - ago / 0.35f));
                }

            if (ammo <= 0)  // out of ammo: dark, the barrel still
            {
                if (!pvView)
                    Arc(c, EmbR / 2f, EmbR + 1f, new Rgba(0.02f, 0.01f, 0.03f, 0.55f), 24, baseAng - MathX.Pi / 2f, MathX.Pi);
            }
            else
            {
                PvRaise(c, PvTurretGunZ, RoomTraps.TurretRange + 60f);  // (a camera view: the pointer at barrel height)
                DrawTurretLaser(TurretWallMuzzle(c, n, dir, 2f), dir, locked, target, t);
                PvFloor();
            }
            V2 bars = Mathf.Abs(n.Y) > 0.5f ? c + n * 38f : c + n * 18f + new V2(0f, -30f);  // (out past the dome; on a side wall, above it)
            PvStandSprite(c + n * 8f, 0f, PvTurretBarsZ);  // (a camera view: the bars stand over it)
            DrawTurretGauges(pvView ? c + n * 8f : bars, hp, hit, ammo);
            PvFloor();
        }

        /// A map turret's body in neon outline: a thin wall strip with hazard ticks, a see-through half dome with a glowing rim and
        /// armour ring, and a glowing barrel; `c` the dome's middle on the wall face, `n` out of the wall, `dir` the aim.
        void DrawEmbrasureBody(V2 c, V2 n, V2 dir, Rgba red)
        {
            var tg = new V2(-n.Y, n.X);
            float baseAng = n.Angle;
            GlowLine(c + tg * -EmbHalf + n * -2f, c + tg * EmbHalf + n * -2f, 1.5f, RoomTrapRed.WithAlpha(0.7f));
            for (int k = -3; k <= 3; k++)
                if (k != 0)
                    Line(c + tg * (k * 7f - 1.5f) + n * -5f, c + tg * (k * 7f + 1.5f) + n * 1f, 1.5f, RoomTrapRed.WithAlpha(0.45f));
            Arc(c, EmbR / 2f, EmbR, RoomTrapRed.WithAlpha(0.07f), 24, baseAng - MathX.Pi / 2f, MathX.Pi);
            Arc(c, EmbR, 5f, red.WithAlpha(0.1f), 24, baseAng - MathX.Pi / 2f, MathX.Pi);  // (the rim's glow)
            Arc(c, EmbR, 2f, red.WithAlpha(0.95f), 24, baseAng - MathX.Pi / 2f, MathX.Pi);
            Arc(c, EmbR * 0.65f, 1.2f, RoomTrapRed.WithAlpha(0.45f), 20, baseAng - MathX.Pi / 2f, MathX.Pi);
            for (int k = 1; k < 6; k++)
            {
                var r = V2.FromAngle(baseAng - MathX.Pi / 2f + MathX.Pi * k / 6f);
                Line(c + r * (EmbR * 0.7f), c + r * (EmbR * 0.91f), 1.2f, RoomTrapRed.WithAlpha(0.35f));
            }
            var side = new V2(-dir.Y, dir.X);
            GlowLine(c + dir * 7f + side * 2.2f, c + dir * EmbBarrel + side * 2.2f, 1.3f, red.WithAlpha(0.95f));
            GlowLine(c + dir * 7f - side * 2.2f, c + dir * EmbBarrel - side * 2.2f, 1.3f, red.WithAlpha(0.95f));
            GlowLine(c + dir * (EmbBarrel - 2f) + side * 5f, c + dir * (EmbBarrel - 2f) - side * 5f, 2f, red);
            Arc(c, 6.5f, 2f, red.WithAlpha(0.95f), 14);
            Circle(c, 2.5f, red, 8);
        }
    }
}
