using UnityEngine;

namespace Arena
{
    /// The Engineer's look (Docs/Engineer.md, mockup only: no class or game logic yet). Everything he builds is drawn in
    /// the Expanding arena's vector ink (cyan neon with a white core over a dark plate):
    ///   the pylons: a steel machine seen from above (DrawPylonBody: three feet, a six-sided plate, a role light ring, a turning
    ///     head); the Drag Pylon projects a violet grid on the floor (clipped to its circle) with a dashed rim and a slow pulse,
    ///     enemies inside trail three violet drag rings; the Med Pylon turns its barrel onto its teammate (Zone.Rider) and holds
    ///     a green heal laser on them (DrawMedBeam); an old pylon folds up as the next lands;
    ///   Breach: an amber vector hammer draws itself, swings into the wall, a white flash and cyan shards burst, then the room
    ///     behind builds in (the game's surprise-room build-in) with its contents' icon.
    /// Tools/Preview draws it through `EngineerMock` (ShotEngineer.cs); nothing in a run sets it.
    public class EngineerMock
    {
        public bool Pylon; public V2 PylonPos; public float PylonAge; public V2 OldPylonPos; public float OldFold = -1f;
        public bool Breach; public V2 WallPt, Out; public float BreachT; public int Loot = -1; public V2 LootPos; public float LootAge;
        public bool Hat; public int Model = -1;  // Model: the Engineer look drawn in place of your own model (EngineerModel.cs)
    }

    public partial class ArenaApp
    {
        internal static EngineerMock engineerMock;  // Tools/Preview only (ShotEngineer.cs)

        static readonly Rgba EngInk = new Rgba(0.36f, 0.88f, 1f), EngInkHot = new Rgba(0.72f, 0.96f, 1f), EngPlate = new Rgba(0.05f, 0.1f, 0.16f);
        static readonly Rgba EngSlow = new Rgba(0.64f, 0.55f, 1f), EngAmber = new Rgba(1f, 0.71f, 0.28f), EngHostile = new Rgba(1f, 0.37f, 0.45f);
        static readonly Rgba EngGood = new Rgba(0.44f, 0.94f, 0.66f), EngWhite = new Rgba(1f, 1f, 1f);
        public const float PylonRadius = 130f;

        /// A neon stroke: a soft wide halo, the ink, a thin white core.
        void EngStroke(V2 a, V2 b, float w, Rgba c, float alpha = 1f)
        {
            Line(a, b, w * 3.2f, c.WithAlpha(0.16f * alpha));
            Line(a, b, w, c.WithAlpha(alpha));
            Line(a, b, w * 0.35f, EngWhite.WithAlpha(0.65f * alpha));
        }

        void DrawEngineerMock(float t)
        {
            var m = engineerMock;
            if (m == null)
                return;
            if (m.OldFold >= 0f && m.OldFold < 1f)
                DrawDragPylon(m.OldPylonPos, m.PylonAge + 3f, m.OldFold, t);
            if (m.Pylon)
                DrawDragPylon(m.PylonPos, m.PylonAge, 0f, t);
            if (m.Pylon)
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && (e.Disp - m.PylonPos).Length < PylonRadius)
                        DrawDragTrail(e, t);
            if (m.Breach)
                DrawBreach(m, t);
            if (m.Loot >= 0)
                DrawBreachLoot(m.LootPos, m.Loot, m.LootAge, t);
            if (m.Hat && game.Me != null)
                DrawHardHat(game.Me.Disp, game.Me.Def.BodyR, game.Me.Aim);
        }

        // --- in a run: drawn from the replicated zone, minion and effect ---

        /// A Drag Pylon zone (ZoneKind.DragPylon): it unfolds as it lands and folds up in its last moment.
        void DrawDragPylonZone(Zone z, float t)
        {
            float age = z.Duration - z.T;
            float fold = z.T < 0.3f ? 1f - z.T / 0.3f : 0f;
            bool med = z.Kind == ZoneKind.MedPylon;
            Player mate = null;
            if (med && z.Rider != 0 && fold <= 0f)
                game.Players.TryGetValue(z.Rider, out mate);
            V2? to = mate != null ? mate.Disp : (V2?)null;
            DrawDragPylon(z.Pos, age, fold, t, z.Radius, med, to);
            if (med)  // a Med Pylon: its laser locked on the teammate it heals (the host's pick, Zone.Rider), on their drawn spot
            {
                if (to.HasValue && AbThing("MedPylon"))
                    AbMedBeam(z.Pos, to.Value, t);  // (Views/Models/AbilityEngines.cs)
                else if (to.HasValue)
                    DrawMedBeam(PylonMuzzle(z.Pos, to.Value), to.Value, t);
                return;
            }
            foreach (var e in game.Enemies.Values)
                if (e.Hp > 0f && e.Disp.CloserThan(z.Pos, z.Radius + e.Radius * 0.5f))
                    DrawDragTrail(e, t);
        }

        /// A Breach room's loot (NodeKind.BreachLoot, its kind in Rule): the icon bobbing in a ring to walk into, a label under it
        /// (an ambush shows only "?"); gone once taken.
        void DrawBreachLootNode(MapNode n)
        {
            if (n.Spent)
                return;
            float t = game.AnimT;
            int kind = Mathf.Clamp(n.Rule, 0, 4);
            Rgba c = kind == 4 ? EngAmber : LootInk[kind];
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
            Circle(n.Pos, 58f, c.WithAlpha(0.05f + 0.04f * pulse), 28);
            Arc(n.Pos, Game.BreachLootReach + 14f + 3f * pulse, 2f, c.WithAlpha(0.35f + 0.25f * pulse), 32);
            if (kind == 4)
            {
                Arc(n.Pos, 14f, 2.4f, c, 20, MathX.Pi, MathX.Pi * 1.5f);
                Circle(n.Pos + new V2(0f, 14f), 2.2f, c, 8);
            }
            else
                DrawBreachLoot(n.Pos + new V2(0f, Mathf.Sin(t * 2.6f) * 3f), kind, 1f, t);
        }

        /// One Vector Wall or Bastion tile: a glowing cyan block turned to its Aim, fading in its last second; GuardFrac its soak left.
        void DrawVectorBlock(Minion m, float t)
        {
            float a = m.T >= 0f && m.T < 1f ? m.T : 1f;
            float age = m.Duration - m.T;
            float grow = Mathf.Clamp01(age / 0.2f);
            if (MsMinion(m, t, a, grow))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                return;
            V2 f = V2.FromAngle(m.Aim), s = new V2(-f.Y, f.X);
            float hw = 17f * grow, hd = 8f * grow;
            V2 p0 = m.Disp - f * hd - s * hw, p1 = m.Disp + f * hd - s * hw, p2 = m.Disp + f * hd + s * hw, p3 = m.Disp - f * hd + s * hw;
            SetColor(EngPlate.WithAlpha(0.85f * a)); Quad(p0, p1, p2, p3);
            SetColor(EngInk.WithAlpha(0.12f * a * (0.4f + 0.6f * m.GuardFrac))); Quad(p0, p1, p2, p3);
            EngStroke(p0, p1, 1.8f, EngInk, a); EngStroke(p1, p2, 1.8f, EngInk, a); EngStroke(p2, p3, 1.8f, EngInk, a); EngStroke(p3, p0, 1.8f, EngInk, a);
            Line(m.Disp - s * hw * 0.8f, m.Disp + s * hw * 0.8f, 1f, EngInk.WithAlpha(0.4f * a));
        }

        static readonly Rgba SafeAmberHot = new Rgba(1f, 0.9f, 0.68f);

        /// Safe Room (placed like the Field Hospital): its cell (or tent) washed amber, a dashed amber rim, a pale trace round it
        /// that runs down over its minute, plus marks rising. The HUD's time and EJECT are the hospital's (DrawHospitalHint).
        void DrawSafeRoom(Zone z, float t)
        {
            float left = Mathf.Clamp01(z.T / Mathf.Max(0.01f, z.Duration)), a = Mathf.Clamp01(z.T / 0.4f) * Mathf.Clamp01((z.Duration - z.T) / 0.4f + 0.2f);
            float flick = z.T < Game.HospEject && Mathf.Repeat(t * 14f, 1f) < 0.3f ? 0.4f : 1f;  // (the last seconds: it flickers, like the hospital's gate)
            if (Game.HospIsRoom(z))
            {
                float h = z.Radius, m = 30f, e = h - m;  // (the rim sits inside the walls, not under them)
                FillRect(z.Pos.X - h, z.Pos.Y - h, 2f * h, 2f * h, EngAmber.WithAlpha(0.1f * a));
                V2[] cs = { z.Pos + new V2(-e, -e), z.Pos + new V2(e, -e), z.Pos + new V2(e, e), z.Pos + new V2(-e, e) };
                for (int k = 0; k < 4; k++)
                    PvFence(cs[k], cs[(k + 1) & 3], 30f, EngAmber, SafeAmberHot, 0.55f * a * flick, 2, k);  // (the 3D view: its walls of light, Views/Models/ReliefThings.cs)
                for (int k = 0; k < 4; k++)
                    DrawDashed(cs[k], cs[(k + 1) & 3], EngAmber.WithAlpha(0.8f * a * flick), 2.2f, 14f, 10f, t * 12f);
                float run = 8f * e * left, side = 2f * e;  // the time: a trace from the top-left corner, clockwise
                for (int k = 0; k < 4 && run > 0f; k++, run -= side)
                {
                    V2 p0 = cs[k], p1 = cs[(k + 1) & 3];
                    Line(p0 + (p0 - z.Pos).Normalized() * 8f, V2.Lerp(p0, p1, Mathf.Min(1f, run / side)) + (V2.Lerp(p0, p1, Mathf.Min(1f, run / side)) - z.Pos).Normalized() * 8f, 2.5f, SafeAmberHot.WithAlpha(0.6f * a));
                }
            }
            else
            {
                Circle(z.Pos, z.Radius, EngAmber.WithAlpha(0.08f * a), 48);
                for (int i = 0; i < 20 && Pv3D; i++)
                    PvFence(z.Pos + V2.FromAngle(MathX.Tau * i / 20f) * z.Radius, z.Pos + V2.FromAngle(MathX.Tau * (i + 1) / 20f) * z.Radius, 30f, EngAmber, SafeAmberHot, 0.5f * a * flick, 2, i);
                int dashes = 32;
                for (int i = 0; i < dashes; i++)
                    Arc(z.Pos, z.Radius, 2.2f, EngAmber.WithAlpha(0.8f * a * flick), 4, MathX.Tau * i / dashes + t * 0.2f, MathX.Tau / dashes * 0.5f);
                Arc(z.Pos, z.Radius + 6f, 2.5f, SafeAmberHot.WithAlpha(0.6f * a), 48, -MathX.Pi / 2f, MathX.Tau * left);
            }
            float spread = Game.HospIsRoom(z) ? z.Radius * 0.7f : z.Radius * 0.6f;
            for (int i = 0; i < 6; i++)
            {
                float ph = Mathf.Repeat(t * 0.4f + i / 6f, 1f);
                V2 c = z.Pos + V2.FromAngle(i * 2.4f) * spread + new V2(0f, -26f * ph);
                float al = Mathf.Sin(ph * MathX.Pi) * 0.8f * a;
                Line(c - new V2(6f, 0f), c + new V2(6f, 0f), 2.6f, EngAmber.WithAlpha(al));
                Line(c - new V2(0f, 6f), c + new V2(0f, 6f), 2.6f, EngAmber.WithAlpha(al));
            }
        }

        /// FxKind.BreachSmash: the hammer and the hit (Pos the wall, Pos2 one px on into it, T its age).
        void DrawBreachFx(Effect fx)
        {
            V2 o = fx.Pos2 - fx.Pos;
            var m = new EngineerMock { WallPt = fx.Pos, Out = o.Length > 0.01f ? o.Normalized() : new V2(0f, -1f), BreachT = fx.T };
            DrawBreach(m, Time.time);
        }

        void DrawDashed(V2 a, V2 b, Rgba c, float w, float dash, float gap, float offset)
        {
            float len = (b - a).Length;
            if (len < 1f)
                return;
            V2 d = (b - a) / len;
            float s = -Mathf.Repeat(offset, dash + gap);
            for (; s < len; s += dash + gap)
            {
                float s0 = Mathf.Max(0f, s), s1 = Mathf.Min(len, s + dash);
                if (s1 > s0)
                    Line(a + d * s0, a + d * s1, w, c);
            }
        }

        void DrawLockReticle(V2 at, float r, float t)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = t * 1.5f + i * MathX.Pi * 0.5f;
                V2 d = V2.FromAngle(a), n = new V2(-d.Y, d.X);
                EngStroke(at + d * r - n * 6f, at + d * r + n * 6f, 2.2f, EngInk);
                EngStroke(at + d * (r - 4f), at + d * (r + 4f), 2.2f, EngInk);
            }
        }

        void DrawDragPylon(V2 at, float age, float fold, float t, float radius = PylonRadius, bool med = false, V2? aimAt = null)
        {
            Rgba ink = med ? EngGood : EngSlow;
            float r = radius * (1f - fold) * Mathf.Clamp01(age / 0.25f);
            if (r > 2f)
            {
                Circle(at, r, ink.WithAlpha(0.07f), 48);
                const float sp = 26f;
                float o = Mathf.Repeat(t * 12f, sp);
                for (float x = -r + o; x < r; x += sp)
                {
                    float h = Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
                    Line(at + new V2(x, -h), at + new V2(x, h), 1.2f, ink.WithAlpha(0.28f));
                    Line(at + new V2(-h, x), at + new V2(h, x), 1.2f, ink.WithAlpha(0.28f));
                }
                int dashes = 28;
                for (int i = 0; i < dashes; i++)
                {
                    float a0 = MathX.Tau * i / dashes - t * 0.25f;
                    Arc(at, r, 2.4f, ink, 4, a0, MathX.Tau / dashes * 0.55f);
                }
                Arc(at, r, 9f, ink.WithAlpha(0.12f), 48);
                float pu = Mathf.Repeat(t * 0.6f, 1f);
                Arc(at, r * pu, 1.4f, ink.WithAlpha(0.5f * (1f - pu)), 40);
            }
            float k = 1f - fold;
            if (k <= 0.02f)
                return;
            DrawPylonBody(at, k, t, ink, med, aimAt);
        }

        /// Where the Med Pylon's laser leaves its barrel, turned toward aimAt.
        static V2 PylonMuzzle(V2 at, V2 aimAt) { V2 d = aimAt - at; return at + (d.Length > 1f ? d.Normalized() : new V2(0f, -1f)) * 27f; }

        static readonly Rgba PyPlate = new Rgba(0.15f, 0.18f, 0.22f), PyPlateHi = new Rgba(0.33f, 0.38f, 0.45f), PyDark = new Rgba(0.08f, 0.1f, 0.13f),
            PySteel = new Rgba(0.54f, 0.6f, 0.67f), PyHeal = new Rgba(0.47f, 0.9f, 0.6f), PyHealHot = new Rgba(0.84f, 1f, 0.88f);

        /// A pylon seen from above (k its unfold, 0-1), built like the game's other machines: three feet folding out, a six-sided
        /// steel plate with its role's light ring, and a turning head. The Med Pylon's head is a round housing with a green cross and
        /// a barrel turned to aimAt (the teammate); the Drag Pylon's a coil dish that spins slowly.
        void DrawPylonBody(V2 at, float k, float t, Rgba ink, bool med, V2? aimAt)
        {
            if (AbThing(med ? "MedPylon" : "DragPylon"))  // (Views/Models/AbilityEngines.cs)
            {
                AbPylon(at, k, t, ink, med, aimAt);
                return;
            }
            Rgba acc = med ? PyHeal : ink;
            Circle(at + new V2(3f, 5f), 26f * k, new Rgba(0f, 0f, 0f, 0.35f), 18);
            for (int i = 0; i < 3; i++)  // the feet
            {
                V2 d = V2.FromAngle(-MathX.Pi / 2f + MathX.Pi / 6f + i * MathX.Tau / 3f), p0 = at + d * 14f * k, p1 = at + d * 28f * k;
                Line(p0, p1, 7f * k, PyDark);
                Line(p0, p1, 3f * k, PyPlateHi);
                Polygon(p1, 5.5f * k, 4, MathX.Pi / 4f, PyPlate);
                Arc(p1, 5.5f * k, 1f, PyPlateHi, 4, MathX.Pi / 4f, MathX.Tau * 0.999f);
            }
            Polygon(at, 21f * k, 6, MathX.Pi / 6f, PyPlateHi);
            Polygon(at, 19f * k, 6, MathX.Pi / 6f, PyPlate);
            for (int i = 0; i < 6; i++)  // bolts at the corners
                Circle(at + V2.FromAngle(MathX.Pi / 6f + i * MathX.Tau / 6f) * 15.5f * k, 1.3f * k, PyPlateHi, 6);
            float pulse = 0.55f + 0.45f * Mathf.Sin(t * 3f);
            Arc(at, 13.5f * k, 2.2f, acc.WithAlpha(0.45f + 0.35f * pulse), 24);  // the role light ring
            for (int i = 0; i < 3; i++)  // three status lamps blinking in turn
            {
                float on = Mathf.Repeat(t * 1.2f - i / 3f, 1f) < 0.33f ? 1f : 0.3f;
                V2 lp = at + V2.FromAngle(-MathX.Pi / 2f + i * MathX.Tau / 3f) * 17.5f * k;
                Circle(lp, 1.8f * k, acc.WithAlpha(on), 6);
            }
            if (med)
            {
                V2 f = aimAt.HasValue && (aimAt.Value - at).Length > 1f ? (aimAt.Value - at).Normalized() : new V2(0f, -1f), s = f.Orthogonal();
                // the barrel toward the teammate: a dark sleeve, a steel tube, a lens
                Line(at + f * 6f * k, at + f * 24f * k, 9f * k, PyDark);
                Line(at + f * 7f * k, at + f * 23f * k, 5f * k, PySteel);
                Line(at + f * 14f * k - s * 2.5f * k, at + f * 14f * k + s * 2.5f * k, 1.4f, PyDark);
                Line(at + f * 23f * k, at + f * 27f * k, 10f * k, PyDark);
                Circle(at + f * 27f * k, 3f * k, aimAt.HasValue ? PyHealHot : PyHeal.WithAlpha(0.5f), 10);
                // the housing with its cross
                Circle(at, 10.5f * k, PyPlateHi, 18);
                Circle(at, 9f * k, PyPlate, 18);
                float c = 5.5f * k;
                SetColor(new Rgba(0.92f, 0.95f, 0.93f));
                Quad(at + new V2(-c, -2f * k), at + new V2(c, -2f * k), at + new V2(c, 2f * k), at + new V2(-c, 2f * k));
                Quad(at + new V2(-2f * k, -c), at + new V2(2f * k, -c), at + new V2(2f * k, c), at + new V2(-2f * k, c));
                SetColor(PyHeal);
                Quad(at + new V2(-c + 1f, -1f * k), at + new V2(c - 1f, -1f * k), at + new V2(c - 1f, 1f * k), at + new V2(-c + 1f, 1f * k));
                Quad(at + new V2(-1f * k, -c + 1f), at + new V2(1f * k, -c + 1f), at + new V2(1f * k, c - 1f), at + new V2(-1f * k, c - 1f));
            }
            else
            {
                Circle(at, 10.5f * k, PyPlateHi, 18);
                Circle(at, 9f * k, PyDark, 18);
                for (int i = 0; i < 3; i++)  // the coil, turning
                    Arc(at, (2.5f + i * 2.2f) * k, 1.4f, ink.WithAlpha(0.95f - i * 0.2f), 10, -t * (2f + i) + i * 2f, MathX.Pi * 1.2f);
                Circle(at, 1.8f * k, ink, 8);
            }
        }

        /// The Med Pylon's heal laser, from its barrel to the teammate it heals: a soft green glow round a solid beam, small lights
        /// travelling down it, and on the teammate a soft green light with plus marks rising.
        void DrawMedBeam(V2 a, V2 b, float t)
        {
            V2 d = b - a;
            float len = d.Length;
            if (len < 1f)
                return;
            V2 dir = d / len, side = dir.Orthogonal();
            float flick = 1f + 0.08f * Mathf.Sin(t * 7f);
            SoftBand(a, b, side, 8f * flick, PyHeal, 0.16f);
            Line(a, b, 3f, PyHeal.WithAlpha(0.85f));
            Line(a, b, 1.2f, PyHealHot.WithAlpha(0.7f));
            const float sp = 75f;
            for (float u = Mathf.Repeat(t * 110f, sp); u < len; u += sp)  // the heal travelling down it
            {
                float al = Mathf.Clamp01(u / 25f) * Mathf.Clamp01((len - u) / 25f);
                V2 c = a + dir * u;
                SoftDot(c, 7f, PyHeal, 0.45f * al);
                Line(c - dir * 5f, c + dir * 5f, 2.4f, PyHealHot.WithAlpha(0.9f * al));
            }
            SoftDot(a, 8f, PyHeal, 0.5f);
            Circle(b, 24f, PyHeal.WithAlpha(0.08f), 20);
            SoftDot(b, 26f, PyHeal, 0.22f);
            for (int i = 0; i < 3; i++)
            {
                float rp = Mathf.Repeat(t * 0.7f + i / 3f, 1f);
                V2 c = b + V2.FromAngle(i * 2.1f + 0.4f) * 16f + new V2(0f, -22f * rp);
                float al = Mathf.Sin(rp * MathX.Pi) * 0.9f;
                Line(c - new V2(4f, 0f), c + new V2(4f, 0f), 2.2f, PyHeal.WithAlpha(al));
                Line(c - new V2(0f, 4f), c + new V2(0f, 4f), 2.2f, PyHeal.WithAlpha(al));
            }
        }

        /// A band from a to b, `half` wide each side of its middle, fading from `alpha` at the middle to clear at its edges.
        void SoftBand(V2 a, V2 b, V2 side, float half, Rgba c, float alpha)
        {
            Rgba mid = c.WithAlpha(alpha), edge = c.WithAlpha(0f);
            V2 o = side * half;
            VTri(a, mid, b, mid, b + o, edge);
            VTri(a, mid, b + o, edge, a + o, edge);
            VTri(a, mid, b, mid, b - o, edge);
            VTri(a, mid, b - o, edge, a - o, edge);
        }

        /// A round glow: `alpha` at its middle, clear at radius r.
        void SoftDot(V2 at, float r, Rgba c, float alpha)
        {
            Rgba mid = c.WithAlpha(alpha), edge = c.WithAlpha(0f);
            const int segs = 18;
            for (int i = 0; i < segs; i++)
                VTri(at, mid, at + V2.FromAngle(MathX.Tau * i / segs) * r, edge, at + V2.FromAngle(MathX.Tau * (i + 1) / segs) * r, edge);
        }

        void DrawDragTrail(Enemy e, float t)
        {
            V2 back = V2.FromAngle(e.Facing + MathX.Pi);
            for (int i = 1; i <= 3; i++)
                Arc(e.Disp + back * (e.Radius + i * 8f), 3f + i * 0.6f, 1.6f, EngSlow.WithAlpha(0.85f - i * 0.2f), 12);
        }

        void DrawHardHat(V2 at, float r, float aim)
        {
            V2 f = V2.FromAngle(aim), s = new V2(-f.Y, f.X);
            // a hard hat seen from above: an amber shell over the back of the head and a brim jutting forward
            Arc(at - f * (r * 0.2f), r * 0.62f, 3.4f, EngAmber, 18, aim + MathX.Pi * 0.5f, MathX.Pi);
            Line(at - f * (r * 0.2f) + s * (r * 0.75f), at - f * (r * 0.2f) - s * (r * 0.75f), 3f, EngAmber);
            Circle(at - f * (r * 0.5f), 2.2f, EngWhite, 8);
        }

        void DrawBreach(EngineerMock m, float t)
        {
            float bt = m.BreachT;
            V2 o = m.Out, side = new V2(-o.Y, o.X);
            // the hammer: drawn in over 0.55 s behind you, swung into the wall by 0.75 s, faded by 1.3 s
            if (bt < 1.3f)
            {
                float draw = Mathf.Clamp01(bt / 0.55f);
                float swing = bt < 0.55f ? -1.15f + draw * 0.15f : Mathf.Clamp(-1f + (bt - 0.55f) / 0.2f * 1.0f, -1f, 0f);
                float alpha = bt > 0.9f ? Mathf.Clamp01(1f - (bt - 0.9f) / 0.4f) : 1f;
                V2 pivot = m.WallPt - o * 150f;
                V2 hd = V2.FromAngle(o.Angle + swing), hs = new V2(-hd.Y, hd.X);
                bool made = AbThing("BreachHammer");
                if (made)  // (the 3D view: its model, Views/Models/AbilityRelics.cs)
                    AbBreachHammer(pivot, hd.Angle, draw, alpha);
                System.Func<float, float, V2> P = (along, across) => pivot + hd * along + hs * across;
                var segs = new[] {
                    P(0f, 0f), P(118f, 0f),
                    P(118f, -40f), P(118f, 40f), P(118f, 40f), P(150f, 40f), P(150f, 40f), P(150f, -40f), P(150f, -40f), P(118f, -40f),
                    P(118f, -24f), P(150f, -24f), P(118f, 24f), P(150f, 24f), P(14f, -7f), P(14f, 7f) };
                int n = segs.Length / 2;
                float dn = made ? 0f : draw * n;
                for (int i = 0; i < n; i++)
                {
                    float u = Mathf.Clamp01(dn - i);
                    if (u <= 0f)
                        break;
                    V2 a = segs[i * 2], b = segs[i * 2 + 1];
                    EngStroke(a, a + (b - a) * u, 2.8f, EngAmber, alpha);
                }
            }
            // the hit: a white flash over the hole and cyan shards thrown back into the arena
            if (bt >= 0.75f && bt < 1.6f)
            {
                float u = (bt - 0.75f) / 0.85f;
                if (u < 0.35f)
                {
                    float fa = 1f - u / 0.35f;
                    V2 c = m.WallPt;
                    SetColor(EngWhite.WithAlpha(0.85f * fa));
                    Quad(c - side * 90f - o * 30f, c + side * 90f - o * 30f, c + side * 90f + o * 30f, c - side * 90f + o * 30f);
                    Circle(c, 140f * u / 0.35f, EngWhite.WithAlpha(0.15f * fa), 40);
                }
                Arc(m.WallPt, 30f + 120f * u, 5f * (1f - u) + 1f, EngInk.WithAlpha(1f - u), 48, o.Angle + MathX.Pi * 0.5f, MathX.Pi);
                for (int i = 0; i < 26; i++)
                {
                    float h1 = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.55f, 1f), h2 = Mathf.Repeat(Mathf.Sin(i * 78.233f) * 12543.1f, 1f);
                    float ang = o.Angle + MathX.Pi + (h1 - 0.5f) * 2.6f;
                    float dist = (60f + 240f * h2) * (1f - (1f - u) * (1f - u));
                    V2 p = m.WallPt + side * ((h2 - 0.5f) * 90f) + V2.FromAngle(ang) * dist;
                    V2 d = V2.FromAngle(i * 1.7f + u * 9f * (h1 - 0.5f)) * (5f + 8f * h1);
                    EngStroke(p - d, p + d, 2f, i % 3 == 0 ? EngWhite : EngInk, 1f - u);
                }
            }
        }

        static readonly Rgba[] LootInk = { EngInk, EngAmber, EngGood, EngSlow, EngHostile };

        /// 0 vector cache, 1 supply crate, 4 ambush (2 and 3 were the Strider's, retired).
        void DrawBreachLoot(V2 at, int kind, float age, float t)
        {
            float pop = Mathf.Clamp01(age / 0.3f);
            if (pop <= 0f)
                return;
            float s = 16f * (pop < 1f ? 0.6f + 0.6f * pop : 1f + Mathf.Sin(t * 4f) * 0.05f);
            Rgba c = LootInk[kind];
            Circle(at, s * 1.8f, c.WithAlpha(0.12f), 24);
            switch (kind)
            {
                case 0:
                {
                    V2 a = at + new V2(0f, -s), b = at + new V2(s, 0f), d = at + new V2(0f, s), e = at + new V2(-s, 0f);
                    SetColor(c.WithAlpha(0.25f)); Quad(a, b, d, e);
                    EngStroke(a, b, 2.4f, c); EngStroke(b, d, 2.4f, c); EngStroke(d, e, 2.4f, c); EngStroke(e, a, 2.4f, c);
                    break;
                }
                case 1:
                    FillRect(at.X - s * 0.7f, at.Y - s * 0.45f, s * 1.4f, s * 0.9f, c.WithAlpha(0.2f));
                    EngStroke(at + new V2(-s * .7f, -s * .45f), at + new V2(s * .7f, -s * .45f), 2.4f, c);
                    EngStroke(at + new V2(s * .7f, -s * .45f), at + new V2(s * .7f, s * .45f), 2.4f, c);
                    EngStroke(at + new V2(s * .7f, s * .45f), at + new V2(-s * .7f, s * .45f), 2.4f, c);
                    EngStroke(at + new V2(-s * .7f, s * .45f), at + new V2(-s * .7f, -s * .45f), 2.4f, c);
                    EngStroke(at + new V2(-s * .7f, -s * .1f), at + new V2(s * .7f, -s * .1f), 2f, c);
                    break;
                default:
                    EngStroke(at + new V2(0f, -s * .7f), at + new V2(s * .65f, s * .5f), 2.4f, c);
                    EngStroke(at + new V2(s * .65f, s * .5f), at + new V2(-s * .65f, s * .5f), 2.4f, c);
                    EngStroke(at + new V2(-s * .65f, s * .5f), at + new V2(0f, -s * .7f), 2.4f, c);
                    EngStroke(at + new V2(0f, -s * .25f), at + new V2(0f, s * .1f), 2.4f, c);
                    Circle(at + new V2(0f, s * .3f), 1.8f, c, 6);
                    break;
            }
        }
    }
}
