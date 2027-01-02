using System;

namespace Arena
{
    /// The Fireball's two variants (Variants.cs, picked in its Variants window): the **Waterball** rolls on through every
    /// enemy like the Fireball but soaks them instead of burning (wet: slowed, and lightning arcs to them, Tsunami.cs);
    /// the **Earthball** is heavier and slower, stops on the first enemy, stuns it (shorter on heavies and bosses) and
    /// breaks into rubble that hurts everything round it (the Splash, 60%). All three charge, spam and lob the same way
    /// (BallCharge.cs, BallLob.cs, which also have their numbers). Host only; the look is Game/ElementBallLook.cs.
    public partial class Game
    {
        /// A Waterball or Earthball hit on `e` (OnBulletHit): by its charge.
        void ElementBallHit(Bullet b, Enemy e)
        {
            if (b.Kind == Defs.WaterballShot)
            {
                e.WetT = Math.Max(e.WetT, Lerp(WetTap, WetFull, b.Charge));
            }
            else if (b.Kind == Defs.EarthballShot)
            {
                Stun(e, EarthStunOf(b, e));
                e.Winding = false;  // a wind-up it was in starts over
                Embrittle(e, b.Owner);  // earth: it and the rubble round it crack (Brittle.cs)
                foreach (var o in FoesInCircle(e.Pos, b.Splash, by: b.Owner))
                    Embrittle(o, b.Owner);
                BroadcastFx(FxKind.Debris, e.Pos, Defs.BulletColor(Defs.EarthballShot), b.Splash, 0.45f, Sfx.StoneHit);
            }
        }
    }
}
