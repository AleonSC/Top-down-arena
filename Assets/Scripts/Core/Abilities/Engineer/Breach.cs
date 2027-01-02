using System;
using System.Collections.Generic;

namespace Arena
{
    /// Breach (DPS Engineer's ultimate): a hammer smashes the wall you aim at: a blast by the wall, and in the Expanding arena a free random room
    /// behind it with one thing in it (vectors, gold or an ambush). No wall in reach: the blast and the loot land where you aim.
    /// Mastered: twice the blast's reach. (Breaches.cs and BreachEvent.cs are the map's own breaches.)
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BreachDef() => new AbilityDef
        {
            Id = AbilityId.Breach, Kit = Kit.Engineer, Role = Role.Dps, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Breach", Cooldown = 70f,
            Desc = "Smash a wall to open a random room with loot or an ambush.",
            Capstone = "The blast is twice as wide.",
        };

        public const float BreachRange = 220f, BreachRadius = 140f, BreachHitDmg = 80f, BreachShove = 90f, BreachFxTime = 1.3f;
        public const int BreachPickups = 16, BreachVectors = 10;  // (both vectors now: Docs/OneCurrency.md)

        static readonly SurpriseShape[] BreachShapes = { SurpriseShape.Stash, SurpriseShape.Cross, SurpriseShape.LHall, SurpriseShape.THall, SurpriseShape.Ring, SurpriseShape.Chamfer };

        void CastBreach(Player p, V2 target, bool cap)
        {
            V2 hit, dir;
            var made = SmashWall(p, target, cap, 1f, out hit, out dir);
            if (made == null)
            {
                ApplyBreachLoot(p, hit - dir * 30f, RollBreachLoot(false));  // no room: the loot lands at once
                return;
            }
            if (made[0].Surprise == (byte)(1 + (int)SurpriseShape.Stash))
                return;  // a Stash holds its own vector cache (BreachEvent.cs): that is its loot
            V2 lootAt = BiggestMiddle(made);  // the loot waits in the middle of the room's biggest piece, to walk up to (step 3)
            Nodes.Add(new MapNode { X = (short)Math.Round(lootAt.X), Y = (short)Math.Round(lootAt.Y), Kind = NodeKind.BreachLoot, Rule = (byte)RollBreachLoot(true) });
            BroadcastExpansion();
        }

        /// The middle of a new room's biggest piece, and how far it reaches from there.
        static V2 BiggestMiddle(List<ExpansionRoom> made) { float r; return BiggestMiddle(made, out r); }

        static V2 BiggestMiddle(List<ExpansionRoom> made, out float reach)
        {
            var big = made[0];
            foreach (var r in made)
                if (r.W * r.H > big.W * big.H)
                    big = r;
            reach = Math.Max(big.W, big.H) / 2f;
            return new V2((big.X + big.X1) / 2f, (big.Y + big.Y1) / 2f);
        }

        /// The Breach hammer (Breach): the blast where it lands (the wall you aim at, or your cursor with no wall in
        /// reach), and in the Expanding arena a new room behind a wall it hit; null when no room opened.
        List<ExpansionRoom> SmashWall(Player p, V2 target, bool cap, float dmgMult, out V2 hit, out V2 dir)
        {
            dir = (target - p.Pos).Length > 1f ? (target - p.Pos).Normalized() : V2.FromAngle(p.Aim);
            V2? wall = null;
            for (float d = p.Def.BodyR; d <= BreachRange + p.Def.BodyR; d += 8f)
            {
                V2 at = p.Pos + dir * d;
                if (!OnFloor(at))
                {
                    wall = at;
                    break;
                }
            }
            hit = wall ?? p.Pos + dir * Math.Min(BreachRange, (target - p.Pos).Length);
            float blast = BreachRadius * (cap ? 2f : 1f);
            foreach (var e in FoesInCircle(hit, blast, by: p.Id))
            {
                HurtEnemy(e, BreachHitDmg * dmgMult * p.Stats.DmgMult * castPower, p.Id);
                V2 away = e.Pos - hit;
                PushFoe(e, (away.Length < 1f ? -dir : away.Normalized()) * BreachShove);
            }
            BroadcastFx(FxKind.BreachSmash, hit, hit + dir, new Rgba(1f, 0.71f, 0.28f), blast, BreachFxTime, Sfx.BreachCharge);
            List<ExpansionRoom> made = null;
            if (wall.HasValue && IsHost && ExpandingOn && Expansion.BoughtCount(Expanded) < Expansion.MaxRooms)
            {
                V2 through = wall.Value + dir * (BreachEvent.Behind + 10f);
                int start = rng.Next(BreachShapes.Length);
                for (int k = 0; k < BreachShapes.Length && made == null; k++)
                {
                    var opts = Expansion.GridSurpriseOptions(Expanded, BreachShapes[(start + k) % BreachShapes.Length], through);
                    if (opts.Count > 0)
                        made = opts[0].Rooms;
                }
                if (made != null)
                {
                    RollRooms(made);
                    Expanded.AddRange(made);
                    expWorld = null;
                    LayoutAge = 0f;
                    NoteSurprise(made[0].Surprise);
                    BroadcastExpansion();
                }
            }
            return made;
        }

        /// The one thing behind the wall: 0 vectors, 1 gold, 4 an ambush (only in a real room; vectors only in the Expanding arena).
        /// (2 and 3 were the Strider's repair and workbench, retired with it.)
        int RollBreachLoot(bool room)
        {
            int roll = rng.Next(100);
            int kind = roll < 40 ? 0 : roll < 80 ? 1 : 4;
            if (kind == 4 && !room)
                kind = 1;
            if (kind == 0 && !ExpandingOn)
                kind = 1;
            return kind;
        }

        public const float BreachLootReach = 46f;  // walk this close (plus your body) to a Breach room's loot to take it

        /// Host, every tick (the Expanding arena): a Breach room's loot (NodeKind.BreachLoot, its kind in Rule) is taken by the first
        /// player to walk up to it; an ambush springs then. The node is spent.
        void TickBreachLoot()
        {
            if (!IsHost || !ExpandingOn)
                return;
            for (int i = 0; i < Nodes.Count; i++)
            {
                var nd = Nodes[i];
                if (nd.Kind != NodeKind.BreachLoot || nd.Spent)
                    continue;
                Player taker = null;
                foreach (var p in Players.Values)
                    if (!p.Downed && p.Pos.CloserThan(nd.Pos, BreachLootReach + p.Def.BodyR))
                        taker = p;
                if (taker == null)
                    continue;
                nd.Spent = true;
                Nodes[i] = nd;
                ApplyBreachLoot(taker, nd.Pos, nd.Rule);
                BroadcastExpansion();
            }
        }

        /// The loot itself, for `p` (who took it), at `at`.
        void ApplyBreachLoot(Player p, V2 at, int kind)
        {
            switch (kind)
            {
                case 0:
                    DropVectorAt(at, BreachVectors);
                    break;
                case 1:
                    if (ExpandingOn)
                        foreach (int owner in LootOwners())  // (a full copy each: Coins.cs)
                            for (int left = BreachPickups; left > 0; left -= 5)
                                AddCoin(owner, Math.Min(5, left), at, 8f, 18f);
                    else
                        foreach (var q in Players.Values)
                        {
                            q.Vectors += BreachPickups;
                            q.Run.VectorsGot += BreachPickups;
                        }
                    break;
                default:
                    var ambush = AmbushPool();  // (the wave's own types: MysteryDoors.cs)
                    for (int i = 0; i < 2; i++)
                    {
                        var e = SpawnEnemyAt(ambush[rng.Next(ambush.Count)], at + new V2(i == 0 ? -20f : 20f, 0f), 0.6f, 0, true);
                        if (e != null)
                            e.Pos = e.Disp = ClampToArena(e.Pos, e.Radius);
                    }
                    break;
            }
            BroadcastFx(FxKind.Spark, at, new Rgba(1f, 0.71f, 0.28f), 30f, 0.5f, Sfx.Pick);
        }
    }
}
