using System;

namespace Arena
{
    /// Sigil of Ruin: the DPS Arcanist's second 1st ability (lobby key 2; Docs/Arcanist.md).
    ///   - Marks the enemy nearest your cursor (within RuinReach of you; bosses too) with a gold glyph for RuinTime s.
    ///   - The mark stores RuinShare of every hit the enemy takes (RuinStore, from HurtEnemy; what's left of its health caps a hit).
    ///   - When the time is up it bursts (RuinBurst): the stored amount on the enemy, half to everything within RuinSplash. If
    ///     the enemy dies first, it bursts at once on the ones around it (KitDef.OnKill).
    ///   - Nothing in reach: 80% of the cooldown comes back.
    /// Mastered: stores RuinShareMastered. Replicated: Enemy.RuinT (tenths) and RuinStored (SyncEnemy). Look: Game/SigilOfRuinLook.cs.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SigilOfRuinDef() => new AbilityDef
        {
            Id = AbilityId.SigilOfRuin, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 1,
            Name = "Sigil of Ruin", Cooldown = 14f,
            Desc = "Mark the enemy nearest your cursor for 5 s. It stores 40% of the damage it takes, then bursts for that much, and half to the enemies around it.",
            Capstone = "It stores 55%.",
            Bot = b => b.HaveTarget && b.TargetD < RuinReach,
        };

        /// Its upgrade card (ArcanistCards, Arcanist.cs).
        static UpgradeDef SigilOfRuinCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SigilOfRuin, MaxStacks = 2, Name = "Deep Mark", Desc = "Sigil of Ruin's mark lasts 2 s longer and its burst reaches 30% wider",
            Apply = s => { s.RuinBonusTime += 2f; s.RuinSplashMult += 0.3f; } };

        public const float RuinTime = 5f, RuinReach = 450f, RuinShare = 0.4f, RuinShareMastered = 0.55f, RuinSplash = 80f, RuinSplashShare = 0.5f;

        public static readonly Rgba RuinGold = new Rgba(1f, 0.8f, 0.36f);

        readonly System.Collections.Generic.List<Enemy> ruinNear = new System.Collections.Generic.List<Enemy>();

        void CastRuin(Player p, V2 target)
        {
            Enemy e = NearestEnemy(target, x => x.Pos.WithinReach(p.Pos, RuinReach + x.Radius));
            if (e == null)
            {
                CutCooldown(p, AbilityId.SigilOfRuin, 0.8f);  // nothing to mark: most of it back
                BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.6f, 0.6f, 0.7f), 40f, 0.3f, Sfx.None);
                return;
            }
            castHits++;
            if (e.RuinT > 0f && e.RuinBy != p.Id)
                RuinBurst(e, e.Hp > 0f);  // someone else's mark on it bursts first
            e.RuinT = RuinTime + p.Stats.RuinBonusTime;  // (Deep Mark: longer)
            e.RuinBy = p.Id;
            e.RuinShare = castMastered ? RuinShareMastered : RuinShare;
            BroadcastFx(FxKind.Link, p.Pos, e.Pos, RuinGold, 0f, 0.25f, Sfx.SigilOfRuinMark);
            BroadcastFx(FxKind.Ring, e.Pos, RuinGold, e.Radius + 22f, 0.4f, Sfx.None);
        }

        /// HurtEnemy, as a hit lands: a marked enemy stores its share.
        void RuinStore(Enemy e, float dmg)
        {
            if (e.RuinT > 0f && dmg > 0f)
                e.RuinStored += Math.Min(dmg, Math.Max(0f, e.Hp)) * e.RuinShare;
        }

        /// Each tick, for each enemy (KitDef.TickEnemy): the mark's time; it bursts when it runs out.
        void TickRuin(Enemy e, float dt)
        {
            if (e.RuinT <= 0f)
                return;
            e.RuinT -= dt;
            if (e.RuinT <= 0f)
                RuinBurst(e, true);
        }

        /// A marked enemy died (KitDef.OnKill): the mark bursts on the ones around it.
        void RuinOnKill(Enemy e)
        {
            if (e.RuinT > 0f)
                RuinBurst(e, false);
        }

        /// The mark bursts: the stored amount on the enemy (if `onIt`), half to everything within RuinSplash.
        void RuinBurst(Enemy e, bool onIt)
        {
            float stored = e.RuinStored;
            int by = e.RuinBy;
            e.RuinT = 0f;
            e.RuinStored = 0f;
            Player owner;
            float splash = RuinSplash * (Players.TryGetValue(by, out owner) ? owner.Stats.RuinSplashMult : 1f);  // (Deep Mark: wider)
            BroadcastFx(FxKind.RuinBurst, e.Pos, RuinGold, splash + e.Radius, 0.55f, Sfx.SigilOfRuinBurst);
            if (stored < 1f)
                return;
            if (onIt && e.Hp > 0f)
                HurtEnemy(e, stored, by);
            ruinNear.Clear();
            ruinNear.AddRange(Enemies.Values);  // (a hit can change the enemy list)
            foreach (var o in ruinNear)
                if (o != e && o.Hp > 0f && !IsSpawning(o) && o.PsBy == 0 && o.Pos.WithinReach(e.Pos, splash + e.Radius + o.Radius))
                    HurtEnemy(o, stored * RuinSplashShare, by);
        }
    }
}
