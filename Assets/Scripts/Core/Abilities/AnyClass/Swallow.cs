using System;
using System.Collections.Generic;

namespace Arena
{
    /// Swallow (the Devourer's legendary ability, a 2nd, 3rd or 4th key): its inhale, eating enemy shots, then spitting them back as one bile ball.
    /// Mastered: more damage per shot eaten.
    public partial class Game
    {
        /// Its entry (LateBossAbilities, LateLoot.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef SwallowDef() => new AbilityDef
        {
            Id = AbilityId.Swallow,
            Name = "Swallow", Cooldown = 14f,
            Desc = "Eat the enemy bullets ahead of you, then spit them back as one bile ball.",
            Capstone = "18 damage per bullet eaten.",
            Bot = b => b.BotDanger > 2f,
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef BileBallMinion() => new MinionDef { Name = "Bile Ball", Radius = 12f, Sides = 8, Color = new Rgba(0.78f, 0.88f, 0.35f), Move = MinionMove.Static };  // flown by DevourerLoot.cs

        public const float InhaleCardTime = 0.8f, InhaleCardReach = 200f, InhaleCardHalf = 0.61f, InhaleCardPer = 12f, InhaleCardPerMastered = 18f;
        public const float InhaleCardMin = 30f, InhaleCardMax = 360f, BileSpeed = 520f, BileRange = 420f, BileBurstR = 90f;

        class SwallowRun
        {
            public int Owner, Eaten;
            public float T;
            public bool Mastered;
            public Zone Cone;
        }

        readonly List<SwallowRun> swallows = new List<SwallowRun>();
        readonly List<int> swallowed = new List<int>();

        /// Cast (CastAbility): the inhale starts (a cone zone on you, Aim your aim, so every game draws it).
        void StartSwallow(Player p, bool mastered)
        {
            var cone = AddZone(ZoneKind.Swallow, p, p.Pos, InhaleCardReach, InhaleCardTime);
            cone.Follow = true;
            cone.Aim = p.Aim;
            swallows.Add(new SwallowRun { Owner = p.Id, T = InhaleCardTime, Mastered = mastered, Cone = cone });
            Sounds.Add(new SoundCue { Sfx = Sfx.Summon, Ally = p.Id != MyId });
        }

        /// Host, from TickLateLoot: each inhale eats the enemy shots in its cone; when it ends, it spits them back.
        void TickSwallows(float dt)
        {
            for (int i = swallows.Count - 1; i >= 0; i--)
            {
                var s = swallows[i];
                Player p;
                if (!Players.TryGetValue(s.Owner, out p))
                {
                    swallows.RemoveAt(i);
                    continue;
                }
                s.Cone.Aim = p.Aim;
                swallowed.Clear();
                foreach (var b in Bullets.Values)
                    if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Pos.CloserThan(p.Pos, InhaleCardReach + b.Radius)
                        && Math.Abs(MathX.WrapPi((b.Pos - p.Pos).Angle - p.Aim)) <= InhaleCardHalf)
                        swallowed.Add(b.Id);
                int shown = 0;
                foreach (int id in swallowed)
                {
                    Bullet b;
                    if (shown < 3 && Bullets.TryGetValue(id, out b))
                    {
                        BroadcastFx(FxKind.LootStreak, b.Pos, p.Pos + V2.FromAngle(p.Aim) * p.Def.BodyR, new Rgba(0.78f, 0.88f, 0.35f), 3f, 0.15f, Sfx.None);
                        shown++;
                    }
                    KillBullet(id);
                    s.Eaten++;
                }
                s.T -= dt;
                if (s.T > 0f)
                    continue;
                swallows.RemoveAt(i);
                s.Cone.T = 0f;
                float dmg = Math.Max(InhaleCardMin, Math.Min(InhaleCardMax, s.Eaten * (s.Mastered ? InhaleCardPerMastered : InhaleCardPer)));
                var ball = SpawnMinion(MinionKind.BileBall, p, p.Pos + V2.FromAngle(p.Aim) * (p.Def.BodyR + 8f), BileRange / BileSpeed);
                ball.Aim = p.Aim;
                ball.Power = dmg * p.Stats.DmgMult;
                ball.Scale = 1f + Math.Min(1.5f, s.Eaten / 12f);  // bigger the more it ate (replicated: the look)
                BroadcastFx(FxKind.Ring, ball.Pos, new Rgba(0.78f, 0.88f, 0.35f), 30f, 0.25f, Sfx.Explode);
            }
        }

        /// Host, each tick for a bile ball: on along its way; it bursts on the first enemy it touches, or where it runs out.
        /// True once it has burst (it's removed).
        bool MoveBileBall(Minion m, Player owner, float dt)
        {
            m.Pos += V2.FromAngle(m.Aim) * BileSpeed * dt;
            bool hit = false;
            foreach (var e in AllFoes(by: owner.Id))
                if (e.Pos.CloserThan(m.Pos, e.Radius + m.Def.Radius * m.Scale))
                {
                    hit = true;
                    break;
                }
            if (!hit && m.T > dt * 1.5f && InArena(m.Pos))
                return false;
            foreach (var e in FoesInCircle(m.Pos, BileBurstR, by: owner.Id))
                LateHurt(e, m.Power, owner.Id);
            BroadcastFx(FxKind.Boom, m.Pos, new Rgba(0.78f, 0.88f, 0.35f), BileBurstR, 0.4f, Sfx.BigExplode);
            return true;
        }

        bool InArena(V2 at) => ClampToArena(at, 1f).DistanceSq(at) < 1f;
    }
}
