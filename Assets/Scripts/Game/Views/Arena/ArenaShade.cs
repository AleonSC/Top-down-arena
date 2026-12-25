using UnityEngine;

namespace Arena
{
    /// What stands in the light of an arena look (ArenaKit.cs, ArTheme): the shadows on its walls and round its crates, laid with the pieces. The light
    /// comes from where it does for the walls' and bodies' shadows on the floor (CastShadows.cs, PvShadowDir); a wall's own bricks and mouldings have
    /// theirs in its picture's relief (Tools/Blender/ArenaKit/bake.py).
    public partial class ArenaApp
    {
        const float ArCornerDark = 0.55f, ArCornerFar = 26f;  // a corner where another wall stands out: dark in it, and gone this far along
        const float ArThrown = 0.76f, ArThrownFar = 0.35f;    // how dark a shadow is (on the floor too), and at a narrow one's far edge
        const float ArThrownX = 0.80f, ArThrownZ = 0.85f;     // on a wall, for each unit something stands out: how far to the right, how far down
        const float ArLeastOut = 3f;                          // a picture hung on a wall throws one as if it stood this far out, at least

        /// The shadows on a stretch s0..s1 of a wall, and what hangs on it, in the order they're drawn.
        void ArShade(ArPiece p, ArRun r, float s0, float s1)
        {
            for (int end = 0; end < 2; end++)
            {
                if (!ArStandsOut(r, end == 0) || (end == 0 ? s0 : r.Len - s1) > ArCornerFar)
                    continue;
                float a = end == 0 ? s0 : Mathf.Max(s0, r.Len - ArCornerFar), b = end == 0 ? Mathf.Min(s1, ArCornerFar) : s1;
                float da = 1f - (end == 0 ? a : r.Len - a) / ArCornerFar, db = 1f - (end == 0 ? b : r.Len - b) / ArCornerFar;
                ArDark(p, r, a, b, 0f, 0f, PvWallH, PvWallH, ArCornerDark * da, ArCornerDark * db, ArCornerDark * db, ArCornerDark * da, arNow.FootStands);
            }
            if (arNow.EaveOut > 0f)
            {
                float z = arNow.EaveLow, z1 = z - arNow.EaveOut * ArThrownZ - 1f;
                ArDark(p, r, s0, s1, z1, z1, z, z, ArThrownFar, ArThrownFar, ArThrown, ArThrown);
            }
            int from = p.Quads.Count;
            arNow.DressPanel(this, p, r, s0, s1);
            bool shines = false;
            for (int i = from; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                bool lit = q.Out.x != 0f || q.Out.y != 0f || q.Out.z != 0f;  // (not: it shines by itself)
                shines |= q.U0 != 0f && !lit;
                if (q.V0 < 0f && !q.Bare && lit && ArCast(r, q, s0, s1, out var cast))
                    p.Quads.Insert(i++, cast);
            }
            for (int i = 0, at = from; p.Wires != null && i < p.Wires.Length; i++)
                if (ArCast(r, p.Wires[i], s0, s1, out var cast))
                    p.Quads.Insert(at++, cast);
            // where the light comes from the side a wall stands out on, that throws its edge down this one
            float wide = ArAcross(r, out bool start) * PvWallH;
            if (!arNow.Shining && wide > 1f && ArStandsOut(r, start) && (start ? s0 : r.Len - s1) < wide)
            {
                int at = shines ? from : p.Quads.Count;  // (never over what shines)
                float a = start ? s0 : Mathf.Max(s0, r.Len - wide), b = start ? Mathf.Min(s1, wide) : s1, soft = 5f;
                float za = PvWallH * (1f - (start ? a : r.Len - a) / wide), zb = PvWallH * (1f - (start ? b : r.Len - b) / wide);
                int n = p.Quads.Count;
                ArDark(p, r, a, b, 0f, 0f, Mathf.Max(0f, zb - soft), Mathf.Max(0f, za - soft), ArThrown, ArThrown, ArThrown, ArThrown, arNow.FootStands);
                ArDark(p, r, a, b, Mathf.Max(0f, za - soft), Mathf.Max(0f, zb - soft), zb, za, ArThrown, ArThrown, 0f, 0f);
                for (int i = n; at < n && i < p.Quads.Count; i++)
                {
                    var q = p.Quads[i];
                    p.Quads.RemoveAt(i);
                    p.Quads.Insert(at++, q);
                }
            }
        }

        /// Does another wall stand out from this one at its start (its end)?
        bool ArStandsOut(ArRun r, bool start)
        {
            var past = r.At(start ? -3f : r.Len + 3f, 0f, 3f);
            return ArInWall(past.x, past.y);
        }

        /// How far along a wall the light goes for each unit it falls, and from which end of it; 0: the wall is turned away from it.
        static float ArAcross(ArRun r, out bool start)
        {
            float along = PvShadowDir.X * r.Along.X + PvShadowDir.Y * r.Along.Y;
            start = along > 0f;
            return PvShadowDir.X * r.Out.X + PvShadowDir.Y * r.Out.Y < 0f ? Mathf.Abs(along) : 0f;
        }

        /// Darkness on a wall between a and b, each corner's height and strength (bottom left, bottom right, top right, top left); `foot`: over its foot too, that far out.
        static void ArDark(ArPiece p, ArRun r, float a, float b, float za, float zb, float zc, float zd, float ka, float kb, float kc, float kd, float foot = 0f)
        {
            if (b - a < 0.05f || zc - zb < 0.05f && zd - za < 0.05f)
                return;
            const float off = 0.2f;
            p.Quads.Add(new ArQuad { A = r.At(a, za, off + foot), B = r.At(b, zb, off + foot), C = r.At(b, zc, off), D = r.At(a, zd, off),
                La = new Color(0f, 0f, 0.01f, ka), Lb = new Color(0f, 0f, 0.01f, kb), Lc = new Color(0f, 0f, 0.01f, kc), Ld = new Color(0f, 0f, 0.01f, kd) });
        }

        /// The shadow beside something `by` out from the wall whose right side is at `s`.
        static void ArBeside(ArPiece p, ArRun r, float s, float by, float z0, float z1)
        {
            ArDark(p, r, s, s + by * ArThrownX + 0.7f, z0, z0, z1, z1, ArThrown, ArThrownFar, ArThrownFar, ArThrown);
        }

        /// The shadow a cut-out hung on a wall throws on it: its own shape in the dark, down to the right, what of it lies in s0..s1.
        bool ArCast(ArRun r, in ArQuad q, float s0, float s1, out ArQuad cast)
        {
            cast = default(ArQuad);
            var o = r.At(0f, 0f);
            Vector3 a = q.A - o, b = q.B - o, d = q.D - o;
            float sa = a.x * r.Along.X + a.y * r.Along.Y, sb = b.x * r.Along.X + b.y * r.Along.Y, low = Mathf.Max(ArLeastOut, a.x * r.Out.X + a.y * r.Out.Y), high = Mathf.Max(ArLeastOut, d.x * r.Out.X + d.y * r.Out.Y);
            return ArCastOf(r, sa, sb, a.z, d.z, low, high, q.U0, q.U1, q.V0, q.V1, q.UA, q.UB, s0, s1, ref cast);
        }

        bool ArCast(ArRun r, in ArWire w, float s0, float s1, out ArQuad cast)
        {
            cast = default(ArQuad);
            if (w.A.x != w.B.x || w.A.y != w.B.y || w.Pic == null || !arPics.TryGetValue(w.Pic, out var pic) || !pic.Cut)
                return false;
            var o = w.A - r.At(0f, 0f);
            float s = o.x * r.Along.X + o.y * r.Along.Y, by = Mathf.Max(ArLeastOut, o.x * r.Out.X + o.y * r.Out.Y);
            return ArCastOf(r, s - w.Half, s + w.Half, w.A.z, w.B.z, by, by, pic.U0, pic.U1, -pic.V0, -pic.V1, pic.U0, pic.U1, s0, s1, ref cast);
        }

        bool ArCastOf(ArRun r, float sa, float sb, float za, float zb, float low, float high, float u0, float u1, float v0, float v1, float ua, float ub, float s0, float s1, ref ArQuad cast)
        {
            if (!pvGpu || sb - sa < 0.1f || u1 == u0)
                return false;
            float wide = (sb - sa) / (u1 - u0), first = sa + (ua - u0) * wide, last = sa + (ub - u0) * wide, by = (low + high) * 0.5f * ArThrownX;
            float a = Mathf.Max(s0, Mathf.Min(first, last) + by), b = Mathf.Min(s1, Mathf.Max(first, last) + by);
            float z0 = za - low * ArThrownZ, z1 = zb - high * ArThrownZ, cut = z0 < 0f ? -z0 / Mathf.Max(0.1f, z1 - z0) : 0f;
            if (b - a < 0.1f || cut >= 1f)
                return false;
            const float off = 0.3f;
            z0 = Mathf.Max(0f, z0);
            cast = new ArQuad { A = r.At(a, z0, off), B = r.At(b, z0, off), C = r.At(b, z1, off), D = r.At(a, z1, off), Bare = true, UA = ua, UB = ub,
                U0 = u0 + (a - by - sa) / wide, U1 = u0 + (b - by - sa) / wide, V0 = Mathf.Lerp(v0, v1, cut), V1 = v1 };
            cast.La = cast.Lb = cast.Lc = cast.Ld = new Color(0f, 0f, 0.01f, ArThrown);
            return true;
        }

        /// The crates' shadows on the bare floor (from PvWallShadows).
        void ArCrateShadows()
        {
            foreach (var p in game.Props.Values)
            {
                if (!ArCrated(p))
                    continue;
                arNow.Crate(p, out _, out _, out float h);
                ArBoxShadow(p.Pos.X - Game.HalfW(p), p.Pos.Y - Game.HalfH(p), p.Pos.X + Game.HalfW(p), p.Pos.Y + Game.HalfH(p), h);
            }
        }

        /// The shadow a box `h` high throws on the floor.
        void ArBoxShadow(float x0, float y0, float x1, float y1, float h)
        {
            V2 cast = PvShadowDir * h;
            if (PvOffScreen(Mathf.Min(x0, x0 + cast.X), Mathf.Min(y0, y0 + cast.Y), 0f, Mathf.Max(x1, x1 + cast.X), Mathf.Max(y1, y1 + cast.Y), 0f))
                return;
            float x = cast.X > 0f ? x1 : x0, y = cast.Y > 0f ? y1 : y0;
            PvEdgeShadow(new V2(x, y0), new V2(x, y1), cast);
            PvEdgeShadow(new V2(x0, y), new V2(x1, y), cast);
        }

        /// The shadow a box on a wall's top throws on it, before the box itself.
        static void ArTopShadow(ArPiece top, float x, float y, float hx, float hy, float h)
        {
            V2 cast = PvShadowDir * h;
            float z = PvWallH + 0.2f, ex = cast.X > 0f ? x + hx : x - hx, ey = cast.Y > 0f ? y + hy : y - hy;
            Color dark = new Color(0f, 0f, 0.01f, ArThrown);
            var c = new Vector3(cast.X, cast.Y, 0f);
            Vector3 a = new Vector3(ex, y + hy, z), b = new Vector3(ex, y - hy, z), d = new Vector3(x - hx, ey, z), e = new Vector3(x + hx, ey, z);
            top.Quads.Add(new ArQuad { A = a, B = a + c, C = b + c, D = b, La = dark, Lb = dark, Lc = dark, Ld = dark });
            top.Quads.Add(new ArQuad { A = d, B = e, C = e + c, D = d + c, La = dark, Lb = dark, Lc = dark, Ld = dark });
        }
    }
}
