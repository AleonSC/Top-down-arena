using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Relief (Docs/Views.md, Dec 22): any top-down drawing as a real 3D model in the camera views, built while it is drawn, so
    /// every look, pose and wind-up made for Top-down moves in 3D too. From PvReliefBegin to PvReliefEnd (or the next change of
    /// what's drawn: PvFloor, PvStand, ...) each shape (all the triangles after one SetColor) becomes a solid:
    ///   where    on top of the shapes already drawn under it; the first big shape is the body and stands on the floor; a small
    ///            one beside the body (an arm, a blade) hangs at chest height, or low down when it was drawn before the body (feet, a tail)
    ///   height   by its own width, less for each layer it stands on, so a head is a dome and a badge a stud
    ///   sides    lit from the camera's upper left, darker at the foot; a round shape gets a bevelled rim
    ///   flat     see-through shapes (glows, tints), thin rings and long lanes stay flat: on the floor when they reach past the body
    ///   parts    of a weapon or a floor thing: sculpted as rods, balls, blades and slabs with a neon edge (Turned.cs)
    ///   outline  a fill drawn a little smaller over its dark outline is the same solid: its rim keeps the outline
    /// Who uses it: enemies and minions without a model of their own (PvStandEnemy, PvStandMinion), players' arms, heads and
    /// held weapons (PvReliefAt), things standing on the floor (Views/Models/ReliefThings.cs). Top-down is never touched.
    public partial class ArenaApp
    {
        struct RlSolid { public V2 C, Ax; public float A, B, Base, Top, Bev; public int Level; public bool Round, Ball; }

        static bool rlOn;            // shapes are being raised (SetColor and Tri feed them here)
        static ArenaApp rlApp;       // (SetColor is static)
        V2 rlAt;                     // the body's middle
        float rlR, rlZ0, rlLong;     // its radius; the height it stands at; a shape longer than this many radii is a lane, not a part
        float rlFlatZ;               // where Px puts a see-through corner now (VTri)
        float rlTop;                 // the highest lid so far
        float rlK = 1f;              // how tall its shapes stand (1: as wide as they are, about)
        bool rlHeld;                 // held things (arms, weapons): no body, everything rests at rlZ0
        bool rlBody;                 // the body has been drawn
        bool rlUp;                   // the drawing is side-on and stands upright (PvThingUp)
        float rlFoot;                // (upright) how far off the floor its anchor is
        V2 rlFace, rlRight;          // (upright) toward the camera and across, along the floor
        V2 rlAxR, rlAxU;             // (upright) the drawing's own right and up
        V2 rlShift;                  // added to every corner: a drawing lifted by drawing it higher up the screen, put back over its place
        bool rlStatic;               // a thing on the floor: its parts stand on the floor, none hang in the air
        float rlTall;                // over 0: a wall or a door: its bodies stand this high, what's drawn on them is thin
        bool rlBall;                 // its body is a ball (an orb, a star, a moon), not a drum
        bool rlShot;                 // a shot in the air: round shapes are balls, the rest solids round its height (ReliefShots.cs)
        bool rlPlain;                // a plate (a chest card's face): every shape lies flat on it, in the order drawn
        V2[] rlTri = new V2[768];     // the shape being drawn: its triangles' corners
        int rlN;                     // how many corners
        bool rlSkip;                 // it's off the screen: nothing is kept
        float rlPx;                  // screen pixels to a floor pixel, at its middle
        readonly List<RlSolid> rlSolids = new List<RlSolid>(64);
        V2[] rlEa = new V2[256], rlEb = new V2[256], rlEn = new V2[256];  // the shape's outline: edges and the way out of each
        V2 rlL;                      // the light on the floor plane
        static readonly float[] RlRise = { 1.5f, 0.95f, 0.55f, 0.35f, 0.22f };  // a shape's height by the layer it stands on
        const float RlSolidAlpha = 0.42f;
        float rlSolidA;              // a shape fainter than this is a glow, not a solid (less while the whole body is see-through)

        /// Raise what's drawn next round `at` (a body of radius r) into solids, standing `z` off the floor. No-op in Top-down.
        void PvReliefBegin(V2 at, float r, float z = 0f, float tall = 1f, float reach = 3f)
        {
            if (!pvProject || pvEye || pvMode == 2)  // (first person keeps its cards)
                return;
            if (rlOn)
                PvReliefEnd();
            pvMode = 5;
            pvModelNow = true;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
            rlAt = at; rlR = Mathf.Max(2f, r); rlZ0 = z; rlLong = reach; rlK = tall;
            rlTop = z; rlFlatZ = z; rlHeld = false; rlBody = false; rlBall = false; rlSolidA = RlSolidAlpha; rlUp = false; rlStatic = false; rlTall = 0f; rlShift = V2.Zero; rlShot = false; rlPlain = false;
            rlN = 0; rlSolids.Clear();
            // off the screen (its whole reach, as tall as it can stand): its shapes are dropped
            Vector3 mid = PvToCam(at.X, at.Y, z);
            float span = rlR * Mathf.Min(reach, 6f) + 60f;
            rlPx = pvFocal / Mathf.Max(20f, mid.z);
            rlSkip = reach <= 6f && (mid.z < -span || mid.z > 1f && (Mathf.Abs(mid.x) - span > pvCx / pvFocal * (mid.z + span) || Mathf.Abs(mid.y) - span > pvCy / pvFocal * (mid.z + span)));
            V2 toCam = new V2(-pvFwd.x, -pvFwd.y);
            toCam = toCam.Length > 1e-4f ? toCam / toCam.Length : new V2(0f, 1f);
            rlL = (new V2(pvRight.x, pvRight.y) * -0.75f + toCam * 0.45f).Normalized();
            rlFace = toCam; rlRight = new V2(pvRight.x, pvRight.y); rlAxR = new V2(1f, 0f); rlAxU = new V2(0f, -1f);
            RlTurnBegin(at, z, mid.z);  // (sculpted: Turned.cs)
            rlApp = this;
            rlOn = true;
        }

        /// Held things (arms, a weapon, a head) round a body: they rest at height `z`, however long.
        void PvReliefHeld(V2 at, float r, float z)
        {
            PvReliefBegin(at, r, z, 1f, 14f);
            rlHeld = true;
        }

        /// An enemy with a figure or model of its own (OfficerModels.cs, WardenModel.cs, EnemyModels.cs), or drawn as a player.
        bool PvOwnModel(Enemy e)
        {
            switch (e.Type)
            {
                case EnemyType.Guard: case EnemyType.TaserGuard: case EnemyType.SecurityGuard: case EnemyType.RiotShield:
                case EnemyType.GasGrenadier: case EnemyType.Turnkey: case EnemyType.Thug: case EnemyType.Shiv:
                case EnemyType.Warden: case EnemyType.Shadow:
                    return true;
            }
            return PvSculpted(e) || pvEnemyStyle != 0 && PvEnemyHasModel(e);
        }

        /// An enemy without a model of its own: its drawing raised (from PvStandEnemy).
        void PvReliefEnemy(Enemy e)
        {
            if (!PvOwnModel(e))
            {
                PvReliefBegin(e.Disp, e.Def.Radius, PvHover(e.Type) * e.Def.Radius);
                rlBall = PvIsBall(e.Type);
            }
        }

        static bool PvIsBall(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Eclipse: case EnemyType.Singularity: case EnemyType.GravityWell: case EnemyType.CageWell: case EnemyType.SmallWell:
                case EnemyType.Collapsar: case EnemyType.WhiteDwarf: case EnemyType.Nova: case EnemyType.Moonward: case EnemyType.BallLightning:
                case EnemyType.Graviton: case EnemyType.Orbiter: case EnemyType.Pulsar: case EnemyType.Bloater: case EnemyType.Phylactery:
                case EnemyType.Thunderhead: case EnemyType.Swarmer:
                    return true;
            }
            return false;
        }

        /// How far off the floor a flying or floating enemy hangs, in its radii.
        static float PvHover(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Worker: case EnemyType.Soldier: case EnemyType.HoneyLobber: case EnemyType.Stinger: case EnemyType.Needler:
                case EnemyType.Bumble: case EnemyType.Hornet: case EnemyType.HiveBomber: case EnemyType.CombShield:
                    return 1.1f;
                case EnemyType.HiveQueen: case EnemyType.Eclipse: case EnemyType.Singularity: case EnemyType.StormHerald:
                    return 0.5f;
                case EnemyType.Wisp: case EnemyType.BoundWraith: case EnemyType.ScytheWraith: case EnemyType.Shade: case EnemyType.GravityWell:
                case EnemyType.CageWell: case EnemyType.SmallWell: case EnemyType.SingularityShard: case EnemyType.BallLightning: case EnemyType.Lens:
                case EnemyType.Implosion: case EnemyType.WhiteDwarf: case EnemyType.Nova: case EnemyType.Ember: case EnemyType.Orbiter:
                case EnemyType.Debris: case EnemyType.Thunderhead: case EnemyType.Phylactery:
                    return 0.7f;
            }
            return 0f;
        }

        /// A minion stood up (WorldRenderer.cs): its drawing raised.
        void PvStandMinion(Minion m)
        {
            float r = m.Def.Radius * m.Scale;
            PvStand(m.Disp, r);
            if (PvSculpted(m.Kind))  // (a figure of its own, from its look: SculptedMinions.cs)
            {
                if (pvProject)
                    PvFlatRound();
                return;
            }
            PvReliefBegin(m.Disp, r, PvHover(m.Kind) * r, 1f, 6f);
        }

        static float PvHover(MinionKind k)
        {
            switch (k)
            {
                case MinionKind.Bat: case MinionKind.Bee: case MinionKind.BumbleBot: case MinionKind.Butterfly: case MinionKind.Fairy:
                case MinionKind.HiveBomber: case MinionKind.HiveDrone: case MinionKind.Phoenix: case MinionKind.Wyvern: case MinionKind.Nimbus:
                case MinionKind.Sprite: case MinionKind.Wisp: case MinionKind.LightOrb: case MinionKind.StormOrb: case MinionKind.OrbitShard:
                case MinionKind.DancingBlade: case MinionKind.Glyph: case MinionKind.Grimoire: case MinionKind.SoulLantern: case MinionKind.WailingSpirit:
                case MinionKind.TwinScythe: case MinionKind.ThrownScythe: case MinionKind.Imp: case MinionKind.BloodImp: case MinionKind.Demon:
                    return 1.1f;
            }
            return 0f;
        }

        /// A player's look that isn't a class figure (a robot tool in hand, a recruit): its whole drawing raised, from its card.
        void PvReliefPlayer(Player p)
        {
            if (pvProject && pvMode == 1)
                PvReliefBegin(p.Disp, p.Def.BodyR, 0f, 1.45f, 6f);
            PvReliefFaint(p);
        }

        /// A blinking or hidden player's see-through body stays solid.
        void PvReliefFaint(Player p) => rlSolidA = p.InvulnT > 0f || p.VanishT > 0f || Game.Phased(p) ? 0.12f : RlSolidAlpha;

        /// What a player holds or swings next: solid, at chest height (PvStandPlayer's card again after it: PvCardAgain).
        void PvReliefWeapon(Player p)
        {
            if (pvProject && !PvHidesMe(p))
                PvReliefHeld(p.Disp, p.Def.BodyR, (PvHeroes ? MsHeldZ * MsHeroU : FigChest + 3f) * p.Def.BodyR / 18f);
            rlEdge = MsHeroEdge(p.Def.Color);
            PvReliefFaint(p);
        }

        /// The last shape goes in and the drawing is flat again (at the relief's own mode: the caller says what's next).
        void PvReliefEnd()
        {
            if (!rlOn)
                return;
            RlFlush();
            rlOn = false;
            RlTurnEnd();
            pvModelNow = false;
            WpFlush();  // (its weapon from Blender: WeaponBlender.cs)
            if (indRims.Count > 0)
                IndRimsFlush();  // (Indicators.cs)
        }

        /// After a body raised by relief: what's drawn next (its bars, marks and stars) is an upright sprite over its head.
        void PvOverhead(V2 pos, float r)
        {
            if (!rlOn)
                return;
            float lift = Mathf.Max(r, rlTop - r * 0.75f);
            PvReliefEnd();
            PvStandSprite(pos, 0f, lift);
            pvReach2 = Mathf.Max(pvReach2, r * r * 36f);
        }

        /// Tri, while a relief is on: the triangle joins the shape being drawn.
        void RlAdd(V2 a, V2 b, V2 c)
        {
            if (rlSkip)
                return;
            if (rlN + 3 > rlTri.Length)
                System.Array.Resize(ref rlTri, rlTri.Length * 2);
            if (rlShift.Y != 0f || rlShift.X != 0f) { a += rlShift; b += rlShift; c += rlShift; }
            rlTri[rlN] = a; rlTri[rlN + 1] = b; rlTri[rlN + 2] = c;
            rlN += 3;
        }

        /// Where a gradient's triangle (VTri: a glow, always see-through) lies: on the floor when it reaches past the body.
        void RlGradient(V2 a, V2 b, V2 c)
        {
            if (rlShot || rlPlain)
            {
                rlFlatZ = rlZ0;
                return;
            }
            a += rlShift; b += rlShift; c += rlShift;
            float far = rlR * 1.25f, f2 = far * far;
            bool wide = (a - rlAt).LengthSq > f2 || (b - rlAt).LengthSq > f2 || (c - rlAt).LengthSq > f2;
            rlFlatZ = rlHeld ? rlZ0 : wide || !rlBody ? rlShift.Y > 0f ? 0.5f : rlZ0 : rlTop;
        }

        static bool RlSame(V2 a, V2 b) => Mathf.Abs(a.X - b.X) < 0.02f && Mathf.Abs(a.Y - b.Y) < 0.02f;

        /// The highest lid under a point, and its layer (-1: none).
        int RlUnder(V2 p, out float top) => RlUnder(p, out top, out _);

        int RlUnder(V2 p, out float top, out float shoulder)
        {
            top = -1f; shoulder = -1f;
            int level = -1;
            for (int i = 0; i < rlSolids.Count; i++)
            {
                var s = rlSolids[i];
                if (s.Top <= top && !s.Ball)
                    continue;
                V2 d = p - s.C;
                float u = (d.X * s.Ax.X + d.Y * s.Ax.Y) / s.A, v = (d.Y * s.Ax.X - d.X * s.Ax.Y) / s.B;
                if (s.Round ? u * u + v * v > 1.02f : Mathf.Abs(u) > 1f || Mathf.Abs(v) > 1f)
                    continue;
                if (s.Ball)  // (on its curve)
                {
                    float half = (s.Top - s.Base) * 0.5f, z = s.Base + half + half * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u - v * v));
                    if (z <= top)
                        continue;
                    top = shoulder = z;
                    level = s.Level;
                    continue;
                }
                top = s.Top;
                shoulder = s.Top - (u * u + v * v > 0.42f ? s.Bev : 0f);  // (out on its bevel: lower than the lid)
                level = s.Level;
            }
            return level;
        }

        /// A finished shape: work out where it stands and how tall it is, then draw its sides, rim and lid.
        void RlFlush()
        {
            int n = rlN / 3;
            if (n == 0)
                return;
            if (rlPlain)
            {
                RlLid(n, rlZ0);
                rlN = 0;
                return;
            }
            // its middle (by area), its long axis and half sizes
            V2 c = V2.Zero;
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                V2 p = rlTri[i * 3], q = rlTri[i * 3 + 1], w = rlTri[i * 3 + 2];
                float k = Mathf.Abs((q.X - p.X) * (w.Y - p.Y) - (q.Y - p.Y) * (w.X - p.X)) * 0.5f;
                area += k;
                c += (p + q + w) * (k / 3f);
            }
            if (area < 0.05f)
            {
                rlN = 0;
                return;
            }
            c = c / area;
            V2 far = c + new V2(1f, 0f);
            float best = 0f;
            for (int i = 0; i < rlN; i++)
            {
                float d2 = (rlTri[i] - c).LengthSq;
                if (d2 > best) { best = d2; far = rlTri[i]; }
            }
            float A = Mathf.Max(0.2f, Mathf.Sqrt(best)), B = 0.2f;
            bool fan = n >= 5;  // a fan round its middle: a disc, an ellipse, a polygon
            V2 hub = rlTri[0];
            if (n == 2 && RlSame(rlTri[0], rlTri[3]))  // a line or a box: along its longer side
                far = c + ((rlTri[1] - rlTri[0]).LengthSq > (rlTri[2] - rlTri[1]).LengthSq ? rlTri[1] - rlTri[0] : rlTri[2] - rlTri[1]);
            V2 ax = (far - c).Normalized();
            float maxU = 0.2f;
            for (int i = 0; i < rlN; i++)
            {
                V2 d = rlTri[i] - c;
                maxU = Mathf.Max(maxU, Mathf.Abs(d.X * ax.X + d.Y * ax.Y));
                B = Mathf.Max(B, Mathf.Abs(d.Y * ax.X - d.X * ax.Y));
                if (fan && i % 3 == 0 && !RlSame(rlTri[i], hub))
                    fan = false;
            }
            A = maxU;
            float fill = area / (Mathf.PI * A * B);
            bool ring = n > 4 && !fan && fill < 0.62f && !RlCovers(n, c);  // open in the middle
            float reach = (c - rlAt).Length + A;
            bool wide = reach > rlR * 1.35f && B > rlR * 0.9f;
            float ink = glCur.r + glCur.g + glCur.b;
            bool shadow = rlSolids.Count == 0 && (glCur.a < 0.9f && ink < 0.12f && rlSolidA >= RlSolidAlpha || glCur.a < 0.7f && ink < 0.13f);  // the drawing's own shadow or crater on the floor
            bool solid = glCur.a >= rlSolidA && A < rlR * rlLong && !shadow;

            if (rlShot)
            {
                RlShotShape(n, c, ax, A, B, area, fan, hub, solid);
                rlN = 0;
                return;
            }

            rlTc = c; rlTx = ax; rlTA = A; rlTB = B; rlTArea = area;

            // what it stands on: the lids under its middle and most of it
            float under, edge = 999f;
            int level = RlUnder(c, out under), hits = level >= 0 ? 1 : 0, asked = 1;
            int step = Mathf.Max(1, rlN / (B * rlPx < 4f ? 3 : 8));  // (a detail of a few pixels: a rougher look)
            for (int i = 0; i < rlN && rlSolids.Count > 0; i += step)  // (nothing drawn under it yet: it stands on the floor)
            {
                float top, sh;
                int lv = RlUnder(c + (rlTri[i % 3 == 0 ? i + 1 : i] - c) * 0.8f, out top, out sh)  /* (not a fan's middle) */;
                asked++;
                if (lv < 0)
                    continue;
                hits++;
                edge = Mathf.Min(edge, sh);
                if (top > under) { under = top; level = lv; }
            }
            bool rim = (ring || B < rlR * 0.16f) && reach < rlR * 1.2f;  // a rim or a line along the body's edge: a thin trim on its lid
            bool stands = hits >= asked * (rim ? 0.3f : 0.6f);

            float z0, h;
            int lay = 0;
            bool drawn = false;
            if (solid && !ring && rlSolids.Count > 0)
            {
                var last = rlSolids[rlSolids.Count - 1];
                float ka = A / last.A, kb = B / last.B;
                if ((c - last.C).Length < last.B * 0.22f + 0.4f && ka > 0.66f && ka < 1.03f && kb > 0.55f && kb < 1.06f)  // the fill of its outline
                {
                    if (RlTurns && (ka > 0.82f || last.A - A < rlR * 0.16f) && (kb > 0.7f || last.B - B < rlR * 0.12f))
                        RlDropOutline();
                    last.Bev = RlRaise(n, last.Base, last.Top + 0.05f, fan, hub, last.Ball);
                    last.Top += 0.05f; last.A = Mathf.Max(last.A, A); last.B = Mathf.Max(last.B, B);
                    rlSolids[rlSolids.Count - 1] = last;
                    drawn = true;
                }
            }
            if (!drawn)
            {
                if (stands)
                {
                    z0 = (rim && edge < under ? edge : under) + 0.05f;  // (a rim round a bevelled lid lies on its shoulder)
                    lay = Mathf.Min(level + 1, RlRise.Length - 1);
                }
                else if (!solid || ring || wide)
                    z0 = rlHeld ? rlZ0 : wide || !rlBody ? rlZ0 + 0.1f : rlZ0 + rlR * 0.55f;
                else if (rlHeld)
                {
                    z0 = rlZ0;
                    lay = 1;
                }
                else if (rlTall > 0f || rlStatic && !rlUp)
                {
                    z0 = rlZ0;
                    rlBody = true;
                }
                else if (B >= rlR * 0.42f || (!rlBody && A >= rlR * 0.7f && B >= rlR * 0.3f))
                {
                    z0 = rlZ0;
                    rlBody = true;
                }
                else
                {
                    z0 = rlZ0 + rlR * (rlBody ? 0.6f : 0.12f);
                    lay = 1;
                }
                if (ring && !stands && rlBody && !wide && !rlHeld)
                    z0 = rlZ0 + rlR * 0.9f;  // (a loop at the body's side)
                if (!solid || (ring && !stands) || (wide && !stands && ring))
                    RlLid(n, z0);
                else
                {
                    h = Mathf.Clamp(Mathf.Min(B, rlR * 0.95f) * RlRise[lay] * rlK, 0.35f, rlR * 1.6f);
                    if (rlStatic && !stands && B < rlR * 0.16f && reach > rlR * 1.15f)
                        h = Mathf.Min(h, 1.2f);  // (a dash or a line round it: a trim on the floor)
                    if (rlTall > 0f)
                        h = lay == 0 ? rlTall : Mathf.Min(h, 1.2f);
                    bool ball = rlBall && lay == 0 && fan && B >= rlR * 0.42f;
                    if (ball)
                        h = B * 1.75f;
                    else if (lay == 0 && h > 45f && rlTall <= 0f)
                        h = 45f + (h - 45f) * 0.35f;  // (a giant doesn't hide the room behind it)
                    if (ring && stands)
                        h = Mathf.Min(h, 0.6f + rlR * 0.05f);
                    if (z0 + h > rlZ0 + rlR * 3f && rlTall <= 0f)
                        h = Mathf.Max(0.3f, rlZ0 + rlR * 3f - z0);
                    if (n == 2 && RlTurns && A > B * 2f && B < rlR * 0.34f)  // (a rod is as thick as it is wide)
                        h = Mathf.Max(h, B * (stands ? 1.2f : 1.7f));
                    float bev = RlRaise(n, z0, z0 + h, fan, hub, ball);
                    if (!ring)
                        rlSolids.Add(new RlSolid { C = c, Ax = ax, A = A, B = B, Base = z0, Top = z0 + h, Bev = bev, Level = lay, Round = fan || n > 4, Ball = ball });
                    rlTop = Mathf.Max(rlTop, z0 + h);
                }
            }
            rlN = 0;
        }

        /// Is a point inside the shape?
        bool RlCovers(int n, V2 p)
        {
            for (int i = 0; i < n; i++)
            {
                V2 a = rlTri[i * 3], b = rlTri[i * 3 + 1], c = rlTri[i * 3 + 2];
                float s0 = (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
                float s1 = (c.X - b.X) * (p.Y - b.Y) - (c.Y - b.Y) * (p.X - b.X);
                float s2 = (a.X - c.X) * (p.Y - c.Y) - (a.Y - c.Y) * (p.X - c.X);
                if (s0 >= 0f && s1 >= 0f && s2 >= 0f || s0 <= 0f && s1 <= 0f && s2 <= 0f)
                    return true;
            }
            return false;
        }

        void RlVtx(V2 p, float z)
        {
            if (!rlUp)
            {
                PvVtx(PvToCam(p.X, p.Y, z));
                return;
            }
            var w = RlWorld(p, z);
            PvVtx(PvToCam(w.x, w.y, w.z));
        }

        /// A corner of the drawing in the arena, `z` up from the floor; upright (rlUp): the drawing stands, its shapes `z` toward you.
        Vector3 RlWorld(V2 p, float z)
        {
            if (!rlUp)
                return new Vector3(p.X, p.Y, z);
            V2 d = p - rlAt;
            float x = d.Dot(rlAxR);
            return new Vector3(rlAt.X + rlRight.X * x + rlFace.X * z, rlAt.Y + rlRight.Y * x + rlFace.Y * z, rlFoot + d.Dot(rlAxU));
        }

        /// Does a side with the way out `o` face the camera at `a`?
        bool RlFacing(V2 a, V2 o, float z)
        {
            if (!rlUp)
                return (pvCam.x - a.X) * o.X + (pvCam.y - a.Y) * o.Y > 0f;
            var w = RlWorld(a, z);
            float ox = o.Dot(rlAxR);
            return ((pvCam.x - w.x) * rlRight.X + (pvCam.y - w.y) * rlRight.Y) * ox + (pvCam.z - w.z) * o.Dot(rlAxU) > 0f;
        }

        /// The shape flat at height z.
        void RlLid(int n, float z)
        {
            for (int i = 0; i < n * 3; i++)
                RlVtx(rlTri[i], z);
        }

        /// The shape as a solid from z0 to z1: its sides turned to the camera, a bevel round a disc (its height returned), its lid.
        float RlRaise(int n, float z0, float z1, bool fan, V2 hub, bool ball)
        {
            if (RlTurns && RlSculpt(n, z0, z1, fan, hub, ball))
                return 0f;
            rlFrom = -1;
            Color own = glCur;
            int e = (z1 - z0) * rlPx < 0.5f ? 0 : RlOutline(n, fan);  // (sides under half a pixel high don't show)
            float h = z1 - z0;
            if (ball && !rlUp)
                return RlBall(e, z0, h, own, hub);
            float bev = fan ? Mathf.Min(h * 0.4f, 6f) : 0f, inset = fan ? 0.8f : 1f;
            if (h * rlPx < 1.2f || h < 0.8f) { bev = 0f; inset = 1f; }
            for (int i = 0; i < e; i++)
            {
                V2 a = rlEa[i], b = rlEb[i], o = rlEn[i];
                float lit = o.X * rlL.X + o.Y * rlL.Y;
                if (RlFacing(a, o, z1))
                {
                    float s = 0.66f + 0.24f * lit;
                    Color hi = RlShade(own, s), lo = RlShade(own, s * 0.62f);
                    glCur = lo; RlVtx(a, z0); RlVtx(b, z0);
                    glCur = hi; RlVtx(b, z1 - bev);
                    glCur = lo; RlVtx(a, z0);
                    glCur = hi; RlVtx(b, z1 - bev); RlVtx(a, z1 - bev);
                }
                if (bev > 0f)
                {
                    glCur = RlShade(own, 0.94f + 0.26f * lit);
                    V2 a1 = hub + (a - hub) * inset, b1 = hub + (b - hub) * inset;
                    RlVtx(a, z1 - bev); RlVtx(b, z1 - bev); RlVtx(b1, z1);
                    RlVtx(a, z1 - bev); RlVtx(b1, z1); RlVtx(a1, z1);
                }
            }
            glCur = h > rlR * 0.4f ? RlLidLit(own) : own;
            for (int i = 0; i < n * 3; i++)
                RlVtx(bev > 0f ? hub + (rlTri[i] - hub) * inset : rlTri[i], z1);
            glCur = own;
            return bev;
        }

        /// A round body as a ball from z0, h high: bands of its outline, lit from above and the camera's left.
        float RlBall(int e, float z0, float h, Color own, V2 hub)
        {
            const int bands = 6;
            float half = h * 0.5f;
            for (int k = 0; k < bands; k++)
            {
                float t0 = -1.1f + (Mathf.PI / 2f + 1.1f) * k / bands, t1 = -1.1f + (Mathf.PI / 2f + 1.1f) * (k + 1) / bands;
                float c0 = Mathf.Cos(t0), c1 = Mathf.Max(0f, Mathf.Cos(t1)), y0 = z0 + half + half * Mathf.Sin(t0), y1 = z0 + half + half * Mathf.Sin(t1);
                float up = Mathf.Sin((t0 + t1) * 0.5f), side = Mathf.Cos((t0 + t1) * 0.5f);
                for (int i = 0; i < e; i++)
                {
                    V2 a = rlEa[i] - hub, b = rlEb[i] - hub, o = rlEn[i];
                    V2 at = hub + a * c0;
                    if (((pvCam.x - at.X) * o.X + (pvCam.y - at.Y) * o.Y) * side + (pvCam.z - y0) * up <= 0f)
                        continue;
                    float s = 0.74f + 0.3f * up + 0.24f * side * (o.X * rlL.X + o.Y * rlL.Y);
                    glCur = up > 0.5f ? RlLidLit(RlShade(own, s)) : RlShade(own, s);
                    RlVtx(at, y0); RlVtx(hub + b * c0, y0); RlVtx(hub + b * c1, y1);
                    if (c1 > 0.01f)
                    {
                        RlVtx(at, y0); RlVtx(hub + b * c1, y1); RlVtx(hub + a * c1, y1);
                    }
                }
            }
            glCur = own;
            return 0f;
        }

        /// A tall shape's lid catches the light: a dark one would read as a hole.
        static Color RlLidLit(Color c) => new Color(Mathf.Min(1f, c.r * 1.12f + 0.05f), Mathf.Min(1f, c.g * 1.12f + 0.05f), Mathf.Min(1f, c.b * 1.12f + 0.055f), c.a);

        static Color RlShade(Color c, float s) => new Color(Mathf.Min(1f, c.r * s), Mathf.Min(1f, c.g * s), Mathf.Min(1f, c.b * s), c.a);

        /// The shape's outer edges into rlEa/rlEb with the way out of each (rlEn); 0 when it has too many triangles to look.
        int RlOutline(int n, bool fan)
        {
            int m = 0;
            if (n > 70)
                return 0;
            for (int i = 0; i < n; i++)
            {
                V2 a = rlTri[i * 3], b = rlTri[i * 3 + 1], c = rlTri[i * 3 + 2];
                if (fan)
                    RlEdge(b, c, a, ref m);
                else
                {
                    if (!RlShared(n, i, a, b)) RlEdge(a, b, c, ref m);
                    if (!RlShared(n, i, b, c)) RlEdge(b, c, a, ref m);
                    if (!RlShared(n, i, c, a)) RlEdge(c, a, b, ref m);
                }
            }
            return m;
        }

        bool RlShared(int n, int self, V2 a, V2 b)
        {
            for (int j = 0; j < n; j++)
            {
                if (j == self)
                    continue;
                int k = j * 3;
                bool a0 = RlSame(rlTri[k], a) || RlSame(rlTri[k + 1], a) || RlSame(rlTri[k + 2], a);
                if (a0 && (RlSame(rlTri[k], b) || RlSame(rlTri[k + 1], b) || RlSame(rlTri[k + 2], b)))
                    return true;
            }
            return false;
        }

        void RlEdge(V2 a, V2 b, V2 inner, ref int m)
        {
            if (m >= rlEa.Length)
                return;
            V2 d = b - a;
            float len = d.Length;
            if (len < 0.01f)
                return;
            V2 o = new V2(-d.Y, d.X) / len;
            if ((inner.X - a.X) * o.X + (inner.Y - a.Y) * o.Y > 0f)
                o = -o;
            rlEa[m] = a; rlEb[m] = b; rlEn[m] = o;
            m++;
        }
    }
}
