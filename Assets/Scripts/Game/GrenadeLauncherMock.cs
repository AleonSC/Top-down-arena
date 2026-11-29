using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only): three other ways the Grenade Launcher's shot could feel, drawn in place of OnGlShot's
    /// effects and camera while `glShotMock` is 0, 1 or 2 (-1: the current shot, an eased 8 px pan along the aim). None has a flash.
    ///   0 RECOIL  the camera snaps back toward you in one frame (no ease in) and eases forward again; a backblast of dust kicked up round
    ///             your feet and smoke venting sideways from the barrel's slots
    ///   1 LEAD    the view leans out toward where the grenade will land, slower and further, and drifts back; a pressure ring
    ///             rolls off the muzzle and a stream of smoke follows the shot out
    ///   2 THUMP   the view drops (down the screen) in one hard jolt with a short rumble, as if the weight hit the ground; a
    ///             heavy muzzle cloud and a ring of dust at your feet
    public partial class ArenaApp
    {
        internal static int glShotMock = -1;  // Tools/Preview only

        static readonly Rgba GmPuff = new Rgba(0.59f, 0.59f, 0.55f), GmDust = new Rgba(0.62f, 0.55f, 0.43f), GmRing = new Rgba(1f, 0.85f, 0.62f);

        /// The view jumps by `v` (world px) at once, then eases back (the Twin Rifle's screen push, TwinRifleFx.cs): a snap, not a pan.
        void GmSnap(V2 v)
        {
            if (fxShake == 0 || fxReduced)
                return;
            twinPush += v;
            twinPushIn += v;
        }

        /// OnGlShot with a mock look on (true: it drew the shot).
        bool GlShotMock(Player p, V2 dir, V2 at, bool smoke)
        {
            if (glShotMock < 0)
                return false;
            V2 side = dir.Orthogonal(), feet = p.Disp;
            bool mine = p.Id == game.MyId;
            float k = smoke ? 0.65f : 1f;
            if (glShotMock == 0)
            {
                for (int i = 0; i < 14; i++)  // the backblast: dust kicked up behind and round your feet
                {
                    V2 d = V2.FromAngle(p.Aim + MathX.Pi + Rnd(-1.3f, 1.3f));
                    float life = Rnd(0.5f, 0.9f);
                    AddPart(new Part { Kind = PDust, Pos = feet + d * Rnd(6f, 14f), Vel = d * Rnd(60f, 150f) * k, Life = life, Max = life, Size = Rnd(5f, 9f), Col = GmDust });
                }
                for (int j = -1; j <= 1; j += 2)  // smoke venting out of the barrel's slots, both sides
                    for (int i = 0; i < 4; i++)
                    {
                        float life = Rnd(0.4f, 0.7f);
                        AddPart(new Part { Kind = PDust, Pos = at - dir * Rnd(8f, 22f), Vel = side * (j * Rnd(50f, 110f)) + dir * Rnd(0f, 30f), Life = life, Max = life, Size = Rnd(3f, 5f), Col = GmPuff });
                    }
                if (mine)
                {
                    Shake(0.05f * k);
                    GmSnap(dir * (10f * k));  // at once: the picture jumps the way you fire, as if the camera were kicked back toward you
                }
            }
            else if (glShotMock == 1)
            {
                AddPart(new Part { Kind = PRing, Pos = at, Life = 0.3f, Max = 0.3f, Size = 30f, Col = GmRing.WithAlpha(0.8f) });
                for (int i = 0; i < 12; i++)  // a stream of smoke following the shot out
                {
                    float life = Rnd(0.5f, 0.9f), u = i / 11f;
                    AddPart(new Part { Kind = PDust, Pos = at + dir * (u * 26f), Vel = dir * Rnd(90f, 220f) * (1f - 0.5f * u) + side * Rnd(-18f, 18f), Life = life, Max = life, Size = Rnd(3f, 6f), Col = GmPuff });
                }
                if (mine && fxShake > 0 && !fxReduced)
                    twinPushIn -= dir * (16f * k);  // eased, the other way: the camera leans out toward the landing and drifts back
            }
            else
            {
                for (int i = 0; i < 12; i++)  // a heavy muzzle cloud
                {
                    float a = p.Aim + Rnd(-0.7f, 0.7f), life = Rnd(0.7f, 1.1f);
                    AddPart(new Part { Kind = PDust, Pos = at + dir * Rnd(0f, 8f), Vel = V2.FromAngle(a) * Rnd(30f, 110f) + dir * 30f, Life = life, Max = life, Size = Rnd(6f, 10f) * k, Col = GmPuff });
                }
                AddPart(new Part { Kind = PRing, Pos = feet, Life = 0.35f, Max = 0.35f, Size = 34f, Col = GmDust.WithAlpha(0.7f) });  // a ring of dust at your feet
                for (int i = 0; i < 10; i++)
                {
                    V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                    float life = Rnd(0.4f, 0.7f);
                    AddPart(new Part { Kind = PDust, Pos = feet + d * 12f, Vel = d * Rnd(50f, 100f), Life = life, Max = life, Size = Rnd(4f, 7f), Col = GmDust });
                }
                if (mine)
                {
                    Shake(0.1f * k);
                    GmSnap(new V2(0f, 8f * k));  // down the screen, whichever way you aim
                }
            }
            return true;
        }
    }
}
