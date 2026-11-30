using System;

namespace Arena
{
    /// The Flamethrower's two variants (Variants.cs, picked in its Variants window). All three are held streams with a tap's
    /// wave and an Alt ball (FlameStream.cs); this file is what each wave's bullet does when it lands:
    ///   Water Gun's wave (Defs.WaterJet): stops on the first enemy and splashes: that enemy and every enemy within
    ///     WaterSplashR of it are soaked WET for WaterGunWet s (Tsunami.cs: slowed, lightning arcs to it, and it reacts with
    ///     fire, wind and ice: Steam.cs, Wind.cs).
    ///   Gale Gun's wave (Defs.GaleShot): passes through and slices: a bleed of GaleBleed of the hit a second (KitWeapons.cs
    ///     ApplyBleed, the shared bleed), a plain slow (GaleSlow for GaleSlowFor s: Slowed, never Chilled), a shove
    ///     (GaleWaveShove px, not heavies) and wind, so it chills wet enemies and fans burning ones (Wind.cs).
    /// Looks: Game/ElementGunLook.cs, Game/FlameStreamLook.cs.
    public partial class Game
    {
        public const float WaterSplashR = 55f, WaterGunWet = 3f;
        public const float GaleBleed = 0.6f, GaleSlow = 0.3f, GaleSlowFor = 0.6f, GaleWaveShove = 40f;

        /// A Water Gun wave or a Gale Gun wave landing on e (OnBulletHit, before the damage).
        void ElementGunHit(Bullet b, Enemy e)
        {
            if (b.Kind == Defs.WaterJet)
            {
                foreach (var o in AllFoes(by: b.Owner))
                    if (o == e || o.Pos.CloserThan(e.Pos, WaterSplashR + o.Radius))
                        o.WetT = Math.Max(o.WetT, WaterGunWet);
                BroadcastFx(FxKind.WwSplash, e.Pos, e.Pos, WwColor, WaterSplashR, WwSplashT, Sfx.None);
                return;
            }
            if (b.Kind != Defs.GaleShot)
                return;
            ApplyBleed(e, b.Dmg * GaleBleed, b.Owner);
            Slow(e, GaleSlowFor, 1f - GaleSlow);
            V2 dir = b.Vel.IsZero ? b.Vel : b.Vel.Normalized();
            WindHit(e, dir);  // Wind.cs
            if (!Heavy(e) && !IceFrozen(e))
                KnockEnemy(e, dir * GaleWaveShove);
        }
    }
}
