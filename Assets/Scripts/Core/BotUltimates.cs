using System;

namespace Arena
{
    /// When the smart bot spends its ultimate (Docs/BotAi.md step 4). Each ultimate's own rule (AbilityDef.Bot) says
    /// whether it would help right now; this decides whether now is the moment for it: in a boss fight it's kept for
    /// the boss (not the adds round it, unless a crowd is on the bot) and never thrown at a boss that can't be hurt;
    /// a boss that's open to damage (the Lich's window, the Dual Reaper trapped with its shield down, the Duelist
    /// staggered, the Eclipse's Totality) gets it at once; and it waits a moment after a teammate's ultimate rather
    /// than landing on top of it. In trouble (low health, a risky spot, an ally down) the rule alone decides.
    public partial class Game
    {
        const float UltStagger = 3f;   // seconds after a teammate's ultimate before the bot spends its own (none in trouble or a window)
        const int UltCrowd = 5;        // adds on top of the bot that are worth an ultimate in a boss fight

        float botAllyUltAt = -99f;     // the bot's clock when a teammate last spent an ultimate
        readonly int[] botAllyUltCharges = new int[8];
        readonly int[] botAllyUltIds = new int[8];

        /// Watches the teammates' ultimate charges (they're in every snapshot): one going down is an ultimate spent.
        void WatchAllyUlts(Player me)
        {
            int i = 0;
            foreach (var q in Players.Values)
            {
                if (i >= botAllyUltIds.Length)
                    break;
                int c = q.Slots[Upgrades.UltSlot].Charges;
                if (q.Id != me.Id && botAllyUltIds[i] == q.Id && c < botAllyUltCharges[i])
                    botAllyUltAt = botClock;
                botAllyUltIds[i] = q.Id;
                botAllyUltCharges[i] = c;
                i++;
            }
        }

        /// How open a boss is to damage right now: 0 it can't be hurt, below 1 armoured, 1 as usual, above 1 a window.
        float BossOpenness(Enemy e)
        {
            if (e.Boss != null && e.Boss.TransT > 0f || LichImmune(e))
                return 0f;
            if (e.Type == EnemyType.Lich && e.Lich != null && e.Lich.Window > 0f)
                return 1.5f;
            if (e.Type == EnemyType.Duelist && e.Duel != null && e.Duel.StaggerT > 0f)
                return 1.5f;
            if (e.Type == EnemyType.Eclipse && e.Eclipse != null && e.Eclipse.Stage == EclipseStage.Totality)
                return 1.5f;
            if (e.Type == EnemyType.DualReaper && Reapers != null)
                return Reapers.Trapped && Reapers.Shield <= 0f ? 1.5f : 0.34f;
            return 1f;
        }

        /// The boss the bot's fighting (the nearest that's up), or null outside a boss fight.
        Enemy BotBoss(Player me)
        {
            Enemy boss = null;
            foreach (var e in Enemies.Values)
                if (e.Def.IsBoss && !IsSpawning(e) && e.Hp > 0f && (boss == null || e.Pos.DistanceSq(me.Pos) < boss.Pos.DistanceSq(me.Pos)))
                    boss = e;
            return boss;
        }

        /// Whether now is the moment for the bot's ultimate (its rule still has to agree).
        bool UltMoment(Player me, Enemy target, bool trouble)
        {
            if (trouble)
                return true;
            var boss = BotBoss(me);
            if (boss != null)
            {
                float open = BossOpenness(boss);
                if (open > 1.2f)
                    return true;  // a window: everything into it
                if (open < 0.5f)
                    return EnemiesNear(me.Pos, BotNearReach) >= UltCrowd;  // it can't be hurt (or barely): only for a crowd on top of us
                if (target != boss && EnemiesNear(me.Pos, BotNearReach) < UltCrowd)
                    return false;  // kept for the boss, not its adds
            }
            return !StyleWaitsOnUlts || botClock - botAllyUltAt >= UltStagger;
        }

        /// Tests: the same as the bot asks it.
        public bool BotUltMoment(Player me, Enemy target, bool trouble) => UltMoment(me, target, trouble);
        public void BotAllyUltNow() => botAllyUltAt = botClock;
    }
}
