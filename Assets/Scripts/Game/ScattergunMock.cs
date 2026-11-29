using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only): two heavier Scattergun shots, drawn in place of ScattergunShot's while `scatMock` is 0 or 1.
    ///   0 PUNCH     a bigger five-prong flash (one cone per pellet lane), a white blast ring, light on the floor, a streak down
    ///               every pellet's lane, more sparks and smoke, a 10 px recoil, a light shake and the picture kicked along the aim
    ///   1 BREACHER  all of PUNCH, harder: a shock ring rolling off the muzzle, a smoke ring, a 13 px recoil, a heavier shake,
    ///               a bigger kick and punch-in, and a two-frame hold
    public partial class ArenaApp
    {
        internal static int scatMock = -1;  // Tools/Preview only

        static readonly Rgba ScatCore = new Rgba(1f, 0.96f, 0.8f), ScatHot = new Rgba(1f, 0.78f, 0.4f), ScatOrange = new Rgba(1f, 0.55f, 0.2f);

        /// ScattergunShot with a mock look on (true: it drew the shot).
        bool ScattergunShotMock(Player owner, TankSeen s, GunShot g)
        {
            if (scatMock < 0)
                return false;
            bool heavy = scatMock == 1;
            V2 dir = g.Dir, side = g.Side, at = g.At;
            s.Ejected = false;
            float k = heavy ? 1.25f : 1f;
            // the flash: a long white-hot centre cone, two orange ones beside it and short flame tongues on the outer lanes
            AddPart(new Part { Kind = PMuzzle, Pos = at, Rot = owner.Aim, Life = 0.07f, Max = 0.07f, Size = 46f * (heavy ? 1.1f : 1f), Col = ScatCore });
            for (int j = -1; j <= 1; j += 2)
            {
                AddPart(new Part { Kind = PMuzzle, Pos = at, Rot = owner.Aim + j * 0.3f, Life = 0.06f, Max = 0.06f, Size = 32f * k, Col = ScatOrange });
                AddPart(new Part { Kind = PStreak, Pos = at, Rot = owner.Aim + j * 0.6f, A0 = 20f * k, Life = 0.05f, Max = 0.05f, Size = 4f, Col = ScatOrange });
            }
            AddPart(new Part { Kind = PPool, Pos = at + dir * 16f, Life = 0.08f, Max = 0.08f, Size = 44f * k, Col = ScatOrange });
            // a streak down each pellet's lane
            foreach (var b in game.Bullets.Values)
                if (b.Owner == owner.Id && b.Kind == Defs.TankShot && b.Life0 - b.Life < 0.05f)
                {
                    float len = Rnd(70f, 110f) * k;
                    AddPart(new Part { Kind = PStreak, Pos = at, Rot = b.Vel.Angle, A0 = len, Life = 0.05f, Max = 0.05f, Size = 2.6f, Col = ScatHot });
                }
            Sparks(at + dir * 8f, ScatHot, heavy ? 22 : 16, 380f, 0.16f, 1.8f);
            for (int i = 0; i < (heavy ? 12 : 9); i++)
            {
                float life = Rnd(0.5f, 0.9f);
                AddPart(new Part { Kind = PDust, Pos = at + dir * Rnd(0f, 14f), Vel = dir * Rnd(60f, 200f) + side * Rnd(-70f, 70f), Life = life, Max = life, Size = Rnd(6f, 11f) * k, Col = SmokeCol });
            }
            if (heavy)
            {
                Ring(at, 64f, 0.2f, ScatHot);                                                                            // the shock ring
                AddPart(new Part { Kind = PRing, Pos = at + dir * 10f, Life = 0.45f, Max = 0.45f, Size = 30f, Col = SmokeCol });  // the smoke ring
            }
            if (owner == game.Me)
            {
                Shake(heavy ? 0.34f : 0.24f);
                if (fxShake > 0 && !fxReduced)
                {
                    twinPushIn += dir * (heavy ? 11f : 7f);
                    twinPunchIn = Mathf.Min(0.05f, twinPunchIn + (heavy ? 0.035f : 0.018f));
                }
                if (heavy)
                    Hold(0.033f);
            }
            return true;
        }

        /// The mock's recoil (ScattergunPose's 6 px kick otherwise).
        static float ScatMockKick => scatMock == 1 ? 13f : scatMock == 0 ? 10f : 6f;
    }
}
