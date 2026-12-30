using System; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only: SpawnPortalLook.cs and ChallengeLook.cs call it through `portalMock` and `dataGateMock`): the 3D looks that weren't picked for the
    /// squads' spawn portals and the Data Gate (the picked ones: Game/FloorShaftLook.cs, whose pieces these share). Pictures: portalclip.py; scenes: PortalClip below.
    ///   Squad portal   ring    a standing ring of steel blocks on feet, a lamp a block filling as it loads, a whirl of light the squad steps out of
    ///                  loader  the flat loading ring built up: 24 blocks that rise as it loads, four claws beaming a wire cube over it
    ///   Data Gate      servers a ring of floating data slabs round the pad; locked: sunk into the floor
    ///                  arch    two pylons and a beam with a curtain of falling data behind the pad; locked: barred
    public partial class ArenaApp
    {
        internal static string squadLook, gateLook;
        int pqSlot;

        static float PqWrap(float a) => Mathf.Repeat(a + MathX.Pi, MathX.Tau) - MathX.Pi;
        /// Whoever stands in it: a ring of light at their feet.
        void PqFeet(V2 c, float r, float t)
        {
            foreach (var p in game.Players.Values)
                if (!p.Downed && p.Disp.DistanceTo(c) < r)
                {
                    Arc(p.Disp, 19f, 2.4f, gtHot.WithAlpha(0.9f), 28);
                    Arc(p.Disp, 24f + 2f * Mathf.Sin(t * 5f), 1.2f, gtHot.WithAlpha(0.5f), 28);
                }
        }

        // --- The squad's portal -------------------------------------------------------------------------------------------

        internal static bool SquadMock(ArenaApp app, Enemy e, V2 pos, float r, float open, float shut, bool flash, float t) => app.SquadMockDraw(e, pos, r, open, shut, flash, t);

        bool SquadMockDraw(Enemy e, V2 pos, float r, float open, float shut, bool flash, float t)
        {
            if (!pvProject || squadLook == null)
                return false;
            PvFloor();
            FsAim(flash ? Rgba.White : Game.SquadWarnColor);
            pqSlot = 200 + (e.Id % 60) * 40;
            V2 fwd = V2.FromAngle(e.Facing);
            if (squadLook == "ring") PqRing(pos, fwd, r, open, shut, t);
            else PqLoader(pos, fwd, r, open, shut, t);
            PvFloor();
            return true;
        }

        void PqRing(V2 c, V2 fwd, float R, float open, float shut, float t)
        {
            // It stands across the squad's way, but never more than 50 degrees off facing you, so it always reads as a ring.
            float off = PqWrap(fwd.Angle - (-gtBack).Angle);
            bool rear = Mathf.Abs(off) > MathX.Pi / 2f;  // (coming at it from behind: the same ring, seen from its back)
            if (rear) off = PqWrap(off + MathX.Pi);
            V2 look = V2.FromAngle((-gtBack).Angle + Mathf.Clamp(off, -0.87f, 0.87f)), side = look.Orthogonal();
            float keep = 1f - TEase(shut), live = Mathf.Clamp01((open - 0.86f) / 0.14f), e = TEase(open * 2.2f) * keep, Rr = R * 1.12f, H = Rr + 9f, pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            GlowDisc(c, R * 2.8f, gtInk, (0.14f + 0.28f * live) * keep);
            Circle(c, R * 1.3f * e, GtSteel.Mix(GtBlack, 0.62f), 40);
            for (int k = 0; k < 8; k++)
                GtWedge(c, R * 0.5f * e, R * 1.22f * e, k * MathX.Tau / 8f + 0.04f, MathX.Tau / 8f - 0.08f, GtSteel.Mix(GtBlack, 0.5f), GtSteel.Mix(GtBlack, 0.2f + 0.14f * (k & 1)), 4);
            Arc(c, R * 1.3f * e, 2.2f, gtInk.Mix(GtSteelLite, 0.4f), 44);
            if (live > 0f)
                for (int i = 0; i < 18; i++)  // its light over the floor, the way they come
                {
                    float k = Mathf.Sin(MathX.Pi * (i + 0.5f) / 18f);
                    GtWedge(c, 10f, R * 3.1f, fwd.Angle - 0.75f + 1.5f * i / 18f, 1.5f / 18f, gtHot.WithAlpha(0.55f * live * keep * k), gtInk.WithAlpha(0f), 1);
                }
            DrawHatchWay(c, fwd, R * 1.45f, 0.9f * keep * Mathf.Clamp01(open * 3f), t);
            Vector3 u = GtOff(side, 0f), uw = GtV(side, 0f), f = GtOff(look, 0f), mid = GtV(c, H);
            if (live > 0f && keep > 0.03f)
            {
                GtGroup(c);
                float wide = (Rr - 2f) * TEase(live) * keep;
                for (int i = 0; i < 9; i++)
                    for (int j = 0; j < 40; j++)
                    {
                        float r0 = i / 9f, r1 = (i + 1f) / 9f, a = MathX.Tau * j / 40f, b = MathX.Tau * (j + 1) / 40f;
                        GtQuad(GtRiftAt(mid, uw, wide, r0, a), PqWhirl(r0, a, t), GtRiftAt(mid, uw, wide, r1, a), PqWhirl(r1, a, t), GtRiftAt(mid, uw, wide, r1, b), PqWhirl(r1, b, t), GtRiftAt(mid, uw, wide, r0, b), PqWhirl(r0, b, t));
                    }
                PvFloor();
            }
            if (!BsBegin(c, pqSlot, gtHot))
                return;
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float far = Mathf.Abs((i + 0.5f) / n - 0.5f) * 2f, a = -MathX.Pi / 2f + MathX.Tau * (i + 0.5f) / n, up = 1f - far;  // (up: 0 at its foot, 1 at its head)
                float come = TEase(Mathf.Clamp01(open * 3.2f - up * 1.4f)), gone = shut * shut;
                if (come <= 0.01f)
                    continue;
                Vector3 rad = u * Mathf.Cos(a) + FsUp * Mathf.Sin(a), tan = FsUp * Mathf.Cos(a) - u * Mathf.Sin(a), p = FsUp * H + rad * (Rr + 5f + (1f - come) * 46f);
                p.z = Mathf.Max(4f, p.z * (1f - gone));
                bool big = i % 4 == 1, on = up < open * 1.08f;
                mAlpha = come * (1f - gone);
                float len = (Rr + 5f) * MathX.Pi / n * 0.9f, thick = big ? 8.5f : 6.5f;
                MsBox(p, tan, f, rad, V3(len, thick, big ? 7.5f : 5.4f), 1.6f, big ? GtSteelLite : GtSteel);
                msPlain = true;
                Rgba lamp = on ? FsLamp(pulse * live) : gtInk.Mix(GtBlack, 0.72f);
                for (int s = -1; s <= 1; s += 2)
                    MsBox(p + f * (s * (thick + 0.4f)), tan, f, rad, V3(len * 0.62f, 0.5f, big ? 2.6f : 1.5f), 0f, lamp);
                MsBox(p + rad * ((big ? 7.5f : 5.4f) + 0.4f), tan, f, rad, V3(len * 0.6f, thick * 0.35f, 0.5f), 0f, lamp);
                msPlain = false;
                if (on && big)
                    BsGlow(p + f * 9f, 15f, gtHot, (0.35f + 0.35f * live) * (1f - gone));
            }
            mAlpha = e;
            for (int s = -1; s <= 1; s += 2)  // its feet, and the struts up to it
            {
                MsBox(u * (s * R * 0.72f) + FsUp * 5f, u, f, FsUp, V3(13f, 15f, 5f), 2.4f, GtSteel);
                MsLimb(u * (s * R * 1.12f) + FsUp * 6f, u * (s * (Rr + 4f) * 0.93f) + FsUp * (H - Rr * 0.36f) * keep, 3f, 2.4f, GtSteelLite, 8);
            }
            BsGlow(FsUp * H, R * 2.3f, gtInk, 0.2f * live * keep);
            if (live > 0f)
                for (int i = 0; i < 12; i++)  // bits thrown out ahead of them
                {
                    float k = (t * 0.9f + TH(i * 3.7f)) % 1f, a = MathX.Tau * TH(i * 5.1f), d = Rr * 0.8f * Mathf.Sqrt(TH(i * 9.1f));
                    Vector3 p = FsUp * H + u * (Mathf.Cos(a) * d) + FsUp * (Mathf.Sin(a) * d) + GtOff(rear ? -look : look, 0f) * (8f + 60f * k);
                    msPlain = true; MsBox(p, u, f, FsUp, V3(1f, 1f, 1f) * (2.2f * (1f - k) + 0.4f), 0f, gtHot.WithAlpha((1f - k) * keep)); msPlain = false;
                }
            BsEnd();
        }

        Rgba PqWhirl(float r, float a, float t)
        {
            float arm = 0.5f + 0.5f * Mathf.Sin(a * 3f + (float)Math.Log(r + 0.14f) * 5f + t * 6f), fine = 0.5f + 0.5f * Mathf.Sin(a * 8f - (float)Math.Log(r + 0.1f) * 8f + t * 4f), rim = Mathf.Clamp01((r - 0.7f) / 0.3f), core = Mathf.Clamp01(1f - r * 2f);
            float k = Mathf.Clamp01(0.02f + 0.55f * arm * arm * (0.5f + 0.5f * r) + 0.12f * fine + 0.45f * rim * rim + 0.6f * core * core);
            return k < 0.5f ? gtInk.Mix(GtBlack, 0.8f - 1.6f * k) : gtInk.Mix(gtHot.Mix(Rgba.White, 0.45f), (k - 0.5f) * 2f);
        }

        void PqLoader(V2 c, V2 fwd, float R, float open, float shut, float t)
        {
            float keep = 1f - TEase(shut), e = TEase(open * 3f) * keep, live = Mathf.Clamp01((open - 0.9f) / 0.1f), B = R * 1.28f, pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            GlowDisc(c, R * 2.6f, gtInk, (0.14f + 0.2f * live) * keep);
            Circle(c, R * 1.46f * e, GtSteel.Mix(GtBlack, 0.7f), 48);
            for (int k = -4; k <= 4; k++)
            {
                float o = k * R * 0.25f * e, w = Mathf.Sqrt(Mathf.Max(0f, 1f - (k / 4.5f) * (k / 4.5f))) * R * 1.05f * e;
                V2 s = fwd.Orthogonal();
                Line(c + s * o - fwd * w, c + s * o + fwd * w, 1.1f, gtInk.WithAlpha(0.45f)); Line(c + fwd * o - s * w, c + fwd * o + s * w, 1.1f, gtInk.WithAlpha(0.45f));
            }
            float ripple = (t * 1.6f) % 1f;
            if (live > 0f) Arc(c, R * (0.2f + 0.85f * ripple), 7f, gtHot.WithAlpha(0.45f * (1f - ripple) * keep), 40);
            DrawHatchWay(c, fwd, R * 1.75f, 0.9f * keep * Mathf.Clamp01(open * 3f), t);
            const int S = 24; int chase = (int)(t * 18f);
            for (int g = 0; g < 8; g++)  // the ring, three blocks to a piece
            {
                V2 q = c + V2.FromAngle(a: fwd.Angle + (g * 3 + 1) * MathX.Tau / S) * B;
                if (e < 0.05f || !BsBegin(q, pqSlot + 1 + g, gtInk))
                    continue;
                for (int k = 0; k < 3; k++)
                {
                    int i = g * 3 + k; float a = fwd.Angle + i * MathX.Tau / S, f = Mathf.Abs(i / (float)S - 0.5f) * 2f;  // (it loads from the back both ways round to its front)
                    int run = ((i - chase) % S + S) % S % 12; bool on = live > 0f ? run < 4 : f < open / 0.9f;
                    bool gapped = live > 0f && (i == 0 || i == 1 || i == S - 1);  // (its front three drop to let the squad out)
                    float h = (gapped ? 1.5f : on ? 9f + (live > 0f ? 5f * (1f - run / 4f) : 0f) : 4f) * e;
                    V2 d = V2.FromAngle(a), at = c + d * B * e - q; Vector3 o = GtOff(d, 0f), sd = GtOff(d.Orthogonal(), 0f), p = GtOff(at, 0f);
                    MsBox(p + FsUp * h, o, sd, FsUp, V3(6.5f, B * MathX.Pi / S * 0.8f, h), 1.4f, on ? GtSteelLite : GtSteel);
                    msPlain = true; MsBox(p + FsUp * (h * 2f + 0.4f), o, sd, FsUp, V3(4.2f, B * MathX.Pi / S * 0.56f, 0.5f), 0f, on ? FsLamp(pulse) : gtInk.Mix(GtBlack, 0.65f)); msPlain = false;
                    if (on && k == 1) BsGlow(p + FsUp * (h * 2f + 2f), 15f, gtHot, 0.45f * keep);
                }
                BsEnd();
            }
            float Z = 58f + 3f * Mathf.Sin(t * 2f);
            for (int k = 0; k < 4; k++)  // the claws, each with a beam to the cube
            {
                V2 d = V2.FromAngle(fwd.Angle + MathX.Pi / 4f + k * MathX.Pi / 2f), q = c + d * R * 1.62f;
                if (e < 0.05f || !BsBegin(q, pqSlot + 10 + k, gtInk))
                    continue;
                Vector3 inw = GtOff(-d, 0f), sd = GtOff(d.Orthogonal(), 0f), knee = FsUp * (30f * e) - inw * 5f, tip = FsUp * (52f * e) + inw * 13f;
                MsBox(FsUp * 4f, inw, sd, FsUp, V3(9f, 8f, 4f), 2f, GtSteel);
                MsLimb(FsUp * 6f, knee, 5f, 4f, GtSteelLite, 8); MsLimb(knee, tip, 4f, 2.2f, GtSteel, 8);
                MsBlob(knee, inw, sd, FsUp, 5.2f, 5.2f, 5.2f, GtSteel);
                MsGlow(tip.x, tip.y, tip.z, 3f, 3f, 3f, FsLamp(pulse));
                BsStreak(tip, GtOff(c - q, Z) - inw * 13f, 1.5f, gtHot.WithAlpha((0.3f + 0.5f * open) * keep * (0.75f + 0.25f * Mathf.Sin(t * 23f + k))));
                BsGlow(tip, 13f, gtHot, 0.7f * keep);
                BsEnd();
            }
            if (e > 0.05f && BsBegin(c, pqSlot, gtHot))  // the cube: wire, filling from its foot; full, it blinks as each one comes out
            {
                float h = 15f * e * (1f + 0.12f * live * pulse), a = t * 1.1f; Vector3 x = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), y = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f), m = FsUp * Z;
                for (int p = -1; p <= 1; p += 2)
                    for (int q = -1; q <= 1; q += 2)
                    {
                        MsLimb(m + x * (h * p) + y * (h * q) - FsUp * h, m + x * (h * p) + y * (h * q) + FsUp * h, 1.3f, 1.3f, FsLamp(0.5f), 6);
                        MsLimb(m + x * (h * p) + FsUp * (h * q) - y * h, m + x * (h * p) + FsUp * (h * q) + y * h, 1.3f, 1.3f, FsLamp(0.5f), 6);
                        MsLimb(m + y * (h * p) + FsUp * (h * q) - x * h, m + y * (h * p) + FsUp * (h * q) + x * h, 1.3f, 1.3f, FsLamp(0.5f), 6);
                    }
                float fill = Mathf.Clamp01(open / 0.9f), hz = h * 0.86f * fill;
                msPlain = true;
                if (hz > 0.4f) MsBox(m - FsUp * (h * 0.86f - hz), x, y, FsUp, V3(h * 0.86f, h * 0.86f, hz), 0f, (live > 0f && (int)(t * 6f) % 2 == 0 ? FsLamp(1f) : gtInk).WithAlpha(0.88f));
                msPlain = false;
                BsGlow(m, 46f, gtInk, (0.3f + 0.35f * fill) * keep);
                BsEnd();
            }
            FsColumn(c, R * 0.34f, R * 0.2f, Z - 14f, gtHot, 0.5f * live * keep, t);
        }

        // --- The Data Gate ------------------------------------------------------------------------------------------------

        internal static bool DataMock(ArenaApp app, V2 pos, float t) => app.DataMockDraw(pos, t);

        bool DataMockDraw(V2 c, float t)
        {
            if (!pvProject || gateLook == null)
                return false;
            var phase = game.ChallengePhase; bool locked = phase == RoomPhase.Locked, ending = phase >= RoomPhase.Won;
            float open = locked ? 0f : phase == RoomPhase.Portal ? Mathf.Clamp01(PhaseAge / 0.9f) : 1f, e = locked ? TEase(PhaseAge / 0.7f) : 1f;
            float fill = phase == RoomPhase.Gathering ? 1f - Mathf.Clamp01(game.RoomT / Challenges.GatherTime) : game.InRoom ? (float)game.RoomIn.Count / Mathf.Max(1, game.Players.Count) : 0f;
            Rgba acc = Challenges.Accent(game.ChallengeNow), grey = acc.Mix(new Rgba(0.5f, 0.53f, 0.6f), 0.8f);
            FsAim(ending ? grey : grey.Mix(acc, Mathf.Clamp01(open * 2f)));
            pqSlot = 3000;
            float run = phase == RoomPhase.Gathering ? t * 2.2f : t;
            if (gateLook == "servers") PqServers(c, e, open, fill, locked, run, t);
            else PqArch(c, e, open, fill, locked, run, t);
            if (!locked)
                PqFeet(c, Challenges.PortalR, t);
            return true;
        }

        void PqLock(V2 at, float scale, float z, float t)
        {
            if (scale > 0.1f)
                MsPadlock(at, 1.7f * scale, z, new Rgba(0.62f, 0.66f, 0.76f), new Rgba(0.86f, 0.9f, 0.97f), 0.4f, t);
        }

        /// How bright a cell of the data is (0-1): a hash that flickers now and then.
        float PqBit(int row, int k, float t) => GateHash(row, k + (GateHash(row, k, 0) > 0.8f ? Mathf.FloorToInt(t * 3f) : 0), 1);

        /// Bytes going up out of it.
        void PqBits(V2 c, float M, float z0, float high, int n, float a, float run)
        {
            if (a < 0.05f || !BsBegin(c, pqSlot, gtHot))
                return;
            for (int i = 0; i < n; i++)
            {
                float speed = 0.3f + 0.35f * TH(i * 2.9f), k = (run * speed + TH(i * 1.7f)) % 1f, an = MathX.Tau * TH(i * 5.3f), d = M * (0.35f + 0.6f * Mathf.Sqrt(TH(i * 7.7f))), s = 1.4f + 1.5f * TH(i * 3.3f);
                Vector3 p = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, z0 + high * k); float al = a * Mathf.Min(1f, k * 6f) * (1f - k);
                msPlain = true; MsBox(p, Vector3.right, Vector3.up, FsUp, V3(s, s, s * (1f + 1.6f * TH(i * 4.4f))), 0f, (i % 4 == 0 ? FsLamp(1f) : gtInk).WithAlpha(al)); msPlain = false;
                if (i % 3 == 0) BsGlow(p, 9f, gtHot, 0.4f * al);
            }
            BsEnd();
        }

        void PqServers(V2 c, float e, float open, float fill, bool locked, float run, float t)
        {
            float R = Challenges.PortalR, up = TEase(open), a0 = gtBack.Angle;
            GlowDisc(c, R * 2.6f, gtInk, (0.1f + 0.24f * open + 0.15f * fill) * e);
            Circle(c, R * 1.6f * e, GtSteel.Mix(GtBlack, 0.3f), 64);
            Arc(c, R * 1.6f * e, 2.4f, gtInk.Mix(GtSteelLite, 0.65f), 64);
            for (int k = 0; k < 12; k++)
                Line(c + V2.FromAngle(a0 + k * MathX.Tau / 12f) * R * 1.05f * e, c + V2.FromAngle(a0 + k * MathX.Tau / 12f) * R * 1.55f * e, 1.6f, GtBlack.WithAlpha(0.6f));
            Circle(c, R * 1.02f * e, WellInk, 56);
            const int rows = 9; float rh = R * 1.8f / rows, cell = 8f;
            if (!locked)
                for (int i = 0; i < rows; i++)  // today's rows of data, bolder, on the pad
                {
                    float y = -R * 0.9f + rh * (i + 0.5f), off = run * (9f + (i * 7 % 11) * 3f) * (i % 2 == 0 ? -1f : 1f); int b = Mathf.FloorToInt(off / cell); float fx = off - b * cell;
                    for (int k = -10; k <= 10; k++)
                    {
                        float x = k * cell - fx, d = Mathf.Sqrt(x * x + y * y) / R; if (d > 0.95f) continue;
                        float v = PqBit(i, b + k, t); V2 at = c + gtRight * x + gtBack * y; V2 hx = gtRight * 2.6f, hy = gtBack * (1.5f + v * rh * 0.32f);
                        Rgba q = v > 0.92f ? FsLamp(1f).WithAlpha(0.9f * up) : gtInk.WithAlpha((0.1f + 0.5f * d * v + 0.2f * fill) * up);
                        VTri(at - hx - hy, q, at + hx - hy, q, at + hx + hy, q); VTri(at - hx - hy, q, at + hx + hy, q, at - hx + hy, q);
                    }
                }
            else
                for (int k = 0; k < 6; k++)
                    GtWedge(c, R * 0.3f * e, R * 0.98f * e, a0 + k * MathX.Tau / 6f + 0.03f, MathX.Tau / 6f - 0.06f, GtSteel.Mix(GtBlack, 0.45f), GtSteel.Mix(GtBlack, 0.25f + 0.1f * (k & 1)), 8);
            Arc(c, R * 1.02f * e, 3f, locked ? gtInk.WithAlpha(0.5f) : gtHot, 60);
            const int n = 6;
            for (int k = 0; k < n; k++)
            {
                float a = a0 + (k + 0.5f) * MathX.Tau / n; V2 d = V2.FromAngle(a), q = c + d * R * 1.34f; float back = 0.5f + 0.5f * d.Dot(gtBack);
                float tall = Mathf.Lerp(30f, 84f, back), bob = locked ? 0f : 2.5f * Mathf.Sin(t * 1.7f + k * 1.3f), z0 = up * (7f + bob);  // (the near ones low, so they never hide who's on the pad)
                float show = locked ? 13f * e : Mathf.Lerp(13f, tall, up);
                bool on = fill >= (k + 1f) / n - 1e-3f; float part = Mathf.Clamp01(fill * n - k);
                Line(c + d * R * 1.02f, q, 3f, (part > 0f ? gtHot : gtInk).WithAlpha(0.75f * e));  // its trace to the pad
                V2 sdw = d.Orthogonal();
                Rgba dark = GtBlack.WithAlpha(0.75f * e); float hw = 20f;
                VTri(q - sdw * hw - d * 9f, dark, q + sdw * hw - d * 9f, dark, q + sdw * hw + d * 9f, dark); VTri(q - sdw * hw - d * 9f, dark, q + sdw * hw + d * 9f, dark, q - sdw * hw + d * 9f, dark);
                if (!BsBegin(q, pqSlot + 1 + k, on ? gtHot : gtInk))
                    continue;
                Vector3 o = GtOff(d, 0f), sd = GtOff(sdw, 0f); float h = show * 0.5f, hot = locked ? 0f : 1f;
                MsBox(FsUp * (z0 + h), o, sd, FsUp, V3(6.5f, 17f, h), 1.8f, GtSteel.Mix(GtBlack, 0.35f));
                MsBox(FsUp * (z0 + show - 1.5f), o, sd, FsUp, V3(7.6f, 18f, 2.4f), 1f, GtSteelLite);
                MsBox(FsUp * (z0 + 2f), o, sd, FsUp, V3(7.6f, 18f, 2f), 1f, GtSteelLite);
                msPlain = true;
                MsBox(FsUp * (z0 + show + 1.2f), o, sd, FsUp, V3(2f, 12f, 0.4f), 0f, locked ? gtInk.Mix(GtBlack, 0.4f) : FsLamp(part));
                if (!locked)
                {
                    int lines = Mathf.Max(1, (int)((show - 10f) / 5.6f)); float s = d.Dot(gtBack) > 0f ? -1f : 1f;  // (the face you see)
                    for (int i = 0; i < lines; i++)
                    {
                        float z = z0 + 7f + 5.6f * (i + 0.5f); bool lit = (i + 0.5f) / lines < part; int roll = (int)(run * (3f + i % 3)) ; float x = -14f;
                        for (int j = 0; j < 4 && x < 13f; j++)
                        {
                            float v = GateHash(i + k * 17, j + roll / 4, 3), w = Mathf.Min(14f - x, 3f + 9f * v);
                            if (GateHash(i + k * 17, j + roll / 4, 7) > 0.22f)
                                MsBox(o * (s * 6.9f) + sd * (x + w * 0.5f) + FsUp * z, o, sd, FsUp, V3(0.4f, w * 0.5f, 1.7f), 0f, lit ? FsLamp(1f) : v > 0.85f ? gtHot : gtInk.Mix(GtBlack, 0.55f - 0.45f * v));
                            x += w + 1.8f;
                        }
                    }
                }
                msPlain = false;
                BsGlow(FsUp * (z0 + h), 44f, gtInk, (0.18f + 0.3f * part) * up);
                if (part > 0f)
                    BsBolt(FsUp * (z0 + show + 3f), GtOff(c - q, 6f), 1.1f, gtHot, (int)(t * 14f) * 7 + k * 31, 0.7f * part);
                BsEnd();
            }
            if (locked) { PqLock(c, e, 8f, t); return; }
            PqBits(c, R, 0f, 90f, 22, up, run);
        }

        void PqArch(V2 c, float e, float open, float fill, bool locked, float run, float t)
        {
            float R = Challenges.PortalR, up = TEase(open), W = R * 1.08f, top = 84f * e; V2 foot = c + gtBack * R * 0.98f;
            GlowDisc(c, R * 2.6f, gtInk, (0.1f + 0.24f * open + 0.15f * fill) * e);
            Circle(c, R * 1.16f * e, GtSteel.Mix(GtBlack, 0.55f), 64);
            Circle(c, R * 1.0f * e, WellInk, 56);
            for (int k = 0; k < 19; k++)  // the data runs on over the pad, toward you
            {
                float x = (k - 9) / 9.6f * R; float half = Mathf.Sqrt(Mathf.Max(0f, R * R * 0.94f - x * x));
                for (int i = 0; i < 9 && !locked; i++)
                {
                    float q = (i + (run * (0.5f + 0.5f * TH(k * 3.3f)) + TH(k * 1.9f)) % 1f) / 9f, y = half * (1f - 2f * q), len = half * 0.12f; float v = PqBit(k, i, t);
                    V2 a = c + gtRight * x + gtBack * y, b = a - gtBack * len, w = gtRight * 1.5f; Rgba col = (v > 0.85f ? FsLamp(1f) : gtInk).WithAlpha((0.75f - 0.6f * q + 0.4f * fill * q) * (0.35f + 0.65f * v) * up);
                    VTri(a - w, col, a + w, col, b + w, col); VTri(a - w, col, b + w, col, b - w, col);
                }
            }
            for (int k = 0; k < 40; k++)  // the countdown round its rim, from the arch both ways to the front
            {
                float a = gtBack.Angle + (k + 0.5f) * MathX.Tau / 40f, far = Mathf.Abs(((k + 0.5f) / 40f + 0.5f) % 1f - 0.5f) * 2f;
                GtWedge(c, R * 1.03f * e, R * 1.13f * e, a - MathX.Tau / 80f * 0.8f, MathX.Tau / 40f * 0.8f, far < fill ? FsLamp(1f) : gtInk.Mix(GtBlack, 0.6f), far < fill ? FsLamp(1f) : gtInk.Mix(GtBlack, 0.45f), 2);
            }
            if (up > 0.02f)  // the curtain
            {
                SwitchToGlow(true); GtGroup(foot);
                Vector3 u = GtV(gtRight, 0f), at = GtV(foot, 4f);
                GtQuad(at - u * W, gtInk.WithAlpha(0.26f * up), at + u * W, gtInk.WithAlpha(0.26f * up), at + u * W + FsUp * (top - 6f), gtInk.WithAlpha(0.2f * up), at - u * W + FsUp * (top - 6f), gtInk.WithAlpha(0.2f * up));
                for (int k = 0; k < 24; k++)
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (k + 0.5f) / 12f * W - W, speed = 0.35f + 0.5f * TH(k * 2.7f), q = (run * speed + TH(k * 5.3f) + i / 3f) % 1f, z1 = (top - 6f) * (1f - q), z2 = Mathf.Min(top - 6f, z1 + 26f + 16f * TH(k + i * 3.1f));
                        Rgba head = FsLamp(0.3f).WithAlpha((0.5f + 0.35f * fill) * up), none = gtInk.WithAlpha(0f); float w = 1.9f;
                        GtQuad(at + u * (x - w) + FsUp * z1, head, at + u * (x + w) + FsUp * z1, head, at + u * (x + w) + FsUp * z2, none, at + u * (x - w) + FsUp * z2, none);
                    }
                SwitchToGlow(false); PvFloor();
                if (fill > 0f)  // and a second one sweeping over whoever's in as the countdown runs
                {
                    float y = R * (1f - 2f * fill), half = Mathf.Sqrt(Mathf.Max(0f, R * R - y * y));
                    V2 m = c + gtBack * y; SwitchToGlow(true); GtGroup(m); Vector3 l = GtV(m, 2f);
                    GtQuad(l - u * half, gtHot.WithAlpha(0.5f), l + u * half, gtHot.WithAlpha(0.5f), l + u * half + FsUp * 62f, gtInk.WithAlpha(0f), l - u * half + FsUp * 62f, gtInk.WithAlpha(0f));
                    SwitchToGlow(false); PvFloor();
                    Line(m - gtRight * half, m + gtRight * half, 3f, FsLamp(1f));
                }
            }
            if (!BsBegin(foot + gtBack * 3f, pqSlot + 1, gtInk))
                return;
            Vector3 r = GtOff(gtRight, 0f), f = GtOff(-gtBack, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 b = r * (s * (W + 10f));
                MsBox(b + FsUp * 6f, r, f, FsUp, V3(17f, 17f, 6f), 2.4f, GtSteel);
                MsBox(b + FsUp * (top * 0.5f), r, f, FsUp, V3(9.5f, 10f, top * 0.5f), 2.4f, GtSteelLite.Mix(GtBlack, 0.15f));
                MsBox(b + FsUp * (top * 0.36f), r, f, FsUp, V3(12f, 12f, 7f), 2f, GtSteel); MsBox(b + FsUp * (top * 0.78f), r, f, FsUp, V3(12f, 12f, 5f), 2f, GtSteel);
                msPlain = true;
                for (int i = 0; i < 9; i++)
                {
                    float z = 15f + i * (top - 26f) / 9f + 4f; bool on = (i + 0.5f) / 9f < fill;
                    MsBox(b + f * 12.5f + FsUp * z, r, f, FsUp, V3(4f, 0.5f, 2.8f), 0f, locked ? gtInk.Mix(GtBlack, 0.5f) : on ? FsLamp(1f) : gtInk.Mix(GtBlack, 0.45f - 0.35f * Mathf.Max(0f, Mathf.Sin(t * 3f - i * 0.7f))));
                }
                msPlain = false;
                if (!locked) BsGlow(b + f * 14f + FsUp * top * 0.5f, 46f, gtInk, 0.2f + 0.35f * fill);
            }
            MsBox(FsUp * (top + 7f), r, f, FsUp, V3(W + 24f, 12.5f, 8f), 2.6f, GtSteel);
            MsBox(FsUp * (top + 17f), r, f, FsUp, V3(W * 0.55f, 9f, 4f), 2f, GtSteelLite);
            msPlain = true;
            MsBox(FsUp * (top + 7f) + f * 12.9f, r, f, FsUp, V3(W * 0.82f, 0.5f, 1.8f), 0f, locked ? gtInk.Mix(GtBlack, 0.45f) : FsLamp(0.4f));
            MsBox(FsUp * (top + 21.3f), r, f, FsUp, V3(W * 0.4f, 2.4f, 0.4f), 0f, locked ? gtInk.Mix(GtBlack, 0.45f) : FsLamp(0.4f));
            msPlain = false;
            if (up < 0.98f)  // the bars that shut it, going up into the beam
            {
                float lift = up * (top - 4f);
                for (int i = 0; i < 9; i++)
                    MsLimb(r * ((i - 4) * W * 0.225f) + FsUp * (2f + lift), r * ((i - 4) * W * 0.225f) + FsUp * top, 3.2f, 3.2f, GtSteelLite, 8);
                for (int i = 0; i < 3; i++)
                    if (16f + 27f * i + lift < top) MsBox(FsUp * (16f + 27f * i + lift), r, f, FsUp, V3(W, 2.6f, 2.6f), 0.8f, GtSteel);
            }
            BsEnd();
            if (locked) PqLock(foot - gtBack * 13f, e, 26f, t);
            else PqBits(c, R, 0f, 70f, 14, up, run);
        }
    }
}

// The portals' looks in one run (GPU=1 VIEW=3d; portalclip.py sets the rest and draws them):
//   PORTALSHOTS=<kind>:<look>:<state>:<k 0-1>[:<facing deg>[:<zoom>]][,...]   a frame each. kind squad (state load|out|shut|seal: shot closed) or data (locked|open|gather|join); look `now`: the game's
//   PORTALCLIP=<kind>:<look>:<fps>[:<facing>[:<zoom>]]   its whole life
static partial class Shot {
  static bool PortalClip(string name, Action frame) {
    string shots = Environment.GetEnvironmentVariable("PORTALSHOTS"), clip = Environment.GetEnvironmentVariable("PORTALCLIP"); if (shots == null && clip == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var g = host.Game; Func<string, float> F1 = s => float.Parse(s, ci);
    Action<string, object> put = (f, v) => typeof(ArenaApp).GetField(f, f2 | BindingFlags.Static).SetValue(app, v);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance); var ageOf = typeof(ArenaApp).GetMethod("PortalAge", f2);
    V2 c = new V2(620f, 450f); Input.mousePosition = new Vector3(640f, 40f, 0f);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Props.Clear(); g.Patches.Clear(); g.Effects.Clear(); g.Loots.Clear(); g.Bot = false; g.CurrentPath = PathId.None;
    Player me0 = null; foreach (var p in g.Players.Values) { p.Offer = null; p.PendingPicks = p.PendingCards = 0; p.StartPick = false; if (p.Id == g.MyId) { me0 = p; p.ShieldHp = 0f; p.Hp = p.MaxHp; } else p.Pos = p.Disp = new V2(-9000f, -9000f); }
    Enemy portal = null; var squad = new List<Enemy>(); byte was = 255; float since = 0f;
    Action<string, string> set2 = (kind, look) => {
      bool now = look == "now";
      ArenaApp.squadLook = ArenaApp.gateLook = now ? null : look; ArenaApp.portalMock = now || kind != "squad" ? null : (Func<ArenaApp, Enemy, V2, float, float, float, bool, float, bool>)ArenaApp.SquadMock; ArenaApp.dataGateMock = now || kind != "data" ? null : (Func<ArenaApp, V2, float, bool>)ArenaApp.DataMock;
      if (kind == "squad" && portal != null) return;  // (the same ones again: taken away they'd burst)
      g.Enemies.Clear(); squad.Clear(); portal = null; was = 255; g.ChallengePhase = RoomPhase.None; g.RoomIn.Clear();
      if (kind != "squad") return;
      portal = (Enemy)spawn.Invoke(g, new object[] { EnemyType.SpawnPortal, c, 0f, 0, false }); portal.Radius = portal.Def.Radius * SpawnPortals.SquadScale;
      foreach (var ty in new[] { EnemyType.Brute, EnemyType.Grunt, EnemyType.Grunt }) squad.Add((Enemy)spawn.Invoke(g, new object[] { ty, new V2(-9000f, -9000f), 0f, 0, false }));
    };
    // a squad's portal `age` s into `state`; its members come out one every 0.2 s, through the game's own hop
    Action<string, float, float> pose = (state, age, deg) => {
      float face = deg * 0.017453292f; V2 fwd = V2.FromAngle(face);
      if (portal != null) {
        portal.Pos = portal.Disp = c; portal.Facing = face; portal.SpawnT = 0f; portal.Spawning = false; portal.Hp = portal.MaxHp;
        portal.Phase = state == "load" ? SpawnPortals.SquadOpening : state == "out" ? SpawnPortals.SquadEmitting : SpawnPortals.Closing;
        if (portal.Phase != was) { was = portal.Phase; since = Time.time - age; }
        if (state == "shut") { byte ph = portal.Phase; portal.Phase = SpawnPortals.SquadEmitting; ageOf.Invoke(app, new object[] { portal }); portal.Phase = ph; }  // (known as a squad's)
        float keep = Time.time; Time.time = since; ageOf.Invoke(app, new object[] { portal }); Time.time = keep;
        float outFor = state == "load" ? -1f : state == "out" ? age : 1.1f + age;
        for (int i = 0; i < squad.Count; i++) {
          float k = outFor - 0.05f - SpawnPortals.SquadEmitEvery * i, hop = SpawnPortals.SquadHop; var s = squad[i]; s.SpawnT = k < 0f ? 0f : Mathf.Max(0f, hop - k); s.Spawning = s.SpawnT > 0f; s.Hp = s.MaxHp; s.Facing = face;
          s.Pos = s.Disp = k < 0f ? new V2(-9000f, -9000f) : c + fwd * (SpawnPortals.SquadLand + 85f * Mathf.Max(0f, k - hop)) + fwd.Orthogonal() * ((i - 1) * 28f);
        }
        me0.Pos = me0.Disp = c + new V2(-150f, 74f); me0.Aim = (c - me0.Pos).Angle; g.State = MatchState.Fighting;
        return;
      }
      g.ChallengeNow = ChallengeKind.Defend; g.PortalPos = c; g.State = state == "locked" ? MatchState.Fighting : MatchState.Intermission; g.StateTimer = 20f;
      g.ChallengePhase = state == "locked" ? RoomPhase.Locked : state == "open" ? RoomPhase.Portal : state == "gather" ? RoomPhase.Gathering : RoomPhase.Active;
      g.RoomT = Challenges.GatherTime * (1f - age); g.RoomIn.Clear(); if (state == "join") g.RoomIn.Add(9);
      set("lookPhase", g.ChallengePhase); set("lookPhaseAt", Time.unscaledTime - (state == "gather" ? 5f : age)); set("wasInRoom", false); set("warpAt", -10f);
      me0.Pos = me0.Disp = state == "gather" ? c + new V2(-8f, 14f) : c + new V2(-150f, 70f); me0.Aim = state == "gather" ? -1.2f : (c - me0.Pos).Angle;
    };
    var litter = new List<System.Collections.IList>(); foreach (var f in new[] { "bursts", "ripples", "scorches", "numbers" }) litter.Add((System.Collections.IList)typeof(ArenaApp).GetField(f, f2).GetValue(app));
    Action<float, float> cam = (zoom, up) => { put("holdT", 0f); put("camFollow", false); put("camZoom", zoom); put("camFocus", c + new V2(0f, up)); put("tdLean", V2.Zero); put("cursorWantPointer", true); me0.InvulnT = me0.AegisT = 0f; };
    Action<float> tick = dt => { foreach (var l in litter) l.Clear(); g.Effects.Clear(); Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; g.AnimT += dt; };

    Action<Action> unseen = f => { Graphics.Card = (m, a, b, d) => { }; f(); Graphics.Card = null; GL.Tris.Clear(); GUI.Log.Clear(); };
    int n = 0; var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    if (shots != null)
      foreach (var s in shots.Split(',')) {
        var q = s.Split(':'); set2(q[0], q[1]); float k = F1(q[3]), deg = q.Length > 4 ? F1(q[4]) : 65f, zoom = q.Length > 5 ? F1(q[5]) : q[0] == "squad" ? 3.6f : 3f;
        float age = q[2] == "load" ? k * SpawnPortals.SquadOpenTime : q[2] == "out" ? k * 1.1f : q[2] == "shut" ? k * SpawnPortals.CloseTime : q[2] == "gather" || q[2] == "seal" ? k : k * 4f;
        for (int i = 0; i < 4; i++) { tick(1f / 30f); if (q[0] == "squad") { was = 255; ((System.Collections.IDictionary)typeof(ArenaApp).GetField("portalSeen", f2).GetValue(app)).Clear(); } pose(q[2], age, deg); cam(zoom, q[0] == "squad" ? -20f : -34f); if (q[2] == "seal") { portal.Pos = portal.Disp = new V2(-9000f, -9000f); g.Effects.Add(new Effect { Kind = FxKind.PortalSeal, Pos = c, Color = Game.SquadWarnColor, Radius = portal.Radius, Dur = SpawnPortals.SealFx, T = SpawnPortals.SealFx * k }); } if (q[2] == "load" && k == 0.5f) portal.Hp = portal.MaxHp * 0.6f; if (i < 3) unseen(frame); }
        GpuRecord(name + "-" + (n++).ToString("0000"), true, frame); GL.Tris.Clear(); GUI.Log.Clear();
      }
    else {
      var q = clip.Split(':'); set2(q[0], q[1]); int fps = int.Parse(q[2]); float dt = 1f / fps, deg = q.Length > 3 ? F1(q[3]) : 65f, zoom = q.Length > 4 ? F1(q[4]) : q[0] == "squad" ? 3.4f : 3f; bool sq = q[0] == "squad"; float all = sq ? 4.6f : 6f;
      for (float t = -4 * dt; t < all; t += dt) {
        tick(dt); float at = Mathf.Max(0f, t), a = at - 0.3f;
        if (sq) { if (a < SpawnPortals.SquadOpenTime) pose("load", Mathf.Max(0f, a), deg); else if (a < SpawnPortals.SquadOpenTime + 1.1f) pose("out", a - SpawnPortals.SquadOpenTime, deg); else if (a < SpawnPortals.SquadOpenTime + 1.1f + SpawnPortals.CloseTime) pose("shut", a - SpawnPortals.SquadOpenTime - 1.1f, deg); else if (portal != null && portal.Hp > 0f) { g.Enemies.Remove(portal.Id); } }
        else if (at < 1.1f) pose("locked", 5f + at, 0f); else if (at < 3.1f) { pose("open", at - 1.1f, 0f); float k = Mathf.Clamp01((at - 2.1f) / 1f); me0.Pos = me0.Disp = V2.Lerp(c + new V2(-150f, 70f), c + new V2(-8f, 14f), k); if (k > 0f) me0.Aim = -0.5f; } else pose("gather", Mathf.Min(1f, (at - 3.1f) / 2.6f), 0f);  // (its 5 s run in 2.6)
        cam(zoom, q[0] == "squad" ? -20f : -34f);
        while (System.IO.Directory.GetFiles(".", name + "-*.gpu").Length > 10) System.Threading.Thread.Sleep(10);
        if (t < 0f) unseen(frame); else GpuRecord(name + "-" + (n++).ToString("0000"), true, frame);
        GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
