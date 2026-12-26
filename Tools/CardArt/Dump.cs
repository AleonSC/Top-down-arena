// Every upgrade card (then the abilities with no card, the room cards and the shop services) as JSON for the card art tools: name, description, class, and the ability or weapon it goes with (cards.sh).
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
        foreach (AbilityId id in Enum.GetValues(typeof(AbilityId)))  // the abilities no card gives: they can have a picture too, and all but the ultimates must
        {
            if (id == AbilityId.None || Upgrades.All.Any(u => u.Name == Upgrades.Ability(id).Name))
                continue;
            var d = Upgrades.Ability(id);
            o.Append(",\n{\"name\":" + J(d.Name) + ",\"desc\":" + J(d.Desc) + ",\"rarity\":\"\",\"kit\":" + J(d.Kit.ToString()) + ",\"with\":\"\",\"ability\":true,\"boss\":\"\",\"calling\":\"None\",\"role\":" + J(d.Role.ToString()) + ",\"optional\":" + (d.Choice == AbilityDef.Ult ? "true" : "false") + "}");
        }
        Action<string, string> other = (name, desc) => o.Append(",\n{\"name\":" + J(name) + ",\"desc\":" + J(desc) + ",\"rarity\":\"\",\"kit\":\"rooms\",\"with\":\"\",\"ability\":false,\"boss\":\"\",\"calling\":\"None\",\"role\":\"\"}");
        foreach (var c in RoomCards.All.Select(d => d.Card).Concat(Expansion.ServiceCards))
            other(Expansion.CardName(c), Expansion.CardBlurb(c));
        foreach (var n in Game.ServiceNames)
            other(n, "A shop service");
        File.WriteAllText(a[0], o.Append("\n]\n").ToString());
    }
}
