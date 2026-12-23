using UnityEngine;

namespace Arena
{
    /// The Warden's faction as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): officers in pressed uniforms, prisoners
    /// in orange. What they hold swings, points and throws as in OfficerLook.cs, WardenLook.cs, SecurityLook.cs and PrisonLook.cs.
    ///   Guard  khaki, a nightstick (a Sergeant: gold chevrons)   Riot Shield  a slab of steel      Gas Grenadier  a gas hood, a canister
    ///   Taser Guard  hi-vis, a taser       Security Guard  navy, a pistol       Turnkey  overalls, a ring of keys, a hammer
    ///   Rioter  a brawler, a bottle, or a ball and chain    Shiv  a hood, or twin shanks    Thug  a hulk with taped fists    Riot Captain  a tower shield
    public partial class ArenaApp
    {
        static readonly Rgba MsNavy = new Rgba(0.2f, 0.26f, 0.44f), MsSlacks = new Rgba(0.16f, 0.19f, 0.28f), MsHiVis = new Rgba(1f, 0.86f, 0.25f);

        /// An officer from boots to collar: slacks, a pressed shirt, a tie, a badge, the duty belt and its radio; how far it bobs.
        float MsOfficer(Enemy e, Rgba shirt, Rgba badge, float broad = 1f)
        {
            float b = MsLegs(e, 18f, 5.8f, 3.4f, MsSlacks, MsSlacks, MsBoot);
            msGloss = 0.1f;
            MsO(0f, 13f + b, 6.8f * broad, 8.6f * broad); MsO(0f, 18f + b, 6.8f * broad, 8.6f * broad); MsO(0.6f, 26f + b, 8f * broad, 11f * broad); MsO(0f, 32f + b, 6f * broad, 9.6f * broad); MsO(0f, 35.4f + b, 3f, 3.8f);
            MsLathe(shirt, 16);
            m3Bias = 1f;
            MsO(0f, 15.4f + b, 7.7f * broad, 9.5f * broad); MsO(0f, 18.4f + b, 7.7f * broad, 9.5f * broad); MsLathe(MsBoot, 16);
            msGloss = 0.8f;
            MsBox(7.8f * broad, 0f, 17f + b, 0.9f, 1.9f, 1.5f, 0.4f, badge);
            if (msSeg >= 1f)
                MsBox(0.5f, -9.6f * broad, 16f + b, 2.4f, 1.6f, 3f, 0.6f, MsGun);       // the radio and a pouch
            if (msSeg >= 1f)
                MsBox(0.5f, 9.6f * broad, 16f + b, 2.4f, 1.6f, 2.4f, 0.6f, MsLeather);
            m3Bias = 1.6f;
            msGloss = 0.1f;
            MsLimb(V3(6.4f * broad, 0f, 33f + b), V3(8.6f * broad, 0f, 23f + b), 0.9f, 1.5f, MsBoot, 5);  // the tie
            msGloss = 1f;
            MsBlob(8f * broad, 4.6f * broad, 28.6f + b, 0.9f, 1.8f, 2.1f, badge);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                MsBlob(0f, s * 10.4f * broad, 32.4f + b, 4.2f, 3.6f, 3f, shirt);
            return b;
        }

        /// An officer's face under a peaked cap, its badge lit.
        void MsPeakedCap(Rgba crown, Rgba band, Rgba badge, float b, float yaw = 0f)
        {
            MsPart(V3(1f, 0f, 40.4f + b), 0.04f, yaw);
            msGloss = 0.15f;
            MsBlob(0f, 0f, 0f, 5.8f, 5.6f, 6.4f, OfficerSkin);
            m3Bias = 1.5f;
            if (msSeg >= 1f)
                MsBlob(6f, 0f, -0.8f, 1.2f, 1.1f, 1.3f, OfficerSkin.Mix(new Rgba(0.85f, 0.4f, 0.3f), 0.25f));
            for (int s = -1; s <= 1 && msSeg >= 0.6f; s += 2)
                MsGlow(5.4f, s * 2.1f, 0.9f, 0.7f, 0.9f, 1f, MsBoot);
            m3Bias = 0f;
            MsO(0f, 2.6f, 6.4f, 6.3f); MsO(0f, 5.4f, 6.6f, 6.5f);
            MsLathe(band, 16);
            MsO(-0.2f, 5f, 6.8f, 6.8f); MsO(-0.4f, 8.6f, 9.6f, 9.8f); MsO(-0.6f, 10.4f, 8.6f, 8.8f); MsO(-0.6f, 11.2f, 3f, 3f);
            MsLathe(crown, 16);
            msGloss = 1f;
            m3Bias = 1f;
            for (int k = 0; k < 7; k++)                                          // the peak
            {
                float a = -1.05f + k * 0.35f;
                MsE(MsRound(a, 6.2f, 3f), V3(Mathf.Cos(a) * 11.4f, Mathf.Sin(a) * 9f, 1.4f));
            }
            MsSheet(MsBoot);
            m3Bias = 3f;
            MsBlob(8.6f, 0f, 7f, 0.9f, 1.9f, 1.9f, badge);
            m3Bias = 0f;
            MsWhole();
        }

        /// A nightstick from `hand` along `d`, `len` past it, its side handle.
        void MsBaton(Vector3 hand, Vector3 d, float len)
        {
            msGloss = 0.9f;
            MsLimb(hand - d * 6f, hand + d * len, 1.7f, 1.8f, GuardBaton, 8);
            Vector3 q = Vector3.Cross(Vector3.forward, d).normalized;
            MsLimb(hand + d * 2.6f, hand + d * 2.6f - q * 8f, 1.5f, 1.5f, GuardBaton, 7);
        }

        void MsGuard(Enemy e, Rgba col, float t)
        {
            float ba = e.Facing - GuardBatonAngle(e, t, out float wind, out float swing), ready = GuardReady(e);
            bool sarge = e.Variant == EnemyVariant.Sergeant, idle = e.LarderStage == Game.LarderIdle;
            float b = MsOfficer(e, GuardShirt.Mix(col, 0.12f), GuardBadge), reach = 1.05f * MsUnits, h = 25f + b + (swing >= 0f ? 0f : wind * 10f);
            Vector3 hand = V3(Mathf.Cos(ba) * reach, Mathf.Sin(ba) * reach, h);
            float rise = swing >= 0f ? 0f : 0.25f + 0.5f * wind;
            if (idle)
            {
                hand = Vector3.Lerp(V3(11f, 13f, 20f + b), hand, ready);
                rise = 0.45f;
            }
            Vector3 d = V3(Mathf.Cos(ba) * Mathf.Cos(rise), Mathf.Sin(ba) * Mathf.Cos(rise), Mathf.Sin(rise));
            MsHands(hand, V3(13f, -11f, 21f + b), GuardShirt, OfficerSkin, b, 0.92f);
            MsBaton(hand, d, 1.6f * MsUnits);
            if (wind > 0f && swing < 0f)
            {
                Vector3 tip = hand + d * (1.6f * MsUnits + 2f);
                MsGlow(tip.x, tip.y, tip.z, 1.5f + 2.6f * wind, 1.5f + 2.6f * wind, 1.5f + 2.6f * wind, new Rgba(1f, 0.9f, 0.6f));
            }
            if (sarge)
            {
                m3Bias = 2f;
                for (int s = -1; s <= 1; s += 2)                                  // gold chevrons down each sleeve
                    for (int k = 0; k < 2; k++)
                    {
                        MsVein(V3(4f, s * 13.4f, 33.4f - k * 3f + b), V3(0f, s * 14.6f, 31f - k * 3f + b), 0.8f, GuardBadge);
                        MsVein(V3(0f, s * 14.6f, 31f - k * 3f + b), V3(-4f, s * 13.4f, 33.4f - k * 3f + b), 0.8f, GuardBadge);
                    }
                m3Bias = 0f;
            }
            MsPeakedCap(GuardCap, sarge ? GuardBadge : MsBoot, GuardBadge, b, GuardBodyTwist(e, wind, swing) * -0.35f);
        }

        /// The Riot Shield: riot armour and a visored helmet behind a wide slab of steel with a window; driven out in the bash, held low
        /// after it. Broken, it's gone, and it flails its stick.
        void MsRiotShield(Enemy e, Rgba col, float t)
        {
            byte st = Game.RiotState(e), crack = Game.RiotCrack(e);
            bool broken = crack >= Game.RiotCracked, low = st == Game.RiotLow, lunge = st == Game.RiotLunging;
            float wind = st == Game.RiotWinding ? Mathf.Max(0f, LungeWindT(e, t)) : 0f;
            Rgba plate = new Rgba(0.19f, 0.22f, 0.31f), steel = RiotSteel;
            float b = MsLegs(e, 17f, 6.4f, 4f, RiotFatigues.Mix(MsBoot, 0.35f), plate, MsBoot, 7f);
            MsTorso(RiotFatigues, plate, MsBoot, b, 1.08f);
            m3Bias = 2f;
            MsBox(9.4f, 0f, 29f + b, 0.7f, 6f, 1.3f, 0.4f, new Rgba(0.95f, 0.95f, 0.88f));
            m3Bias = 0f;
            float x = lunge ? 38f : 32f - 10f * wind, y = low ? 20f : 0f, z = low ? 15f : 24f;
            Vector3 grip = V3(9f, 17f, 24f + b);
            MsHands(broken ? grip : V3(x - 5f, y + 11f, z + 1f), broken ? V3(13f, -12f, 21f + b) : V3(x - 5f, y - 11f, z + 1f), RiotFatigues, OfficerGlove, b, 1.08f);
            if (broken)
            {
                float a = 0.9f * Mathf.Sin(t * 18f + e.Id);
                MsBaton(grip, V3(Mathf.Cos(a) * 0.9f, Mathf.Sin(a) * 0.9f, 0.44f), 36f);
            }
            MsHelm(plate, new Rgba(0.65f, 0.85f, 1f), RiotSteel, b);
            if (st == Game.RiotStaggered)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = MsRound(t * 6f + k * MathX.Tau / 3f, 11f, 53f + b);
                    MsGlow(p.x, p.y, p.z, 1.8f, 1.8f, 1.8f, new Rgba(1f, 0.95f, 0.6f));
                }
            if (broken)
                return;
            Rgba face = steel.Mix(Rgba.White, lunge ? 0.6f : 0.5f * wind).Mix(MsBoot, 0.1f * crack);
            MsPart(V3(x, y, z + (low ? 0f : b)), low ? 0.4f : -0.06f);
            msGloss = 1f;
            float over = MsFront() ? 7f : 0f;                                      // (from the front it hides the gloves on its grips)
            m3Bias = over;
            float half = low ? 24f : 36f;
            MsBox(0f, 0f, 0f, 2.6f, half, 20f, 1.6f, face);
            m3Bias = over + 3f;
            MsBox(2.6f, 0f, 11f, 0.8f, half * 0.5f, 3.6f, 0.5f, new Rgba(0.12f, 0.17f, 0.29f));   // the window
            MsGlow(3.4f, -half * 0.2f, 12f, 0.5f, half * 0.16f, 0.9f, new Rgba(0.75f, 0.9f, 1f));
            MsBox(2.6f, 0f, -4f, 0.8f, half * 0.62f, 2.2f, 0.5f, col.Mix(Rgba.White, 0.35f));       // the stripe
            m3Bias = over + 4f;
            for (int k = 0; k < crack * 2; k++)
            {
                float u = -0.85f + 1.7f * (((e.Id * 37 + k * 61) % 97) / 96f), v = 16f - (k * 11) % 20;
                MsVein(V3(3.4f, half * u, v), V3(3.4f, half * u + (k % 2 == 0 ? 5f : -5f), v - 8f), 0.8f, MsBoot);
                MsVein(V3(3.4f, half * u + (k % 2 == 0 ? 5f : -5f), v - 8f), V3(3.4f, half * u + (k % 2 == 0 ? -2f : 2f), v - 15f), 0.8f, MsBoot);
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// The Gas Grenadier: olive fatigues, a bandolier of canisters, a rubber hood with two round lenses that light amber as it throws.
        void MsGrenadier(Enemy e, Rgba col, float t)
        {
            Rgba hood = new Rgba(0.33f, 0.37f, 0.33f), lens = GasGreen;
            float b = MsOfficer(e, GrenOlive.Mix(MsBoot, 0.15f), GasGreen, 1.04f), glow = 0f;
            bool has = true;
            Vector3 hand = V3(17f, 15f, 27f + b);
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                GasHand(age, throwAt, flight, out float u, out float v, out float z, out has);
                hand = V3(u * MsUnits, v * MsUnits, 27f + b + z / mU);
                float tell = Mathf.Max(0.01f, throwAt - Mathf.Min(Game.GrenadierSwing, throwAt));
                glow = age < throwAt ? Mathf.Clamp01(age / tell) : 0f;
            }
            Rgba can = GasGreen.Mix(GasLobAmber, 0.6f * glow);
            msGloss = 0.2f;
            m3Bias = 1.4f;
            MsLimb(V3(6.4f, -8f, 31f + b), V3(9.6f, 1f, 25f + b), 1.5f, 1.5f, MsLeather, 6);  // the bandolier
            MsLimb(V3(9.6f, 1f, 25f + b), V3(7f, 9f, 19f + b), 1.5f, 1.5f, MsLeather, 6);
            m3Bias = 2.2f;
            for (int k = 0; k < 3 && msSeg >= 0.6f; k++)
                MsLimb(V3(9f + (k == 1 ? 1.4f : 0f), -5.4f + k * 5.6f, 31f - k * 4f + b), V3(9f + (k == 1 ? 1.4f : 0f), -5.4f + k * 5.6f, 26f - k * 4f + b), 1.7f, 1.7f, GasGreen, 7);
            m3Bias = 0f;
            MsHands(hand, V3(14f, -10f, 23f + b), GrenOlive, OfficerGlove, b, 0.96f);
            if (has)
            {
                msGloss = 0.9f;
                MsLimb(hand + V3(1f, 0f, 0f), hand + V3(1f, 0f, 9f), 3.4f, 3.4f, can, 10);
                MsLimb(hand + V3(1f, 0f, 9f), hand + V3(1f, 0f, 11f), 2.4f, 2f, MsGun, 8);
                float puff = MathX.Fmod(t * 0.8f + e.Id * 0.37f, 1f);
                MsGlow(hand.x + 1f, hand.y, hand.z + 14f + puff * 9f, 2f + puff * 4f, 2f + puff * 4f, 2f + puff * 4f, GasGreen.WithAlpha(0.45f * (1f - puff)));
            }
            MsPart(V3(1f, 0f, 40.4f + b), 0.04f);
            msGloss = 0.6f;
            MsBlob(0f, 0f, 0f, 7f, 6.8f, 7.8f, hood);
            MsLimb(V3(5f, 0f, -3f), V3(9.6f, 0f, -5f), 3f, 3f, MsGun, 10);          // the filter
            m3Bias = 1.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(5f, s * 3f, 1.4f, 1.7f, 2.6f, 2.6f, MsGun);
                m3Bias = 2.6f;
                MsGlow(6.4f, s * 3f, 1.4f, 0.9f, 1.9f, 1.9f, lens.Mix(GasLobAmber, glow).Mix(Rgba.White, 0.15f));
                m3Bias = 1.6f;
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// The Taser Guard: slate shirt, a hi-vis vest, both hands on a yellow-banded taser that crackles as it charges.
        void MsTaserGuard(Enemy e, Rgba col, float t)
        {
            float k2 = 0f;
            if (e.Winding)
                k2 = aimSince.TryGetValue(e.Id, out float since) ? MathX.Clamp01((t - since) / Game.WindUpOf(e.Type)) : 1f;
            float b = MsOfficer(e, TaserShirt, TaserCharge), z = 27f + b;
            m3Bias = 1.3f;
            msGloss = 0.4f;
            MsO(0.6f, 22f + b, 8.4f, 10.9f); MsO(0.6f, 24.6f + b, 8.7f, 11.5f); MsLathe(MsHiVis, 16);
            for (int s = -1; s <= 1; s += 2)
                MsLimb(V3(8.4f, s * 5f, 25f + b), V3(4.4f, s * 6.4f, 34f + b), 1.3f, 1.3f, MsHiVis, 6);
            m3Bias = 0f;
            Vector3 grip = V3(25f, 0f, z);
            MsHands(grip + V3(0f, 2.6f, -2f), grip + V3(0f, -2.6f, -2f), TaserShirt, OfficerGlove, b, 0.92f);
            msGloss = 0.8f;
            MsBox(32f, 0f, z + 1f, 9f, 2.8f, 3f, 1f, new Rgba(0.8f, 0.84f, 0.92f));
            MsBox(37f, 0f, z + 1f, 1.6f, 3.2f, 3.4f, 0.6f, MsHiVis);
            MsBox(27f, 0f, z - 4f, 2.2f, 1.8f, 4f, 0.7f, MsGun);
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(41f, s * 2f, z + 1f), V3(46f, s * 3f, z + 1f), 0.8f, 0.7f, MsSteel, 5);
                MsGlow(47f, s * 3f, z + 1f, 1.3f + 1.4f * k2, 1.3f + 1.4f * k2, 1.3f + 1.4f * k2, TaserCharge);
            }
            if (k2 > 0f)
            {
                MsGlow(48f, 0f, z + 1f, 5f + 8f * k2, 5f + 8f * k2, 5f + 8f * k2, TaserCharge.WithAlpha(0.3f * k2));
                Vector3 p = V3(47f, -3f, z + 1f);
                int seed = (int)(t * 30f) + e.Id;
                for (int j = 1; j <= 3; j++)
                {
                    Vector3 q = j == 3 ? V3(47f, 3f, z + 1f) : V3(47f + OrbHash(seed + j) * 8f * k2, -3f + j * 2f, z + 1f + (OrbHash(seed + j * 7) - 0.5f) * 9f * k2);
                    MsLimb(p, q, 0.8f, 0.8f, Rgba.White, 5);
                    p = q;
                }
            }
            MsPeakedCap(new Rgba(0.17f, 0.2f, 0.29f), MsBoot, TaserCharge, b);
        }

        /// The Security Guard: a navy uniform, a silver badge, a pistol: levelled, kicking with each shot, dropped to its hip for a new magazine.
        void MsSecurity(Enemy e, Rgba col, float t)
        {
            bool reloading = e.Phase == 0;
            float rk = reloading ? Mathf.Clamp01(e.SeenT / Game.SecurityReload) : 0f, recoil = !reloading && e.Phase < Game.SecurityMag ? Mathf.Clamp01(1f - e.SeenT * 7f) : 0f;
            float k = MsUnits / 15f, w = reloading ? SecEase(Mathf.Min(rk / 0.14f, 1f)) * (1f - SecEase((rk - 0.9f) / 0.1f)) : 0f;
            Rgba navy = MsNavy, silver = new Rgba(0.85f, 0.88f, 0.93f);
            float b = MsOfficer(e, navy, silver, 1.05f), aim = e.Winding ? 1f : 0.35f;
            Vector3 grip = V3((SecLerp(SecLerp(15f, 20f, aim), 11f, w) - recoil * 3.5f) * k, SecLerp(0f, 9f, w) * k, 28f + b - 5f * w + recoil * 2f);
            float mu = SecEase(Mathf.Clamp01((rk - 0.5f) / 0.26f));
            Vector3 left = reloading ? Vector3.Lerp(V3(6f, -11f, 18f + b), grip + V3(0f, 0f, -6f), mu) : grip + V3(-1f, -2.6f, -2f);
            MsHands(grip + V3(-1f, 1.4f, -2f), left, navy, OfficerGlove, b, 0.96f);
            MsPart(grip, -0.35f * w - 0.25f * recoil, 0.5f * w);
            msGloss = 1f;
            MsBox(9f, 0f, 1f, 10f, 2f, 1.7f, 0.6f, MsGun);
            MsBox(8.5f - recoil * 5f, 0f, 4.2f, 10.6f, 2.3f, 1.8f, 0.7f, silver.Mix(MsGun, 0.15f));   // the slide
            MsBox(0f, 0f, -3f, 2.6f, 1.8f, 4.6f, 0.8f, MsGun);
            MsLimb(V3(18f, 0f, 3.6f), V3(22f, 0f, 3.6f), 1.2f, 1.2f, MsGun, 7);
            if (!reloading && aim > 0.5f)
                MsGlow(18f, 0f, 6.6f, 0.9f, 0.9f, 0.9f, Hex(0xffb02e));
            if (recoil > 0.55f)
            {
                float fk = (recoil - 0.55f) / 0.45f;
                MsSpike(V3(22f, 0f, 3.6f), V3(26f + 24f * fk, 0f, 3.6f), 4.6f * fk, Hex(0xfff4c8), 6);
                MsGlow(24f, 0f, 3.6f, 9f * fk, 9f * fk, 9f * fk, Hex(0xffc866).WithAlpha(0.5f));
            }
            MsWhole();
            if (rk > 0.5f && rk < 0.76f)                                          // the fresh magazine in its left hand, the old one falling
                MsBox(left.x, left.y, left.z + 4f, 2f, 1.5f, 4f, 0.5f, silver);
            if (reloading && rk > 0.15f && rk < 0.42f)
            {
                float df = (rk - 0.15f) / 0.27f;
                MsPart(V3(grip.x, grip.y, Mathf.Max(2f, grip.z - 8f - 24f * df * df)), df * 3f);
                MsBox(0f, 0f, 0f, 2f, 1.5f, 4f, 0.5f, silver);
                MsWhole();
            }
            MsPeakedCap(new Rgba(0.13f, 0.17f, 0.3f), silver.Mix(MsBoot, 0.5f), silver, b);
        }

        /// The Turnkey: mustard overalls and a beanie, a great ring of keys at its hip; bent over its trap as it plants, hammering as it builds.
        void MsTurnkey(Enemy e, Rgba col, float t)
        {
            bool planting = e.Phase == 2, building = e.Phase == 3;
            float lift = Mathf.Abs(Mathf.Sin(t * 9f)), sway = Mathf.Sin(t * (planting || building ? 3f : 11f) + e.Id) * 0.5f;
            Rgba under = new Rgba(0.36f, 0.4f, 0.5f), cloth = TurnkeyOveralls, strap = new Rgba(0.5f, 0.4f, 0.2f), glove = new Rgba(0.34f, 0.28f, 0.2f);
            float b = MsLegs(e, 17f, 6f, 3.8f, cloth, cloth, MsLeather) - (planting ? 4f : 0f);
            msGloss = 0.1f;
            MsO(0.6f, 21f + b, 8.4f, 10.4f); MsO(0.6f, 27f + b, 8f, 11f); MsO(0f, 32f + b, 6f, 9.4f); MsO(0f, 35f + b, 3f, 4f);
            MsLathe(under, 16);
            MsO(0f, 11.6f + b, 8.8f, 10.4f); MsO(0.6f, 18f + b, 9.2f, 11.2f); MsO(0.6f, 24f + b, 9f, 11.2f); MsO(0.6f, 24.6f + b, 7.6f, 9.8f); MsLathe(cloth, 16);
            m3Bias = 1.2f;
            MsBox(7f, 0f, 27f + b, 2.4f, 5.6f, 4.6f, 1f, cloth);                     // the bib and its straps
            m3Bias = 1.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(8.8f, s * 4.6f, 30f + b), V3(2f, s * 6.4f, 35f + b), 1.2f, 1.2f, strap, 6);
                MsLimb(V3(2f, s * 6.4f, 35f + b), V3(-8f, s * 4f, 25f + b), 1.2f, 1.2f, strap, 6);
                MsGlow(9.6f, s * 4.4f, 30f + b, 0.7f, 0.9f, 0.9f, KeyBrass);
            }
            m3Bias = 0f;
            Vector3 hip = V3(1f, -12f, 16f + b), ring = hip + V3(-Mathf.Sin(sway) * 5f, -2f, -6f);   // the keys
            msGloss = 1f;
            for (int k = 0, n = msSeg < 1f ? 5 : 8; k < n; k++)
                MsLimb(ring + MsArcXZ(k * MathX.Tau / n, 5f), ring + MsArcXZ((k + 1) * MathX.Tau / n, 5f), 0.9f, 0.9f, KeyBrass, 5);
            for (int k = -1; k <= 1; k++)
            {
                Vector3 from = ring + MsArcXZ(-1.571f + k * 0.5f, 5f), to = from + MsArcXZ(-1.571f + k * 0.45f - sway * 0.6f, 7f);
                MsLimb(from, to, 0.9f, 0.9f, KeyBrass, 5);
                if (msSeg >= 1f)
                    MsBox(to.x + 1.2f, to.y, to.z + 0.8f, 1.5f, 0.6f, 1.2f, 0.2f, KeyBrass);
            }
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Vector3 right = planting ? V3(24f, 5f, 8f) : building ? V3(17f, 13f, 24f + b + 12f * lift) : V3(5f + swing * amt * 9f, 14f, 20f + b);
            Vector3 left = planting ? V3(24f, -5f, 8f) : building ? V3(17f, -8f, 20f + b) : V3(5f - swing * amt * 9f, -14f, 20f + b);
            MsHands(right, left, under, glove, b, 0.95f);
            if (planting)
                MsGlow(27f, 0f, 5f, 4f + 1.6f * Mathf.Sin(t * 14f), 4f + 1.6f * Mathf.Sin(t * 14f), 4f, KeyBrass.WithAlpha(0.55f));
            if (building)
            {
                Vector3 d = V3(Mathf.Cos(0.2f + lift * 1.2f), 0f, Mathf.Sin(0.2f + lift * 1.2f)), up = Vector3.Cross(d, Vector3.up);
                MsLimb(right - d * 3f, right + d * 15f, 1.3f, 1.3f, MsLeather, 7);
                MsBox(right + d * 16f, up, Vector3.up, d, V3(5f, 2.4f, 2.6f), 0.7f, MsSteel);
            }
            MsPart(V3(planting ? 5f : 1.4f, 0f, 40f + b), planting ? 0.5f : 0.05f);   // a stubbled face under a beanie
            msGloss = 0.1f;
            MsBlob(0f, 0f, 0f, 5.8f, 5.6f, 6.4f, OfficerSkin);
            m3Bias = 1.4f;
            MsBlob(2.6f, 0f, -3.4f, 4f, 4.8f, 3f, OfficerSkin.Mix(MsBoot, 0.4f));
            MsBlob(6f, 0f, -0.6f, 1.2f, 1.2f, 1.3f, OfficerSkin);
            for (int s = -1; s <= 1; s += 2)
                MsGlow(5.4f, s * 2.1f, 1.2f, 0.7f, 0.9f, 1f, MsBoot);
            m3Bias = 0f;
            MsO(0f, 2.8f, 6.7f, 6.6f); MsO(0f, 5f, 6.7f, 6.6f); MsLathe(col, 16);
            MsO(0f, 4.8f, 6.2f, 6.1f); MsO(-0.4f, 8.6f, 5.4f, 5.4f); MsO(-0.8f, 11f, 2.4f, 2.4f); MsO(-0.9f, 11.4f, 0.6f, 0.6f); MsLathe(TurnkeyBeanie.Mix(col, 0.15f), 16);
            MsWhole();
        }

        /// A prisoner's bare head at `at`: a shaved scalp, a scowl; `band` a headband (its alpha 0: none).
        void MsConvictHead(Vector3 at, float R, float pitch, Rgba band)
        {
            MsPart(at, pitch);
            msGloss = 0.15f;
            MsBlob(0f, 0f, 0f, R, R * 0.96f, R * 1.08f, RioterSkin);
            m3Bias = 1.2f;
            MsBlob(R * 0.38f, 0f, -R * 0.56f, R * 0.72f, R * 0.8f, R * 0.46f, RioterSkin.Mix(MsBoot, 0.35f));   // stubble
            MsBlob(-R * 0.12f, 0f, R * 0.32f, R * 0.95f, R * 0.94f, R * 0.82f, RioterSkin.Mix(MsBoot, 0.22f));  // the shaved scalp
            m3Bias = 2f;
            MsBlob(R * 1.02f, 0f, -R * 0.1f, R * 0.2f, R * 0.2f, R * 0.22f, RioterSkin);
            for (int s = -1; s <= 1; s += 2)
            {
                MsGlow(R * 0.92f, s * R * 0.36f, R * 0.14f, R * 0.12f, R * 0.17f, R * 0.13f, Rgba.White);
                MsVein(V3(R * 0.98f, s * R * 0.16f, R * 0.26f), V3(R * 0.84f, s * R * 0.62f, R * 0.44f), R * 0.1f, MsBoot);  // the brows
            }
            if (band.A > 0f)
            {
                m3Bias = 1.6f;
                MsO(0f, R * 0.4f, R * 0.99f, R * 0.97f); MsO(0f, R * 0.72f, R * 0.84f, R * 0.82f); MsLathe(band, 16);
                for (int s = -1; s <= 1; s += 2)
                    MsSpike(V3(-R * 0.85f, 0f, R * 0.5f), V3(-R * 1.9f, s * R * 0.5f, -R * 0.1f), R * 0.2f, band, 5);
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// The Rioter: a prisoner in an orange jumpsuit, cuffs broken, throwing haymakers in turn; one in some has a bottle to throw; the Ball and
        /// Chain is stooped, an iron ball dragging behind it.
        void MsRioter(Enemy e, Rgba col, float t)
        {
            bool chain = e.Variant == EnemyVariant.BallAndChain, bottle = !chain && Game.BottleRioter(e), throwing = e.Phase == 1;
            float p = Mathf.Sin(t * 9f + e.Id * 1.7f), stoop = chain ? 5f : 0f;
            Rgba dark = col.Mix(MsBoot, 0.3f);
            float b = MsLegs(e, 18f, 6f, 3.8f, col, dark, MsBoot, 10f);
            msGloss = 0.1f;
            MsO(0f, 13f + b, 7.4f, 9f); MsO(stoop * 0.3f, 20f + b, 7.6f, 9.4f); MsO(stoop * 0.8f, 27f + b, 8.4f, 11.8f); MsO(stoop, 32f + b, 6.4f, 9.8f); MsO(stoop * 1.2f, 35f + b, 3f, 4f);
            MsLathe(col, 16);
            m3Bias = 1f;
            MsVein(V3(8.4f + stoop, 0f, 31f + b), V3(8f + stoop * 0.2f, 0f, 15f + b), 0.7f, dark);       // the zip
            MsBox(9f + stoop * 0.8f, 5f, 28f + b, 0.7f, 2.6f, 1.6f, 0.3f, RioterNumber);
            MsBox(-8.6f + stoop * 0.7f, 0f, 28f + b, 0.8f, 5.6f, 2.8f, 0.4f, RioterNumber);
            m3Bias = 0f;
            for (int k = -1; k <= 1; k += 2)
            {
                float punch = chain ? 0f : Mathf.Max(0f, p * k);
                Vector3 hand = chain ? V3(20f + 4f * k * p, k * 10f, 18f + b) : V3(17f + 14f * punch, k * (14f - 7f * punch), 28f + b + 3f * punch);
                if (bottle && k > 0)
                    hand = throwing ? V3(-11f, 17f, 44f + b) : V3(16f, 14f, 27f + b);
                MsBlob(stoop, k * 11.4f, 31f + b, 4.6f, 4.2f, 4f, col);
                msGloss = 0.1f;
                MsArm(V3(stoop, k * 11.4f, 30.5f + b), hand, V3(-0.4f, k * 1f, -0.4f), 23f, 3.8f, 3.4f, 3f, col, col);
                MsBlob(hand.x + 1.6f, hand.y, hand.z, 4f, 3.8f, 3.8f, RioterSkin);
                msGloss = 1f;
                Vector3 wrist = V3(hand.x - 2.6f, hand.y, hand.z);
                MsLimb(wrist, wrist + V3(1.6f, 0f, 0f), 3.7f, 3.7f, MsSteel, 9);     // the cuff, a link or two still on it
                for (int j = 0; j < 2 && msSeg >= 1f; j++)
                    MsBlob(wrist.x, wrist.y, wrist.z - 4.6f - j * 2.8f, 0.8f + 0.6f * j, 1.4f - 0.6f * j, 1.7f, MsSteel);
                if (bottle && k > 0)
                {
                    Vector3 d = throwing ? V3(-0.5f, 0f, 0.86f) : V3(0.3f, 0f, 0.95f);
                    MsLimb(hand + d * 3f, hand + d * 11f, 2.8f, 2.8f, BottleTell.Mix(MsBoot, 0.25f), 9);
                    MsLimb(hand + d * 11f, hand + d * 16f, 1.6f, 1.2f, BottleTell.Mix(MsBoot, 0.25f), 7);
                    MsGlow(hand.x + d.x * 18f, hand.y, hand.z + d.z * 18f, 1.8f, 1.8f, 2.6f, new Rgba(1f, 0.65f, 0.25f));  // the rag in it, lit
                }
            }
            MsConvictHead(V3(2f + stoop * 1.7f, 0f, 40f + b - stoop * 0.4f), 6.2f, chain ? 0.35f : 0.08f, Rgba.White.WithAlpha(0f));
            if (!chain)
                return;
            float sway = Mathf.Sin(t * 4.5f + e.Id) * 0.5f;
            Vector3 ankle = V3(-4f, 7f, 5f), ball = V3(-2.5f * MsUnits, 0.9f * MsUnits * sway, 11.4f);
            msGloss = 1f;
            MsLimb(ankle, ankle + V3(0f, 0f, 2.4f), 5f, 5f, MsSteel, 9);
            for (int j = 1; j < 9; j++)
            {
                float u = j / 9f;
                Vector3 c = Vector3.Lerp(ankle, ball, u);
                c.y -= Mathf.Sin(u * MathX.Pi) * 6f * sway;
                c.z = Mathf.Max(1.6f, c.z - Mathf.Sin(u * MathX.Pi) * 6f);
                MsBlob(c.x, c.y, c.z, 2.9f, j % 2 == 0 ? 1.9f : 0.9f, j % 2 == 0 ? 0.9f : 1.9f, MsSteel);
            }
            MsBlob(ball.x, ball.y, ball.z, 12f, 12f, 12f, RioterIron);
            MsLimb(ball + V3(9f, 0f, 3f), ball + V3(14f, 0f, 3f), 2.2f, 2f, MsSteel, 7);
        }

        /// A sharpened shank from `hand` along `d`.
        void MsShank(Vector3 hand, Vector3 d, float len)
        {
            msGloss = 0.1f;
            MsLimb(hand - d * 4f, hand + d * 3.4f, 1.7f, 1.7f, ThugTape, 7);
            msGloss = 1f;
            MsSpike(hand + d * 3f, hand + d * (len + 3f), 2.2f, ShivBlade, 5);
        }

        /// The Shiv: hooded, one shank held low; or wiry and shirtless, a red headband and a shank in each hand. The arm draws back as it winds
        /// up and thrusts out in the lunge.
        void MsShiv(Enemy e, Rgba col, float t)
        {
            float p = Mathf.Sin(t * 11f + e.Id * 1.7f), draw = Mathf.Max(0f, LungeWindT(e, t)), jab = e.Phase == 2 ? 1f : 0f;
            bool hooded = e.Id % 2 == 0;
            Rgba legs = hooded ? new Rgba(0.3f, 0.3f, 0.34f) : ThugJumpsuit, top = hooded ? col.Mix(MsBoot, 0.3f) : RioterSkin;
            float b = MsLegs(e, 18f - 3f * draw, 5f, 3f, legs, legs.Mix(MsBoot, 0.25f), MsBoot, 11f) - 3f * draw, lean = 2f + 3f * jab - 4f * draw;
            msGloss = 0.15f;
            MsO(0f, 13f + b, 6.4f, 7.8f); MsO(0f, 18f + b, 6f, 7.2f); MsLathe(legs, 14);
            MsO(0f, 17f + b, 5.8f, 7f); MsO(lean * 0.6f, 25f + b, 6.4f, 9.2f); MsO(lean, 31.5f + b, 5f, 8f); MsO(lean, 35f + b, 2.6f, 3.4f);
            MsLathe(top, 16);
            if (!hooded)
            {
                m3Bias = 1f;
                for (int s = -1; s <= 1; s += 2)                                  // sleeves knotted round its waist, a tattoo
                    MsLimb(V3(6f, s * 1.5f, 17f + b), V3(7.6f, s * 4f, 8f + b), 1.8f, 1.2f, ThugJumpsuit, 6);
                MsVein(V3(5.6f + lean, -4f, 30f + b), V3(6.4f + lean * 0.7f, 2f, 25f + b), 0.8f, new Rgba(0.25f, 0.35f, 0.55f));
                m3Bias = 0f;
            }
            Vector3 lead = V3(19f - 21f * draw + 18f * jab, 13f + 6f * draw - 8f * jab, 25f + b + 4f * draw), off = V3(16f + 3f * p, -12f, 24f + b);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 h = k > 0 ? lead : off;
                MsArm(V3(lean, k * 9f, 31f + b), h, V3(-0.5f, k * 1f, -0.4f), 21f, 2.8f, 2.5f, 2.2f, top, top);
                MsBlob(h.x, h.y, h.z, 2.7f, 2.7f, 2.6f, RioterSkin);
            }
            MsShank(lead, V3(1f, 0f, 0.06f).normalized, 23f);
            if (!hooded)
                MsShank(off, V3(-0.35f, -0.85f, -0.2f).normalized, 18f);
            if (draw > 0.45f)
            {
                float g = (draw - 0.45f) / 0.55f, x = lead.x + 6f + 18f * g;
                MsGlow(x, lead.y, lead.z + 2f, 1.4f + 2f * g, 1.4f + 2f * g, 1.4f + 2f * g, Rgba.White);
            }
            if (hooded)
            {
                MsPart(V3(lean, 0f, 0f), 0f);
                MsHood(top, col.Mix(Rgba.White, 0.1f), Rgba.White, b - 1f);
                MsWhole();
            }
            else
                MsConvictHead(V3(2.4f + lean, 0f, 39.6f + b), 5.8f, 0.1f, ShivRed);
        }

        /// The Thug: a hulk in a tank top, its jumpsuit tied at the waist, bare tattooed arms, giant taped fists; the right comes back and is thrown.
        /// Braced to charge, it wears steel on its shoulders.
        void MsThug(Enemy e, Rgba col, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float w = Game.PunchWindT(e), j = Game.PunchJabT(e), ext = j < 0f ? 0f : 1f - Mathf.Max(0f, j - 0.6f) * 1.5f, breath = Mathf.Sin(t * 2.2f + e.Id) * 0.6f;
            bool armoured = Game.ThugArmored(e);
            float lean = armoured ? 0.55f : 0.32f;
            float b = MsLegs(e, 16f, 7.4f, 5f, ThugJumpsuit, ThugJumpsuit.Mix(MsBoot, 0.25f), MsBoot, 8f) + breath * 0.5f;
            msGloss = 0.15f;
            MsBlob(0f, 0f, 16f + b, 9.4f, 11.4f, 6.4f, ThugJumpsuit);
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
                MsLimb(V3(8.6f, s * 2f, 18f + b), V3(10f, s * 5f, 8f + b), 2.4f, 1.6f, ThugJumpsuit, 7);   // its sleeves, knotted
            m3Bias = 0f;
            MsPart(V3(0f, 0f, 25f + b), lean);
            MsBlob(0f, 0f, 1f, 10.4f, 14.4f, 11f, col);                             // the tank top, the shoulders out of it
            MsBlob(-3f, 0f, 9f, 9f, 13f, 6.6f, col.Mix(MsBoot, 0.15f));
            MsBlob(2f, 0f, 9.6f, 8f, 12f, 4.6f, RioterSkin);
            MsWhole();
            for (int k = -1; k <= 1; k += 2)
            {
                float d = k > 0 ? w : 0f, x = k > 0 ? ext : 0f, st = -swing * k * 5f * amt;
                Vector3 sh = V3(4f, k * 15.5f, 32f + b), fist = V3(17f + st - 26f * d + 23f * x, k * (17f + 5f * d - 9f * x), 16f + b + 17f * Mathf.Max(d, x));
                MsBlob(sh.x, sh.y, sh.z, 7.2f, 6.6f, 6.8f, RioterSkin);
                MsArm(sh, fist, V3(-0.6f, k * 1f, 0f), 29f, 5.4f, 5f, 5.4f, RioterSkin, RioterSkin);
                Rgba tape = k > 0 && w > 0f ? ThugTape.Mix(PunchTell, w * (0.6f + 0.4f * Mathf.Sin(t * 30f))) : ThugTape;
                MsBlob(fist.x + 1f, fist.y, fist.z, 7f, 6.6f, 6.4f, tape);
                for (int q = -1; q <= 1 && msSeg >= 0.6f; q++)
                    MsBlob(fist.x + 6.4f, fist.y + q * 3.8f, fist.z + 1f, 2.3f, 2f, 2.4f, tape.Mix(MsBoot, 0.12f));
                m3Bias = 1f;
                if (k < 0)                                                          // the tattoo's bands
                    for (int q = 0; q < 2; q++)
                        MsVein(sh + V3(4f - q * 2f, -5.4f, -3f - q * 3.4f), sh + V3(-3f - q * 2f, -5.8f, -4f - q * 3.4f), 1f, new Rgba(0.25f, 0.35f, 0.6f));
                m3Bias = 0f;
                if (armoured)
                {
                    msGloss = 1f;
                    MsPart(V3(sh.x, sh.y + k * 1.4f, sh.z + 3f), 0.1f, 0f, -k * 0.4f);
                    MsBox(0f, 0f, 0f, 9f, 7.4f, 4.4f, 2f, ThugPlate.Mix(Rgba.White, 0.15f + 0.15f * Mathf.Sin(t * 8f + e.Id)));
                    MsSpike(V3(0f, k * 3f, 4f), V3(0f, k * 6f, 13f), 2.6f, ThugPlate, 6);
                    MsWhole();
                    msGloss = 0.15f;
                }
            }
            MsConvictHead(V3(13f + (armoured ? 3f : 0f), 0f, 38f + b - (armoured ? 3f : 0f)), 6.6f, 0.15f, Rgba.White.WithAlpha(0f));
        }

        /// The Riot Captain: a heavy officer in navy and gold behind a curved tower shield. Its other hand has the baton, the gas canister, the
        /// whistle, or the shotgun over the rim; dazed, the shield hangs at its side and stars go round its cap.
        void MsCaptain(Enemy e, Rgba col, float t)
        {
            byte st = e.Phase;
            bool dazed = st == Game.CapDazed, low = st == Game.CapLow, fans = st == Game.CapFans, gas = st == Game.CapGas, whistle = st == Game.CapWhistle, charge = st == Game.CapCharging;
            bool enraged = e.MaxHp > 0f && e.Hp < e.MaxHp * 0.5f;
            Rgba navy = new Rgba(0.19f, 0.25f, 0.46f), gold = enraged ? new Rgba(1f, 0.5f, 0.3f) : CaptainGold;
            float b = MsOfficer(e, navy, gold, 1.18f), R = (e.Radius + (charge ? 19f : 15f)) / mU, mid = low ? 1.1f : 0f, sway = dazed ? Mathf.Sin(t * 5f) * 0.12f : 0f;
            msGloss = 0.3f;                                                          // the long coat's skirts, open at the front
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = s * (0.55f + k * 0.52f);
                    MsE(V3(Mathf.Cos(a) * 9f, Mathf.Sin(a) * 11f, 18f + b), V3(Mathf.Cos(a) * 12.4f, Mathf.Sin(a) * 14f, 6f + b));
                }
                MsSheet(navy.Mix(MsBoot, 0.15f));
            }
            msGloss = 1f;
            m3Bias = 1.6f;
            for (int k = 0; k < 3; k++)                                             // buttons
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(9.6f, s * 3.4f, 21f + k * 4.4f + b, 0.8f, 1f, 1f, gold);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)                                         // the epaulettes, fringed
            {
                MsBlob(0f, s * 13f, 34f + b, 5f, 4.6f, 1.9f, gold);
                for (int k = -2; k <= 2; k++)
                    MsLimb(V3(k * 1.9f, s * 16.6f, 33.6f + b), V3(k * 2f, s * 17.6f, 29.6f + b), 0.8f, 0.7f, gold.Mix(MsBoot, 0.2f), 5);
            }
            Vector3 grip = dazed ? V3(5f, 19f, 17f + b) : MsRound(mid + (fans ? -0.3f : 0.3f), R - 8f, 25f + b);
            Vector3 item = dazed ? V3(5f, -19f, 15f + b) : fans ? V3(17f, 12f, 38f + b) : whistle ? V3(10f, -3f, 38f + b) : gas ? V3(2f, -19f, 34f + b + 4f * Mathf.Sin(t * 8f)) : V3(12f, -18f, 24f + b);
            MsHands(fans ? item : grip, fans ? grip : item, navy, OfficerGlove, b, 1.18f);
            if (gas)
            {
                MsLimb(item, item + V3(0f, 0f, 9f), 3.4f, 3.4f, GasGreen, 10);
                MsLimb(item + V3(0f, 0f, 9f), item + V3(0f, 0f, 11f), 2.2f, 2f, MsGun, 8);
            }
            else if (whistle)
            {
                MsBlob(item.x + 1.6f, item.y + 2f, item.z + 1f, 2.4f, 1.8f, 1.8f, new Rgba(0.85f, 0.9f, 1f));
                for (int k = 0; k < 2; k++)                                          // the call going out
                {
                    float u = MathX.Fmod(t * 2.2f + k * 0.5f, 1f), rr = 6f + u * 22f;
                    MsBand(V3(12f + u * 16f, 0f, 40f + b), V3(0f, 1f, 0f), V3(0f, 0f, 1f), rr, rr + 1.6f, new Rgba(0.75f, 0.91f, 1f, 0.7f * (1f - u)));
                }
            }
            else if (fans)
            {
                Vector3 d = V3(1f, -0.08f, -0.04f).normalized;
                MsLimb(item - d * 10f, item + d * 4f, 2.4f, 2f, MsLeather, 7);
                for (int s = -1; s <= 1; s += 2)
                    MsLimb(item + d * 3f + V3(0f, s * 1.2f, 1f), item + d * 27f + V3(0f, s * 1.2f, 1f), 1.4f, 1.4f, MsGun, 7);
                MsLimb(item + d * 10f - V3(0f, 0f, 1.6f), item + d * 17f - V3(0f, 0f, 1.6f), 2f, 2f, MsLeather, 7);
            }
            else if (!dazed)
                MsBaton(item, V3(0.85f, -0.1f, 0.5f).normalized, 24f);
            MsPeakedCap(new Rgba(0.15f, 0.19f, 0.36f), gold, gold, b, sway);
            if (dazed)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = MsRound(t * 6f + k * MathX.Tau / 4f, 12f, 55f + b);
                    MsGlow(p.x, p.y, p.z, 1.8f, 1.8f, 1.8f, new Rgba(1f, 0.95f, 0.6f));
                }
            // the tower shield, curved round it
            float flash = st == Game.CapWinding ? 0.35f + 0.35f * Mathf.Sin(t * 30f) : charge ? 0.6f : 0f, sweep = Game.CaptainShieldArc * 1.6f;
            Rgba face = CaptainSteel.Mix(Rgba.White, flash);
            msGloss = 1f;
            Vector3 o = dazed ? V3(-R + 8f, 25f, 0f) : Vector3.zero;                  // (dazed: hanging at its right side)
            float z0 = dazed || low ? 2f : 5f, z1 = z0 + 40f;
            if (dazed)
                sweep *= 0.6f;
            for (int k = 0; k <= 10; k++)
            {
                float a = mid - sweep / 2f + sweep * k / 10f;
                MsE(o + MsRound(a, R + 1f, z0 + b), o + MsRound(a, R - 1f, z1 + b));
            }
            float over = MsFront() ? 9f : 0f;                                      // (from the front it hides the glove on its grip)
            MsSheet(face, over);
            m3Bias = over + 1f;
            for (int q = 0; q < 2; q++)                                              // its rolled rims
                for (int k = 0; k < 7; k++)
                {
                    float a = mid - sweep / 2f + sweep * k / 7f, z = q == 0 ? z0 : z1, rr = q == 0 ? R + 1f : R - 1f;
                    MsLimb(o + MsRound(a, rr, z + b), o + MsRound(a + sweep / 7f, rr, z + b), 1.5f, 1.5f, new Rgba(0.3f, 0.38f, 0.58f), 6);
                }
            m3Bias = 0f;
            for (int k = 0; k < 5; k++)                                              // the window, then two gold stripes of rank
                MsE(o + MsRound(mid - 0.3f + k * 0.15f, R + 0.9f, z1 - 12f + b), o + MsRound(mid - 0.3f + k * 0.15f, R + 0.7f, z1 - 5f + b));
            MsSheet(new Rgba(0.12f, 0.17f, 0.3f), over + 3f, false);
            for (int q = 0; q < 2; q++)
            {
                for (int k = 0; k < 8; k++)
                    MsE(o + MsRound(mid + sweep * (k / 7f - 0.5f), R + 1.4f, z0 + 9f + q * 5f + b), o + MsRound(mid + sweep * (k / 7f - 0.5f), R + 1.3f, z0 + 11.4f + q * 5f + b));
                MsSheet(gold, over + 3f, false);
            }
            m3Bias = 0f;
        }

        /// On the floor: a rallied Rioter's amber ring, the line of a bottle about to fly; a Security Guard's spent brass.
        void MsPrisonTells(Enemy e, V2 pos, float r, float t)
        {
            if (e.Type == EnemyType.SecurityGuard)
            {
                V2 f = V2.FromAngle(e.Facing);
                DrawSecurityCasing(e, new SecFrame { O = pos, F = f, S = new V2(-f.Y, f.X), K = r / 15f }, t);
                return;
            }
            if (e.Type != EnemyType.Rioter)
                return;
            if (game.Rallied(e))
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(t * 8f + e.Id);
                Circle(pos, r * 1.9f, new Rgba(1f, 0.7f, 0.2f, 0.12f * pulse), 24);
                Arc(pos, r * 1.9f, 2f, new Rgba(1f, 0.75f, 0.25f, 0.55f * pulse), 24, 0f, MathX.Tau);
            }
            if (e.Phase == 1 && Game.BottleRioter(e))
            {
                V2 f = V2.FromAngle(e.Facing), land = pos + f * (Game.BottleSpeed * Game.BottleLife);
                float on = 0.75f + 0.25f * Mathf.Sin(t * 26f + e.Id);
                Line(pos, land, 8f, BottleTell.WithAlpha(0.14f * on));
                DashedLine(pos + f * r, land, 2.5f, BottleTell.WithAlpha(0.95f * on));
                Arc(land, 13f, 2.5f, BottleTell.WithAlpha(0.9f * on), 24, 0f, MathX.Tau);
                Circle(land, 13f, BottleTell.WithAlpha(0.18f * on), 24);
            }
        }
    }
}
