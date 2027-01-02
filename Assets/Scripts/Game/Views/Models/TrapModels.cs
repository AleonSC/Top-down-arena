using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The room traps in the 3D view (RoomTrapLook.cs calls these in place of its flat drawings; Top-down is never touched), made in Blender
    /// (Tools/Blender/traps.py) and laid square by square, so a trap covers what it hurts, no more and no less:
    ///   spike plate  a steel grate in a hazard rim, a socket a point; lamps round the sockets brighten through the warning while the tips push up, then
    ///                20 px spikes, row by row so you stand among them
    ///   slow field   a coil plate a square, a gravity anchor on each corner, the field's net hanging over it and dipping to the floor round each player
    ///   set laser    a post at each end, the beam between their muzzles and its red wash on the floor; a sweeping one's posts ride rails, a spinning
    ///                one's are carried round a hub on two arms
    ///   trapdoor     (open) a pit's own shaft (ThreeD/ThreeDPits.cs), the arena's walls breaking up into the hologram; its two leaves hang in it, the floor they
    ///                were cut from still on them; who steps on it falls down it (ThreeD/ThreeDFalls.cs). Nothing in it needs a model
    /// The turrets are in TurretModels.cs. They share the abilities' switch (AbilityBlender).
    public partial class ArenaApp
    {
        const int TrapThings = 57000000;          // (their ids for MsThingBegin: + the how-manyeth this frame)
        const float SpikeTall = 20f;              // a point's height over its plate (as modelled)
        const float LaserZ = 16f, LaserMuzzle = 13f;  // a post's beam: how high, how far out from its middle (as modelled)
        const float TrapdoorThick = 4f;
        int trapThingN;
        bool trapsReady;

        /// The traps' models read before the first is seen (DrawRoomTraps, each frame).
        void TrapsReady()
        {
            trapThingN = 0;
            if (trapsReady || !Pv3D || !AbilityBlender)
                return;
            trapsReady = true;
            BmModel.Ready("SpikePlate"); BmModel.Ready("SlowField"); BmModel.Ready("LaserPost"); BmModel.Ready("FloorTurret"); BmModel.Ready("WallTurret");
        }

        /// A trap's model at `at`; true: hang its groups, then MsThingEnd. `floor`: it lies under every body.
        bool TrapThing(string name, V2 at, float face, float unit, Rgba edge, float tall, int state = 0, float z = 0f, bool floor = false, float white = 0f)
        {
            int pose = ((int)at.X * 7919 + (int)at.Y * 104729) * 64 + state;  // (the ids go round as traps come into view)
            return MsThingBegin(TrapThings + trapThingN++, at, face, unit, edge, tall, pose, 1f, white, z, floor) && BmAb(name);
        }

        /// A plate's squares, its rim and (`lit`) their lights: `u` the model's unit, wx by wy a square, nx by ny of them.
        void TrapPlate(int nx, int ny, float wx, float wy, float u, Rgba lit, Rgba rim)
        {
            float x0 = -0.5f * nx * wx / u, y0 = -0.5f * ny * wy / u, sx = wx / u, sy = wy / u, wide = sx / RoomTraps.Tile;
            for (int pass = 0; pass < 2; pass++)
            {
                bmHot = lit;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                        AbPut(pass == 0 ? "tile" : "light", V3(x0 + (i + 0.5f) * sx, y0 + (j + 0.5f) * sy, 0f), Vector3.right, Vector3.up, Vector3.forward, 0f, 0f, 0f, 1f, pass * 0.5f, wide);
                bmHot = rim;
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < nx; i++)
                        AbPut(pass == 0 ? "edge" : "strip", V3(x0 + (i + 0.5f) * sx, s * (-y0 - 0.5f * RoomTraps.Tile), 0f), V3(s, 0f, 0f), V3(0f, s, 0f), Vector3.forward, 0f, 0f, 0f, 1f, 0.3f + pass * 0.5f, wide);
                    for (int j = 0; j < ny; j++)
                        AbPut(pass == 0 ? "edge" : "strip", V3(s * (-x0 - 0.5f * RoomTraps.Tile), y0 + (j + 0.5f) * sy, 0f), V3(0f, -s, 0f), V3(s, 0f, 0f), Vector3.forward, 0f, 0f, 0f, 1f, 0.3f + pass * 0.5f, sy / RoomTraps.Tile);
                }
            }
            bmHot = default(Rgba);
        }

        static void TrapSquares(float hx, float hy, float sq, out int nx, out int ny, out float wx, out float wy, out float u)
        {
            nx = Mathf.Max(1, Mathf.RoundToInt(2f * hx / sq)); ny = Mathf.Max(1, Mathf.RoundToInt(2f * hy / sq));
            wx = 2f * hx / nx; wy = 2f * hy / ny;
            u = Mathf.Min(wx, wy) / RoomTraps.Tile;
        }

        // --- The spike plate -------------------------------------------------------------------------------------------------

        /// The plate and its spikes, `warn`, `up`, `pulse` as SpikeState has them, `glow` how hot its lights are; false: draw it flat.
        readonly V2[] znPlate = new V2[4];
        bool PvSpikePlate(V2 c, float hx, float hy, float warn, float up, float pulse, float glow, float flash, float t)
        {
            if (!AbThing("SpikePlate"))
                return false;
            var hot = new Rgba(1f, 0.36f, 0.3f);
            TrapSquares(hx, hy, game.FloorGridAt(c, out _), out int nx, out int ny, out float wx, out float wy, out float u);
            var lamp = new Rgba(0.42f, 0.09f, 0.09f).Mix(hot, glow).Mix(new Rgba(1f, 0.9f, 0.82f), 0.7f * flash);
            if (TrapThing("SpikePlate", c, 0f, u, RoomTrapSteel.WithAlpha(0.35f), 50f, (int)(glow * 12f) * 4, 0f, true))
            {
                TrapPlate(nx, ny, wx, wy, u, lamp, new Rgba(0.62f, 0.13f, 0.12f).Mix(hot, glow).Mix(new Rgba(1f, 0.62f, 0.5f), 0.5f * warn * pulse));
                float x = hx / u, y = hy / u;
                for (int k = 0; k < 4; k++)
                {
                    float sx = k % 2 == 0 ? 1f : -1f, sy = k < 2 ? 1f : -1f;
                    AbPut("corner", V3(sx * (x - 25f), sy * (y - 25f), 0f), V3(sx, 0f, 0f), V3(0f, sy, 0f), Vector3.forward, 0f, 0f, 0f, 1f, 0.6f);
                }
                MsThingEnd();
            }
            WFill(c.X - hx, c.Y - hy, c.X + hx, c.Y + hy, hot.WithAlpha((warn > 0f ? 0.34f : 0.16f) * glow + 0.18f * flash));  // (the lamps' light on the steel)
            if (warn > 0f)  // the charge running round the rim
            {
                znPlate[0] = c + new V2(-hx, -hy); znPlate[1] = c + new V2(hx, -hy); znPlate[2] = c + new V2(hx, hy); znPlate[3] = c + new V2(-hx, hy);
                ZnWarnPoly(znPlate, warn, ZnLate(warn), t);
                float ix = hx - 1.3f * u, iy = hy - 1.3f * u, per = 4f * (ix + iy), run = t * (260f + 420f * warn);
                for (int k = 0; k < 16; k++)  // (two of them, eight short pieces each: round the corners)
                {
                    float s = run + (k / 8) * per * 0.5f - (k % 8) * 5f, a = (0.5f + 0.5f * warn) * (1f - (k % 8) / 8f);
                    V2 p = PerimPoint(c.X - ix, c.Y - iy, 2f * ix, 2f * iy, s - 5f), q = PerimPoint(c.X - ix, c.Y - iy, 2f * ix, 2f * iy, s);
                    Vector3 h = EfAcross(EfV(q - p, 0f)), from = EfCam(EfV(p, 3.4f * u)), to = EfCam(EfV(q, 3.4f * u));
                    LaserSoft(from, to, h * 5f, h * 5f, EfInk(hot.WithAlpha(0.55f * a)), EfInk(hot.WithAlpha(0.55f * a)), EfInk(hot.WithAlpha(0f)));
                    EfStroke(from, to, h * 1.3f, h * 1.3f, new Rgba(1f, 0.86f, 0.76f, a), new Rgba(1f, 0.86f, 0.76f, a));
                }
            }
            if (up < 0.02f && warn <= 0f)
                return true;
            float rise = (up > 0f ? up - 1f : -1f + 0.12f + 0.14f * warn * pulse) * SpikeTall * u;
            SpikeRows(c, nx * 2, ny * 2, wx * 0.5f, wy * 0.5f, u, rise, flash);
            return true;
        }

        /// The points, in rows across the view (short ones while it is turned), each row as deep as it stands: what's among them is.
        void SpikeRows(V2 c, int nx, int ny, float dx, float dy, float u, float rise, float white)
        {
            bool across = Mathf.Abs(pvFwd.x) <= Mathf.Abs(pvFwd.y);
            int rows = across ? ny : nx, most = across ? nx : ny;
            V2 along = across ? new V2(dx, 0f) : new V2(0f, dy), down = across ? new V2(0f, dy) : new V2(dx, 0f);
            float deeper = Mathf.Abs(along.X * pvFwd.x + along.Y * pvFwd.y), tall = SpikeTall * u + rise;
            int run = deeper * most < 16f ? most : Mathf.Clamp((int)(16f / deeper), 1, most);
            V2 first = c - along * ((most - 1) * 0.5f) - down * ((rows - 1) * 0.5f), cast = PvShadowDir * (tall * PvCastLen), side = PvShadowDir.Orthogonal() * (3.6f * u);
            if (tall > 6f)
            {
                SetColor(new Rgba(0f, 0f, 0f, 0.38f));
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < most; i++)
                    {
                        V2 p = first + down * j + along * i;
                        Tri(p - side, p + side, p + cast);
                    }
            }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < most; i += run)
                {
                    int n = Mathf.Min(run, most - i);
                    V2 mid = first + down * j + along * (i + (n - 1) * 0.5f);
                    if (!TrapThing("SpikePlate", mid, 0f, u, RoomTrapSteel, 34f, 1 + Mathf.Clamp((int)(-rise), 0, 60), rise, false, 0.55f * white))
                        continue;
                    for (int k = 0; k < n; k++)
                    {
                        V2 off = along * (k - (n - 1) * 0.5f);
                        AbPut("spike", V3(off.X / u, off.Y * mSide.Y / u, 0f), Vector3.right, Vector3.up, Vector3.forward);
                    }
                    MsThingEnd();
                }
        }

        // --- The slow field --------------------------------------------------------------------------------------------------

        /// The field's plate, net and anchors, over `nw` players' wells (DrawSlowField); false: draw it flat.
        bool PvSlowField(V2 c, float hx, float hy, int nw, float t)
        {
            if (!AbThing("SlowField"))
                return false;
            var vi = RoomTrapViolet;
            TrapSquares(hx, hy, game.FloorGridAt(c, out _), out int nx, out int ny, out float wx, out float wy, out float u);
            float beat = 0.5f + 0.5f * Mathf.Sin(t * 2.2f + c.X * 0.01f);
            var lamp = new Rgba(0.27f, 0.16f, 0.54f).Mix(new Rgba(0.74f, 0.56f, 1f), 0.12f + 0.38f * beat);
            if (TrapThing("SlowField", c, 0f, u, vi.WithAlpha(0.3f), 50f, (int)(beat * 10f), 0f, true))
            {
                TrapPlate(nx, ny, wx, wy, u, lamp, vi.Mix(new Rgba(0.2f, 0.12f, 0.4f), 0.25f));
                MsThingEnd();
            }
            float x0 = c.X - hx, y0 = c.Y - hy, x1 = c.X + hx, y1 = c.Y + hy;
            WFill(x0, y0, x1, y1, vi.WithAlpha(0.06f));
            for (int i = 0; i < nw; i++)  // a soft shadow in the dip
                if (RoomTraps.InRect(c, wellAt[i], hx, hy))
                    Circle(wellAt[i], SlowSagR * 0.6f, vi.WithAlpha(0.16f), 16);
            float drift = (t * 0.5f) % 1f, g = 1f - drift;  // the slow pull inward
            WRect(c.X - hx * g, c.Y - hy * g, c.X + hx * g, c.Y + hy * g, 1.4f, vi.WithAlpha(0.4f * drift * g), false);
            SlowNet(c, hx, hy, wx * 0.5f, wy * 0.5f, nw, t);
            float k = Mathf.Clamp(Mathf.Min(hx, hy) / 62f, 0.6f, 1.1f), inset = 7.6f * k;
            for (int s = 0; s < 4; s++)
            {
                float sx = s % 2 == 0 ? 1f : -1f, sy = s < 2 ? 1f : -1f, bob = Mathf.Sin(t * 2.2f + s * 1.6f);
                V2 at = c + new V2(sx * (hx - inset), sy * (hy - inset));
                PvBodyShadow(at, 7f * k);
                if (!TrapThing("SlowField", at, 0f, k, vi, 26f, (int)(bob * 6f) + 8))
                    continue;
                BmHang("corner", BmBone.Root);
                bmHot = vi.Mix(Rgba.White, 0.30f + 0.12f * bob);
                BmHang("orb", BmBone.Root.Turn(V3(0f, 0f, 9.4f), 0.25f * bob, t * 1.3f + s, 0f, V3(0f, 0f, 0.9f * bob)), 0.2f);
                bmHot = default(Rgba);
                MsThingEnd();
            }
            return true;
        }

        /// The net: a line every half square, tied to the rim, slung 8 px over the plate and dragged down to the floor round each player.
        void SlowNet(V2 c, float hx, float hy, float dx, float dy, int nw, float t)
        {
            var vi = RoomTrapViolet.Mix(Rgba.White, 0.18f);
            PvFloor();  // (under every body: where one stands, it has sunk to the floor)
            for (int axis = 0; axis < 2; axis++)
            {
                float half = axis == 0 ? hx : hy, reach = axis == 0 ? hy : hx, step = axis == 0 ? dx : dy;
                int n = Mathf.RoundToInt(2f * half / step), steps = Mathf.Max(6, Mathf.CeilToInt(reach / 5f));
                for (int k = 1; k < n; k++)
                {
                    float u = -half + k * step, prevA = 0f;
                    Vector3 prev = Vector3.zero;
                    for (int s = 0; s <= steps; s++)
                    {
                        float a = reach * (2f * s / steps - 1f);
                        V2 q = c + (axis == 0 ? new V2(u, a) : new V2(a, u)), at = SagPoint(c, hx, hy, q, nw, out float sag);
                        float tied = Mathf.Clamp01(Mathf.Min(reach - Mathf.Abs(a), half - Mathf.Abs(u)) / 16f);
                        float z = 3.2f + (4.8f + 0.9f * Mathf.Sin(t * 1.7f + (q.X + q.Y) * 0.045f)) * tied;
                        Vector3 w = EfV(at, z * (1f - 0.9f * sag));
                        float ink = (k % 2 == 0 ? 0.55f : 0.30f) + 0.42f * sag;
                        if (s > 0)
                        {
                            Vector3 h = EfAcross(w - prev) * (k % 2 == 0 ? 0.8f : 0.6f);
                            EfStroke(EfCam(prev), EfCam(w), h, h, vi.WithAlpha(prevA), vi.WithAlpha(ink));
                        }
                        prev = w; prevA = ink;
                    }
                }
            }
        }

        // --- The set laser ---------------------------------------------------------------------------------------------------

        /// A set laser on its posts, `pulse` its beam's; false: draw it flat.
        bool PvLaserTrap(RoomTrap tr, TrapBeam b, float t, int i, float pulse)
        {
            V2 d = b.B - b.A;
            float len = d.Length;
            if (len < 2f * LaserMuzzle || !AbThing("LaserPost"))
                return false;
            d = d / len;
            float blink = b.Warm > 0f && Mathf.Sin(t * (20f + 40f * b.Warm)) > 0f ? 0.35f + 0.5f * b.Warm : 0f;
            float power = b.Live ? 1f : Mathf.Max(blink, 1f - b.Since / BeamCollapse);
            var hot = new Rgba(0.36f, 0.06f, 0.08f).Mix(LaserRed, Mathf.Clamp01(power * 1.6f));
            int state = (int)(Mathf.Clamp01(power) * 20f);
            if (tr.Motion == CellLayout.LaserSweep)
            {
                V2 n = new V2(d.Y, -d.X) * tr.Amount;
                LaserRail(tr.Pos, n); LaserRail(tr.To, n);
            }
            if (tr.Motion == CellLayout.LaserSpin)
            {
                V2 hub = (b.A + b.B) * 0.5f;
                LaserArm(hub, d, len * 0.5f - 6f); LaserArm(hub, d * -1f, len * 0.5f - 6f);
                PvBodyShadow(hub, 17f);
                if (TrapThing("LaserPost", hub, d.Angle, 1f, LaserRed.WithAlpha(0.5f), 34f, state))
                {
                    BmHang("hub", BmBone.Root);
                    bmHot = hot;
                    BmHang("hubring", BmBone.Root, 0.3f);
                    bmHot = default(Rgba);
                    MsThingEnd();
                }
            }
            LaserPost(b.A, d, hot, state, power); LaserPost(b.B, d * -1f, hot, state, power);
            if (b.Live)
            {
                LaserFloor(b, b.Half * 3.2f, LaserRed.WithAlpha(0.42f * pulse));  // (its light on the floor, where it hurts)
                LaserAir(b, b.Half * 3f, LaserRed.WithAlpha(0.42f * pulse), b.Half * 0.95f, LaserRed.WithAlpha(0.9f * pulse), b.Half * 0.42f, new Rgba(1f, 0.92f, 0.94f, 0.95f));
                return true;
            }
            if (b.Warm > 0f)
                ZnWarnLine(b.A, b.B, Mathf.Max(4f, b.Half), b.Warm, ZnLate(b.Warm), t);
            else
                Line(b.A, b.B, 1.5f, LaserRed.WithAlpha(0.13f));  // the ghost of its path while it's off
            if (b.Since < BeamCollapse)
            {
                float k = 1f - b.Since / BeamCollapse;
                LaserAir(b, b.Half * 2f * k, LaserRed.WithAlpha(0.4f * k), b.Half * 0.95f * k, LaserRed.WithAlpha(0.8f * k), b.Half * 0.42f * k, new Rgba(1f, 0.92f, 0.94f, k));
            }
            else if (b.Warm > 0f && Mathf.Sin(t * 47f + i * 2.3f) + Mathf.Sin(t * 29f + i * 1.1f) > 1.6f - 2.6f * b.Warm)  // (as DrawLaserBeam flickers)
                LaserAir(b, b.Half * 1.6f * b.Warm, LaserRed.WithAlpha(0.3f * b.Warm), 0.6f + 0.8f * b.Warm, LaserRed.WithAlpha(0.6f * b.Warm), 0.6f + 0.4f * b.Warm, new Rgba(1f, 0.85f, 0.88f, 0.4f + 0.5f * b.Warm));
            return true;
        }

        void LaserPost(V2 at, V2 to, Rgba hot, int state, float power)
        {
            PvBodyShadow(at, 11f);
            if (!TrapThing("LaserPost", at, to.Angle, 1f, LaserRed.WithAlpha(0.6f), 30f, state))
                return;
            BmHang("base", BmBone.Root);
            BmHang("head", BmBone.Root, 0.2f);
            bmHot = hot;
            BmHang("ring", BmBone.Root, 0.3f);
            bmHot = hot.Mix(Rgba.White, 0.55f * power);
            BmHang("lens", BmBone.Root, 0.4f);
            bmHot = default(Rgba);
            MsThingEnd();
        }

        /// A sweeping post's rail, from where it starts, `run` long.
        void LaserRail(V2 from, V2 run)
        {
            float len = run.Length;
            if (len < 1f || !TrapThing("LaserPost", from + run * 0.5f, run.Angle, 1f, LaserRed.WithAlpha(0.25f), 40f, 0, 0f, true))
                return;
            LaserPieces("track", -0.5f * len - 13f, len + 26f, 0.5f);
            BmHang("stop", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(-0.5f * len - 13f, 0f, 0f)), 0.2f);
            BmHang("stop", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0.5f * len + 13f, 0f, 0f)), 0.2f);
            MsThingEnd();
        }

        /// A spinning laser's arm, from the hub out to a post.
        void LaserArm(V2 hub, V2 to, float len)
        {
            if (len < 20f || !TrapThing("LaserPost", hub, to.Angle, 1f, LaserRed.WithAlpha(0.25f), 60f, 0, 0f, true))
                return;
            LaserPieces("arm", 14f, len - 14f, 0f);
            MsThingEnd();
        }

        /// 50 px pieces end to end along x, stretched to fill `len` from `x`; `mid`: where along one its 0 is.
        void LaserPieces(string group, float x, float len, float mid)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 50f));
            for (int i = 0; i < n; i++)
                BmHang(group, BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(x + (i + mid) * len / n, 0f, 0f)), 0f, 1f, len / n / 50f);
        }

        /// The beam from muzzle to muzzle, a piece at a time, each as deep as it lies: a soft glow `h0` either side of its line, its body `h1`, its core `h2`.
        void LaserAir(TrapBeam b, float h0, Rgba c0, float h1, Rgba c1, float h2, Rgba c2)
        {
            V2 d = b.B - b.A;
            float len = d.Length, s0 = LaserMuzzle / len;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 22f), 10, 40);
            Vector3 up = EfAcross(EfV(d, 0f)), p = Vector3.zero;
            float wp = 0f;
            Color none = EfInk(c0.WithAlpha(0f)), was = none, body = EfInk(c1), rim = EfInk(c1.WithAlpha(c1.A * 0.35f));
            for (int k = 0; k <= n; k++)
            {
                float s = s0 + (1f - 2f * s0) * k / n, w = Mathf.Max(0.4f, Lasers.Taper(s));
                V2 at = b.A + d * s;
                Vector3 q = EfCam(EfV(at, LaserZ));
                Color glow = EfInk(c0.WithAlpha(c0.A * Mathf.Min(1f, Mathf.Min(k, n - k) * 0.4f)));  // (gone at the muzzles)
                if (k > 0)
                {
                    EfSolidAt(at - d * ((1f - 2f * s0) * 0.5f / n));
                    LaserSoft(p, q, up * (h0 * wp), up * (h0 * w), was, glow, none);
                    LaserSoft(p, q, up * (h1 * wp), up * (h1 * w), body, body, rim);
                    EfStroke(p, q, up * (h2 * wp), up * (h2 * w), c2, c2);
                    EfSolidDone();
                }
                p = q; wp = w; was = glow;
            }
        }

        /// A piece of a glow in the camera's space, `a` to `b` along its line, `edge` either side.
        void LaserSoft(Vector3 p, Vector3 q, Vector3 hp, Vector3 hq, Color a, Color b, Color edge)
        {
            EfQuadCam(p + hp, q + hq, q, p, edge, edge, b, a);
            EfQuadCam(p, q, q - hq, p - hp, a, b, edge, edge);
        }

        /// Its light on the floor: strongest right under it, gone `half` to either side.
        void LaserFloor(TrapBeam b, float half, Rgba col)
        {
            V2 d = b.B - b.A, n = d.Normalized().Orthogonal(), p = b.A;
            var none = col.WithAlpha(0f);
            const int steps = 16;
            float wp = 0f;
            for (int k = 1; k <= steps; k++)
            {
                float w = half * Lasers.Taper(k / (float)steps);
                V2 q = b.A + d * (k / (float)steps);
                VQuad(p + n * wp, none, q + n * w, none, q, col, p, col);
                VQuad(p, col, q, col, q - n * w, none, p - n * wp, none);
                p = q; wp = w;
            }
        }

        // --- The trapdoor ----------------------------------------------------------------------------------------------------

        struct TrapdoorOpen { public V2 Pos; public float HX, HY, Open; }
        readonly List<TrapdoorOpen> trapdoorsOpen = new List<TrapdoorOpen>();  // those not shut, this frame: no shadow falls on one that's open far enough (PvOffHoles), a body falls down it
        readonly Dictionary<long, PitGroup> trapdoorHoles = new Dictionary<long, PitGroup>();  // each one's hole, by place (TrapdoorKey)

        PitGroup TrapdoorHole(V2 c, float hx, float hy)
        {
            long key = TrapdoorKey(c);
            if (trapdoorHoles.TryGetValue(key, out var g) && g.Box.HW == hx && g.Box.HH == hy)
                return g;
            var box = World.Box(c.X - hx, c.Y - hy, c.X + hx, c.Y + hy);
            return trapdoorHoles[key] = new PitGroup { Pits = new int[0], In = new[] { box }, Box = box, Rect = true };
        }

        /// A trapdoor `open` this far (over 0), in the 3D view: a pit's own shaft (ThreeD/ThreeDPits.cs), its leaves hanging in it. False: draw it flat.
        bool PvTrapdoorOpen(V2 c, float hx, float hy, float open, float t)
        {
            if (!Pv3D)
                return false;
            var g = TrapdoorHole(c, hx, hy);
            TdPitShaft(g, t);
            var st = arNow != null && ArFxOn ? ArStageAt(c.X, c.Y, true) : new ArStage { Kind = ArKind.Made, Dim = 1f };
            float near = pvCam.x > c.X ? 1f : -1f;
            HoleLeaf(-near, c, hx, hy, open, st);  // (the far one first)
            HoleLeaf(near, c, hx, hy, open, st);
            PvHoleEnd();
            TdPitLip(g.Shaft, open);
            trapdoorsOpen.Add(new TrapdoorOpen { Pos = c, HX = hx, HY = hy, Open = open });
            return true;
        }

        /// A leaf hanging from the hinge on side `s` (-1 left, 1 right), swung down: the piece of floor it was cut from on top, as it lies there, a steel
        /// tray under it, gold along its free end.
        void HoleLeaf(float s, V2 c, float hx, float hy, float open, in ArStage st)
        {
            float a = open * 1.32f, along = Mathf.Cos(a), drop = Mathf.Sin(a), w = hx - 0.8f, half = hy - 0.8f;
            Vector3 hinge = V3(c.X + s * hx, c.Y, 0f), way = V3(-s * along, 0f, -drop), up = V3(-s * drop, 0f, along);
            System.Func<float, float, float, Vector3> at = (u, v, h) => { var p = hinge + way * u + V3(0f, v, 0f) + up * h; return PvToCam(p.x, p.y, p.z); };  // (u from the hinge, v along it)
            System.Action<float, float, float, float, float, float, Color> put = (u0, u1, v0, v1, h0, h1, col) => ArTri2(at(u0, v0, h0), at(u1, v0, h0), at(u1, v1, h1), at(u0, v1, h1), col);
            Color steel = TrapdoorLeaf.Mix(PitStoneHi, 0.16f).ToColor(), dark = TrapdoorLeaf.Mix(PitVoid, 0.55f).ToColor(), rim = TrapdoorLeaf.Mix(RoomTrapSteel, 0.45f).ToColor();
            if (Vector3.Dot(pvCam - hinge, up) <= 0f)  // from under it: the tray
            {
                put(0f, w, -half, half, -TrapdoorThick, -TrapdoorThick, dark);
                for (int k = 0; k < 2; k++)
                    put(5f, w - 5f, -half + 4f + k * half, -4f + k * half, -TrapdoorThick, -TrapdoorThick, steel);
                return;
            }
            // its edges, under the floor that lies on it
            for (int e = -1; e <= 1; e += 2)
                if ((pvCam.y - (c.Y + e * half)) * e > 0f)
                    put(0f, w, e * half, e * half, 0f, -TrapdoorThick, dark);
            if (Vector3.Dot(pvCam - (hinge + way * w), way) > 0f)
            {
                ArTri2(at(w, -half, 0f), at(w, half, 0f), at(w, half, -TrapdoorThick), at(w, -half, -TrapdoorThick), rim);
                ArTri2(at(w, -half, -1.2f), at(w, half, -1.2f), at(w, half, -2.6f), at(w, -half, -2.6f), PitGold.ToColor().WithAlpha(0.7f));
            }
            // the floor on it, darker as it turns from the light and the further down it hangs
            float lit = Mathf.Lerp(1f, s > 0f ? 0.62f : 0.82f, drop);
            if (st.Kind == ArKind.Made && ArOwn)
            {
                put(0f, w, -half, half, 0f, 0f, dark);
                arDim = st.Dim * lit;
                LeafFloor(s, c, hx, w, half, at);
                arDim = 1f;
            }
            else
            {
                bool holo = st.Kind == ArKind.Holo || st.Kind == ArKind.Torn;
                Color floor = holo ? new Color(0.03f, 0.05f, 0.072f) : st.Kind == ArKind.Clay ? PitClay : LeafPlain, line = holo ? ArGlass.WithAlpha(0.4f) : Ink.ToColor().WithAlpha(0.22f);
                put(0f, w, -half, half, 0f, 0f, new Color(floor.r * lit, floor.g * lit, floor.b * lit, 1f));
                for (float v = 0f; v <= half; v += RoomTraps.Tile)  // (the floor's lines, across it from the hinge)
                    for (int e = -1; e <= (v > 0f ? 1 : -1); e += 2)
                        put(0f, w, e * v - 0.7f, e * v + 0.7f, 0f, 0f, line);
            }
            Color gone = new Color(0f, 0f, 0f, 0f), low = new Color(0f, 0f, 0f, 1f - PitLit(w * drop));
            Vector3 p0 = at(0f, -half, 0f), p1 = at(0f, half, 0f), q0 = at(w, -half, 0f), q1 = at(w, half, 0f);
            glCur = gone; PvVtx(p0); glCur = low; PvVtx(q0); PvVtx(q1);
            glCur = gone; PvVtx(p0); glCur = low; PvVtx(q1); glCur = gone; PvVtx(p1);
            put(w - 1.6f, w, -half, half, 0f, 0f, PitGold.ToColor().WithAlpha(0.55f * open));  // its free end
            for (int e = -1; e <= 1; e += 2)  // the hinge's knuckles
                put(0f, 3.4f, e * hy * 0.5f - 6f, e * hy * 0.5f + 6f, 0f, 0f, rim);
        }
        static readonly Color LeafPlain = new Color(0.105f, 0.140f, 0.195f, 1f);  // the plain arena's floor

        /// The slabs of a boss's own floor that lie on a leaf, turned down with it.
        void LeafFloor(float s, V2 c, float hx, float w, float half, System.Func<float, float, float, Vector3> at)
        {
            float edge = c.X + s * hx, x0 = s < 0f ? edge : edge - w, x1 = s < 0f ? edge + w : edge, y0 = c.Y - half, y1 = c.Y + half;
            foreach (var slab in arSlabs.Values)
            {
                if (slab == null || !slab.Lit && !slab.Draft)
                    continue;
                foreach (var q in slab.Quads)
                {
                    float ax = Mathf.Max(q.A.x, x0), bx = Mathf.Min(q.B.x, x1), ay = Mathf.Max(q.D.y, y0), by = Mathf.Min(q.A.y, y1), wide = q.B.x - q.A.x, high = q.A.y - q.D.y;
                    if (bx - ax < 0.1f || by - ay < 0.1f)
                        continue;
                    var r = ArStretchOf(ArBandOf(q, (q.A.y - by) / high, (q.A.y - ay) / high, 0f), (ax - q.A.x) / wide, (bx - q.A.x) / wide);
                    float ua = Mathf.Abs(ax - edge), ub = Mathf.Abs(bx - edge);
                    ArPut(r, at(ua, by - c.Y, 0f), at(ub, by - c.Y, 0f), at(ub, ay - c.Y, 0f), at(ua, ay - c.Y, 0f));
                }
            }
        }
    }
}
