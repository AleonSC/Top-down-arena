using UnityEngine;

namespace Arena
{
    /// The 3D view's two shafts in the floor, on the boss gate's steel and lights (GateHolo.cs, BossShowFx.cs):
    ///   the Breach Hatch   a squad's spawn portal (SpawnPortalLook.cs): eight steel petals over a lit shaft. Lamps light round them and they rattle as it loads,
    ///                      then they fold out, the front one a ramp the squad comes out over; empty, they fold shut and sink. Shot closed, they blow off.
    ///   the Data Well      a Data Gate (ChallengeLook.cs): a glass floor over a deep shaft with rows of data running round its wall, in a collar of steel blocks
    ///                      whose lamps are the countdown. Locked: grey blades shut over it, a padlock on top. Reduced effects: nothing runs or flies.
    /// Top-down keeps its flat drawings of both. Preview: Tools/Preview/portalclip.py (Docs/PreviewTools.md).
    public partial class ArenaApp
    {
        const int HatchSlots = 200, SealSlots = 2700, WellSlot = 3000;  // (the kit's ids for their things: BsBegin's slots, past the boss gate's)
        static readonly Rgba WellInk = new Rgba(0.012f, 0.02f, 0.05f);
        static readonly Vector3 FsUp = new Vector3(0f, 0f, 1f);
        readonly Rgba[] fsCells = new Rgba[72 * 13];  // FsShaft's wall this time: a row of columns after another

        /// This frame's colours and directions for one of them.
        void FsAim(Rgba col)
        {
            gtInk = col; gtHot = col.Mix(Rgba.White, 0.5f);
            gtBack = new V2(pvFwd.x, pvFwd.y).Normalized(); gtRight = new V2(pvRight.x, pvRight.y).Normalized();
        }

        Rgba FsLamp(float k) => gtHot.Mix(Rgba.White, 0.35f * k);

        /// How far down the screen a point 1 down a shaft is seen from where it is on the floor.
        float FsLean => Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y) / Mathf.Max(0.2f, -pvFwd.z);

        /// The inside of a round shaft, painted on the floor as you see it from here: `cols` x `rows` cells of its wall in fsCells' colours, `gap` of each left dark.
        void FsShaft(V2 c, float M, float deep, int cols, int rows, Rgba bottom, float gap)
        {
            float lean = FsLean;
            V2 s = -gtBack * lean;
            Circle(c, M, bottom, 64);
            for (int j = 0; j < cols; j++)
            {
                V2 u = V2.FromAngle(MathX.Tau * j / cols), v = V2.FromAngle(MathX.Tau * (j + 1 - gap) / cols);
                float d0 = Mathf.Min(deep, 2f * M * u.Dot(gtBack) / lean), d1 = Mathf.Min(deep, 2f * M * v.Dot(gtBack) / lean);
                if (d0 <= 0f && d1 <= 0f)
                    continue;  // (the near wall: out of sight under the floor)
                d0 = Mathf.Max(0f, d0); d1 = Mathf.Max(0f, d1);
                for (int i = 0; i < rows; i++)
                {
                    float z0 = deep * i / rows, z1 = deep * (i + 1f - gap * 1.6f) / rows;
                    if (z0 >= Mathf.Max(d0, d1))
                        break;
                    Rgba k = fsCells[i * cols + j];
                    V2 a = c + u * M + s * Mathf.Min(z0, d0), b = c + v * M + s * Mathf.Min(z0, d1), e = c + v * M + s * Mathf.Min(z1, d1), f = c + u * M + s * Mathf.Min(z1, d0);
                    VTri(a, k, b, k, e, k); VTri(a, k, e, k, f, k);
                }
            }
        }

        /// A soft upright glow over a round mouth, strongest at its foot.
        void FsColumn(V2 c, float r0, float r1, float high, Rgba col, float a, float t)
        {
            if (a <= 0.02f)
                return;
            SwitchToGlow(true);
            GtGroup(c);
            const int n = 32;
            for (int i = 0; i < n; i++)
            {
                V2 u = V2.FromAngle(i * MathX.Tau / n), v = V2.FromAngle((i + 1) * MathX.Tau / n);
                Rgba foot = col.WithAlpha(a * (0.7f + 0.3f * Mathf.Sin(i * 2.4f + t * 3f))), none = col.WithAlpha(0f);
                GtQuad(GtV(c + u * r0, 0f), foot, GtV(c + v * r0, 0f), foot, GtV(c + v * r1, high), none, GtV(c + u * r1, high), none);
            }
            SwitchToGlow(false);
            PvFloor();
        }

        // --- The Breach Hatch ---------------------------------------------------------------------------------------------

        /// A squad's portal at c, letting them out along `fwd`. `open`: how far it has loaded, `shut`: how far it has closed since (0 to 1); `surge`: it hurries.
        void DrawBreachHatch(V2 c, V2 fwd, int id, float R, float open, float shut, bool flash, bool surge, float t)
        {
            if (PvOffScreen(c.X - 170f, c.Y - 170f, 0f, c.X + 170f, c.Y + 170f, 180f))
                return;
            FsAim(flash ? Rgba.White : Game.SquadWarnColor);
            int slot = HatchSlots + (id % 60) * 40;
            float still = fxReduced ? 0f : surge ? t * 1.7f : t;
            float come = TEase(open * 4f), crack = Mathf.Clamp01(open / 0.8f), burst = TEase((open - 0.8f) / 0.2f) * (1f - TEase(shut * 1.7f)), keep = 1f - Mathf.Clamp01(shut * 2.4f - 1.4f);
            float M = R * 1.08f, a0 = fwd.Angle, pulse = 0.5f + 0.5f * Mathf.Sin(still * 6f);
            PvFloor();
            GlowDisc(c, R * 2.7f, gtInk, (0.12f + 0.12f * crack + 0.24f * burst) * keep);
            Polygon(c, R * 1.62f * come * keep, 8, a0 + MathX.Pi / 8f, GtSteel.Mix(GtBlack, 0.55f));
            Rgba hazard = gtInk.Mix(GtBlack, 0.15f);
            for (int k = 0; k < 32; k++)
                GtWedge(c, R * 1.36f * come * keep, R * 1.46f * come * keep, a0 + k * MathX.Tau / 32f, MathX.Tau / 64f, hazard, hazard, 2);
            if (keep > 0.3f && (burst > 0f || crack < 1f))
                DrawHatchShaft(c, M * come, still);
            DrawHatchWay(c, fwd, R * 2.35f, 0.9f * keep * come, still);
            for (int k = 0; k < 2 && burst > 0.05f; k++)
                FsColumn(c, M * (0.94f - 0.3f * k), M * (1.15f - 0.3f * k), 96f + 40f * k, gtHot, (0.2f - 0.06f * k) * burst, still + k);
            const int n = 8;
            if (come > 0.9f && keep > 0.05f)
                for (int i = 0; i < n; i++)
                {
                    float rattle = fxReduced ? 0f : 0.05f * Mathf.Sin(t * 31f + i * 2f);
                    float turn = (0.14f + rattle) * crack * crack * (1f - burst) + (i == 0 ? 3.02f : 2.3f) * burst;  // (0 shut, pi laid out flat: the front one, the ramp)
                    V2 d = V2.FromAngle(a0 + i * MathX.Tau / n);
                    if (!BsBegin(c + d * M, slot + 1 + i, gtInk))
                        continue;
                    mAlpha = keep;
                    Rgba lamp = crack > (i + 0.5f) / n || burst > 0f ? FsLamp(pulse) : gtInk.Mix(GtBlack, 0.7f);
                    Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f);
                    float half = M * Mathf.Tan(MathX.Pi / n) * 0.95f;
                    HatchPetal(FsUp * 5f, -o * Mathf.Cos(turn) + FsUp * Mathf.Sin(turn), sd, o * Mathf.Sin(turn) + FsUp * Mathf.Cos(turn), M, half, i, lamp, burst > 0.2f);
                    MsBox(FsUp * 4.5f + o * 5f, o, sd, FsUp, V3(7.5f, half * 0.72f, 4.5f), 1.8f, GtSteelLite);  // its hinge
                    msPlain = true; MsBox(FsUp * 9.2f + o * 5f, o, sd, FsUp, V3(2f, half * 0.45f, 0.4f), 0f, lamp); msPlain = false;
                    BsEnd();
                }
            if (crack > 0.3f && burst < 0.5f && shut <= 0f && BsBegin(c, slot, gtHot))  // light leaking through the seams
            {
                for (int i = 0; i < n; i++)
                    BsStreak(FsUp * 8f, GtOff(V2.FromAngle(a0 + (i + 0.5f) * MathX.Tau / n) * M * 0.98f, 7f), 1.4f + 2.2f * crack, gtHot.WithAlpha(crack * (1f - burst)));
                BsGlow(FsUp * 10f, R * 1.5f, gtHot, 0.5f * crack * (1f - burst));
                BsEnd();
            }
            if (!fxReduced)
                DrawHatchEmbers(c, slot + 12, M * 0.8f, burst * 0.9f, still);
            PvFloor();
        }

        /// One petal, from its foot at `z` along `along`, `nrm` its top's way; `under`: the light strip on its inside.
        void HatchPetal(Vector3 z, Vector3 along, Vector3 sd, Vector3 nrm, float M, float half, int i, Rgba lamp, bool under)
        {
            Rgba top = GtSteelLite.Mix(GtBlack, 0.12f + 0.1f * (i & 1));
            for (int s = 0; s < 2; s++)
            {
                Vector3 lift = z + nrm * (s == 0 ? 1.8f : -1.8f), mid = lift + along * M * 0.55f, tip = lift + along * M * 0.95f;
                MsE(lift - sd * half, lift + sd * half); MsE(mid - sd * half * 0.47f, mid + sd * half * 0.47f); MsE(tip - sd * 1.2f, tip + sd * 1.2f);
                MsSheet(s == 0 ? top : GtSteel.Mix(gtInk, 0.35f), s == 0 ? 0.6f : 0f);
            }
            for (int w = -1; w <= 1; w += 2)
                MsLimb(z + sd * (half * w), z + along * M * 0.95f, 2.4f, 1.6f, GtSteel, 6);
            MsBox(z + along * M * 0.36f + nrm * 2.4f, along, sd, nrm, V3(M * 0.27f, 2.6f, 1.2f), 0.6f, GtSteel);
            msPlain = true;
            MsBox(z + along * M * 0.3f + nrm * 3.9f, along, sd, nrm, V3(M * 0.17f, 1.3f, 0.4f), 0f, lamp);
            if (under)
                MsBox(z + along * M * 0.35f - nrm * 2.3f, along, sd, nrm, V3(M * 0.24f, 1.5f, 0.3f), 0f, FsLamp(1f));
            msPlain = false;
        }

        // --- Out of the hatch ---------------------------------------------------------------------------------------------

        /// One of a squad on its way out: where the hatch is and since when (a guest isn't sent its spawn timer). Seen: any other enemy spawning in.
        struct HatchOut { public V2 From; public float Since; public bool Out; }
        readonly System.Collections.Generic.Dictionary<int, HatchOut> hatchOuts = new System.Collections.Generic.Dictionary<int, HatchOut>();
        Enemy hopOn;          // the one being drawn now, if it's on its way out; how high, and how much of it is there yet
        float hopUp, hopIn;
        const float HopHigh = 58f;

        /// Before enemy `e` is drawn: on its way out of a hatch, up out of the shaft, over the petals and gently down to where it stands, it's drawn there. HopEnd puts it back.
        V2 HopBegin(Enemy e, float t)
        {
            V2 stands = e.Disp;
            hopOn = null;
            bool known = hatchOuts.Count > 0 && hatchOuts.TryGetValue(e.Id, out _);
            if (!game.IsSpawning(e))
            {
                if (known)
                {
                    if (hatchOuts[e.Id].Out)
                        HopLand(e);
                    hatchOuts.Remove(e.Id);
                }
                return stands;
            }
            if (e.Type == EnemyType.SpawnPortal || e.Def.IsBoss)
                return stands;
            if (!known)
            {
                if (hatchOuts.Count > 256)
                    hatchOuts.Clear();
                hatchOuts[e.Id] = HatchOf(e, t);
            }
            var h = hatchOuts[e.Id];
            if (!h.Out)
                return stands;
            float k = Mathf.Clamp01(e.SpawnT > 0f ? 1f - e.SpawnT / SpawnPortals.SquadHop : (t - h.Since) / SpawnPortals.SquadHop);
            float bob = fxReduced ? 0f : 2.5f * Mathf.Sin(t * 5f + e.Id) * Smooth(k, 0.2f, 0.4f) * (1f - Smooth(k, 0.6f, 0.8f));
            hopOn = e;
            hopIn = Smooth(k, 0f, 0.14f);
            hopUp = HopHigh * Smooth(k, 0f, 0.42f) * (1f - Smooth(k, 0.6f, 1f)) + bob;
            e.Disp = V2.Lerp(h.From, stands, Smooth(k, 0.28f, 0.8f));
            GlowDisc(e.Disp, e.Radius * 2.2f, Game.SquadWarnColor, 0.3f * hopUp / HopHigh);  // the light that carries it
            return stands;
        }

        void HopEnd(Enemy e, V2 stands)
        {
            if (hopOn == e)
                e.Disp = stands;
            hopOn = null;
        }

        /// The open hatch a new enemy came out of: one that lets a squad out, with it standing in front.
        HatchOut HatchOf(Enemy e, float t)
        {
            foreach (var p in game.Enemies.Values)
            {
                if (p.Type != EnemyType.SpawnPortal || p.Phase != SpawnPortals.SquadEmitting)
                    continue;
                V2 fwd = V2.FromAngle(p.Facing), d = e.Pos - p.Pos;
                float out_ = d.Dot(fwd), across = Mathf.Abs(d.Dot(fwd.Orthogonal()));
                if (out_ > 0f && out_ < SpawnPortals.SquadLand + 8f && across < p.Def.Radius * SpawnPortals.SquadScale + 8f)
                    return new HatchOut { From = p.Disp, Since = t, Out = true };
            }
            return default(HatchOut);
        }

        /// It touches down: a soft ring of dust.
        void HopLand(Enemy e)
        {
            if (FxCalm)
                return;
            for (int i = 0; i < 8; i++)
            {
                V2 way = V2.FromAngle((i + Rnd(-0.3f, 0.3f)) * MathX.Tau / 8f);
                AddPart(new Part { Kind = PDust, Pos = e.Disp + way * (e.Radius * 0.7f), Vel = way * (55f * Rnd(0.7f, 1f)), Life = 0.4f * Rnd(0.8f, 1.1f), Max = 0.4f, Size = 5.5f * Rnd(0.75f, 1.15f), Col = DustColor });
            }
        }

        /// Down the hatch: dark panels, warmer toward the bottom, and strips of light running up between them.
        void DrawHatchShaft(V2 c, float M, float t)
        {
            const int cols = 40, rows = 7;
            Rgba panel = GtSteel.Mix(gtInk, 0.2f), dim = gtInk.Mix(FsLamp(1f), 0.12f), lit = FsLamp(1f);
            for (int i = 0; i < rows; i++)
            {
                Rgba wall = panel.Mix(GtBlack, 0.72f - 0.05f * i).Mix(gtInk, 0.04f + 0.012f * i * i), strip = (i / (float)rows + t * 0.9f) % 1f > 0.7f ? lit : dim;
                for (int j = 0; j < cols; j++)
                    fsCells[i * cols + j] = j % 5 == 0 ? strip : wall;
            }
            FsShaft(c, M, 92f, cols, rows, gtInk.Mix(gtHot, 0.25f), 0.12f);
        }

        /// The way the squad comes: three chevrons lit in turn, flat on the floor.
        void DrawHatchWay(V2 at, V2 fwd, float from, float a, float t)
        {
            V2 side = fwd.Orthogonal(), back = fwd * -6f;
            for (int k = 0; k < 3; k++)
            {
                float on = fxReduced ? 0.7f : 0.3f + 0.7f * Mathf.Max(0f, Mathf.Sin(t * 7f - k * 1.1f)), d = from + k * 13f, w = 13f - k * 1.5f;
                V2 tip = at + fwd * (d + 8f), l = at + fwd * d + side * w, q = at + fwd * d - side * w;
                Rgba c = gtHot.WithAlpha(a * on * (1f - 0.2f * k));
                VTri(tip, c, l, c, l + back, c); VTri(tip, c, l + back, c, tip + back, c);
                VTri(tip, c, q, c, q + back, c); VTri(tip, c, q + back, c, tip + back, c);
            }
        }

        /// Sparks going up out of the open hatch.
        void DrawHatchEmbers(V2 c, int slot, float wide, float a, float t)
        {
            if (a <= 0.02f || !BsBegin(c, slot, gtHot))
                return;
            for (int i = 0; i < 12; i++)
            {
                float go = t * 0.8f * (0.6f + 0.7f * TH(i * 3.1f)) + TH(i * 1.7f), k = go % 1f, an = MathX.Tau * TH(i * 5.3f + Mathf.Floor(go)) + k * 1.4f, d = wide * Mathf.Sqrt(TH(i * 7.7f)) * (1f - 0.3f * k);
                float al = a * Mathf.Min(1f, k * 6f) * (1f - k);
                Vector3 p = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, 100f * k);
                BsStreak(p - FsUp * (7f + 6f * TH(i * 2.2f)), p, 1.5f, gtHot.WithAlpha(al));
                BsGlow(p, 5f, gtHot, al * 0.6f);
            }
            BsEnd();
        }

        /// A squad's portal shot closed (FxKind.PortalSeal), f from 0 to 1: a white flash, its petals blown off and tumbling away, a ring racing out.
        void DrawHatchSeal(V2 c, float R, float f)
        {
            FsAim(Game.SquadWarnColor);
            float fade = 1f - f, ease = 1f - fade * fade, M = R * 1.08f;
            const int n = 8;
            PvFloor();
            Polygon(c, R * 1.62f, 8, MathX.Pi / 8f, GtSteel.Mix(GtBlack, 0.6f).WithAlpha(fade));
            Circle(c, M * (1f - TEase(f * 1.6f)), gtInk.Mix(GtBlack, 0.5f).WithAlpha(fade), 40);
            if (f < 0.35f)
                GlowDisc(c, R * (2.2f + 2f * f), Rgba.White, 0.6f * (1f - f / 0.35f));
            Arc(c, R * 1.25f + ease * R * 2.4f, 2f * fade + 0.5f, Rgba.White.WithAlpha(0.8f * fade), 48);
            if (!BsBegin(c, SealSlots + (int)(Mathf.Abs(c.X * 7f + c.Y) % 200f), gtInk))
                return;
            mAlpha = Mathf.Clamp01(fade * 2.2f);
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / n);
                float far = M * 0.9f + ease * R * (1.2f + 1.1f * PHash(i, 7)), high = 6f + (46f + 50f * PHash(i, 9)) * Hop(Mathf.Min(1f, f * 1.1f)), turn = 0.5f + f * (5f + 4f * PHash(i, 11));
                Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f);
                HatchPetal(o * far + FsUp * high, -o * Mathf.Cos(turn) + FsUp * Mathf.Sin(turn), sd, o * Mathf.Sin(turn) + FsUp * Mathf.Cos(turn), M * 0.85f, M * Mathf.Tan(MathX.Pi / n) * 0.8f, i, FsLamp(fade), false);
            }
            BsGlow(FsUp * 14f, R * 2f, gtHot, 0.8f * fade * fade);
            BsEnd();
            PvFloor();
        }

        // --- The Data Well ------------------------------------------------------------------------------------------------

        /// The Data Gate at c in the 3D view, whatever its state.
        void DrawDataWell(V2 c, float t)
        {
            float R = Challenges.PortalR;
            if (PvOffScreen(c.X - 180f, c.Y - 180f, 0f, c.X + 180f, c.Y + 180f, 130f))
                return;
            var phase = game.ChallengePhase;
            bool locked = phase == RoomPhase.Locked, ending = phase >= RoomPhase.Won;
            float open = locked ? 0f : phase == RoomPhase.Portal ? Mathf.Clamp01(PhaseAge / 0.9f) : 1f, e = locked ? TEase(PhaseAge / 0.7f) : 1f, M = R * e, wide = TEase(open);
            float fill = phase == RoomPhase.Gathering ? 1f - Mathf.Clamp01(game.RoomT / Challenges.GatherTime) : game.InRoom && !ending ? (float)game.RoomIn.Count / Mathf.Max(1, game.Players.Count) : 0f;
            Rgba acc = Challenges.Accent(game.ChallengeNow), grey = acc.Mix(new Rgba(0.5f, 0.53f, 0.6f), 0.8f);
            FsAim(ending ? grey : grey.Mix(acc, Mathf.Clamp01(open * 2f)));
            float still = fxReduced ? 0f : t, run = phase == RoomPhase.Gathering ? still * 2.2f : still;
            PvFloor();
            GlowDisc(c, R * 2.5f, gtInk, (0.1f + 0.26f * open + 0.15f * fill) * e * (ending ? 0.5f : 1f));
            Circle(c, R * 1.24f * e, GtSteel.Mix(GtBlack, 0.5f), 64);
            if (!locked)
                DrawWellShaft(c, M, fill, run, still);
            if (wide < 0.99f)
                DrawWellBlades(c, M, wide);
            DrawWellCollar(c, R * 1.11f, e, fill, locked, still);
            if (locked)
            {
                if (e > 0.1f)
                    MsPadlock(c, 1.7f * e, 10f, new Rgba(0.62f, 0.66f, 0.76f), new Rgba(0.86f, 0.9f, 0.97f), 0.4f, still);
                PvFloor();
                return;
            }
            if (!ending)
            {
                FsColumn(c, M * 0.98f, M * 1.02f, 46f + 60f * fill, gtInk, (0.26f + 0.3f * fill) * wide, still);
                if (!fxReduced)
                    DrawWellBytes(c, M, wide, run);
                foreach (var p in game.Players.Values)  // whoever is in: a ring of light at their feet
                    if (!p.Downed && p.Disp.CloserThan(c, R))
                    {
                        Arc(p.Disp, 19f, 2.4f, gtHot.WithAlpha(0.9f), 28);
                        Arc(p.Disp, 24f + 2f * Mathf.Sin(still * 5f), 1.2f, gtHot.WithAlpha(0.5f), 28);
                    }
            }
            PvFloor();
        }

        /// The shaft with its rows of data, each running the other way from the one above, the light at its bottom and the glass over it.
        void DrawWellShaft(V2 c, float M, float fill, float run, float t)
        {
            const int cols = 72, rows = 13;
            Rgba spark = gtHot.Mix(Rgba.White, 0.6f);
            for (int i = 0; i < rows; i++)
            {
                int way = i % 2 == 0 ? 1 : -1, off = (int)(run * 5f * (0.6f + 0.25f * (i * 7 % 5)));
                float down = i / (float)rows;
                for (int j = 0; j < cols; j++)
                {
                    int cell = ((j * way + off) % cols + cols) % cols / 2;
                    float v = GateHash(i, cell + (GateHash(i, cell, 0) > 0.8f ? Mathf.FloorToInt(t * 3f) : 0), 1);  // (how bright: some flicker)
                    fsCells[i * cols + j] = v < 0.4f ? WellInk.Mix(gtInk, 0.06f + 0.22f * down) : WellInk.Mix(v > 0.93f ? spark : gtInk, (0.25f + 0.75f * v) * (0.95f - 0.45f * down));
                }
            }
            FsShaft(c, M, 128f, cols, rows, gtInk.Mix(WellInk, 0.35f), 0.18f);
            FanGradient(c - gtBack * (FsLean * 20f), M * 0.7f, gtHot.WithAlpha(0.35f + 0.35f * fill), gtInk.WithAlpha(0f), 40);
            arcFlat = true;
            for (int k = 0; k < 3; k++)  // rings running in over the glass
            {
                float q = (t * 0.35f + k / 3f) % 1f;
                Arc(c, M * (1f - q * 0.92f), 1.6f, Rgba.White.WithAlpha(1.2f * q * (1f - q)), 48);
            }
            arcFlat = false;
            V2 d = gtRight * 0.8f + gtBack * 0.6f, s = d.Orthogonal();
            Rgba sheen = Rgba.White.WithAlpha(0.09f);
            for (int k = 0; k < 2; k++)
            {
                float o = M * (-0.3f + 0.34f * k), w = M * (k == 0 ? 0.13f : 0.05f);
                V2 l = d * (Mathf.Sqrt(M * M - o * o) * 0.85f), a = c + s * (o - w), b = c + s * (o + w);
                VTri(a - l, sheen, b - l, sheen, b + l, sheen); VTri(a - l, sheen, b + l, sheen, a + l, sheen);
            }
        }

        /// The eight blades that shut it, `wide` of the way drawn back into the collar.
        void DrawWellBlades(V2 c, float M, float wide)
        {
            float inn = M * wide;
            for (int k = 0; k < 8; k++)
            {
                float a = -MathX.Pi / 2f + k * MathX.Tau / 8f + wide * 0.8f;
                GtWedge(c, inn, M, a, MathX.Tau / 8f, GtSteelLite.Mix(GtBlack, 0.35f + 0.13f * (k & 1)), GtSteel.Mix(GtBlack, 0.1f + 0.13f * (k & 1)), 8);
                V2 d = V2.FromAngle(a), v = V2.FromAngle(a + MathX.Tau / 16f);
                Line(c + d * inn, c + d * M, 2.6f, GtBlack.WithAlpha(0.9f));
                if (inn < M * 0.6f)
                    Line(c + v * Mathf.Max(inn, M * 0.62f), c + v * M * 0.9f, 3f, gtInk.WithAlpha(0.7f));
            }
        }

        /// The collar round it, `Rr` out: 24 steel blocks, each with a lamp. `fill` of them are lit and stand up, from the top round; the rest breathe while it waits.
        void DrawWellCollar(V2 c, float Rr, float e, float fill, bool locked, float t)
        {
            const int n = 24;
            float half = Rr * MathX.Pi / n;
            for (int g = 0; g < n / 2; g++)
            {
                V2 q = c + V2.FromAngle(-MathX.Pi / 2f + (g * 2 + 1) * MathX.Tau / n) * Rr;
                if (!BsBegin(q, WellSlot + 1 + g, gtInk))
                    continue;
                for (int i = g * 2; i < g * 2 + 2; i++)
                {
                    float f = (i + 0.5f) / n, breath = locked ? 0f : Mathf.Max(0f, Mathf.Cos(MathX.Tau * f - t * 2.4f));
                    bool on = f <= fill, post = i % 3 == 1;
                    float h = (post ? 6.5f : 4.5f) + (on ? 4f : 0f);
                    V2 d = V2.FromAngle(-MathX.Pi / 2f + f * MathX.Tau);
                    Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f), p = GtOff(c + d * Rr * e - q, 0f);
                    MsBox(p + FsUp * h, o, sd, FsUp, V3(7.5f, half * 0.92f, h), 1.6f, post ? GtSteelLite : GtSteel);
                    Rgba lamp = locked ? gtInk.Mix(GtBlack, 0.6f) : on ? FsLamp(1f) : gtInk.Mix(GtBlack, 0.55f - 0.5f * breath);
                    msPlain = true;
                    MsBox(p + FsUp * (h * 2f + 0.4f), o, sd, FsUp, V3(2.2f, half * 0.6f, 0.5f), 0f, lamp);
                    MsBox(p - o * 7.9f + FsUp * h, o, sd, FsUp, V3(0.4f, half * 0.6f, 1.4f), 0f, lamp);
                    msPlain = false;
                    if (on)
                        BsGlow(p + FsUp * (h * 2f + 2f), 16f, gtHot, 0.55f);
                }
                BsEnd();
            }
        }

        /// Bytes going up out of it.
        void DrawWellBytes(V2 c, float M, float a, float run)
        {
            if (a < 0.05f || !BsBegin(c, WellSlot, gtHot))
                return;
            for (int i = 0; i < 26; i++)
            {
                float k = (run * (0.3f + 0.35f * TH(i * 2.9f)) + TH(i * 1.7f)) % 1f, an = MathX.Tau * TH(i * 5.3f), d = M * (0.35f + 0.6f * Mathf.Sqrt(TH(i * 7.7f))), s = 1.4f + 1.5f * TH(i * 3.3f), al = a * Mathf.Min(1f, k * 6f) * (1f - k);
                Vector3 p = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, 95f * k);
                msPlain = true;
                MsBox(p, Vector3.right, Vector3.up, FsUp, V3(s, s, s * (1f + 1.6f * TH(i * 4.4f))), 0f, (i % 4 == 0 ? FsLamp(1f) : gtInk).WithAlpha(al));
                msPlain = false;
                if (i % 3 == 0)
                    BsGlow(p, 9f, gtHot, 0.4f * al);
            }
            BsEnd();
        }
    }
}
