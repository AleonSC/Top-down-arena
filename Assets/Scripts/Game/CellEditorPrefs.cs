using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's settings kept between launches (PlayerPrefs "ced_prefs", one line of name=value pairs): the tab, the cell
    /// shown (by name), the tool, THIN, HOLLOW, MIRROR X / Y, the hidden layers and the list's filter chips on CELLS; the plan shown,
    /// the tool, THIN and the hidden layers on ARENAS. Read once, the first time the editor opens; written when one changes.
    public partial class ArenaApp
    {
        bool cedPrefsLoaded;
        string cedPrefsSaved = "";
        int cedPrefsGen = -1;

        /// The settings as one line (what `CedPrefsRead` takes back).
        string CedPrefsLine()
        {
            string cell = cedIndex >= 0 && cedIndex < CellLayouts.All.Length ? CellLayouts.All[cedIndex].Name.Replace(";", " ").Replace("=", " ") : "";
            return "tab=" + cedTab + ";cell=" + cell + ";tool=" + cedTool + ";thin=" + (cedThin ? 1 : 0) + ";hollow=" + (cedHollow ? 1 : 0)
                + ";mx=" + (cedMirrorX ? 1 : 0) + ";my=" + (cedMirrorY ? 1 : 0) + ";hide=" + cedHidden + ";filter=" + cedFilter
                + ";kind=" + arKind + ";hub=" + (int)hubId + ";core=" + coreIndex + ";arena=" + arenaIndex
                + ";ctool=" + (arKind == 0 ? CoreToolOfHub(hubTool) : coreTool) + ";cthin=" + (coreThin ? 1 : 0) + ";chide=" + coreHidden;
        }

        /// Put a saved line's settings back; a name it doesn't know, or a cell or plan that's gone, is skipped.
        void CedPrefsRead(string line)
        {
            var v = new Dictionary<string, string>();
            foreach (var part in (line ?? "").Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0) v[part.Substring(0, eq)] = part.Substring(eq + 1);
            }
            Func<string, int, int> Int = (k, d) => v.TryGetValue(k, out var s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : d;
            cedTab = Mathf.Clamp(Int("tab", cedTab), 0, 2);
            if (v.TryGetValue("cell", out var name) && name.Length > 0)
            {
                int i = Array.FindIndex(CellLayouts.All, c => c.Name.Replace(";", " ").Replace("=", " ") == name);
                if (i >= 0 && i != cedIndex)
                {
                    cedIndex = i;
                    cedListReveal = true;
                }
            }
            if (v.TryGetValue("tool", out var tool) && Enum.TryParse(tool, out CellTool ct) && Enum.IsDefined(typeof(CellTool), ct))
                cedTool = ct;
            cedThin = Int("thin", cedThin ? 1 : 0) == 1;
            cedHollow = Int("hollow", cedHollow ? 1 : 0) == 1;
            cedMirrorX = Int("mx", cedMirrorX ? 1 : 0) == 1;
            cedMirrorY = Int("my", cedMirrorY ? 1 : 0) == 1;
            cedHidden = Int("hide", cedHidden);
            cedFilter = Int("filter", cedFilter);
            int kind = Mathf.Clamp(Int("kind", arKind), 0, 2);
            int hub = Int("hub", (int)hubId), core = Int("core", coreIndex), arena = Int("arena", arenaIndex);
            if (HubIds().Contains((LayoutId)hub)) hubId = (LayoutId)hub;
            if (core >= 0 && core < CoreLayouts.All.Length) coreIndex = core;
            if (arena >= 0 && arena < BossArenas.All.Length) arenaIndex = arena;
            arKind = kind;
            coreThin = Int("cthin", coreThin ? 1 : 0) == 1;
            coreHidden = Int("chide", coreHidden);
            if (v.TryGetValue("ctool", out tool) && Enum.TryParse(tool, out CoreTool at) && Enum.IsDefined(typeof(CoreTool), at) && (arKind != 0 || HubHas(at)))
            {
                coreTool = at;
                hubTool = HubToolOf(at);
            }
        }

        /// The first time the editor opens this launch: the settings as they were left.
        void CedLoadPrefs()
        {
            if (cedPrefsLoaded)
                return;
            cedPrefsLoaded = true;
            cedPrefsSaved = PlayerPrefs.GetString("ced_prefs", "");
            if (cedPrefsSaved.Length > 0)
                CedPrefsRead(cedPrefsSaved);
        }

        /// Each cache generation (`CedGen`: after a click or a key, or half a second) while the editor draws: a changed setting is
        /// set, and written to disk once things are still (`SavePrefsSoon`).
        void CedKeepPrefs()
        {
            int gen = CedGen();
            if (gen == cedPrefsGen || !cedPrefsLoaded)
                return;
            cedPrefsGen = gen;
            string line = CedPrefsLine();
            if (line == cedPrefsSaved)
                return;
            cedPrefsSaved = line;
            PlayerPrefs.SetString("ced_prefs", line);
            SavePrefsSoon();
        }
    }
}
