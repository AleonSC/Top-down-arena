using UnityEngine;

namespace Arena
{
    /// The Holo player model (Docs/Views.md step 5; picked from the digital mockups, Tools/Preview/ShotDigitalMock.cs): in the camera views every
    /// player stands as a hologram over a projector puck while Settings > Gameplay > Holo models is on (PlayerPrefs
    /// "holo_models", off by default: a test). Sliced rings with bright rims, see-through and flickering, a slice glitching
    /// sideways now and then; no limbs to animate. The role is its colour and width (Tank wider, DPS slimmer); the class is
    /// the slices' outline (HoloProfile), one solid piece of hard light (HoloHard: the Soldier's helmet brim, the
    /// Elementalist's orbs, the Summoner's ring familiar, the Knight's shield, the Ninja's mask and scarf, the
    /// Hemomancer's heart, the Engineer's hard hat and drone, the Arcanist's rune ring) and a held weapon of light. The Knight
    /// never glitches; the Ninja blinks out. The held melee weapons' idle looks are left out (it holds its own); swings,
    /// abilities and the class's overlays still draw. Top-down is never touched.
    /// Preview: `HOLO=1 MYKIT=<Kit>,<Role> VIEW=3d ZOOM=5 shot.sh x hud`, or the sheet `DIGI=2 DIGIKIT=<Kit> ...` (ShotDigital.cs).
    public partial class ArenaApp
    {
        bool holoLoaded, holoOn;

        // Tools/Preview only (ShotDigital.cs): the digital mockup to draw every player as (-1: none; 2 is the Holo), a fixed
        // clock for animation frames (-1: none), and the mockups' drawing (Tools/Preview/ShotDigitalMock.cs; not in the game).
        internal static int digiMock = -1;
        internal static float digiTime = -1f;
        internal static System.Action<ArenaApp, Player, int, Rgba, float> digiDraw;

        /// Settings > Gameplay > Holo models: players drawn as holograms in the camera views.
        bool PvHoloOn
        {
            get
            {
                if (!holoLoaded) { holoLoaded = true; holoOn = PlayerPrefs.GetInt("holo_models", 0) == 1; }
                return holoOn;
            }
        }

        void SetPvHolo(bool on)
        {
            holoLoaded = true; holoOn = on;
            PlayerPrefs.SetInt("holo_models", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// A player stands as a hologram in this view (the held weapons' idle looks step aside).
        bool PvHoloShown(Player p) => pvProject && (PvHoloOn && digiMock < 0 || digiMock == 2) && p.Kit <= Kit.Arcanist;

        static readonly Rgba DgInk = Hx(0x10141c), DgSlate = Hx(0x2a3140), DgCyan = Hx(0x5ef2ff), DgWhite = Hx(0xf2f7ff);

        readonly System.Collections.Generic.List<Vector3> dgGlows = new System.Collections.Generic.List<Vector3>(16);
        readonly System.Collections.Generic.List<float> dgGlowR = new System.Collections.Generic.List<float>(16);
        readonly System.Collections.Generic.List<Rgba> dgGlowCols = new System.Collections.Generic.List<Rgba>(16);

        /// A box turned `a` radians round z (body frame).
        void DgBox(Vector3 c, float a, Vector3 h, Rgba col, bool lit = true)
        {
            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            M3OBox(c, new Vector3(cs, sn, 0f), new Vector3(-sn, cs, 0f), Vector3.forward, h, col, lit);
        }

        /// A cube stood on its corner, turning (a floating hand, a shard).
        void DgDiamond(Vector3 c, float a, float s, Rgba col, bool lit = true)
        {
            float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            Vector3 ax = new Vector3(cs, sn, 0f), ay = new Vector3(-sn, cs, 0f);
            Vector3 bx = (ax + Vector3.forward).normalized, bz = (Vector3.forward - ax).normalized;
            M3OBox(c, bx, ay, bz, new Vector3(s, s, s), col, lit);
        }

        void DgGlow(Vector3 at, float r, Rgba col) { dgGlows.Add(at); dgGlowR.Add(r); dgGlowCols.Add(col); }

        /// A player as a hologram (or, in Tools/Preview, a digital mockup) in a camera view; false: draw it as before.
        bool PvDigital(Player p, float r, float t, Rgba col)
        {
            if (!pvProject || pvMode != 1 || !PvHoloShown(p) && digiMock < 0)
                return false;
            if (digiTime >= 0f) t = digiTime + p.Id * 0.37f;
            MBodyFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            mU *= M3Scale;
            int role = Mathf.Min((int)p.Role, 2);
            Rgba RC = p.Def.Color;
            dgGlows.Clear(); dgGlowR.Clear(); dgGlowCols.Clear();
            M3Begin();
            if (digiMock < 0 || digiMock == 2 || digiDraw == null)
                PvHolo(p, role, RC, t);
            else
                digiDraw(this, p, role, RC, t);  // (the other concepts: Tools/Preview/ShotDigitalMock.cs)
            M3Flush();
            for (int i = 0; i < dgGlows.Count; i++)
            {
                PvSpriteAtBody(dgGlows[i]);
                Circle(pvAnchor, dgGlowR[i] * 2.6f * mU, Mc(dgGlowCols[i].WithAlpha(0.2f)), 14);
                Circle(pvAnchor, dgGlowR[i] * mU, Mc(dgGlowCols[i].Mix(MWhite, 0.6f).WithAlpha(0.9f)), 10);
            }
            PvModelEnd();
            return true;
        }


        // per class (Kit order): the slices' radii (legs to head), hard-light colour
        static readonly float[][] HoloProfile =
        {
            new[] { 4.5f, 5f, 6f, 7f, 7.6f, 8.6f, 4f, 5f, 4.6f },       // Soldier
            new[] { 7.6f, 7.2f, 6.6f, 6f, 6.2f, 7f, 3.8f, 4.8f, 4.6f },  // Elementalist: a robe
            new[] { 6.8f, 6.4f, 6f, 6.2f, 6.8f, 7.6f, 4f, 5f, 4.8f },    // Summoner: a long coat
            new[] { 5f, 5.4f, 6.4f, 7.4f, 8.4f, 10.6f, 4.4f, 5.4f, 5.4f }, // Knight: wide pauldrons
            new[] { 3.6f, 4f, 4.8f, 5.4f, 5.8f, 6.8f, 3.4f, 4.4f, 4.2f },  // Ninja: lean
            new[] { 5.6f, 5.6f, 6.2f, 7f, 7.6f, 9.4f, 6.6f, 4.8f, 4.4f },  // Hemomancer: a high collar
            new[] { 5f, 5.6f, 6.6f, 7.4f, 7.8f, 8.4f, 4f, 5.2f, 5f },     // Engineer: boxy (square slices)
            new[] { 7f, 6.6f, 6f, 5.6f, 6f, 6.8f, 3.8f, 4.6f, 4.4f },     // Arcanist: a slim robe
        };
        static readonly float[] HoloSliceZ = { 9f, 12f, 15f, 18f, 21f, 24f, 27f, 31f, 34f };  // the slices' heights, legs to head
        static readonly Rgba[] HoloHard =
        {
            Hx(0xc8e08a), Hx(0xd9c4ff), Hx(0x8cf0a0), Hx(0xe6eefc), Hx(0xff3b4e), Hx(0xff2a48), Hx(0xffb03a), Hx(0xffd65a),
        };

        void PvHolo(Player p, int role, Rgba RC, float t)
        {
            int kit = Mathf.Clamp((int)p.Kit, 0, HoloProfile.Length - 1);
            float wide = role == 0 ? 1.2f : role == 1 ? 1f : 0.9f;
            Rgba holo = RC.Mix(DgCyan, 0.35f), hard = HoloHard[kit];
            float flick = 0.75f + 0.25f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7f);
            if (kit == (int)Kit.Knight) flick = 0.95f;  // the Knight's light holds steady
            if (kit == (int)Kit.Ninja && Mathf.Repeat(t, 2.3f) < 0.18f) flick = 0.25f;  // the Ninja blinks out for a moment

            // the projector puck on the floor and its rim
            M3Cyl(0f, 0f, 0f, 8f, 7f, 2.2f, 12, DgSlate);
            M3Cyl(0f, 0f, 2.2f, 7f, 6.4f, 0.4f, 12, holo, false);
            M3Cyl(0f, 0f, 2.6f, 6.2f, 9f * wide, 6f, 12, holo.WithAlpha(0.12f * flick), false);  // a cone of light up from it

            // the glitch: one slice jumps sideways for a moment, every couple of seconds
            int g = Mathf.FloorToInt(t * 0.6f);
            float gPh = t * 0.6f - g;
            int gSlice = (g * 7) % 9;
            float gOff = gPh < 0.12f && kit != (int)Kit.Knight ? ((g & 1) == 0 ? 2.5f : -2.5f) : 0f;

            // the body in slices, each a thin ring with a bright rim and a gap above it
            float[] z = HoloSliceZ;
            float[] rr = HoloProfile[kit];
            bool square = kit == (int)Kit.Engineer;
            float lean = kit == (int)Kit.Hemomancer ? 0.35f : 0f;  // the Hemomancer hunches forward
            for (int i = 0; i < z.Length; i++)
            {
                float off = i == gSlice ? gOff : 0f;
                float rad = rr[i] * (i < 6 ? wide : 1f);
                float x = lean * Mathf.Max(0, i - 3);
                float a = (0.5f + 0.2f * Mathf.Sin(t * 3f + i * 0.7f)) * flick;
                int n = square ? 4 : i >= 6 ? 8 : 10;
                if (square)
                {
                    M3Box(x, off, z[i] + 0.8f, rad * 0.8f, rad * 0.8f, 0.8f, holo.WithAlpha(a), false);
                    M3Box(x, off, z[i] + 1.7f, rad * 0.78f, rad * 0.78f, 0.12f, DgWhite.WithAlpha(0.55f * flick), false);
                    continue;
                }
                M3Cyl(x, off, z[i], rad, rad * 0.94f, 1.6f, n, holo.WithAlpha(a), false);
                M3Cyl(x, off, z[i] + 1.6f, rad * 0.95f, rad * 0.95f, 0.25f, n, DgWhite.WithAlpha(0.55f * flick), false);
            }
            for (int s = -1; s <= 1; s += 2)
                M3Cyl(0f, s * 3f * wide, 3.5f, 1.8f, 2.2f, 5f, 6, holo.WithAlpha(0.3f * flick), false);  // the legs fade into the beam
            M3Beam(new Vector3(-1f, 0f, 3f), new Vector3(-1f + lean * 5f, 0f, 36f), 0.35f, holo.WithAlpha(0.5f));  // a spine of light

            float hx = lean * 5f;  // the head's x
            Vector3 rh = new Vector3(12f, 6f, 18f), lh = new Vector3(17f, -1f, 19f);
            bool twoHands = true;
            switch ((Kit)kit)
            {
                case Kit.Soldier:
                    // a hard-light helmet brim and visor; the rifle
                    M3Box(hx + 1f, 0f, 36.4f, 5.6f, 5.2f, 0.5f, hard.WithAlpha(0.9f), false);
                    M3Box(hx + 4.6f, 0f, 32f, 0.4f, 3.2f, 0.6f, DgWhite, false);
                    DgHoloRifle(role == 2 ? 20f : 15f, holo, flick);
                    break;
                case Kit.Elementalist:
                {
                    M3Cyl(hx, 0f, 35.9f, 4.6f, 0.4f, 6f, 8, holo.WithAlpha(0.45f * flick), false);  // the pointed hood
                    M3Box(hx + 3.8f, 0f, 32f, 0.4f, 2.4f, 0.5f, DgWhite, false);
                    Rgba[] el = { Hx(0xff7a2a), Hx(0x4ab8ff), Hx(0x7ad04a) };
                    for (int i = 0; i < 3; i++)  // three element orbs circling
                    {
                        float a = t * 1.6f + i * MathX.Tau / 3f;
                        Vector3 c = new Vector3(Mathf.Cos(a) * 12f, Mathf.Sin(a) * 12f, 22f + Mathf.Sin(t * 2.5f + i * 2f) * 2f);
                        DgDiamond(c, t * 3f, 1.6f, el[i], false);
                        DgGlow(c, 1.1f, el[i]);
                    }
                    DgHoloStaff(rh, holo, hard, flick, t);
                    twoHands = false;
                    break;
                }
                case Kit.Summoner:
                {
                    M3Box(hx + 4.6f, 0f, 32f, 0.4f, 3f, 0.6f, DgWhite, false);
                    // the familiar: a little hard-light creature of three rings orbiting the shoulder, two eyes
                    float a = t * 1.2f;
                    Vector3 c = new Vector3(Mathf.Cos(a) * 11f - 2f, Mathf.Sin(a) * 11f, 30f + Mathf.Sin(t * 3f) * 1.5f);
                    for (int i = 0; i < 3; i++)
                        M3Cyl(c.x - i * 1.2f, c.y, c.z - 2.2f + i * 1.6f, 2.4f - i * 0.5f, 2.2f - i * 0.5f, 1.2f, 8, hard.WithAlpha(0.95f - i * 0.15f), false);
                    DgGlow(c + new Vector3(1.6f, 0f, 1.6f), 0.7f, hard);
                    // a floating tome in the off hand, its pages lit
                    M3Box(lh.x, lh.y, lh.z + 1f, 3.2f, 2.4f, 0.6f, hard.Mix(DgInk, 0.5f), true);
                    M3Box(lh.x, lh.y, lh.z + 1.7f, 2.9f, 2.1f, 0.15f, DgWhite.WithAlpha(0.9f), false);
                    DgGlow(new Vector3(lh.x, lh.y, lh.z + 3f), 1f, hard);
                    M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    twoHands = false;
                    break;
                }
                case Kit.Knight:
                {
                    // the tall helm: two more slices and a crest of light; a sword and a hard-light shield
                    M3Cyl(hx, 0f, 37f, 4.6f, 4f, 1.6f, 8, holo.WithAlpha(0.55f), false);
                    M3Box(hx - 1f, 0f, 41f, 4.5f, 0.5f, 1.6f, hard.WithAlpha(0.9f), false);
                    M3Box(hx + 4.8f, 0f, 33f, 0.4f, 0.6f, 2.4f, DgWhite, false);  // the T visor
                    M3Box(hx + 4.8f, 0f, 34.2f, 0.4f, 3f, 0.5f, DgWhite, false);
                    M3OBox(new Vector3(14f, -6f, 19f), new Vector3(0.94f, -0.34f, 0f), new Vector3(0.34f, 0.94f, 0f), Vector3.forward,
                        new Vector3(0.8f, 5.6f, 7f), hard.WithAlpha(0.85f));  // the shield
                    M3Box(14.9f, -6.3f, 19f, 0.2f, 1f, 5f, RC.Mix(DgWhite, 0.4f), false);
                    M3Cyl(12f, 7f, 16.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    M3Box(21f, 7f, 18f, 9f, 0.6f, 1f, DgWhite.WithAlpha(0.85f), false);  // the blade
                    M3Box(13.5f, 7f, 18f, 0.6f, 3f, 0.6f, hard, false);  // the guard
                    DgGlow(new Vector3(30f, 7f, 18f), 0.7f, holo);
                    twoHands = false;
                    break;
                }
                case Kit.Ninja:
                {
                    M3Box(hx + 4.4f, 0f, 32.3f, 0.4f, 3.4f, 0.55f, hard, false);  // the mask slit
                    DgGlow(new Vector3(hx + 4.6f, 0f, 32.3f), 0.9f, hard);
                    for (int i = 0; i < 4; i++)  // the scarf: hard-light ribbons trailing behind, waving
                    {
                        float w = Mathf.Sin(t * 5f - i * 0.9f) * (1f + i * 0.6f);
                        M3Box(-5f - i * 3.6f, w, 29f - i * 0.8f + Mathf.Sin(t * 4f - i) * 0.6f, 1.8f, 0.9f, 0.4f, hard.WithAlpha(0.9f - i * 0.15f), false);
                    }
                    // the katana, held low and back
                    M3Cyl(rh.x, rh.y, rh.z - 1.5f, 1.8f, 1.8f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    M3Beam(new Vector3(12f, 6f, 18f), new Vector3(28f, 9f, 14f), 0.45f, DgWhite.WithAlpha(0.9f));
                    M3Box(12f, 6f, 18f, 0.5f, 1.8f, 0.5f, hard, false);
                    DgGlow(new Vector3(28f, 9f, 14f), 0.6f, holo);
                    twoHands = false;
                    break;
                }
                case Kit.Hemomancer:
                {
                    // the heart: a pulsing blood-red gem in the chest; a sickle of light
                    float beat = Mathf.Repeat(t * 1.3f, 1f);
                    float pulse = 1f + (beat < 0.12f ? 0.35f : beat < 0.28f ? 0.15f : 0f);
                    Vector3 hc = new Vector3(3f + lean * 2f, 0f, 21f);
                    M3Gem(hc, Vector3.right, Vector3.up, 2.2f * pulse, 2.8f * pulse, hard);
                    DgGlow(hc + new Vector3(2f, 0f, 0f), 1.6f * pulse, hard);
                    M3Box(hx + 4.6f, 0f, 32f, 0.4f, 2.8f, 0.5f, hard.Mix(DgWhite, 0.3f), false);
                    M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    M3Beam(new Vector3(12f, 6f, 17f), new Vector3(12f, 6f, 30f), 0.4f, holo.WithAlpha(0.8f));  // the haft
                    M3Beam(new Vector3(12f, 6f, 30f), new Vector3(19f, 7f, 28f), 0.5f, hard);
                    M3Beam(new Vector3(19f, 7f, 28f), new Vector3(22f, 7.5f, 24f), 0.4f, hard);
                    twoHands = false;
                    break;
                }
                case Kit.Engineer:
                {
                    // the hard hat: a brim and a dome; a drone at the shoulder; a stubby rivet gun
                    M3Cyl(hx, 0f, 36.2f, 6.4f, 6.4f, 0.5f, 10, hard.WithAlpha(0.9f), false);
                    M3Cyl(hx - 0.5f, 0f, 36.7f, 4.4f, 2.6f, 2.6f, 8, hard.WithAlpha(0.9f), false);
                    M3Box(hx + 4.2f, 0f, 32f, 0.4f, 3f, 0.8f, DgWhite, false);
                    Vector3 d = new Vector3(-6f, -11f, 34f + Mathf.Sin(t * 3f) * 1.5f);
                    M3Box(d.x, d.y, d.z, 2.4f, 2.4f, 1.2f, hard.Mix(DgInk, 0.35f), true);
                    for (int s = -1; s <= 1; s += 2)
                        DgBox(new Vector3(d.x, d.y + s * 2.8f, d.z + 1.6f), t * 20f, new Vector3(2.4f, 0.4f, 0.1f), DgWhite.WithAlpha(0.6f), false);
                    DgGlow(new Vector3(d.x + 2.6f, d.y, d.z), 0.7f, hard);
                    M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 4, holo.WithAlpha(0.5f * flick), false);
                    M3Cyl(lh.x, lh.y, lh.z - 1.5f, 2f, 2f, 3f, 4, holo.WithAlpha(0.5f * flick), false);
                    M3Box(15f, 3f, 19f, 4.5f, 2f, 2f, holo.WithAlpha(0.4f * flick), false);
                    M3Box(15f, 3f, 21.2f, 4.5f, 0.4f, 0.2f, hard, false);
                    M3Tube(new Vector3(19.5f, 3f, 19f), new Vector3(23f, 3f, 19f), 1.2f, 1f, 6, DgWhite.WithAlpha(0.8f), false);
                    DgGlow(new Vector3(23.5f, 3f, 19f), 0.8f, hard);
                    twoHands = false;
                    break;
                }
                default:  // Arcanist
                {
                    M3Cyl(hx, 0f, 35.9f, 4.4f, 1.6f, 3.6f, 8, holo.WithAlpha(0.45f * flick), false);  // a cowl
                    M3Box(hx + 4f, 0f, 32f, 0.4f, 2.6f, 0.5f, hard, false);
                    // the rune ring: eight hard-light glyphs turning round the body at the waist
                    for (int i = 0; i < 8; i++)
                    {
                        float a = t * 0.9f + i * MathX.Tau / 8f;
                        DgBox(new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, 17f + Mathf.Sin(a * 2f + t) * 0.6f), a,
                            new Vector3(0.3f, 1.3f, i % 2 == 0 ? 1.6f : 1f), hard, false);
                    }
                    // a floating orb before the hands
                    M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    M3Cyl(lh.x, lh.y, lh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                    Vector3 o = new Vector3(19f, 2.5f, 21f + Mathf.Sin(t * 2.4f) * 1.2f);
                    M3Gem(o, new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f), new Vector3(-Mathf.Sin(t), Mathf.Cos(t), 0f), 2.2f, 2.6f, hard);
                    DgGlow(o, 1.4f, hard);
                    twoHands = false;
                    break;
                }
            }
            if (twoHands)
            {
                M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
                M3Cyl(lh.x, lh.y, lh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
            }
            DgGlow(new Vector3(hx + 4.8f, 0f, 32f), 1.1f, holo);  // the eyes' glow
        }

        void DgHoloRifle(float len, Rgba holo, float flick)
        {
            M3Box(10f + len * 0.5f, 3f, 19f, len * 0.5f, 1.4f, 1.6f, holo.WithAlpha(0.35f * flick), false);
            M3Box(10f + len * 0.5f, 3f, 19f, len * 0.5f + 0.3f, 0.3f, 0.3f, DgWhite.WithAlpha(0.8f), false);
            DgGlow(new Vector3(10f + len, 3f, 19f), 0.9f, holo);
        }

        void DgHoloStaff(Vector3 rh, Rgba holo, Rgba hard, float flick, float t)
        {
            M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
            M3Beam(new Vector3(rh.x + 1f, rh.y, 4f), new Vector3(rh.x + 1f, rh.y, 34f), 0.5f, DgWhite.WithAlpha(0.75f));
            Vector3 top = new Vector3(rh.x + 1f, rh.y, 36.5f);
            DgDiamond(top, t * 2f, 1.7f, hard, false);
            DgGlow(top, 1.3f, hard);
        }

    }
}
