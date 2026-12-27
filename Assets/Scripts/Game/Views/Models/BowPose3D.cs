using UnityEngine;

namespace Arena
{
    /// How the Mender's Bow is held in the 3D view: flat, a little canted, low while it rests; drawing brings it up side on, the bow arm straight
    /// out and the string to the jaw. Used by Soldier3D.cs (hands), HeroBlender.cs (body), GunsBlender.cs and S3Bow (the bow).
    public partial class ArenaApp
    {
        const float BowCant = 72f * Mathf.Deg2Rad;  // how far the bow is tipped over from upright, its upper limb to the left
        const float BowSize3D = 1.3f;  // the bow against its model
        const float BowRiseTime = 0.14f, BowLowerTime = 0.35f;
        const float BowStandTime = 1.2f;  // s its feet stay set after a shot (no shuffling between two)
        const float BowCrouch = 1.9f;     // how far its hips sink into a draw (its model's units)
        static readonly Vector3 BowUp = new Vector3(0f, -Mathf.Sin(BowCant), Mathf.Cos(BowCant));  // along the bow, from the grip to its upper limb's tip
        static readonly Vector3 BowElbow = new Vector3(-0.9f, 0.85f, 0.05f);  // the string arm's elbow: out and back, level with the arrow

        /// Your own draw as it is now, anyone else's as it was last sent.
        float BowDraw3D(Player p) => game == null ? 0f : p.Id == game.MyId ? Mathf.Clamp01(game.LiveDraw(p)) : p.DrawT > 0f ? Mathf.Clamp01(game.BowCharge(p, p.DrawT)) : 0f;

        /// How far the bow is up from its rest, 0 to 1, eased; moved on once a frame.
        float BowRaise(Player p, float draw)
        {
            var b = WpBodyOf(p.Id);
            float dt = Mathf.Clamp(juiceClock - b.BowAt, 0f, 0.1f);
            b.BowAt = juiceClock;
            bool up = draw > 0f || p.DrawT > 0f;  // (from the click on: a draw counts only after a moment)
            b.BowUp = Mathf.MoveTowards(b.BowUp, up ? 1f : 0f, dt / (up ? BowRiseTime : BowLowerTime));
            return b.BowUp * b.BowUp * (3f - 2f * b.BowUp);
        }

        /// Where the bow's feet stand: a step apart at rest; drawing, and a while after, along the line of the shot, the front foot half
        /// turned to it and the back one across it. False: nobody's bow.
        bool BowStance(Player p, WalkMotion w)
        {
            if (p.Kit != Kit.Soldier || p.Weapon == null || p.Weapon.Id != WeaponId.MendersBow)
                return false;
            var b = WpBodyOf(p.Id);
            if (p.DrawT > 0f || BowDraw3D(p) > 0f)
                b.BowDrawn = juiceClock;
            float since = juiceClock - b.BowDrawn;
            bool set = since >= 0f && since < BowStandTime;
            w.Stand[0] = set ? new V2(8.5f, -4.5f) : new V2(3.5f, -5.4f); w.Stand[1] = set ? new V2(-8.5f, 5.5f) : new V2(-4f, 6f);
            w.Turn[0] = set ? 0.55f : 0.1f; w.Turn[1] = set ? 1.2f : 0.5f;
            return true;
        }

        /// How far the body is turned side on to the shot.
        static float BowTwist(float up) => Mathf.Lerp(0.3f, 0.95f, up);

        /// The hands, in the solid Soldier's units: the bow's grip in the left, the string in the right.
        void BowHands(float up, float draw, out Vector3 rh, out Vector3 lh)
        {
            lh = Vector3.Lerp(new Vector3(15f, 0f, 16.5f), new Vector3(24f, 3f, 25.2f), up);
            rh = lh + Vector3.Lerp(new Vector3(-5f * BowSize3D, 0f, 0f), new Vector3(-19f, 1.5f, 0.8f), draw);
        }
    }
}
