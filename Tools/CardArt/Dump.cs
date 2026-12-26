// Every upgrade card as JSON for the card art tools: name, description, class, and the ability or weapon it goes with (cards.sh).
using System;
using System.IO;
using System.Linq;
using System.Text;
using Arena;

static class Dump
{
    static string J(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\"";

    static void Main(string[] a)
    {
        var o = new StringBuilder();
        foreach (var u in Upgrades.All)
        {
            var ab = u.Grants != AbilityId.None ? u.Grants : u.RequiresAbility;
            string kit = u.Kit.HasValue ? u.Kit.ToString() : ab != AbilityId.None ? Upgrades.Ability(ab).Kit.ToString()
                : u.Weapons != null && u.Weapons.Length > 0 ? Defs.Weapons.First(w => w.Id == u.Weapons[0]).Kit.ToString() : "";
            string with = u.RequiresAbility != AbilityId.None ? Upgrades.Ability(u.RequiresAbility).Name
                : u.Weapons != null && u.Weapons.Length > 0 ? Defs.Weapons.First(w => w.Id == u.Weapons[0]).Name : "";
            o.Append(o.Length > 0 ? ",\n" : "[\n").Append("{\"name\":" + J(u.Name) + ",\"desc\":" + J(u.Desc) + ",\"rarity\":" + J(Upgrades.TagOf(u)) + ",\"kit\":" + J(kit)
                + ",\"with\":" + J(with) + ",\"ability\":" + (u.Grants != AbilityId.None ? "true" : "false") + ",\"boss\":" + J(u.Boss.HasValue ? u.Boss.ToString() : "")
                + ",\"calling\":" + J(u.Calling.ToString()) + ",\"role\":" + J(u.Role.HasValue ? u.Role.ToString() : "") + "}");
        }
        File.WriteAllText(a[0], o.Append("\n]\n").ToString());
    }
}
