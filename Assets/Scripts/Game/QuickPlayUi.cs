using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The lobby's Quick Play tab (Core/QuickPlay.cs, Docs/QuickPlay.md step 4): what the mode is, the boss pool (a boss you've
    /// never beaten is a "???" tile; your first Quick Play's Warden is marked FIRST), the wave ladder, the rules and your
    /// Quick Play records.
    public partial class ArenaApp
    {
        static readonly string[] QuickRules = { "ROOM BUILDING", "NO PATHS", "NO DATA GATES", "NO LIVES", "NO SAVING", "MODIFIERS + DIFFICULTY APPLY" };

        const int QuickTab = 8;
        static readonly Color QuickColor = CrtStyle.Gold;

        /// The Boss Hunt tab's layout (ModeTabKit.cs): the boss pool as a list on the left, a scope on the right that rolls
        /// through the bosses you've met (the hovered one while the mouse is on a row), then the run's ladder, records and rules.

        /// One or two lines on each boss for the Quick Play scope (README "Bosses").
        static string BossBlurb(EnemyType b)
        {
            switch (b)
            {
                case EnemyType.Warden: return "The Chief Warden runs a prison riot: shotgun blasts, searchlights from the tower, tear gas and a guard escort. Stay out of the light.";
                case EnemyType.HiveQueen: return "A hive in three phases: shielded behind her drones, then eggs, sealing honeycomb and sticky nectar, then she drops in with her swarm.";
                case EnemyType.ReaperOfDusk: return "Dusk and Dawn, bound by a soul tether: hurt them evenly, beat the fused Dual Reaper, then finish both before the fallen one rises.";
                case EnemyType.Singularity: return "A black hole that bends your shots into its gravity wells, drags you in, and spins a disk of orbs and sweeping lasers.";
                case EnemyType.Colossus: return "A stone giant three times your size. Break its shell layer by layer as it shrinks, slams and crumbles down to a molten core.";
                case EnemyType.Duelist: return "A masked fencer: lunges, a guard that bounces your shots back, decoys that hide the real one, and a last stand to the death.";
                case EnemyType.Lich: return "A sorcerer among the graves: break its phylacteries to hurt it, dodge soul beams and bone prisons, and survive its final rite.";
                case EnemyType.StormHerald: return "A living storm: lightning strikes and rods, thunderclap rings, and a gale that pushes you and every bullet off course.";
                case EnemyType.Devourer: return "A giant lamprey that bites, inhales and swallows: your shots heal its open mouth, and it eats whatever it can reach.";
                case EnemyType.Eclipse: return "The final boss: a sun whose moon crosses it each phase, soaking your shots and burning everyone outside its shadow.";
                default: return "";
            }
        }

        void DrawQuickPlayTab(Rect r, float t) => DrawModePage(r, t, QuickPage(t));

        /// The page (ModePageUi.cs): the boss pool, a scope rolling through the bosses you've met, the run's ladder, records and rules.
        ModePage QuickPage(float t)
        {
            var profile = game.Profile ?? new Profile();
            bool first = profile.QuickPlays == 0;
            var bosses = Game.BossCycle;
            var p = new ModePage { Title = "QUICK PLAY", Acc = QuickColor, Rules = QuickRules, ShowLocked = true,
                Tagline = first ? "Your first Quick Play is the tutorial, and it ends on the Warden." : "Ten waves of a boss's own enemies, then the boss. Beat it and keep going: a new boss every ten, each once before any repeats." };
            var met = new List<int>();  // (unmet bosses: "???" over a blacked-out silhouette)
            for (int i = 0; i < bosses.Length; i++)
            {
                var b = bosses[i];
                bool fb = first && b == EnemyType.Warden, m = profile.Beaten(b) > 0;
                if (fb || m) met.Add(i);
                p.Rows.Add(new ModeRowData { Num = (i + 1).ToString("00"), Name = BossName(b), Known = fb || m, Lit = fb || m, Model = b,
                    Chip = fb ? "FIRST" : m ? "BEATEN x" + profile.Beaten(b) : "NOT MET", ChipCol = fb ? QuickColor : m ? CrtStyle.Gold : CrtStyle.Ink.WithAlpha(0.55f) });
            }
            p.Pct = met.Count / (float)bosses.Length;
            p.Ring = met.Count + "/" + bosses.Length;
            p.ListHead = "BOSS POOL";
            p.ListCap = met.Count + " of " + bosses.Length + " met";
            p.Default = met.Count > 0 ? met[(int)((t - modeRollHeld) / 2.5f) % met.Count] : 0;
            p.Focus = i => new ModeFocus {
                Eyebrow = "BOSS DRAW", ScopeL = "BOSS DRAW", ScopeR = met.Count.ToString("00") + " / " + bosses.Length.ToString("00") + " MET",
                Unknown = !p.Rows[i].Known, Model = bosses[i], Name = p.Rows[i].Known ? BossName(bosses[i]).ToUpperInvariant() : "???",
                Copy = p.Rows[i].Known ? BossBlurb(bosses[i]) : "Unknown boss: beat it in a run to learn more.",
                RecVals = new[] { profile.QuickPlays.ToString(), profile.QuickWins.ToString(), profile.QuickBestWave > 0 ? profile.QuickBestWave.ToString() : "-", profile.QuickBosses.ToString() },
                RecLabels = new[] { "PLAYED", "WON", "BEST WAVE", "BOSSES" } };
            return p;
        }
    }
}
