using System;

namespace Arena
{
    /// Deployable Medkit (Healer Soldier): thrown at your cursor like a grenade. Where it lands it bursts into healing
    /// orbs that lie on the ground for 6 s; anyone who walks over one is healed (TickOrbs, Combat.cs), and a downed
    /// ally an orb reaches is picked up at 20% health.
    public partial class Game
    {
        const int MedkitOrbs = 6, MedkitOrbsMastered = 9;
        const float MedkitOrbHeal = 15f, MedkitOrbHealMastered = 20f;

        void ThrowMedkit(Player p, V2 target, bool mastered, float power)
        {
            V2 to = target - p.Pos;
            if (to.Length > MedkitReach)
                to = to.Normalized() * MedkitReach;
            shotSfx = Sfx.MedkitToss;
            var b = SpawnBullet(Defs.MedkitShot, p.Pos, to / MedkitFlight, 0f, MedkitFlight, 0f, p.Id);
            shotSfx = null;
            b.Burst = (mastered ? MedkitOrbsMastered : MedkitOrbs) + p.Stats.MedkitExtraOrbs;  // host-only: marks it to land (MoveBullets) and says how many orbs (Field Surgeon: more)
            b.Dmg = ((mastered ? MedkitOrbHealMastered : MedkitOrbHeal) + p.Stats.MedkitHealBonus) * power;  // reused as the heal each orb carries
        }

        /// The medkit landed: the orbs scatter in a ring around it.
        void LandMedkit(Bullet b)
        {
            float offset = RandAngle();
            for (int i = 0; i < b.Burst; i++)
            {
                V2 at = b.Pos + V2.FromAngle(offset + MathX.Tau * i / b.Burst) * Rand(34f, 68f);
                var o = new Orb { Id = nextOrbId++, Med = true, MedHeal = b.Dmg, Pos = ClampToArena(at, 12f), Life = MedkitLife };
                o.Disp = b.Pos;  // they pop out of the case
                Orbs[o.Id] = o;
            }
            BroadcastFx(FxKind.Ring, b.Pos, new Rgba(0.4f, 1f, 0.55f), 70f, 0.45f, Sfx.MedkitBurst);
        }
    }
}
