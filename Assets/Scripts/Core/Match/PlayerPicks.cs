using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    // What a player's picks make of them: stats (Recalc), ability slots and cooldowns, XP and levels, card offers, rerolls and ability keys.
    public partial class Game
    {
        // --- Upgrades ----------------------------------------------------------

        /// Recompute a player's stats and ability slots from their picks. Runs on
        /// every peer, so all derived values agree without being sent.
        void Recalc(Player p)
        {
            PickCallingWeapon(p);  // a Soldier Calling's weapon in your hands (SoldierCallings.cs)
            p.Stats = Upgrades.Compute(p.Taken, p.Weapon);  // (each card as it works for your weapon: WeaponMods.cs)
            if (p.Role == Role.Wildcard)
            {
                p.Stats.DmgMult *= WildcardDmgMult;  // the price of mixing classes
                p.Stats.CdMult *= WildcardCdMult;
            }
            Relics.Apply(p.Relic, p.Stats);  // Relics.cs
            BuffRooms.Apply(BuffRoomsOn, p.Stats);  // the map's buff rooms (BuffRooms.cs)
            ApplyStatOverrides(p);
            float oldMax = p.MaxHp;
            p.MaxHp = (p.BaseHp + p.Stats.BonusHp) * OmHpMult(p);  // (Oni Mask: OniMask.cs)
            if (p.MaxHp > oldMax && !p.Downed)
                p.Hp += p.MaxHp - oldMax;

            var ids = new AbilityId[Upgrades.SlotCount];
            ids[0] = p.FirstAbility;
            for (int i = 1; i < ids.Length; i++)
                ids[i] = AbilityId.None;
            ids[Upgrades.UltSlot] = Upgrades.Ultimate(p.Role, p.UltKit, p.UltPick);  // the lobby's Ultimate row pick (0: the default one)
            if (p.Recruit)
                ids[0] = ids[Upgrades.UltSlot] = AbilityId.None;  // a Training recruit has no abilities (DrillGame.cs)
            // 2nd–4th abilities go on the keys their owner chose; any others take the first free key.
            var granted = new List<AbilityId>();
            if (p.WildcardAbility != AbilityId.None)
                granted.Add(p.WildcardAbility);  // a Wildcard ability counts as granted from the start
            foreach (int t in p.Taken)
                if (Upgrades.All[t].Grants != AbilityId.None && granted.Count < Upgrades.CardAbilitySlots && !granted.Contains(Upgrades.All[t].Grants))
                    granted.Add(Upgrades.All[t].Grants);
            for (int k = 0; k < Upgrades.CardAbilitySlots; k++)
                if (granted.Contains(p.CardAbilities[k]) && Array.IndexOf(ids, p.CardAbilities[k]) < 0)
                    ids[1 + k] = p.CardAbilities[k];
            foreach (var g in granted)
                if (Array.IndexOf(ids, g) < 0)
                    for (int k = 1; k <= Upgrades.CardAbilitySlots; k++)
                        if (ids[k] == AbilityId.None)
                        {
                            ids[k] = g;
                            break;
                        }
            for (int k = 0; k < Upgrades.CardAbilitySlots; k++)
                p.CardAbilities[k] = ids[1 + k];

            // Charges and cooldowns follow an ability when it moves to another key.
            var moved = new Dictionary<AbilityId, AbilitySlot>();
            for (int i = 1; i <= Upgrades.CardAbilitySlots; i++)
                if (p.Slots[i].Id != AbilityId.None)
                    moved[p.Slots[i].Id] = new AbilitySlot { Id = p.Slots[i].Id, Charges = p.Slots[i].Charges, MaxCharges = p.Slots[i].MaxCharges, Timer = p.Slots[i].Timer };

            for (int i = 0; i < ids.Length; i++)
            {
                var slot = p.Slots[i];
                var def = ids[i] == AbilityId.None ? null : Upgrades.Ability(ids[i]);
                int max = def == null ? 0 : i == Upgrades.UltSlot ? 1 : 1 + p.Stats.UseBonus[i]
                    + def.ExtraCharges + (def.CapstoneCharge && Mastered(p, def.Id) ? 1 : 0);
                AbilitySlot was;
                if (slot.Id != ids[i] && ids[i] != AbilityId.None && moved.TryGetValue(ids[i], out was))
                {
                    slot.Id = ids[i];
                    slot.Charges = was.Charges;
                    slot.MaxCharges = was.MaxCharges;
                    slot.Timer = was.Timer;
                }
                if (slot.Id != ids[i])
                {
                    slot.Id = ids[i];
                    slot.Charges = max;
                    slot.Timer = 0f;
                    if (i == Upgrades.UltSlot && ids[i] != AbilityId.None)  // (a Training recruit has none)
                    {
                        // The ultimate starts half charged.
                        slot.Charges = 0;
                        slot.Timer = Upgrades.Ability(ids[i]).Cooldown * 0.5f;
                    }
                }
                else if (max > slot.MaxCharges)
                    slot.Charges += max - slot.MaxCharges;
                slot.MaxCharges = max;
                slot.Charges = Math.Min(slot.Charges, max);
            }
        }

        public float Cooldown(Player p, int slot)
        {
            var id = p.Slots[slot].Id;
            if (id == AbilityId.None)
                return 1f;
            if (slot == Upgrades.UltSlot)
                return Upgrades.Ability(id).Cooldown * MasteryCooldown(p, id) * (p.Role == Role.Wildcard ? WildcardCdMult : 1f);  // ultimates ignore cooldown upgrades
            float cd = Upgrades.Ability(id).Cooldown * p.Stats.CdMult * MasteryCooldown(p, id) * (slot >= 1 && slot <= Upgrades.CardAbilitySlots ? p.Stats.BonusCdMult : 1f);  // Quartermaster: 2nd, 3rd, 4th
            if (id == AbilityId.DeployableCover && Mastered(p, id))
                cd *= CoverCdMastered;  // its capstone (DeployableCover.cs)
            return cd;
        }

        void TickSlots(Player p, float dt)
        {
            for (int i = 0; i < p.Slots.Length; i++)
            {
                var s = p.Slots[i];
                if (s.Id == AbilityId.TelekineticCrush && !IsHost)
                {
                    MirrorCrushSlot(p, s);  // the host's TickCrush runs the meter; a client's slot follows the synced one
                    continue;
                }
                if (s.Id == AbilityId.None || s.Charges >= s.MaxCharges || StunHeld(p, s) || s.Id == AbilityId.BloodShell && p.ShellOn || s.Id == AbilityId.ArterialSpray && p.SprayOn || s.Id == AbilityId.TelekineticCrush || s.Id == AbilityId.KineticGrasp && p.KgHeld.Count > 0 && !p.KgThrown || s.Id == AbilityId.LastStand && p.StandOn || IsBanner(s.Id) && ActiveBanner(p) != null || s.Id == AbilityId.TrojanHorse && HorseOut(p) || HospPicks(s.Id) && HospitalOut(p) || s.Id == AbilityId.CaltropRun && p.CaltropT > 0f)
                    continue;  // (the Stun Gun's cooldown waits until its shots are spent)
                if (HangoutOn)
                {
                    s.Charges = s.MaxCharges;  // the Hangout (HangoutGame.cs): no cooldowns, every ability and the ultimate are back at once
                    s.Timer = 0f;
                    continue;
                }
                s.Timer -= (OverclockOn(p) ? dt * OverclockMult : dt) * AfterglowRate(p) * (i != Upgrades.UltSlot && Supplied(p) ? SupplyCdMult : 1f) * (i != Upgrades.UltSlot ? OracleTempo(p) : 1f);  // (a Tortoise Oracle's circle: TortoiseOracle.cs)  // (an Overclock Chip: Gadgets.cs; a Supply Drop, not the ultimate: SupplyDrop.cs)
                if (s.Timer <= 0f)
                {
                    s.Charges++;
                    s.Timer = s.Charges < s.MaxCharges ? Cooldown(p, i) : 0f;
                }
            }
        }

        /// Spend a charge. lenient: accept presses that arrive slightly early (the
        /// owner tracks its own cooldowns, so the host's copy can lag a little).
        bool Consume(Player p, int slot, bool lenient)
        {
            var s = p.Slots[slot];
            if (s.Id == AbilityId.None)
                return false;
            if (s.Charges <= 0)
            {
                if (!lenient || s.Timer > 0.5f)
                    return false;
                s.Charges = 1;
                s.Timer = 0f;
            }
            s.Charges--;
            if (s.Timer <= 0f)
                s.Timer = Cooldown(p, slot);
            return true;
        }

        void GrantXp(float amount)
        {
            if (Quiet)
                return;  // no levelling up in the loadout preview or the Hangout
            foreach (var p in Players.Values)
                GrantXpTo(p, amount);
        }

        /// Every 10 levels is a milestone (its own pick, from the milestone pool); Second Helping can add a normal pick,
        /// and the Milestone Compass can add a lucky milestone pick.
        public const int MilestoneEvery = 10;

        void GrantXpTo(Player p, float amount)
        {
            p.Xp += amount * p.Stats.XpMult * Pace;  // Scholar; half in a Campaign (twice the waves, Hunts.cs)
            while (p.Xp >= Defs.XpToNext(p.Level))
            {
                p.Xp -= Defs.XpToNext(p.Level);
                LevelUpPlayer(p);
            }
        }

        /// One level: a normal pick, plus a milestone pick every 10 levels (or by Milestone Compass luck) and Second Helping's extra pick.
        void LevelUpPlayer(Player p)
        {
            p.Level++;
            p.PendingPicks++;
            if (p.Level % MilestoneEvery == 0 || p.Stats.MilestoneChance > 0f && rng.NextDouble() < p.Stats.MilestoneChance)
                p.PendingMilestones = Math.Min(255, p.PendingMilestones + 1);
            if (p.Stats.ExtraPickChance > 0f && rng.NextDouble() < p.Stats.ExtraPickChance)
                p.PendingPicks++;
            if (State == MatchState.Intermission && p.Offer == null && !InChallenge(p))
                NextOffer(p);  // a level gained in the break (a dormant group woken between waves, DormantGroups.cs): its pick is offered now, or the countdown would wait on it
        }

        /// Called by the front end when the local player clicks an upgrade card.
        public void PickUpgrade(int index, int key = 0)
        {
            var me = Me;
            if (me == null || me.Offer == null || index < 0 || index >= me.Offer.Length || RerollPending)
                return;
            Sounds.Add(Sfx.Pick);
            if (IsHost)
            {
                HostPick(MyId, index, key);
            }
            else
            {
                var w = Proto.Begin(Msg.Pick);
                w.Write((byte)index);
                w.Write((byte)key);
                session.SendToHost(Proto.End(w));
                me.Offer = null;  // hide the cards until the host confirms
                awaitingPick = true;
            }
        }

        /// Called by the front end when the local player takes gold instead of a card.
        public void TakeGoldInstead()
        {
            var me = Me;
            if (!CanVectorsInstead(me) || RerollPending)
                return;
            Sounds.Add(Sfx.Pick);
            if (IsHost)
            {
                HostPick(MyId, VectorsInsteadIndex);
            }
            else
            {
                var w = Proto.Begin(Msg.Pick);
                w.Write((byte)VectorsInsteadIndex);
                w.Write((byte)0);
                session.SendToHost(Proto.End(w));
                me.Offer = null;
                awaitingPick = true;
            }
        }

        /// Called by the front end when the local player rerolls their cards.
        public void RerollOffer()
        {
            var me = Me;
            if (me == null || me.Offer == null || me.OfferLegendary || me.OfferMod || me.OfferMilestone || me.OfferPrize || me.OfferWave || me.Rerolls <= 0 || RerollPending)  // (a boss card pick can be rerolled, a wave card pick can't: the host ignores it, so a client waiting on the reply would be stuck)
                return;
            Sounds.Add(Sfx.Pick);
            if (IsHost)
            {
                HostReroll(MyId);
            }
            else
            {
                rerollsAtRequest = me.Rerolls;
                session.SendToHost(Proto.End(Proto.Begin(Msg.Reroll)));
            }
        }

        public void HostReroll(int id)
        {
            Player p;
            if (!Players.TryGetValue(id, out p) || p.Offer == null || p.OfferLegendary || p.OfferMod || p.OfferMilestone || p.OfferPrize || p.OfferWave || p.Rerolls <= 0 || State != MatchState.Intermission)
                return;
            p.Rerolls--;
            p.Offer = p.OfferCards ? BossCardOffer(p) : Upgrades.RollOffer(rng, OfferFor(p), p.Level);
            DoLog(p.Role + " rerolled (" + p.Rerolls + " left)");
            SendSnapshot();
        }

        public void OnPick(int peer, BinaryReader r)
        {
            int index = r.ReadByte();
            HostPick(peer, index, r.ReadByte());
        }

        /// key: for a card that grants a new ability, the key to put it on (1 = the 2nd ability, 2 = the 3rd, 3 = the 4th; 0 = first free).
        void HostPick(int id, int index, int key = 0)
        {
            Player p;
            if (!Players.TryGetValue(id, out p))
                return;
            if (p.Offer == null || State != MatchState.Intermission)
            {
                RejectPick(p);
                return;
            }
            if (index == VectorsInsteadIndex)  // gold instead of a card: the pick is used up, nothing is granted
            {
                if (!CanVectorsInstead(p))
                {
                    RejectPick(p);
                    return;
                }
                int gold = VectorsInsteadAmount(Wave);
                p.Vectors += gold;
                p.PendingPicks = Math.Max(0, p.PendingPicks - 1);
                NextOffer(p);
                DoLog(p.Role + " took " + gold + " vectors instead of a card");
                BroadcastUpgrades(p);  // (tells a client its pick landed, so it takes offers again: no card was taken to say so)
                SendSnapshot();
                return;
            }
            if (index < 0 || index >= p.Offer.Length)
            {
                RejectPick(p);
                return;
            }
            if (p.OfferCards)  // a boss card pick (BossCards.cs): to the hand or the team's kits
            {
                int code = p.Offer[index];
                if (!BossCardUsable(p, code))
                {
                    if (!AnyBossCardUsable(p, p.Offer))  // (the hand filled while the offer was up: nothing in it can be taken, so the pick is skipped, as NextOffer would)
                    {
                        UseCardPick(p);
                        NextOffer(p);
                        BroadcastUpgrades(p);
                        SendSnapshot();
                    }
                    else
                        RejectPick(p);
                    return;
                }
                if (p.OfferWave)
                    GiveCard(p, BossCards.CardOf(code), p.OfferStart ? "starting pick" : "wave pick");
                else
                    GrantBossCard(p, code);
                UseCardPick(p);
                NextOffer(p);
                DoLog(p.Role + " picked a " + BossCards.Name(code));
                BroadcastUpgrades(p);  // (tells a client its pick landed, so it takes offers again: a boss card adds no upgrade to say so)
                SendSnapshot();
                return;
            }
            int upgrade = p.Offer[index];
            if (p.OfferLegendary)
                p.LegendaryQueue.RemoveAt(0);
            else if (p.OfferMod)
                p.PendingMods = Math.Max(0, p.PendingMods - 1);
            else if (p.OfferMilestone)
                p.PendingMilestones = Math.Max(0, p.PendingMilestones - 1);
            else if (p.OfferPrize)
                p.PrizePicks = Math.Max(0, p.PrizePicks - 1);
            else
                p.PendingPicks = Math.Max(0, p.PendingPicks - 1);
            var keysBefore = (AbilityId[])p.CardAbilities.Clone();
            PlaceOnKey(p.CardAbilities, Upgrades.All[upgrade].Grants, key);
            FollowExtraUses(p, keysBefore);
            GrantUpgrade(id, upgrade, key);
            p.Rerolls += Upgrades.All[upgrade].RerollsNow;  // Reroll Cache
            NextOffer(p);
            DoLog(p.Role + " picked " + Upgrades.All[upgrade].Name);
            SendSnapshot();  // show the next offer right away
        }

        /// Who this player's card offers are for (role, class, 1st ability, picks, weapon, the Expanding arena):
        /// every offer and Upgrades.Available take one (Docs/UpgradePools.md step 2).
        public OfferCtx OfferFor(Player p) => OfferCtx.Of(p, ExpandingOn);

        /// Boss rewards come first (legendaries, then weapon mods or the boss card pick), then regular level-up picks.
        void NextOffer(Player p)
        {
            p.PendingLegendary = p.LegendaryQueue.Count;
            p.Offering = p.LegendaryQueue.Count > 0 ? OfferKind.Legendary : OfferKind.LevelUp;
            p.WavePicks = Math.Min(p.WavePicks, p.PendingCards);
            int[] mods = null, cards = null;
            var cardKind = OfferKind.BossCards;
            if (!p.OfferLegendary && p.PendingMods > 0)
            {
                mods = Upgrades.ModOffer(OfferFor(p));
                if (mods == null)
                    p.PendingMods = 0;  // every mod maxed out
            }
            if (!p.OfferLegendary && mods == null && p.PendingCards > 0)
            {
                bool start = p.StartPick, wave = start || p.PendingCards <= p.WavePicks;  // the starting piece first, then the boss's picks, then the wave's (Hand.cs)
                cards = start ? StartCardOffer(p) : wave ? WaveCardOffer(p) : BossCardOffer(p);
                if (!AnyBossCardUsable(p, cards))
                {
                    p.PendingCards = p.WavePicks = 0;  // a full hand and full kits: nothing to take
                    p.StartPick = false;
                    cards = null;
                }
                else
                    cardKind = start ? OfferKind.StartCards : wave ? OfferKind.WaveCards : OfferKind.BossCards;
            }
            if (p.OfferLegendary)
                p.Offer = Upgrades.LegendaryOffer(rng, p.LegendaryQueue[0], OfferFor(p));
            else if (mods != null)
            {
                p.Offer = mods;
                p.Offering = OfferKind.Mod;
            }
            else if (cards != null)
            {
                p.Offer = cards;
                p.Offering = cardKind;
            }
            else if (p.PrizePicks > 0)
            {
                p.Offer = Upgrades.PrizeOffer(rng, OfferFor(p));  // a challenge room's prize (Challenges.cs)
                p.Offering = OfferKind.Prize;
            }
            else if (p.PendingMilestones > 0 && (p.Offer = Upgrades.MilestoneOffer(rng, OfferFor(p))) != null)
                p.Offering = OfferKind.Milestone;  // its own pool, before the level's normal pick
            else if (p.PendingPicks > 0)
            {
                p.PendingMilestones = 0;  // (only reached with the milestone pool used up)
                p.Offer = FirstLightOffer(p) ?? Upgrades.RollOffer(rng, OfferFor(p), p.Level);  // (First Light: BossPerks.cs)
            }
            else
                p.Offer = null;
        }

        /// Host only: give a player an upgrade and tell everyone.
        /// key: for the Extra Use card, the key it goes on (1-4 the 1st-4th ability; 0 the 1st).
        public void GrantUpgrade(int id, int upgrade, int key = 0)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p))
                return;
            if (Upgrades.All[upgrade].PicksSlot)
                upgrade = Upgrades.UseCard(Math.Max(0, Math.Min(Upgrades.UseSlots - 1, key - 1)));  // it is stored as the key's own card
            p.Taken.Add(upgrade);
            Recalc(p);
            if (ExpandingOn)
                AddVectors(p, Upgrades.All[upgrade].VectorsNow);  // Architect: vectors now
            BroadcastUpgrades(p);
        }

        /// A pick the host can't take (the offer changed, the break ended, a card that can't be used): the picker's
        /// screen hid its offer waiting for an answer, so it gets one (its cards as they are) and shows the offer again.
        void RejectPick(Player p)
        {
            BroadcastUpgrades(p);
            SendSnapshot();
        }

        void BroadcastUpgrades(Player p)
        {
            var w = Proto.Begin(Msg.Upgrades);
            w.Write(p.Id);
            w.Write((short)p.Taken.Count);
            foreach (int t in p.Taken)
                w.Write((short)t);  // card ids are 2 bytes (Docs/UpgradePools.md step 1)
            foreach (var k in p.CardAbilities)
                w.Write((byte)k);
            session.Broadcast(Proto.End(w));
        }

        /// Extra Use cards are stored per key; when abilities change keys, their extra uses move with them.
        void FollowExtraUses(Player p, AbilityId[] before)
        {
            var old = new int[Upgrades.UseSlots];
            for (int k = 0; k < old.Length; k++)
                old[k] = Upgrades.Count(p.Taken, Upgrades.UseCard(k));
            var now = (int[])old.Clone();
            bool changed = false;
            for (int j = 1; j <= Upgrades.CardAbilitySlots; j++)
            {
                if (p.CardAbilities[j - 1] == before[j - 1])
                    continue;
                int from = p.CardAbilities[j - 1] == AbilityId.None ? -1 : Array.IndexOf(before, p.CardAbilities[j - 1]);
                now[j] = from >= 0 ? old[from + 1] : 0;
                changed = true;
            }
            if (!changed)
                return;
            for (int k = 0; k < now.Length; k++)
            {
                int card = Upgrades.UseCard(k);
                p.Taken.RemoveAll(t => t == card);
                for (int n = 0; n < now[k]; n++)
                    p.Taken.Add(card);
            }
        }

        /// Put a 2nd–4th ability on a key (1 = the 2nd ability, 2 = the 3rd, 3 = the 4th). Whatever was there swaps to its old key.
        public static void PlaceOnKey(AbilityId[] k, AbilityId id, int key)
        {
            if (key < 1 || key > Upgrades.CardAbilitySlots || id == AbilityId.None)
                return;
            int from = Array.IndexOf(k, id);
            var displaced = k[key - 1];
            k[key - 1] = id;
            if (from >= 0 && from != key - 1)
                k[from] = displaced;  // a swap
            else if (from < 0 && displaced != AbilityId.None)
            {
                int free = Array.IndexOf(k, AbilityId.None);  // a new ability: the old one moves to a free key
                if (free >= 0)
                    k[free] = displaced;
            }
        }

        /// The local player moves a 2nd–4th ability to another key (the Tab menu).
        public void SetAbilityKey(AbilityId id, int key)
        {
            var me = Me;
            if (me == null)
                return;
            if (IsHost)
            {
                HostSetKey(MyId, id, key);
                return;
            }
            var w = Proto.Begin(Msg.SetKey);
            w.Write((byte)id);
            w.Write((byte)key);
            session.SendToHost(Proto.End(w));
        }

        public void OnSetKey(int peer, BinaryReader r)
        {
            var id = (AbilityId)r.ReadByte();
            HostSetKey(peer, id, r.ReadByte());
        }

        void HostSetKey(int playerId, AbilityId id, int key)
        {
            Player p;
            if (!Players.TryGetValue(playerId, out p) || Array.IndexOf(p.CardAbilities, id) < 0)
                return;  // you can only move abilities you have
            var before = (AbilityId[])p.CardAbilities.Clone();
            PlaceOnKey(p.CardAbilities, id, key);
            FollowExtraUses(p, before);
            Recalc(p);
            BroadcastUpgrades(p);
        }

        /// How close an awake enemy holds back your level-up cards between waves (about a screen).
        public const float PickHoldReach = 900f;

        /// Between waves the run can't pause (co-op), so a level-up won in a fight (a woken dormant group, a duel, an extra
        /// room) keeps its cards hidden while an awake enemy is near you; they come up once it's clear. The pick stays pending
        /// (the countdown waits on it as before). Both sides work it out from the replicated enemies: no message.
        public bool PickHeld(Player p)
        {
            if (p == null || p.Offer == null || State != MatchState.Intermission || SurvivalOn)
                return false;  // (Survival freezes the world for a pick instead: SurvivalGame.cs)
            foreach (var e in Enemies.Values)
                if (!e.Dormant && e.Hp > 0f && !IsPlanted(e.Type) && e.Pos.CloserThan(p.Pos, PickHoldReach))
                    return true;
            return false;
        }

        public bool AnyonePicking()
        {
            foreach (var p in Players.Values)
                if (p.PendingPicks > 0 || p.PendingLegendary > 0 || p.PendingMods > 0 || p.PendingCards > 0 || p.PendingMilestones > 0 || p.PrizePicks > 0)  // (a challenge room's prize too: the break used to run out under it)
                    return true;
            return false;
        }
    }
}
