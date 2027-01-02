using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How a long weapon is held between swings in the 3D view. Its look lays it flat, out from the player's middle, as seen from above; on a
    /// standing figure that runs the pole through the chest. At rest it goes beside the body instead, in hands that reach it: a look that
    /// draws its rest pose sets `wpRest` to the stance (WpDone turns the pose to it), what the model's own hands hold is turned by WpHeld.
    /// The swings stay the look's own; MeleeFlow.cs carries the weapon from one to the other.
    public partial class ArenaApp
    {
        struct WpStanceAt
        {
            public Vector3 R, L;     // the hands (model units: x ahead, y to the right, z off the floor); the weapon lies along the line between them
            public float Slide;      // how far it's pushed out through them
            public bool One;         // the left hand is free: L only says which way it points
        }

        static WpStanceAt St(float rx, float ry, float rz, float lx, float ly, float lz, float slide = 0f, bool one = false) =>
            new WpStanceAt { R = new Vector3(rx, ry, rz), L = new Vector3(lx, ly, lz), Slide = slide, One = one };

        static readonly WpStanceAt[] StaffAtSide = { St(12f, 13f, 22f, 19f, 12f, 29f, 0f, true) };  // in the right hand, tilted up

        static readonly Dictionary<WeaponId, WpStanceAt[]> WpStances = new Dictionary<WeaponId, WpStanceAt[]>
        {
            [WeaponId.BoStaff] = new[] { St(4f, 13f, 20f, 16f, -6f, 27f) },               // across the body
            [WeaponId.Quarterstaff] = new[] { St(4f, 14f, 22f, 16f, -6f, 28f, 14f) },     // the same, its lantern up
            [WeaponId.FrostLance] = new[] { St(0f, 14f, 19f, 18f, -1f, 25f) },
            [WeaponId.Greatsword] = new[] { St(14f, 5f, 27f, 10f, 2f, 21f, 16f) },        // raised, ahead
            [WeaponId.Nodachi] = new[] { St(3f, 14f, 22f, 12f, 3f, 23f),                  // Storm: trailing from the right hip
                                         St(14f, 4f, 26f, 8f, 5f, 21f) },                 // Guard: its point at their eyes
            [WeaponId.Warhammer] = new[] { St(5f, 13f, 17f, 18f, -6f, 24f) },             // across the body, its head up
            [WeaponId.StormHammer] = new[] { St(5f, 13f, 16f, 17f, -4f, 23f, 12f) },
            [WeaponId.GolemStaff] = StaffAtSide, [WeaponId.WyvernStaff] = StaffAtSide, [WeaponId.SpriteStaff] = StaffAtSide, [WeaponId.HoneybeeStaff] = StaffAtSide,
            [WeaponId.SpiritChalk] = StaffAtSide, [WeaponId.HiveCenser] = StaffAtSide, [WeaponId.Nimbus] = StaffAtSide,
        };

        /// A grip thicker than a fist closes round (about 2 of its units): how much wider the right hand and the left are on it, or the knuckles sink into the
        /// weapon and show through. Tools/Preview/grips.sh measures it for every weapon: a new one with a thick grip goes here.
        static readonly Dictionary<WeaponId, V2> WpWide = new Dictionary<WeaponId, V2>
        {
            [WeaponId.Greatsword] = new V2(0.8f, 0.8f), [WeaponId.Quarterstaff] = new V2(0.8f, 0.7f), [WeaponId.BoneGuard] = new V2(0.9f, 0.7f),
            [WeaponId.StormHammer] = new V2(0.6f, 0.6f), [WeaponId.Nunchaku] = new V2(1.3f, 1.3f), [WeaponId.Kusarigama] = new V2(1.2f, 0f),
            [WeaponId.EmbolusSpears] = new V2(0.8f, 0.8f), [WeaponId.SpiritChalk] = new V2(1f, 0f), [WeaponId.TreantRod] = new V2(0.6f, 1.3f),
            [WeaponId.Censer] = new V2(0f, 0.8f),
            [WeaponId.ImpCaller] = new V2(0.3f, 0f),
        };

        /// Before a player's arms are drawn: how wide its fists close.
        void WpFists(Player p)
        {
            V2 wide = V2.Zero;
            if (p != null && p.Weapon != null && !ExkOn(p))
                WpWide.TryGetValue(p.Weapon.Id, out wide);
            heroWideR = wide.X; heroWideL = wide.Y;
        }

        int wpRest = -1;   // the pose being given is its weapon's rest: which of its stances (-1: it isn't)
        bool wpRested;     // the pose waiting was one (MeleeFlow.cs)

        /// The stance of what a player's own model holds (WpHeld), while it's in its hands; `share`: how far it's in it (a throw leaves it).
        bool WpStanceOf(Player p, out WpStanceAt st, out float share)
        {
            share = 1f;
            if (CmStance(p, out st))
                return true;  // (an Elementalist casts with it: SpellMoves.cs)
            if (!WpReady || p == null || p.Weapon == null || !WpStances.TryGetValue(p.Weapon.Id, out var all) || LookDrawsArms(p))
                return false;
            st = all[0];
            return share > 0f;
        }

        /// WpDone, at rest: the pose just given, turned to its weapon's stance.
        void WpStance()
        {
            int which = wpRest;
            wpRest = -1;
            if (wpP == null || wpP.Weapon == null || !WpStances.TryGetValue(wpP.Weapon.Id, out var all) || which >= all.Length)
                return;
            int r = -1, l = -1;
            for (int i = 0; i < wpItems.Count; i++)
                if (wpItems[i].Arm > 0) r = i;
                else if (wpItems[i].Arm < 0) l = i;
            if (r < 0)
                return;
            wpRested = true;
            Vector3 hold = wpItems[r].At, x = wpItems[r].X;
            WpTurn(all[which], hold, x, wpP.Aim, wpP.Def.BodyR / 18f * MsHeroU, l >= 0 && Vector3.Dot(hold - wpItems[l].At, x) > 0f);
        }

        /// The parts waiting, held at `at` along `x` (world, px from the player): carried to the stance's right hand and line. `lead`: its right
        /// hand is the one nearer the head; `share`: how far of the way.
        void WpTurn(WpStanceAt st, Vector3 at, Vector3 x, float aim, float px, bool lead = false, float share = 1f, int from = 0)
        {
            Vector3 to = WpStancePx(st.R, aim, px), left = WpStancePx(st.L, aim, px), up = Vector3.forward;
            Vector3 x0 = x.normalized, x1 = (left - to).normalized * (lead ? -1f : 1f);
            Vector3 y0 = Vector3.Cross(up, x0).normalized, z0 = Vector3.Cross(x0, y0), y1 = Vector3.Cross(up, x1).normalized, z1 = Vector3.Cross(x1, y1);
            Vector3 hold = to + x1 * (st.Slide * px);
            for (int i = from; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                Vector3 wasAt = w.At, wasX = w.X;
                if (w.Arm != 0)
                {
                    w.At = w.Arm > 0 ? to : left;
                    w.X = x1;
                }
                else
                {
                    Vector3 d = w.At - at;
                    w.At = hold + x1 * Vector3.Dot(d, x0) + y1 * Vector3.Dot(d, y0) + z1 * Vector3.Dot(d, z0);
                    w.X = x1 * Vector3.Dot(w.X, x0) + y1 * Vector3.Dot(w.X, y0) + z1 * Vector3.Dot(w.X, z0);
                }
                if (share < 1f)
                {
                    w.At = Vector3.Lerp(wasAt, w.At, share);
                    w.X = Vector3.Lerp(wasX, w.X, share).normalized;
                }
                wpItems[i] = w;
            }
        }

        /// A place in the player's own frame (model units off the floor) as the waiting parts have it: px from the player, over the hands' height.
        static Vector3 WpStancePx(Vector3 v, float aim, float px)
        {
            V2 f = V2.FromAngle(aim);
            return new Vector3(f.X * v.x - f.Y * v.y, f.Y * v.x + f.X * v.y, v.z - MsHeldZ) * px;
        }
    }
}
