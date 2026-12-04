using System;
using System.IO;
using Arena;

// The retired Hunt hub plans (Retired/HubLayouts.txt, Docs/CleanSlate.md) for scenes that were drawn on one: RetiredHub("Pillar Ring")
// adds it (once) after Default and gives its id.
static partial class Shot {
  static LayoutId RetiredHub(string name) {
    var id = Layouts.IdOf(name);
    if (id != LayoutId.Open) return id;
    for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent) {
      string f = Path.Combine(d.FullName, "Retired", "HubLayouts.txt");
      if (!File.Exists(f)) continue;
      foreach (var raw in File.ReadAllLines(f))
        if (raw.StartsWith(name + "\t")) return HubLayoutEdits.AddRetired(raw);
    }
    return LayoutId.Default;
  }
}
