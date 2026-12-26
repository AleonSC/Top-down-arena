using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Arena;

// Classes: every class has everything a class needs. Run it first when adding one (run.sh 1 1 classes): each
// missing piece is named, with the file it goes in (see "Adding a class" in HANDOFF.md).
static partial class Program
{
    /// The repo's Assets/Scripts: beside the exe (run.sh builds it in Tools/SimTest), else from the working folder (extras.sh builds
    /// it in a temp folder but runs from Tools/SimTest).
    static string ScriptsDir
    {
        get
        {
            string byExe = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "Assets", "Scripts"));
            return Directory.Exists(byExe) ? byExe : Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "..", "Assets", "Scripts"));
        }
    }

    static string AllSource(string folder) =>
        string.Join("\n", Directory.GetFiles(Path.Combine(ScriptsDir, folder), "*.cs").Select(File.ReadAllText));

    static void ClassCompletenessTest()
    {
        string core = AllSource("Core");
        string pixelArt = File.ReadAllText(Path.Combine(ScriptsDir, "Game", "PixelArt.cs"));
        string looks = File.ReadAllText(Path.Combine(ScriptsDir, "Game", "ClassLooks.cs"));
        var roles = new[] { Role.Tank, Role.Healer, Role.Dps };
        var problems = new List<string>();
        Action<bool, string> need = (ok, what) => { if (!ok) problems.Add(what); };

        int kits = Enum.GetValues(typeof(Kit)).Length;
        need(kits == Defs.KitCount && Classes.All.Length == kits, "Kit, Defs.KitCount and Classes.All agree on the number of classes");
        need(Regex.Matches(looks, @"new KitLook\b").Count == kits, "ClassLooks.cs has one KitLook per class, in Kit order");
        need(Classes.All.Select(k => k.Name).Distinct().Count() == kits, "every class has its own name");

        foreach (var k in Classes.All)
        {
            string who = Defs.KitName(k.Id) + " (Kit." + k.Id + ")";
            need(!string.IsNullOrEmpty(k.Blurb), who + ": a KitDef.Blurb");
            need(!string.IsNullOrEmpty(k.Icon) && pixelArt.Contains("\"" + k.Icon + "\""), who + ": its icon \"" + k.Icon + "\" in PixelArt.cs");
            need(k.HpMult > 0.5f && k.HpMult < 1.6f && k.SpeedMult > 0.7f && k.SpeedMult < 1.4f, who + ": a sensible HpMult and SpeedMult");

            // Weapons: three per role (four where it has a fourth), all its own.
            foreach (var role in roles)
                for (int c = 0; c < Defs.WeaponCount(role, k.Id); c++)
                {
                    if (Defs.WeaponGap(role, k.Id, c))
                        continue;  // a class still being built: a stand-in, locked in the lobby
                    var w = Defs.Weapon(role, k.Id, c);
                    string wn = who + " " + role + " weapon " + c + " (" + w.Name + ")";
                    need(w.Kit == k.Id && w.Role == role && w.Choice == c, wn + ": in its own lobby place");
                    need(!string.IsNullOrEmpty(w.Name) && !string.IsNullOrEmpty(w.Desc) && !string.IsNullOrEmpty(w.ExtraDesc), wn + ": a Name, Desc and ExtraDesc");
                    need(w.FireInterval > 0f, wn + ": a FireInterval");
                    need(w.Melee ? w.Reach > 0f : w.Speed * w.Life > 0f || w.Reach > 0f || w.Range != null,
                        wn + ": a range (Reach for a swing or beam, Speed and Life for a shot, or a WeaponDef.Range)");
                    need(k.Fire != null || w.Fire != null, wn + ": something fires it (KitDef.Fire, or its own WeaponDef.Fire)");
                    need(w.Fire != null || core.Contains("case WeaponId." + w.Id + ":") || core.Contains("Weapon.Id == WeaponId." + w.Id + ")"),  // (the Needle Swarm fires from the tick)
                        wn + ": its own WeaponDef.Fire, or a case in its class's fire method (a case WeaponId." + w.Id + ")");
                }

            // Abilities: three 1st abilities per role and an ultimate, all its own, each with a cast.
            foreach (var role in roles)
            {
                var placed = Enumerable.Range(0, Upgrades.FirstAbilityChoices).Where(c => !Upgrades.AbilityGap(role, k.Id, c)).Select(c => Upgrades.FirstAbility(role, k.Id, c)).ToList();
                if (!Upgrades.UltGap(role, k.Id))
                    placed.Add(Upgrades.Ultimate(role, k.Id));
                for (int u = 1; u < Upgrades.UltKeys; u++)  // any other ultimates on the lobby's Ultimate row
                    if (Upgrades.AltUltimate(role, k.Id, u) != AbilityId.None)
                        placed.Add(Upgrades.AltUltimate(role, k.Id, u));
                foreach (var id in placed)
                {
                    var a = Upgrades.Ability(id);
                    string an = who + " " + role + " ability " + a.Name;
                    need(a.Kit == k.Id && a.Role == role, an + ": belongs to its class and role");
                    need(core.Contains("case AbilityId." + id + ":"), an + ": a cast (a case AbilityId." + id + " in its class's switch)");
                    need(a.Choice == AbilityDef.Ult || a.Icon != null, an + ": an AbilityDef.Icon (ultimates have none)");
                }
            }
        }
        // Casts in a class's own file need its KitDef.Ability: the Soldier's, Elementalist's and Summoner's are in CastAbility / KitAbility.
        foreach (var k in Classes.All.Where(k => k.Id > Kit.Summoner))
            need(k.Ability != null, Defs.KitName(k.Id) + ": a KitDef.Ability that casts its abilities");

        foreach (var p in problems)
            Console.WriteLine("  missing: " + p);
        Check(problems.Count == 0, "every class is complete: " + kits + " classes, each with a name, blurb, icon, look; " + Content.TotalWeaponKeys + " weapon keys that fire, "
            + Content.TotalAbilityChoices + " 1st abilities and " + Content.TotalUlts + " ultimates that cast");

        AbilityIconsTest(pixelArt);
        PixelIconsTest(string.Join("\n", Directory.GetFiles(Path.Combine(ScriptsDir, "Game"), "PixelArt*.cs").Concat(new[] { Path.Combine(ScriptsDir, "Game", "ModIcons.cs") }).Select(File.ReadAllText)));
        CardPicturesTest(File.ReadAllText(Path.Combine(ScriptsDir, "Game", "CardPictures.Generated.cs")));
        WeaponAltIdsTest();

        var thrown = Defs.Weapons.Where(w => w.Sound == Sfx.Throw && !w.Melee).Select(w => w.Name);
        Console.WriteLine("  weapons with the default throw sound (set WeaponDef.Sound if that's wrong): " + string.Join(", ", thrown));
    }

    /// Every ability you choose (all but the ultimates) has a picture: its upgrade card's (CardPicturesTest), or for one with
    /// no card its AbilityDef.Icon, drawn in PixelArt.cs.
    static void AbilityIconsTest(string pixelArt)
    {
        var cards = new HashSet<string>(Upgrades.All.Select(u => CardKey(u.Name)));
        var bad = new List<string>();
        foreach (AbilityId id in Enum.GetValues(typeof(AbilityId)))
        {
            if (id == AbilityId.None)
                continue;
            var a = Upgrades.Ability(id);
            if (cards.Contains(CardKey(a.Name)))
                continue;
            if (a.Icon != null && !pixelArt.Contains("[\"" + a.Icon + "\"] = new[]"))
                bad.Add(a.Name + ": its icon \"" + a.Icon + "\" isn't drawn in PixelArt.cs");
            else if (a.Icon == null && a.Choice != AbilityDef.Ult)
                bad.Add(a.Name + " (AbilityId." + id + "): no upgrade card and no AbilityDef.Icon");
        }
        foreach (var b in bad)
            Console.WriteLine("  icon: " + b);
        Check(bad.Count == 0, "every ability but the ultimates has a picture: its card's, or an AbilityDef.Icon that PixelArt.cs draws");
    }

    /// No icon key is drawn twice in PixelArt.cs and ModIcons.cs (PixelArt.TryRows would only ever find the first).
    static void PixelIconsTest(string allArt)
    {
        var twice = Regex.Matches(allArt, @"\[""([^""]+)""\] = new\[\]").Cast<Match>().GroupBy(m => m.Groups[1].Value).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        foreach (var k in twice)
            Console.WriteLine("  icon: \"" + k + "\" is drawn more than once in PixelArt.cs/ModIcons.cs");
        Check(twice.Count == 0, "no pixel icon is drawn twice");
    }

    /// Every upgrade card has its own picture in CardPictures.Generated.cs (24 x 24, in its colours), no two cards look the
    /// same and no picture is left over from a card that's gone. They're drawn in Tools/CardArt (README.md there).
    static void CardPicturesTest(string source)
    {
        var bad = new List<string>();
        var shades = new HashSet<char>(Regex.Matches(source, @"\{ '(.)', new Color32").Cast<Match>().Select(m => m.Groups[1].Value[0])) { '.', 'w' };
        var pictures = new Dictionary<string, string>();
        var looks = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(source, @"\[""([a-z]+)""\] = new\[\][^\n]*\n\s*\{([^}]*)\n\s*\},"))
        {
            string key = m.Groups[1].Value;
            var rows = Regex.Matches(m.Groups[2].Value, @"""([^""\n]*)""").Cast<Match>().Select(r => r.Groups[1].Value).ToArray();
            string look = string.Join("\n", rows), same;
            if (rows.Length != 24 || rows.Any(r => r.Length != 24))
                bad.Add("the picture \"" + key + "\" isn't 24 x 24");
            if (look.Any(c => c != '\n' && !shades.Contains(c)))
                bad.Add("the picture \"" + key + "\" uses a character with no colour");
            if (look.Count(c => c != '\n' && c != '.') < 100)
                bad.Add("the picture \"" + key + "\" is nearly empty");
            if (looks.TryGetValue(look, out same))
                bad.Add("\"" + key + "\" and \"" + same + "\" are the same picture");
            looks[look] = key;
            if (pictures.ContainsKey(key))
                bad.Add("\"" + key + "\" is drawn twice");
            pictures[key] = look;
        }
        var cards = new Dictionary<string, string>();
        foreach (var u in Upgrades.All)
        {
            string key = CardKey(u.Name), other;
            if (cards.TryGetValue(key, out other) && other != u.Name)
                bad.Add(u.Name + " and " + other + " have the same key, \"" + key + "\"");
            cards[key] = u.Name;
            if (!pictures.ContainsKey(key))
                bad.Add(u.Name + ": no picture (draw it in Tools/CardArt, then run its build.py)");
        }
        foreach (var k in pictures.Keys)
            if (!cards.ContainsKey(k))
                bad.Add("the picture \"" + k + "\" is no card's (renamed card? its key is the name's letters)");
        foreach (var b in bad)
            Console.WriteLine("  card picture: " + b);
        Check(bad.Count == 0, "every upgrade card has its own picture, all " + cards.Count + " different");
    }

    /// PixelArt.CardKey's rule: the letters of the name in lower case.
    static string CardKey(string name) => new string(name.Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());

    /// The weapon Alt ids (WeaponAlt.cs) go over the network as Msg.WeaponDash's kind byte: no two may share a number.
    static void WeaponAltIdsTest()
    {
        var ids = typeof(WeaponAlt).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(byte)).Select(f => new { f.Name, Value = (byte)f.GetRawConstantValue() }).ToList();
        var twice = ids.GroupBy(f => f.Value).Where(g => g.Count() > 1).Select(g => g.Key + ": " + string.Join(", ", g.Select(f => f.Name))).ToList();
        foreach (var t in twice)
            Console.WriteLine("  WeaponAlt id used twice: " + t);
        Check(ids.Count >= 50 && twice.Count == 0, "the " + ids.Count + " WeaponAlt ids are unique");
    }
}
