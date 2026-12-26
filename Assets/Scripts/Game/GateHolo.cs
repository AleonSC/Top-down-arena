using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The boss gate's look (BossGateLook.cs says when): a hologram projector let into the hub floor. Steel plates round a hot lens with a scan
    /// sweeping over them, a ring of plates that lights up from the far side as the team's fill, four emitters on the rim, and over it all the coming
    /// boss in light: dim, scan-lined and glitching while the gate waits, solid once everyone is in. A lamp a standing player stands before it.
    /// In the 3D view the boss is its own figure, floating; from above, its own drawing (GtFlatBoss). Reduced effects: nothing sweeps, jumps or flashes.
    /// `open`: how far it has opened, `fill`: the team's fill, `go`: how far it has gone off since it took them (all 0 to 1).
    /// Preview: GATE=<fill> (Tools/Preview/ShotBossGate.cs), GATELOOK=1 for a clip of it all (ShotGateClip.cs).
    public partial class ArenaApp
    {
        const int GtSlot = 20;           // (the kit's ids for its things: BsBegin's slots, past the boss shows')
        const int GtFigureIds = 880000;  // (and for its bosses', clear of the enemies' and the previews')

        Rgba gtInk, gtHot;             // the boss's colour on the gate's red, and the light it burns with
        V2 gtBack, gtRight;            // along the floor: up the screen, across it
        static readonly Rgba GtSteel = new Rgba(0.2f, 0.21f, 0.26f), GtSteelLite = new Rgba(0.36f, 0.38f, 0.45f), GtBlack = new Rgba(0.02f, 0.015f, 0.03f);
        readonly Dictionary<EnemyType, Enemy> gtFigures = new Dictionary<EnemyType, Enemy>();

        /// This frame's colours and directions.
        void GtAim()
        {
            gtInk = gateRed; gtHot = gateHot;
            gtBack = Pv3D ? new V2(pvFwd.x, pvFwd.y).Normalized() : UnrotateView(new V2(0f, -1f));
            gtRight = Pv3D ? new V2(pvRight.x, pvRight.y).Normalized() : UnrotateView(new V2(1f, 0f));
        }

        void DrawGateHolo(V2 c, EnemyType boss, float open, float fill, float go, int inside, int alive, float t)
        {
            float R = Game.GateR, e = TEase(open), live = Mathf.Clamp01((open - 0.5f) / 0.5f) * (1f - TEase(go)), run = fxReduced ? 0f : t;
            if (MsThings && PvOffScreen(c.X - 220f, c.Y - 220f, 0f, c.X + 220f, c.Y + 220f, 340f))
                return;
            DrawHoloFloor(c, R, e, open, fill, go, live, run);
            for (int k = 0; k < 4; k++)
                DrawHoloEmitter(c, c + V2.FromAngle(gtBack.Angle + MathX.Pi / 4f + k * MathX.Pi / 2f) * R * 1.32f, k, e, fill, go, live);
            if (live > 0.02f)
            {
                float glitch = GateHash((int)(run * 14f), 3, 5), jump = !fxReduced && fill < 0.98f && glitch > 0.86f ? (glitch - 0.93f) * 160f : 0f;
                if (MsThings)
                    DrawHoloBoss(c, boss, fill, live, jump, run, t);
                else
                    GtFlatBoss(c, boss, fill, live, jump, run, t);
            }
            GtTake(c, go, R, GtSlot);
            foreach (var p in game.Players.Values)  // whoever is in: a ring of light at their feet
                if (!p.Downed && go < 0.3f && p.Disp.CloserThan(c, R))
                {
                    Arc(p.Disp, 19f, 2.4f, gtHot.WithAlpha(0.9f), 28);
                    Arc(p.Disp, 23f + 2f * Mathf.Sin(run * 5f), 1.2f, gtHot.WithAlpha(0.5f), 28);
                }
            GtLamps(c, open, inside, alive, go, run);
        }

        /// The projector: six floor plates round the lens, a dial of ticks, the scan running round it and the ring of the team's fill.
        void DrawHoloFloor(V2 c, float R, float e, float open, float fill, float go, float live, float t)
        {
            GlowDisc(c, R * 2.5f, gtInk, (0.2f + 0.2f * fill) * e);
            Circle(c, R * 1.2f * e, new Rgba(0.035f, 0.04f, 0.055f, 0.96f), 64);
            for (int k = 0; k < 6; k++)
            {
                float a = gtBack.Angle + k * MathX.Tau / 6f + MathX.Pi / 6f;
                GtWedge(c, R * 0.34f * e, R * 0.96f * e, a + 0.03f, MathX.Tau / 6f - 0.06f, GtSteel.Mix(GtBlack, 0.55f), GtSteel.Mix(GtBlack, 0.25f + 0.12f * (k & 1)), 8);
                V2 d = V2.FromAngle(a);
                Line(c + d * R * 0.36f * e, c + d * R * 0.95f * e, 1.2f, gtInk.WithAlpha(0.6f));
            }
            for (int k = 0; k < 3; k++)
                Arc(c, R * (0.52f + 0.15f * k) * e, 1f, gtInk.WithAlpha(0.3f), 56);
            for (int k = 0; k < 72; k++)
            {
                V2 d = V2.FromAngle(k * MathX.Tau / 72f);
                Line(c + d * R * (k % 6 == 0 ? 0.87f : 0.92f) * e, c + d * R * 0.96f * e, 1.1f, gtInk.WithAlpha(k % 6 == 0 ? 0.9f : 0.45f));
            }
            for (int k = 0; k < 8; k++)
                GtWedge(c, R * 0.34f * e, R * 0.96f * e, t * 1.7f - 0.09f * k, 0.09f, gtHot.WithAlpha(0.26f * (1f - k / 8f) * live), gtHot.WithAlpha(0.2f * (1f - k / 8f) * live), 1);
            GtGauge(c, R * 1.02f, R * 1.15f, 36, open, fill, go);
            Arc(c, R * 1.2f * e, 2f, GtSteelLite, 64);
            Circle(c, R * 0.3f * e, GtBlack, 32);
            Circle(c, R * 0.22f * e, gtHot.WithAlpha(0.6f + 0.3f * fill), 28);
            Circle(c, R * 0.12f * e, Rgba.White.WithAlpha(0.9f), 20);
        }

        /// One of the four emitters round the rim, at q, with its beam up to the boss.
        void DrawHoloEmitter(V2 c, V2 q, int k, float e, float fill, float go, float live)
        {
            V2 d = (c - q).Normalized(), s = d.Orthogonal();
            float a = e * (1f - go), beam = (0.14f + 0.3f * fill) * live;
            if (a <= 0.02f)
                return;
            if (!MsThings)
            {
                V2 lens = q + d * 10f;
                VTri(lens, gtHot.WithAlpha(beam * 1.6f), c + s * 24f, gtHot.WithAlpha(beam * 0.25f), c - s * 24f, gtHot.WithAlpha(beam * 0.25f));
                Polygon(q, 13f * e, 8, d.Angle + MathX.Pi / 8f, GtSteel.WithAlpha(a));
                Arc(q, 13f * e, 1.6f, GtSteelLite.WithAlpha(a), 8, d.Angle + MathX.Pi / 8f);
                Line(q - d * 7f * e, q + d * 8f * e, 11f * e, GtSteelLite.WithAlpha(a));
                Line(q + d * 8f * e, q + d * 10.5f * e, 8f * e, gtHot.Mix(Rgba.White, 0.6f).WithAlpha(a));
                return;
            }
            if (!BsBegin(q, GtSlot + 1 + k, gtHot))
                return;
            mAlpha = a;
            float rise = 26f * e;
            MsO(0f, 0f, 11f, 11f); MsO(0f, 5f, 10f, 10f); MsO(0f, 8f, 6f, 6f); MsO(0f, rise, 4f, 4f);
            MsLathe(GtSteel, 8, 6);
            Vector3 head = V3(0f, 0f, rise + 3f), inw = GtOff(d, 0f), sd = GtOff(-s, 0f), up = V3(0f, 0f, 1f);
            MsBox(head, inw, sd, up, V3(8f, 6f, 5f), 1.6f, GtSteelLite);
            msPlain = true;
            MsBox(head + inw * 8.4f, inw, sd, up, V3(0.8f, 4f, 2.6f), 0f, gtHot.Mix(Rgba.White, 0.6f));
            msPlain = false;
            if (live > 0.05f)
            {
                Vector3 from = head + inw * 9f;
                BsStreak(from, GtOff(c - q, 58f + 10f * k), 2f, gtHot.WithAlpha(beam));
                GtGlow(from, 14f, gtHot, 0.8f * live);
            }
            BsEnd();
        }

        /// The boss over it in the 3D view: its figure in a cone of light, scan lines across it, rings of data at its foot and head.
        void DrawHoloBoss(V2 c, EnemyType boss, float fill, float live, float jump, float run, float t)
        {
            float solid = TEase(fill), z0 = 40f + 3f * Mathf.Sin(run * 1.6f);
            SwitchToGlow(true);
            GtGroup(c + gtBack * 30f);
            const int side = 30;
            for (int i = 0; i < side; i++)
            {
                V2 a = V2.FromAngle(i * MathX.Tau / side), b = V2.FromAngle((i + 1) * MathX.Tau / side);
                Rgba foot = gtHot.WithAlpha(0.22f * (0.65f + 0.35f * Mathf.Sin(i * 2.4f + run * 3f)) * live), none = gtInk.WithAlpha(0f);
                GtQuad(GtV(c + a * 12f, 2f), foot, GtV(c + b * 12f, 2f), foot, GtV(c + b * 56f, 78f), none, GtV(c + a * 56f, 78f), none);
            }
            SwitchToGlow(false);
            PvFloor();
            GtBoss(boss, c, GtSize(boss, 112f, 47f), z0, (0.5f + 0.5f * solid) * live, gtInk.Mix(gtHot, 0.35f), 0.82f - 0.72f * solid, Mathf.Sin(run * 0.6f) * 0.7f * (1f - solid), gtHot, t, 0f, jump);
            GtGroup(c - gtBack * 24f);
            const float high = 132f, wide = 60f;
            Vector3 u = GtV(gtRight, 0f), at = GtV(c, z0 - 6f);
            for (int k = 0; k < 30; k++)  // the lines, going up it
            {
                float z = high * (k + (run * 5f) % 1f) / 30f, w = wide * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(z / high * 2f - 1f, 4f)));
                GtBar(at + V3(0f, 0f, z), u * w, 1.7f, new Rgba(0f, 0f, 0f, 0.34f * (1f - 0.75f * solid) * live), true);
            }
            if (!fxReduced)  // and a bright one with its trail
            {
                SwitchToGlow(true);
                float z = (run * 0.5f) % 1f * high;
                GtBar(at + V3(0f, 0f, z), u * wide, -2.2f, gtHot.WithAlpha(0.6f * live), true);
                GtBar(at + V3(0f, 0f, z), u * wide, -15f, gtHot.WithAlpha(0.16f * live), false);
                SwitchToGlow(false);
            }
            PvFloor();
            if (!BsBegin(c, GtSlot + 5, gtHot))
                return;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 24; i++)
                {
                    if (GateHash(i, k, 11) < 0.3f)
                        continue;
                    float a = i * MathX.Tau / 24f + run * (k == 0 ? 0.6f : -0.9f), b = a + MathX.Tau / 24f * 0.8f, r = k == 0 ? 52f : 40f, z = k == 0 ? 36f : 150f;
                    BsStreak(V3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z), V3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, z), 1.8f, gtHot.WithAlpha((k == 0 ? 0.8f : 0.5f) * live));
                }
            GtGlow(V3(0f, 0f, 90f), 110f, gtInk, (0.22f + 0.15f * fill) * live);
            BsEnd();
        }

        /// The boss over it from above: its own drawing, small, tinted and see-through until the gate fills, under the same lines.
        void GtFlatBoss(V2 c, EnemyType boss, float fill, float live, float jump, float run, float t)
        {
            float solid = TEase(fill), r = 34f, reach = 52f;
            V2 at = c + gtRight * jump;
            Circle(c, reach * 0.96f, gtInk.WithAlpha(0.26f * (1f - 0.6f * solid) * live), 40);  // (lit from behind: a dark one shows too)
            for (int k = 0; k < (boss == EnemyType.ReaperOfDusk ? 2 : 1); k++)
            {
                bool pair = boss == EnemyType.ReaperOfDusk;
                var e = GtFigure(k == 1 ? EnemyType.ReaperOfDawn : boss);
                e.Facing = (-gtBack).Angle + Mathf.Sin(run * 0.6f) * 0.5f * (1f - solid);
                e.Disp = e.Pos = pair ? at + gtRight * (k == 0 ? -26f : 26f) : at;
                glAlpha = (0.45f + 0.4f * solid) * live;
                DrawFallenBody(e, e.Disp, pair ? r * 0.66f : r, e.Def.Color.Mix(gtInk.Mix(gtHot, 0.35f), 0.8f - 0.7f * solid), t);
                glAlpha = 1f;
            }
            GlowDisc(c, reach * 1.5f, gtInk, (0.4f - 0.25f * solid) * live);
            for (int k = 0; k < 22; k++)
            {
                float y = reach * (2f * (k + (run * 5f) % 1f) / 22f - 1f), w = Mathf.Sqrt(Mathf.Max(0f, reach * reach - y * y));
                Line(c - gtBack * y - gtRight * w, c - gtBack * y + gtRight * w, 1.6f, new Rgba(0f, 0f, 0f, 0.34f * (1f - 0.75f * solid) * live));
            }
            if (!fxReduced)
            {
                float y = reach * (2f * ((run * 0.5f) % 1f) - 1f), w = Mathf.Sqrt(Mathf.Max(0f, reach * reach - y * y));
                Line(c + gtBack * y - gtRight * w, c + gtBack * y + gtRight * w, 2f, gtHot.WithAlpha(0.55f * live));
            }
            for (int i = 0; i < 24; i++)
                if (GateHash(i, 0, 11) >= 0.3f)
                    Arc(c, reach, 1.8f, gtHot.WithAlpha(0.8f * live), 3, i * MathX.Tau / 24f + run * 0.6f, MathX.Tau / 24f * 0.8f);
        }

        // --- Pieces -------------------------------------------------------------------------------------------------------

        static Vector3 GtV(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static Vector3 GtOff(V2 d, float z) => new Vector3(d.X, -d.Y, z);  // (in a model: its y runs up the arena)
        void GtGlow(Vector3 p, float r, Rgba col, float a) => BsGlow(new Vector3(p.x, -p.y, p.z), r, col, a);  // (BsGlow's y runs down the arena, the solids' up it)
        void GtGroup(V2 at) => PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        void GtTri(Vector3 a, Rgba ca, Vector3 b, Rgba cb, Vector3 c, Rgba cc) => EfTriCam(EfCam(a), EfCam(b), EfCam(c), EfInk(ca), EfInk(cb), EfInk(cc));
        void GtQuad(Vector3 a, Rgba ca, Vector3 b, Rgba cb, Vector3 c, Rgba cc, Vector3 d, Rgba cd) { GtTri(a, ca, b, cb, c, cc); GtTri(a, ca, c, cc, d, cd); }

        /// A bar of light standing at m, out to `u` both ways and `tall` up (or down), strongest in its middle; `even`: as strong at its far edge.
        void GtBar(Vector3 m, Vector3 u, float tall, Rgba ink, bool even)
        {
            Rgba none = ink.WithAlpha(0f), far = even ? ink : none;
            Vector3 l = m - u, q = m + u, h = V3(0f, 0f, tall);
            GtQuad(l, none, m, ink, m + h, far, l + h, none);
            GtQuad(m, ink, q, none, q + h, none, m + h, far);
        }

        /// A piece of a ring on the floor, r0 to r1, from angle a over `sweep`: `ci` at its inner edge, `co` at its outer.
        void GtWedge(V2 c, float r0, float r1, float a, float sweep, Rgba ci, Rgba co, int n = 3)
        {
            for (int i = 0; i < n; i++)
            {
                V2 u = V2.FromAngle(a + sweep * i / n), v = V2.FromAngle(a + sweep * (i + 1) / n);
                VTri(c + u * r0, ci, c + u * r1, co, c + v * r1, co);
                VTri(c + u * r0, ci, c + v * r1, co, c + v * r0, ci);
            }
        }

        /// A ring of plates let into the floor, the lit ones the team's fill (from the far side, both ways round).
        void GtGauge(V2 c, float r0, float r1, int n, float open, float fill, float go)
        {
            float top = gtBack.Angle, step = MathX.Tau / n;
            for (int i = 0; i < n; i++)
            {
                float a = top + (i + 0.5f) * step, far = Mathf.Abs(((i + 0.5f) / n + 0.5f) % 1f - 0.5f) * 2f;  // (0 at the far side, 1 at the near)
                if (far > open * 1.2f)
                    continue;
                bool lit = far < fill || go > 0f;
                float edge = Mathf.Clamp01((fill - far) * 8f);
                Rgba col = lit ? gtHot.Mix(Rgba.White, 0.25f * edge) : GtSteel.Mix(gtInk, 0.12f).Mix(GtBlack, (i & 1) * 0.25f);
                GtWedge(c, r0, r1, a - step * 0.44f, step * 0.88f, lit ? col : col.Mix(GtBlack, 0.4f), col, 2);
            }
        }

        /// The gate's own enemy of a type, to draw (not the menus' PreviewEnemy: both can be on screen).
        Enemy GtFigure(EnemyType type)
        {
            if (!gtFigures.TryGetValue(type, out var e))
            {
                var def = Defs.Get(type);
                gtFigures[type] = e = new Enemy { Id = GtFigureIds + (int)type, Type = type, Def = def, Radius = def.Radius, Hp = 1f, MaxHp = 1f };
            }
            return e;
        }

        /// A boss's figure in the 3D view at `at`, `r` its radius, `rise` off the floor, see-through by `a`, gone to `ink` by `tint`, turned by `turn` from facing
        /// you, `jump` px to the side; drawn as if it stood `behind` further off. The Twin Reapers come as the pair.
        void GtBoss(EnemyType type, V2 at, float r, float rise, float a, Rgba ink, float tint, float turn, Rgba edge, float t, float behind = 0f, float jump = 0f)
        {
            if (type == EnemyType.ReaperOfDusk)
            {
                GtOne(EnemyType.ReaperOfDawn, at + gtRight * r * 1.1f, r * 0.85f, rise, a, ink, tint, turn, edge, t, behind, jump);
                GtOne(type, at - gtRight * r * 1.1f, r * 0.85f, rise, a, ink, tint, turn, edge, t, behind, jump);
            }
            else
                GtOne(type, at, r, rise, a, ink, tint, turn, edge, t, behind, jump);
        }

        void GtOne(EnemyType type, V2 at, float r, float rise, float a, Rgba ink, float tint, float turn, Rgba edge, float t, float behind, float jump)
        {
            var e = GtFigure(type);
            float face = (-gtBack).Angle + turn;
            e.Facing = face; e.Disp = e.Pos = at;  // (without the jump: it doesn't step)
            if (a < 0.02f || MsLookOf(type) == null || !PvModelBegin(at + gtBack * behind))
                return;
            MsStepOn(e, r / MsUnits);
            MsBegin(at + gtRight * jump, face, r / MsUnits, edge);
            mAlpha = a; m3Rise = rise; mTintCol = ink; mTintA = tint;
            float was = BossTurn;
            BossTurn = face - Mathf.PI / 2f;
            if (!MsAgain(e.Id, face, 256))
            {
                MsLookOf(type).Draw(e, e.Def.Color.WithAlpha(1f), t);
                MsEnd(e.Id, face, 256);
            }
            BossTurn = was;
            m3Rise = 0f; mTintA = 0f; mAlpha = 1f;
            PvModelEnd();
            PvFloor();
        }

        /// The radius that makes a boss `tall` px high, no wider than `most`.
        float GtSize(EnemyType type, float tall, float most) => Mathf.Min(most, tall / Mathf.Max(30f, MsLookOf(type)?.Top ?? 52f) * MsUnits);

        /// A lamp a standing player, before the gate: a gem over a steel foot, lit and higher once they're in.
        void GtLamps(V2 c, float open, int inside, int alive, float go, float t)
        {
            float al = 1f - go;
            if (al < 0.05f)
                return;
            for (int k = 0; k < alive; k++)
            {
                float a = (-gtBack).Angle + (k - (alive - 1) / 2f) * -0.36f;
                V2 at = c + V2.FromAngle(a) * Game.GateR * 1.62f;
                bool lit = k < inside;
                Rgba gem = lit ? gtHot.Mix(Rgba.White, 0.35f) : gtInk.Mix(GtBlack, 0.45f);
                GlowDisc(at, lit ? 44f : 22f, lit ? gtHot : gtInk, (lit ? 0.55f : 0.2f) * al);
                if (!MsThings)
                {
                    float tip = gtBack.Angle;
                    Polygon(at, 13f * open, 6, tip, GtSteel.WithAlpha(al));
                    Arc(at, 13f * open, 1.8f, (lit ? gtHot : gtInk).WithAlpha(0.8f * al), 6, tip);
                    Polygon(at, 7.5f * open, 4, tip, gem.WithAlpha(al));
                    continue;
                }
                if (!BsBegin(at, GtSlot + 6 + k, lit ? gtHot : gtInk))
                    continue;
                float up = (lit ? 21f : 13f) * open + 1.4f * Mathf.Sin(t * 2.4f + k);
                mAlpha = al;
                MsO(0f, 0f, 8f, 8f); MsO(0f, 2.5f, 8f, 8f); MsO(0f, 5f, 4.5f, 4.5f);
                MsLathe(GtSteel, 10, 6);
                msPlain = false;
                MsPart(V3(0f, 0f, up), 0f, t * (lit ? 2.2f : 0.7f));
                MsO(0f, -7f, 0.1f, 0.1f); MsO(0f, 0f, 4.6f, 4.6f); MsO(0f, 7f, 0.1f, 0.1f);
                MsLathe(gem, 4, 4, 0f, 0f, 0f, !lit);
                MsWhole();
                if (lit)
                    GtGlow(V3(0f, 0f, up), 17f, gtHot, 0.7f * al);
                BsEnd();
            }
        }

        /// As it takes the team: a ring out over the floor, a pillar of light and a flash (Reduced effects: the ring alone).
        void GtTake(V2 c, float go, float R, int slot)
        {
            if (go <= 0f)
                return;
            float a = (1f - go) * (1f - go);
            Rgba col = gtHot.Mix(Rgba.White, 0.5f);
            Arc(c, R * (0.9f + 1.6f * TEase(go)), 9f * (1f - go) + 1f, col.WithAlpha(a), 64);
            if (fxReduced)
                return;
            GlowDisc(c, R * (1.4f + 2.2f * go), col, 0.9f * a);
            if (BsBegin(c, slot, gtHot))
            {
                BsPillar(0f, 0f, R * 0.95f * (1f - 0.75f * TEase(go)), 330f, gtHot, Mathf.Min(1f, go * 9f) * (1f - go));
                BsEnd();
            }
        }
    }
}
