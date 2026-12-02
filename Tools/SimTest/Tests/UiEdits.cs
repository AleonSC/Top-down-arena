using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arena;

// The UI Editor's core (Docs/UiEditor.md): tunables and elements round-trip through the file's lines, bad lines are skipped,
// live values fill in, show rules hold, undo snapshots restore, and the baked file is what fold.py writes.
static partial class Program
{
    static void UiEditsTest()
    {
        UiEdits.Read(new string[0]);
        // Tunables: the default until edited; a read registers the key for the editor.
        Check(UiTune.F("test.ui.width", 940f, 100f, 2000f) == 940f && UiTune.Get("test.ui.width") != null && !UiTune.IsEdited("test.ui.width"), "a tunable reads its default and is listed");
        UiTune.SetNum("test.ui.width", 5000f);
        Check(UiTune.F("test.ui.width", 940f) == 2000f, "an edit is kept within the tunable's range");
        UiTune.SetFlag("test.ui.show", false);
        UiTune.SetText("test.ui.text", "tab\there\nand a \\ slash");
        UiTune.SetBox("test.ui.box", new UiBox(10f, 20.5f, 300f, 40f));
        var el = UiDoc.Add(new UiEl { Screen = "test", Kind = UiElKind.Dropdown, Anchor = "test.ui.box", X = 4f, Y = 6f, W = 120f, H = 30f,
            Text = "x\ty", Choices = "One|Two", Action = "tab", Show = "break !solo", Color = "Gold", Group = 3, Locked = true, Size = 18, Bold = false, Align = 2 });
        UiDoc.Add(new UiEl { Screen = "test", Kind = UiElKind.Text, Text = "{gold:n0}" });

        // The file's lines and back.
        var lines = UiEdits.Lines();
        string before = string.Join("\n", lines);
        int n = UiEdits.Read(lines.Concat(new[] { "# a comment", "garbage line", "N\tbad.num\tnot-a-number", "E\tkind=NoSuchKind", "R\tbad.box\t1,2" }));
        Check(n == lines.Count && string.Join("\n", UiEdits.Lines()) == before, "every edit and element round-trips through its line; bad lines are skipped (" + n + " of " + lines.Count + ")");
        Check(UiTune.F("test.ui.width", 940f) == 2000f && !UiTune.B("test.ui.show") && UiTune.S("test.ui.text", "") == "tab\there\nand a \\ slash"
            && UiTune.Box("test.ui.box", new UiBox()).Y == 20.5f, "numbers, switches, words (tabs, new lines, slashes) and boxes read back");
        var back = UiDoc.All.FirstOrDefault(e => e.Kind == UiElKind.Dropdown);
        Check(back != null && back.Text == "x\ty" && back.Choices == "One|Two" && back.Action == "tab" && back.Show == "break !solo" && back.Color == "Gold"
            && back.Group == 3 && back.Locked && back.Size == 18 && !back.Bold && back.Align == 2 && back.Anchor == "test.ui.box" && back.W == 120f, "an element's fields read back");

        // Undo: a snapshot restores the edits and elements.
        var snapT = UiTune.Take();
        var snapE = UiDoc.Copy();
        UiTune.Reset("test.ui.width");
        UiDoc.Remove(UiDoc.All[0]);
        UiTune.Restore(snapT);
        UiDoc.Restore(snapE);
        Check(string.Join("\n", UiEdits.Lines()) == before && UiTune.Same(snapT, UiTune.Take()), "an undo snapshot puts every edit and element back");

        // Draw order moves within a screen only.
        UiDoc.Add(new UiEl { Screen = "other" });
        var first = UiDoc.For("test")[0];
        UiDoc.Move(first, 1);
        Check(UiDoc.For("test")[1] == first && UiDoc.All.Count == 3, "UP moves an element over the next one on its screen");

        // The file on disk: the file wins when there is one, else the baked lines.
        string path = Path.Combine(Path.GetTempPath(), "UiEditsTest_" + Guid.NewGuid().ToString("N") + ".txt");
        UiEdits.Save(path);
        UiEdits.Read(new string[0]);
        UiEdits.Load(path);
        Check(UiDoc.All.Count == 3 && UiTune.EditCount == 4, "SAVE writes the file and the next start reads it back");
        File.Delete(path);
        UiEdits.Load(path);
        Check(UiTune.EditCount == UiEditsGenerated.Lines.Count(l => !l.StartsWith("E\t")) && UiDoc.All.Count == UiEditsGenerated.Lines.Count(l => l.StartsWith("E\t")), "with no file the baked edits are read");

        // Live values and their formats.
        Func<string, object> get = k => k == "gold" ? (object)1250.0 : k == "hp%" ? (object)0.825 : k == "name" ? (object)"Nova" : null;
        Check(UiTokens.Fill("{gold:n0} gold · {hp%:%} · {name:upper} · {nope} · {open", get) == "1,250 gold · 83% · NOVA · {nope} · {open", "values fill in with their formats; unknown ones stay as written");
        Check(UiTokens.Frac("0.4", null) == 0.4f && UiTokens.Frac("7", null) == 1f && UiTokens.Frac("{hp%}", null) == 0f, "a bar's value: a number or a 0..1 value, clamped");

        // A real game for the values and the show rules.
        var s = new Session();
        s.HostOffline(Role.Tank, Kit.Soldier, 0, 0, 1);
        var g = s.Game;
        g.HostStart();
        g.Me.Vectors = 345;
        g.State = MatchState.Intermission;
        Check(UiTokens.Fill("{gold} {players} {level}", g) == "345 2 1", "values read the game (" + UiTokens.Fill("{gold} {players} {level}", g) + ")");
        Check(UiShow.Holds(g, true, "") && UiShow.Holds(g, true, "break party host") && !UiShow.Holds(g, true, "fight") && !UiShow.Holds(g, false, "host") && UiShow.Holds(g, true, "!solo, break"),
            "show rules: every word must hold, ! for not");
        UiShow.Extra = w => w == "settings" ? true : w == "howto" ? (bool?)false : null;
        Check(UiShow.Holds(g, true, "settings !howto") && !UiShow.Holds(g, true, "howto") && UiShow.Holds(g, true, "fight howto settings", false) == false
            && UiShow.Holds(g, true, "fight settings", true) && !UiShow.Holds(g, true, "fight howto", true), "the Esc menu's window words come from the game; editing, only they count");
        UiShow.Extra = null;
        Check(UiShow.Unknown("break !wat solo records").SequenceEqual(new[] { "wat" }) && UiActions.Known("ready") && !UiActions.Known("explode"), "unknown show words are listed; the actions are known by name");
        foreach (var t in UiTokens.Names)
            Check(UiTokens.Get(g, t[0]) != null, "the value {" + t[0] + "} reads");
        s.Leave("");

        // The baked file is as fold.py writes it.
        UiEdits.Read(new string[0]);
        UiEdits.ReadBaked();

        // the Unity editor's SAVE bakes the edits into UiEdits.Generated.cs (the same text as Tools/UiEdits/fold.py)
        string baked = UiEdits.Render("# header\nmenu.play\t12\t\"q\"\\x\n\nel\tA\n");
        Check(baked.Contains("            \"menu.play\\t12\\t\\\"q\\\"\\\\x\",\n            \"el\\tA\",\n        };") && !baked.Contains("header")
            && UiEdits.Render("").Contains("Lines =\n        {\n        };"), "SAVE in the Unity editor bakes the edits into the code, escaped as fold.py writes them");
    }
}
