using UnityEngine;

namespace Arena
{
    /// What stands in the arena without walking, sculpted in the camera views (Docs/Models3D.md step 5; the kit: Sculpt.cs):
    ///   props      crates, barrels, chests (MsPropModel, from PvPropModel), their top-down look still on the lid
    ///   pickups    vector cubes, orbs, Medic Bags' orbs and vests (MsPickup), from WorldRenderer.cs
    ///   fixtures   the Security Camera, Hive Egg, Reaper Pillar, Morsel, Ball Lightning (a table row each in MsLookOf), the Cell Door
    ///              on its wall (MsCellGate); with them the Hive Bomber
    /// The map turrets are Views/Models/TurretModels.cs's solids, cast by the kit (msCast).
    public partial class ArenaApp
    {
        const int MsPropIds = 1500000000, MsPickIds = 1600000000, MsTurretIds = 1700000000;  // (theirs, for the kept triangles)

        // --- Props --------------------------------------------------------------------------------------------------------

        /// A prop as a sculpted solid; false: none in this view. Its lid is `h` over its foot, where its top-down look goes.
        bool MsPropModel(Prop p, float hw, float hh, float h, float lift)
        {
            if (!MsFigures)
                return false;
            bool heavy = p.Kind == PropKind.HeavyCrate, lit = p.Fuse > 0f;
            float hp = p.MaxHp > 0f ? Mathf.Clamp01(p.Hp / p.MaxHp) : 1f, a = mAlpha, white = mWhite;
            if (p.Kind == PropKind.Chest && p.Open)
                a *= Mathf.Clamp01(1f - (p.OpenT - 1.8f) / 0.7f);
            Rgba ink = p.Kind == PropKind.Crate || heavy ? fxOn ? hp < 0.34f ? PropHoloPink : heavy ? PropHoloOrange : PropHoloAmber : heavy ? PropIron : PropWoodDark
                : p.Kind == PropKind.Barrel ? fxOn ? PropHoloRed : BarrelRed.Mix(MWhite, 0.2f) : p.Kind == PropKind.Chest ? ChestInkOf(p.Chest) : new Rgba(0.85f, 0.55f, 0.35f);
            int id = MsPropIds + p.Id, pose = (int)(hp * 8f) + (p.Open ? 16 : 0) + (lit ? 32 : 0) + (fxOn ? 64 : 0) + (lift > 0.1f ? 128 + (int)lift : 0);
            MsBegin(p.Pos, 0f, 1f, ink, 26f);
            mAlpha = a; mWhite = white; m3Rise = lift;
            if (a > 0.02f && !MsAgain(id, 0f, pose))
            {
                switch (p.Kind)
                {
                    case PropKind.Crate: case PropKind.HeavyCrate: MsCrate(heavy, hw, hh, h, hp, p.Seed, ink); break;
                    case PropKind.Barrel: MsBarrel(hw, h, ink); break;
                    case PropKind.Chest: MsChest(p, hw, hh, h, ink); break;
                    default:
                        msGloss = 0.5f;
                        MsO(0f, 0f, hw * 0.55f, hw * 0.55f); MsO(0f, h * 0.35f, hw * 0.95f, hw * 0.95f); MsO(0f, h * 0.65f, hw * 0.9f, hw * 0.9f); MsO(0f, h * 0.85f, hw * 0.5f, hw * 0.5f); MsO(0f, h, hw * 0.68f, hw * 0.68f);
                        MsLathe(new Rgba(0.66f, 0.38f, 0.22f), 16);
                        break;
                }
                MsEnd(id, 0f, pose);
            }
            m3Rise = 0f;
            return true;
        }

        /// A crate: a dark slab in a lit frame (or planks in a wooden or iron one), braced corner to corner, its posts chipped as it wears.
        void MsCrate(bool heavy, float hw, float hh, float h, float hp, int seed, Rgba ink)
        {
            Rgba body = fxOn ? PropSlab.Mix(ink, heavy ? 0.2f : 0.15f) : PropWood, frame = fxOn ? PropSlab.Mix(ink, 0.42f) : heavy ? PropIron : PropWoodDark;
            float th = heavy ? 2.6f : 2f;
            msGloss = fxOn ? 0.8f : 0.15f;
            MsBox(0f, 0f, h * 0.5f, hw - 1.6f, hh - 1.6f, h * 0.5f - 0.8f, 1f, body);
            m3Bias = 0.5f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -1f : 1f, y = (i & 2) == 0 ? -1f : 1f;
                bool chipped = hp < 0.75f - 0.2f * ((i + seed) & 3);                                      // (a post broken off short)
                float top = chipped ? h * 0.55f : h;
                MsBox(x * (hw - th), y * (hh - th), top * 0.5f, th, th, top * 0.5f, 0.7f, frame);
                if (heavy)
                    MsBox(x * (hw - 3f), y * (hh - 3f), h - 2.6f, 3.6f, 3.6f, 2.8f, 0.9f, frame.Mix(MWhite, 0.12f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(0f, s * (hh - th), th, hw - 2f * th, th, th, 0.6f, frame); MsBox(s * (hw - th), 0f, th, th, hh - 2f * th, th, 0.6f, frame);
                MsBox(0f, s * (hh - th), h - th, hw - 2f * th, th, th, 0.6f, frame); MsBox(s * (hw - th), 0f, h - th, th, hh - 2f * th, th, 0.6f, frame);
                m3Bias = 1f;
                float z0 = 2f * th, z1 = h - 2f * th;
                Rgba brace = fxOn ? ink : frame;
                MsVein(V3(-hw + 5f, s * (hh - 1f), z0), V3(hw - 5f, s * (hh - 1f), z1), fxOn ? 0.7f : 1.3f, brace); MsVein(V3(s * (hw - 1f), -hh + 5f, z0), V3(s * (hw - 1f), hh - 5f, z1), fxOn ? 0.7f : 1.3f, brace);
                m3Bias = 0.5f;
            }
            m3Bias = 0f;
        }

        /// A barrel: a bellied drum in two hoops, a hazard triangle on its side, toward you.
        void MsBarrel(float r, float h, Rgba ink)
        {
            Rgba body = fxOn ? PropSlab.Mix(ink, 0.3f) : BarrelRed, hoop = fxOn ? ink : new Rgba(0.2f, 0.2f, 0.24f), am = fxOn ? PropHoloAmber : new Rgba(1f, 0.82f, 0.2f);
            msGloss = 0.9f;
            MsO(0f, 0f, r * 0.84f, r * 0.84f); MsO(0f, h * 0.3f, r * 0.97f, r * 0.97f); MsO(0f, h * 0.7f, r * 0.97f, r * 0.97f); MsO(0f, h - 0.6f, r * 0.86f, r * 0.86f); MsO(0f, h - 0.4f, 0.1f, 0.1f);
            MsLathe(body, 20);
            m3Bias = 9f;                                                                                  // two hoops, round the half you see (the low one is farther from the camera than the drum's middle)
            for (int k = 0; k < 2; k++)
            {
                Vector3 last = V3(0f, 0f, 0f);
                for (int i = 0; i <= 10; i++)
                {
                    Vector3 q = MsScreenward(V3(0f, 0f, h * (0.24f + 0.44f * k)), r * 0.985f, -1.5f + i * 0.3f, 0f);
                    if (i > 0)
                        MsLimb(last, q, 0.8f, 0.8f, hoop, 5);
                    last = q;
                }
            }
            m3Bias = 14f;
            Vector3 c = V3(0f, r + 0.2f, h * 0.46f);
            Vector3 top = c + V3(0f, 0f, 3.6f), left = c + V3(-3.8f, -0.4f, -2.8f), right = c + V3(3.8f, -0.4f, -2.8f);
            MsVein(top, left, 0.6f, am); MsVein(left, right, 0.6f, am); MsVein(right, top, 0.6f, am); MsVein(c + V3(0f, 0.1f, 1.6f), c + V3(0f, 0.1f, -1f), 0.5f, am);
            m3Bias = 0f;
        }

        /// A chest: a banded box on feet, its seam and lock alight in its kind's colour, its lid swung back once open.
        void MsChest(Prop p, float hw, float hh, float h, Rgba ink)
        {
            const float bodyH = 10f;
            float lidH = h - bodyH, ang = p.Open ? 1.9f : 0f;
            Rgba wood = fxOn ? PickupSlab.Mix(ink, 0.16f) : PropWood.Mix(new Rgba(0.45f, 0.22f, 0.12f), 0.35f), band = fxOn ? PickupSlab.Mix(ink, 0.5f) : PropGold;
            msGloss = 0.8f;
            MsBox(0f, 0f, bodyH * 0.5f + 0.6f, hw - 0.6f, hh - 0.6f, bodyH * 0.5f - 0.6f, 1.2f, wood);
            m3Bias = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(s * hw * 0.55f, 0f, bodyH * 0.5f, 1.7f, hh + 0.3f, bodyH * 0.5f, 0.5f, band);
                for (int q = -1; q <= 1; q += 2)
                    MsBox(s * (hw - 1.6f), q * (hh - 1.6f), bodyH * 0.5f, 2.2f, 2.2f, bodyH * 0.5f, 0.7f, band);
            }
            m3Bias = 1.5f;
            for (int s = -1; s <= 1; s += 2)
                MsVein(V3(-hw, s * (hh + 0.3f), bodyH - 0.2f), V3(hw, s * (hh + 0.3f), bodyH - 0.2f), 0.6f, ink);
            MsBox(0f, hh + 0.4f, bodyH - 1.6f, 3f, 1f, 3f, 0.6f, band.Mix(MWhite, 0.2f)); MsGlow(0f, hh + 1.6f, bodyH - 1.6f, 1.2f, 0.5f, 1.5f, ink.Mix(Rgba.White, 0.6f));
            m3Bias = 0f;
            Vector3 ay = V3(0f, Mathf.Cos(ang), Mathf.Sin(ang)), az = V3(0f, -Mathf.Sin(ang), Mathf.Cos(ang)), lc = V3(0f, -hh, bodyH) + ay * hh + az * (lidH * 0.5f);
            MsBox(lc, Vector3.right, ay, az, V3(hw + 0.4f, hh + 0.4f, lidH * 0.5f), 1.8f, wood.Mix(MWhite, 0.08f));
            m3Bias = 0.6f;
            for (int s = -1; s <= 1; s += 2)
                MsBox(lc + V3(s * hw * 0.55f, 0f, 0f), Vector3.right, ay, az, V3(1.7f, hh + 0.9f, lidH * 0.5f + 0.4f), 0.8f, band);
            if (p.Open)
                MsGlow(0f, 0f, bodyH, hw - 3f, hh - 3f, 1f, ink.Mix(Rgba.White, 0.5f));                    // lit from inside
            m3Bias = 0f;
        }

        // --- Pickups --------------------------------------------------------------------------------------------------------

        /// A pickup turning over the floor (in the frame PvPickupModel or MsPickupStand set): 1 a vector cube, 2 an orb's gem, 3 a Medic Bag's orb, 4 a vest.
        void MsPickup(int id, float r, int kind, float z, float spin, Rgba col, bool big)
        {
            int key = MsPickIds + kind * 10000000 + id % 10000000, pose = 0;
            MsBegin(mO, spin, 1f, col.Mix(Rgba.White, 0.25f), 24f);
            if (MsAgain(key, spin, pose))
                return;
            msGloss = 1f;
            switch (kind)
            {
                case 1:                                                                                          // a cube on its edge, a light on each face
                {
                    Vector3 bx = V3(0.707f, 0f, 0.707f), bz = V3(-0.707f, 0f, 0.707f), c = V3(0f, 0f, z);
                    MsBox(c, bx, Vector3.up, bz, V3(r * 0.6f, r * 0.6f, r * 0.6f), r * 0.14f, col);
                    m3Bias = 1f;
                    msPlain = true;
                    for (int q = -1; q <= 1; q += 2)                                                             // (a light on each face)
                    {
                        MsBox(c + bx * (q * r * 0.6f), bx, Vector3.up, bz, V3(0.3f, r * 0.2f, r * 0.2f), 0.1f, new Rgba(0.85f, 1f, 1f)); MsBox(c + bz * (q * r * 0.6f), bx, Vector3.up, bz, V3(r * 0.2f, r * 0.2f, 0.3f), 0.1f, new Rgba(0.85f, 1f, 1f));
                        MsBox(c + Vector3.up * (q * r * 0.6f), bx, Vector3.up, bz, V3(r * 0.2f, 0.3f, r * 0.2f), 0.1f, new Rgba(0.85f, 1f, 1f));
                    }
                    msPlain = false;
                    break;
                }
                case 2:                                                                                          // a cut gem with a light in it
                {
                    float g = big ? r * 1.25f : r;
                    msFlat = true;
                    MsO(0f, z - g * 1.05f, 0.1f, 0.1f); MsO(0f, z + g * 0.15f, g * 0.78f, g * 0.78f); MsO(0f, z + g * 0.5f, g * 0.6f, g * 0.6f); MsO(0f, z + g * 0.72f, g * 0.3f, g * 0.3f); MsO(0f, z + g * 0.74f, 0.1f, 0.1f);
                    MsLathe(col, 0, 6);
                    msFlat = false;
                    break;
                }
                case 3:                                                                                          // a medic's case: a handle, a cross on both faces
                {
                    MsBox(0f, 0f, z, r * 0.42f, r * 1.1f, r * 0.85f, r * 0.2f, PickupSlab.Mix(col, 0.35f));
                    float top = z + r * 0.85f;
                    MsLimb(V3(0f, -r * 0.42f, top), V3(0f, -r * 0.42f, top + 3f), 0.9f, 0.9f, col, 6); MsLimb(V3(0f, r * 0.42f, top), V3(0f, r * 0.42f, top + 3f), 0.9f, 0.9f, col, 6); MsLimb(V3(0f, -r * 0.42f, top + 3f), V3(0f, r * 0.42f, top + 3f), 0.9f, 0.9f, col, 6);
                    m3Bias = 1f;
                    msPlain = true;
                    
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MsBox(s * r * 0.44f, 0f, z, r * 0.05f, r * 0.55f, r * 0.17f, 0.1f, Rgba.White); MsBox(s * r * 0.44f, 0f, z, r * 0.05f, r * 0.17f, r * 0.55f, 0.1f, Rgba.White);
                    }
                    msPlain = false;
                    break;
                }
                default:                                                                                         // a ballistic vest: a plate front and back, straps over the shoulders
                    msGloss = 0.2f;
                    MsO(0f, z - 11f, 5.4f, 9.6f); MsO(0f, z - 2f, 6f, 10.4f); MsO(0f, z + 6f, 5.6f, 10f); MsO(0f, z + 9f, 4.6f, 8.4f); MsO(0f, z + 9.4f, 2f, 3.6f); MsLathe(VestCloth.Mix(MWhite, 0.1f), 16);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MsLimb(V3(4f, s * 6f, z + 8f), V3(0f, s * 6f, z + 13f), 2.2f, 2.2f, VestCloth.Mix(MWhite, 0.18f), 7); MsLimb(V3(0f, s * 6f, z + 13f), V3(-4f, s * 6f, z + 8f), 2.2f, 2.2f, VestCloth.Mix(MWhite, 0.18f), 7);
                        m3Bias = 1f;
                        msGloss = 0.8f; MsBox(s * 5.6f, 0f, z + 1f, 1.2f, 6.4f, 5.6f, 0.9f, VestPlate.Mix(VestSteel, 0.35f)); msGloss = 0.2f;
                        MsBox(s * 5.4f, 0f, z - 8f, 1.2f, 7.4f, 1.6f, 0.5f, VestSteel);
                        m3Bias = 0f;
                    }
                    break;
            }
            m3Bias = 0f;
            MsEnd(key, spin, pose);
        }

        /// A Medic Bag's orb (kind 3) or an Armor Drop's vest (4), standing and turning, in place of its flat look; false: none in this view.
        bool MsPickupStand(Orb o, float t)
        {
            if (!MsFigures)
                return false;
            if (o.Life < (o.Vest ? 3f : 1.5f) && MathX.Fmod(t, 0.2f) < 0.09f)
                return true;  // (blinking out)
            if (o.Vest)
                Arc(o.Disp, 19f, 1.5f, VestSteel.WithAlpha(0.55f), 32);
            PvModelBegin(o.Disp);
            float r = o.Vest ? 13f : o.Radius, bob = 2f * Mathf.Sin(t * 2.6f + o.Id * 0.9f);
            Circle(o.Disp, r * 0.9f, new Rgba(0f, 0f, 0f, 0.3f), 12);
            mO = o.Disp;
            MsPickup(o.Id, r, o.Vest ? 4 : 3, r + 6f + bob, t * 1.6f + o.Id * 0.7f, o.Vest ? VestSteel : KitGreen, false);
            PvModelEnd();
            return true;
        }

        // --- Fixtures (MsLookOf) ----------------------------------------------------------------------------------------------

        /// The Security Camera: a plate and arm from its corner, a smoked dome under a hood, its lens toward where it looks.
        void MsCamera(Enemy e, Rgba col, float t)
        {
            float lockF = CamLock(e, t), back = e.Ang + Mathf.PI - e.Facing, z = 34f;
            bool alarm = e.Phase == Game.CamAlarm, rest = e.Phase == Game.CamRest;
            Rgba lens = alarm ? (Mathf.Sin(t * 16f) > 0f ? CamRed : CamRed.Darkened(0.4f)) : rest ? new Rgba(0.4f, 0.32f, 0.2f) : CamMix(CamGold, CamRed, lockF), steel = CamPlate.Mix(MWhite, 0.35f);
            Vector3 b = MsRound(back, 1f, 0f), s = V3(-b.y, b.x, 0f);
            msGloss = 0.8f;
            MsBox(b * 34f + V3(0f, 0f, z + 4f), b, s, Vector3.forward, V3(3f, 15f, 17f), 1.6f, steel);           // the plate in the corner
            MsLimb(b * 32f + V3(0f, 0f, z + 14f), b * 8f + V3(0f, 0f, z + 21f), 4f, 3.4f, steel, 9);
            MsLimb(b * 8f + V3(0f, 0f, z + 21f), V3(0f, 0f, z + 13f), 3.8f, 4.4f, CamPlate.Mix(MWhite, 0.2f), 9);
            MsO(0f, z + 9f, 15f, 15f); MsO(0f, z + 12f, 15f, 15f); MsO(0f, z + 16f, 11f, 11f); MsO(0f, z + 18f, 5f, 5f); MsO(0f, z + 18.4f, 0.1f, 0.1f); MsLathe(steel, 20);  // its hood
            msGloss = 1f;
            MsBlob(0f, 0f, z + 1f, 18.4f, 18.4f, 17f, CamDome.Mix(MWhite, 0.06f));                               // the dome
            m3Bias = 1f;
            MsLimb(V3(10f, 0f, z - 1f), V3(20.6f, 0f, z - 3f), 5.4f, 6f, CamPlate.Mix(MWhite, 0.2f), 10);
            m3Bias = 3f;
            MsGlow(22f, 0f, z - 3f, 3.4f, 4.6f, 4.6f, lens); m3Bias = 4f; MsGlow(24.4f, 0f, z - 3f, 1.6f, 1.9f, 1.9f, lens.Mix(Rgba.White, 0.7f));
            m3Bias = 2f;
            MsGlow(b.x * -4f + 3f, 10f, z + 13f, 1.6f, 1.6f, 1.6f, alarm ? CamRed : rest ? CamGold.Darkened(0.5f) : CamGold);
            m3Bias = 0f;
        }

        /// On the floor under it: the lock filling, the alarm's pulse.
        void MsCameraTells(Enemy e, V2 pos, float r, float t)
        {
            float lockF = CamLock(e, t), u = (t * 2.2f) % 1f;
            if (e.Phase == Game.CamAlarm)
                Arc(pos, r + 6f + u * 26f, 2f, CamRed.WithAlpha(1f - u), 28);
            else if (lockF > 0f)
                Arc(pos, r + 6f, 2.5f, CamGold, 28, e.Facing - Mathf.PI * lockF, MathX.Tau * lockF);
        }

        /// A Hive Egg: a waxen egg in a cup of comb, the grub's shape alight in it, shaking just before it hatches.
        void MsEgg(Enemy e, Rgba col, float t)
        {
            if (BmEgg(e, t))
                return;  // (its Blender model: QueenKinBlender.cs)
            float left = MsEggLeft(), wob = left < 0.25f ? Mathf.Sin(t * 30f) * 2.4f : 0f, beat = 0.5f + 0.5f * Mathf.Sin(t * (left < 0.25f ? 12f : 3f) + e.Id);
            Rgba grub = new Rgba(0.62f, 0.8f, 0.24f);
            msGloss = 0.4f;
            MsO(0f, 0f, 21f, 21f); MsO(0f, 5f, 20f, 20f); MsO(0f, 11f, 16f, 16f); MsLathe(QHoney.Mix(BeeDark, 0.25f), 6, 0, 0f, 0.3f);
            msGloss = 1f;
            MsO(wob * 0.1f, 5f, 11f, 11f); MsO(wob * 0.3f, 14f, 18f, 18f); MsO(wob * 0.6f, 26f, 18.6f, 18.6f); MsO(wob * 0.9f, 38f, 13f, 13f); MsO(wob, 45f, 6.4f, 6.4f); MsO(wob, 48f, 0.4f, 0.4f); MsLathe(col, 18);
            m3Bias = 3f;
            for (int k = 0; k < 4; k++)                                                                           // the grub curled inside, glowing through toward you
            {
                Vector3 p = MsScreenward(V3(wob * 0.5f, 0f, 24f), 17f, (k - 1.5f) * 0.36f, Mathf.Sin(k * 1.05f) * -5f + 2f);
                MsGlow(p.x, p.y, p.z, 4.4f - k * 0.5f, 4.4f - k * 0.5f, 5f - k * 0.6f, grub.Mix(col, 0.5f - 0.35f * beat));
            }
            m3Bias = 2f;
            for (int k = 0; k < 5 && left < 0.4f - k * 0.07f; k++)                                                // cracking open
                MsVein(MsRound(k * 1.257f, 17.4f, 30f), MsRound(k * 1.257f + 0.4f, 13.4f, 38f), 0.7f, BeeDark);
            m3Bias = 0f;
        }

        /// A point on a figure's side turned `a` from the camera's direction, `r` out from `c`, `up` higher.
        Vector3 MsScreenward(Vector3 c, float r, float a, float up)
        {
            MsScreen(c, out Vector3 right, out Vector3 top, out Vector3 to);
            var flat = V3(to.x, to.y, 0f).normalized;
            var side = V3(-flat.y, flat.x, 0f);
            return c + (flat * Mathf.Cos(a) + side * Mathf.Sin(a)) * r + V3(0f, 0f, up);
        }

        /// How much of the eggs' time is left, 0..1.
        float MsEggLeft()
        {
            var q = game.TheQueen()?.Queen;
            return q != null && q.Turn == QueenTurn.Eggs ? Mathf.Clamp01(1f - (q.TurnT - 0.6f) / 6f) : 1f;
        }

        void MsEggTells(Enemy e, V2 pos, float r, float t)
        {
            float left = MsEggLeft();
            Arc(pos, r + 12f, 3f, left < 0.25f ? new Rgba(1f, 0.35f, 0.24f, 0.9f) : Rgba.Gold.WithAlpha(0.85f), 32, -MathX.Pi / 2f, MathX.Tau * left);
        }

        /// A Reaper Pillar: a fluted column on a plinth, both Twins' sigils on it, their gold flame in the bowl on top.
        void MsPillar(Enemy e, Rgba col, float t)
        {
            Rgba stone = new Rgba(0.36f, 0.31f, 0.48f), pale = new Rgba(0.52f, 0.47f, 0.68f);
            msGloss = 0.15f;
            MsBox(0f, 0f, 3f, 21f, 21f, 3f, 1.2f, stone.Darkened(0.25f)); MsBox(0f, 0f, 8f, 17.6f, 17.6f, 2.4f, 1f, pale);
            MsO(0f, 9f, 15f, 15f); MsO(0f, 14f, 13.4f, 13.4f); MsO(0f, 52f, 12.4f, 12.4f); MsO(0f, 57f, 15f, 15f); MsLathe(stone, 20, 0, 0.7f);
            MsBox(0f, 0f, 59f, 16.6f, 16.6f, 2.4f, 1f, pale);
            MsO(0f, 61f, 7f, 7f); MsO(0f, 66f, 13f, 13f); MsO(0f, 68f, 13.6f, 13.6f); MsO(0f, 67f, 9f, 9f); MsLathe(stone.Darkened(0.2f), 16);
            for (int k = 0; k < 5; k++)                                                                           // the fire: tongues round a pale heart
            {
                float a = k * 1.257f, lick = Mathf.Sin(t * 9f + k * 2.1f + e.Id);
                MsSpike(MsRound(a, 5f, 68f), MsRound(a + 0.3f * lick, 2.4f, 82f + 4f * lick), 4.6f, DualGold, 7);
            }
            MsSpike(V3(0f, 0f, 68f), V3(Mathf.Sin(t * 7f) * 2f, 0f, 92f + 3f * Mathf.Sin(t * 11f)), 6.4f, DualGold.Mix(Rgba.White, 0.15f), 8);
            m3Bias = 6f; MsGlow(0f, 0f, 73f, 4f, 4f, 5f, new Rgba(1f, 0.97f, 0.85f)); m3Bias = 0f; MsGlow(0f, 0f, 76f, 15f, 15f, 17f, DualGold.WithAlpha(0.14f));
            for (int k = 0; k < 4; k++)                                                                           // on its four sides, dusk and dawn by turns
            {
                float a = k * 1.571f + 0.785f;
                Vector3 c = MsRound(a, 13.4f, 36f), s = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                m3Bias = 3f;
                if (k % 2 == 0)
                    for (int i = 0; i < 10; i++)
                    {
                        float b0 = -1.9f + i * 0.38f, b1 = b0 + 0.38f;
                        MsVein(c - (s * Mathf.Cos(b0) - Vector3.forward * Mathf.Sin(b0)) * 6f, c - (s * Mathf.Cos(b1) - Vector3.forward * Mathf.Sin(b1)) * 6f, 1.5f - Mathf.Abs(i - 4.5f) * 0.25f, DuskCol);
                    }
                else
                {
                    MsGlow(c.x, c.y, c.z, 2.4f, 2.4f, 2.4f, DawnCol);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 d = s * Mathf.Cos(i * 0.785f) + Vector3.forward * Mathf.Sin(i * 0.785f);
                        MsVein(c + d * 3.8f, c + d * 7f, 0.6f, DawnCol);
                    }
                }
                m3Bias = 0f;
            }
        }

        /// A Morsel: a joint of meat on its bone, glistening.
        void MsMeat(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;  // (its Blender model: LarderBlender.cs)
            float bob = Mathf.Sin(t * 5f + e.Id) * 1.4f, z = 18f + bob;
            Rgba bone = new Rgba(0.96f, 0.92f, 0.82f), fat = new Rgba(1f, 0.78f, 0.62f);
            Vector3 ax = V3(0.94f, 0f, 0.34f), up = V3(-0.34f, 0f, 0.94f), c = V3(-3f, 0f, z);
            msGloss = 0.9f;
            MsBlob(c, ax, Vector3.up, up, 17f, 14f, 13f, col); MsBlob(c - ax * 7f, ax, Vector3.up, up, 12f, 14.6f, 12.6f, col.Darkened(0.12f));
            m3Bias = 0.8f;
            MsBlob(c + up * 3f - ax * 2f, ax, Vector3.up, up, 12f, 9f, 11f, fat);
            m3Bias = 0f;
            msGloss = 0.4f;
            MsLimb(c + ax * 12f, c + ax * 26f, 3f, 2.8f, bone, 8);
            for (int s = -1; s <= 1; s += 2)
                MsBlob(c + ax * 27f + V3(0f, s * 2.8f, 0f), ax, Vector3.up, up, 3.4f, 3.4f, 3.4f, bone);
        }

        /// Ball Lightning: a white-hot heart in a shell of blue, bolts crawling round it; blinking out at the end.
        void MsBallBolt(Enemy e, Rgba col, float t)
        {
            if (BmBallLightning(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            Vector3 c = V3(0f, 0f, 30f + Mathf.Sin(t * 2.6f + e.Id) * 2f);
            bool dying = e.T > Game.BallLife - 0.7f && Mathf.Sin(t * 40f) > 0f;
            MsGlow(c.x, c.y, c.z, 9f, 9f, 9f, Rgba.White); MsGlow(c.x, c.y, c.z, 14f, 14f, 14f, StormWhite.WithAlpha(0.45f)); MsGlow(c.x, c.y, c.z, 22f, 22f, 22f, (dying ? Rgba.White : StormBlue).WithAlpha(0.3f));
            int seed = (int)(t * 20f) + e.Id;
            for (int k = 0; k < 6; k++)
            {
                float a = t * 7f + e.Id + k * 1.047f, b = a + 1f, q = Mathf.Sin(a * 1.7f), w = Mathf.Sin(b * 2.3f);
                MsArcing(c + MsRound(a, 21f * Mathf.Sqrt(1f - q * q * 0.8f), q * 17f), c + MsRound(b, 25f * Mathf.Sqrt(1f - w * w * 0.8f), w * 20f), 1f, StormWhite, seed + k, 3);
            }
        }

        /// A Hive Bomber: a fat bee with a lit fuse of a sting; red hot in its dive.
        void MsBomber(Enemy e, Rgba col, float t)
        {
            bool diving = e.Phase == 2;
            if (BmBomber(e, diving, diving ? 34f : 14f, t))
                return;  // (its Blender model: QueenKinBlender.cs)
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (diving ? 34f : 14f) + e.Id);
            Rgba hot = diving ? new Rgba(1f, 0.28f, 0.12f) : Rgba.Gold;
            MsBeelet(new Rgba(1f, 0.72f, 0.18f).Mix(hot, diving ? 0.4f * pulse : 0f), BeeDark, 2.6f, e.Id, t);
            m3Bias = 2f;
            MsGlow(-38f, 0f, 9.6f, 2.6f + 1.6f * pulse, 2.6f + 1.6f * pulse, 2.6f + 1.6f * pulse, hot.Mix(Rgba.White, 0.4f)); MsGlow(-38f, 0f, 9.6f, 6f + 3f * pulse, 6f + 3f * pulse, 6f + 3f * pulse, hot.WithAlpha(0.3f));
            m3Bias = 0f;
        }

        void MsBomberTells(Enemy e, V2 pos, float r, float t)
        {
            if (e.Phase != 2)
                return;
            V2 dir = V2.FromAngle(e.Facing);
            DashedLine(pos + dir * (r + 4f), pos + dir * 130f, 2f, new Rgba(1f, 0.4f, 0.25f, 0.55f));
            Circle(pos, r + 9f, new Rgba(1f, 0.28f, 0.12f, 0.25f), 16);
        }

        // --- The Cell Door ----------------------------------------------------------------------------------------------------

        /// A Cell Door on its wall: a concrete frame with a striped lintel, the prisoner in the dark behind barred steel that slides aside, a beacon
        /// turning on top; jammed, a chain and padlock across it. `w`: the wall's middle, `f` out of it. False: none in this view.
        bool MsCellGate(Enemy e, V2 w, V2 f, float half, float swing, bool jammed, float t)
        {
            if (!MsFigures)
                return false;
            V2 at = w + f * (Rooms.WallT * 0.5f + 1f);
            if (!PvModelBegin(at + f * 14f))
                return false;
            const float top = 58f, deep = 11f;
            float face = f.Angle, warn = DoorWarn(e), slide = swing * half * 2f;
            bool live = e.Phase == 1;
            float on = live ? (e.PhaseT > 0f || warn > 0f ? 1f : 0.55f + 0.45f * Mathf.Sin(t * 6f)) : 0f;
            MsBegin(at, face, 1f, jammed ? CellSteelLit : AlarmRed.Mix(CellSteelLit, 1f - on), 66f);
            mWhite = e.Flash > 0f || JuiceFlash(e) ? 0.7f * HitFlashMix(e) : 0f;
            Rgba wall = WallConcrete.Mix(MWhite, 0.12f), skin = new Rgba(0.78f, 0.6f, 0.47f).Darkened(0.3f - 0.3f * warn), suit = new Rgba(0.95f, 0.5f, 0.12f).Darkened(0.35f - 0.3f * warn);
            msGloss = 0.1f;
            msPlain = true;
            MsBox(0.6f, 0f, top * 0.5f, 0.6f, half + 8f, top * 0.5f, 0.1f, new Rgba(0.04f, 0.04f, 0.06f).Mix(CellGlow, live ? 0.12f + 0.3f * Mathf.Max(warn, swing) : 0f));
            msPlain = false;
            if (!jammed && swing <= 0f)                                                                           // the prisoner, coming to the bars as it's due
            {
                float y = Mathf.Lerp(half * 0.45f * Mathf.Sin(t * 0.9f + e.Id), 0f, warn), x = 4f + 2f * warn;
                m3Bias = 1f;
                MsO(x, 1f, 2.6f, 7f); MsO(x, 20f, 3f, 8.4f); MsO(x, 32f, 3.2f, 11f); MsO(x, 37f, 2f, 5f);
                var keep = msFo; msFo += msFy * y; MsLathe(suit, 12); msFo = keep;
                MsBlob(x, y, 43f, 4.4f, 5.4f, 6f, skin);
                for (int s = -1; s <= 1 && warn > 0.3f; s += 2)
                {
                    MsLimb(V3(x, y + s * 9f, 33f), V3(deep - 1f, y + s * 9.6f, 31f), 2.4f, 2f, suit, 6); MsBlob(deep, y + s * 9.6f, 31f, 2.6f, 2.6f, 2.6f, skin);
                }
            }
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(deep * 0.5f, s * (half + 5.5f), top * 0.5f, deep * 0.5f, 5.5f, top * 0.5f, 1.2f, wall);
                for (int k = 0; k < 3; k++)
                    MsBlob(deep, s * (half + 5.5f), 12f + k * 17f, 0.9f, 1.4f, 1.4f, WallEdge);
            }
            m3Bias = 6f;
            MsBox(deep * 0.5f + 0.6f, 0f, 1.6f, deep * 0.5f + 1f, half + 11f, 1.6f, 0.6f, wall);                  // the sill
            m3Bias = 2f;
            MsBox(deep * 0.5f + 0.6f, 0f, top + 5f, deep * 0.5f + 1f, half + 12f, 5.4f, 1.2f, wall);              // the lintel, striped
            m3Bias = 3f;
            for (int k = 0; k < 7; k++)
                MsVein(V3(deep + 2.2f, -half - 6f + k * (half * 2f + 6f) / 6f, top + 1.6f), V3(deep + 2.2f, -half + k * (half * 2f + 6f) / 6f, top + 8.4f), 1.7f, SignYellow);
            msGloss = 0.9f;
            m3Bias = 1.5f;
            for (int k = 0; k <= 7; k++)
            {
                float y = -half + half * 2f * k / 7f + slide;
                if (y <= half + 0.5f)                                                                             // (else in the wall)
                    MsLimb(V3(deep - 2f, y, 1f), V3(deep - 2f, y, top), 1.7f, 1.7f, CellSteelLit, 7);
            }
            m3Bias = 3f;
            for (int k = 0; k < 2 && slide < half * 2f - 1f; k++)
                MsBox(deep - 2f, slide * 0.5f, 14f + k * 26f, 1.5f, half - slide * 0.5f, 2.2f, 0.6f, CellSteel.Mix(MWhite, 0.1f));
            if (!jammed)
                MsBox(deep, -half + slide + 5f, 27f, 2.2f, 3.4f, 4.4f, 0.8f, KeyBrass);
            else
            {
                m3Bias = 4f;
                for (int k = 0; k < 9; k++)                                                                       // the chain, sagging
                {
                    float u = -1f + 2f * k / 8f;
                    MsBlob(V3(deep + 2.4f, u * (half + 4f), 33f + 6f * u * u), Vector3.right, Vector3.up, Vector3.forward, k % 2 == 0 ? 1.2f : 2f, 3.8f, k % 2 == 0 ? 2.4f : 1.4f, new Rgba(0.75f, 0.77f, 0.82f));
                }
                MsBox(deep + 4f, 0f, 27f, 2.2f, 5f, 4.4f, 1f, new Rgba(0.88f, 0.26f, 0.2f));
            }
            m3Bias = 3f;
            MsO(deep * 0.5f, top + 10f, 6.4f, 6.4f); MsO(deep * 0.5f, top + 13f, 6.4f, 6.4f); MsO(deep * 0.5f, top + 13.4f, 0.1f, 0.1f); MsLathe(new Rgba(0.3f, 0.31f, 0.35f), 12);  // the beacon
            MsGlow(deep * 0.5f, 0f, top + 15f, 5f, 5f, 6f, new Rgba(0.32f, 0.07f, 0.07f).Mix(AlarmRed, on));
            if (on > 0.02f)
            {
                float spin = t * Mathf.Lerp(3f, 12f, Mathf.Max(warn, swing > 0f ? 1f : 0f));
                m3Bias = 4f; MsVein(V3(deep * 0.5f, 0f, top + 17f) - MsRound(spin, 4.4f, 0f), V3(deep * 0.5f, 0f, top + 17f) + MsRound(spin, 4.4f, 0f), 1.4f, AlarmHot);
                MsGlow(deep * 0.5f, 0f, top + 15f, 13f, 13f, 14f, AlarmRed.WithAlpha(0.22f * on));
            }
            m3Bias = 0f;
            MsEnd(MsMinionIds - 1 - e.Id, face, 0);
            mWhite = 0f;
            PvModelEnd();
            return true;
        }
    }
}
