using System;
using System.Collections.Generic;

namespace Arena
{
    /// Decoy Dummy, the Healer Soldier's 4th choice (`AbilityId.DecoyDummy`, `AbilityDef.Fourth`: the lobby's 4th ability key): the "Wobbler", a round-
    /// bottomed inflatable soldier (Docs/HealerSoldierRework.md). Three charges, DecoyCooldown each; each puts one down DecoyAhead in front of you, and
    /// you hop back from it (LocalDecoyHop):
    ///   a `ZoneKind.DecoyDummy` zone: Pos where it stands, Aim the way you faced, BlockHp its health and SoakMax its full health (replicated as
    ///     GuardFrac), TickT its contact timer;
    ///   it is pressed down after DecoyFly s and springs up over DecoyInflate s; from then on (DecoyUp) every regular enemy within DecoyPull
    ///     runs to it (DecoyTarget and Enemy.Lured, from TickEnemies and MoveEnemy), holds its fire and beats it; not the heavy ones, mini-bosses or bosses;
    ///   their bodies wear it, one blow every DecoyContactEvery s, and can't walk through it (DecoyContact); each blow tips it over and it swings back:
    ///     DecoySwingBack s later it bonks whoever did it (BonkDecoy): DecoyBonkDamage, DecoyShove px, DecoyStun s;
    ///   enemy shots that touch it stop there and wear it (DecoyStops, from the enemy-bullet loop in Combat.cs); your team's pass;
    ///   at 0 it pops (PopDecoy), after DecoyLife s, a 4th one (DecoyMax per player) or the wave's end it deflates (FoldDecoy): nothing to anyone.
    /// Health: DecoyHp + DecoyHpPerWave a wave. Mastered: DecoyHpMastered times the health, and it bonks for DecoyBonkMastered.
    /// Its Rare card Double-Ply adds Stats.DecoyHpMult. FxKind.DecoyHit is a blow or a shot landing on it, DecoyBonk its answer, DecoyPop the pop and
    /// DecoyFold the deflate (Game/DecoyDummyLook.cs draws them and the dummy; Game/Views/Models/WobblerMoves.cs your own move).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef DecoyDummyDef() => new AbilityDef
        {
            Id = AbilityId.DecoyDummy, Kit = Kit.Soldier, Role = Role.Healer, Choice = AbilityDef.Fourth, ExtraCharges = DecoyCharges - 1,  // the lobby's 4th choice (DecoyDummy.cs)
            Name = "Decoy Dummy", Cooldown = DecoyCooldown, Desc = "Put down an inflatable soldier. Enemies near it run over and beat it up, and it swings back at them.",
            Capstone = "Dummies have 50% more health and hit back twice as hard.",
            Bot = b => b.Danger || b.NearEnemies >= 3,
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef DecoyDummyCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.DecoyDummy, MaxStacks = 2, Name = "Double-Ply", Desc = "Decoy Dummy has 50% more health",
            Apply = s => s.DecoyHpMult += 0.5f };

        public const float DecoyCooldown = 8f, DecoyAhead = 36f, DecoyR = 16f;
        public const float DecoyHp = 80f, DecoyHpPerWave = 8f, DecoyHpMastered = 1.5f;
        public const float DecoyFly = 0.28f, DecoyInflate = 0.18f, DecoyLife = 12f;
        public const float DecoyPull = 240f, DecoyRush = 1.35f, DecoyContactEvery = 0.5f;
        public const float DecoySwingBack = 0.42f, DecoyBonkDamage = 15f, DecoyBonkMastered = 30f, DecoyShove = 30f, DecoyStun = 0.4f;
        const float DecoyHop = 44f;  // how far you hop back from it
        public const int DecoyMax = 3, DecoyCharges = 3;

        /// Seconds since this dummy was put down.
        public static float DecoyAge(Zone z) => z.Duration - z.T;

        /// Is it up (puffed up), drawing enemies and taking shots?
        public static bool DecoyUp(Zone z) => z.Kind == ZoneKind.DecoyDummy && z.T > 0f && DecoyAge(z) >= DecoyFly + DecoyInflate;

        /// Its full health for one put down on this wave.
        public static float DecoyHealth(int wave, bool mastered) => (DecoyHp + DecoyHpPerWave * Math.Max(0, wave - 1)) * (mastered ? DecoyHpMastered : 1f);

        /// Its health left, 0-1 (the host's own numbers, or the snapshot's GuardFrac on a client).
        public float DecoyFrac(Zone z) => IsHost && z.SoakMax > 0f ? Math.Max(0f, z.BlockHp / z.SoakMax) : z.GuardFrac;

        /// This player's dummies standing, oldest first.
        public List<Zone> DecoysOf(int owner)
        {
            var list = new List<Zone>();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.DecoyDummy && z.Owner == owner && z.T > 0f)
                    list.Add(z);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        /// Host: one blow's answer, on its way.
        struct DecoySwing { public int Zone, Foe; public float T; }
        readonly List<DecoySwing> decoySwings = new List<DecoySwing>();

        void CastDecoy(Player p, bool cap)
        {
            var mine = DecoysOf(p.Id);
            for (int i = 0; i <= mine.Count - DecoyMax; i++)
                FoldDecoy(mine[i]);  // a 4th deflates the oldest
            V2 at = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * DecoyAhead, DecoyR);
            if (LayoutOn)
                at = PushOutOfSolids(at, DecoyR);
            var z = AddZone(ZoneKind.DecoyDummy, p, at, DecoyR, DecoyFly + DecoyInflate + DecoyLife);
            z.Aim = p.Aim;
            z.SoakMax = z.BlockHp = DecoyHealth(Wave, cap) * p.Stats.DecoyHpMult;
            z.GuardFrac = 1f;
            z.Bonk = cap ? DecoyBonkMastered : DecoyBonkDamage;
        }

        float decoyHopT = -1f;  // your own game: s till you hop back from the one you're putting down
        V2 decoyHopDir;

        /// Your own game, each frame (LocalControl): the hop back once it's pressed down.
        void LocalDecoyHop(Player me, float dt)
        {
            if (decoyHopT < 0f)
                return;
            decoyHopT -= dt;
            if (decoyHopT >= 0f || me.Downed)
                return;
            StartKnock(decoyHopDir, DecoyHop);
        }

        /// Deflates a dummy without a blast (FxKind.DecoyFold); it goes at the end of this tick.
        void FoldDecoy(Zone z)
        {
            if (z.T <= 0f)
                return;
            BroadcastFx(FxKind.DecoyFold, z.Pos, z.Pos + V2.FromAngle(z.Aim), Kits.Get(ZoneKind.DecoyDummy).Color, DecoyFrac(z), 0.6f, Sfx.None);
            z.T = 0f;
        }

        /// Host, as the wave is cleared: every dummy deflates.
        void FoldAllDecoys()
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.DecoyDummy)
                    FoldDecoy(z);
        }

        /// Beaten flat: it bursts.
        void PopDecoy(Zone z)
        {
            if (z.T <= 0f)
                return;
            BroadcastFx(FxKind.DecoyPop, z.Pos, z.Pos + V2.FromAngle(z.Aim), Kits.Get(ZoneKind.DecoyDummy).Color, 50f, 1.1f, Sfx.None);  // (its pop plays on each screen)
            z.T = 0f;  // gone at the end of this tick
        }

        /// It swings back into whoever hit it.
        void BonkDecoy(Zone z, int foe)
        {
            Enemy e;
            if (!Enemies.TryGetValue(foe, out e) || !Targetable(e) || e.Pos.FartherThan(z.Pos, DecoyR + e.Radius + 30f))
                return;
            BroadcastFx(FxKind.DecoyBonk, e.Pos, z.Pos, Kits.Get(ZoneKind.DecoyDummy).Color, e.Radius, 0.4f, Sfx.DecoyBonk);
            PushFoeFrom(e, z.Pos, DecoyShove, V2.FromAngle(z.Aim));  // slides (Knock.cs)
            Stun(e, DecoyStun);
            HurtEnemy(e, z.Bonk * z.DmgMult, z.Owner);
        }

        /// Wears a standing dummy (a shot or a blow); at 0 it pops.
        void WearDecoy(Zone z, float dmg, V2 at)
        {
            z.BlockHp -= dmg;
            z.GuardFrac = Math.Max(0f, z.BlockHp / Math.Max(1f, z.SoakMax));
            BroadcastFx(FxKind.DecoyHit, at, z.Pos + V2.FromAngle(z.Aim), Kits.Get(ZoneKind.DecoyDummy).Color, 0f, 0.25f, Sfx.None);
            if (z.BlockHp <= 0f)
                PopDecoy(z);
        }

        /// Host, every tick, for each dummy (TickZones): its contact timer, the blows it still has to answer, and it deflates as its time runs out or the fight ends.
        void TickDecoy(Zone z, float dt)
        {
            z.TickT = Math.Max(0f, z.TickT - dt);
            for (int i = decoySwings.Count - 1; i >= 0; i--)
            {
                var w = decoySwings[i];
                if (w.Zone != z.Id)
                    continue;
                w.T -= dt;
                decoySwings[i] = w;
                if (w.T > 0f)
                    continue;
                decoySwings.RemoveAt(i);
                BonkDecoy(z, w.Foe);
            }
            if (!Battle || z.T <= dt * 1.5f)
                FoldDecoy(z);
        }

        /// Host, from the enemy-bullet loop in Combat.cs: does a dummy stop this shot? It wears it by what it would have hit for.
        bool DecoyStops(Bullet b)
        {
            foreach (var z in Zones.Values)
            {
                if (!DecoyUp(z) || b.Pos.FartherThan(z.Pos, DecoyR + b.Radius))
                    continue;
                WearDecoy(z, b.Dmg * EnemyDamageScale(Math.Max(1, Wave)), b.Pos);
                return true;
            }
            return false;
        }

        /// Does this enemy fall for one? Not the heavy ones, mini-bosses and bosses, nor what can't walk or stands for a player.
        public static bool DecoyFools(Enemy e) => !StaysDown(e) && !e.Def.Mini && !IsPlanted(e.Type) && e.Stand == null;

        /// Host, from TickEnemies: where an enemy goes when a dummy draws it (the nearest one up within DecoyPull); `e.Lured` says so.
        V2 DecoyTarget(Enemy e, V2 tpos)
        {
            e.Lured = false;
            if (!DecoyFools(e))
                return tpos;
            Zone best = null;
            float bestD = DecoyPull * DecoyPull;
            foreach (var z in Zones.Values)
            {
                if (!DecoyUp(z))
                    continue;
                float d = z.Pos.DistanceSq(e.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = z;
                }
            }
            e.Lured = best != null;
            return best != null ? best.Pos : tpos;
        }

        /// Host, from TickEnemies: a regular enemy's body against a dummy beats it (every DecoyContactEvery s, answered: BonkDecoy) and stays outside it.
        void DecoyContact(Enemy e, float contact)
        {
            foreach (var z in Zones.Values)
            {
                if (!DecoyUp(z))
                    continue;
                V2 d = e.Pos - z.Pos;
                float reach = DecoyR + e.Radius;
                if (d.LengthSq >= reach * reach)
                    continue;
                e.Pos = ClampToArena(z.Pos + (d.LengthSq > 0.01f ? d.Normalized() : V2.FromAngle(z.Aim)) * reach, e.Radius);
                if (z.TickT <= 0f && contact > 0f)
                {
                    z.TickT = DecoyContactEvery;
                    WearDecoy(z, contact * EnemyDamageScale(Math.Max(1, Wave)), z.Pos + d.Normalized() * DecoyR);
                    if (z.T > 0f && !e.Def.Mini && e.Stand == null)
                        decoySwings.Add(new DecoySwing { Zone = z.Id, Foe = e.Id, T = DecoySwingBack });
                }
            }
        }
    }
}
