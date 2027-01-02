using System;

namespace Arena
{
    /// Launching (Docs/Height.md): one heavy move of a weapon throws what it hits up in the air.
    ///   who     the Warhammer's Hammer and Nail (each step its own height: Warhammer.cs), the Greatsword's Skyrip (and who is on its blade, GreatswordSkewer.cs), the Quarterstaff's Halo, Lantern Slam and Gathering Light, the Arc Knuckles'
    ///           Rising Uppercut, the Halberd's Low Reap, Wheel, Butt Stroke, Ground Rend and Whirl (HalberdMotion.cs), Wind Clash's Updraft, Point Blank, Twister and both switches (WindClashMotion.cs), the Spirit Fan's Lift and Great Fan (SpiritFan.cs, GreatFan.cs), the Sanguine Orb's Spike and Crimson Maw (SanguineOrb.cs, CrimsonMaw.cs), Leech Tendrils' slams and Swallow Whole (LeechTendrils.cs, SwallowWhole.cs), the Vein Tether's full burst and Lamprey (VeinTether.cs, Lamprey.cs), the Implosion's blast and Dead Weight (Implosion.cs, DeadWeight.cs), the Gore Mortar's Heart and Red Leap (GoreMortar.cs, RedLeap.cs), the Tank Soldier's Deployable Cover (DeployableCover.cs), the Healer Soldier's Mend Pulse and giant pill (MendPulse.cs, PillMortar.cs), and the Blood Brawler's Uppercut and Double Rise (`Swing.Launch`, BloodBrawler.cs), the Embolus Spears' Clot Rain and Great Embolus (EmbolusSpears.cs), a golden bee's sting (HoneybeeStaff.cs)
    ///   aloft   for LaunchAir s it's stunned, can't hurt by touch, and floors, fire and pits don't reach it; every player's hits on it do +25%
    ///           (AirMult), the blow that threw it not included. A shove still carries it: over a pit, it falls in as it lands
    ///   not     Heavies and bosses (`Heavy`) and what never moves (an egg, a well, a portal): they take the hit and stay down
    ///   rest    once down it can't go up again for LaunchRest s, except by a Blood Brawler's string or a marching Deployable Cover, which throw the same enemy twice
    /// `Enemy.AirT` and `AirMax` are in the snapshot and run down in every game (TickAir), so each screen draws the same rise (`AirHeight`).
    public partial class Game
    {
        public const float LaunchAir = 0.7f, LaunchRest = 1.5f, LaunchMult = 1.25f;
        public const float LaunchHigh = 38f;  // px off the floor at the top of a 0.6 s throw (a longer one goes higher)

        int launchSoundTick = -1;

        /// In the air, thrown up by a player's heavy move.
        public static bool Airborne(Enemy e) => e.AirT > 0f;

        /// Too heavy, or fixed to the floor: a launch only stuns it as the move does anyway.
        static bool StaysDown(Enemy e) => Heavy(e) || e.Def.Speed <= 0f;

        /// Host: throw `e` up for `t` s, stunned. `again`: even one that's up, or only just down (the Blood Brawler's string).
        /// A player's stand-in never leaves the floor: only the Blood Brawler stuns it as long (Pvp.cs).
        void Launch(Enemy e, float t, bool again = false)
        {
            if (e.Stand != null)
            {
                if (again)
                    Stun(e, t);
                return;
            }
            if (StaysDown(e) || e.Hp <= 0f || e.SpawnT > 0f || !again && (Airborne(e) || e.AirRestT > 0f))
                return;
            if (t > e.AirT)
                SetAir(e, t, t);
            e.AirRestT = 0f;
            Stun(e, e.AirT);
            if (launchSoundTick != tick)  // (one sound however many go up together)
            {
                launchSoundTick = tick;
                BroadcastSound(Sfx.EnemyLaunch);
            }
        }

        /// Up for `left` of `total` s from now; one that's already up rises on from the height it's at.
        static void SetAir(Enemy e, float left, float total)
        {
            e.AirFrom = AirHeight(e);
            e.AirT = left;
            e.AirMax = total;
        }

        /// A guest's: the snapshot's word on it. Its own clock already runs, so a moment's difference is left alone (the rise stays smooth).
        static void ReadAir(Enemy e, float left, float total)
        {
            const float Near = 0.1f;
            if (left <= 0f)
            {
                if (e.AirT > Near)
                    e.AirT = 0f;
            }
            else if (Math.Abs(left - e.AirT) > Near)
                SetAir(e, left, total);
        }

        static int Air60(float t) => Math.Min(255, (int)Math.Ceiling(t * 60f));

        /// Every game, each tick (at the world's own speed): its time in the air, then, on the host, its rest.
        static void TickAir(Enemy e, float dt)
        {
            if (e.AirT > 0f)
            {
                if ((e.AirT = Math.Max(0f, e.AirT - dt)) <= 0f)
                    e.AirRestT = LaunchRest;
            }
            else if (e.AirRestT > 0f)
                e.AirRestT = Math.Max(0f, e.AirRestT - dt);
        }

        /// How high (px) it is off the floor.
        public static float AirHeight(Enemy e) => AirHeightAt(e, e.AirT);

        /// How high it is with `left` s in the air to go.
        public static float AirHeightAt(Enemy e, float left)
        {
            if (left <= 0f || e.AirMax <= 0f)
                return e.LiftZ;  // (over a Thug's head: ThugToss.cs; else 0)
            float u = 1f - Math.Min(1f, left / e.AirMax);
            return LaunchHigh * Math.Min(1.6f, e.AirMax / 0.6f) * (float)Math.Sin(Math.PI * u) + e.AirFrom * (1f - u);
        }

        /// Every player's hits on an enemy in the air (HurtEnemy).
        static float AirMult(Enemy e, int attacker) => attacker > 0 && Airborne(e) ? LaunchMult : 1f;
    }
}
