using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only: BossGateLook.cs calls it through `gateDraw`): five looks for the boss gate in the 3D view, drawn with the game's own kit.
    ///   0 Rift:      a standing ring of steel blocks with the boss's shape walking up to you inside it
    ///   1 Hologram:  a projector plate; the boss as a hologram over it, static at first, solid once the team is in
    ///   2 Stones:    today's circle carved in the floor, seven standing stones round it and a sculpted skull over it
    ///   3 Pit:       the floor broken open under a film of light; the boss down there, coming up
    ///   4 Its own:   a gate of each boss's (the Warden, the Devourer, the Singularity, the Hive Queen), closing over the team
    /// `open`: how far it has opened, `fill`: the team's fill, `go`: how far it has gone off since (all 0 to 1). Scenes: ShotGateClip.cs.
    public partial class ArenaApp
    {
        internal static int gateMock = -1;
        internal static float gateGo;           // 0: waiting; to 1 as the gate takes the team
        internal static EnemyType gateBoss = EnemyType.Warden;
        const int GtSlots = 40;                 // (the kit's ids for its models: BsBegin's slots)

        Rgba gtInk, gtHot, gtDeep;
        V2 gtBack, gtRight;                     // along the floor: away from the camera, across the screen
        static readonly Rgba GtSteel = new Rgba(0.2f, 0.21f, 0.26f), GtSteelLite = new Rgba(0.36f, 0.38f, 0.45f), GtStone = new Rgba(0.3f, 0.28f, 0.32f), GtBlack = new Rgba(0.02f, 0.015f, 0.03f);

        internal void GateMockDraw(V2 c, float open, float fill, int inside, int alive, float t)
        {
            gtInk = gateRed; gtHot = gateHot; gtDeep = gateRed.Mix(GtBlack, 0.86f);
            gtBack = new V2(pvFwd.x, pvFwd.y).Normalized(); gtRight = new V2(pvRight.x, pvRight.y).Normalized();
            float go = gateGo;
            open *= 1f - Mathf.Clamp01((go - 0.72f) / 0.26f);  // (what's left folds away)
            switch (gateMock)
            {
                case 0: GtRift(c, open, fill, go, t); break;
                case 1: GtHolo(c, open, fill, go, t); break;
                case 2: GtStones(c, open, fill, go, t); break;
                case 3: GtPit(c, open, fill, go, t); break;
                default:
                    if (gateBoss == EnemyType.Devourer) GtMaw(c, open, fill, go, t);
                    else if (gateBoss == EnemyType.Singularity) GtHole(c, open, fill, go, t);
                    else if (gateBoss == EnemyType.HiveQueen) GtComb(c, open, fill, go, t);
                    else GtCell(c, open, fill, go, t);
                    break;
            }
            foreach (var p in game.Players.Values)  // whoever is in: a ring of light at their feet
                if (!p.Downed && p.Disp.DistanceTo(c) < Game.GateR && go < 0.3f)
                {
                    Arc(p.Disp, 19f, 2.4f, gtHot.WithAlpha(0.9f), 28);
                    Arc(p.Disp, 23f + 2f * Mathf.Sin(t * 5f), 1.2f, gtHot.WithAlpha(0.5f), 28);
                }
            GtLamps(c, open, inside, alive, go, t);
        }

        // --- Shared -------------------------------------------------------------------------------------------------------

        Vector3 GtV(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static Vector3 GtOff(V2 d, float z) => new Vector3(d.X, -d.Y, z);  // (in a model: its y runs up the arena)
        void GtGlow(Vector3 p, float r, Rgba col, float a) => BsGlow(new Vector3(p.x, -p.y, p.z), r, col, a);  // (BsGlow's y runs down the arena, the solids' up it)
        void GtGroup(V2 at) => PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        void GtTri(Vector3 a, Rgba ca, Vector3 b, Rgba cb, Vector3 c, Rgba cc) => EfTriCam(EfCam(a), EfCam(b), EfCam(c), EfInk(ca), EfInk(cb), EfInk(cc));
        void GtQuad(Vector3 a, Rgba ca, Vector3 b, Rgba cb, Vector3 c, Rgba cc, Vector3 d, Rgba cd) { GtTri(a, ca, b, cb, c, cc); GtTri(a, ca, c, cc, d, cd); }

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

        /// A boss's figure round `at`, `r` its radius, `rise` off the floor, see-through by `a`, gone to `ink` by `tint`, turned by `turn` from facing you; drawn
        /// as if it stood `behind` further off.
        void GtBoss(EnemyType type, V2 at, float r, float rise, float a, Rgba ink, float tint, float turn, Rgba edge, float t, float behind = 0f)
        {
            if (type == EnemyType.ReaperOfDusk && gtPair == 0)
            {
                gtPair = 1;
                GtBoss(EnemyType.ReaperOfDawn, at + gtRight * r * 1.1f, r * 0.85f, rise, a, ink, tint, turn, edge, t, behind);
                GtBoss(EnemyType.ReaperOfDusk, at - gtRight * r * 1.1f, r * 0.85f, rise, a, ink, tint, turn, edge, t, behind);
                gtPair = 0;
                return;
            }
            var e = PreviewEnemy(type);
            float face = (-gtBack).Angle + turn;
            e.Facing = face; e.Disp = e.Pos = at;
            var look = MsLookOf(type);
            if (a < 0.02f || !PvModelBegin(at + gtBack * behind))
                return;
            MsStepOn(e, r / MsUnits);
            MsBegin(at, face, r / MsUnits, edge);
            mAlpha = a; m3Rise = rise; mTintCol = ink; mTintA = tint;
            float was = BossTurn;
            BossTurn = face - Mathf.PI / 2f;
            look.Draw(e, e.Def.Color.WithAlpha(1f), t);
            BossTurn = was;
            MsEnd(e.Id, face, 256 + Time.frameCount);
            m3Rise = 0f; mTintA = 0f; mAlpha = 1f;
            PvModelEnd();
            PvFloor();
        }
        int gtPair;

        /// The radius that makes a boss `tall` px high, no wider than `most`.
        float GtSize(EnemyType type, float tall, float most) => Mathf.Min(most, tall / Mathf.Max(30f, MsLookOf(type).Top) * MsUnits);

        /// A lamp a standing player, before the gate: a gem over a steel foot, lit and higher once they're in.
        void GtLamps(V2 c, float open, int inside, int alive, float go, float t)
        {
            for (int k = 0; k < alive; k++)
            {
                float a = (-gtBack).Angle + (k - (alive - 1) / 2f) * -0.36f;
                V2 at = c + V2.FromAngle(a) * Game.GateR * 1.62f;
                bool lit = k < inside;
                float up = (lit ? 21f : 13f) * open + 1.4f * Mathf.Sin(t * 2.4f + k), al = 1f - go;
                if (al < 0.05f)
                    return;
                GlowDisc(at, lit ? 44f : 22f, lit ? gtHot : gtInk, (lit ? 0.55f : 0.2f) * al);
                if (!BsBegin(at, GtSlots - 1 - k, lit ? gtHot : gtInk))
                    continue;
                mAlpha = al;
                MsO(0f, 0f, 8f, 8f); MsO(0f, 2.5f, 8f, 8f); MsO(0f, 5f, 4.5f, 4.5f);
                MsLathe(GtSteel, 10, 6);
                msPlain = false;
                MsPart(V3(0f, 0f, up), 0f, t * (lit ? 2.2f : 0.7f));
                Rgba gem = lit ? gtHot.Mix(Rgba.White, 0.35f) : gtInk.Mix(GtBlack, 0.45f);
                MsO(0f, -7f, 0.1f, 0.1f); MsO(0f, 0f, 4.6f, 4.6f); MsO(0f, 7f, 0.1f, 0.1f);
                MsLathe(gem, 4, 4, 0f, 0f, 0f, !lit);
                MsWhole();
                if (lit)
                    GtGlow(V3(0f, 0f, up), 17f, gtHot, 0.7f * al);
                BsEnd();
            }
        }

        /// Sparks going up round c, always some of them in the air.
        void GtEmbers(V2 c, int slot, int n, float wide, float high, float a, float quick, float t, Rgba col)
        {
            if (a <= 0.02f || !BsBegin(c, slot, col))
                return;
            for (int i = 0; i < n; i++)
            {
                float k = (t * quick * (0.6f + 0.7f * TH(i * 3.1f)) + TH(i * 1.7f)) % 1f, an = MathX.Tau * TH(i * 5.3f + Mathf.Floor(t * quick * (0.6f + 0.7f * TH(i * 3.1f)) + TH(i * 1.7f))) + k * 1.4f, d = wide * Mathf.Sqrt(TH(i * 7.7f)) * (1f - 0.3f * k);
                float al = a * Mathf.Min(1f, k * 6f) * (1f - k);
                Vector3 p = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, high * k);
                BsStreak(p - V3(0f, 0f, 7f + 6f * TH(i * 2.2f)), p, 1.5f, col.WithAlpha(al));
                GtGlow(p, 5f, col, al * 0.6f);
            }
            BsEnd();
        }

        /// The flash as it takes the team: a ring over the floor, a pillar, a white disc.
        void GtTake(V2 c, float go, float R, int slot)
        {
            if (go <= 0f)
                return;
            float k = go, a = (1f - k) * (1f - k);
            GlowDisc(c, R * (1.4f + 2.2f * k), gtHot.Mix(Rgba.White, 0.5f), 0.9f * a);
            Arc(c, R * (0.9f + 1.6f * TEase(k)), 9f * (1f - k) + 1f, gtHot.Mix(Rgba.White, 0.5f).WithAlpha(a), 64);
            if (BsBegin(c, slot, gtHot))
            {
                BsPillar(0f, 0f, R * 0.95f * (1f - 0.75f * TEase(k)), 330f, gtHot, Mathf.Min(1f, k * 9f) * (1f - k));
                BsEnd();
            }
        }

        // --- 0. The rift: a standing ring ---------------------------------------------------------------------------------

        void GtRift(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), live = Mathf.Clamp01((open - 0.55f) / 0.45f), shut = 1f - TEase(go), breath = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
            V2 at = c + gtBack * R * 0.98f;
            const float H = 80f, Rr = 62f;
            GlowDisc(c, R * 2.6f, gtInk, (0.16f + 0.22f * fill) * e);
            Circle(c, R * 1.2f * e, gtDeep.WithAlpha(0.9f), 64);
            Arc(c, R * 1.2f * e, 2.2f, GtSteelLite.Mix(gtInk, 0.35f), 64);
            Arc(c, R * 0.98f * e, 1.4f, gtInk.WithAlpha(0.7f), 64);
            GtGauge(c, R * 1.02f, R * 1.15f, 40, open, fill, go);
            for (int k = 0; k < 3; k++)  // rings running in to the ring's foot
            {
                float q = (t * 0.45f + k / 3f) % 1f;
                Arc(V2.Lerp(c, at, q * 0.6f), R * 0.94f * (1f - q * 0.85f), 1.6f, gtInk.WithAlpha(0.55f * live * q * (1f - q) * 4f), 48);
            }
            float a0 = (-gtBack).Angle;
            for (int i = 0; i < 22; i++)
            {
                float q = (i + 0.5f) / 22f, k = Mathf.Sin(MathX.Pi * q);
                GtWedge(at + gtBack * 6f, 12f, R * 2.05f, a0 - 1.05f + 2.1f * i / 22f, 2.1f / 22f, gtHot.WithAlpha((0.4f + 0.25f * fill) * live * shut * k * k), gtInk.WithAlpha(0f), 1);
            }  // the light it throws over the floor

            Vector3 u = GtOff(gtRight, 0f), uw = GtV(gtRight, 0f), mid = GtV(at, H);
            if (live > 0f && shut > 0.03f)  // its surface: arms of light turning into its middle
            {
                GtGroup(at + gtBack * 26f);
                float wide = Rr * TEase(live) * (0.25f + 0.75f * shut);
                const int rings = 11, segs = 44;
                for (int i = 0; i < rings; i++)
                    for (int j = 0; j < segs; j++)
                    {
                        float r0 = (float)i / rings, r1 = (i + 1f) / rings, a = MathX.Tau * j / segs, b = MathX.Tau * (j + 1) / segs;
                        GtQuad(GtRiftAt(mid, uw, wide, r0, a), GtRiftCol(r0, a, t, fill, breath), GtRiftAt(mid, uw, wide, r1, a), GtRiftCol(r1, a, t, fill, breath),
                            GtRiftAt(mid, uw, wide, r1, b), GtRiftCol(r1, b, t, fill, breath), GtRiftAt(mid, uw, wide, r0, b), GtRiftCol(r0, b, t, fill, breath));
                    }
                PvFloor();
                // The boss in it, a shape against the light: further off at first, at the threshold when the team is in.
                float near = 0.62f + 0.38f * TEase(fill), sway = Mathf.Sin(t * 1.3f) * 2f;
                float r = GtSize(gateBoss, 104f * near, 44f * near);
                GtBoss(gateBoss, at + gtBack * 6f + gtRight * sway, r, H - 52f * near, live * shut, gtInk.Mix(GtBlack, 0.9f), 0.97f - 0.5f * fill * fill, 0f, gtHot, t, 14f);
            }
            if (BsBegin(at, 0, gtHot))  // the ring: blocks that fly together, a lit seam between each two
            {
                const int n = 20;
                Vector3 fwd = GtOff(gtBack, 0f);
                for (int i = 0; i < n; i++)
                {
                    float late = Mathf.Clamp01(open * 1.5f - 0.5f * TH(i * 3.3f)), q = TEase(late), a = MathX.Tau * (i + 0.5f) / n + (1f - q) * 1.6f * (TH(i * 1.9f) - 0.5f), off = (1f - q) * (60f + 90f * TH(i * 5.1f)) + go * go * 130f * (0.4f + TH(i * 2.7f));
                    Vector3 rad = u * Mathf.Cos(a) + V3(0f, 0f, 1f) * Mathf.Sin(a), tan = V3(0f, 0f, 1f) * Mathf.Cos(a) - u * Mathf.Sin(a), p = V3(0f, 0f, H) + rad * (Rr + 7f + off);
                    if (p.z < 3f)
                        p.z = 3f;
                    bool big = i % 5 == 2;
                    mAlpha = q * (1f - go);
                    float len = (Rr + 7f) * MathX.Pi / n * 0.93f;
                    MsBox(p, tan, fwd, rad, V3(len, big ? 9.5f : 7.5f, big ? 9.5f : 7f), 2f, big ? GtSteelLite : GtSteel);
                    float far = Mathf.Abs(((i + 0.5f) / n + 0.25f) % 1f - 0.5f) * 2f;  // (lit from its foot up)
                    bool lit = far < fill * 1.05f;
                    msPlain = true;
                    MsBox(p - fwd * (big ? 9.9f : 7.9f), tan, fwd, rad, V3(len * (big ? 0.42f : 0.62f), 0.6f, big ? 4.4f : 1.5f), 0f, lit ? gtHot.Mix(Rgba.White, 0.45f) : gtInk.Mix(GtBlack, 0.35f));
                    msPlain = false;
                    if (big && lit)
                        GtGlow(p - fwd * 11f, 18f, gtHot, 0.8f * (1f - go));
                }
                mAlpha = e * (1f - go);
                for (int s = -1; s <= 1; s += 2)  // its feet
                    MsBox(u * (s * 34f) + V3(0f, 0f, 7f), u, fwd, V3(0f, 0f, 1f), V3(17f, 15f, 7f), 3f, GtSteel);
                GtGlow(V3(0f, 0f, H), 150f, gtInk, (0.2f + 0.22f * fill) * live * shut);
                BsEnd();
            }
            GtEmbers(c + gtBack * R * 0.5f, 2, 16, R * 0.9f, 90f, live * (0.5f + 0.5f * fill) * shut, 0.5f, t, gtHot);
            GtTake(c, go, R, 3);
        }

        Vector3 GtRiftAt(Vector3 mid, Vector3 u, float wide, float r, float a) => mid + u * (Mathf.Cos(a) * r * wide) + new Vector3(0f, 0f, Mathf.Sin(a) * r * wide);

        Rgba GtRiftCol(float r, float a, float t, float fill, float breath)
        {
            float arm = 0.5f + 0.5f * Mathf.Sin(a * 3f + (float)System.Math.Log(r + 0.12f) * 5.5f + t * (1.6f + 2.4f * fill)), fine = 0.5f + 0.5f * Mathf.Sin(a * 7f - (float)System.Math.Log(r + 0.1f) * 9f + t * 2.3f);
            float rim = Mathf.Clamp01((r - 0.72f) / 0.28f), core = Mathf.Clamp01(1f - r * 1.9f), k = Mathf.Clamp01(0.22f + 0.5f * arm * (0.5f + 0.5f * r) + 0.18f * fine + 0.55f * rim * rim + (0.35f + 0.5f * fill + 0.1f * breath) * core);
            return k < 0.5f ? gtDeep.Mix(gtInk, k * 2f) : gtInk.Mix(gtHot.Mix(Rgba.White, 0.4f), (k - 0.5f) * 2f);
        }

        // --- 1. The hologram: a projector ---------------------------------------------------------------------------------

        void GtHolo(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), live = Mathf.Clamp01((open - 0.5f) / 0.5f) * (1f - TEase(go));
            GlowDisc(c, R * 2.5f, gtInk, (0.2f + 0.2f * fill) * e);
            Circle(c, R * 1.2f * e, new Rgba(0.035f, 0.04f, 0.055f, 0.96f), 64);
            for (int k = 0; k < 6; k++)  // six floor plates, their joints
            {
                float a = gtBack.Angle + k * MathX.Tau / 6f + MathX.Pi / 6f;
                GtWedge(c, R * 0.34f * e, R * 0.96f * e, a + 0.03f, MathX.Tau / 6f - 0.06f, GtSteel.Mix(GtBlack, 0.55f), GtSteel.Mix(GtBlack, 0.25f + 0.12f * (k & 1)), 8);
                V2 d = V2.FromAngle(a);
                Line(c + d * R * 0.36f * e, c + d * R * 0.95f * e, 1.2f, gtInk.WithAlpha(0.6f));
            }
            for (int k = 0; k < 3; k++)
                Arc(c, R * (0.52f + 0.15f * k) * e, 1f, gtInk.WithAlpha(0.3f), 56);
            for (int k = 0; k < 72; k++)  // a dial of ticks
            {
                V2 d = V2.FromAngle(k * MathX.Tau / 72f);
                Line(c + d * R * (k % 6 == 0 ? 0.87f : 0.92f) * e, c + d * R * 0.96f * e, 1.1f, gtInk.WithAlpha(k % 6 == 0 ? 0.9f : 0.45f));
            }
            float sweep = t * 1.7f;  // a scan running round it
            GtWedge(c, R * 0.34f, R * 0.96f, sweep - 0.7f, 0.7f, gtHot.WithAlpha(0f), gtHot.WithAlpha(0.02f), 1);
            for (int k = 0; k < 8; k++)
                GtWedge(c, R * 0.34f * e, R * 0.96f * e, sweep - 0.09f * k, 0.09f, gtHot.WithAlpha(0.26f * (1f - k / 8f) * live), gtHot.WithAlpha(0.2f * (1f - k / 8f) * live), 1);
            GtGauge(c, R * 1.02f, R * 1.15f, 36, open, fill, go);
            Arc(c, R * 1.2f * e, 2f, GtSteelLite, 64);
            Circle(c, R * 0.3f * e, GtBlack, 32);
            Circle(c, R * 0.22f * e, gtHot.WithAlpha(0.6f + 0.3f * fill), 28);
            Circle(c, R * 0.12f * e, Rgba.White.WithAlpha(0.9f), 20);
            for (int k = 0; k < 4; k++)  // four emitters on the rim, each with a beam up to it
            {
                V2 d = V2.FromAngle(gtBack.Angle + MathX.Pi / 4f + k * MathX.Pi / 2f), q = c + d * R * 1.32f;
                if (!BsBegin(q, 4 + k, gtHot))
                    continue;
                mAlpha = e * (1f - go);
                float rise = 26f * e;
                MsO(0f, 0f, 11f, 11f); MsO(0f, 5f, 10f, 10f); MsO(0f, 8f, 6f, 6f); MsO(0f, rise, 4f, 4f);
                MsLathe(GtSteel, 8, 6);
                Vector3 inw = GtOff(-d, 0f), sd = GtOff(d.Orthogonal(), 0f);
                MsBox(V3(0f, 0f, rise + 3f), inw, sd, V3(0f, 0f, 1f), V3(8f, 6f, 5f), 1.6f, GtSteelLite);
                msPlain = true;
                MsBox(V3(0f, 0f, rise + 3f) + inw * 8.4f, inw, sd, V3(0f, 0f, 1f), V3(0.8f, 4f, 2.6f), 0f, gtHot.Mix(Rgba.White, 0.6f));
                msPlain = false;
                if (live > 0.05f)
                {
                    Vector3 from = V3(0f, 0f, rise + 3f) + inw * 9f, to = GtOff(c - q, 58f + 10f * k);
                    BsStreak(from, to, 2f, gtHot.WithAlpha((0.14f + 0.3f * fill) * live));
                    GtGlow(from, 14f, gtHot, 0.8f * live);
                }
                BsEnd();
            }
            if (live <= 0.02f)
            {
                GtTake(c, go, R, 3);
                return;
            }
            float glitch = GateHash((int)(t * 14f), 3, 5), jump = fill < 0.98f && glitch > 0.86f ? (glitch - 0.93f) * 160f : 0f, solid = TEase(fill), bob = 3f * Mathf.Sin(t * 1.6f), z0 = 40f + bob;
            SwitchToGlow(true);  // the cone of light it stands in
            GtGroup(c + gtBack * 30f);
            const int side = 30;
            for (int i = 0; i < side; i++)
            {
                V2 a = V2.FromAngle(i * MathX.Tau / side), b = V2.FromAngle((i + 1) * MathX.Tau / side);
                float w = 0.65f + 0.35f * Mathf.Sin(i * 2.4f + t * 3f);
                GtQuad(GtV(c + a * 12f, 2f), gtHot.WithAlpha(0.22f * w * live), GtV(c + b * 12f, 2f), gtHot.WithAlpha(0.22f * w * live), GtV(c + b * 56f, 78f), gtInk.WithAlpha(0f), GtV(c + a * 56f, 78f), gtInk.WithAlpha(0f));
            }
            SwitchToGlow(false);
            PvFloor();
            float r = GtSize(gateBoss, 112f, 47f);
            GtBoss(gateBoss, c + gtRight * jump, r, z0, (0.5f + 0.5f * solid) * live, gtInk.Mix(gtHot, 0.35f), 0.82f - 0.72f * solid, Mathf.Sin(t * 0.6f) * 0.7f * (1f - solid), gtHot, t);
            GtGroup(c - gtBack * 24f);  // scan lines over it, and a bright one going up
            float high = 132f, wide = 60f;
            Vector3 u = GtV(gtRight, 0f), foot = GtV(c, z0 - 6f);
            for (int k = 0; k < 30; k++)
            {
                float z = high * (k + (t * 5f) % 1f) / 30f, hw = wide * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(z / high * 2f - 1f, 4f)));
                Rgba ink = new Rgba(0f, 0f, 0f, 0.34f * (1f - 0.75f * solid) * live), none = ink.WithAlpha(0f);
                Vector3 l = foot + u * -hw + V3(0f, 0f, z), m = foot + V3(0f, 0f, z), q = foot + u * hw + V3(0f, 0f, z), th = V3(0f, 0f, 1.7f);
                GtQuad(l, none, m, ink, m + th, ink, l + th, none);
                GtQuad(m, ink, q, none, q + th, none, m + th, ink);
            }
            SwitchToGlow(true);
            float up = (t * 0.5f) % 1f * high;
            for (int k = 0; k < 2; k++)
            {
                float th = k == 0 ? 2.2f : 15f;
                Rgba ink = gtHot.WithAlpha((k == 0 ? 0.6f : 0.16f) * live), none = ink.WithAlpha(0f);
                Vector3 m = foot + V3(0f, 0f, up), l = m - u * wide, q = m + u * wide, h = V3(0f, 0f, th);
                GtQuad(l, none, m, ink, m - h, k == 0 ? ink : none, l - h, none);
                GtQuad(m, ink, q, none, q - h, none, m - h, k == 0 ? ink : none);
            }
            SwitchToGlow(false);
            PvFloor();
            if (BsBegin(c, 8, gtHot))  // rings of data round its foot and its head
            {
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < 24; i++)
                    {
                        if (GateHash(i, k, 11) < 0.3f)
                            continue;
                        float a = i * MathX.Tau / 24f + t * (k == 0 ? 0.6f : -0.9f), b = a + MathX.Tau / 24f * 0.8f, rr = k == 0 ? 52f : 40f, z = k == 0 ? 36f : 150f;
                        BsStreak(V3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, z), V3(Mathf.Cos(b) * rr, Mathf.Sin(b) * rr, z), 1.8f, gtHot.WithAlpha((k == 0 ? 0.8f : 0.5f) * live));
                    }
                GtGlow(V3(0f, 0f, 90f), 110f, gtInk, (0.22f + 0.15f * fill) * live);
                BsEnd();
            }
            GtTake(c, go, R, 3);
        }

        // --- 2. The stones: the circle, carved ----------------------------------------------------------------------------

        void GtGroove(V2 a, V2 b, float w, float lit)
        {
            Line(a, b, w * 2.1f, GtBlack.WithAlpha(0.95f));
            Line(a, b, w * 0.8f, gtInk.Mix(GtBlack, 0.55f));
            if (lit <= 0f)
                return;
            V2 m = V2.Lerp(a, b, Mathf.Clamp01(lit));
            Line(a, m, w * 3.4f, gtInk.WithAlpha(0.22f));
            Line(a, m, w * 1.05f, gtHot.Mix(Rgba.White, 0.2f));
        }

        void GtStones(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), live = Mathf.Clamp01((open - 0.4f) / 0.6f), pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.6f), shut = 1f - TEase(go);
            GlowDisc(c, R * 2.7f, gtInk, (0.2f + 0.3f * fill) * e);
            Circle(c, R * 1.22f * e, GtStone.Mix(GtBlack, 0.72f), 64);
            for (int k = 0; k < 14; k++)  // flagstones round its rim, a hair apart, each its own shade
            {
                float a = k * MathX.Tau / 14f;
                Rgba s = GtStone.Mix(GtBlack, 0.38f + 0.18f * TH(k * 2.3f)).Mix(gtInk, 0.05f);
                GtWedge(c, R * 0.965f * e, R * 1.2f * e, a + 0.012f, MathX.Tau / 14f - 0.024f, s.Mix(GtBlack, 0.25f), s, 4);
                float m = a + MathX.Pi / 14f; bool on = fill > (k + 0.5f) / 14f || go > 0f;
                V2.Axes(m, out V2 d, out V2 sd);
                V2 o = c + d * R * 1.083f * e;
                Rgba rune = on ? gtHot.Mix(Rgba.White, 0.3f) : gtInk.WithAlpha(0.55f + 0.25f * pulse);
                int kind = (int)(TH(k * 7.1f) * 4f);
                if (kind == 0) { Line(o - d * 5f, o + d * 5f, 2f, rune); Line(o - d * 1f, o + d * 3f + sd * 4f, 1.8f, rune); }
                else if (kind == 1) { Line(o - d * 5f + sd * 3f, o + d * 5f, 2f, rune); Line(o - d * 5f - sd * 3f, o + d * 5f, 2f, rune); }
                else if (kind == 2) { Line(o - d * 5f - sd * 3f, o + d * 5f - sd * 3f, 2f, rune); Line(o - d * 5f + sd * 3f, o + d * 5f + sd * 3f, 2f, rune); Line(o - sd * 3f, o + sd * 3f, 1.8f, rune); }
                else { Line(o - d * 5f, o + d * 5f, 2f, rune); Line(o + d * 2f - sd * 4f, o + d * 2f + sd * 4f, 1.8f, rune); }
            }
            Circle(c, R * 0.95f * e, GtStone.Mix(GtBlack, 0.8f).Mix(gtInk, 0.04f), 64);
            float sp = gtBack.Angle, rr = R * 0.88f * e;
            for (int k = 0; k < 7; k++)  // the seven-pointed star as grooves the light runs along
                GtGroove(c + V2.FromAngle(sp + k * MathX.Tau / 7f) * rr, c + V2.FromAngle(sp + (k + 3) * MathX.Tau / 7f) * rr, 2.2f, Mathf.Clamp01((live - 0.5f) * 0.6f + fill * 0.9f));
            Arc(c, rr, 4.4f, GtBlack, 64); Arc(c, rr, 1.8f, gtInk, 64);
            Circle(c, R * 0.33f * e, GtBlack, 36);
            FanGradient(c, R * 0.33f * e, gtHot.WithAlpha(0.35f + 0.5f * fill), gtInk.WithAlpha(0.15f), 32);
            Arc(c, R * 0.33f * e, 2.6f, gtHot, 40);
            for (int k = 0; k < 7; k++)  // the stones, rising one after another
            {
                float a = sp + (k + 0.5f) * MathX.Tau / 7f, up = TEase(Mathf.Clamp01(open * 1.7f - 0.7f * ((k * 3) % 7) / 7f)), sink = up * (1f - go * 0.9f), tall = (56f + 16f * TH(k * 3.7f)) * (Mathf.Abs(Mathf.Cos(a - (-gtBack).Angle)) > 0.6f && Mathf.Cos(a - (-gtBack).Angle) > 0f ? 0.62f : 1f);
                V2 d = V2.FromAngle(a), q = c + d * R * 1.42f;
                bool on = fill > (k + 0.6f) / 7f || go > 0f;
                Circle(q, 15f * up, GtBlack.WithAlpha(0.8f), 16);
                GlowDisc(q, 42f, gtInk, (on ? 0.5f : 0.15f) * up);
                if (sink < 0.03f || !BsBegin(q, 4 + k, on ? gtHot : gtInk))
                    continue;
                Vector3 inw = GtOff(-d, 0f), sd = GtOff(d.Orthogonal(), 0f), ax = (V3(0f, 0f, 1f) + inw * 0.16f).normalized, ay = sd, az = Vector3.Cross(ax, ay).normalized;
                float h = tall * 0.5f * sink;
                Rgba stone = GtStone.Mix(GtBlack, 0.12f + 0.15f * TH(k * 1.3f));
                MsBox(ax * h, ax, ay, az, V3(h, 10.5f, 6.5f), 2.6f, stone);
                MsBox(ax * (h * 2f + 3f) + sd * 2f, ax, ay, az, V3(6f, 7.5f, 5f), 2.4f, stone.Mix(Rgba.White, 0.05f));
                MsBox(ax * 4f, ax, ay, az, V3(5f, 14f, 10f), 2.4f, stone.Mix(GtBlack, 0.2f));
                Rgba glow = on ? gtHot.Mix(Rgba.White, 0.4f) : gtInk.Mix(GtBlack, 0.3f - 0.2f * pulse);
                Vector3 toCam = GtOff(-gtBack, 0f), f = az * (Vector3.Dot(az, toCam) >= 0f ? 7.1f : -7.1f), m = ax * (h * 1.1f) + f;  // a rune cut in the face you see
                MsVein(m - ax * h * 0.5f, m + ax * h * 0.5f, 1.3f, glow);
                MsVein(m + ax * h * 0.1f - ay * 5f, m + ax * h * 0.42f, 1.2f, glow); MsVein(m + ax * h * 0.1f + ay * 5f, m + ax * h * 0.42f, 1.2f, glow);
                if (k % 2 == 0) MsVein(m - ax * h * 0.35f - ay * 5f, m - ax * h * 0.35f + ay * 5f, 1.2f, glow);
                if (on)
                {
                    Vector3 tip = ax * (h * 2f + 9f), to = GtOff(c - q, 84f);
                    GtGlow(tip, 20f, gtHot, 0.9f * shut);
                    BsBolt(tip, to, 1.3f, gtHot, (int)(t * 16f) * 7 + k * 31, 0.75f * shut);
                }
                BsEnd();
            }
            if (live > 0.03f && BsBegin(c, 0, gtHot))  // the skull over its middle, watching you
            {
                float s = 1.35f * TEase(live) * (1f + 0.12f * fill + 0.9f * go), z = 84f + 4f * Mathf.Sin(t * 1.7f), jaw = 2f + 5f * fill + 1.2f * Mathf.Sin(t * 5f) * fill;
                mAlpha = shut;
                MsPart(V3(0f, 0f, z), 0.12f, Mathf.Atan2(gtBack.Y, -gtBack.X) + 0.14f * Mathf.Sin(t * 0.8f));
                Rgba bone = new Rgba(0.6f, 0.54f, 0.5f).Mix(gtInk, 0.12f), dim = bone.Mix(GtBlack, 0.3f), hole = GtBlack.Mix(gtInk, 0.1f);
                MsBlob(V3(-3f * s, 0f, 5f * s), Vector3.right, Vector3.up, Vector3.forward, 17f * s, 14f * s, 14f * s, bone);
                MsBox(V3(7f * s, 0f, -5f * s), Vector3.right, Vector3.up, Vector3.forward, V3(6.5f * s, 9f * s, 6f * s), 3f * s, bone);
                for (int k = -1; k <= 1; k += 2)
                {
                    MsBlob(V3(9.5f * s, 5.4f * s * k, 2f * s), Vector3.right, Vector3.up, Vector3.forward, 5.4f * s, 4.1f * s, 4.4f * s, hole, false);
                    MsGlow(12.6f * s, 5.3f * s * k, 1.7f * s, 2.6f * s, 2.7f * s, 2.8f * s, gtInk.Mix(gtHot, 0.25f + 0.6f * fill));
                    MsLimb(V3(6f * s, 9f * s * k, -3f * s), V3(11f * s, 7.2f * s * k, -3.4f * s), 2.4f * s, 1.8f * s, bone);
                    MsLimb(V3(0f, 9f * s * k, -6f * s), V3(3f * s, 8f * s * k, (-12f - jaw) * s), 2.2f * s, 2f * s, dim);
                }
                MsBlob(V3(13.4f * s, 0f, -3.6f * s), Vector3.right, Vector3.up, Vector3.forward, 1.8f * s, 1.7f * s, 2.4f * s, hole, false);
                for (int k = 0; k < 5; k++)
                {
                    float y = (k - 2) * 3f * s;
                    MsBox(V3(13f * s - Mathf.Abs(k - 2) * 0.8f * s, y, -11.6f * s), Vector3.right, Vector3.up, Vector3.forward, V3(1.4f * s, 1.25f * s, 2.2f * s), 0.4f * s, bone.Mix(Rgba.White, 0.3f));
                    MsBox(V3(12f * s - Mathf.Abs(k - 2) * 0.8f * s, y, (-14.6f - jaw) * s), Vector3.right, Vector3.up, Vector3.forward, V3(1.3f * s, 1.2f * s, 1.8f * s), 0.4f * s, bone.Mix(Rgba.White, 0.2f));
                }
                MsBox(V3(6.5f * s, 0f, (-18f - jaw) * s), Vector3.right, Vector3.up, Vector3.forward, V3(6f * s, 7.4f * s, 2.6f * s), 1.8f * s, dim);
                Vector3 eye = MsAt(V3(14f * s, 0f, 1.6f * s));
                MsWhole();
                for (int k = -1; k <= 1; k += 2)
                    GtGlow(eye + GtOff(gtRight, 0f) * (5.2f * s * k), 11f * s, gtHot, (0.55f + 0.45f * fill) * shut);
                GtGlow(V3(0f, 0f, z), 84f, gtInk, (0.1f + 0.16f * fill) * shut);
                BsPillar(0f, 0f, 16f, z - 26f, gtInk, (0.16f + 0.4f * fill) * shut);
                BsEnd();
            }
            GtEmbers(c, 2, 20, R * 1.3f, 120f, live * (0.5f + 0.5f * fill) * shut, 0.42f, t, gtHot);
            GtTake(c, go, R, 3);
        }

        // --- 3. The pit ---------------------------------------------------------------------------------------------------

        void GtPit(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open) * (1f - 0.97f * TEase(Mathf.Clamp01((go - 0.25f) / 0.75f))), M = R * 1.12f * e, pulse = 0.5f + 0.5f * Mathf.Sin(t * 2f), shut = 1f - TEase(go);
            const float deep = 118f;
            float lean = Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y) / Mathf.Max(0.2f, -pvFwd.z);  // a px down is this far down the screen, on the floor
            V2 s = -gtBack * lean;
            GlowDisc(c, R * 2.7f, gtInk, (0.26f + 0.3f * fill) * e);
            for (int k = 0; k < 13; k++)  // cracks running out from it, lit
            {
                float a = k * MathX.Tau / 13f + 0.3f * TH(k * 3.1f), len = R * (0.35f + 0.5f * TH(k * 5.7f)) * e;
                V2 p = c + V2.FromAngle(a) * M * 0.98f;
                for (int j = 0; j < 3; j++)
                {
                    a += 0.7f * (TH(k * 7f + j * 3f) - 0.5f);
                    V2 q = p + V2.FromAngle(a) * len / 3f;
                    Line(p, q, 6.5f - 1.8f * j, GtBlack);
                    Line(p, q, 2.6f - 0.8f * j, gtInk.Mix(gtHot, fill).WithAlpha(0.95f - 0.25f * j));
                    p = q;
                }
            }
            Circle(c, M, gtDeep.Mix(gtInk, 0.12f + 0.16f * fill), 64);
            FanGradient(c + s * 30f * Mathf.Min(1f, e), M * 0.72f, gtHot.WithAlpha(0.55f + 0.35f * fill), gtInk.WithAlpha(0.1f), 40);  // the light at the bottom, cut to its mouth by the wall and the slabs round it
            const int cols = 60, rows = 7;
            for (int j = 0; j < cols; j++)  // the far wall, in courses of stone, down as far as the near rim lets you see
            {
                float a0 = MathX.Tau * j / cols, a1 = MathX.Tau * (j + 1) / cols;
                V2 u = V2.FromAngle(a0), v = V2.FromAngle(a1), back = gtBack;
                float d0 = Mathf.Min(deep, 2f * M * u.Dot(back) / lean), d1 = Mathf.Min(deep, 2f * M * v.Dot(back) / lean);
                if (d0 <= 0f && d1 <= 0f)
                    continue;
                d0 = Mathf.Max(0f, d0); d1 = Mathf.Max(0f, d1);
                for (int i = 0; i < rows; i++)
                {
                    float z0 = deep * i / rows, z1 = deep * (i + 1) / rows, out0 = 1f - 0.05f * i;
                    if (z0 >= Mathf.Max(d0, d1))
                        break;
                    float face = 0.55f + 0.45f * ((u + v) * 0.5f).Dot(new V2(gtRight.X * -0.5f + back.X * 0.86f, gtRight.Y * -0.5f + back.Y * 0.86f)), rnd = TH((j / 4 + (i & 1) * 0.5f) * 3.3f + i * 11f);
                    Rgba rock = GtStone.Mix(GtBlack, 0.35f + 0.2f * rnd), top = EfShade(rock, face).Mix(gtInk, 0.08f + 0.1f * i), low = EfShade(rock, face * 0.9f).Mix(gtInk.Mix(gtHot, 0.3f), Mathf.Min(0.9f, 0.1f + 0.13f * (i + 1) * (0.8f + 0.4f * fill)));
                    float a0z = Mathf.Min(z0, d0), a1z = Mathf.Min(z1 - 1.2f, d0), b0z = Mathf.Min(z0, d1), b1z = Mathf.Min(z1 - 1.2f, d1);
                    VTri(c + u * M * out0 + s * a0z, top, c + v * M * out0 + s * b0z, top, c + v * M * out0 + s * b1z, low);
                    VTri(c + u * M * out0 + s * a0z, top, c + v * M * out0 + s * b1z, low, c + u * M * out0 + s * a1z, low);
                }
            }
            float rise = TEase(fill), down = Mathf.Lerp(56f, 16f, rise), near = Mathf.Lerp(0.66f, 1f, rise);  // the boss: small and dark down there, up to the film as they fill it
            if (open > 0.6f)
                GtBoss(gateBoss, c + s * down + gtRight * Mathf.Sin(t * 1.1f) * 3f, GtSize(gateBoss, 100f * near, 44f * near), 0f, Mathf.Clamp01((open - 0.6f) * 4f) * shut, gtInk.Mix(GtBlack, 0.78f), Mathf.Lerp(0.88f, 0.3f, fill * fill), 0f, gtHot, t, R * 1.6f);
            GtGroup(c + gtBack * R * 1.55f);  // the film over it, that the team stands on: hexes of light
            float hex = 17f, on = Mathf.Clamp01((open - 0.5f) * 2f) * shut;
            for (int y = -7; y <= 7; y++)
                for (int x = -7; x <= 7; x++)
                {
                    V2 h = new V2((x + (y & 1) * 0.5f) * hex * 1.732f, y * hex * 1.5f);
                    if (h.Length > M - hex * 0.5f)
                        continue;
                    float wave = Mathf.Max(0f, Mathf.Sin(h.Length * 0.09f - t * 3.2f)), al = (0.2f + 0.45f * wave * wave + 0.12f * fill) * on;
                    foreach (var p in game.Players.Values)
                        al += 0.55f * on * Mathf.Clamp01(1f - (p.Disp - c - h).Length / 34f);
                    Arc(c + h, hex * 0.93f, 1.3f, gtHot.WithAlpha(Mathf.Min(0.9f, al)), 6, MathX.Pi / 6f);
                }
            Arc(c, M, 5f, gtHot.Mix(Rgba.White, 0.2f).WithAlpha(0.85f * on), 72);
            Arc(c, M - 5f, 8f, gtInk.WithAlpha(0.3f * on), 72);
            if (fill > 0f)
                Arc(c, M + 7f, 5f, Rgba.White.WithAlpha(0.9f * on), 64, gtBack.Angle, MathX.Tau * fill);
            PvFloor();
            for (int k = 0; k < 16; k++)  // broken slabs heaved up round its rim
            {
                float a = (k + 0.35f * TH(k * 4.1f)) * MathX.Tau / 16f, up = TEase(Mathf.Clamp01(open * 1.6f - 0.6f * TH(k * 1.9f)));
                V2 d = V2.FromAngle(a), q = c + d * (M + 10f + 7f * TH(k * 2.9f));
                if (up < 0.05f || !BsBegin(q, 4 + k, gtInk))
                    continue;
                bool front = d.Dot(gtBack) < -0.3f;
                float tip = (0.35f + 0.4f * TH(k * 6.3f)) * up, w = 11f + 7f * TH(k * 8.7f), lift = (front ? 1f : 3f + 5f * TH(k * 3.9f)) * up + 2.2f * fill * Mathf.Sin(t * 7f + k * 2f) + go * 90f * TH(k * 5.5f);
                Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f), z = V3(0f, 0f, 1f), ax = o * Mathf.Cos(tip) - z * Mathf.Sin(tip), az = z * Mathf.Cos(tip) + o * Mathf.Sin(tip);
                mAlpha = up * shut;
                MsBox(z * (lift + 6f), ax, sd, az, V3(9f + 5f * TH(k * 5.3f), w, 3.6f), 1.5f, GtStone.Mix(GtBlack, 0.1f + 0.22f * TH(k * 7.7f)));
                if (k % 3 == 0)
                    BsRock(o * 20f + sd * 8f + z * 3f, 4.5f, k * 1.3f, GtStone.Mix(GtBlack, 0.3f));
                BsEnd();
            }
            GtEmbers(c, 2, 26, R * 0.95f, 130f, on * (0.6f + 0.4f * fill), 0.5f + 0.3f * fill, t, gtHot);
            if (BsBegin(c + gtBack * R, 0, gtHot))
            {
                GtGlow(GtOff(-gtBack * R, 24f), 130f, gtInk, (0.2f + 0.05f * pulse + 0.25f * fill) * on);
                BsEnd();
            }
            GtTake(c, go, R, 3);
        }

        // --- 4. Each boss's own -------------------------------------------------------------------------------------------

        /// The Warden's: a cell. Its bars come up round the team as they fill it, under two searchlights.
        void GtCell(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), shut = 1f - TEase(go), up = (0.16f + 0.84f * TEase(fill)) * e;
            GlowDisc(c, R * 2.6f, gtInk, (0.16f + 0.2f * fill) * e);
            Circle(c, R * 1.26f * e, GtSteel.Mix(GtBlack, 0.55f), 64);
            for (int k = 0; k < 36; k++)  // a hazard band round it, lit as they fill it
            {
                float a = gtBack.Angle + k * MathX.Tau / 36f; bool on = Mathf.Abs(((k + 0.5f) / 36f + 0.5f) % 1f - 0.5f) * 2f < fill || go > 0f;
                V2 u0 = V2.FromAngle(a), u1 = V2.FromAngle(a + MathX.Tau / 72f), v0 = V2.FromAngle(a + 0.07f), v1 = V2.FromAngle(a + 0.07f + MathX.Tau / 72f);
                Rgba col = on ? gtHot : gtInk.Mix(GtBlack, 0.45f);
                VTri(c + u0 * R * 1.1f * e, col, c + u1 * R * 1.1f * e, col, c + v1 * R * 1.23f * e, col);
                VTri(c + u0 * R * 1.1f * e, col, c + v1 * R * 1.23f * e, col, c + v0 * R * 1.23f * e, col);
            }
            Circle(c, R * 1.0f * e, GtSteel.Mix(GtBlack, 0.72f), 56);
            for (int k = -5; k <= 5; k++)  // a grate over the dark
            {
                float w = Mathf.Sqrt(Mathf.Max(0f, 1f - k * k / 33f)) * R * 0.93f * e;
                V2 o = c + gtRight * (k * R * 0.165f * e), q = c + gtBack * (k * R * 0.165f * e);
                Line(o - gtBack * w, o + gtBack * w, 3f, GtSteelLite.Mix(GtBlack, 0.5f));
                Line(q - gtRight * w, q + gtRight * w, 3f, GtSteelLite.Mix(GtBlack, 0.58f));
            }
            Circle(c, R * 0.36f * e, GtSteel.Mix(GtBlack, 0.5f), 32); Arc(c, R * 0.36f * e, 2.4f, gtInk, 36);
            V2 b0 = c - gtBack * 4f;  // a keyhole
            Circle(b0 + gtBack * 9f, 8f * e, gtHot, 20);
            VTri(b0 + gtBack * 8f, gtHot, b0 - gtBack * 15f - gtRight * 8f, gtHot, b0 - gtBack * 15f + gtRight * 8f, gtHot);
            for (int k = 0; k < 2; k++)  // the searchlights
            {
                V2 from = c + gtBack * R * 2.7f + gtRight * ((k * 2 - 1) * R * 2.9f), at = c + new V2(Mathf.Cos(t * 0.9f + k * 2.6f), Mathf.Sin(t * 1.3f + k)) * R * 1.15f * (1f - fill);
                V2 d = at - from; float a = d.Angle, len = d.Length;
                GtWedge(from, len * 0.25f, len, a - 0.13f, 0.26f, gtHot.WithAlpha(0f), gtHot.WithAlpha(0.13f * e * shut), 8);
                FanGradient(at, 44f, Rgba.White.Mix(gtHot, 0.4f).WithAlpha(0.4f * e * shut), gtHot.WithAlpha(0f), 28);
            }
            const int n = 22;
            for (int g = 0; g < 11; g++)  // the bars, two to a piece so the near ones stand before the team and the far ones behind
            {
                float am = gtBack.Angle + (g * 2 + 0.5f) * MathX.Tau / n;
                V2 q = c + V2.FromAngle(am) * R * 1.05f;
                if (up * shut < 0.02f || !BsBegin(q, 4 + g, gtInk))
                    continue;
                float h = 92f * up;
                mAlpha = shut;
                for (int k = 0; k < 2; k++)
                {
                    V2 p = c + V2.FromAngle(gtBack.Angle + (g * 2 + k) * MathX.Tau / n) * R * 1.05f - q;
                    MsLimb(GtOff(p, 0f), GtOff(p, h), 2.5f, 2.5f, GtSteelLite, 8);
                    MsO(p.X, 0f, 0f, 0f); msLn = 0;
                    MsBox(GtOff(p, 2.5f), Vector3.right, Vector3.up, Vector3.forward, V3(4.6f, 4.6f, 2.5f), 1f, GtSteel);
                    if (go <= 0f)
                        GtGlow(GtOff(p, h), 7f, gtHot, 0.5f * fill);
                }
                V2 a0 = c + V2.FromAngle(am - MathX.Tau / n) * R * 1.05f - q, a1 = c + V2.FromAngle(am + MathX.Tau / n) * R * 1.05f - q;
                MsLimb(GtOff(a0, h), GtOff(V2.Zero, h), 3.6f, 3.6f, GtSteel, 8); MsLimb(GtOff(V2.Zero, h), GtOff(a1, h), 3.6f, 3.6f, GtSteel, 8);
                MsLimb(GtOff(a0, h * 0.52f), GtOff(a1, h * 0.52f), 2.4f, 2.4f, GtSteel, 8);
                BsEnd();
            }
            V2 lk = c - gtBack * R * 1.12f;  // the padlock on its near side, its shackle dropping shut
            if (e > 0.5f && BsBegin(lk, 20, gtHot))
            {
                float z = 14f + 26f * up, gap = 10f * (1f - Mathf.Clamp01((fill - 0.85f) / 0.12f));
                Vector3 f = GtOff(-gtBack, 0f), r = GtOff(gtRight, 0f), zz = V3(0f, 0f, 1f);
                mAlpha = shut;
                for (int k = 0; k < 8; k++)
                {
                    float a = MathX.Pi * k / 8f, b = MathX.Pi * (k + 1) / 8f;
                    MsLimb(zz * (z + 12f + gap + 8f * Mathf.Sin(a)) + r * (8.5f * Mathf.Cos(a)), zz * (z + 12f + gap + 8f * Mathf.Sin(b)) + r * (8.5f * Mathf.Cos(b)), 2.3f, 2.3f, GtSteelLite.Mix(Rgba.White, 0.2f), 7);
                }
                MsLimb(zz * (z + 12f + gap) - r * 8.5f, zz * (z + 6f + gap * 0.4f) - r * 8.5f, 2.3f, 2.3f, GtSteelLite.Mix(Rgba.White, 0.2f), 7);
                MsLimb(zz * (z + 12f + gap) + r * 8.5f, zz * (z + 6f) + r * 8.5f, 2.3f, 2.3f, GtSteelLite.Mix(Rgba.White, 0.2f), 7);
                MsBox(zz * z, r, f, zz, V3(14f, 5.5f, 11.5f), 2.6f, gtInk.Mix(GtSteel, 0.25f));
                msPlain = true;
                MsBox(zz * (z + 1.5f) + f * 5.9f, r, f, zz, V3(2.4f, 0.5f, 2.4f), 0f, GtBlack); MsBox(zz * (z - 3f) + f * 5.9f, r, f, zz, V3(1.1f, 0.5f, 3.6f), 0f, GtBlack);
                msPlain = false;
                GtGlow(zz * z, 30f, gtInk, (0.25f + 0.5f * fill) * shut);
                BsEnd();
            }
            GtTake(c, go, R, 3);
        }

        /// The Devourer's: its maw. Rows of teeth lean out as it waits and close over the team as they fill it.
        void GtMaw(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), beat = 0.5f + 0.5f * Mathf.Sin(t * 3f), bite = Mathf.Clamp01(fill * 0.8f + go * 3f), gone = 1f - Mathf.Clamp01((go - 0.45f) / 0.5f);
            Rgba flesh = new Rgba(0.62f, 0.16f, 0.2f), gum = new Rgba(0.8f, 0.3f, 0.34f), dark = new Rgba(0.09f, 0.01f, 0.025f), tooth = new Rgba(0.93f, 0.88f, 0.76f);
            GlowDisc(c, R * 2.5f, gtInk, (0.2f + 0.2f * fill) * e * gone);
            Circle(c, R * 1.3f * e, dark.Mix(flesh, 0.35f).WithAlpha(gone), 64);
            for (int k = 0; k < 5; k++)  // its throat, ring under ring, swallowing
            {
                float q = (k + (t * (0.35f + 0.6f * fill)) % 1f) / 5f, r = R * 1.08f * (1f - q) * e;
                Circle(c - gtBack * 10f * q, r, flesh.Mix(dark, 0.25f + 0.75f * q).WithAlpha(gone), 48);
                Arc(c - gtBack * 10f * q, r, 2.6f, gum.Mix(dark, q).WithAlpha(0.8f * gone), 48);
            }
            Circle(c - gtBack * 10f, R * 0.24f * e, GtBlack.WithAlpha(gone), 32);
            for (int k = 0; k < 18; k++)  // folds running down it
            {
                V2 d = V2.FromAngle(k * MathX.Tau / 18f + 0.05f * Mathf.Sin(t * 2f + k));
                Line(c + d * R * 1.02f * e, c + d * R * (0.4f + 0.1f * TH(k * 3f)) * e - gtBack * 6f, 2f, dark.WithAlpha(0.55f * gone));
            }
            if (fill > 0f && go <= 0f)
                Arc(c, R * 1.0f, 4f, gtHot.WithAlpha(0.9f), 64, gtBack.Angle, MathX.Tau * fill);
            const int n = 20;
            for (int g = 0; g < n; g++)  // its lip, a tooth and a small one behind it to a piece
            {
                float a = gtBack.Angle + g * MathX.Tau / n;
                V2 d = V2.FromAngle(a), q = c + d * R * 1.2f * e;
                if (e < 0.05f || gone < 0.03f || !BsBegin(q, 4 + g, gtInk.Mix(gum, 0.5f)))
                    continue;
                Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f), z = V3(0f, 0f, 1f);
                float w = R * 1.2f * MathX.Pi / n * 1.15f, swell = 1f + 0.08f * Mathf.Sin(t * 3f + g * 0.6f), front = Mathf.Clamp01(-d.Dot(gtBack));
                mAlpha = gone;
                MsLimb(sd * -w + z * 3f, sd * w + z * 3f, 9.5f * swell, 9.5f * swell, flesh.Mix(gum, 0.25f * beat), 9);
                MsLimb(sd * -w * 0.9f - o * 8f + z * 7f, sd * w * 0.9f - o * 8f + z * 7f, 5f, 5f, gum, 8);
                float tilt = Mathf.Lerp(-0.62f, 1.02f, bite * bite * (3f - 2f * bite)) + 0.05f * Mathf.Sin(t * 2.3f + g * 1.7f), len = (g % 2 == 0 ? 62f : 46f) * (1f - 0.22f * front) * e;
                Vector3 up = (z * Mathf.Cos(tilt) - o * Mathf.Sin(tilt)).normalized, curl = (z * Mathf.Cos(tilt + 0.55f) - o * Mathf.Sin(tilt + 0.55f)).normalized, root = z * 7f - o * 3f, knee = root + up * len * 0.52f;
                MsLimb(root, knee, g % 2 == 0 ? 6.6f : 5.2f, g % 2 == 0 ? 4.6f : 3.6f, tooth.Mix(gum, 0.12f), 8);
                MsSpike(knee - up * 1.5f, knee + curl * len * 0.52f, g % 2 == 0 ? 4.7f : 3.7f, tooth.Mix(Rgba.White, 0.25f), 8);
                BsEnd();
            }
            GtEmbers(c, 2, 14, R * 0.8f, 70f, e * 0.6f * gone, 0.5f, t, gtInk);
            GtTake(c, Mathf.Clamp01((go - 0.3f) / 0.7f), R, 3);
        }

        /// The Singularity's: a black star hung over the floor, everything loose winding up into it.
        void GtHole(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), shut = 1f - TEase(go);
            GlowDisc(c, R * 2.8f, gtInk, (0.24f + 0.25f * fill) * e);
            FanGradient(c, R * 1.35f * e, GtBlack, GtBlack.WithAlpha(0f), 48);
            for (int k = 0; k < 6; k++)  // the floor's light drawn round and in
            {
                float a0 = k * MathX.Tau / 6f - t * (0.35f + 0.9f * fill);
                V2 was = default(V2);
                for (int i = 0; i <= 26; i++)
                {
                    float q = i / 26f, r = R * 1.45f * (1f - q * 0.86f) * e, a = a0 - 2.9f * q;
                    V2 p = c + V2.FromAngle(a) * r;
                    if (i > 0)
                    {
                        Line(was, p, 9f * (1f - q) * q * 4f + 1f, gtInk.WithAlpha(0.2f));
                        Line(was, p, 2.6f * (1f - 0.6f * q), gtInk.Mix(gtHot, q).WithAlpha(Mathf.Min(1f, q * 4f) * 0.95f));
                    }
                    was = p;
                }
            }
            GtGauge(c, R * 1.04f, R * 1.12f, 48, open, fill, go);
            Circle(c, R * 0.24f * e, GtBlack, 32); Arc(c, R * 0.24f * e, 2f, gtHot, 36);
            float ball = (15f + 11f * fill) * e * (go > 0f ? 1f + 5f * TEase(go) : 1f), z = Mathf.Lerp(98f, 86f, fill) + 3f * Mathf.Sin(t * 1.4f);
            if (go > 0f) ball *= 1f - Mathf.Clamp01((go - 0.4f) / 0.45f);
            if (ball > 0.5f && BsBegin(c + gtBack * 40f, 1, gtHot))  // its halo, behind it: the star itself stays black
            {
                GtGlow(GtOff(-gtBack * 40f, z), ball * 5.6f, gtInk, (0.75f + 0.25f * fill) * e * shut);
                BsEnd();
            }
            if (ball > 0.5f && BsBegin(c, 0, gtHot))
            {
                Vector3 ax = (V3(0f, 0f, 1f) + GtOff(gtRight, 0f) * 0.34f + GtOff(gtBack, 0f) * 0.25f).normalized, u = Vector3.Cross(ax, V3(0.2f, 0.9f, 0.1f)).normalized, v = Vector3.Cross(ax, u), m = V3(0f, 0f, z);
                MsGlow(0f, 0f, z, ball, ball, ball, GtBlack);
                for (int k = 0; k < 5; k++)  // its disc: bands of light, faster toward the middle
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * MathX.Tau / 12f + t * (3.4f - 0.45f * k), r = ball * (1.32f + 0.3f * k), glow = 0.45f + 0.55f * TH(i * 3.1f + k * 7.7f);
                        MsBand(m, u, v, r, r + ball * 0.31f, gtInk.Mix(gtHot.Mix(Rgba.White, 0.6f), glow * (1f - 0.17f * k)).WithAlpha((0.95f - 0.15f * k) * glow * Mathf.Max(0.2f, shut)), a, MathX.Tau / 12f * 1.01f);
                    }
                for (int i = 0; i < 26; i++)  // rubble and light winding up into it
                {
                    float k = (t * (0.22f + 0.25f * fill) * (0.7f + 0.6f * TH(i * 2.1f)) + TH(i * 1.3f)) % 1f, q = k * k, a = MathX.Tau * TH(i * 4.7f) - 5f * q, d = R * (0.75f + 0.6f * TH(i * 6.1f)) * (1f - q) + ball * 0.8f * q;
                    Vector3 p = V3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 3f + (z - 3f) * q);
                    float al = Mathf.Min(1f, k * 5f) * e * shut;
                    if (i % 2 == 0)
                        BsRock(p, (4.6f + 3f * TH(i * 3.9f)) * (1f - 0.7f * q), t * 2f + i, GtStone.Mix(gtInk, 0.15f + 0.5f * q).WithAlpha(al));
                    else
                        BsStreak(p, p + V3(Mathf.Sin(a) * 9f, -Mathf.Cos(a) * 9f, -5f), 1.7f, gtHot.WithAlpha(al));
                }
                BsPillar(0f, 0f, 9f + 8f * fill, z - ball, gtInk, (0.2f + 0.4f * fill) * e * shut);
                BsEnd();
                MsRim(m, ball, c);
            }
            GtTake(c, Mathf.Clamp01((go - 0.35f) / 0.65f), R, 3);
        }

        /// The thin ring of light round the black star, facing you.
        void MsRim(Vector3 m, float ball, V2 c)
        {
            PvStandSprite(c, 0f, m.z);
            pvReach2 = 40000f;
            Arc(c, ball * 1.07f, 2.4f, gtHot.Mix(Rgba.White, 0.7f), 40);
            Arc(c, ball * 1.16f, 5f, gtInk.WithAlpha(0.45f), 40);
            PvFloor();
        }

        /// The Hive Queen's: a comb. Its cells fill with honey and wax walls grow up round the team, bees over it.
        void GtComb(V2 c, float open, float fill, float go, float t)
        {
            float R = Game.GateR, e = TEase(open), shut = 1f - TEase(go);
            Rgba wax = new Rgba(0.86f, 0.55f, 0.16f), waxDark = new Rgba(0.3f, 0.16f, 0.05f), honey = new Rgba(1f, 0.68f, 0.12f), pale = new Rgba(1f, 0.86f, 0.5f);
            GlowDisc(c, R * 2.6f, gtInk, (0.22f + 0.28f * fill) * e);
            const float hex = 17f;
            for (int y = -5; y <= 5; y++)  // the floor's cells: dark, then honey from the rim in
                for (int x = -5; x <= 5; x++)
                {
                    V2 h = gtRight * ((x + (y & 1) * 0.5f) * hex * 1.732f) + gtBack * (y * hex * 1.5f);
                    float d = h.Length / (R * 1.16f), seed = TH(x * 3.3f + y * 17.1f);
                    if (d > 1f || d > e * 1.1f)
                        continue;
                    float full = Mathf.Clamp01((fill * 1.25f + (seed > 0.72f ? 0.35f : 0f) - (1f - d) * 0.9f) * 4f), rot = gtRight.Angle + MathX.Pi / 6f;
                    Polygon(c + h, hex * 1.0f, 6, rot, wax.Mix(waxDark, 0.35f));
                    Polygon(c + h, hex * 0.84f, 6, rot, waxDark.Mix(GtBlack, 0.55f));
                    if (full > 0f)
                    {
                        Polygon(c + h, hex * 0.84f * (0.4f + 0.6f * full), 6, rot, honey.Mix(waxDark, 0.25f - 0.15f * Mathf.Sin(t * 2f + seed * 9f)));
                        Circle(c + h + gtBack * 4f - gtRight * 4f, 3.4f * full, pale.WithAlpha(0.85f), 10);
                    }
                }
            Arc(c, R * 1.0f * e, 2.4f, pale.WithAlpha(0.35f), 64);
            if (fill > 0f)
                Arc(c, R * 1.0f, 4.5f, pale, 64, gtBack.Angle, MathX.Tau * fill);
            const int n = 18;
            for (int g = 0; g < n; g++)  // the walls: hexagonal cells of wax, higher the fuller it is
            {
                float a = gtBack.Angle + g * MathX.Tau / n;
                V2 d = V2.FromAngle(a), q = c + d * R * (1.29f + 0.05f * (g & 1));
                float back = d.Dot(gtBack), grow = TEase(Mathf.Clamp01(open * 1.5f - 0.5f * TH(g * 2.9f))), h = (10f + 16f * TH(g * 3.7f) + (back > -0.25f ? 58f : 16f) * TEase(fill) * (0.6f + 0.5f * TH(g * 5.9f))) * grow * (1f - 0.9f * go);
                if (h < 0.6f || !BsBegin(q, 4 + g, honey))
                    continue;
                mAlpha = shut;
                float w = 14.6f, turn = a + MathX.Pi / 6f;
                MsO(0f, 0f, w * 1.08f, w * 1.08f); MsO(0f, h * 0.3f, w, w); MsO(0f, h, w, w); MsO(0f, h + 1.6f, w * 0.86f, w * 0.86f);
                MsLathe(wax.Mix(waxDark, 0.12f + 0.3f * TH(g * 7.3f)), 6, 6, 0f, turn);
                bool full = TH(g * 4.3f) < 0.35f + fill;
                MsO(0f, h + 1.2f, w * 0.74f, w * 0.74f); MsO(0f, h + 2.4f, w * 0.7f, w * 0.7f);
                MsLathe(full ? honey : waxDark, 6, 6, 0f, turn, 0f, !full);
                if (full)
                {
                    float drip = (0.25f + 0.5f * TH(g * 9.1f)) * h; Vector3 f = GtOff(-gtBack, 0f) * w * 0.93f + GtOff(gtRight, 0f) * (8f * (TH(g * 1.1f) - 0.5f));  // honey running over
                    MsLimb(f + V3(0f, 0f, h), f + V3(0f, 0f, h - drip), 2.3f, 3f, honey, 7);
                    GtGlow(V3(0f, 0f, h + 3f), 19f, honey, 0.22f * shut);
                }
                BsEnd();
            }
            if (e > 0.6f && BsBegin(c, 0, honey))
            {
                BsSwarm(t, 10 + (int)(12f * fill), R * 1.1f, 105f, 1.5f + 1.6f * fill, 3.1f, new Rgba(1f, 0.8f, 0.25f), shut, 5, false);
                GtGlow(V3(0f, 0f, 40f), 120f, honey, (0.12f + 0.2f * fill) * shut);
                BsEnd();
            }
            GtTake(c, go, R, 3);
        }
    }
}
