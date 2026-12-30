using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Soldier DPS's Twin Pistols (Core/TwinPistols.cs). Drawing only:
    ///   - which gun fired and when (OnTwinPistolShot, tpSeen): both views kick by it; in the 3D view the rest is Views/Models/PistolMoves.cs and TwinPistols3D.cs;
    ///   - from above (retired): a pistol in each hand held out in front, a flash and a casing a round, a short gold tracer (TpHandPose, DrawHeldTwinPistols, DrawTpShot);
    ///   - over your head: an arc filling while Downpour comes back (DrawPourReady).
    public partial class ArenaApp
    {
        class TpSeen { public float L = -99f, R = -99f; }
        readonly Dictionary<int, TpSeen> tpSeen = new Dictionary<int, TpSeen>();

        static readonly Rgba TpGold = new Rgba(1f, 0.86f, 0.5f);
        const float TpGunLen = 17f;  // grip to muzzle in the model's units

        TpSeen TpOf(int id)
        {
            TpSeen s;
            if (!tpSeen.TryGetValue(id, out s))
                tpSeen[id] = s = new TpSeen();
            return s;
        }

        /// A Twin Pistols round has just appeared at a muzzle (Juice's new-shots pass): which gun it left, its flash and casing.
        void OnTwinPistolShot(Player owner, Bullet b)
        {
            V2.Axes(owner.Aim, out _, out V2 left);
            bool air = Game.TpFromAir(b), right = air ? owner.TpSide == 1 : (b.Pos - owner.Pos).Dot(left) < 0f;
            var s = TpOf(owner.Id);
            if (!air)
            {
                if (right) s.R = juiceClock; else s.L = juiceClock;
            }
            if (In3D)
            {
                PmFired(owner, b, right ? 1 : 0, air);  // PistolMoves.cs
                return;
            }
            V2 dir = b.Vel.Normalized(), at = ShotMuzzle(b);
            AddPart(new Part { Kind = PMuzzle, Pos = at, Vel = V2.Zero, Rot = b.Vel.Angle, Life = 0.07f, Max = 0.07f, Size = 14f, Col = new Rgba(1f, 0.9f, 0.6f) });
            V2 outward = right ? -left : left;  // casings fly out of each gun's outer side
            AddPart(new Part { Kind = PCasing, Pos = at - dir * 14f, Vel = outward * Rnd(55f, 90f) - dir * Rnd(0f, 25f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-22f, 22f), Life = 0.5f, Max = 0.5f, Size = 2.4f, Col = BrassCol });
        }

        /// How far gun `gun` (1 right, 0 left) is kicked back, 0..1.
        float TpGunKick(Player p, int gun)
        {
            TpSeen s;
            if (!tpSeen.TryGetValue(p.Id, out s))
                return 0f;
            float age = juiceClock - (gun == 1 ? s.R : s.L);
            return age > 0.4f ? 0f : Mathf.Exp(-GunKickRate * age);
        }

        /// The flat model's hands: a pistol in each, held out so their muzzles are where the rounds start; each kicks back on its own shot.
        void TpHandPose(Player p, float wk, ref float rhx, ref float rhy, ref float lhx, ref float lhy)
        {
            float tx = (p.Def.BodyR + Game.TpMuzzleOut) / mU - TpGunLen * wk, ty = Game.TpGunGap / mU;
            rhx = tx - 4f * TpGunKick(p, 1); rhy = ty;
            lhx = tx - 4f * TpGunKick(p, 0); lhy = -ty;
        }

        /// One pistol in the hand's frame (mHeldTube: 1 the right hand, 0 the left; the left is drawn mirrored).
        void DrawHeldTwinPistols(Player p, float t, int hold)
        {
            float k = Juicy ? TpGunKick(p, mHeldTube) : 0f;
            if (k > 0f)
                MFrame(mOx, mOy, mAng + 0.18f * k * (mMir ? -1f : 1f), mWs, mMir);  // the muzzle flips outward a little
            MRect(-4f, -2f, 6f, 7f, MDark);                          // grip
            MRect(-3f, -2.8f, 18f, 5.2f, Hx(0x4a5664));              // slide
            MLine(1f, -2.8f, 15f, -2.8f, 1f, MSteel);                // its top edge
            MRect(15f, -1.4f, 2.2f, 2.8f, Hx(0x1b2026));             // the muzzle
            MRect(6f, 2.4f, 6f, 2.4f, Hx(0x2a3038));                 // the rail under the barrel
        }

        /// Over your head: a faint arc filling while Downpour comes back.
        void DrawPourReady(Player p)
        {
            if (p.TpCd <= 0f || p.TpPour > 0f || game.PourNow >= 0f)  // (not over the empty floor you leapt from)
                return;
            float span = 1.1f;
            IndRing(p.Disp, p.Def.BodyR + 13f, 2.5f, new Rgba(1f, 1f, 1f, 0.15f), 2.5f, TpGold.WithAlpha(0.5f), 1f - Mathf.Clamp01(p.TpCd / Game.PourCd), 16, -MathX.Pi / 2f - span / 2f, span);
        }

        /// A Twin Pistols round from above: a short gold tracer with a white head.
        void DrawTpShot(Bullet b)
        {
            TaperTrail(b, 6, 2.2f, TpGold, 0.85f);
            Circle(b.Pos, 2.2f, Rgba.White, 8);
        }
    }
}
