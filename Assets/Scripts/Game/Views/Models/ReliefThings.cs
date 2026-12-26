using UnityEngine;

namespace Arena
{
    /// Things on the arena floor as solids in the 3D view (Docs/Views.md, Dec 22), by the relief engine (Relief.cs): deployables and
    /// placed abilities (PvZoneBegin, by ZoneKind), big summons, fixtures, set pieces, doors and gates. Each look calls one of these
    /// round the part of its drawing that stands, and PvFloor after it; what it draws outside them (rings, glows, time arcs) stays
    /// on the floor. Those with a sculpted model of their own call that instead (SculptedDeployables.cs). All are no-ops in Top-down, and in first person (the eye among them).
    ///   PvThing     drawn from above: raised off the floor (PvBeast: with legs and a tail hanging at its sides)
    ///   PvThingUp   drawn side-on (a tower, a flag, a bell): stands upright on its foot
    ///   PvDrawnUp   drawn from above but higher up the screen to show it flies: put back over its place, that high
    ///   PvTall      a wall, door or post: its sides stand `h` high
    ///   PvFence     a barrier: a glowing field with beams between two points
    public partial class ArenaApp
    {
        /// The 3D view's camera is on (not first person's, which stands among the things).
        bool Pv3D => pvProject && !pvEye;

        void PvThing(V2 at, float r, float z = 0f, float tall = 1f, float reach = 5f)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(at, r, z, tall, reach);
            rlStatic = true;
        }

        /// A big animal or machine: like an enemy's body, its small parts hang at its sides.
        void PvBeast(V2 at, float r, float z = 0f, float tall = 1f)
        {
            if (Pv3D)
                PvReliefBegin(at, r, z, tall, 6f);
        }

        void PvDrawnUp(V2 ground, float r, float lift, float tall = 1f)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(ground, r, lift, tall, 6f);
            rlShift = new V2(0f, lift);
        }

        /// `foot`: its foot in the drawing, which stands there facing the camera, `lift` off the floor; each shape is as deep as it
        /// would be tall (times `deep`). `view`: the look draws along the view's own up (UnrotateView), not the arena's.
        void PvThingUp(V2 foot, float r, float lift = 0f, float deep = 0.6f, bool view = false)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(foot, r, -r * 0.25f, deep, 9f);
            rlUp = true;
            rlFoot = lift;
            if (view)
            {
                rlAxU = UnrotateView(new V2(0f, -1f));
                rlAxR = new V2(-rlAxU.Y, rlAxU.X);
            }
            rlL = rlAxR * -0.5f + rlAxU * 0.85f;
        }

        /// A front drawn on the floor in front of a wall (a cell door): it stands up on that wall instead, `foot` its sill,
        /// `outward` the way it faces and draws its lower end toward.
        void PvThingOnWall(V2 foot, V2 outward, float r, float deep = 0.3f)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(foot, r, 0f, deep, 9f);
            rlUp = true;
            rlFoot = 0f;
            rlFace = outward;
            rlAxU = -outward;
            rlAxR = rlRight = new V2(-outward.Y, outward.X);
            rlL = rlAxR * (rlRight.X * pvRight.x + rlRight.Y * pvRight.y > 0f ? -0.5f : 0.5f) + rlAxU * 0.85f;
        }

        void PvTall(V2 at, float r, float h, bool wall = false)
        {
            if (!Pv3D)
                return;
            PvReliefBegin(at, r, 0f, 1f, 30f);
            rlTall = h;
            rlSolidA = 0.25f;
            pvWallNow = wall;  // (a wall between you and the camera turns see-through round you)
        }

        /// The last wall's solids go in; the rest isn't a wall.
        void PvTallEnd()
        {
            if (!Pv3D)
                return;
            PvReliefEnd();
            pvWallNow = false;
            PvFloor();
        }

        /// What's drawn next lies on top of a wall, along `half` either side of `at`: over every piece of the wall it covers.
        void PvOnWall(V2 at, V2 half, float reach)
        {
            if (!Pv3D)
                return;
            PvRaise(at, PvWallH + 1f, reach);
            float d = (at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y, along = Mathf.Abs(half.X * pvFwd.x + half.Y * pvFwd.y);
            PvGroupAt(d - along - 40f);
        }

        /// An upright quad between two floor points, from z0 to z1, seen from both sides.
        void PvSheet(V2 a, V2 b, float z0, float z1, Rgba low, Rgba high)
        {
            Vector3 a0 = new Vector3(a.X, a.Y, z0), b0 = new Vector3(b.X, b.Y, z0), a1 = new Vector3(a.X, a.Y, z1), b1 = new Vector3(b.X, b.Y, z1);
            SetColor(low);
            var lo = glCur;
            SetColor(high);
            var hi = glCur;
            glCur = lo; PvVtx(PvToCam(a0.x, a0.y, a0.z)); PvVtx(PvToCam(b0.x, b0.y, b0.z));
            glCur = hi; PvVtx(PvToCam(b1.x, b1.y, b1.z));
            glCur = lo; PvVtx(PvToCam(a0.x, a0.y, a0.z));
            glCur = hi; PvVtx(PvToCam(b1.x, b1.y, b1.z)); PvVtx(PvToCam(a1.x, a1.y, a1.z));
        }

        /// A barrier between two points, up to `h`: a translucent field, brighter low down, and `beams` level beams. False in Top-down.
        bool PvFence(V2 a, V2 b, float h, Rgba ink, Rgba hot, float strength, int beams, float seed)
        {
            if (!Pv3D)
                return false;
            float t = game.AnimT;
            PvModelBegin((a + b) * 0.5f);
            PvSheet(a, b, 0f, h, ink.WithAlpha(0.34f * strength), ink.WithAlpha(0.12f * strength));
            for (int k = 0; k < beams; k++)
            {
                float z = h * (k + 0.6f) / beams, f = 0.8f + 0.2f * Mathf.Sin(t * 9f + seed + k * 1.7f);
                PvSheet(a, b, z - 2.6f, z + 2.6f, ink.WithAlpha(0.3f * f * strength), ink.WithAlpha(0.3f * f * strength));
                PvSheet(a, b, z - 0.9f, z + 0.9f, hot.WithAlpha(0.95f * f * strength), hot.WithAlpha(0.95f * f * strength));
            }
            PvModelEnd();
            return true;
        }

        /// A square post at a point, `h` high, with a lit cap.
        void PvPost(V2 at, float hw, float h, Rgba col, Rgba cap)
        {
            PvTall(at, hw * 1.5f, h);
            FillRect(at.X - hw, at.Y - hw, hw * 2f, hw * 2f, col);
            FillRect(at.X - hw * 0.55f, at.Y - hw * 0.55f, hw * 1.1f, hw * 1.1f, cap);
            PvFloor();
        }

        /// A dome of light over a circle: bands of a half sphere, faint face on and brighter toward its rim.
        void PvDome(V2 c, float r, Rgba col, float alpha)
        {
            if (!Pv3D)
                return;
            const int bands = 6, segs = 32;
            PvModelBegin(c);
            var unit = UnitCircle(segs);
            for (int k = 0; k < bands; k++)
            {
                float t0 = Mathf.PI / 2f * k / bands, t1 = Mathf.PI / 2f * (k + 1) / bands;
                float r0 = r * Mathf.Cos(t0), r1 = r * Mathf.Cos(t1), z0 = r * 0.8f * Mathf.Sin(t0), z1 = r * 0.8f * Mathf.Sin(t1);
                for (int i = 0; i < segs; i++)
                {
                    V2 u = unit[i], v = unit[i + 1];
                    V2 m = (u + v) * 0.5f;
                    Vector3 at = new Vector3(c.X + m.X * r0, c.Y + m.Y * r0, z0), n = new Vector3(m.X * Mathf.Cos(t0), m.Y * Mathf.Cos(t0), Mathf.Sin(t0));
                    Vector3 to = pvCam - at;
                    float face = Mathf.Abs(Vector3.Dot(n, to)) / Mathf.Max(1f, to.magnitude);
                    SetColor(col.WithAlpha(alpha * (0.14f + 0.9f * (1f - face) * (1f - face)) * ((i + k) % 2 == 0 ? 1f : 0.8f)));
                    Vector3 a = new Vector3(c.X + u.X * r0, c.Y + u.Y * r0, z0), b = new Vector3(c.X + v.X * r0, c.Y + v.Y * r0, z0);
                    Vector3 d = new Vector3(c.X + v.X * r1, c.Y + v.Y * r1, z1), e = new Vector3(c.X + u.X * r1, c.Y + u.Y * r1, z1);
                    PvModelTri(a, b, d);
                    PvModelTri(a, d, e);
                }
            }
            PvModelEnd();
        }

        /// One upright box, `hx` by `hy` half wide, from z0 to z1, as its own piece.
        void PvBar(V2 at, float hx, float hy, float z0, float z1, Rgba col)
        {
            PvReliefBegin(at, Mathf.Max(hx, hy), z0, 1f, 30f);
            rlTall = z1 - z0;
            rlSolidA = 0f;
            FillRect(at.X - hx, at.Y - hy, hx * 2f, hy * 2f, col);
            PvReliefEnd();
        }

        void PvHangingBlade(V2 at, Rgba col)
        {
            PvBar(at, 1.6f, 1.6f, 14f, 38f, col);
            PvBar(at, 4f, 1.8f, 38f, 40.5f, Rgba.Gold);
            PvFloor();
        }

        /// A Holding Cell's bars: a rail low and one on top along each half wall, a bar every 22 px, a post on each corner.
        void PvCellBars(V2 c, float h, float gap, float slide, float lit)
        {
            const float top = CellBarH;
            for (int side = 0; side < 4; side++)
            {
                bool flat = side == 0 || side == 2;
                V2 along = flat ? new V2(1f, 0f) : new V2(0f, 1f);
                V2 mid = c + (side == 0 ? new V2(0f, -h) : side == 1 ? new V2(h, 0f) : side == 2 ? new V2(0f, h) : new V2(-h, 0f));
                float shift = side == 2 ? slide : 0f;
                for (int half = -1; half <= 1; half += 2)
                {
                    V2 m = mid + along * (half * ((gap + h) * 0.5f + shift));
                    float len = (h - gap) * 0.5f;
                    PvBar(m, flat ? len : 2.5f, flat ? 2.5f : len, 0f, 4f, CellRail.WithAlpha(lit));
                    for (float d = gap + 6f; d <= h - 6f; d += 22f)
                        PvBar(mid + along * (half * (d + shift)), 2.2f, 2.2f, 4f, top, CellBar.WithAlpha(lit));
                    PvBar(m, flat ? len : 2.5f, flat ? 2.5f : len, top, top + 4f, CellRail.WithAlpha(lit));
                }
            }
            for (int k = 0; k < 4; k++)
                PvBar(c + new V2((k & 1) == 0 ? -h : h, (k & 2) == 0 ? -h : h), 8f, 8f, 0f, top + 8f, new Rgba(0.42f, 0.48f, 0.55f, lit));
            PvFloor();
        }

        /// Zones whose look calls a sculpted model for the part that stands (SculptedDeployables.cs, SculptedHerd.cs).
        static bool PvZoneSculpted(ZoneKind k)
        {
            switch (k)
            {
                case ZoneKind.BloodSapling: case ZoneKind.BloodWall: case ZoneKind.BonePhalanx: case ZoneKind.BonePrison: case ZoneKind.Caltrop: case ZoneKind.CaveInPillar:
                case ZoneKind.Claymore: case ZoneKind.Cover: case ZoneKind.DecoyDummy: case ZoneKind.Grave: case ZoneKind.GustGate: case ZoneKind.LightningRod:
                case ZoneKind.Stampede: case ZoneKind.TortoiseOracle: case ZoneKind.TrojanHorse:
                    return true;
            }
            return AbZone(k);  // (an ability's Blender model stands there: AbilityBlender.cs)
        }

        /// A ground zone that is a thing: raised as a whole (what lies past it, its rings and washes, stays on the floor).
        void PvZoneBegin(Zone z)
        {
            if (!Pv3D || msOn && PvZoneSculpted(z.Kind))
                return;
            switch (z.Kind)
            {
                case ZoneKind.ArmorDrop: case ZoneKind.SupplyDrop: PvThing(z.Pos, 26f); break;
                case ZoneKind.Ballista: PvThing(z.Pos, 34f, 0f, 0.55f); break;
                case ZoneKind.Cover: PvThing(z.Pos, 30f, 0f, 2.2f); break;
                case ZoneKind.DecoyDummy: case ZoneKind.RocketDrop: PvThing(z.Pos, 22f, 0f, 1.2f); break;
                case ZoneKind.DragPylon: case ZoneKind.MedPylon: PvThing(z.Pos, 20f, 0f, 1.6f); break;
                case ZoneKind.CaveInPillar: PvTall(z.Pos, z.Radius, 60f); break;
                case ZoneKind.Claymore: case ZoneKind.BlastOfuda: case ZoneKind.ProximityShell: case ZoneKind.Caltrop: PvThing(z.Pos, 12f); break;
                case ZoneKind.Drawbridge: PvThing(z.Pos, 40f, 0f, 0.5f, 12f); break;
                case ZoneKind.TortoiseOracle: PvThing(z.Pos, z.Radius * 0.8f, 0f, 0.4f); break;
                case ZoneKind.TrojanHorse: PvBeast(z.Pos, 30f, 0f, 1.5f); break;
                case ZoneKind.BonePhalanx: case ZoneKind.Stampede: PvThing(z.Pos, 24f, 0f, 1.2f, 30f); break;
                case ZoneKind.BonePrison: PvThing(z.Pos, z.Radius * 0.6f, 0f, 3f); break;
                case ZoneKind.BloodWall: PvThing(z.Pos, 14f, 0f, 2.2f, 8f); break;
                case ZoneKind.BloodSapling: case ZoneKind.GustGate: case ZoneKind.ShockGrenade: PvThing(z.Pos, 14f, 0f, 1.4f); break;
                case ZoneKind.RiftOrb: PvReliefBegin(z.Pos, 14f, 14f); rlBall = true; break;
                case ZoneKind.HangingBlade: PvThing(z.Pos, 14f, 20f); break;
                case ZoneKind.HealingFootprint: break;
            }
        }
    }
}
