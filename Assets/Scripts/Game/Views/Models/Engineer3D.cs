using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The 3D Engineer (prototype, Nov 29): the Hi-vis Engineer holding the rivet gun as a real 3D figure built from code: shaded
    /// boxes, beams and cylinders in the player's frame, seen by the arena's top-down camera tilted a little (M3Tilt), so the
    /// figure stands up off the floor and shows its front and sides. Drawn in the same GL pass as everything else (no meshes, no
    /// Unity camera), so zoom, camera turns, the movement squash, hit flash, i-frame alpha and Tools/Preview all still work.
    ///   frame    body coordinates in Tank units: x along the aim, y to the right, z up (BodyR = 18); M3P puts a point on the
    ///            floor (MW's frame) and lifts it up the screen by its height times M3Tilt (an oblique view: the floor keeps its shape)
    ///   solids   each box, beam or cylinder keeps only the faces turned to the camera, shaded by their normal (light from the
    ///            upper left, in front); solids are drawn far to near by their centre (painter's order: they are convex)
    ///   legs     walk with the movement (MoveFeel's step phase), along the move direction whatever the aim
    ///   when     Model3D (PlayerPrefs `model_3d`, on by default; the dev dock's View panel switches it) and the Rivet Gun (Core/RivetGun.cs, the DPS's 4th weapon) or any non-robot weapon is held;
    ///            the robot tools (EngineerBotLook.cs) keep the flat model for now
    ///   views    in the camera views (3D, first person) the same solids stand at their real height (Solids.cs)
    /// Preview: `shot.sh x englook` with ENGSHEET=2 (flat vs 3D at three aims), or ENGINEER=real in the arena.
    public partial class ArenaApp
    {
        const float M3Scale = 1.4f;  // the 3D figure drawn this much bigger than the body circle (the hit circle stays BodyR)

        static bool model3DLoaded, model3D = true;
        /// The 3D Engineer is on (dev dock → View). Tools/Preview sets it through the field.
        internal static bool Model3D
        {
            get
            {
                if (!model3DLoaded)
                {
                    model3DLoaded = true;
                    model3D = PlayerPrefs.GetInt("model_3d", 1) != 0;
                }
                return model3D;
            }
            set
            {
                model3DLoaded = true;
                model3D = value;
                PlayerPrefs.SetInt("model_3d", value ? 1 : 0);
            }
        }

        /// The Hi-vis Engineer with the rivet gun, in 3D. `fire` 0-1 is the gun's kick; `id` the player (for the walk; -1 stands).
        internal void DrawEngineer3D(V2 at, float aim, float bodyR, float t, float fire = 0f, float alpha = 1f, float white = 0f, int role = 2, int id = -1)
        {
            var P = EngPals[0];
            var K = P.K;
            Rgba RC = Defs.Get((Role)role).Color;
            EngFrame(at, aim, bodyR, t, alpha, white);
            mU *= M3Scale;
            float ry = ModelBuild[role][1], hx = ModelBuild[role][3];
            bool pv = pvProject;  // a camera view: the real 3D figure, not its card (Solids.cs)
            if (pv && !PvModelBegin(at))
                return;
            Vector3 rh, lh;
            if (pv && PvHeroes && game != null && game.Players.TryGetValue(id, out var me))  // (the 3D view: a sculpted body, SculptedPlayers.cs, the gun recast by the same kit)
            {
                if (MsHeroOff(at, me.Def.BodyR))
                {
                    PvModelEnd();
                    return;
                }
                float unit = mU / M3Scale;
                rh = new Vector3(11f - fire * 3f, 5f, 18.5f); lh = new Vector3(18f - fire * 3f, 2.5f, 19f);
                MsBeginHere(unit * MsHeroU, MsHeroEdge(RC));
                HeroLean(me);  // Bodies.cs
                int pose = MsHeroPose(rh, lh, true);
                if (!MsAgain(MsHeroKey(id, 0), aim, pose))
                {
                    MsHero(me, role, rh * (M3Scale / MsHeroU), lh * (M3Scale / MsHeroU), true, true, t);
                    mU = unit * M3Scale;
                    msGloss = 0.7f;
                    msCast = true;
                    EngGun3D(rh);
                    msCast = false;
                    MsEnd(MsHeroKey(id, 0), aim, pose);
                }
                mU = unit * M3Scale;
                MarkGunTip(me, 1, M3W(rh + new Vector3(17.8f, 0f, 2f)));  // (its rivets leave from the emitter: GunMuzzle.cs)
                EngGlow3D(rh + new Vector3(17.8f, 0f, 2f), t, fire);
                PvModelEnd();
                return;
            }
            M3Begin();

            // the shadow, cast a little right of the feet (a camera view: the card's), and the headlamp's beam on the floor
            if (!pv)
            {
                SetColor(Mc(new Rgba(0f, 0f, 0f, 0.3f)));
                V2 sc = mO + m3Right * (2.5f * mU), prev = V2.Zero;
                for (int i = 0; i <= 16; i++)
                {
                    float a = MathX.Tau * i / 16f;
                    V2 p = sc + (mDir * (Mathf.Cos(a) * 11f) + mSide * (Mathf.Sin(a) * (ry + 1.5f))) * mU;
                    if (i > 0) Tri(sc, prev, p);
                    prev = p;
                }
            }
            MPoly(new Rgba(1f, 0.95f, 0.7f, 0.08f), hx + 8f, 0f, hx + 34f, -9f, hx + 34f, 9f);

            // legs and boots, swinging along the move
            M3Walk(id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 4.5f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 2f * amt;
                M3Box(ox * 0.5f, s * 4.4f + oy * 0.5f, 7.5f, 3f, 2.8f, 4.5f, K.Dark);
                M3Box(ox + 1f, s * 4.4f + oy, 1.8f + lift, 4.2f, 3.1f, 1.8f, Hx(0x3a2a1c));
            }

            // the hips and the coveralls
            M3Box(-0.5f, 0f, 12.5f, 5f, 8f, 2.2f, K.Dark);
            M3Box(-0.5f, 0f, 20f, 5.5f, ry - 2.5f, 6f, K.Base);

            // the safety vest: orange panels front, sides and back, silver tape across them
            m3Bias = 0.3f;
            Rgba tape = Hx(0xdfe6ee);
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(5.3f, s * 6f, 20.5f, 0.5f, 2.6f, 5.6f, P.Accent);
                M3Box(-1.5f, s * (ry - 2.2f), 20.5f, 3.2f, 0.5f, 5.6f, P.Accent);
            }
            M3Box(-6.3f, 0f, 20.5f, 0.5f, ry - 4f, 5.6f, P.Accent);
            m3Bias = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(5.7f, s * 6f, 18f, 0.3f, 2.6f, 0.8f, tape);
                M3Box(-1.5f, s * (ry - 1.8f), 18f, 3.2f, 0.3f, 0.8f, tape);
            }
            M3Box(-6.7f, 0f, 18f, 0.3f, ry - 4f, 0.8f, tape);
            m3Bias = 0f;

            // the tool pack on the back, the spool of cyan cable on top, reflectors in its corners
            M3Box(-9.2f, 0f, 20f, 2.6f, 6.5f, 5.5f, K.Dark);
            M3Box(-11.9f, -5f, 16f, 0.3f, 1.2f, 1f, P.Accent); M3Box(-11.9f, 5f, 16f, 0.3f, 1.2f, 1f, P.Accent);
            M3Cyl(-9.2f, 0f, 25.5f, 4.4f, 4.4f, 2.2f, 12, K.Dark);
            M3Cyl(-9.2f, 0f, 25.6f, 3.3f, 3.3f, 2.3f, 12, EngCyan, false);
            M3Cyl(-9.2f, 0f, 25.7f, 1.4f, 1.4f, 2.5f, 8, EngSteel);

            // the role's shoulder pads
            for (int s = -1; s <= 1; s += 2)
                M3Box(-0.5f, s * (ry - 3f), 26.6f, 4.4f, 3.2f, 1.1f, RC);

            // the arms on the rivet gun (grip and foregrip), the gun itself
            float kick = fire * 3f;
            rh = new Vector3(12f - kick, 5f, 18.5f);
            lh = new Vector3(20f - kick, 2.5f, 19.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                var sh = new Vector3(-0.5f, s * (ry - 2f), 24.5f);
                var hand = s > 0 ? rh : lh;
                var elbow = Vector3.Lerp(sh, hand, 0.5f) + new Vector3(-1f, s * 2.5f, -4f);
                M3Beam(sh, elbow, 2.5f, K.Sleeve);
                M3Beam(elbow, hand, 2.2f, K.Base);
            }
            Vector3 emit = EngGun3D(rh);
            M3Box(rh.x, rh.y, rh.z, 2.4f, 2.4f, 2.4f, K.Glove);                           // the gloves
            M3Box(lh.x, lh.y, lh.z, 2.4f, 2.4f, 2.4f, K.Glove);

            // the head: collar, face, eyes, the hard hat (brim, shell, ridge) and its headlamp
            M3Box(hx - 1f, 0f, 27.4f, 3.6f, 4.4f, 1f, K.Dark);
            M3Box(hx, 0f, 31.6f, 4.2f, 4.2f, 4f, Hx(0xd9a27a));
            m3Bias = 0.3f;
            for (int s = -1; s <= 1; s += 2) M3Box(hx + 4.3f, s * 1.8f, 32.2f, 0.15f, 0.7f, 0.9f, Hx(0x20242a), false);
            m3Bias = 0f;
            M3Cyl(hx + 0.8f, 0f, 34.6f, 6.8f, 6.8f, 0.9f, 16, P.HatDark);
            M3Cyl(hx, 0f, 35.4f, 5.4f, 3.6f, 4f, 16, P.Hat);
            M3Box(hx, 0f, 39.3f, 3.8f, 0.9f, 0.5f, P.HatDark);
            M3Box(hx + 5.2f, 0f, 36.6f, 0.9f, 1.6f, 1.2f, Hx(0x2a2f36));
            m3Bias = 0.3f;
            M3Box(hx + 6.2f, 0f, 36.6f, 0.15f, 1.1f, 0.8f, Hx(0xfff4c2), false);
            m3Bias = 0f;

            M3Flush();

            if (pv)  // the emitter's glow, an upright sprite where it really is; then back to the card
            {
                EngGlow3D(emit, t, fire);
                PvModelEnd();
                return;
            }

            // over it all: the emitter's glow, and the shot leaving it
            V2 e = M3P(emit), d = M3P(emit + Vector3.right) - e;
            d = d.Length > 1e-4f ? d / d.Length : mDir;
            float glow = 0.6f + 0.4f * Mathf.Sin(t * 5f) + fire;
            Circle(e, 3.4f * mU, Mc(EngCyan.WithAlpha(0.18f * glow)), 12);
            Circle(e, 1.2f * mU, Mc(MWhite), 6);
            if (fire > 0f)
            {
                Circle(e + d * 3f * mU, 4.5f * fire * mU, Mc(MWhite.WithAlpha(0.7f * fire)), 10);
                Line(e + d * 1.5f * mU, e + d * 11f * mU, 2.4f * fire * mU, Mc(EngCyan.WithAlpha(fire)));
            }
        }

        /// The rivet gun, its grip at `g`; where its emitter is.
        Vector3 EngGun3D(Vector3 g)
        {
            if (msCast && HeroBlender && WpFind("RivetGun", Kit.Engineer) != null)  // (from Blender: GunsBlender.cs)
            {
                WpPlain();
                S3Frame(g, 0f);
                GnPut("RivetGun");
                return G(17.8f, 0f, 2f);
            }
            Rgba gunDark = Hx(0x1c2129), gunBody = Hx(0x5d6878);
            M3Box(g.x - 0.3f, g.y, g.z - 2.8f, 1.6f, 1.4f, 2.8f, gunDark);              // the pistol grip
            M3Box(g.x + 4f, g.y, g.z + 2f, 8.5f, 2.6f, 2.6f, gunBody);                   // the body
            M3Box(g.x + 5.5f, g.y, g.z + 5.6f, 4.5f, 2f, 1f, gunDark);                    // the rivet hopper
            m3Bias = 0.4f;
            for (int i = 0; i < 4; i++) M3Box(g.x + 2.4f + i * 2.1f, g.y, g.z + 6.9f, 0.7f, 0.7f, 0.4f, EngSteel);
            for (int s = -1; s <= 1; s += 2)
            {
                M3Box(g.x + 3f, g.y + s * 2.75f, g.z + 2f, 0.4f, 0.2f, 2.2f, EngCyan, false);
                M3Box(g.x + 6f, g.y + s * 2.75f, g.z + 2f, 0.4f, 0.2f, 2.2f, EngCyan, false);
            }
            m3Bias = 0f;
            M3Box(g.x + 15f, g.y, g.z + 2f, 2.6f, 2.2f, 2.2f, gunDark);                   // the nose
            var emit = new Vector3(g.x + 17.8f, g.y, g.z + 2f);
            M3Box(emit.x, emit.y, emit.z, 0.3f, 1.5f, 1.5f, EngCyan, false);              // the emitter
            return emit;
        }

        /// The emitter's glow, an upright sprite where it really is.
        void EngGlow3D(Vector3 emit, float t, float fire)
        {
            float pulse = 0.6f + 0.4f * Mathf.Sin(t * 5f) + fire;
            PvSpriteAtBody(emit);
            Circle(pvAnchor, 3.4f * mU, Mc(EngCyan.WithAlpha(0.18f * pulse)), 12);
            Circle(pvAnchor, 1.2f * mU, Mc(MWhite), 6);
            if (fire > 0f)
                Circle(pvAnchor, 4.5f * fire * mU, Mc(MWhite.WithAlpha(0.7f * fire)), 10);
        }
    }
}
