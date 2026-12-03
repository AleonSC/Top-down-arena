using System;

namespace Arena
{
    /// A faction role: the slot an enemy fills in its faction, after the Warden's eight (Rioter, Guard, Riot Shield, Gas
    /// Grenadier, Taser Guard, Security Guard, Thug, Shiv). The Cell Editor's faction spawns use it (`SetSpawn.Role`): a
    /// spot that becomes the current faction's enemy of that role as the room is built. Basic is the faction's first
    /// member (`Game.MysteryPackType`).
    public enum FactionRole : byte { Basic, Guard, Shield, Lobber, Charger, Gunner, Brute, Lunger }

    public static class FactionRoles
    {
        public const int Count = 8;

        /// The role's name in the editor and a save (`SetSpawn.SaveName`).
        public static string Name(FactionRole r) => r.ToString();

        /// What the role is, with the Warden's enemy for it ("shield bearer (Riot Shield)").
        public static string Blurb(FactionRole r)
        {
            switch (r)
            {
                case FactionRole.Basic: return "crowd (Rioter)";
                case FactionRole.Guard: return "escort (Guard)";
                case FactionRole.Shield: return "shield bearer (Riot Shield)";
                case FactionRole.Lobber: return "lobber (Gas Grenadier)";
                case FactionRole.Charger: return "charged shot (Taser Guard)";
                case FactionRole.Gunner: return "aimed shooter (Security Guard)";
                case FactionRole.Brute: return "heavy (Thug)";
                default: return "lunger (Shiv)";
            }
        }

        /// Each faction's enemy for each role, in FactionRole order, by its boss (the basic faction's has no boss: `BasicRow`).
        static readonly (EnemyType Boss, EnemyType[] Row)[] table =
        {
            (EnemyType.Warden, new[] { EnemyType.Rioter, EnemyType.Guard, EnemyType.RiotShield, EnemyType.GasGrenadier, EnemyType.TaserGuard, EnemyType.SecurityGuard, EnemyType.Thug, EnemyType.Shiv }),
            (EnemyType.HiveQueen, new[] { EnemyType.Worker, EnemyType.Soldier, EnemyType.CombShield, EnemyType.HoneyLobber, EnemyType.Stinger, EnemyType.Needler, EnemyType.Bumble, EnemyType.Hornet }),
            (EnemyType.ReaperOfDusk, new[] { EnemyType.Wisp, EnemyType.Acolyte, EnemyType.BoundWraith, EnemyType.Mourner, EnemyType.Shade, EnemyType.Lamplighter, EnemyType.Gravedigger, EnemyType.ScytheWraith }),
            (EnemyType.Singularity, new[] { EnemyType.Debris, EnemyType.VoidAcolyte, EnemyType.Lens, EnemyType.Graviton, EnemyType.Orbiter, EnemyType.Pulsar, EnemyType.Collapsar, EnemyType.WhiteDwarf }),
            (EnemyType.Colossus, new[] { EnemyType.Rubble, EnemyType.Quarryman, EnemyType.SlabBearer, EnemyType.RockHurler, EnemyType.CinderPriest, EnemyType.Geomancer, EnemyType.Stomper, EnemyType.Driller }),
            (EnemyType.StormHerald, new[] { EnemyType.DustDevil, EnemyType.SquallGunner, EnemyType.Grounder, EnemyType.Stormcaller, EnemyType.Lineman, EnemyType.Pylon, EnemyType.Thunderhead, EnemyType.BallLightning }),
            (EnemyType.Duelist, new[] { EnemyType.Fencer, EnemyType.BladeDancer, EnemyType.Parrier, EnemyType.Marshal, EnemyType.Gallant, EnemyType.Second, EnemyType.Harlequin, EnemyType.Mummer }),
            (EnemyType.Lich, new[] { EnemyType.Shambler, EnemyType.Mender, EnemyType.Crawler, EnemyType.Spitter, EnemyType.GraveCaller, EnemyType.Shrieker, EnemyType.Bloater, EnemyType.Runner }),
            (EnemyType.Devourer, new[] { EnemyType.Gnawling, EnemyType.Butcher, EnemyType.CarcassBearer, EnemyType.BileSpitter, EnemyType.MawPriest, EnemyType.HookThrower, EnemyType.Gulper, EnemyType.Gutworm }),
            (EnemyType.Eclipse, new[] { EnemyType.Ember, EnemyType.CoronaPriest, EnemyType.Moonward, EnemyType.DuskLobber, EnemyType.Sickle, EnemyType.Heliograph, EnemyType.Gnomon, EnemyType.Nova }),
        };

        /// The basic faction's (BasicFaction.cs).
        static readonly EnemyType[] BasicRow = { EnemyType.Swarmer, EnemyType.Grunt, EnemyType.Shielder, EnemyType.Mortar, EnemyType.Sniper, EnemyType.Spinner, EnemyType.Brute, EnemyType.Lunger };

        /// A faction's enemies by role (null: a faction with no row, whose every role is its first member).
        public static EnemyType[] RowOf(FactionDef f)
        {
            if (f == null)
                return null;
            if (f == BasicFaction.Def)
                return BasicRow;
            foreach (var t in table)
                if (t.Boss == f.Boss)
                    return t.Row;
            return null;
        }

        /// The faction's enemy for this role; Basic is always its first member.
        public static EnemyType Of(FactionDef f, FactionRole r)
        {
            var row = RowOf(f);
            if (r == FactionRole.Basic || row == null)
                return f.Members[0].Type;
            return row[(int)r];
        }
    }

    public partial class Game
    {
        /// The current faction's enemy for a role, as a room is built (a Cell Editor faction spawn; Basic = MysteryPackType).
        public EnemyType FactionRoleType(FactionRole r) => FactionRoles.Of(FactionFor(ApproachBossAt(Math.Max(1, Wave))), r);
    }
}
