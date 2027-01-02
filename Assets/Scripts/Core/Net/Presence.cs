using System;

namespace Arena
{
    /// What your Steam friends read about you: the mode and the wave (shown by Game/SteamLine.cs). Plain text, so it's tested here.
    public struct Presence
    {
        /// Which of Spacewar's own words goes in front in the friends list, for as long as we're on Valve's test app (SteamLine.App).
        public string Mood;
        /// "Campaign · Wave 12 of 100"; null in the menu.
        public string Text;

        public string Full => Text ?? "At the main menu";

        public static Presence Of(Session s)
        {
            var g = s.Game;
            if (s.Screen == AppScreen.Menu)
                return new Presence { Mood = "AtMainMenu" };
            if (s.Screen == AppScreen.Lobby)
                return new Presence { Mood = "WaitingForMatch", Text = ModeDef.For(s.PlayMode).Name + " lobby (" + s.Lobby.Count + "/" + Session.MaxPlayers + ")" };
            return new Presence { Mood = g.State == MatchState.GameOver ? "Losing" : "Winning", Text = Run(g) };
        }

        static string Run(Game g)
        {
            string name = g.Hunt != null ? g.Hunt.Name : g.ModeRules.Name;
            switch (g.Mode)
            {
                case GameMode.Survival:
                    int min = (int)Math.Max(0f, g.SurvTime) / 60;  // (whole minutes: Steam limits how often this may change)
                    return name + (min > 0 ? " · " + min + " min" : "");
                case GameMode.Hangout:
                case GameMode.Training:
                case GameMode.CellEditor:
                    return name;  // (no waves)
            }
            int wave = g.Hunt != null ? g.HuntWave : g.ShownWave, last = g.Hunt != null ? g.HuntLength : g.ShownLastWave;
            if (wave <= 0)
                return name + " · Getting ready";
            return name + " · Wave " + wave + (g.Endless ? "" : " of " + last) + (g.BossNow && g.State == MatchState.Fighting ? " · Boss" : "");
        }
    }
}
