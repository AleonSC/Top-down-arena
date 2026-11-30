using UnityEngine;

namespace Arena
{
    /// Props and pickups as real models in the camera views (3D, first person; Docs/Views.md step 4, the owner's second batch),
    /// built from the solids (Solids.cs) at their real height; Top-down is never touched (every call is a no-op there).
    ///   crates    with Visual effects on, a hologram: see-through faces and glowing edge bars in the arena's holo colour
    ///             (pink below a third of its hits), a heavy crate with corner nodes; off, wood: planks, a dark frame on every
    ///             edge and a cross brace on each side (a heavy crate's frame iron)
    ///   barrels   a drum with two dark hoops and a rim (red; a health barrel green with a white cross on each side)
    ///   chests    a wooden box with gold bands, corners and a lock, its lid hinged at the back (swung open once opened)
    ///   pots      a tapered clay drum
    ///   The top-down drawing still lies on the lid (holo dropouts, cracks, the health barrel's cross), the hit flash whitens
    ///   the solids. From PvProp (Projection.cs).
    ///   pickups   coins: a gold disc standing up, turning; vector pickups: a cyan cube on its corner, turning; orbs: a gem
    ///             (green; a blood orb crimson; big ones bigger) bobbing and turning, blinking in its last 3 s. From
    ///             WorldRenderer.cs (PvPickupModel) in place of the standing sprite; medkit orbs and vests keep theirs.
    public partial class ArenaApp
    {
        /// The prop's model (from PvProp): true when drawn; what's drawn next (its top-down look) lies on its lid.
        bool PvPropModel(Prop p, V2 at)
        {
            if (!PvModelBegin(at))
                return false;
            float hw = Game.HalfW(p), hh = Game.HalfH(p), lift = p.Pos.Y - at.Y;
            float h = p.Kind == PropKind.Chest ? 16f : p.Kind == PropKind.Crate ? 20f : 22f;
            mO = new V2(at.X, at.Y + lift); mDir = new V2(1f, 0f); mSide = new V2(0f, 1f); mU = 1f;  // (the body frame is the arena's; z up)
            mAlpha = Mathf.Clamp01(p.Age / 0.15f);
            mWhite = p.HitT > 0f ? 0.7f * p.HitT / 0.15f : 0f;
            mTintA = 0f;
            M3Begin();
            m3Lift = lift;
            switch (p.Kind)
            {
                case PropKind.Crate:
                case PropKind.HeavyCrate:
                    if (fxOn) M3HoloCrate(p, hw, hh, h);
                    else M3WoodCrate(p.Kind == PropKind.HeavyCrate, hw, hh, h);
                    break;
                case PropKind.Barrel:
                    M3Barrel(hw, h, BarrelRed, false);
                    break;
                case PropKind.HealthBarrel:
                    M3Barrel(hw, h, new Rgba(0.2f, 0.62f, 0.32f), true);
                    break;
                case PropKind.Chest:
                    M3Chest(p, hw, hh, h);
                    break;
                default:  // a pot
                    M3Cyl(0f, 0f, lift, hw * 0.8f, hw * 0.55f, h, 14, new Rgba(0.66f, 0.38f, 0.22f));
                    break;
            }
            M3Flush();
            m3Lift = 0f;
            mAlpha = 1f; mWhite = 0f;
            // Its top-down look on the lid (an open chest's lid is up: its look lies on the box's top).
            pvMode = 3;
            pvLift = (p.Kind == PropKind.Chest && p.Open ? 10f : h) + lift;
            pvTopShift = new V2(0f, lift);
            return true;
        }

        float m3Lift;  // a dropping prop's height off the floor (added to every box's z below)

        /// An unlit glowing bar from a to b (z up), half thickness th.
        void M3Glow(Vector3 a, Vector3 b, float th, Rgba col)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            if (len < 1e-4f) return;
            ax /= len;
            Vector3 ay = Mathf.Abs(ax.z) > 0.9f ? Vector3.up : Vector3.Cross(Vector3.forward, ax).normalized;
            Vector3 az = Vector3.Cross(ax, ay);
            M3OBox((a + b) * 0.5f, ax, ay, az, new Vector3(len * 0.5f + th, th, th), col, false);
        }

        /// The twelve edges of a box (centre c, half sizes h) as bars.
        void M3BoxEdges(Vector3 c, Vector3 h, float th, Rgba col, bool glow)
        {
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = (i & 2) == 0 ? -1f : 1f;
                Vector3 p0 = c + new Vector3(sx * h.x, sy * h.y, -h.z), p1 = c + new Vector3(sx * h.x, sy * h.y, h.z);  // the uprights
                Vector3 q0 = c + new Vector3(-h.x, sy * h.y, sx * h.z), q1 = c + new Vector3(h.x, sy * h.y, sx * h.z);  // along x
                Vector3 r0 = c + new Vector3(sy * h.x, -h.y, sx * h.z), r1 = c + new Vector3(sy * h.x, h.y, sx * h.z);  // along y
                if (glow) { M3Glow(p0, p1, th, col); M3Glow(q0, q1, th, col); M3Glow(r0, r1, th, col); }
                else { M3Beam(p0, p1, th, col); M3Beam(q0, q1, th, col); M3Beam(r0, r1, th, col); }
            }
        }

        void M3HoloCrate(Prop p, float hw, float hh, float h)
        {
            float k = p.MaxHp > 0f ? p.Hp / p.MaxHp : 1f;
            Rgba ink = k < 0.34f ? PropHoloPink : PropHoloCyan;
            var c = new Vector3(0f, 0f, m3Lift + h * 0.5f);
            M3Box(c.x, c.y, c.z, hw, hh, h * 0.5f, ink.WithAlpha(0.13f), false);  // the see-through faces
            m3Bias = 0.5f;
            M3BoxEdges(c, new Vector3(hw, hh, h * 0.5f), 0.9f, ink, true);
            if (p.Kind == PropKind.HeavyCrate)  // the corner nodes and an inner frame
            {
                for (int i = 0; i < 8; i++)
                {
                    float sx = (i & 1) == 0 ? -1f : 1f, sy = (i & 2) == 0 ? -1f : 1f, sz = (i & 4) == 0 ? -1f : 1f;
                    M3Box(sx * hw, sy * hh, c.z + sz * h * 0.5f, 2f, 2f, 2f, ink, false);
                }
                M3BoxEdges(c, new Vector3(hw * 0.6f, hh * 0.6f, h * 0.3f), 0.6f, ink.WithAlpha(0.6f), true);
            }
            m3Bias = 0f;
        }

        void M3WoodCrate(bool heavy, float hw, float hh, float h)
        {
            var c = new Vector3(0f, 0f, m3Lift + h * 0.5f);
            M3Box(c.x, c.y, c.z, hw - 0.6f, hh - 0.6f, h * 0.5f - 0.6f, PropWood);
            m3Bias = 0.4f;
            Rgba frame = heavy ? PropIron : PropWoodDark;
            M3BoxEdges(c, new Vector3(hw - 1.4f, hh - 1.4f, h * 0.5f - 1.4f), 1.6f, frame, false);
            // a cross brace on each side, and the planks' seams
            for (int s = -1; s <= 1; s += 2)
            {
                M3Beam(new Vector3(-hw + 2f, s * hh, m3Lift + 2f), new Vector3(hw - 2f, s * hh, m3Lift + h - 2f), 1.1f, frame);
                M3Beam(new Vector3(s * hw, -hh + 2f, m3Lift + 2f), new Vector3(s * hw, hh - 2f, m3Lift + h - 2f), 1.1f, frame);
                M3Box(0f, s * hh, m3Lift + h * 0.5f, hw - 2f, 0.25f, 0.3f, PropWoodDark.WithAlpha(0.6f), false);
                M3Box(s * hw, 0f, m3Lift + h * 0.5f, 0.25f, hh - 2f, 0.3f, PropWoodDark.WithAlpha(0.6f), false);
            }
            m3Bias = 0f;
        }

        void M3Barrel(float r, float h, Rgba body, bool health)
        {
            M3Cyl(0f, 0f, m3Lift, r * 0.92f, r * 0.92f, h, 16, body);
            m3Bias = 0.3f;
            Rgba hoop = new Rgba(0.16f, 0.16f, 0.19f);
            M3Cyl(0f, 0f, m3Lift + h * 0.22f, r, r, 1.8f, 16, hoop);
            M3Cyl(0f, 0f, m3Lift + h * 0.72f, r, r, 1.8f, 16, hoop);
            M3Cyl(0f, 0f, m3Lift + h - 1.2f, r * 0.96f, r * 0.96f, 1.2f, 16, hoop);
            if (health)  // a white cross on four sides
                for (int i = 0; i < 4; i++)
                {
                    float a = MathX.Tau * i / 4f + 0.4f;
                    Vector3 o = new Vector3(Mathf.Cos(a) * r * 0.95f, Mathf.Sin(a) * r * 0.95f, m3Lift + h * 0.47f);
                    Vector3 ax = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), ay = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                    M3OBox(o, ax, ay, Vector3.forward, new Vector3(0.3f, 3.6f, 1.2f), MWhite, false);
                    M3OBox(o, ax, ay, Vector3.forward, new Vector3(0.3f, 1.2f, 3.6f), MWhite, false);
                }
            m3Bias = 0f;
        }

        void M3Chest(Prop p, float hw, float hh, float h)
        {
            Rgba wood = PropWood.Mix(new Rgba(0.45f, 0.22f, 0.12f), 0.35f);
            float bodyH = 10f, lidH = h - bodyH;
            M3Box(0f, 0f, m3Lift + bodyH * 0.5f, hw, hh, bodyH * 0.5f, wood);  // the box
            m3Bias = 0.4f;
            for (int s = -1; s <= 1; s += 2)  // gold bands round it, gold corners
                M3Box(s * hw * 0.55f, 0f, m3Lift + bodyH * 0.5f, 1.4f, hh + 0.4f, bodyH * 0.5f + 0.4f, PropGold);
            M3Box(0f, hh + 0.4f, m3Lift + bodyH - 2.6f, 2.2f, 0.5f, 2.6f, PropGold);  // the lock (on the front: +y, toward the bottom of the arena)
            m3Bias = 0f;
            // The lid, hinged along the back (y = -hh): closed, a box on top; open, swung up and back.
            float open = p.Open ? 1f : 0f;
            float ang = open * 1.9f;  // radians from closed
            Vector3 hinge = new Vector3(0f, -hh, m3Lift + bodyH);
            Vector3 ay = new Vector3(0f, Mathf.Cos(ang), Mathf.Sin(ang)), az = new Vector3(0f, -Mathf.Sin(ang), Mathf.Cos(ang));
            Vector3 lc = hinge + ay * hh + az * (lidH * 0.5f);
            M3OBox(lc, Vector3.right, ay, az, new Vector3(hw + 0.5f, hh + 0.5f, lidH * 0.5f), wood.Mix(MWhite, 0.06f));
            m3Bias = 0.4f;
            for (int s = -1; s <= 1; s += 2)
                M3OBox(lc + Vector3.right * (s * hw * 0.55f), Vector3.right, ay, az, new Vector3(1.4f, hh + 0.9f, lidH * 0.5f + 0.4f), PropGold);
            m3Bias = 0f;
        }

        /// A coin (kind 0), vector pickup (1) or orb (2: `blood`, `big`) at `at` as a turning solid, from WorldRenderer.cs in a
        /// camera view: true when drawn (its flat look is then left out).
        bool PvPickupModel(V2 at, int id, float r, int kind, float t, bool blood = false, bool big = false, float life = 99f)
        {
            if (!pvProject || pvMode == 2)
                return false;
            if (kind == 2 && life < 3f && MathX.Fmod(t, 0.25f) < 0.1f)
                return true;  // (blinking out)
            PvModelBegin(at);
            float bob = 2.5f * Mathf.Sin(t * 2.6f + id * 0.9f), z = r + 5f + bob, spin = t * 2.2f + id * 0.7f;
            Circle(at, r * 0.8f, new Rgba(0f, 0f, 0f, 0.3f), 12);  // its shadow
            mO = at; mDir = new V2(1f, 0f); mSide = new V2(0f, 1f); mU = 1f; mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            M3Begin();
            Vector3 c = new Vector3(0f, 0f, z), ax = new Vector3(Mathf.Cos(spin), Mathf.Sin(spin), 0f), ay = new Vector3(-ax.y, ax.x, 0f);
            if (kind == 0)  // a gold disc on edge, turning about its upright axis
            {
                M3Disc(c, ax, r, r * 0.28f, new Rgba(0.62f, 0.42f, 0.08f), Rgba.Gold);
            }
            else if (kind == 1)  // a cube on its corner: turned 45 degrees both ways
            {
                Vector3 bx = (ax + Vector3.forward).normalized, bz = Vector3.Cross(bx, ay).normalized;
                M3OBox(c, bx, ay, bz, new Vector3(r * 0.62f, r * 0.62f, r * 0.62f), new Rgba(0.3f, 0.88f, 1f));
                m3Bias = 0.3f;
                M3OBox(c, bx, ay, bz, new Vector3(r * 0.66f, r * 0.2f, r * 0.2f), new Rgba(0.85f, 1f, 1f), false);
                m3Bias = 0f;
            }
            else  // a gem: two pyramids on a ring
            {
                float g = big ? r * 1.25f : r;
                Rgba col = blood ? BloodOrbCol : OrbGreen;
                M3Gem(c, ax, ay, g * 0.75f, g * 1.05f, col);
            }
            M3Flush();
            PvModelEnd();
            return true;
        }

        /// A disc standing on edge: faces across `ax`, radius r, thickness th; its rim `rim`, its faces `face`.
        void M3Disc(Vector3 c, Vector3 ax, float r, float th, Rgba rim, Rgba face)
        {
            const int n = 12;
            Vector3 ay = new Vector3(-ax.y, ax.x, 0f), up = Vector3.forward;
            var front = new Vector3[n]; var back = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n;
                Vector3 o = ay * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r);
                front[i] = c + ax * th + o;
                back[n - 1 - i] = c - ax * th + o;
            }
            M3Open(out int f0);
            M3Face4(M3Body(ax), face, true, front);
            M3Face4(M3Body(-ax), face, true, back);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float am = MathX.Tau * (i + 0.5f) / n;
                Vector3 nrm = ay * Mathf.Cos(am) + up * Mathf.Sin(am);
                M3Face4(M3Body(nrm), rim, true, front[i], front[j], back[n - 1 - j], back[n - 1 - i]);
            }
            M3Close(f0, c);
        }

        /// A gem: a ring of `n` points (radius r) with a point above and below (half height hgt), around `c`.
        void M3Gem(Vector3 c, Vector3 ax, Vector3 ay, float r, float hgt, Rgba col)
        {
            const int n = 6;
            var ring = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n;
                ring[i] = c + ax * (Mathf.Cos(a) * r) + ay * (Mathf.Sin(a) * r);
            }
            Vector3 top = c + Vector3.forward * hgt, bot = c - Vector3.forward * hgt;
            M3Open(out int f0);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 nt = M3Out(Vector3.Cross(ring[j] - ring[i], top - ring[i]), (ring[i] + ring[j] + top) / 3f - c);
                Vector3 nb = M3Out(Vector3.Cross(bot - ring[i], ring[j] - ring[i]), (ring[i] + ring[j] + bot) / 3f - c);
                M3Face4(M3Body(nt), col.Mix(MWhite, 0.15f), true, ring[i], ring[j], top);
                M3Face4(M3Body(nb), col, true, ring[j], ring[i], bot);
            }
            M3Close(f0, c);
        }

        /// A face's normal turned outward (away from the solid's middle: `toFace` from it to the face).
        static Vector3 M3Out(Vector3 n, Vector3 toFace) => (Vector3.Dot(n, toFace) < 0f ? -n : n).normalized;

        /// An arena direction (x, y down, z up) in the body frame M3Face4 takes (here the frame is the arena's: the same).
        static Vector3 M3Body(Vector3 n) => n;
    }
}
