using System;

namespace Arena
{
    /// Lobby bots talk (Docs/BotAi.md step 7): short callouts in the run chat (ChatBox.cs, Session.SendChat) when
    /// something a teammate would want to know happens: it needs healing, it's down, it's picking someone up, its
    /// ultimate is ready, the boss is changing phase or is open to damage. Only lobby bots (PartyBots.cs sets
    /// BotCallouts): the F1 bot plays as you and the lab's bots have nobody to talk to. Each callout has its own
    /// wait, and there's a gap between any two, so a bot never floods the chat.
    public partial class Game
    {
        public bool BotCallouts;  // this game's bot posts callouts (lobby bots, PartyBots.cs)

        public enum Callout : byte { NeedHeal, Down, Reviving, UltReady, BossPhase, BossOpen }
        static readonly float[] CalloutWait = { 20f, 10f, 15f, 45f, 25f, 25f };  // by Callout
        const float CalloutGap = 6f;  // between any two of one bot's callouts

        readonly float[] botCalloutAt = { -99f, -99f, -99f, -99f, -99f, -99f };
        float botLastCallout = -99f;
        bool botWasDown, botUltWas = true, botBossTrans, botBossOpen;
        Player botReviving;  // the ally this bot is going to pick up (BotAnchor), or null

        /// What it would say, or null (also for the tests).
        public static string CalloutText(Callout c, string name)
        {
            switch (c)
            {
                case Callout.NeedHeal: return "Need heal!";
                case Callout.Down: return "I'm down!";
                case Callout.Reviving: return "Getting " + name + " up";
                case Callout.UltReady: return "Ultimate ready";
                case Callout.BossPhase: return "Phase change, get ready";
                case Callout.BossOpen: return "It's open, burn it!";
            }
            return null;
        }

        /// Says c if its wait and the gap allow; true when it went out.
        bool Say(Callout c, string name = null)
        {
            if (!BotCallouts || botClock - botLastCallout < CalloutGap || botClock - botCalloutAt[(int)c] < CalloutWait[(int)c])
                return false;
            botCalloutAt[(int)c] = botLastCallout = botClock;
            LastCallout = CalloutText(c, name);
            session?.SendChat(LastCallout);
            return true;
        }

        public string LastCallout;  // the last callout said (tests)

        /// Once a tick from SmartBot (also while it's down).
        void TickCallouts(Player me)
        {
            if (me.Downed != botWasDown)
            {
                botWasDown = me.Downed;
                if (me.Downed)
                    Say(Callout.Down);
            }
            if (me.Downed)
                return;
            bool healer = false;
            foreach (var q in Players.Values)
                healer |= q.Id != me.Id && q.Role == Role.Healer && !q.Downed;
            if (healer && me.Hp < me.MaxHp * 0.35f)
                Say(Callout.NeedHeal);
            if (botReviving != null && botReviving.Downed && botReviving.Pos.CloserThan(me.Pos, 250f))
                Say(Callout.Reviving, botReviving.Name);
            bool ult = me.Slots[Upgrades.UltSlot].Id != AbilityId.None && me.Slots[Upgrades.UltSlot].Charges > 0;
            if (ult && !botUltWas)
                Say(Callout.UltReady);
            botUltWas = ult;
            var boss = BotBoss(me);
            bool trans = boss != null && boss.Boss != null && boss.Boss.TransT > 0f;
            bool open = boss != null && BossOpenness(boss) > 1.2f;
            if (trans && !botBossTrans)
                Say(Callout.BossPhase);
            if (open && !botBossOpen)
                Say(Callout.BossOpen);
            botBossTrans = trans;
            botBossOpen = open;
        }
    }
}
