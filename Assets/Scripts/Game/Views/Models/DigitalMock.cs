using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only, DIGI=<0-4>, ShotDigital.cs): five "digital" player characters for the 3D view, built from the
    /// models' solids (Solids.cs) with no limbs to animate: parts float, snap, spin or glitch instead of walking.
    ///   0 Prism:   a low-poly crystal construct: a faceted cone body, a spinning gem head, orbiting shoulder shards, a crystal blade-gun
    ///   1 Voxel:   a chunky voxel figure on a 2-unit grid, moving in stop-motion steps; a cube head with pixel eyes and a block blaster
    ///   2 Holo:    a hologram in sliced rings over a projector puck; see-through, glowing, a slice glitching sideways now and then
    ///   3 Monitor: a hovering bot with a screen for a face (pixel eyes that blink), an antenna, mitten hands and a thruster
    ///   4 Stack:   a totem of floating slabs, each turning a beat after the one below, glowing joints in the gaps, a visor LED bar
    public partial class ArenaApp
    {
        internal static int digiMock = -1;      // Tools/Preview only
        internal static float digiTime = -1f;   // Tools/Preview only: a fixed clock for animation frames

        static readonly Rgba DgInk = Hx(0x10141c), DgSlate = Hx(0x2a3140), DgSteel = Hx(0x8f9bb0), DgCyan = Hx(0x5ef2ff), DgWhite = Hx(0xf2f7ff);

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

        /// A concept character in a camera view; false: draw it as before.
        bool PvDigital(Player p, float r, float t, Rgba col)
        {
            if (digiMock < 0 || !pvProject || pvMode != 1)
                return false;
            if (digiTime >= 0f) t = digiTime + p.Id * 0.37f;
            mO = p.Disp; mAim = p.Aim; mDir = V2.FromAngle(p.Aim); mSide = new V2(-mDir.Y, mDir.X); mU = r / 18f; mT = t;
            mAlpha = col.A; mWhite = p.Flash > 0f ? 0.85f : 0f; mTintA = 0f;
            if (!PvModelBegin(mO))
                return false;
            mU *= M3Scale;
            int role = Mathf.Min((int)p.Role, 2);
            Rgba RC = p.Def.Color;
            dgGlows.Clear(); dgGlowR.Clear(); dgGlowCols.Clear();
            M3Begin();
            switch (digiMock)
            {
                case 0: DgPrism(p, role, RC, t); break;
                case 1: DgVoxel(p, role, RC, t); break;
                case 2: DgHolo(p, role, RC, t); break;
                case 3: DgMonitor(p, role, RC, t); break;
                default: DgStack(p, role, RC, t); break;
            }
            M3Flush();
            for (int i = 0; i < dgGlows.Count; i++)
            {
                var g = dgGlows[i];
                Vector3 w = M3W(g);
                pvMode = 4;
                pvAnchor = new V2(w.x, w.y);
                pvLift = w.z;
                pvReach2 = 200f * 200f;
                Circle(pvAnchor, dgGlowR[i] * 2.6f * mU, Mc(dgGlowCols[i].WithAlpha(0.2f)), 14);
                Circle(pvAnchor, dgGlowR[i] * mU, Mc(dgGlowCols[i].Mix(MWhite, 0.6f).WithAlpha(0.9f)), 10);
            }
            PvModelEnd();
            return true;
        }

        // ---- 0 Prism: a low-poly crystal construct ----

        void DgPrism(Player p, int role, Rgba RC, float t)
        {
            float bob = Mathf.Sin(t * 2.2f) * 1.4f;
            float wide = role == 0 ? 1.25f : role == 1 ? 1f : 0.88f;
            Rgba crys = RC.Mix(DgWhite, 0.25f), deep = RC.Mix(DgInk, 0.55f);

            // the floor sigil: a flat hex under it, a ring that breathes
            float br = 0.5f + 0.5f * Mathf.Sin(t * 3f);
            M3Cyl(0f, 0f, 0.1f, 13f * wide, 13f * wide, 0.3f, 6, deep.WithAlpha(0.55f), false);
            M3Cyl(0f, 0f, 0.5f, 9f * wide + br, 9f * wide + br, 0.25f, 6, crys.WithAlpha(0.45f), false);

            // the body: a faceted cone standing on its point, a collar on top
            M3Cyl(0f, 0f, 5f + bob, 1.2f, 7.5f * wide, 14f, 5, deep);
            M3Cyl(0f, 0f, 19f + bob, 7.5f * wide, 5.5f * wide, 3.5f, 5, crys);
            // the core in its chest
            DgDiamond(new Vector3(4.5f * wide, 0f, 15f + bob), t * 2f, 1.6f, DgWhite, false);
            DgGlow(new Vector3(5f * wide, 0f, 15f + bob), 1.4f, RC);

            // the head: an octahedron spinning a hand's width above the collar
            float hz = 30f + bob + Mathf.Sin(t * 2.2f - 0.6f) * 0.8f;
            float sp = t * 1.4f;
            M3Gem(new Vector3(0f, 0f, hz), new Vector3(Mathf.Cos(sp), Mathf.Sin(sp), 0f), new Vector3(-Mathf.Sin(sp), Mathf.Cos(sp), 0f),
                5.2f, 6.2f, crys);
            DgGlow(new Vector3(3.5f, 0f, hz + 0.5f), 1f, DgWhite);

            // shoulder shards orbiting slowly
            int n = role == 0 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                float a = t * 0.9f + i * MathX.Tau / n;
                Vector3 c = new Vector3(Mathf.Cos(a) * 11f * wide, Mathf.Sin(a) * 11f * wide, 24f + bob + Mathf.Sin(t * 2f + i) * 1.5f);
                M3Gem(c, Vector3.right, Vector3.up, 1.8f, 3.6f, i == 0 ? crys : deep);
            }

            // the hands: floating diamonds, the crystal blade-gun between them
            Vector3 rh = new Vector3(13f, 7f, 17f + bob), lh = new Vector3(18f, -1f, 18f + bob);
            DgDiamond(rh, t * 3f, 2.2f, crys);
            DgDiamond(lh, -t * 3f, 2.2f, crys);
            float len = role == 0 ? 16f : role == 1 ? 18f : 22f;
            M3Tube(new Vector3(11f, 3f, 18.5f + bob), new Vector3(11f + len, 3f, 18.5f + bob), 2.6f, 0.4f, 4, crys, true, t * 0.5f);
            M3Tube(new Vector3(9f, 3f, 18.5f + bob), new Vector3(14f, 3f, 18.5f + bob), 1.4f, 3.2f, 4, deep);
            DgGlow(new Vector3(11f + len, 3f, 18.5f + bob), 0.9f, RC);
        }

        // ---- 1 Voxel: a chunky figure on a grid, stop-motion ----

        void DgVoxel(Player p, int role, Rgba RC, float t)
        {
            // everything snaps to whole steps: a hop every other beat
            int beat = Mathf.FloorToInt(t * 5f);
            float hop = (beat & 3) == 0 ? 2f : 0f;
            M3Walk(p.Id, out float swing, out float amt, out V2 mv);
            int step = amt > 0.1f ? (swing > 0f ? 1 : -1) : 0;
            float wide = role == 0 ? 1.2f : 1f;
            Rgba bodyC = RC.Mix(DgSlate, 0.35f), dark = RC.Mix(DgInk, 0.6f), skin = DgSteel;

            // feet: two cubes, one forward a whole block when walking
            for (int s = -1; s <= 1; s += 2)
                M3Box(s == step ? 2f : s == -step ? -2f : 0f, s * 4f * wide, 2f, 3f, 2f, 2f, dark);
            // legs and hips
            for (int s = -1; s <= 1; s += 2)
                M3Box(0f, s * 4f * wide, 6f + hop * 0.5f, 2f, 2f, 2f, skin);
            M3Box(0f, 0f, 10f + hop, 4f, 6f * wide, 2f, dark);
            // the torso: a stack of blocks, a stripe in the role colour
            M3Box(0f, 0f, 16f + hop, 4f, 6f * wide, 4f, bodyC);
            m3Bias = 0.3f;
            M3Box(4.2f, 0f, 17f + hop, 0.3f, 6f * wide, 1f, RC.Mix(DgWhite, 0.3f), false);
            m3Bias = 0f;
            if (role == 0)
                for (int s = -1; s <= 1; s += 2)
                    M3Box(0f, s * 8.5f, 20f + hop, 4f, 2.5f, 2f, dark);  // shoulder blocks
            M3Box(-6f, 0f, 16f + hop, 2f, 4f, 4f, dark);  // a backpack block

            // the head: a big cube with pixel eyes and a role mark on top
            float hz = 27f + hop;
            M3Box(0f, 0f, hz, 5.5f, 5.5f, 5.5f, skin);
            m3Bias = 0.4f;
            M3Box(5.6f, 0f, hz + 0.5f, 0.3f, 4.5f, 2f, DgInk, false);
            bool blink = (beat % 17) == 0;
            for (int s = -1; s <= 1; s += 2)
                M3Box(5.9f, s * 2.2f, hz + 0.5f, 0.3f, 1f, blink ? 0.25f : 1f, DgCyan, false);
            m3Bias = 0f;
            if (role == 1)
            {
                M3Box(0f, 0f, hz + 7.5f, 1f, 3f, 1f, DgWhite, false);
                M3Box(0f, 0f, hz + 7.5f, 3f, 1f, 1f, DgWhite, false);
            }
            else if (role == 2)
                M3Box(-2f, 0f, hz + 7f, 3f, 1f, 1.5f, RC, false);  // a fin
            else
                M3Box(0f, 0f, hz + 6.5f, 5.5f, 1f, 1f, RC, false);  // a crest

            // the arms: a block at the shoulder, the hands on a block blaster
            Vector3 rh = new Vector3(10f, 5f, 16f + hop), lh = new Vector3(14f, -3f, 16f + hop);
            M3Box(4f, 7f * wide, 18f + hop, 2f, 2f, 2f, bodyC);
            M3Box(6f, -7f * wide, 18f + hop, 2f, 2f, 2f, bodyC);
            M3Box(rh.x, rh.y, rh.z, 2f, 2f, 2f, skin);
            M3Box(lh.x, lh.y, lh.z, 2f, 2f, 2f, skin);
            M3Box(15f, 3f, 18.5f + hop, 6f, 2f, 2f, dark);
            M3Box(22f, 3f, 18.5f + hop, 1f, 1.5f, 1.5f, RC, false);
            M3Box(13f, 3f, 22f + hop, 2f, 1f, 1f, DgSteel);
            if ((beat & 1) == 0) DgGlow(new Vector3(23.5f, 3f, 18.5f + hop), 0.8f, RC);
        }

        // ---- 2 Holo: a sliced hologram over a projector ----

        void DgHolo(Player p, int role, Rgba RC, float t)
        {
            float wide = role == 0 ? 1.2f : role == 1 ? 1f : 0.9f;
            Rgba holo = RC.Mix(DgCyan, 0.35f);
            float flick = 0.75f + 0.25f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7f);

            // the projector puck on the floor and its rim
            M3Cyl(0f, 0f, 0f, 8f, 7f, 2.2f, 12, DgSlate);
            M3Cyl(0f, 0f, 2.2f, 7f, 6.4f, 0.4f, 12, holo, false);
            // a cone of light up from it
            M3Cyl(0f, 0f, 2.6f, 6.2f, 9f * wide, 6f, 12, holo.WithAlpha(0.12f * flick), false);

            // the glitch: one slice jumps sideways for a moment, every couple of seconds
            int g = Mathf.FloorToInt(t * 0.6f);
            float gPh = t * 0.6f - g;
            int gSlice = (g * 7) % 9;
            float gOff = gPh < 0.12f ? ((g & 1) == 0 ? 2.5f : -2.5f) : 0f;

            // the body in slices: legs as two columns, a torso, shoulders, a head; each a thin ring with a gap above it
            float[] z = { 9f, 12f, 15f, 18f, 21f, 24f, 27f, 31f, 34f };
            float[] rr = { 4.5f, 5f, 6f, 7f, 7.6f, 8.6f, 4f, 5f, 4.6f };
            for (int i = 0; i < z.Length; i++)
            {
                float off = i == gSlice ? gOff : 0f;
                float rad = rr[i] * (i < 6 ? wide : 1f);
                float a = (0.5f + 0.2f * Mathf.Sin(t * 3f + i * 0.7f)) * flick;
                M3Cyl(0f, off, z[i], rad, rad * 0.94f, 1.6f, i >= 6 ? 8 : 10, holo.WithAlpha(a), false);
                M3Cyl(0f, off, z[i] + 1.6f, rad * 0.95f, rad * 0.95f, 0.25f, i >= 6 ? 8 : 10, DgWhite.WithAlpha(0.55f * flick), false);  // its bright rim
            }
            for (int s = -1; s <= 1; s += 2)
                M3Cyl(0f, s * 3f * wide, 3.5f, 1.8f, 2.2f, 5f, 6, holo.WithAlpha(0.3f * flick), false);  // the legs fade into the beam
            // the eye band
            M3Box(4.6f, 0f, 32f, 0.4f, 3.2f, 0.6f, DgWhite, false);
            DgGlow(new Vector3(4.8f, 0f, 32f), 1.1f, holo);
            // a spine of light
            M3Beam(new Vector3(-1f, 0f, 3f), new Vector3(-1f, 0f, 36f), 0.35f, holo.WithAlpha(0.5f));

            // the hands and gun: a hard-light rifle drawn in outline boxes
            Vector3 rh = new Vector3(12f, 6f, 18f), lh = new Vector3(17f, -1f, 19f);
            M3Cyl(rh.x, rh.y, rh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
            M3Cyl(lh.x, lh.y, lh.z - 1.5f, 2f, 2f, 3f, 6, holo.WithAlpha(0.5f * flick), false);
            float len = role == 2 ? 20f : 15f;
            M3Box(10f + len * 0.5f, 3f, 19f, len * 0.5f, 1.4f, 1.6f, holo.WithAlpha(0.35f * flick), false);
            M3Box(10f + len * 0.5f, 3f, 19f, len * 0.5f + 0.3f, 0.3f, 0.3f, DgWhite.WithAlpha(0.8f), false);
            DgGlow(new Vector3(10f + len, 3f, 19f), 0.9f, holo);
        }

        // ---- 3 Monitor: a hovering bot with a screen face ----

        void DgMonitor(Player p, int role, Rgba RC, float t)
        {
            float bob = Mathf.Sin(t * 2.6f) * 1.2f;
            float wide = role == 0 ? 1.2f : role == 1 ? 1f : 0.9f;
            Rgba shell = role == 1 ? Hx(0xe8edf4) : role == 0 ? Hx(0x9aa6b4) : Hx(0x3b4252);
            Rgba trim = RC;

            // the thruster: a cone pointing down, its flame flickering
            float fl = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 17f));
            M3Cyl(0f, 0f, 5f + bob, 2.5f, 4.5f, 3f, 8, DgSlate);
            M3Cyl(0f, 0f, 1.5f + bob + (1f - fl) * 2f, 0.4f, 2.4f, 3.5f * fl, 8, trim.Mix(DgWhite, 0.4f).WithAlpha(0.7f), false);
            DgGlow(new Vector3(0f, 0f, 3.5f + bob), 1.6f * fl, trim);
            // the floor: a soft disc of its glow
            M3Cyl(0f, 0f, 0.1f, 7f, 7f, 0.2f, 12, trim.WithAlpha(0.18f * fl), false);

            // the body: a rounded chassis (an 8-sided drum), a role band round it
            M3Cyl(0f, 0f, 8f + bob, 6.5f * wide, 7.5f * wide, 9f, 8, shell);
            M3Cyl(0f, 0f, 12f + bob, 7.6f * wide, 7.6f * wide, 1.6f, 8, trim, false);
            if (role == 1)
            {
                M3Box(7.8f * wide, 0f, 14.5f + bob, 0.3f, 1f, 2.8f, DgWhite, false);
                M3Box(7.8f * wide, 0f, 14.5f + bob, 0.3f, 2.8f, 1f, DgWhite, false);
            }

            // the head: a monitor on a short neck, its screen facing the aim
            float hz = 26f + bob;
            M3Cyl(0f, 0f, 17f + bob, 1.6f, 1.6f, 3f, 6, DgSlate);
            M3Box(0f, 0f, hz, 6.5f, 8f * wide, 6f, shell);
            m3Bias = 0.3f;
            M3Box(6.6f, 0f, hz, 0.3f, 6.8f * wide, 4.8f, DgInk, false);  // the screen
            m3Bias = 0.5f;
            // the eyes: two pixel blocks that blink, and look the way you move
            M3Walk(p.Id, out float swing, out float amt, out V2 mv);
            float look = Mathf.Clamp(mv.Y * amt, -1f, 1f) * 1.5f;
            bool blink = Mathf.Repeat(t, 3.1f) < 0.12f;
            Rgba eye = role == 0 ? Hx(0xffb23a) : role == 1 ? Hx(0x7dffb0) : DgCyan;
            for (int s = -1; s <= 1; s += 2)
                M3Box(6.9f, s * 2.6f + look, hz + 0.6f, 0.3f, 1.1f, blink ? 0.2f : 1.6f, eye, false);
            M3Box(6.9f, 0f, hz - 2.8f, 0.3f, 2.4f, 0.3f, eye.WithAlpha(0.6f), false);  // the mouth line
            m3Bias = 0f;
            // the antenna and its blinking tip
            M3Beam(new Vector3(-2f, 3f, hz + 6f), new Vector3(-3f, 4.5f, hz + 12f), 0.4f, DgSlate);
            bool on = Mathf.Repeat(t, 1.2f) < 0.6f;
            M3Box(-3f, 4.5f, hz + 12.5f, 1f, 1f, 1f, on ? trim.Mix(DgWhite, 0.3f) : DgSlate, !on);
            if (on) DgGlow(new Vector3(-3f, 4.5f, hz + 12.5f), 0.9f, trim);
            if (role == 0)
                for (int s = -1; s <= 1; s += 2)
                    M3Box(0f, s * (8.6f * wide + 1f), hz, 4f, 1f, 4f, trim);  // ear plates

            // floating mitten hands on a stubby blaster
            float hb = Mathf.Sin(t * 2.6f - 0.8f) * 1.2f;
            Vector3 rh = new Vector3(12f, 7f, 15f + hb), lh = new Vector3(16f, -1f, 16f + hb);
            M3Box(rh.x, rh.y, rh.z, 2.8f, 2.4f, 2.6f, shell);
            M3Box(lh.x, lh.y, lh.z, 2.8f, 2.4f, 2.6f, shell);
            M3Box(15f, 3f, 17f + hb, 5f, 2.2f, 2.2f, DgSlate);
            M3Tube(new Vector3(19f, 3f, 17f + hb), new Vector3(23f, 3f, 17f + hb), 1.6f, 1.2f, 8, trim);
            DgGlow(new Vector3(23.5f, 3f, 17f + hb), 0.8f, trim);
        }

        // ---- 4 Stack: a totem of floating slabs ----

        void DgStack(Player p, int role, Rgba RC, float t)
        {
            float wide = role == 0 ? 1.2f : role == 1 ? 1f : 0.9f;
            Rgba slab = role == 1 ? Hx(0xdfe5ee) : Hx(0x2c3342), edge = RC, joint = RC.Mix(DgWhite, 0.35f);
            float lift = Mathf.Sin(t * 2f) * 0.8f;

            // each slab turns a beat after the one below it, and rises a little apart
            System.Func<int, float> Tw = i => Mathf.Sin(t * 1.7f - i * 0.75f) * 0.22f;
            System.Func<int, float> Gap = i => i * (0.4f + 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 2f - i * 0.6f)));

            // 0 the base plate (feet), 1 hips, 2 chest, 3 shoulders, 4 head
            DgBox(new Vector3(0f, 0f, 1.5f), Tw(0), new Vector3(5f, 7f * wide, 1.5f), slab);
            DgBox(new Vector3(0f, 0f, 3.1f), Tw(0), new Vector3(5.2f, 7.2f * wide, 0.2f), edge, false);
            float z1 = 7f + Gap(1) + lift;
            DgBox(new Vector3(0f, 0f, z1), Tw(1), new Vector3(4f, 5.5f * wide, 2.5f), slab);
            float z2 = 14.5f + Gap(2) + lift;
            DgBox(new Vector3(0f, 0f, z2), Tw(2), new Vector3(5f, 7f * wide, 4f), slab);
            DgBox(new Vector3(0f, 0f, z2 - 1f), Tw(2), new Vector3(5.2f, 7.2f * wide, 0.5f), edge, false);
            float z3 = 21.5f + Gap(3) + lift;
            DgBox(new Vector3(0f, 0f, z3), Tw(3), new Vector3(4f, (role == 0 ? 11f : 9f) * wide, 1.6f), slab);
            float z4 = 28f + Gap(4) + lift;
            DgBox(new Vector3(0f, 0f, z4), Tw(4), new Vector3(4.5f, 4.5f, 4f), slab);
            // the visor: an LED bar with a light running along it
            float a4 = Tw(4);
            Vector3 fwd = new Vector3(Mathf.Cos(a4), Mathf.Sin(a4), 0f), side = new Vector3(-Mathf.Sin(a4), Mathf.Cos(a4), 0f);
            m3Bias = 0.3f;
            DgBox(new Vector3(0f, 0f, z4 + 0.5f) + fwd * 4.6f, a4, new Vector3(0.3f, 3.8f, 0.9f), DgInk, false);
            float run = Mathf.PingPong(t * 6f, 6f) - 3f;
            DgBox(new Vector3(0f, 0f, z4 + 0.5f) + fwd * 4.85f + side * run, a4, new Vector3(0.3f, 0.8f, 0.6f), edge.Mix(DgWhite, 0.3f), false);
            m3Bias = 0f;
            DgGlow(new Vector3(0f, 0f, z4 + 0.5f) + fwd * 5f + side * run, 0.8f, edge);
            if (role == 1)
                DgBox(new Vector3(0f, 0f, z4 + 6.5f + lift * 0.5f), t * 0.8f, new Vector3(3.5f, 3.5f, 0.3f), joint.WithAlpha(0.7f), false);  // a flat halo square
            else if (role == 2)
                DgBox(new Vector3(-1f, 0f, z4 + 5f), a4, new Vector3(3f, 0.6f, 1f), edge, false);

            // the joints: glowing cubes in the gaps
            float[] jz = { (3.1f + z1 - 2.5f) * 0.5f, (z1 + 2.5f + z2 - 4f) * 0.5f, (z2 + 4f + z3 - 1.6f) * 0.5f, (z3 + 1.6f + z4 - 4f) * 0.5f };
            for (int i = 0; i < jz.Length; i++)
                DgDiamond(new Vector3(0f, 0f, jz[i]), t * 2f + i, 1.1f, joint, false);

            // the arms: two floating slabs off the shoulders, holding a slab rifle
            float ta = Tw(3);
            Vector3 rh = new Vector3(12f, 6f, z3 - 4f), lh = new Vector3(16f, -2f, z3 - 3.5f);
            DgBox(rh, ta, new Vector3(2.5f, 1.6f, 2f), slab);
            DgBox(lh, ta, new Vector3(2.5f, 1.6f, 2f), slab);
            float len = role == 0 ? 14f : role == 1 ? 15f : 19f;
            DgBox(new Vector3(9f + len * 0.5f, 2.5f, z3 - 2.5f), 0f, new Vector3(len * 0.5f, 1.4f, 1.8f), slab);
            DgBox(new Vector3(9f + len * 0.5f, 2.5f, z3 - 0.5f), 0f, new Vector3(len * 0.5f - 1f, 1.5f, 0.25f), edge, false);
            DgGlow(new Vector3(9f + len, 2.5f, z3 - 2.5f), 0.8f, edge);
        }
    }
}
