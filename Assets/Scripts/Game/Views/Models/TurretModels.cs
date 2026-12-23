using UnityEngine;

namespace Arena
{
    /// The map turrets (RoomTrapLook.cs) as real models in the camera views (3D, first person; Docs/Views.md step 4), built
    /// from the solids (Solids.cs); Top-down is never touched (every call is a no-op there).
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
        bool PvTrapTurretModel(V2 c, V2 dir, float hit, float hp, int ammo, float t)
        {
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
        bool PvEmbrasureModel(V2 c, V2 n, V2 dir, float hit, float hp, int ammo, float t)
        {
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
