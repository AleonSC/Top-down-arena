using System;

namespace Arena
{
    /// How big a melee weapon is, and so how hard its normal hits shove and tip what they hit (Game.MeleeSizeOf).
    public enum MeleeSize : byte { Small, Medium, Big }

    /// One melee hit, one feel: every close-in hit dazes (Daze.cs) and shoves the enemy away from you (Knock.cs), a big weapon
    /// farther than a small one (MeleeKnockBy); a hit with no weapon behind it, MeleeKnock px. A move with its own push (a finisher, an Alt, the Lance's drives) sets
    /// `Swing.Knock`, or passes `knock`, and that replaces the standard shove (`Swing.NoKnock`: none); the daze is always the same.
    /// To change how every melee hit feels, change it here.
    public partial class Game
    {
        public const float MeleeKnock = 18f;  // the standard melee shove, px (slides over KnockTime): a medium weapon's
        public const float MeleeKnockSmall = 10f, MeleeKnockBig = 26f;

        public static MeleeSize MeleeSizeOf(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Greatsword: case WeaponId.Halberd: case WeaponId.HeartFlail: case WeaponId.IronFist:
                case WeaponId.Lance: case WeaponId.Nodachi: case WeaponId.Warhammer:
                    return MeleeSize.Big;
                case WeaponId.ArcKnuckles: case WeaponId.BearTotem: case WeaponId.Kusarigama: case WeaponId.Nunchaku:
                case WeaponId.Rapier: case WeaponId.TwinBlades: case WeaponId.TwinTessen:
                    return MeleeSize.Small;
            }
            return MeleeSize.Medium;
        }

        /// How far a normal hit of this weapon shoves, px.
        public static float MeleeKnockBy(WeaponId w)
        {
            var size = MeleeSizeOf(w);
            return size == MeleeSize.Big ? MeleeKnockBig : size == MeleeSize.Small ? MeleeKnockSmall : MeleeKnock;
        }

        /// The push a swing uses: its own if it has one, else its weapon's (an ability's: the standard shove).
        static float MeleeKnockOf(Swing s, Player p) =>
            s.NoKnock ? 0f : s.Knock != 0f ? s.Knock : s.FromWeapon && p.Weapon != null ? MeleeKnockBy(p.Weapon.Id) : MeleeKnock;

        /// The melee weapons whose hits get their weight from MeleeWeightCue (the others have a hit cue or a feel of their own).
        public static bool PlainMeleeFeel(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.BoStaff: case WeaponId.Censer: case WeaponId.HeartFlail: case WeaponId.IronFist:
                case WeaponId.Kusarigama: case WeaponId.Lightbringer: case WeaponId.Nodachi: case WeaponId.Quarterstaff:
                    return true;
            }
            return LightMeleeFeel(w);
        }

        /// Those of them that hit fast, or are a shield: the same cue, felt lighter (Game/Juice.cs, MeleeWeightFeel).
        public static bool LightMeleeFeel(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.BearTotem: case WeaponId.BloodBlast: case WeaponId.BloodLash: case WeaponId.BoneGuard: case WeaponId.BulwarkBarrier:
                case WeaponId.Nunchaku: case WeaponId.TwinTessen: case WeaponId.VectorBlade: case WeaponId.Vowguard:
                    return true;
            }
            return false;
        }

        /// What a weapon's hits sound like when neither its swing nor a cue of its own says so (Sfx.None: they do).
        public static Sfx MeleeBite(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Greatsword: case WeaponId.Halberd: return Sfx.NodHit;   // a heavy blade biting
                case WeaponId.Rapier: case WeaponId.TwinTessen: return Sfx.TwinHit;   // a light cut
                case WeaponId.Quarterstaff: return Sfx.BoneClubHit;                   // wood on bone
                case WeaponId.BearTotem: case WeaponId.BloodLash: return Sfx.BlastHit;  // a wet rake
            }
            return Sfx.None;
        }

        const float MeleeBiteGap = 0.09f;  // one bite for a sweep that lands in steps

        /// Host: a swing of the weapon in hand hit something: its bite, if it has none of its own.
        void MeleeBiteCue(Player p)
        {
            var bite = p.Weapon == null ? Sfx.None : MeleeBite(p.Weapon.Id);
            if (bite == Sfx.None || AnimT - p.MeleeBiteAt < MeleeBiteGap && AnimT >= p.MeleeBiteAt)
                return;
            p.MeleeBiteAt = AnimT;
            BroadcastSound(bite);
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
