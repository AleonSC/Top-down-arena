using UnityEngine;

namespace Arena
{
    /// The map turrets (RoomTrapLook.cs) as real models in the camera views (Docs/Views.md step 4); Top-down is never touched (every call is a no-op
    /// there). In the 3D view they are made in Blender (Tools/Blender/traps.py; `BmFloorTurret`, `BmWallTurret`), behind the abilities' switch:
    ///   free-standing  a bolted plate with four claws, a yoke, and the gun house in it turning with its aim: a red hood, a shell drum, a sight, twin barrels
    ///   in a wall      a bolted plate with hazard ticks, a dome split by a slot, and the mantlet riding the slot with the sight and the twin barrels
    ///   Both: each shot kicks one barrel back, the other the next (`TurretShotAgo`); the steel splits as they wear down and the plate hangs loose; empty, the
    ///   lights go out and the guns sink.
    /// Switched off (or in first person) they are the ones built in code from the solids (Solids.cs):
    ///   free-standing  a dark plate on four glowing feet, a column, and a head that turns with its aim: a sensor eye and twin
    ///                  barrels at shot height (PvTurretGunZ)
    ///   in a wall      a mounting plate on the wall's face with glowing edges and hazard ticks, a half dome bulging out of it
    ///                  with a glowing rim, the eye and twin barrels turning in its arc
    ///   Both: whitened by a hit, glowing hot and smoking as they wear down, dark with the eye out when empty. Their laser
    ///   pointer runs at barrel height (PvRaise) and their bars stand over them (PvStandSprite), from RoomTrapLook.cs.
    public partial class ArenaApp
    {
        const float PvTurretGunZ = 20f;  // the barrels' height (a shot's chest height, PvShotLift, and a little)
        const float PvTurretBarsZ = 54f;  // where its health and ammo bars stand (over the head or the plate)
        static readonly Rgba TurretBody = new Rgba(0.16f, 0.1f, 0.12f), TurretMetal = new Rgba(0.42f, 0.4f, 0.46f), TurretDome = new Rgba(0.32f, 0.08f, 0.11f);

        /// A free-standing map turret at `c` aiming along `dir`, from DrawTrapTurret: true when drawn (its flat body left out).
        bool PvTrapTurretModel(V2 home, V2 c, V2 dir, float hit, float hp, int ammo, float t)
        {
            if (AbThing("FloorTurret"))
            {
                BmFloorTurret(home, c, dir, hit, hp, ammo, t);
                return true;
            }
            if (!pvProject || !PvModelBegin(c))
                return false;
            Circle(c, 21f, new Rgba(0f, 0f, 0f, 0.35f), 20);  // its shadow
            TurretLook(c, new V2(1f, 0f), new V2(0f, 1f), hit, hp, ammo, t, out Rgba red, out Rgba body, out Rgba eye);
            bool cast = MsCastBegin(red);
            M3Cyl(0f, 0f, 0f, 20f, 18f, 3f, 16, body);  // the plate
            for (int k = 0; k < 8; k++)  // its glowing rim
            {
                float a0 = MathX.Tau * k / 8f, a1 = MathX.Tau * (k + 1) / 8f;
                M3Glow(new Vector3(Mathf.Cos(a0) * 18.5f, Mathf.Sin(a0) * 18.5f, 3f), new Vector3(Mathf.Cos(a1) * 18.5f, Mathf.Sin(a1) * 18.5f, 3f), 0.7f, red);
            }
            for (int k = 0; k < 4; k++)  // four feet
            {
                float a = MathX.Tau / 8f + k * MathX.Tau / 4f;
                float fx = Mathf.Cos(a) * 17f, fy = Mathf.Sin(a) * 17f;
                M3Box(fx, fy, 2.5f, 4f, 4f, 2.5f, body.Mix(red, 0.15f));
                M3Glow(new Vector3(fx - 3.5f, fy, 5.2f), new Vector3(fx + 3.5f, fy, 5.2f), 0.5f, red);
            }
            M3Cyl(0f, 0f, 3f, 7f, 6f, 10f, 10, TurretMetal.Mix(body, 0.5f));  // the column
            Vector3 ax = new Vector3(dir.X, dir.Y, 0f), ay = new Vector3(-dir.Y, dir.X, 0f);
            TurretHead(ax, ay, new Vector3(0f, 0f, PvTurretGunZ), 7.5f, 7f, 4.5f, FreeBarrel, body, red, eye);
            MsCastEnd(cast, c);
            PvModelEnd();
            TurretSmoke(c, hp, 34f, t);
            return true;
        }

        /// A map turret in its wall (from DrawEmbrasureTurret): `c` the dome's middle on the wall face, `n` out of the wall,
        /// `dir` its aim; true when drawn (its flat body left out).
        bool PvEmbrasureModel(V2 home, V2 c, V2 n, V2 dir, float hit, float hp, int ammo, float t)
        {
            if (AbThing("WallTurret"))
            {
                BmWallTurret(home, c, n, dir, hit, hp, ammo, t);
                return true;
            }
            if (!pvProject || !PvModelBegin(c + n * (EmbR * 0.5f)))  // (sorted a little out from the wall: in front of it when it faces you)
                return false;
            Circle(c + n * 9f, 14f, new Rgba(0f, 0f, 0f, 0.3f), 16);  // its shadow at the wall's foot
            var tg = new V2(-n.Y, n.X);
            TurretLook(c, n, tg, hit, hp, ammo, t, out Rgba red, out Rgba body, out Rgba eye);
            bool cast = MsCastBegin(red);
            const float plateZ = 46f, domeR = 17f;
            M3Box(1.5f, 0f, plateZ * 0.5f, 1.5f, EmbHalf, plateZ * 0.5f, body);  // the mounting plate
            M3Glow(new Vector3(3.3f, -EmbHalf, plateZ - 1f), new Vector3(3.3f, EmbHalf, plateZ - 1f), 0.7f, red);
            M3Glow(new Vector3(3.3f, -EmbHalf, 1.5f), new Vector3(3.3f, EmbHalf, 1.5f), 0.7f, red);
            for (int k = -3; k <= 3; k++)  // hazard ticks along its top
                if (k != 0)
                    M3Glow(new Vector3(3.3f, k * 6.5f - 1.5f, plateZ - 7f), new Vector3(3.3f, k * 6.5f + 1.5f, plateZ - 3.5f), 0.5f, red.WithAlpha(red.A * 0.8f));
            TurretDomeSolid(new Vector3(3f, 0f, PvTurretGunZ), domeR, TurretDome.Mix(body, 0.3f));
            for (int k = 0; k < 12; k++)  // its glowing rim on the plate
            {
                float a0 = MathX.Tau * k / 12f, a1 = MathX.Tau * (k + 1) / 12f;
                M3Glow(new Vector3(3.4f, Mathf.Cos(a0) * (domeR + 1f), PvTurretGunZ + Mathf.Sin(a0) * (domeR + 1f)),
                    new Vector3(3.4f, Mathf.Cos(a1) * (domeR + 1f), PvTurretGunZ + Mathf.Sin(a1) * (domeR + 1f)), 0.7f, red);
            }
            // The gun turns in the dome: its axes in the plate's frame (x out of the wall, y along it).
            var dl = new Vector3(dir.X * n.X + dir.Y * n.Y, dir.X * tg.X + dir.Y * tg.Y, 0f);
            var sl = new Vector3(-dl.y, dl.x, 0f);
            m3Bias = cast ? 6f : 0.5f;  // (the gun over the dome it sits in)
            TurretHead(dl, sl, new Vector3(3f + domeR * 0.55f, 0f, PvTurretGunZ), 4.5f, 6f, 3.5f, EmbBarrel - domeR * 0.55f, body, red, eye);
            m3Bias = 0f;
            MsCastEnd(cast, c);
            PvModelEnd();
            TurretSmoke(c + n * 12f, hp, plateZ, t);
            return true;
        }

        // --- Made in Blender -------------------------------------------------------------------------------------------------

        const float TurretKickBack = 4.5f, TurretFlashFor = 0.08f;   // a shot: how far its barrel slides back, how long its fire shows
        const float FloorBarrelX = 7f, WallPivot = 3.5f, WallBarrelX = 13.5f, TurretBarrelLong = 15f;  // (as modelled: a barrel's breech from what it turns about, its length)
        static readonly Rgba TurretScar = new Rgba(1f, 0.5f, 0.16f);
        public static float PreviewTurretShot = -1f;  // (Tools/Preview: every turret fired that long ago)

        /// When each turret last fired, by its place: its shots left drop by one while it is in view (x: how many it had, y: when it fired, z: when it was last seen).
        readonly System.Collections.Generic.Dictionary<long, Vector3> turretShots = new System.Collections.Generic.Dictionary<long, Vector3>();

        /// How long ago the turret at `home` fired, `t` the look's clock (what it fired out of view doesn't count).
        float TurretShotAgo(V2 home, int ammo, float t)
        {
            if (PreviewTurretShot >= 0f)
                return ammo > 0 ? PreviewTurretShot : 99f;
            long key = ((long)Mathf.RoundToInt(home.X) << 32) ^ (uint)Mathf.RoundToInt(home.Y);
            if (!turretShots.TryGetValue(key, out var was) || ammo > was.x || t < was.z || t > was.z + 0.3f)
                was = new Vector3(ammo, -99f, t);
            else if (ammo < was.x)
                was = new Vector3(ammo, t, t);
            was.z = t;
            turretShots[key] = was;
            return t - was.y;
        }

        /// The lights both share: `red` its own, `eye` the sight's, `tip` its muzzles'.
        void TurretLights(float hit, float hp, int ammo, float t, out Rgba red, out Rgba eye, out Rgba tip)
        {
            red = RoomTrapRed.Mix(Rgba.White, 0.6f * hit);
            eye = red.Mix(Rgba.White, 0.35f);
            tip = red.Mix(new Rgba(1f, 0.8f, 0.7f), 0.35f + 0.35f * Mathf.Sin(t * 20f));
            if (hp < 0.33f && Mathf.Sin(t * 31f) + Mathf.Sin(t * 13f) > 0.9f)  // (nearly gone: they stutter)
                red = red.Mix(new Rgba(0.2f, 0.05f, 0.06f), 0.7f);
            if (ammo <= 0)
                red = eye = tip = new Rgba(0.10f, 0.05f, 0.06f);
        }

        /// The twin barrels on `gun`, breeches at `x`; the one that fired `ago` slides back and spits.
        void TurretBarrels(BmBone gun, float x, float z, int ammo, float ago, Rgba tip)
        {
            for (int k = 0; k < 2; k++)
            {
                bool fired = ammo % 2 == k;
                float kick = fired && ago >= 0f ? Mathf.Clamp01(ago / 0.03f) * Mathf.Exp(-ago * 9f) : 0f;
                var b = gun.Turn(Vector3.zero, 0f, 0f, 0f, V3(x - TurretKickBack * kick, k == 0 ? 3.5f : -3.5f, z));
                bmHot = default(Rgba);
                BmHang("barrel", b);
                bmHot = tip.Mix(new Rgba(1f, 0.92f, 0.8f), kick);
                BmHang("tip", b, 0.2f);
                bmHot = default(Rgba);
                if (fired && ago >= 0f && ago < TurretFlashFor)
                    BmHang("flash", b.Turn(Vector3.zero, 0f, 0f, ago * 60f, V3(TurretBarrelLong + 0.5f, 0f, 0f)), 2f, 1.5f - 0.8f * ago / TurretFlashFor);
            }
        }

        /// A shot's light in the air at its muzzle.
        void TurretFlashLight(V2 at, float ago)
        {
            if (ago < 0f || ago >= TurretFlashFor)
                return;
            EfBegin(at, PvTurretGunZ);
            GlowDisc(at, 30f, new Rgba(1f, 0.45f, 0.3f), 0.55f * (1f - ago / TurretFlashFor));
            EfEnd();
            PvFloor();
        }

        /// What tells one pose from another, for the kept triangles: which way it points, how it is lit, how worn, its last shot.
        static int TurretPose(float yaw, float hit, float hp, int ammo, float ago, float t)
        {
            int lit = ammo <= 0 ? 0 : 1 + (int)(Mathf.Repeat(t * 20f / MathX.Tau, 1f) * 8f), worn = hp < 0.33f ? 2 : hp < 0.66f ? 1 : 0;
            int shot = ago >= 0f && ago < 0.5f ? 1 + (int)(ago * 60f) : 0;
            return (((((int)(yaw * 160f) & 2047) * 9 + lit) * 3 + worn) * 32 + shot) * 8 + (int)(hit * 7f);
        }

        void BmFloorTurret(V2 home, V2 c, V2 dir, float hit, float hp, int ammo, float t)
        {
            float ago = TurretShotAgo(home, ammo, t), yaw = -dir.Angle;
            TurretLights(hit, hp, ammo, t, out Rgba red, out Rgba eye, out Rgba tip);
            PvBodyShadow(c, 20f);
            if (TrapThing("FloorTurret", c, 0f, 1f, red.WithAlpha(0.7f), 40f, TurretPose(yaw, hit, hp, ammo, ago, t), 0f, false, 0.6f * hit))
            {
                bmTint = TurretSoot(hp, ammo);
                BmHang("base", BmBone.Root);
                var yoke = BmBone.Root.Turn(Vector3.zero, 0f, yaw);
                BmHang("yoke", yoke);
                float jolt = ago >= 0f ? Mathf.Exp(-ago * 12f) : 0f;
                var gun = yoke.Turn(V3(0f, 0f, PvTurretGunZ), ammo <= 0 ? 0.24f : -0.05f * jolt, 0f, 0f, V3(-1f * jolt, 0f, 0f));
                BmHang("head", gun);
                for (int s = 0; s < 2; s++)
                    BmHang("cheek", (s == 0 ? yoke : yoke.Mirror()).Turn(Vector3.zero, hp < 0.33f && s == 0 ? 0.2f : 0f, 0f, hp < 0.33f && s == 0 ? 0.42f : 0f, V3(0f, 10.9f, PvTurretGunZ + 5.4f)));
                TurretBarrels(gun, FloorBarrelX, PvTurretGunZ, ammo, ago, tip);
                bmHot = red;
                BmHang("ring", BmBone.Root, 0.3f);
                BmHang("trim", gun, 0.3f);
                bmHot = eye;
                BmHang("eye", gun, 0.3f);
                bmHot = TurretGlow(ammo, t);
                if (hp < 0.66f)
                    BmHang("scar1", BmBone.Root, 0.4f);
                if (hp < 0.33f)
                {
                    BmHang("scar2", BmBone.Root, 0.4f);
                    BmHang("scar3", gun, 0.4f);
                }
                bmHot = default(Rgba);
                MsThingEnd();
            }
            TurretFlashLight(c + dir * (FloorBarrelX + TurretBarrelLong + 3f), ago);
            BmTurretSmoke(c, hp, 30f, t);
        }

        void BmWallTurret(V2 home, V2 c, V2 n, V2 dir, float hit, float hp, int ammo, float t)
        {
            const float ahead = EmbR * 0.5f;  // (sorted a little out from the wall: in front of it when it faces you)
            float ago = TurretShotAgo(home, ammo, t), yaw = -Mathf.Atan2(n.X * dir.Y - n.Y * dir.X, n.Dot(dir));
            TurretLights(hit, hp, ammo, t, out Rgba red, out Rgba eye, out Rgba tip);
            PvBodyShadow(c + n * 9f, 13f);
            if (TrapThing("WallTurret", c + n * ahead, n.Angle, 1f, red.WithAlpha(0.7f), 50f, TurretPose(yaw, hit, hp, ammo, ago, t), 0f, false, 0.6f * hit))
            {
                bmTint = TurretSoot(hp, ammo);
                var set = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(-ahead, 0f, 0f));
                BmHang("plate", set);
                BmHang("dome", set);
                float jolt = ago >= 0f ? Mathf.Exp(-ago * 12f) : 0f;
                var gun = set.Turn(Vector3.zero, ammo <= 0 ? 0.12f : 0f, yaw, 0f, V3(WallPivot, 0f, PvTurretGunZ));
                gun.O = gun.At(V3(-1f * jolt, 0f, 0f));
                BmHang("shield", gun);
                TurretBarrels(gun, WallBarrelX, 0f, ammo, ago, tip);
                bmHot = red;
                BmHang("rim", set, 0.3f);
                BmHang("strip", set, 0.3f);
                bmHot = eye;
                BmHang("eye", gun, 0.3f);
                bmHot = TurretGlow(ammo, t);
                if (hp < 0.66f)
                    BmHang("scar1", set, 0.4f);
                if (hp < 0.33f)
                    BmHang("scar2", set, 0.4f);
                bmHot = default(Rgba);
                MsThingEnd();
            }
            TurretFlashLight(TurretWallMuzzle(c, n, dir, 3f), ago);
            BmTurretSmoke(c + n * 12f, hp, 38f, t);
        }

        /// Worn below half: smoke rolling off it from height `z`, black once it is nearly gone.
        void BmTurretSmoke(V2 at, float hp, float z, float t)
        {
            if (hp >= 0.5f)
                return;
            bool black = hp < 0.33f;
            EfBegin(at, z);
            for (int k = 0; k < 7; k++)
            {
                float ph = Mathf.Repeat(t * 0.55f + k / 7f, 1f), a = Mathf.Min(1f, ph * 6f) * Mathf.Min(1f, 1.5f * (1f - ph));
                V2 p = at + new V2(Mathf.Sin(ph * 5f + k * 2.1f) * 4f + ph * 9f, Mathf.Cos(ph * 4f + k * 1.3f) * 3f);
                EfPuff(p, z + ph * 40f, 4f + ph * 8f, (black ? new Rgba(0.09f, 0.08f, 0.09f) : new Rgba(0.42f, 0.42f, 0.46f)).WithAlpha((black ? 0.95f : 0.6f) * a));
            }
            EfEnd();
            PvFloor();
        }

        /// `past` its muzzles, where a wall turret's guns point: in the 3D view its guns swing about the dome's middle, not the wall's face.
        V2 TurretWallMuzzle(V2 c, V2 n, V2 dir, float past) => AbThing("WallTurret") ? c + n * WallPivot + dir * (WallBarrelX + TurretBarrelLong + past) : c + dir * (EmbBarrel + past);

        static Rgba TurretSoot(float hp, int ammo)
        {
            var col = hp < 0.33f ? new Rgba(0.78f, 0.66f, 0.6f) : hp < 0.66f ? new Rgba(0.9f, 0.85f, 0.82f) : Rgba.White;
            return ammo <= 0 ? col.Mix(new Rgba(0.3f, 0.3f, 0.36f), 0.6f) : col;
        }

        /// The heat in its cracks (cold once it is empty).
        static Rgba TurretGlow(int ammo, float t) => ammo <= 0 ? new Rgba(0.16f, 0.07f, 0.05f) : TurretScar.Mix(new Rgba(1f, 0.85f, 0.5f), 0.3f + 0.3f * Mathf.Sin(t * 9f));

        // --- Built in code ---------------------------------------------------------------------------------------------------

        /// The colours and frame both turrets share: the hit whitens it, worn down it glows hot, empty it goes dark.
        void TurretLook(V2 c, V2 dirAxis, V2 sideAxis, float hit, float hp, int ammo, float t, out Rgba red, out Rgba body, out Rgba eye)
        {
            mO = c; mDir = dirAxis; mSide = sideAxis; mU = 1f; mAlpha = 1f; mTintA = 0f;
            mWhite = 0.7f * hit;
            float heat = hp < 0.33f ? 0.25f + 0.15f * Mathf.Sin(t * 12f) : 0f;
            red = RoomTrapRed;
            body = TurretBody.Mix(new Rgba(1f, 0.35f, 0.1f), heat);
            eye = RoomTrapRed.Mix(Rgba.White, 0.35f);
            if (ammo <= 0)
            {
                red = RoomTrapRed.Mix(new Rgba(0.1f, 0.05f, 0.06f), 0.65f);
                body = body.Mix(new Rgba(0.04f, 0.03f, 0.04f), 0.5f);
                eye = new Rgba(0.12f, 0.06f, 0.07f);
            }
        }

        /// A gun head (a box round `at`, half sizes hx along `ax`, hy across, hz up) with a sensor eye in front and twin barrels
        /// reaching `reach` from `at`.
        void TurretHead(Vector3 ax, Vector3 ay, Vector3 at, float hx, float hy, float hz, float reach, Rgba body, Rgba red, Rgba eye)
        {
            M3OBox(at, ax, ay, Vector3.forward, new Vector3(hx, hy, hz), body.Mix(red, 0.12f));
            m3Bias += 0.2f;
            for (int s = -1; s <= 1; s += 2)  // glowing strips along its top edges
                M3Glow(at + ay * (hy * s) + Vector3.forward * hz - ax * hx, at + ay * (hy * s) + Vector3.forward * hz + ax * hx, 0.6f, red);
            m3Bias -= 0.2f;
            M3Glow(at + ax * (hx + 0.3f) + Vector3.forward * (hz * 0.45f), at + ax * (hx + 0.3f) + Vector3.forward * (hz * 0.45f) + ay * 0.01f, 1.3f, eye);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = at + ax * (hx * 0.5f) + ay * (3.5f * s), b = at + ax * reach + ay * (3.5f * s);
                M3Beam(a, b, 1.5f, TurretMetal);
                M3Glow(b - ax * 1.5f, b, 1.9f, eye);  // the muzzle's ring (dark when empty)
            }
        }

        /// Both turrets' solids: cast by the sculpting kit in the 3D view (smooth, bevelled, with a lit edge), plain in first person.
        bool MsCastBegin(Rgba edge)
        {
            if (!msOn || !Pv3D)
            {
                M3Begin();
                return false;
            }
            MsBeginHere(1f, edge.WithAlpha(1f));
            msGloss = 0.7f;
            return msCast = true;
        }

        void MsCastEnd(bool cast, V2 c)
        {
            msCast = false;
            if (cast)
                MsEnd(MsTurretIds + (int)c.X + (int)c.Y * 10000, 0f, 0);  // (it stands still: its place is its key)
            else
                M3Flush();
        }

        const int TurretDomeA = 8, TurretDomeB = 5;
        readonly Vector3[,] turretDomePts = new Vector3[TurretDomeA + 1, TurretDomeB + 1];  // (TurretDomeSolid's points, kept: no garbage a turret a frame)

        /// A half dome out of a wall (x out of it): rings of a sphere of radius r round `c`, only the half in front of the wall.
        void TurretDomeSolid(Vector3 c, float r, Rgba col)
        {
            if (msCast)
            {
                msGloss = 1f;
                m3Bias = 5f;  // (over the plate it bulges from)
                MsBlob(c.x, c.y, c.z, r, r, r, col);
                m3Bias = 0f;
                msGloss = 0.7f;
                return;
            }
            const int na = TurretDomeA, nb = TurretDomeB;  // round the wall's normal, out from the wall
            var p = turretDomePts;
            for (int i = 0; i <= na; i++)
                for (int j = 0; j <= nb; j++)
                {
                    float a = MathX.Tau * i / na, b = 0.5f * Mathf.PI * j / nb;  // a round the normal, b from the wall (0) to the tip
                    float ring = Mathf.Cos(b) * r;
                    p[i, j] = c + new Vector3(Mathf.Sin(b) * r, Mathf.Cos(a) * ring, Mathf.Sin(a) * ring);
                }
            M3Open(out int f0);
            for (int i = 0; i < na; i++)
                for (int j = 0; j < nb; j++)
                {
                    Vector3 m = (p[i, j] + p[i + 1, j] + p[i + 1, j + 1] + p[i, j + 1]) * 0.25f - c;
                    var shade = col.Mix(RoomTrapRed, 0.12f * j);
                    M3Face4(m.normalized, shade, true, p[i, j], p[i + 1, j], p[i + 1, j + 1], p[i, j + 1]);
                }
            M3Close(f0, c + new Vector3(r * 0.5f, 0f, 0f));
        }

        /// Worn below half: smoke rising off the top of it (upright, at height z), then back on the floor.
        void TurretSmoke(V2 at, float hp, float z, float t)
        {
            if (hp >= 0.5f)
                return;
            PvStandSprite(at, 0f, z);
            for (int k = 0; k < 3; k++)
            {
                float ph = (t * 0.7f + k / 3f) % 1f;
                Circle(at + new V2(Mathf.Sin(ph * 6f + k * 2f) * 5f, -ph * 30f), 3f + ph * 7f, new Rgba(0.55f, 0.55f, 0.6f, 0.38f * (1f - ph)), 10);
            }
            PvFloor();
        }
    }
}
