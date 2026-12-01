using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Arena
{
    /// Live values in the words of a UI element you built (Docs/UiEditor.md step 3): "{gold}", "{wave}", with a format after a
    /// colon: "{gold:n0}" (1,250), "{hp%:0}" (a number format), "{name:upper}" / "{name:lower}". An unknown name shows as written,
    /// so a typo is easy to spot. `Names` is the list the editor shows.
    public static class UiTokens
    {
        /// Every value, with what it is (the editor's list).
        public static readonly string[][] Names =
        {
            new[] { "wave", "the wave shown (a Campaign counts both legs)" },
            new[] { "nextwave", "the next wave's number" },
            new[] { "name", "your name" },
            new[] { "level", "your level" },
            new[] { "xp%", "XP to the next level, 0..1" },
            new[] { "hp", "your health" },
            new[] { "maxhp", "your most health" },
            new[] { "hp%", "health, 0..1" },
            new[] { "gold", "your gold" },
            new[] { "vectors", "your vectors" },
            new[] { "vectorcap", "the most vectors you hold" },
            new[] { "pieces", "room cards in your hand" },
            new[] { "rerolls", "your rerolls" },
            new[] { "kills", "your kills this wave" },
            new[] { "damage", "your damage this wave" },
            new[] { "taken", "damage you took this wave" },
            new[] { "cleartime", "the wave's clear time, m:ss" },
            new[] { "scoregain", "score this wave" },
            new[] { "score", "the run's score" },
            new[] { "lives", "lives left (checkpoints)" },
            new[] { "countdown", "seconds on the break's clock" },
            new[] { "countdown%", "the break's clock, 1..0" },
            new[] { "players", "players in the run" },
            new[] { "ready", "players ready" },
            new[] { "autoready", "1 while you're on Auto-ready, else 0" },
        };

        /// A value by name for you in `g` (null for an unknown name): a number (double) or words.
        public static object Get(Game g, string name)
        {
            var me = g?.Me;
            var line = me != null && g.WaveReport != null ? g.WaveReport.For(me.Id) : null;
            switch (name)
            {
                case "wave": return (double)(g?.ShownWave ?? 0);
                case "nextwave": return (double)((g?.ShownWave ?? 0) + 1);
                case "name": return me?.Name ?? "";
                case "level": return (double)(me?.Level ?? 1);
                case "xp%": return me == null ? 0.0 : Math.Max(0.0, Math.Min(1.0, me.Xp / Defs.XpToNext(me.Level)));
                case "hp": return me == null ? 0.0 : Math.Ceiling(me.Hp);
                case "maxhp": return me == null ? 0.0 : Math.Ceiling(me.MaxHp);
                case "hp%": return me == null || me.MaxHp <= 0f ? 0.0 : Math.Max(0.0, Math.Min(1.0, me.Hp / me.MaxHp));
                case "gold": return (double)(me?.Gold ?? 0);
                case "vectors": return (double)(me?.Vectors ?? 0);
                case "vectorcap": return (double)(me?.VectorCap ?? 0);
                case "pieces": return (double)(me == null ? 0 : Game.HandCount(me));
                case "rerolls": return (double)(me?.Rerolls ?? 0);
                case "kills": return (double)(line?.Kills ?? 0);
                case "damage": return Math.Round(line?.Damage ?? 0f);
                case "taken": return Math.Round(line?.Taken ?? 0f);
                case "cleartime":
                    float s = g?.WaveReport?.ClearTime ?? 0f;
                    return ((int)(s / 60f)).ToString(CultureInfo.InvariantCulture) + ":" + ((int)(s % 60f)).ToString("00", CultureInfo.InvariantCulture);
                case "scoregain": return (double)(g?.WaveReport?.ScoreGain ?? 0);
                case "score": return (double)(g?.Score ?? 0);
                case "lives": return (double)(g?.LivesLeft ?? 0);
                case "countdown": return g == null ? 0.0 : Math.Ceiling(Math.Max(0f, g.StateTimer));
                case "countdown%":
                    if (g == null)
                        return 0.0;
                    float full = g.AllAutoReady() ? Game.AutoReadyCountdown : g.CoopClockOn && !g.AllReady() ? Game.CoopBreakLimit : Game.ReadyCountdown;
                    return Math.Max(0.0, Math.Min(1.0, g.StateTimer / full));
                case "players": return (double)(g?.Players.Count ?? 0);
                case "ready":
                    int n = 0;
                    if (g != null)
                        foreach (var p in g.Players.Values)
                            if (p.Ready || p.AutoReady)
                                n++;
                    return (double)n;
                case "autoready": return me != null && me.AutoReady ? 1.0 : 0.0;
            }
            return null;
        }

        /// A value as words, with its format ("n0", "0.0", "upper", "lower", "%": a 0..1 value as a percent).
        public static string Format(object v, string fmt)
        {
            if (v is double)
            {
                double d = (double)v;
                if (fmt == "%")
                    return Math.Round(d * 100.0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture) + "%";
                if (!string.IsNullOrEmpty(fmt) && fmt != "upper" && fmt != "lower")
                {
                    try { return d.ToString(fmt, CultureInfo.InvariantCulture); }
                    catch (FormatException) { }
                }
                return d.ToString(Math.Abs(d - Math.Round(d)) < 1e-6 ? "0" : "0.##", CultureInfo.InvariantCulture);
            }
            string s = v as string ?? "";
            return fmt == "upper" ? s.ToUpperInvariant() : fmt == "lower" ? s.ToLowerInvariant() : s;
        }

        /// The words with every {name[:format]} filled in from `get` (an unknown name is left as written).
        public static string Fill(string text, Func<string, object> get)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
                return text ?? "";
            var b = new StringBuilder(text.Length + 8);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('{', i);
                int close = open < 0 ? -1 : text.IndexOf('}', open + 1);
                if (open < 0 || close < 0)
                {
                    b.Append(text, i, text.Length - i);
                    break;
                }
                b.Append(text, i, open - i);
                string tok = text.Substring(open + 1, close - open - 1);
                int colon = tok.IndexOf(':');
                string name = colon < 0 ? tok : tok.Substring(0, colon), fmt = colon < 0 ? "" : tok.Substring(colon + 1);
                object v = get(name.Trim());
                if (v == null)
                    b.Append(text, open, close - open + 1);
                else
                    b.Append(Format(v, fmt));
                i = close + 1;
            }
            return b.ToString();
        }

        public static string Fill(string text, Game g) => Fill(text, n => Get(g, n));

        /// A 0..1 fill from a value ("{hp%}", "{countdown%}" or a plain number); 0 when it isn't one.
        public static float Frac(string value, Game g)
        {
            if (string.IsNullOrEmpty(value))
                return 0f;
            string s = value.Trim();
            if (s.StartsWith("{") && s.EndsWith("}"))
            {
                var v = Get(g, s.Substring(1, s.Length - 2));
                return v is double ? (float)Math.Max(0.0, Math.Min(1.0, (double)v)) : 0f;
            }
            float f;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? Math.Max(0f, Math.Min(1f, f)) : 0f;
        }
    }

    /// When a UI element you built shows (Docs/UiEditor.md step 3): words that must all hold, separated by spaces or commas,
    /// "!" in front for "not": "break party", "!solo", "pieces !ready". Empty: always. An unknown word holds (the editor flags it).
    public static class UiShow
    {
        public static readonly string[][] Names =
        {
            new[] { "break", "between waves" },
            new[] { "fight", "a wave is on" },
            new[] { "solo", "one player" },
            new[] { "party", "two or more players" },
            new[] { "host", "you host the run" },
            new[] { "boss", "the boss is next" },
            new[] { "pieces", "you hold room cards" },
            new[] { "ready", "you are ready" },
            new[] { "auto", "you're on Auto-ready" },
            new[] { "shop", "the Bazaar is open" },
            new[] { "build", "a building round is open" },
            new[] { "low", "your health is under a quarter" },
            new[] { "main", "the Esc menu's list (no window open)" },
            new[] { "settings", "the Esc menu's Settings" },
            new[] { "howto", "the Esc menu's How to play" },
            new[] { "records", "the Esc menu's profile and records" },
            new[] { "quit", "the pause menu's Quit question" },
        };

        /// Words only the game's screens know (the Esc menu's windows): set by the Game side; null for a word it doesn't know.
        public static Func<string, bool?> Extra;

        /// The Esc menu's window words (the editor applies these even while editing, so each window shows its own elements).
        public static bool IsWindowWord(string w) => w == "main" || w == "settings" || w == "howto" || w == "records" || w == "quit";

        public static bool Known(string word)
        {
            foreach (var n in Names)
                if (n[0] == word)
                    return true;
            return false;
        }

        /// One word's truth for you in `g`.
        public static bool Word(Game g, bool host, string word)
        {
            var me = g?.Me;
            switch (word)
            {
                case "break": return g != null && g.State == MatchState.Intermission;
                case "fight": return g != null && g.State == MatchState.Fighting;
                case "solo": return g == null || g.Players.Count <= 1;
                case "party": return g != null && g.Players.Count > 1;
                case "host": return host;
                case "boss": return g != null && g.BossNext;
                case "pieces": return me != null && Game.HandCount(me) > 0;
                case "ready": return me != null && me.Ready;
                case "auto": return me != null && me.AutoReady;
                case "shop": return g != null && g.ShopOpen;
                case "build": return g != null && g.ExpandOpen;
                case "low": return me != null && me.MaxHp > 0f && me.Hp < me.MaxHp * 0.25f;
            }
            var x = Extra != null ? Extra(word) : null;
            return x ?? true;
        }

        /// windowsOnly: only the Esc menu's window words count (the rest hold): the editor, which shows every element otherwise.
        public static bool Holds(Game g, bool host, string rule, bool windowsOnly = false)
        {
            if (string.IsNullOrEmpty(rule))
                return true;
            foreach (var raw in rule.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                bool not = raw.StartsWith("!");
                string w = not ? raw.Substring(1) : raw;
                if (windowsOnly && !IsWindowWord(w))
                    continue;
                if (Word(g, host, w) == not)
                    return false;
            }
            return true;
        }

        /// The words in a rule the game doesn't know (the editor shows them in red).
        public static List<string> Unknown(string rule)
        {
            var l = new List<string>();
            if (string.IsNullOrEmpty(rule))
                return l;
            foreach (var raw in rule.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = raw.TrimStart('!');
                if (!Known(w))
                    l.Add(w);
            }
            return l;
        }
    }

    /// What a key, switch or dropdown you built does (Docs/UiEditor.md step 3). The Game side runs them through the same code the
    /// real keys use (`ArenaApp.RunUiAction`), so nothing new goes over the network.
    public static class UiActions
    {
        public static readonly string[][] All =
        {
            new[] { "", "nothing" },
            new[] { "ready", "Ready (or not)" },
            new[] { "autoready", "Auto-ready on / off" },
            new[] { "build", "open the build map" },
            new[] { "minimize", "fold the Wave cleared box into the bar" },
            new[] { "summary", "open the Wave cleared box again" },
            new[] { "tab", "dropdown: pick the box's tab (Results, Next wave, Chests)" },
            new[] { "tab.results", "the box's Results tab" },
            new[] { "tab.next", "the box's Next wave tab" },
            new[] { "tab.chests", "the box's Chests tab" },
            new[] { "hudmode", "next HUD mode (corner, on you, hidden)" },
        };

        public static bool Known(string a)
        {
            foreach (var n in All)
                if (n[0] == a)
                    return true;
            return false;
        }
    }
}
