using System;
using System.Collections.Generic;

namespace Arena
{
    /// The breach event (Docs/SurpriseRooms.md step 3): on some breach waves (Breaches.IsBreachWave) one of the breaches flashes gold, and when the wave has run
    /// BreachEvent.Delay seconds (or ends first) the wall behind it opens onto a free surprise room.
    public static class BreachEvent
    {
        public const float Delay = 20f;   // seconds into the wave the room is revealed (sooner if the wave ends)
        public const int FromWave = 7;    // the first wave that can have one (breach waves are 3, 7, 11, 15, ...)
        public const float Chance = 0.5f; // about half the breach waves from then on
        public const float Behind = 30f;  // the room has floor this far behind the breach's wall

        /// Does this wave have one? A breach wave from FromWave on, about half of them, never the wave after a boss (that intermission gets a boss's
        /// gift). Seeded.
        public static bool IsEventWave(int seed, int wave) => Breaches.IsBreachWave(wave) && wave >= FromWave && wave % Expansion.Milestone != 1 && new DetRandom(seed * 977 + wave * 131 + 5).Float() < Chance;
    }

    /// An event's plan: the breach that flashes gold and the room that opens behind it.
    public struct BreachEventPlan
    {
        public Breach At;
        public SurpriseOption Option;
    }

    public partial class Game
    {
        /// Every game, for the look: the gold breach's position while an event is running (synced in Msg.ExpandState).
        public V2? EventMark;

        /// Vectors the player who walks into a Stash first gets from it (Docs/BreachRooms.md).
        public const int StashVectors = 10;
        int breachRoomsWave = -1;

        BreachEventPlan? eventPlan;
        int eventPlanWave = -1;

        /// Host: this wave's event, planned once from the wave's breaches (a gold one, and a surprise room that fits behind its wall).
        /// Null when it is not an event wave or nothing fits.
        BreachEventPlan? EventPlan()
        {
            if (eventPlanWave == Wave)
                return eventPlan;
            if (!IsHost || !BreachesOn || !ModeRules.RunEvents || !BreachEvent.IsEventWave(expandSeed, Wave) || Expansion.BoughtCount(Expanded) > Expansion.MaxRooms - 2)
                return null;
            eventPlanWave = Wave;
            eventPlan = null;
            var bs = ActiveBreaches;
            var order = new List<int>();
            for (int i = 0; i < bs.Length; i++)
                order.Add(i);
            var rg = new DetRandom(expandSeed * 53 + Wave);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = rg.Int(i + 1);
                int t = order[i]; order[i] = order[j]; order[j] = t;
            }
            BreachEventPlan? first = null;  // (the first that fits, if every one would take another breach's Stash cell)
            foreach (int i in order)
            {
                string why;
                var pick = Expansion.SurpriseFor(expandSeed, Wave, Expanded, NextSurpriseShape(), out why, bs[i].Pos - bs[i].In * BreachEvent.Behind);
                if (!pick.HasValue)
                    continue;
                var plan = new BreachEventPlan { At = bs[i], Option = pick.Value };
                if (!first.HasValue)
                    first = plan;
                if (!TakesAStash(pick.Value.Rooms, bs, i))
                {
                    eventPlan = plan;
                    break;
                }
            }
            if (!eventPlan.HasValue)
                eventPlan = first;
            if (eventPlan.HasValue)
            {
                EventMark = eventPlan.Value.At.Pos;
                DoLog("breach event: " + Expansion.SurpriseName(eventPlan.Value.Option.Shape) + " behind the breach at " + (int)EventMark.Value.X + "," + (int)EventMark.Value.Y);
                BroadcastExpansion();
            }
            return eventPlan;
        }

        /// Host, every tick of a wave and between waves: the first player to walk into a Stash takes its vector cache (once; Claimed goes
        /// out with the rooms). Like a vector pickup, it waits while your stock is full. The burst and the "+10 VECTORS" are drawn by
        /// each screen when it sees Claimed flip (Game/VectorGainLook.cs).
        void TickStashClaims()
        {
            if (!IsHost || !ExpandingOn)
                return;
            byte kind = (byte)(1 + (int)SurpriseShape.Stash);
            for (int i = 0; i < Expanded.Count; i++)
            {
                var r = Expanded[i];
                if (r.Surprise != kind || r.Claimed)
                    continue;
                foreach (var p in Players.Values)
                {
                    if (p.Downed || p.Pos.X < r.X || p.Pos.X > r.X1 || p.Pos.Y < r.Y || p.Pos.Y > r.Y1)
                        continue;
                    r.Claimed = true;
                    Expanded[i] = r;
                    AddVectors(p, StashVectors);
                    DoLog("a Stash's vector cache was taken: +" + StashVectors + " for " + p.Name);
                    BroadcastExpansion();
                    break;
                }
            }
        }

        /// Host, every tick of a wave: plans the event once the breaches are up, and reveals the room when the delay is up.
        void TickBreachEvent()
        {
            if (!IsHost || !ExpandingOn || State != MatchState.Fighting || BreachAge < Breaches.Telegraph)
                return;
            var plan = EventPlan();
            if (plan.HasValue && EventMark.HasValue && BreachAge >= BreachEvent.Delay)
                RevealBreachEvent();
            RevealBreachRooms();  // the Stashes open as soon as the breaches are up (Docs/BreachRooms.md)
        }

        /// Host: the wall opens. The planned room is built (free), the breach goes, the gold clears. Also run as the wave ends.
        void RevealBreachEvent()
        {
            if (!IsHost || !EventMark.HasValue || !eventPlan.HasValue || eventPlanWave != Wave)
                return;
            var rooms = eventPlan.Value.Option.Rooms;
            eventPlan = null;
            EventMark = null;
            foreach (var q in rooms)
                foreach (var e in Expanded)
                    if (q.X < e.X1 && e.X < q.X1 && q.Y < e.Y1 && e.Y < q.Y1)
                    {
                        // Something took its floor since the wave started (a Field Hospital, a mystery door's room): no room this time.
                        expWorld = null;
                        DoLog("breach event: its floor was taken, the wall stays shut");
                        BroadcastExpansion();
                        return;
                    }
            RollRooms(rooms);
            Expanded.AddRange(rooms);
            PinBreaches(rooms);
            expWorld = null;
            LayoutAge = 0f;
            NoteSurprise(rooms[0].Surprise);
            Sounds.Add(Sfx.Pick);
            DoLog("breach event: the wall opens onto a " + Expansion.SurpriseName((SurpriseShape)(rooms[0].Surprise - 1)));
            BroadcastExpansion();
        }

        /// Would the event's room cover the Stash cell behind any other breach (Docs/BreachRooms.md)? Each would lose its Stash.
        static bool TakesAStash(List<ExpansionRoom> boxes, Breach[] bs, int gold)
        {
            for (int k = 0; k < bs.Length; k++)
            {
                if (k == gold)
                    continue;
                V2 behind = bs[k].Pos - bs[k].In * BreachEvent.Behind;  // (a Stash is the one lattice cell holding this point)
                foreach (var q in boxes)
                    if (behind.X > q.X && behind.X < q.X1 && behind.Y > q.Y && behind.Y < q.Y1)
                        return true;
            }
            return false;
        }

        /// Would these boxes overlap (or crowd) the room the gold breach has planned? Its floor is already promised.
        bool TouchesPlannedEventRoom(List<ExpansionRoom> boxes)
        {
            if (!eventPlan.HasValue || eventPlanWave != Wave)
                return false;
            foreach (var q in boxes)
                foreach (var e in eventPlan.Value.Option.Rooms)
                    if (q.X < e.X1 && e.X < q.X1 && q.Y < e.Y1 && e.Y < q.Y1)
                        return true;
            return false;
        }

        /// Puts first the Stash spots whose doorway (the middle of the wall it shares with the breach's room) is nearest the
        /// breach, so the door lines up with it; otherwise the order is kept. The same on every machine.
        internal static void CentreOnBreach(List<SurpriseOption> opts, Breach b, World w)
        {
            if (opts.Count < 2 || b.Area < 0 || b.Area >= w.Areas.Length)
                return;
            var a = w.Areas[b.Area];
            float u = b.Vertical ? b.Pos.Y : b.Pos.X, alo = b.Vertical ? a.Min.Y : a.Min.X, ahi = b.Vertical ? a.Max.Y : a.Max.X;
            var off = new float[opts.Count];
            var order = new int[opts.Count];
            for (int i = 0; i < opts.Count; i++)
            {
                order[i] = i;
                off[i] = float.MaxValue;
                foreach (var q in opts[i].Rooms)
                {
                    float lo = Math.Max(alo, b.Vertical ? q.Y : q.X), hi = Math.Min(ahi, b.Vertical ? q.Y1 : q.X1);
                    if (hi > lo)
                        off[i] = Math.Min(off[i], Math.Abs((lo + hi) / 2f - u));
                }
            }
            Array.Sort(order, (x, y) => off[x] != off[y] ? off[x].CompareTo(off[y]) : x.CompareTo(y));
            var sorted = new List<SurpriseOption>(opts.Count);
            foreach (int i in order)
                sorted.Add(opts[i]);
            opts.Clear();
            opts.AddRange(sorted);
        }

        /// Host, as a breach wave's breaches come up (or as it is cleared, if that was missed): each of its breaches (the gold one already went) opens onto a free Stash behind its wall
        /// (Docs/BreachRooms.md). Skips a breach with no legal spot, and stops within 2 rooms of the cap.
        void RevealBreachRooms()
        {
            if (BreachesOn)
                _ = ActiveBreaches;  // (make sure this wave's breaches are cached)
            if (!IsHost || !ExpandingOn || !ModeRules.RunEvents || breachCache == null || breachWave != Wave || !Breaches.IsBreachWave(Wave) || breachRoomsWave == Wave)
                return;
            breachRoomsWave = Wave;  // once a wave
            var made = new List<ExpansionRoom>();
            foreach (var b in breachCache)
            {
                if (Expansion.BoughtCount(Expanded) > Expansion.MaxRooms - 2 || Expansion.StashCount(Expanded) >= Expansion.MaxStashes)
                    break;
                if (EventMark.HasValue && b.Pos.CloserThan(EventMark.Value, 3f))
                    continue;  // (the gold breach's room opens there later)
                var opts = Expansion.GridSurpriseOptions(Expanded, SurpriseShape.Stash, b.Pos - b.In * BreachEvent.Behind);  // (a Grid run: one cell on the lattice)
                opts.RemoveAll(o => TouchesPlannedEventRoom(o.Rooms));
                CentreOnBreach(opts, b, CurrentWorld);
                if (opts.Count == 0)
                    continue;
                RollRooms(opts[0].Rooms);
                Expanded.AddRange(opts[0].Rooms);
                made.AddRange(opts[0].Rooms);
            }
            if (made.Count == 0)
            {
                breachPinned = true;  // (no Stash, e.g. a map near its size cap: the breaches still stay put for the wave)
                return;
            }
            PinBreaches(made);
            expWorld = null;
            LayoutAge = 0f;
            NoteSurprise(made[0].Surprise);
            Sounds.Add(Sfx.Pick);
            DoLog("breach rooms: " + made.Count + " Stash(es) behind the wave's breaches");
            BroadcastExpansion();
        }
    }
}
