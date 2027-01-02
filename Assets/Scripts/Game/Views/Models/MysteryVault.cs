using UnityEngine;

namespace Arena
{
    /// A mystery door (MysteryDoorLook.cs) in the 3D view (owner's pick, Dec 27 2026, "Holo vault"; Docs/MysteryDoors.md "3D model"): a bank's vault in
    /// light, made in Blender (Tools/Blender/mystery_door.py). It has the look of the hologram the arena begins in (Views/Arena/ArenaGlitch.cs): dark glass,
    /// lit edges, scan lines running up it, a bar rolling, rows torn out; in the door's violet (lime once saved) with a cyan fringe.
    ///   sealed   the wheel rocks on its lock; the tier's lamps are on both posts and along the lid, a "?" on the lock and on the lid
    ///   opening  the wheel spins, the bolts pull back, the lock goes in, the leaves slide into the wall, and the frame sinks into the floor (0.7 s)
    /// Its frame: x out of the face toward the camera, y along the wall, z up. Without the model: the plain blocks of MysteryDoorModel.cs.
    public partial class ArenaApp
    {
        const int VaultThings = 61000000;  // (their ids for MsThingBegin, past the machines': + a number from where it is)

        Rgba mvInk, mvTier;
        int mvPips;
        bool mvRed;  // a red door (MysteryDoor.Red): its "?" and the lens behind it are red
        float mvT, mvAge, mvGlow;
        bool mvReady;

        /// Its model read before the first door is seen (DrawMysteryDoors, each frame).
        void VaultReady()
        {
            if (mvReady || !Pv3D || !AbilityBlender)
                return;
            mvReady = true;
            BmModel.Ready("MysteryVault");
        }

        /// The way through the opening from `a` to `b` seconds, 0 to 1 (sealed: 0).
        float MvK(float a, float b) => mvAge < 0f ? 0f : Mathf.Clamp01((mvAge - a) / (b - a));
        static float MvIn(float k) => k * k * k;
        static float MvOut(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        /// The door, from DrawMysteryDoor (its arguments); false: not in this view.
        bool PvMysteryVault(MysteryDoor d, float t, float seed, float age)
        {
            if (!AbThing("MysteryVault"))
                return false;
            V2 across = MvBegin(d, t, seed, age);
            MvFloorLight(d.Pos, across);
            if (MvThing(d.Pos, across, -84f * MvIn(MvK(0.46f, 0.7f)), 1f - MvK(0.6f, 0.7f)))  // (the frame goes into the floor last)
            {
                if (BmAb("MysteryVault"))
                    MvVault();
                MsThingEnd();
            }
            MvStatic(d.Pos, across, 21f);
            return true;
        }

        /// Its colours and its light now; the way out of the face toward the camera.
        V2 MvBegin(MysteryDoor d, float t, float seed, float age)
        {
            V2 across = d.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            if ((pvCam.x - d.X) * across.X + (pvCam.y - d.Y) * across.Y < 0f)
                across = across * -1f;
            mvT = FxCalm ? 0f : t + seed; mvAge = age;
            mvInk = d.Saver != 0 ? MysterySaved : MysteryHolo; mvTier = MysteryTierInk(d.Tier); mvPips = MysteryPips(d.Tier); mvRed = d.Red;
            if (age >= 0f)
                mvGlow = 1f + 0.8f * Mathf.Sin(Mathf.PI * MvK(0f, 0.3f)) - MvK(0.35f, 0.7f);
            else if (FxCalm)
                mvGlow = 0.95f;
            else  // (a shimmer, now and then a sag, as the arena's walls: ArPutHolo)
            {
                float sag = ArBeat(d.X, d.Y, 1.7f, 95, out float u);
                mvGlow = (0.9f + 0.1f * Mathf.Sin(t * 5f + seed)) * (sag < 0.12f ? 1f - 0.45f * ArSmooth(0f, 0.15f, u) * (1f - ArSmooth(0.6f, 0.8f, u)) : 1f);
            }
            return across;
        }

        void MvFloorLight(V2 c, V2 across)
        {
            PvFloor();
            for (int s = -1; s <= 1; s += 2)
                if (MvInside(c + across * (s * 60f)))
                    FanGradient(c + across * (s * 14f), 165f, mvInk.WithAlpha(0.3f * mvGlow), mvInk.WithAlpha(0f), 20, (across * s).Angle - Mathf.PI / 2f, Mathf.PI);
        }

        /// On the map's floor, not the dark outside (World.AreaAt gives a spot outside them all the nearest area)?
        bool MvInside(V2 p)
        {
            foreach (var a in game.CurrentWorld.Areas)
                if (a.Contains(p))
                    return true;
            return false;
        }

        /// Start its model, `sink` from the floor (below 0: into it); true: hang its groups, then MsThingEnd.
        bool MvThing(V2 c, V2 across, float sink, float alpha) => MsThingBegin(VaultThings + ((int)c.X * 3 + (int)c.Y * 7 & 0xffff), c, across.Angle, 1f,
            mvInk.Mix(Rgba.White, 0.15f).WithAlpha(0.95f), 78f, (int)(game.AnimT * 60f) & 0xffff, alpha, 0f, sink);

        /// Its ink `k` bright: dark at 0, its own at 1, whiter past it.
        Rgba MvLight(float k) => mvInk.Mix(MysteryDark, Mathf.Clamp01(1f - k)).Mix(Rgba.White, Mathf.Clamp01(k - 1f) * 0.8f);

        /// A group of a model made of light, up to three (mystery_door.py): its glass, its faint lines, its bright ones (in bmHot when it is set).
        void MvHang(string group, BmBone b, float bias = 0f, float scale = 1f, float sx = 1f)
        {
            var own = bmHot;
            float on = Mathf.Clamp01(mvGlow);
            if (bmM.Has(group + "0"))
            {
                bmHot = new Rgba(0.03f, 0.05f, 0.15f).Mix(mvInk, 0.13f * (0.5f + 0.5f * on)).WithAlpha(0.8f);
                BmHang(group + "0", b, bias, scale, sx);
            }
            if (bmM.Has(group + "1"))
            {
                bmHot = new Rgba(0.06f, 0.05f, 0.13f).Mix(mvInk, 0.58f * on);
                BmHang(group + "1", b, bias, scale, sx);
            }
            bmHot = own.A > 0f ? own : MvLight(0.95f * on);
            if (bmM.Has(group))
                BmHang(group, b, bias, scale, sx);
            bmHot = own;
        }

        /// The same in a light of its own.
        void MvHangLit(string group, BmBone b, Rgba ink, float bias = 0f, float scale = 1f)
        {
            bmHot = ink;
            MvHang(group, b, bias, scale);
            bmHot = default(Rgba);
        }

        /// At `at` on one side (1, -1: turned half round) of the wall or of the seam.
        static BmBone MvSide(int s, Vector3 at) => new BmBone { O = at, X = V3(s, 0f, 0f), Y = V3(0f, s, 0f), Z = Vector3.forward };

        /// The vault, its pose from mvAge.
        void MvVault()
        {
            MvHang("frame", BmBone.Root);
            float lit = 1f - MvK(0.34f, 0.44f);
            if (lit > 0.02f)
                MvHangLit("light", BmBone.Root, MvLight(mvGlow * lit));
            float slide = 86f * MvIn(MvK(0.34f, 0.68f)), thin = 1f - 0.24f * MvK(0.3f, 0.4f);  // (the leaves, and how thin they are to clear the frame)
            float back = 27f * MvOut(MvK(0.1f, 0.26f)), into = 16f * MvIn(MvK(0.24f, 0.36f));   // (the bolts back, the lock into the leaves)
            float turn = mvAge < 0f ? 0.25f * Mathf.Sin(mvT * 0.7f) : 5.5f * MvOut(MvK(0f, 0.28f));
            for (int s = -1; s <= 1; s += 2)
            {
                MvHang("leaf", MvSide(s, V3(0f, s * slide, 0f)), 0f, 1f, thin);
                if (slide < 50f)
                    for (int f = -1; f <= 1; f += 2)
                        for (int i = 0; i < 3; i++)
                            MvHang("bolt", MvSide(s, V3(f * 11.6f * thin, s * (33f - back + slide), 18.5f + 14.8f * i)));
            }
            if (into < 15.5f)
                for (int f = -1; f <= 1; f += 2)
                {
                    var hub = MvSide(f, V3(-f * into, 0f, 33.4f));
                    MvHang("hub", hub);
                    MvHangLit("groove", hub, MvLight(mvGlow));
                    MvHangLit("lens", hub, mvRed ? MysteryDark : MvLight(0.72f * mvGlow));  // (dark behind a red "?", so it reads)
                    MvMark("mark", hub, 0.5f);
                    MvHang("wheel", hub.Turn(Vector3.zero, 0f, 0f, turn));
                }
            if (Mystery.Tiers)
            {
                MvLamps(V3(22.3f, 91.5f, 20f), V3(0f, 0f, 17f), Vector3.right, 1.1f);
                MvLamps(V3(0f, 40f, 74f), V3(0f, 12.5f, 0f), Vector3.forward, 0.95f);
            }
            MvLidMark(77f);
        }

        /// The tier's three lamps along `step` from `at`, as many lit as its number, on both sides of the door; `look`: which way they face.
        void MvLamps(Vector3 at, Vector3 step, Vector3 look, float size)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = at + step * j;
                    p.y *= s;
                    var b = BmBone.Along(p, look, look.z > 0.5f ? Vector3.right : Vector3.forward);
                    MvHang("seat", b, 0.4f, size);
                    MvHangLit("pip", b, j < mvPips && mvGlow > 0.3f ? mvTier : new Rgba(0.16f, 0.13f, 0.2f), 0.8f, size);
                }
        }

        /// A "?" of its model, white; red on a red door.
        void MvMark(string group, BmBone b, float bias, float scale = 1f)
        {
            var tint = mTintCol;
            float was = mTintA;
            if (mvRed) { mTintCol = MysteryRed; mTintA = 1f; }
            BmHang(group, b, bias, scale);
            mTintCol = tint; mTintA = was;
        }

        /// The "?" on its lid at `z`, upright on the screen whichever way the wall runs.
        void MvLidMark(float z, float size = 1f, float x = 0f)
        {
            if (size < 0.02f)
                return;
            float fx = pvFwd.x * mDir.X + pvFwd.y * mDir.Y, fy = pvFwd.x * mSide.X + pvFwd.y * mSide.Y;
            var up = Mathf.Abs(fx) >= Mathf.Abs(fy) ? V3(Mathf.Sign(fx), 0f, 0f) : V3(0f, Mathf.Sign(fy), 0f);
            MvMark("topmark", BmBone.Along(V3(x, 0f, z), Vector3.forward, up), 0.8f, 1.15f * size);
        }

        /// The bad signal over its face, `x` out from its middle, as over the arena's walls (ArPutHolo): scan lines running up it, a bar rolling, rows
        /// torn out in cyan and pink. Still under Reduced effects.
        void MvStatic(V2 c, V2 across, float x)
        {
            float on = Mathf.Clamp01(mvGlow) * (1f - MvK(0.12f, 0.3f)), t = FxCalm ? 0f : Time.time, top = PvWallH - 2f;
            if (on < 0.03f || (pvCam.x - c.X) * across.X + (pvCam.y - c.Y) * across.Y < 20f || PvOffScreen(c.X - 110f, c.Y - 110f, 0f, c.X + 110f, c.Y + 110f, PvWallH))
                return;
            GtGroup(c + across * 26f);
            V2 o = c + across * x, along = across.Orthogonal();
            for (float z = Mathf.Repeat(t * 9f, 6f) - 6f; z < top; z += 6f)
                if (z > -1f)
                    MvBand(o, along, -93f, 93f, z, z + 1.7f, mvInk.WithAlpha(0.22f * on));
            bool was = ArGlow();
            MvBand(o, along, -93f, 93f, top - 5.2f, top - 3f, ArGlass.ToRgba(0.34f * on));
            float bar = Mathf.Repeat(t * 46f, 150f);
            if (bar < top + 14f && !FxCalm)
                MvBand(o, along, -93f, 93f, bar - 14f, bar, mvInk.WithAlpha(0.17f * on));
            bool opens = mvAge >= 0f;
            for (int k = 0; k < (FxCalm ? 0 : opens ? 7 : 3); k++)
            {
                float d = ArBeat(c.X + k * 230f, c.Y, opens ? 9f : 1.9f, 99 + k, out float u), bright = ArBeat(c.X, k * 41f, 9f, 131, out _);
                if (d > (opens ? 0.8f : 0.4f) || u > 0.5f)
                    continue;
                float y0 = -90f + 130f * ArDice(d * 900f, k, 7), y1 = Mathf.Min(85f, y0 + 26f + 70f * ArDice(d * 700f, k, 9)), z = 5f + 52f * ArDice(d * 500f, k, 11);
                MvBand(o, along, y0, y1, z + 3f, z + 6.5f, ArGlass.ToRgba((0.14f + 0.4f * bright) * on));
                MvBand(o, along, y0 + 7f, y1 + 7f, z, z + 3f, ArFringe.ToRgba((0.12f + 0.3f * bright) * on));
            }
            pvGlowNow = was;
            PvFloor();
        }

        /// A strip of light standing on the door's face, y0 to y1 along it, z0 to z1 up.
        void MvBand(V2 o, V2 along, float y0, float y1, float z0, float z1, Rgba ink)
        {
            z0 = Mathf.Max(0f, z0); z1 = Mathf.Min(PvWallH - 2f, z1);
            if (z1 > z0)
                PvWallQuad(o + along * y0, o + along * y1, z0, z1, ink.ToColor());
        }
    }
}
