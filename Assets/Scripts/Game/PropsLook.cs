using UnityEngine;

namespace Arena
{
    /// The look of the arena's props (Props.cs): wooden and iron-bound crates, red barrels, the treasure
    /// chest, and your chest item: a card spinning in a beam of its rarity's colour (only you see yours).
    public partial class ArenaApp
    {
        static readonly Rgba PropWood = new Rgba(0.62f, 0.43f, 0.24f), PropWoodDark = new Rgba(0.36f, 0.23f, 0.12f);
        static readonly Rgba PropIron = new Rgba(0.5f, 0.53f, 0.58f), PropGold = new Rgba(1f, 0.8f, 0.3f);
        static readonly Rgba BarrelRed = new Rgba(0.78f, 0.17f, 0.13f);

        const float PropViewPad = 50f, PropViewTall = 90f;  // what a prop draws past its box (the drop-in's lift, the dust ring), and how high it reaches in the 3D view

        /// Would any of a prop show? `half`: half the flat view on each axis (ViewHalf).
        bool PropInView(Prop p, V2 half)
        {
            float hw = Game.HalfW(p), hh = Game.HalfH(p);
            if (Pv3D)  // (the tipped camera sees further up the ground: its box against the screen itself)
                return !PvOffScreen(p.Pos.X - hw - PropViewPad, p.Pos.Y - hh - PropViewPad, 0f, p.Pos.X + hw + PropViewPad, p.Pos.Y + hh + PropViewPad, PropViewTall, 0f);
            return Mathf.Abs(p.Pos.X - camFocus.X) <= half.X + PropViewPad + hw && Mathf.Abs(p.Pos.Y - camFocus.Y) <= half.Y + PropViewPad + hh;
        }

        void DrawProps(float t)
        {
            bool cull = CamZoomed;  // zoomed in or following you (Survival's big room holds hundreds of props): only draw what is in view
            V2 half = ViewHalf();
            foreach (var p in game.Props.Values)
            {
                if (cull && !PropInView(p, half))
                    continue;
                // Dropping in: it falls from a little above, then a puff of dust where it lands.
                float drop = Mathf.Clamp01(p.Age / 0.3f), lift = (1f - drop * drop) * 40f;
                float a = Mathf.Clamp01(p.Age / 0.15f);
                if (p.Age < 0.7f && p.Age > 0.25f)
                {
                    float k = (p.Age - 0.25f) / 0.45f;
                    Arc(p.Pos, Game.HalfW(p) + 6f + 22f * k, 3f, new Rgba(0.8f, 0.75f, 0.65f, 0.4f * (1f - k)), 24);
                }
                V2 at = p.Pos - new V2(0f, lift);
                // Pushed: two drag lines scratched into the floor behind it, fading over a few seconds (look B of Docs/Mockups/pushable-props.html).
                foreach (var sc in p.Scuffs)
                    Line(sc.A, sc.B, 2f, new Rgba(0.57f, 0.63f, 0.68f, 0.35f * (1f - sc.Age / Game.ScuffLife)));
                // Its shadow stays on the ground.
                float hw = Game.HalfW(p), hh = Game.HalfH(p);
                if (Game.Round(p))
                    Circle(p.Pos + new V2(3f, 5f), hw, new Rgba(0f, 0f, 0f, 0.3f * a), 20);
                else
                    FillRect(p.Pos.X - hw + 4f, p.Pos.Y - hh + 6f, hw * 2f, hh * 2f, new Rgba(0f, 0f, 0f, 0.3f * a));
                PvProp(p, at);  // first person: a solid box or drum, this drawing on its top (Views/Projection)
                switch (p.Kind)
                {
                    case PropKind.Crate:
                    case PropKind.HeavyCrate:
                        if (ArCrated(p))
                            DrawCrateCracks(p, at, a);  // (a boss's own arena: a crate from its kit, Views/Arena)
                        else if (fxOn)
                            DrawCrateHolo(p, at, a, t);  // PropsLook.cs: look A "Hologram" of Docs/Mockups/digital-props.html
                        else
                            DrawCrate(p, at, a);
                        break;
                    case PropKind.Barrel:
                        DrawBarrel(p, at, a, t);  // looks A (Hologram) when Visual effects are on
                        break;
                    case PropKind.Chest:
                        DrawChest(p, at, a, t);
                        break;
                }
                if (p.HitT > 0f)  // a white flash when it's hit
                {
                    var flash = new Rgba(1f, 1f, 1f, 0.45f * p.HitT / 0.15f);
                    if (Game.Round(p))
                        Circle(at, hw, flash, 20);
                    else
                        FillRect(at.X - hw, at.Y - hh, hw * 2f, hh * 2f, flash);
                }
                PvFloor();
            }
        }

        // --- Look A "Hologram" (Docs/Mockups/digital-props.html), used while Visual effects are on ---------------------
        // Crates are projected wireframes: a cyan glow, scanlines, edge segments that drop out and flicker as a crate
        // is worn down (pink below a third health), a heavy crate with an inner frame and corner nodes. With Visual effects
        // off the wood below draws as before; Reduced effects drops the scanlines, flicker and glitch slice.

        static readonly Rgba HoloCyanBase = new Rgba(0.31f, 0.89f, 1f);
        Rgba PropHoloCyan = HoloCyanBase;  // themed with the walls for the coming boss (WallInk, LayoutLook.cs)
        static readonly Rgba PropHoloPink = new Rgba(1f, 0.42f, 0.6f), PropHoloOrange = new Rgba(1f, 0.55f, 0.2f);

        /// The mockup's hash (so the dropouts fall exactly where the mockup's do), 0..1.
        static float PropHash(int n)
        {
            unchecked
            {
                uint x = (uint)(n ^ (int)0x9e3779b9);
                x *= 0x85ebca6bu;
                x ^= x >> 13;
                x *= 0xc2b2ae35u;
                x ^= x >> 16;
                return x / 4294967296f;
            }
        }

        /// A glowing line: two wide faint passes under the core.
        void GlowLine(V2 a, V2 b, float w, Rgba col)
        {
            Line(a, b, w + 5f, col.WithAlpha(col.A * 0.06f));
            Line(a, b, w + 2.5f, col.WithAlpha(col.A * 0.14f));
            Line(a, b, w, col);
        }

        /// The Slate props' line (crates, barrels; owner's pick, Dec 2026): one soft halo under a crisp line.
        void SlateLine(V2 a, V2 b, float w, Rgba col)
        {
            Line(a, b, w + 5f, col.WithAlpha(col.A * 0.10f));
            Line(a, b, w, col);
        }

        void SlateArc(V2 c, float r, float w, Rgba col, int segs)
        {
            Arc(c, r, w + 4f, col.WithAlpha(col.A * 0.10f), segs);
            Arc(c, r, w, col, segs);
        }

        static readonly Rgba PropSlab = new Rgba(0.07f, 0.08f, 0.10f);  // the dark slab under a Slate crate or barrel


        void DrawCrateHolo(Prop p, V2 c, float al, float t)
        {
            bool heavy = p.Kind == PropKind.HeavyCrate;
            float h = Game.HalfW(p), hp = p.MaxHp > 0f ? p.Hp / p.MaxHp : 1f, dmg = 1f - hp;
            int seed = p.Seed;
            // Breakable cover is warm (amber, heavy: orange) so it never reads as a wall or pillar, which keep the cool boss ink.
            var tint = heavy ? PropHoloOrange : PropHoloAmber;
            var col = (hp < 0.34f ? PropHoloPink : tint).WithAlpha(al);
            // The slab under it (like the Slate walls), then the projected pane and its scanlines.
            FillRect(c.X - h, c.Y - h, h * 2f, h * 2f, PropSlab.WithAlpha(al));
            FillRect(c.X - h, c.Y - h, h * 2f, h * 2f, tint.WithAlpha((heavy ? 0.13f : 0.11f) * al));
            if (!fxReduced)
                for (float y = -h + 1f; y < h; y += 3f)
                    FillRect(c.X - h, c.Y + y, h * 2f, 1f, tint.WithAlpha(0.10f * al));
            // The frame: 6 segments a side; worn crates lose some and the lost ones flicker back now and then.
            float lw = heavy ? 2f : 1.5f;
            // (Each run of lit segments in a row is drawn as one line: the same picture for a fifth of the vertices.)
            const int n = 6;
            for (int side = 0; side < 4; side++)  // top, right, bottom, left (segment i of a side is id 4 i + side)
                for (int i = 0; i < n; )
                {
                    if (!HoloOn(4 * i + side, seed, dmg, t))
                    {
                        i++;
                        continue;
                    }
                    int j = i + 1;
                    while (j < n && HoloOn(4 * j + side, seed, dmg, t))
                        j++;
                    float a = -h + 2f * h * i / n, b = -h + 2f * h * j / n;
                    if (side == 0)
                        SlateLine(c + new V2(a, -h), c + new V2(b, -h), lw, col);
                    else if (side == 1)
                        SlateLine(c + new V2(h, a), c + new V2(h, b), lw, col);
                    else if (side == 2)
                        SlateLine(c + new V2(b, h), c + new V2(a, h), lw, col);
                    else
                        SlateLine(c + new V2(-h, b), c + new V2(-h, a), lw, col);
                    i = j;
                }
            // The brace across, in five pieces (ids 24-28), and the heavy crate's inner plate: at half strength.
            var frameCol = col;
            col = col.WithAlpha(col.A * 0.45f);
            float inset = heavy ? 9f : 6f, span = 2f * h - 2f * inset, flip = (seed & 8) != 0 ? -1f : 1f;
            for (int i = 0; i < 5; )
            {
                if (!HoloOn(4 * n + i, seed, dmg, t))
                {
                    i++;
                    continue;
                }
                int j = i + 1;
                while (j < 5 && HoloOn(4 * n + j, seed, dmg, t))
                    j++;
                float f1 = i / 5f, f2 = j / 5f;
                SlateLine(c + new V2(-h + inset + span * f1, flip * (-h + inset + span * f1)), c + new V2(-h + inset + span * f2, flip * (-h + inset + span * f2)), 1f, col);
                i = j;
            }
            if (heavy)
            {
                float x0 = -h + 7f, s2 = 2f * h - 14f;
                SlateLine(c + new V2(x0, x0), c + new V2(x0 + s2, x0), 1f, col);
                SlateLine(c + new V2(x0 + s2, x0), c + new V2(x0 + s2, x0 + s2), 1f, col);
                SlateLine(c + new V2(x0 + s2, x0 + s2), c + new V2(x0, x0 + s2), 1f, col);
                SlateLine(c + new V2(x0, x0 + s2), c + new V2(x0, x0), 1f, col);
                for (int i = 0; i < 4; i++)
                {
                    float nx = (i & 1) != 0 ? h - 9f : -h + 5f, ny = (i & 2) != 0 ? h - 9f : -h + 5f;
                    FillRect(c.X + nx - 2f, c.Y + ny - 2f, 8f, 8f, col.WithAlpha(col.A * 0.12f));
                    FillRect(c.X + nx, c.Y + ny, 4f, 4f, col);
                }
                SlateLine(c + new V2(-4f, 0f), c + new V2(4f, 0f), 1f, col);
                SlateLine(c + new V2(0f, -4f), c + new V2(0f, 4f), 1f, col);
            }
            col = frameCol;
            // Corner brackets, always whole, so the crate stays readable however worn.
            float L = heavy ? 11f : 9f, bw = 2.8f, e = bw / 2f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) != 0 ? 1f : -1f, sy = (i & 2) != 0 ? 1f : -1f;
                V2 corner = c + new V2(sx * h, sy * h);
                SlateLine(corner + new V2(sx * e, 0f), corner + new V2(-sx * L, 0f), bw, col);
                SlateLine(corner + new V2(0f, sy * e), corner + new V2(0f, -sy * L), bw, col);
            }
            // A worn crate glitches: now and then a bright slice jumps across it.
            if (dmg > 0f && !fxReduced && MathX.Fmod(t * 0.7f + seed * 0.13f, 1f) < 0.07f)
            {
                float gy = -h + PropHash(Mathf.FloorToInt(t * 9f) + seed) * (2f * h - 5f);
                FillRect(c.X - h + 4f, c.Y + gy, 2f * h - 2f, 3f, col.WithAlpha(col.A * 0.4f));
            }
        }

        /// Is a crate's frame segment lit? Worn crates lose some; the lost ones flicker back now and then.
        bool HoloOn(int id, int seed, float dmg, float t) =>
            PropHash(seed * 31 + id) > dmg * 0.8f || (!fxReduced && Mathf.Sin(t * 14f + id * 2.3f) > 0.9f);

        /// A glowing ring.
        void GlowArc(V2 c, float r, float w, Rgba col, int segs)
        {
            Arc(c, r, w + 5f, col.WithAlpha(col.A * 0.06f), segs);
            Arc(c, r, w + 2.5f, col.WithAlpha(col.A * 0.14f), segs);
            Arc(c, r, w, col, segs);
        }

        /// A crate smashing with Visual effects on: the hologram's ring bursts and its edges fly apart in shards.
        void DrawHoloBreakFx(Effect fx, float k)
        {
            float al = 1f - k, r = fx.Radius / 1.6f;
            var col = PropHoloCyan.WithAlpha(al);
            GlowArc(fx.Pos, r * (1f + k * 1.3f), 1.5f, col, 32);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f + 0.3f, d = r * (0.4f + k * 2.4f);
                V2 from = fx.Pos + V2.FromAngle(a) * d, to = fx.Pos + V2.FromAngle(a + 0.5f) * (d + 5f);
                GlowLine(from, to, 1.5f, col);
            }
            if (k < 0.25f)
                Circle(fx.Pos, 4f, new Rgba(1f, 1f, 1f, 1f - k * 4f), 12);
        }

        /// Was this Debris a crate (not the boss fight's green health barrel)? Props.BreakProp sends their colours.
        static bool IsCrateDebris(Effect fx) => fx.Color.R > 0.55f && fx.Color.R < 0.8f && fx.Color.B < 0.45f && fx.Color.G >= 0.49f;

        // --- Look A, round two: barrels and the chest (Docs/Mockups/digital-props.html, "Barrels and the chest") -------

        static readonly Rgba PropHoloRed = new Rgba(1f, 0.35f, 0.35f), PropHoloAmber = new Rgba(1f, 0.82f, 0.23f);

        /// A projected disc: a faint fill and (unless Reduced) scanlines across it.
        void HoloDisc(V2 c, float r, Rgba fill, Rgba scan)
        {
            Circle(c, r, fill, 24);
            if (fxReduced)
                return;
            for (float y = -r + 1f; y < r; y += 3f)
            {
                float hw = Mathf.Sqrt(r * r - y * y);
                FillRect(c.X - hw, c.Y + y, 2f * hw, 1f, scan);
            }
        }

        void DrawBarrelHolo(V2 c, float r, float a)
        {
            Circle(c, r, PropSlab.WithAlpha(a), 24);
            HoloDisc(c, r, new Rgba(1f, 0.35f, 0.35f, 0.08f * a), new Rgba(1f, 0.55f, 0.55f, 0.10f * a));
            var red = PropHoloRed.WithAlpha(a);
            SlateArc(c, r, 1.8f, red, 32);
            Arc(c, r - 4f, 1f, red.WithAlpha(0.7f * a), 28);
            Arc(c, r * 0.5f, 1f, red.WithAlpha(0.6f * a), 20);
            // The hazard triangle, outlined in amber.
            var am = PropHoloAmber.WithAlpha(a);
            V2 top = c + new V2(0f, -6f), bl = c + new V2(-5.5f, 4f), br = c + new V2(5.5f, 4f);
            SlateLine(top, br, 1.4f, am);
            SlateLine(br, bl, 1.4f, am);
            SlateLine(bl, top, 1.4f, am);
            SlateLine(c + new V2(0f, -2.5f), c + new V2(0f, 0.8f), 1.6f, am);
            Circle(c + new V2(0f, 2.4f), 0.9f, am, 6);
        }

        void DrawCrate(Prop p, V2 c, float a)
        {
            bool heavy = p.Kind == PropKind.HeavyCrate;
            float h = Game.HalfW(p), s = h * 2f, x = c.X - h, y = c.Y - h;
            var wood = (heavy ? PropWood.Darkened(0.25f) : PropWood).WithAlpha(a);
            var dark = PropWoodDark.WithAlpha(a);
            FillRect(x, y, s, s, dark);
            // Three planks, each a slightly different shade, with dark seams between.
            float inset = heavy ? 6f : 4f, pw = (s - inset * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                float shade = ((p.Seed >> i) & 1) == 0 ? 0f : 0.08f;
                FillRect(x + inset, y + inset + i * pw + 0.75f, s - inset * 2f, pw - 1.5f, wood.Darkened(shade));
                FillRect(x + inset, y + inset + i * pw + 0.75f, s - inset * 2f, 1.5f, new Rgba(1f, 0.9f, 0.7f, 0.12f * a));  // a lit edge
            }
            // The brace across, and the frame.
            bool flip = (p.Seed & 8) != 0;
            Line(new V2(x + inset, flip ? y + s - inset : y + inset), new V2(x + s - inset, flip ? y + inset : y + s - inset), heavy ? 6f : 5f, dark);
            Line(new V2(x + inset, flip ? y + s - inset : y + inset), new V2(x + s - inset, flip ? y + inset : y + s - inset), 2f, wood.Mix(new Rgba(1f, 0.9f, 0.7f), 0.15f));
            if (heavy)
            {
                // PropIron bands and corner plates with rivets.
                var iron = PropIron.WithAlpha(a);
                FillRect(x, c.Y - 3f, s, 6f, iron.Darkened(0.2f));
                FillRect(c.X - 3f, y, 6f, s, iron.Darkened(0.2f));
                for (int i = 0; i < 4; i++)
                {
                    float cx = (i & 1) == 0 ? x : x + s - 12f, cy = (i & 2) == 0 ? y : y + s - 12f;
                    FillRect(cx, cy, 12f, 12f, iron);
                    Circle(new V2(cx + 6f, cy + 6f), 2f, new Rgba(0.85f, 0.88f, 0.92f, a), 6);
                }
            }
            DrawCrateCracks(p, c, a);
        }

        /// Cracks in a crate's top as it's worn down.
        void DrawCrateCracks(Prop p, V2 c, float a)
        {
            float h = Game.HalfW(p), s = h * 2f, x = c.X - h, y = c.Y - h;
            float hp = p.MaxHp > 0f ? p.Hp / p.MaxHp : 1f;
            var crack = new Rgba(0.12f, 0.07f, 0.03f, 0.9f * a);
            if (hp < 0.67f)
            {
                V2 o = new V2(x + s * 0.3f, y + s * 0.2f);
                Line(o, o + new V2(6f, 8f), 1.5f, crack);
                Line(o + new V2(6f, 8f), o + new V2(3f, 15f), 1.5f, crack);
            }
            if (hp < 0.34f)
            {
                V2 o = new V2(x + s * 0.72f, y + s * 0.62f);
                Line(o, o + new V2(-7f, 5f), 1.5f, crack);
                Line(o + new V2(-7f, 5f), o + new V2(-5f, 13f), 1.5f, crack);
                Line(o + new V2(-7f, 5f), o + new V2(-13f, 4f), 1.5f, crack);
            }
        }

        void DrawBarrel(Prop p, V2 c, float a, float t)
        {
            float r = Game.BarrelR;
            bool lit = p.Fuse > 0f;
            // Lit: it shakes and flashes faster and faster.
            if (lit)
                c += new V2(Mathf.Sin(t * 90f), Mathf.Cos(t * 77f)) * 1.5f;
            if (fxOn)
            {
                if (!lit)  // a slight red glow that pulses, so a barrel reads as danger from across the arena
                    Circle(c, r * 2.1f, new Rgba(1f, 0.25f, 0.2f, (0.05f + 0.07f * (0.5f + 0.5f * Mathf.Sin(t * 3.2f + p.Id))) * a), 22);
                DrawBarrelHolo(c, r, a);
            }
            else
            {
            Circle(c, r, BarrelRed.Darkened(0.4f).WithAlpha(a), 22);
            Circle(c, r - 2f, BarrelRed.WithAlpha(a), 22);
            Arc(c, r - 4f, 2f, PropIron.WithAlpha(a), 22);
            Arc(c, r * 0.5f, 2f, PropIron.Darkened(0.2f).WithAlpha(a), 18);
            // A hazard triangle on the lid.
            var yellow = new Rgba(1f, 0.82f, 0.2f, a);
            V2 top = c + new V2(0f, -6f), bl = c + new V2(-5.5f, 4f), br = c + new V2(5.5f, 4f);
            SetColor(yellow);
            Tri(top, br, bl);
            Line(c + new V2(0f, -2.5f), c + new V2(0f, 0.8f), 1.6f, new Rgba(0.1f, 0.08f, 0.05f, a));
            Circle(c + new V2(0f, 2.4f), 0.9f, new Rgba(0.1f, 0.08f, 0.05f, a), 6);
            }
            if (lit)
            {
                float rate = 1f - Mathf.Clamp01(p.Fuse / Game.BarrelFuse);
                bool on = Mathf.Sin(t * (25f + 40f * rate)) > 0f;
                if (on)
                    Circle(c, r, new Rgba(1f, 0.95f, 0.6f, 0.55f), 22);
                Arc(c, r + 4f + 8f * rate, 2f, new Rgba(1f, 0.6f, 0.2f, 0.8f), 24);
                for (int k = 0; k < 4; k++)  // sparks spitting from the fuse
                {
                    V2 d = V2.FromAngle(t * 13f + k * 1.7f);
                    Line(c + new V2(0f, -r) + d * 2f, c + new V2(0f, -r) + d * 7f, 1.5f, new Rgba(1f, 0.85f, 0.4f, 0.9f));
                }
            }
        }

        void DrawChest(Prop p, V2 c, float a, float t)
        {
            float hw = Game.ChestW / 2f, hh = Game.ChestH / 2f;
            float fade = p.Open ? Mathf.Clamp01(1f - (p.OpenT - 1.8f) / 0.7f) : 1f;
            a *= fade;
            if (a <= 0f)
                return;
            // A soft glow in its kind's ink under it while it waits (the hologram draws its own), and twinkles around it.
            var kindInk = ChestInkOf(p.Chest);
            if (!p.Open)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
                if (!fxOn)  // (the hologram lights the floor itself, ChestLooks.cs)
                    GradDisc(c, hw + 70f + 8f * pulse, kindInk.WithAlpha(0.13f + 0.05f * pulse), kindInk.WithAlpha(0f), 32);
                for (int k = 0; k < 4; k++)
                {
                    float f = MathX.Fmod(t * 0.7f + k * 0.25f, 1f);
                    V2 s = c + V2.FromAngle(k * 1.9f + p.Seed) * (hw + 6f) + new V2(0f, -18f * f);
                    float sz = 4f * Mathf.Sin(f * Mathf.PI);
                    var tw = kindInk.Mix(new Rgba(1f, 1f, 1f), 0.6f).WithAlpha(0.9f * Mathf.Sin(f * Mathf.PI));
                    Line(s - new V2(sz, 0f), s + new V2(sz, 0f), 1.4f, tw);
                    Line(s - new V2(0f, sz), s + new V2(0f, sz), 1.4f, tw);
                }
            }
            if (fxOn)
            {
                if (p.Open)
                    DrawNodeOpening(c, t, p.OpenT, p.Chest, a);  // bursts open like a relic node, its prize climbing out (NodeLook.cs)
                else
                    DrawChestLook(c, a, t, p.Chest, p.Open, p.OpenT);  // ChestLooks.cs
                return;
            }
            DrawPlainChest(p, c, a, t, hw, hh, kindInk);  // Plain: the Slate slab
        }

        /// A chest with Visual effects off (the Slate slab, owner's pick, Dec 2026): a dark slab with a lighter lid, one crisp outline and
        /// seam in its kind's ink, and its emblem on a framed slab plate; open, the lid stands up behind it, it's lit from inside and the
        /// light pours up (ChestLooks.cs ChestLight), with the same burst as with Visual effects on.
        void DrawPlainChest(Prop p, V2 c, float a, float t, float hw, float hh, Rgba ink)
        {
            var body = PickupSlab.WithAlpha(a);
            var lidCol = new Rgba(0.12f, 0.14f, 0.17f, a);
            var col = ink.WithAlpha(a);
            float seam = c.Y - hh + hh * 0.85f;
            if (p.Open)
            {
                float k = Mathf.Clamp01(p.OpenT / 0.25f), ly = c.Y - hh - 18f * k, lh = hh * 0.9f;
                FillRect(c.X - hw, ly, hw * 2f, lh, lidCol);  // the lid, standing up behind
                SlateLine(new V2(c.X - hw, ly), new V2(c.X + hw, ly), 1.2f, col.WithAlpha(0.7f * a));
                SlateLine(new V2(c.X + hw, ly), new V2(c.X + hw, ly + lh), 1.2f, col.WithAlpha(0.7f * a));
                SlateLine(new V2(c.X - hw, ly + lh), new V2(c.X - hw, ly), 1.2f, col.WithAlpha(0.7f * a));
                FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, body);
                if (p.OpenT < 2.5f)
                {
                    float glow = ChestLightK(p.OpenT);
                    GradQuad(new V2(c.X - hw + 3f, c.Y - hh + 2f), new V2(c.X + hw - 3f, c.Y - hh + 2f), new V2(c.X + hw - 3f, c.Y + hh * 0.4f),
                        new V2(c.X - hw + 3f, c.Y + hh * 0.4f), ink.Mix(new Rgba(1f, 1f, 1f), 0.5f).WithAlpha(0.75f * glow * a), ink.WithAlpha(0.05f * glow * a));
                    ChestLight(c, hw, hh, ink, p.OpenT, a);
                }
            }
            else
            {
                FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, body);
                FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 0.85f, lidCol);  // the lid
                SlateLine(new V2(c.X - hw, seam), new V2(c.X + hw, seam), 1.5f, col);
            }
            // One crisp outline in its kind's ink.
            SlateLine(new V2(c.X - hw, c.Y - hh), new V2(c.X + hw, c.Y - hh), 1.5f, col);
            SlateLine(new V2(c.X + hw, c.Y - hh), new V2(c.X + hw, c.Y + hh), 1.5f, col);
            SlateLine(new V2(c.X + hw, c.Y + hh), new V2(c.X - hw, c.Y + hh), 1.5f, col);
            SlateLine(new V2(c.X - hw, c.Y + hh), new V2(c.X - hw, c.Y - hh), 1.5f, col);
            if (!p.Open)
            {
                V2 m = c + new V2(0f, 1f);
                FillRect(m.X - 11f, m.Y - 11f, 22f, 22f, PickupSlab.WithAlpha(a));
                SlateLine(m + new V2(-11f, -11f), m + new V2(11f, -11f), 1.2f, col);
                SlateLine(m + new V2(11f, -11f), m + new V2(11f, 11f), 1.2f, col);
                SlateLine(m + new V2(11f, 11f), m + new V2(-11f, 11f), 1.2f, col);
                SlateLine(m + new V2(-11f, 11f), m + new V2(-11f, -11f), 1.2f, col);
                ChestEmblem(p.Chest, m, 1.25f, col, ink.Mix(new Rgba(1f, 1f, 1f), 0.6f).WithAlpha(a), a);
            }
            else
                DrawOpeningFx(c, t, p.OpenT, p.Chest, a);
        }

        /// Your chest item (nobody else sees theirs): a card spinning on the spot above a ring, in a beam of its
        /// rarity's colour, its icon on the face and a diamond on the back. Legendaries throw out turning rays.
        void DrawLoot(float t)
        {
            foreach (var l in game.Loots.Values)
            {
                if (l.Owner != game.MyId || l.Kind == LootKind.Upgrade && (l.Upgrade < 0 || l.Upgrade >= Upgrades.All.Length))
                    continue;
                bool isUp = l.Kind == LootKind.Upgrade;
                var u = isUp ? Upgrades.All[l.Upgrade] : null;
                var rc = Game.LootInk(l);  // (an upgrade's rarity; a build's pink or a piece's orange, like their chests)
                float grow = Mathf.Clamp01(l.Age / 0.45f), pop = 1f + 0.25f * Mathf.Sin(grow * Mathf.PI);
                bool near = game.MyLootInReach == l;
                // The beam and the ring on the ground.
                PvStandSprite(l.Pos, 0f, 0f);  // (first person: the beam stands up, the ring and shadow lie on the floor, Views/Projection)
                for (int i = 0; i < 4; i++)
                {
                    float w = (14f - i * 3f) * grow, up = (80f + i * 25f) * grow;
                    SetColor(rc.WithAlpha(0.07f));
                    Quad(l.Pos + new V2(-w, 0f), l.Pos + new V2(w, 0f), l.Pos + new V2(w * 0.4f, -up), l.Pos + new V2(-w * 0.4f, -up));
                }
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                PvFloor();
                Arc(l.Pos, 20f * grow, near ? 3f : 2f, rc.WithAlpha(near ? 0.9f : 0.45f + 0.2f * pulse), 28);
                if (near)
                    Arc(l.Pos, 20f + 10f * MathX.Fmod(t * 1.5f, 1f), 2f, rc.WithAlpha(0.6f * (1f - MathX.Fmod(t * 1.5f, 1f))), 28);
                Circle(l.Pos + new V2(0f, 2f), 10f * grow, new Rgba(0f, 0f, 0f, 0.3f), 16);  // its shadow
                if (!Pv3D)
                    PvStandSprite(l.Pos, 0f, -26f);  // (first person: the item at head height)
                V2 c = l.Pos + new V2(0f, -58f - 4f * Mathf.Sin(l.Age * 2.5f) - 20f * (1f - grow));
                float up3 = l.Pos.Y - c.Y - 2f;  // (the 3D view: how high its middle hangs, Views/Models/ReliefShots.cs)
                PvPlateFacing(l.Pos, c, 30f, up3, -4f);
                if (isUp && u.Rarity == Rarity.Legendary || l.Kind == LootKind.Relic || l.Kind == LootKind.Prize)
                    for (int k = 0; k < 6; k++)
                    {
                        V2 d = V2.FromAngle(t * 0.8f + k * MathX.Tau / 6f);
                        SetColor(rc.WithAlpha(0.13f * grow));
                        Tri(c, c + d.Rotated(0.12f) * 46f * grow, c + d.Rotated(-0.12f) * 46f * grow);
                    }
                Circle(c, 28f * grow, rc.WithAlpha(0.12f + 0.06f * pulse), 20);  // a halo
                // The card turns round its upright axis: its width is the cosine of the turn.
                bool prize = l.Kind == LootKind.Prize;  // a challenge's "?" card faces you, not turning, its "?" pulsing
                float spin = l.Age * 2.2f, cos = prize ? 1f : Mathf.Cos(spin), shine = Mathf.Abs(cos);
                if (Pv3D)
                    cos = 1f;  // (the slab itself turns)
                float hw = 16f * grow * pop * Mathf.Max(0.08f, Mathf.Abs(cos)), hh = 21f * grow * pop;
                bool face = cos >= 0f;
                if (Pv3D)
                    face = PvSlab(l.Pos, c, up3, prize ? 0f : spin, hw + 1.5f, hh + 1.5f, rc);
                else
                    FillRect(c.X - hw - 1.5f, c.Y - hh - 1.5f, hw * 2f + 3f, hh * 2f + 3f, rc);
                FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, face ? rc.Darkened(0.78f) : rc.Darkened(0.55f));
                if (prize)
                {
                    float qs = 22f * grow * pop * (1f + 0.06f * Mathf.Sin(t * 5f));
                    DrawQuestionMark(c + new V2(0f, -2f), qs, rc.WithAlpha(0.7f), 6f * grow);  // (a glow under the white mark, MysteryDoorLook.cs)
                    DrawQuestionMark(c + new V2(0f, -2f), qs, new Rgba(1f, 0.97f, 1f, 0.95f), 3f * grow);
                }
                else if (face && isUp)
                    DrawIconGl(PixelArt.RowsFor(u), c, 27f * grow * pop, cos);
                else if (face && l.Kind == LootKind.Relic)  // a relic: its artefact in its faction's ink
                {
                    Rgba ri;
                    int shape;
                    RelicStyle((RelicId)Mathf.Clamp(l.Item, 0, Relics.Count - 1), out ri, out shape);
                    RelicGlyph(c, 0.55f * grow * pop, shape, ri, cos);
                }
                else if (face && l.Kind == LootKind.Kit)  // a room kit: the floor kit's icon
                    DrawIconGl(PixelArt.RowsOf("floorkit"), c, 27f * grow * pop, cos);
                else if (face)  // a build or a piece: its chest's emblem
                    ChestEmblem(l.Kind == LootKind.Build ? ChestKind.Buildable : ChestKind.Piece, c, 1.1f * grow * pop * Mathf.Max(0.15f, Mathf.Abs(cos)), rc, rc.Mix(new Rgba(1f, 1f, 1f), 0.5f), 1f);
                else
                {
                    // The back: a diamond and a dot.
                    float dw = 9f * Mathf.Abs(cos) * grow, dh = 12f * grow;
                    SetColor(rc.WithAlpha(0.9f));
                    Quad(c + new V2(0f, -dh), c + new V2(dw, 0f), c + new V2(0f, dh), c + new V2(-dw, 0f));
                    Circle(c, 2f * grow, rc.Darkened(0.7f), 8);
                }
                // A sheen across the face as it turns toward you.
                if (prize)
                {
                    float sw = MathX.Fmod(t * 0.7f, 1.8f) - 0.4f;  // a sheen sweeping down it now and then
                    if (sw > 0f && sw < 1f)
                        FillRect(c.X - hw, c.Y - hh + sw * (hh * 2f - 6f), hw * 2f, 6f, new Rgba(1f, 1f, 1f, 0.18f));
                }
                else if (shine > 0.85f)
                    FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, new Rgba(1f, 1f, 1f, 0.25f * (shine - 0.85f) / 0.15f));
                PvFloor();
            }
        }

        /// A pixel-art icon drawn with GL, size px across, squeezed sideways by `squeeze` (a turning card).
        void DrawIconGl(string[] rows, V2 c, float size, float squeeze)
        {
            if (rows == null)
            {
                Circle(c, size * 0.25f, new Rgba(1f, 1f, 1f, 0.8f), 12);
                return;
            }
            int n = rows.Length;
            float px = size / n;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    Rgba col;
                    if (!PixelArt.PixelColor(rows[y][x], out col))
                        continue;
                    int from = x;
                    while (x + 1 < rows[y].Length && rows[y][x + 1] == rows[y][from])  // (a run of one colour is one rectangle)
                        x++;
                    float x0 = (from * px - size / 2f) * squeeze, x1 = ((x + 1) * px - size / 2f) * squeeze;
                    float lo = Mathf.Min(x0, x1), w = Mathf.Abs(x1 - x0);
                    FillRect(c.X + lo, c.Y - size / 2f + y * px, w + 0.2f, px + 0.2f, col);
                }
        }

        /// A crate or barrel smashed: splinters or shards flying out and a puff of dust.
        void DrawDebrisFx(Effect fx, float f)
        {
            if (fxOn && IsCrateDebris(fx))
            {
                DrawHoloBreakFx(fx, f);
                return;
            }
            int seed = (int)(fx.Pos.X * 7f + fx.Pos.Y * 13f);
            float ease = 1f - (1f - f) * (1f - f);
            Arc(fx.Pos, fx.Radius * (0.3f + 0.7f * ease), 4f * (1f - f), new Rgba(0.8f, 0.75f, 0.65f, 0.35f * (1f - f)), 24);
            for (int i = 0; i < 10; i++)
            {
                float ang = i * 0.63f + (seed % 17) * 0.37f, dist = fx.Radius * (0.5f + 0.5f * ((seed >> i) & 3) / 3f) * ease;
                V2 at = fx.Pos + V2.FromAngle(ang) * dist + new V2(0f, 10f * f * f);
                V2 along = V2.FromAngle(ang + f * (6f + i)) * (3f + i % 3);
                Line(at - along, at + along, 2.5f, (i % 3 == 0 ? fx.Color.Darkened(0.35f) : fx.Color).WithAlpha(1f - f));
            }
        }

        // --- The HUD: your item's card, and what the wave is waiting for ---------------------------------

        /// Standing on your chest item: its card, with F to take it and B to scrap it for vectors. Otherwise a line saying
        /// what's left to do (open the chest, fetch your item, or wait for a teammate's).
        void DrawTreasureHud(Player me)
        {
            if (me == null || tabHeld)
                return;
            // The card shows between waves too: chests are often opened then (the Expanding arena's chest nodes, a chest the
            // wave left behind), and the card used to wait for the next wave. Not under a full-screen pick (it draws over this).
            var near = game.MyLootInReach;
            if (near != null && (game.State == MatchState.Fighting || game.State == MatchState.Intermission && me.Offer == null && game.PathOffer == null && !game.HuntMapVoting))
            {
                DrawLootCard(me, near);
                return;
            }
            if (game.State != MatchState.Fighting)
                return;
            bool holding = game.Enemies.Count == 0 && game.Remaining == 0;
            string hint = null;
            if (game.MyLoot != null)
                hint = holding ? "The wave waits: walk onto your chest item to take it or scrap it" : "Your chest item is waiting for you";
            else if (holding)
            {
                foreach (var p in game.Props.Values)
                    if (p.Kind == PropKind.Chest && !p.Open)
                        hint = "Touch the chest to open it";
                if (hint == null)
                {
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var l in game.Loots.Values)
                    {
                        Player owner;
                        if (l.Owner != game.MyId && game.Players.TryGetValue(l.Owner, out owner) && !names.Contains(owner.Name))
                            names.Add(owner.Name);
                    }
                    if (names.Count > 0)
                        hint = "Waiting for " + string.Join(" and ", names.ToArray()) + " to deal with their chest item";
                }
            }
            if (hint == null)
                return;
            float pulse = holding ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f) : 0.7f;
            var r = HudChestHint;  // over the XP strip (HudLayout.cs)
            Ui.Pill(r, new Color(0.12f, 0.09f, 0.03f, 0.7f));
            Ui.Label(r, hint, 13, CrtStyle.Gold.WithAlpha(pulse), TextAnchor.MiddleCenter, true);
        }

        void DrawLootCard(Player me, Loot l)
        {
            bool up = l.Kind == LootKind.Upgrade;
            if (up && (l.Upgrade < 0 || l.Upgrade >= Upgrades.All.Length))
                return;
            var u = up ? Upgrades.All[l.Upgrade] : null;
            Color rc = Game.LootInk(l).ToColor();
            float now = Time.unscaledTime;
            // Beside the item (right of it, or left if there's no room), so you still see the arena around you.
            V2 at = ToUi(l.Pos);
            float w = 280f, h = 236f;
            float x = at.X + 46f;
            if (x + w > W - 10f)
                x = at.X - 46f - w;
            var r = new Rect(Mathf.Clamp(x, 10f, W - w - 10f), Mathf.Clamp(at.Y - h / 2f - 20f, 40f, H - h - 100f), w, h);
            Ui.Pill(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), rc.WithAlpha(0.16f + 0.06f * Mathf.Sin(now * 4f)));
            DkBox(r, rc, 1f);
            Ui.Pill(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, 92f), rc.WithAlpha(0.08f));
            bool prize = l.Kind == LootKind.Prize;
            if (up && u.Rarity == Rarity.Legendary || l.Kind == LootKind.Relic || prize)
            {
                float sweep = MathX.Fmod(now * 0.6f, 1.6f) - 0.3f;
                GUI.BeginGroup(r);
                Ui.Fill(new Rect(sweep * r.width, 0f, 18f, r.height), new Color(1f, 0.9f, 0.6f, 0.07f));
                GUI.EndGroup();
            }
            Ui.Label(new Rect(r.x + 12f, r.y + 10f, 140f, 16f), prize || Game.InPocket(l.Pos) ? "FROM A CHALLENGE" : "FROM A CHEST", 10, CrtStyle.Gold.WithAlpha(0.9f), TextAnchor.MiddleLeft, true);
            string rarity = up ? Upgrades.TagOf(u) : prize ? "PRIZE" : l.Kind == LootKind.Build ? "BUILD" : l.Kind == LootKind.Relic ? "RELIC" : l.Kind == LootKind.Kit ? "ROOM KIT"
                : Expansion.IsServiceCard((PieceCard)l.Item) || RoomCards.Is((PieceCard)l.Item) ? "ROOM CARD" : "PIECE CARD";
            float rw = 24f + rarity.Length * 7.5f;
            var ribbon = new Rect(r.xMax - rw - 12f, r.y + 8f, rw, 20f);
            Ui.Pill(ribbon, rc.WithAlpha(0.85f));
            Ui.Label(ribbon, rarity, 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            var tile = new Rect(r.x + r.width / 2f - 32f, r.y + 34f, 64f, 64f);
            if (!up)  // (an upgrade has its art panel)
            {
                Ui.Pill(new Rect(tile.x - 3f, tile.y - 3f, tile.width + 6f, tile.height + 6f), rc.WithAlpha(0.3f));
                Ui.Pill(tile, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f, 1f));
            }
            float bobY = 2f * Mathf.Sin(now * 3f);
            string name, desc;
            if (up)
            {
                DrawCardPanel(new Rect(r.x + 12f, tile.y - 3f, r.width - 24f, 70f), u, rc, 48f, false, 1f, l.Item, now);
                name = u.Name;
                desc = Upgrades.DescFor(u, me.Weapon);
                if (u.Grants != AbilityId.None)
                    desc += "  (on your first free key; move it in the Tab menu)";
            }
            else if (l.Kind == LootKind.Relic)
            {
                var rel = (RelicId)Mathf.Clamp(l.Item, 0, Relics.Count - 1);
                Ui.Dot(new Rect(tile.center.x - 18f, tile.center.y - 18f + bobY, 36f, 36f), rc, true);
                Ui.Dot(new Rect(tile.center.x - 8f, tile.center.y - 8f + bobY, 16f, 16f), Color.Lerp(rc, Color.white, 0.5f));
                name = Relics.Name(rel);
                desc = Relics.Desc(rel) + (me.Relic != RelicId.None ? "  Takes the place of your " + Relics.Name(me.Relic) + "." : "  Fills your relic slot.");
            }
            else if (prize)
            {
                Ui.Label(new Rect(tile.x, tile.y + bobY, tile.width, tile.height), "?", 44, Color.Lerp(rc, Color.white, 0.75f), TextAnchor.MiddleCenter, true);
                name = "Challenge Prize";
                desc = "Opens your prize pick: three cards, each rare or very rare. Sometimes a legendary pick waits behind it too.";
            }
            else if (l.Kind == LootKind.Kit)
            {
                var kit = Game.KitOf(l.Item);
                Ui.Icon(new Rect(tile.x + 8f, tile.y + 8f + bobY, 48f, 48f), PixelArt.Get("floorkit"), rc);
                name = kit.Name;
                int held = game.RoomTokens.Count;
                desc = (kit.Kind == RoomKind.Shop ? "Turns a Combat room into a shop." : "Turns a Combat room into this path's floor.")
                    + (held >= Expansion.MaxTokens ? "  The team's kits are full (" + held + " / " + Expansion.MaxTokens + ")." : "  Goes to the team's kits (" + held + " / " + Expansion.MaxTokens + "): spend it from the build window.");
            }
            else if (l.Kind == LootKind.Build)
            {
                int k = Mathf.Clamp(l.Item, 0, Market.Count - 1);
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(0.7f, 0.7f), tile.center);
                DrawBuildGlyph((BuildKind)k, new Rect(tile.center.x - 40f, tile.center.y - 40f + bobY, 80f, 80f), 1f);
                GUI.matrix = m;
                name = Market.Names[k];
                desc = Market.Blurbs[k] + "  Goes in your stash (" + me.Stash[k] + " / " + Market.StashMax + "): place it from the build map.";
            }
            else
            {
                var card = (PieceCard)l.Item;
                DrawCardGlyph(card, new Rect(tile.x + 10f, tile.y + 10f + bobY, 44f, 44f), rc);
                name = Expansion.CardName(card);
                int held = Game.HandCount(me);
                desc = Expansion.CardBlurb(card) + (held >= Expansion.HandMax ? "  Your hand is full (" + held + " / " + Expansion.HandMax + "): play or drop a card first." : "  Goes in your hand (" + held + " / " + Expansion.HandMax + ").");
            }
            Ui.Label(new Rect(r.x + 10f, r.y + 104f, r.width - 20f, 24f), name, 18, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(r.x + 16f, r.y + 132f, r.width - 32f, 62f), desc, desc.Length > 120 ? 11 : 12, CrtStyle.Text, TextAnchor.UpperCenter, false, true);
            if (prize)  // one key: a "?" card can't be scrapped
            {
                var open = new Rect(r.x + 16f, r.yMax - 36f, r.width - 32f, 26f);
                Ui.Pill(open, rc.WithAlpha(0.85f));
                Ui.Label(open, Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant() + "   OPEN", 12, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
                return;
            }
            // The two keys.
            var take = new Rect(r.x + 16f, r.yMax - 36f, r.width / 2f - 22f, 26f);
            var drop = new Rect(r.x + r.width / 2f + 6f, r.yMax - 36f, r.width / 2f - 22f, 26f);
            Ui.Pill(take, rc.WithAlpha(0.85f));
            Ui.Label(take, Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant() + "   TAKE", 12, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            Ui.Pill(drop, new Color(0.3f, 0.88f, 1f, 0.14f));
            Ui.Label(drop, Keybinds.KeyName(Keybinds.Get(KeyAction.DiscardItem)).ToUpperInvariant() + "   SCRAP +" + game.ScrapValue(l), 12, ScrapInk, TextAnchor.MiddleCenter, true);
        }
    }
}
