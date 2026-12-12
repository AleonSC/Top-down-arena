using UnityEngine;

namespace Arena
{
    /// The Warden's faction as real models in the camera views (Docs/Views.md, Dec 12), after the Warden's own (WardenModel.cs):
    /// the officers (Guard, Taser Guard, Security Guard, Riot Shield, Gas Grenadier, Turnkey) and the prisoners (Thug, Shiv),
    /// each a figure walking on its boots: trousers or the orange jumpsuit, its shirt, duty belt and radio, its head and
    /// headgear (the peaked cap, the riot helmet and visor, the gas hood with its lenses and filter, the beanie, a hood, a
    /// headband). Its arms and what it holds (the baton, taser, pistol, canister, keys, shanks, taped fists) are the top-down
    /// look's own, lying at chest height (`pvEnemyLid`); the Riot Shield's shield stands up as a slab of its own. While a
    /// figure is up (`pvFigure`, until PvEnemyDone) the top-down torso, cap, hood and bands are left out. Top-down is never touched.
    /// In units of r / FigUnits (x along its facing, y to its side, z up).
    public partial class ArenaApp
    {
        const float FigUnits = 25f;  // r in model units: a touch larger than the Warden's (r / 30), so a figure fills its old card
        bool pvFigure;  // this enemy is a figure: its top-down torso and headgear are left out (until PvEnemyDone)

        static readonly Rgba FigBoot = new Rgba(0.1f, 0.1f, 0.12f), FigSlacks = new Rgba(0.14f, 0.17f, 0.25f),
            FigBelt = new Rgba(0.28f, 0.2f, 0.12f), FigPeak = new Rgba(0.06f, 0.07f, 0.1f), FigInmate = new Rgba(0.92f, 0.5f, 0.18f);

        /// The figure for `e` (a Warden's faction member in a camera view), facing `face`; false: the top-down look as before.
        /// `shirt`: the Guard's (tinted by its colour), the Hooded Shiv's hoodie, the Thug's tank top.
        bool PvFigureModel(Enemy e, V2 pos, float face, float r, Rgba shirt)
        {
            if (!pvProject || pvMode != 1 || !PvModelBegin(pos))
                return false;
            V2.Axes(face, out mDir, out mSide);
            mO = pos; mU = r / FigUnits;
            mAlpha = 1f; mWhite = e.Flash > 0f || JuiceFlash(e) ? 0.8f * HitFlashMix(e) : 0f; mTintA = 0f;
            M3Begin();
            float chest = 34f;
            switch (e.Type)
            {
                case EnemyType.Guard:
                    FigOfficer(e, shirt, FigSlacks);
                    FigCap(GuardCap, e.Variant == EnemyVariant.Sergeant ? GuardBadge : GuardCap.Mix(GuardInk, 0.4f), GuardBadge);
                    break;
                case EnemyType.TaserGuard:
                    FigOfficer(e, TaserShirt, FigSlacks);
                    M3Box(-10.2f, 0f, 31f, 0.8f, 17f, 2.2f, new Rgba(1f, 0.84f, 0.2f));  // the hi-vis band round its back
                    FigCap(new Rgba(0.11f, 0.13f, 0.19f), new Rgba(0.2f, 0.22f, 0.3f), TaserCharge);
                    break;
                case EnemyType.SecurityGuard:
                    FigOfficer(e, Hex(0x2c3f66), Hex(0x1f2a40));
                    M3Box(-10.2f, 0f, 31f, 0.8f, 15f, 2.2f, new Rgba(0.95f, 0.95f, 0.88f));  // the SECURITY band
                    FigCap(Hex(0x1a2440), Hex(0x2c3f66), Hex(0xd8dee6));
                    break;
                case EnemyType.RiotShield:
                    FigOfficer(e, RiotFatigues, RiotFatigues.Mix(GuardInk, 0.35f));
                    M3Box(-10.2f, 0f, 31f, 0.8f, 13f, 2.2f, new Rgba(0.95f, 0.95f, 0.88f));  // the band on its back
                    FigHelmet();
                    break;
                case EnemyType.GasGrenadier:
                    FigOfficer(e, GrenOlive, GrenOlive.Mix(GuardInk, 0.4f));
                    FigBandolier();
                    FigGasHood(GasLobGlow(e));
                    break;
                case EnemyType.Turnkey:
                    FigOfficer(e, new Rgba(0.36f, 0.4f, 0.46f), TurnkeyOveralls);
                    m3Bias = 0.4f;
                    M3Box(0.5f, 0f, 27f, 10.2f, 12f, 7f, TurnkeyOveralls);  // the bib
                    for (int s = -1; s <= 1; s += 2)
                        M3Box(0f, s * 9f, 35f, 10.4f, 1.6f, 2.2f, new Rgba(0.45f, 0.36f, 0.16f));  // its straps
                    m3Bias = 0f;
                    FigBeanie();
                    break;
                case EnemyType.Thug:
                    FigThug(e, shirt);
                    chest = 32f;
                    break;
                case EnemyType.Shiv:
                    FigShiv(e, shirt);
                    chest = 31f;
                    break;
            }
            M3Flush();
            PvModelEnd();
            pvMode = 3;  // (its arms and what it holds, drawn next, lie at chest height)
            pvLift = chest * mU;
            pvTopShift = V2.Zero;
            pvEnemyLid = true;
            pvFigure = true;
            return true;
        }

        /// Boots and legs walking (`spread`: half the gap between the feet).
        void FigLegs(Enemy e, Rgba legs, float spread, float thick)
        {
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 6f * amt;
                float ox = mv.X * k, oy = mv.Y * k, lift = Mathf.Max(0f, swing * s) * 3f * amt;
                M3Box(ox * 0.5f, s * spread + oy * 0.5f, 10f, thick, thick, 6.5f, legs);
                M3Box(ox + 1.5f, s * spread + oy, 2.2f + lift, 6f, thick + 0.4f, 2.2f, FigBoot);
            }
        }

        /// An officer from boots to neck: trousers, the shirt (shoulders a step narrower), the duty belt and radio, the head.
        void FigOfficer(Enemy e, Rgba shirt, Rgba legs)
        {
            FigLegs(e, legs, 7f, 4f);
            M3Box(0f, 0f, 16.5f, 8.5f, 12.5f, 3f, legs);   // the seat
            M3Box(0f, 0f, 27.5f, 10f, 18f, 8.5f, shirt);  // the torso
            M3Box(0f, 0f, 37f, 8.5f, 15f, 1.2f, shirt);    // its shoulders
            m3Bias = 0.4f;
            M3Box(3f, 0f, 29f, 7.6f, 12f, 6.5f, shirt.Mix(Rgba.White, 0.1f));  // the lit chest
            M3Box(0f, 0f, 20f, 10.6f, 18.6f, 1.4f, FigBelt);                    // the duty belt
            M3Box(10.7f, 0f, 20f, 0.5f, 2.2f, 1.2f, new Rgba(0.75f, 0.72f, 0.6f));  // its buckle
            M3Box(-1f, -18.8f, 23.5f, 2.6f, 1.6f, 3.5f, FigBoot);              // the radio on its hip
            M3Box(-1f, -18.8f, 28.5f, 0.6f, 0.6f, 2f, FigBoot);                // its aerial
            m3Bias = 0f;
            M3Cyl(1f, 0f, 37f, 4f, 4f, 3f, 8, OfficerSkin);     // the neck
            M3Cyl(1.5f, 0f, 39.5f, 7f, 6.5f, 9f, 14, OfficerSkin);  // the head
        }

        /// The peaked cap: crown, band, the peak out front and the badge.
        void FigCap(Rgba crown, Rgba band, Rgba badge)
        {
            M3Cyl(1f, 0f, 46.5f, 9.5f, 10.5f, 5f, 18, crown);
            m3Bias = 0.3f;
            M3Cyl(1f, 0f, 46.5f, 9.7f, 9.9f, 1.6f, 18, band);
            M3Box(10.5f, 0f, 47f, 4.5f, 7.5f, 0.6f, FigPeak);
            M3Box(10.3f, 0f, 49.5f, 0.6f, 2f, 2f, badge);
            m3Bias = 0f;
        }

        /// The riot helmet: a dark dome over the head, the pale visor down its front, a sheen on top.
        void FigHelmet()
        {
            var shell = new Rgba(0.12f, 0.14f, 0.2f);
            M3Cyl(1f, 0f, 40.5f, 9.5f, 10f, 6.5f, 18, shell);
            M3Cyl(1f, 0f, 47f, 10f, 4f, 4.5f, 18, shell);
            M3Box(-8.5f, 0f, 40f, 2f, 7.5f, 2f, shell);  // the neck guard
            m3Bias = 0.4f;
            M3Box(9.3f, 0f, 43.5f, 1.4f, 8f, 4f, new Rgba(0.65f, 0.85f, 1f, 0.9f));  // the visor
            M3Box(10.2f, -3f, 45.5f, 0.6f, 2.4f, 0.8f, new Rgba(1f, 1f, 1f, 0.85f));  // its glint
            M3Box(0f, -3f, 51.6f, 3f, 2f, 0.3f, new Rgba(1f, 1f, 1f, 0.15f));
            m3Bias = 0f;
        }

        /// The bandolier across the chest with its two green canisters.
        void FigBandolier()
        {
            m3Bias = 0.5f;
            var strap = new Rgba(0.45f, 0.33f, 0.18f);
            Vector3 ax = new Vector3(0f, 0.6f, 0.8f), ay = new Vector3(1f, 0f, 0f), az = new Vector3(0f, -0.8f, 0.6f);
            M3OBox(new Vector3(0f, 0f, 28f), ax, ay, az, new Vector3(13f, 10.8f, 1.6f), strap);
            for (int k = -1; k <= 1; k += 2)
                M3Box(10.6f, k * 6f, 28f + k * 4.5f, 1.2f, 2.2f, 2.2f, GasGreen);
            m3Bias = 0f;
        }

        /// The gas hood: rubber over the whole head, two round lenses and the filter out front.
        void FigGasHood(float glow)
        {
            var hood = new Rgba(0.4f, 0.43f, 0.4f);
            M3Cyl(1.5f, 0f, 38.5f, 8.5f, 8f, 11f, 16, hood);
            M3Cyl(1.5f, 0f, 49.5f, 8f, 3.5f, 2.5f, 16, hood);
            m3Bias = 0.4f;
            for (int k = -1; k <= 1; k += 2)
            {
                M3Box(9.4f, k * 3.4f, 45f, 0.8f, 2.4f, 2.4f, new Rgba(0.15f, 0.2f, 0.12f).Mix(GasLobAmber, glow));  // (amber through its lob's tell)
                M3Box(9.9f, k * 3.4f - 0.8f, 46f, 0.4f, 0.7f, 0.7f, new Rgba(1f, 1f, 1f, 0.45f));
            }
            m3Bias = 0f;
            M3Box(11.5f, 0f, 40.5f, 2.6f, 2.8f, 2.8f, new Rgba(0.35f, 0.4f, 0.3f));  // the filter
            M3Box(14.3f, 0f, 40.5f, 0.4f, 2.2f, 2.2f, GuardInk);
        }

        /// The beanie over the back of the head, its red bobble on top.
        void FigBeanie()
        {
            M3Cyl(0.5f, 0f, 45.5f, 7.4f, 5.5f, 4.5f, 14, TurnkeyBeanie);
            m3Bias = 0.3f;
            M3Cyl(0.5f, 0f, 45.5f, 7.6f, 7.4f, 1.6f, 14, TurnkeyBeanie.Mix(Rgba.White, 0.12f));
            m3Bias = 0f;
            M3Cyl(0.5f, 0f, 50f, 2.2f, 1.4f, 2.4f, 8, new Rgba(0.85f, 0.25f, 0.2f));
        }

        /// The Thug: wide-legged in the jumpsuit (tied at the waist), a huge hunched back in its tank top, bare shoulders,
        /// the shaved head thrust forward and low.
        void FigThug(Enemy e, Rgba top)
        {
            FigLegs(e, FigInmate, 9f, 5f);
            M3Box(0f, 0f, 17f, 10f, 15f, 3.5f, FigInmate);
            M3Box(2f, 0f, 27f, 12f, 19f, 8f, top);                  // the tank top
            M3Box(-4f, 0f, 35.5f, 9f, 15f, 4f, top.Mix(RioterInk, 0.25f));  // the hump of its back
            for (int s = -1; s <= 1; s += 2)
                M3Box(0f, s * 19.5f, 33f, 7f, 5.5f, 4.5f, RioterSkin);  // bare shoulders
            m3Bias = 0.4f;
            M3Box(0f, 0f, 20f, 12.6f, 19.6f, 2f, FigInmate.Mix(GuardInk, 0.2f));  // the sleeves tied round its waist
            M3Box(12.8f, 3f, 18f, 1.2f, 3f, 3.5f, FigInmate.Mix(GuardInk, 0.2f)); // the knot
            m3Bias = 0f;
            M3Cyl(8f, 0f, 35f, 6.5f, 6f, 8f, 14, RioterSkin.Mix(GuardInk, 0.08f));  // the shaved head
            M3Box(13.6f, 0f, 40f, 0.8f, 4.5f, 0.9f, RioterInk);                    // its brow
        }

        /// The Shiv, lean, in the jumpsuit: Hooded (the hoodie in `top`, hood up, the face in its shadow) or Twin Shanks
        /// (shirtless and tattooed, a buzz cut, the red headband), by id as in the top-down look (PrisonLook.cs).
        void FigShiv(Enemy e, Rgba top)
        {
            FigLegs(e, FigInmate, 5.5f, 3.5f);
            M3Box(0f, 0f, 16.5f, 7f, 10f, 3f, FigInmate);
            if (e.Id % 2 == 0)
            {
                M3Box(0f, 0f, 27f, 8f, 13f, 8f, top);                            // the hoodie
                M3Cyl(0f, 0f, 35f, 8.5f, 7.5f, 11f, 14, top.Mix(RioterInk, 0.3f));  // the hood, up
                M3Cyl(0f, 0f, 46f, 7.5f, 3f, 2.5f, 14, top.Mix(RioterInk, 0.3f));
                m3Bias = 0.4f;
                M3Box(7.6f, 0f, 40f, 0.9f, 4.2f, 4f, new Rgba(0.08f, 0.07f, 0.08f));  // the face in shadow
                m3Bias = 0f;
                return;
            }
            M3Box(0f, 0f, 27f, 7.5f, 12f, 8f, RioterSkin);  // the bare back
            m3Bias = 0.4f;
            M3Box(0f, 0f, 20f, 8.1f, 12.6f, 1.8f, FigInmate.Mix(GuardInk, 0.2f));  // the jumpsuit tied off
            M3Box(-7.9f, -3f, 28f, 0.5f, 6f, 1.2f, ThugTattoo);
            m3Bias = 0f;
            M3Cyl(1.5f, 0f, 35f, 6.5f, 6f, 9f, 14, RioterSkin);
            M3Cyl(1f, 0f, 41.5f, 6.7f, 4.5f, 3f, 14, new Rgba(0.15f, 0.12f, 0.1f));  // the buzz cut
            m3Bias = 0.3f;
            M3Cyl(1.5f, 0f, 40f, 6.8f, 6.6f, 1.6f, 14, ShivRed);  // the headband
            m3Bias = 0f;
        }

        /// The Riot Shield's shield standing up (DrawRiotShield's slab at `c`, `half` wide, `depth` deep), lowered and to one
        /// side when low, white as it drives out, its cracks dark down its face; false: the flat slab as before.
        bool PvRiotShieldModel(Enemy e, V2 c, V2 f, V2 side, float r, float half, float depth, bool low, float wind, bool lunging, int crack)
        {
            if (!pvFigure || !PvModelBegin(c))
                return false;
            mO = c; mDir = f; mSide = side; mU = 1f;
            mAlpha = 1f; mWhite = lunging ? 0.6f : 0.5f * wind; mTintA = 0f;
            M3Begin();
            float k = r / FigUnits, z0 = (low ? 5f : 12f) * k, z1 = (low ? 30f : 54f) * k, zc = (z0 + z1) / 2f, hz = (z1 - z0) / 2f;
            float wear = crack / 4f;
            var face = RiotSteel.Mix(new Rgba(0.1f, 0.13f, 0.24f), 0.25f * wear).WithAlpha(low ? 0.6f : 0.9f);
            var edge = new Rgba(0.1f, 0.13f, 0.24f, 0.95f);
            M3Box(depth * 0.5f, 0f, zc, depth * 0.3f, half, hz, face);
            m3Bias = 0.4f;
            M3Box(depth * 0.8f, 0f, z1 - 1f, 0.6f, half, 1f, new Rgba(0.92f, 0.96f, 1f, 0.95f));  // the bright rim
            M3Box(depth * 0.8f, -half * 0.18f, z1 - hz * 0.45f, 0.4f, half * 0.14f, hz * 0.22f, new Rgba(0.18f, 0.26f, 0.42f, 0.9f));  // the window
            M3Box(depth * 0.8f, half * 0.35f, zc, 0.4f, half * 0.2f, 0.8f, new Rgba(1f, 1f, 1f, 0.55f));
            for (int j = 0; j < crack * 2; j++)
            {
                float u = -0.85f + 1.7f * (((e.Id * 37 + j * 61) % 97) / 96f), len = hz * (0.35f + 0.1f * (j % 3));
                M3Box(depth * 0.8f, half * u, z1 - len, 0.4f, 0.6f, len, edge);
            }
            m3Bias = 0f;
            M3Flush();
            PvModelEnd();  // (back on its lid: the arms reach the grips at chest height)
            return true;
        }
    }
}
