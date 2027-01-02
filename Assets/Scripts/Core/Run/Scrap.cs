using System;

namespace Arena
{
    /// Scrapping (owner Dec 3): what lies on the floor for you can be broken down into vectors instead of taken.
    ///   A chest item (an upgrade card, a build, a piece card, a relic, a room kit): the Discard key (B) scraps it for ScrapValue,
    ///     half what a shop would charge for it (an upgrade card pays its SellPrice). One that no longer fits when you take it is
    ///     scrapped too, and so is one left to the wave-start sweep that no longer fits.
    ///   A floor gadget: the Interact key (F) picks it up (walking over it no longer does; a throw is still caught mid-air), the
    ///     Discard key scraps it for GadgetScrapValue (GadgetScrapBase, less for one part used). Msg.Gadget actions 3 and 4 with
    ///     the gadget's id in the V2's X.
    public partial class Game
    {
        /// A full gadget's scrap value before the wave's price scale; a part-used one pays down to half of it.
        public const int GadgetScrapBase = 14;
        /// A relic's scrap value before the wave's price scale.
        public const int RelicScrapBase = 40;
        /// How close (plus your body) a floor gadget must be to pick it up or scrap it.
        public const float GadgetReach = 30f;

        /// Vectors for scrapping chest item l (half a shop's price, at least 1).
        public int ScrapValue(Loot l)
        {
            int v;
            switch (l.Kind)
            {
                case LootKind.Upgrade: v = l.Upgrade >= 0 && l.Upgrade < Upgrades.All.Length ? SellPrice(l.Upgrade) : 0; break;
                case LootKind.Build: v = l.Item >= 0 && l.Item < Market.Prices.Length ? Priced(Market.Prices[l.Item]) / 2 : 0; break;
                case LootKind.Card: v = Priced(Expansion.CardPrice((PieceCard)l.Item)) / 2; break;
                case LootKind.Relic: v = Priced(RelicScrapBase); break;
                case LootKind.Prize: v = 0; break;  // (a challenge's "?" card can't be scrapped)
                default: v = RoomKitPrice / 2; break;  // a room kit
            }
            return Math.Max(1, v);
        }

        /// Vectors for scrapping floor gadget g: GadgetScrapBase (wave-scaled) when full, down to half as its time or uses run out.
        public int GadgetScrapValue(Gadget g)
        {
            float full = 1f;
            if (GadgetTimed(g.Kind))
                full = GadgetTime(g.Kind) > 0f ? g.Left / GadgetTime(g.Kind) : 1f;
            else if (GadgetUses(g.Kind) > 0)
                full = g.Uses / (float)GadgetUses(g.Kind);
            full = Math.Max(0f, Math.Min(1f, full));
            return Math.Max(1, (int)Math.Round(Priced(GadgetScrapBase) * (0.5f + 0.5f * full)));
        }

        /// Host: player p scraps chest item l (already out of Loots): the vectors and a cyan ring.
        void ScrapLoot(Player p, Loot l)
        {
            int v = ScrapValue(l);
            p.Vectors += v;
            p.Run.VectorsGot += v;  // (the wave report, WaveReady.cs)
            BroadcastFx(FxKind.Ring, l.Pos, new Rgba(0.3f, 0.88f, 1f, 0.8f), 34f, 0.4f, Sfx.None);
            DoLog(p.Role + " scrapped " + LootName(l) + " for " + v + " vectors");
        }

        /// The floor gadget player p can pick up or scrap: the nearest one on the floor in reach that's theirs or anyone's.
        public Gadget GadgetInReach(Player p)
        {
            if (p == null || p.Downed || Gadgets.Count == 0)
                return null;
            Gadget best = null;
            float bestD = float.MaxValue, reach = GadgetReach + p.Def.BodyR;
            foreach (var g in Gadgets.Values)
            {
                if (g.Flying || g.Hold > 0f || !CanTake(p, g.Owner) || g.Pos.FartherThan(p.Pos, reach))
                    continue;
                float d = g.Pos.DistanceTo(p.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = g;
                }
            }
            return best;
        }

        /// The floor gadget the local player stands by, if any.
        public Gadget MyGadgetInReach => GadgetInReach(Me);

        /// The local player presses Interact by a floor gadget: pick it up (a full hand and bag can't).
        public void PickUpGadget()
        {
            var g = MyGadgetInReach;
            if (g != null && CanHoldGadget(Me))
                SendGadget(3, new V2(g.Id, 0f));
        }

        /// The local player presses Discard by a floor gadget: scrap it for vectors.
        public void ScrapGadget()
        {
            var g = MyGadgetInReach;
            if (g != null)
                SendGadget(4, new V2(g.Id, 0f));
        }

        /// Host: Msg.Gadget 3 (take) or 4 (scrap) on floor gadget `id` for player p.
        void HostFloorGadget(Player p, int id, bool scrap)
        {
            Gadget g;
            if (!Gadgets.TryGetValue(id, out g) || g.Flying || g.Hold > 0f || !CanTake(p, g.Owner))
                return;
            if (g.Pos.FartherThan(p.Pos, GadgetReach + p.Def.BodyR + 80f))
                return;  // (a little slack for the client's position arriving late)
            if (scrap)
            {
                int v = GadgetScrapValue(g);
                p.Vectors += v;
                p.Run.VectorsGot += v;
                BroadcastFx(FxKind.Ring, g.Pos, new Rgba(0.3f, 0.88f, 1f, 0.8f), 30f, 0.4f, Sfx.Pick);
                DoLog(p.Role + " scrapped a " + GadgetName(g.Kind) + " for " + v + " vectors");
            }
            else
            {
                if (!GiveGadgetUses(p, g.Kind, g.Left, g.Uses))
                    return;
                if (g.Owner != 0)
                    PickupFx(p, FxKind.Ring, g.Pos, new Rgba(0.95f, 0.3f, 0.3f), 24f, 0.3f, Sfx.Pickup);  // (your own copy: only you hear it, GameNet.cs)
                else
                    BroadcastFx(FxKind.Ring, g.Pos, new Rgba(0.95f, 0.3f, 0.3f), 24f, 0.3f, Sfx.Pickup);
            }
            Gadgets.Remove(id);
        }
    }
}
