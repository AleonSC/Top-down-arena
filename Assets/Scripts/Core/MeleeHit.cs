using System;

namespace Arena
{
    /// One melee hit, one feel: every close-in hit dazes (Daze.cs) and shoves the enemy MeleeKnock px away from you
    /// (Knock.cs), whatever the weapon. A move with its own push (a finisher, an Alt, the Lance's drives) sets
    /// `Swing.Knock`, or passes `knock`, and that replaces the standard shove (`Swing.NoKnock`: none); the daze is always the same.
    /// To change how every melee hit feels, change it here.
    public partial class Game
    {
        public const float MeleeKnock = 18f;  // the standard melee shove, px (slides over KnockTime)

        /// The push a swing uses: its own if it has one, else the standard shove.
        static float MeleeKnockOf(Swing s) => s.NoKnock ? 0f : s.Knock != 0f ? s.Knock : MeleeKnock;

        /// The melee weapons whose hits get their weight from MeleeWeightCue (the others have a hit cue or a feel of their own; the
        /// Bulwark Barrier is a shield and has none).
        public static bool PlainMeleeFeel(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.BoStaff: case WeaponId.Censer: case WeaponId.HeartFlail: case WeaponId.IronFist:
                case WeaponId.Kusarigama: case WeaponId.Lightbringer: case WeaponId.Nodachi: case WeaponId.Quarterstaff:
                    return true;
            }
            return false;
        }

        /// Host: a move of one of those weapons hit `hits` enemies for `dmg` each. Sent as an effect that draws nothing: the
        /// attacker's own game holds the picture and shakes, more the harder the move hits (Game/Juice.cs, MeleeWeightFeel).
        /// The weight is the move's own (damage upgrades don't change it), 0-100; `spin`: a whirl's hit, sent as -1.
        void MeleeWeightCue(Player p, int hits, float dmg, bool spin = false)
        {
            if (hits <= 0 || p.Weapon == null || !PlainMeleeFeel(p.Weapon.Id))
                return;
            float weight = spin ? -1f : (float)Math.Round(100f * MathX.Clamp01((dmg / Math.Max(0.01f, p.Stats.DmgMult) - 8f) / 32f));
            BroadcastFx(FxKind.MeleeHit, p.Pos, new V2(p.Id, weight), Defs.BulletColor(Defs.KnightSlash), hits, 0.2f, Sfx.None);
        }

        /// A melee hit landed on `e`, pushing along `away` (from the attacker; `fallback` if they overlap): daze and shove.
        /// `knock` 0 = the standard shove. Heavies take the daze but aren't moved.
        void MeleeImpact(Enemy e, V2 away, V2 fallback, float knock = 0f)
        {
            Daze(e);
            if (!Heavy(e))
                KnockEnemy(e, (away.IsZero ? fallback : away) * (knock != 0f ? knock : MeleeKnock));
        }
    }
}
