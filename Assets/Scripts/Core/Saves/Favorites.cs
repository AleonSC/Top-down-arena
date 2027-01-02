using System;
using System.Collections.Generic;
using System.Linq;

namespace Arena
{
    /// One saved loadout (the lobby's Saved loadouts drawer, Game/FavoritesUi.cs): a name you typed, the role, class,
    /// weapon, ability, a Wildcard ability, the Ultimate row's pick and the perks equipped when it was saved.
    public class FavLoadout
    {
        public string Name = "";
        public Role Role;
        public Kit Kit;
        public byte Weapon, Ability, Wild, Ult;
        public readonly List<string> Perks = new List<string>();

        /// The same picks as this seat (the drawer marks it EQUIPPED). Perks aren't compared: they live on the profile.
        public bool Matches(LobbyEntry e) => e != null && e.Role == Role && e.Kit == Kit && e.Weapon == Weapon && e.Ability == Ability
            && e.Ult == Ult && (Role != Role.Wildcard || Defs.WildSecond(e.Wild) == Defs.WildSecond(Wild));
    }

    /// Saved favourite loadouts, kept on the profile ("fav" lines, Profile format 8).
    public static class Favorites
    {
        public const int Slots = 6;
        public const int NameMax = 20;

        /// Saves this seat's loadout (and the profile's equipped perks) under a name. False: every slot is full.
        public static bool Save(Profile p, string name, LobbyEntry e)
        {
            if (p == null || e == null || p.Favorites.Count >= Slots)
                return false;
            var f = new FavLoadout { Name = CleanName(name, e), Role = e.Role, Kit = e.Kit, Weapon = e.Weapon, Ability = e.Ability, Wild = e.Wild, Ult = e.Ult };
            f.Perks.AddRange(p.PerkNames);
            p.Favorites.Add(f);
            return true;
        }

        public static bool Delete(Profile p, int index)
        {
            if (p == null || index < 0 || index >= p.Favorites.Count)
                return false;
            p.Favorites.RemoveAt(index);
            if (p.DefaultFav == index) p.DefaultFav = -1;
            else if (p.DefaultFav > index) p.DefaultFav--;  // (the default moves up with the rest)
            return true;
        }

        /// Renames a saved loadout (the same cleaning as a new one: an empty name becomes the class and role). False: no such slot.
        public static bool Rename(Profile p, int index, string name)
        {
            if (p == null || index < 0 || index >= p.Favorites.Count)
                return false;
            var f = p.Favorites[index];
            f.Name = CleanName(name, new LobbyEntry { Role = f.Role, Kit = f.Kit });
            return true;
        }

        /// Makes a saved loadout the one every new lobby starts with (Host or Join), or clears it if it already is. False: no such slot.
        public static bool ToggleDefault(Profile p, int index)
        {
            if (p == null || index < 0 || index >= p.Favorites.Count)
                return false;
            p.DefaultFav = p.DefaultFav == index ? -1 : index;
            return true;
        }

        /// The saved loadout a new lobby starts with, or null.
        public static FavLoadout Default(Profile p) => p != null && p.DefaultFav >= 0 && p.DefaultFav < p.Favorites.Count ? p.Favorites[p.DefaultFav] : null;

        /// True while it uses a hidden class (KitDef.Hidden): kept, but not loaded until the class is back.
        public static bool UsesHidden(FavLoadout f) => f.Role != Role.Wildcard ? Classes.IsHidden(f.Kit)
            : Classes.IsHidden(Defs.Weapon(Role.Wildcard, f.Kit, f.Weapon).Kit)
                || Classes.IsHidden(Upgrades.Ability(Upgrades.FirstAbility(Role.Wildcard, f.Kit, f.Ability)).Kit)
                || Classes.IsHidden(Upgrades.Ability(Upgrades.FirstAbility(Role.Wildcard, f.Kit, Defs.WildSecond(f.Wild))).Kit)
                || Classes.IsHidden(Upgrades.UltKitOf(Role.Wildcard, f.Kit, f.Ult));

        /// The default name for a new favourite: "Knight Tank" (a Wildcard: "Wildcard").
        public static string DefaultName(LobbyEntry e) => e.Role == Role.Wildcard ? Defs.Get(e.Role).Name : Defs.KitName(e.Kit) + " " + Defs.Get(e.Role).Name;

        /// A name kept to one line of NameMax letters, with no '|' (the file's separator); empty: the default.
        public static string CleanName(string name, LobbyEntry e)
        {
            var s = new string((name ?? "").Where(ch => ch != '|' && !char.IsControl(ch)).ToArray()).Trim();
            if (s.Length > NameMax)
                s = s.Substring(0, NameMax).TrimEnd();
            return s.Length > 0 ? s : DefaultName(e);
        }

        /// Asks for the favourite's picks (the host applies them in order: role, class, then the rest), and equips its
        /// perks if they're still unlocked. Returns true when the perks changed (the caller saves and shares them).
        public static bool Load(Session s, Profile p, FavLoadout f)
        {
            s.RequestRole(f.Role);
            if (f.Role == Role.Wildcard)
                s.RequestWildcard(f.Weapon, f.Ability, Defs.WildSecond(f.Wild));
            else
            {
                s.RequestKit(f.Kit);
                s.RequestWeapon(f.Weapon);
                s.RequestAbility(f.Ability);
            }
            s.RequestUlt(f.Ult);
            return EquipPerks(p, f);
        }

        /// Equips the favourite's perks (those still unlocked). True when the perks changed.
        public static bool EquipPerks(Profile p, FavLoadout f)
        {
            if (p == null)
                return false;
            var before = string.Join(",", p.PerkNames);
            p.PerkNames.Clear();
            foreach (var n in f.Perks)
            {
                var d = Arena.Perks.Get(n);
                if (d != null)
                    Arena.Perks.Equip(p, d.Id);  // (skips one that's locked now, or past the slots)
            }
            return string.Join(",", p.PerkNames) != before;
        }

        /// "fav" line: role kit weapon ability wild ultimate perks weaponName abilityName|name (perks comma-separated, "-" for
        /// none; the names find the same weapon and ability if a class's list changes, RunSave.WeaponSlotOf; older lines lack them).
        public static string ToLine(FavLoadout f) =>
            (int)f.Role + " " + (int)f.Kit + " " + f.Weapon + " " + f.Ability + " " + f.Wild + " " + f.Ult + " " + (f.Perks.Count > 0 ? string.Join(",", f.Perks) : "-")
            + " " + RunSave.WeaponName(f.Role, f.Kit, f.Weapon) + " " + RunSave.AbilityName(f.Role, f.Kit, f.Ability) + "|" + f.Name;

        public static FavLoadout FromLine(string val)
        {
            int bar = val.IndexOf('|');
            if (bar < 0)
                throw new FormatException("no name");
            var q = val.Substring(0, bar).Trim().Split(' ');
            int role = RunSave.I(q[0]), kit = RunSave.I(q[1]);
            if (role < 0 || role >= Defs.Roles.Length || kit < 0 || kit >= Defs.KitCount)
                throw new FormatException("role or class out of range");
            var f = new FavLoadout
            {
                Role = (Role)role, Kit = (Kit)kit,
                Weapon = (byte)RunSave.I(q[2]), Ability = (byte)RunSave.I(q[3]), Wild = (byte)RunSave.I(q[4]), Ult = (byte)RunSave.I(q[5]),
            };
            if (q[6] != "-")
                foreach (var n in q[6].Split(','))
                    if (n.Length > 0) f.Perks.Add(n);
            if (q.Length > 8)
            {
                f.Weapon = (byte)RunSave.WeaponSlotOf(f.Role, f.Kit, q[7], f.Weapon);
                f.Ability = (byte)RunSave.AbilitySlotOf(f.Role, f.Kit, q[8], f.Ability);
            }
            f.Name = val.Substring(bar + 1).Trim();
            if (f.Name.Length == 0)
                f.Name = Defs.KitName(f.Kit);
            return f;
        }
    }
}
