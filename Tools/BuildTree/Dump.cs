// The game's roles, classes, weapons, abilities and upgrade cards, straight from its own tables, as JSON for build.py (tree.sh).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Arena;

static class Dump
{
    static string J(object v)
    {
        if (v == null) return "null";
        if (v is bool) return (bool)v ? "true" : "false";
        if (v is int || v is float) return Convert.ToString(v, CultureInfo.InvariantCulture);
        if (v is IEnumerable<string>) return "[" + string.Join(",", ((IEnumerable<string>)v).Select(x => J(x))) + "]";
        return "\"" + v.ToString().Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\"";
    }

    /// One JSON object from name, value, name, value...
    static string Obj(params object[] kv)
    {
        var l = new List<string>();
        for (int i = 0; i < kv.Length; i += 2)
            l.Add(J(kv[i]) + ":" + J(kv[i + 1]));
        return "{" + string.Join(",", l) + "}";
    }

    static string Arr(IEnumerable<string> rows) => "[\n" + string.Join(",\n", rows) + "]";

    /// Does the card swap the Dodge or the Parry for another move (MoveSwaps.cs)?
    static bool Swap(UpgradeDef u)
    {
        var s = new Stats();
        if (u.Apply != null)
            u.Apply(s);
        return s.Dodge != DodgeKind.Dodge || s.Parry != ParryKind.Shield;
    }

    static string Weapon(WeaponDef w) => Obj("id", w.Id, "name", w.Name, "desc", w.Desc, "kit", w.Kit, "role", w.Role, "choice", w.Choice, "calling", w.Calling,
        "variants", Enumerable.Range(0, Variants.Tiers).Select(t => Variants.VariantOf(w.Id, t)).Where(v => v.HasValue).Select(v => v.ToString()),
        // each shared weapon mod it can take: "card number|what it does for this weapon"
        "mods", Upgrades.All.Select((u, i) => new { u, i }).Where(x => Upgrades.IsWeaponMod(x.u) && !x.u.Unoffered && x.u.Weapons == null && !WeaponMods.Off(x.u, w))
            .Select(x => x.i + "|" + Upgrades.DescFor(x.u, w)));

    static string Ability(AbilityDef a) => Obj("id", a.Id, "name", a.Name, "desc", a.Desc, "kit", a.Kit, "role", a.Role, "choice", a.Choice, "key", a.UltKey, "cap", a.Capstone, "cd", a.Cooldown);

    static string Card(UpgradeDef u, int i) => Obj("i", i, "name", u.Name, "desc", Upgrades.DescFor(u, null), "rarity", Upgrades.TagOf(u), "max", u.MaxStacks,
        "role", u.Role, "kit", u.Kit, "grants", u.Grants, "req", u.RequiresAbility, "weapons", u.Weapons == null ? null : u.Weapons.Select(w => w.ToString()),
        "boss", !u.Boss.HasValue ? null : u.Boss == EnemyType.ReaperOfDusk ? "Twin Reapers" : Defs.Enemies[(int)u.Boss.Value].Name,
        "calling", u.Calling, "tier", (int)u.CallingTier, "mod", Upgrades.IsWeaponMod(u), "ms", Upgrades.IsMilestone(u), "swap", Swap(u),
        "retired", u.Unoffered, "cls", u.ClassAbility);

    static void Main(string[] a)
    {
        var abilities = Enum.GetValues(typeof(AbilityId)).Cast<AbilityId>().Where(x => x != AbilityId.None).Select(x => Upgrades.Ability(x));
        File.WriteAllText(a[0], "{\"roles\":" + Arr(Defs.Roles.Select((r, i) => Obj("id", (Role)i, "name", r.Name, "desc", r.Desc, "hp", r.Hp)))
            + ",\"classes\":" + Arr(Classes.All.Select(k => Obj("id", k.Id, "name", k.Name, "desc", k.Blurb)))
            + ",\"weapons\":" + Arr(Defs.Weapons.Select(Weapon))
            + ",\"abilities\":" + Arr(abilities.Select(Ability))
            + ",\"cards\":" + Arr(Upgrades.All.Select(Card)) + "}");
    }
}
