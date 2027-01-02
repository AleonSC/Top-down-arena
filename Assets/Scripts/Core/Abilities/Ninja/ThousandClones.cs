using System;
using System.Collections.Generic;

namespace Arena
{
    /// Thousand Clones (Tank Ninja's ultimate): clones stand all over the arena and enemies go for them. Each soaks bullets and bursts when killed;
    /// they last until then or the round's end. Mastered: more of them.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ThousandClonesDef() => new AbilityDef
        {
            Id = AbilityId.ThousandClones, Kit = Kit.Ninja, Role = Role.Tank, Choice = AbilityDef.Ult,
            Name = "Thousand Clones", Cooldown = 70f, Desc = "Twelve clones appear all over the map and draw every enemy.",
            Capstone = "Twenty clones.",
            Bot = b => b.Danger,
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef ShadowCloneMinion() => new MinionDef { Name = "Shadow Clone", Radius = 14f, Sides = 8, Color = new Rgba(0.45f, 0.42f, 0.6f), Move = MinionMove.Static, BlockRadius = 16f, BlockCapacity = 100f };  // Thousand Clones: soaks enemy shots, bursts when it breaks

        const int ThousandClonesCount = 12, ThousandClonesCapstone = 20;
        const float CloneBurst = 60f, CloneBurstRadius = 110f;
        const float CloneSpacing = 140f, CloneNinjaGap = 90f, CloneEdge = 60f;  // px between them at least, from you, and from the arena's edge

        void CastThousandClones(Player p, bool cap)
        {
            int n = cap ? ThousandClonesCapstone : ThousandClonesCount;
            foreach (var spot in CloneSpots(p, n))
                SpawnClone(p, spot, -1f, p.Stats.DmgMult);  // life -1: no timer, they last until killed or the round ends
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(MinionKind.ShadowClone).Color, 90f, 0.5f, Sfx.ThousandClonesCast);
        }

        /// Thousand Clones: n spots spread over the whole arena, kept apart from each other (the gap relaxes if the map
        /// is crowded) and off the walls and pillars.
        List<V2> CloneSpots(Player p, int n)
        {
            var spots = new List<V2>();
            for (int tries = 0; spots.Count < n && tries < 4000; tries++)
            {
                var c = PushOutOfSolids(new V2(Rand(ArenaMin.X + CloneEdge, ArenaMax.X - CloneEdge), Rand(ArenaMin.Y + CloneEdge, ArenaMax.Y - CloneEdge)), 20f);
                if (RoomsOn && !CurrentWorld.Areas[CurrentWorld.AreaAt(c)].Contains(c))
                    continue;  // (the Expanding map has gaps between its rooms)
                float gap = CloneSpacing - Math.Min(60f, tries / 60f);
                if (c.CloserThan(p.Pos, CloneNinjaGap))
                    continue;
                bool ok = true;
                foreach (var o in spots)
                    if (o.CloserThan(c, gap)) { ok = false; break; }
                if (ok)
                    spots.Add(c);
            }
            while (spots.Count < n)  // (a map too crowded to space them out: ring the rest around the Ninja)
                spots.Add(ClampToArena(p.Pos + RandDir() * 100f, 10f));
            return spots;
        }

        /// A Shadow Clone: enemies go for it. It soaks bullets, bursts when killed, and (life < 0) never times out
        /// (burst = damage multiplier).
        void SpawnClone(Player p, V2 pos, float life, float burst)
        {
            var m = SpawnMinion(MinionKind.ShadowClone, p, pos, life);
            m.Duration = Math.Max(0f, life);
            m.Power = burst;
            m.Aim = p.Aim;
        }

        /// Host, every tick (TickNinjas): the clones whose time is up burst.
        void BurstClones(float dt)
        {
            foreach (var m in clones)
            {
                if (m.Kind != MinionKind.ShadowClone || m.T < 0f || m.T > dt)
                    continue;
                Player owner;
                if (!Players.TryGetValue(m.Owner, out owner))
                    continue;
                foreach (var e in FoesInCircle(m.Pos, CloneBurstRadius, by: m.Owner))
                    HurtEnemy(e, CloneBurst * m.Power, m.Owner);
                BroadcastFx(FxKind.Boom, m.Pos, Kits.Get(MinionKind.ShadowClone).Color, CloneBurstRadius, 0.35f, Sfx.Explode);
            }
        }
    }
}
