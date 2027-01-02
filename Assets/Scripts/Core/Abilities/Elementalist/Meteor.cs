using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Elementalist's Meteor (1st ability; Docs/MeteorRework.md, "Big One"). Hold the key: the rock (ZoneKind.Meteor, `Zone.Held`)
    /// hangs over your cursor and grows (`Zone.Marched`, 0 to 1 over MeteorFull s), and its weight drags the light enemies near it in. Let go
    /// and it drops where it hangs, MeteorFall s later (MeteorHits): what it hits is cracked first (Brittle.cs), hurt, and thrown if it's light.
    ///   a tap     MeteorTapDmg in MeteorTapR px
    ///   full      MeteorFullDmg in MeteorFullR px (a straight line between the two); mastered, a full one leaves burning ground
    ///   you       walk at MeteorWalk of your speed while you hold it, and can still shoot, dodge and parry
    ///   it drops by itself after MeteorHoldMax s, or when you go down
    /// The press is an ordinary Msg.Ability; your own game (LocalMeteor) tells the host when the key comes up (Msg.AbilityUp). It casts on the
    /// key even with the aim picks on (AimPick.cs): the rock over your cursor is its own ghost. Look: Game/MeteorLook.cs.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef MeteorDef() => new AbilityDef
        {
            Id = AbilityId.Meteor, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 0,
            Name = "Meteor", Cooldown = 12f, Desc = "Hold: a meteor grows over your cursor and drags enemies in. Let go to drop it.",
            Capstone = "A full-grown one leaves burning ground for 3 s.",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef MeteorCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Meteor, MaxStacks = 2, Name = "Cataclysm", Desc = "Meteor hits 50% harder and 30% wider",
            Apply = s => { s.MeteorDmgMult += 0.5f; s.MeteorRadiusMult += 0.3f; } };

        public const float MeteorFull = 1.5f, MeteorHoldMax = 4f, MeteorFall = 0.3f, MeteorTap = 0.15f;  // s: to grow; held at the longest; falling; hung at the least
        public const float MeteorTapDmg = 90f, MeteorFullDmg = 300f, MeteorTapR = 80f, MeteorFullR = 170f;
        public const float MeteorWalk = 0.5f;
        public const float MeteorFollow = 520f, MeteorFollowFull = 240f;  // px/s it follows your cursor at, just called and full
        public const float MeteorPullPast = 50f, MeteorPull = 30f, MeteorPullFull = 130f, MeteorPullStop = 24f;  // px past its reach it drags from; px/s, just called and full; px off its middle they stop
        public const float MeteorShove = 35f, MeteorShoveFull = 80f, MeteorAir = 0.4f, MeteorAirFull = 0.75f;
        public const float MeteorBurnR = 100f, MeteorBurnTime = 3f, MeteorFxDur = 2.8f;

        /// How hard it hits (before your damage) and how far it reaches (before Cataclysm), `g` of the way grown.
        public static float MeteorDamage(float g) => MeteorTapDmg + (MeteorFullDmg - MeteorTapDmg) * g;
        public static float MeteorReach(float g) => MeteorTapR + (MeteorFullR - MeteorTapR) * g;

        /// The Meteor this player holds over their cursor, or null.
        public Zone HeldMeteor(int id)
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.Meteor && z.Held && z.Owner == id)
                    return z;
            return null;
        }

        // --- Host -------------------------------------------------------------------------------------------------------------

        /// The key went down.
        void CallMeteor(Player p, V2 target, bool cap)
        {
            var z = AddZone(ZoneKind.Meteor, p, target, MeteorTapR * p.Stats.MeteorRadiusMult, MeteorFall);
            z.Held = true;
            z.Embers = cap;
            z.DmgMult *= p.Stats.MeteorDmgMult;  // Cataclysm
            BroadcastSound(Sfx.MeteorGrow);
        }

        /// Every tick (TickZones): held, it follows the cursor, grows and drags them in. Falling, it only counts down.
        void TickMeteor(Zone z, float dt)
        {
            if (!z.Held)
                return;
            z.T = z.Duration;
            z.HeldT += dt;
            Player p;
            if (!Players.TryGetValue(z.Owner, out p) || p.Downed || z.HeldT >= MeteorHoldMax)
            {
                DropMeteor(z);
                return;
            }
            float was = z.Marched, g = z.Marched = Math.Min(1f, z.HeldT / MeteorFull);
            z.Radius = MeteorReach(g) * p.Stats.MeteorRadiusMult;
            if (g >= 1f && was < 1f)
                BroadcastSound(Sfx.MeteorFull);
            V2 want = MeteorSpot(p, p.AimAt);
            z.Pos += (want - z.Pos).LimitLength((MeteorFollow + (MeteorFollowFull - MeteorFollow) * g) * dt);
            float pull = (MeteorPull + (MeteorPullFull - MeteorPull) * g) * dt;
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e) || StaysDown(e) || Airborne(e) || !e.Pos.CloserThan(z.Pos, z.Radius + MeteorPullPast))
                    continue;
                V2 to = z.Pos - e.Pos;
                float left = to.Length - MeteorPullStop;
                if (left > 0f)
                    KnuckleCarry(e, e.Pos + to.LimitLength(Math.Min(pull, left)));  // (never through a wall)
            }
        }

        const float SpellRange = 420f;  // how far from you it can be held

        /// Where it's pulled to: the cursor, kept within the spell's reach of you.
        V2 MeteorSpot(Player p, V2 at) => ClampToArena(p.Pos + (at - p.Pos).LimitLength(SpellRange), 10f);

        /// Let go of: it comes down where it hangs. One only just called is seen for MeteorTap s first.
        void DropMeteor(Zone z)
        {
            z.Held = false;
            z.T = z.Duration = MeteorFall + Math.Max(0f, MeteorTap - z.HeldT);
            BroadcastSound(Sfx.MeteorDrop);
        }

        /// The key came up (Msg.AbilityUp; your own game says it straight).
        void HostAbilityUp(int id)
        {
            var z = HeldMeteor(id);
            if (z != null)
                DropMeteor(z);
        }

        public void OnAbilityUp(int peer) => HostAbilityUp(peer);

        /// It lands.
        void MeteorHits(Zone z)
        {
            float g = z.Marched, dmg = MeteorDamage(g) * z.DmgMult, air = MeteorAir + (MeteorAirFull - MeteorAir) * g, shove = MeteorShove + (MeteorShoveFull - MeteorShove) * g;
            foreach (var e in FoesInCircle(z.Pos, z.Radius, by: z.Owner))
            {
                Embrittle(e, z.Owner);  // earth: cracked first, so the blast lands harder (Brittle.cs)
                HurtEnemy(e, dmg, z.Owner);
                RockFrom(e, z.Pos, shove);
                if (e.Hp <= 0f || StaysDown(e))
                    continue;
                Launch(e, air);
                ShoveFrom(e, z.Pos, shove);
            }
            BroadcastFx(FxKind.Meteor, z.Pos, new V2(g, z.Owner), z.Def.Color, z.Radius, MeteorFxDur, Sfx.MeteorImpact);
            Player p;
            if (z.Embers && g >= 1f && Players.TryGetValue(z.Owner, out p))
            {
                var burn = AddZone(ZoneKind.BurningGround, p, z.Pos, MeteorBurnR, MeteorBurnTime);  // BurningGround.cs
                burn.DmgMult = z.DmgMult;
            }
        }

        // --- Your own game ----------------------------------------------------------------------------------------------------

        int metSlot = -1;  // the slot whose key you hold a Meteor with (-1: none)
        float metT;        // for so long

        /// You called one with this slot's key.
        void HoldMeteor(Player me, int slot)
        {
            metSlot = slot;
            metT = 0f;
            me.MetHeld = true;
        }

        /// Each tick before the ability keys: the key up (or it can't be held any longer) lets it go.
        void LocalMeteor(Player me, bool[] held, float dt)
        {
            if (metSlot >= 0)
            {
                metT += dt;
                if (!held[metSlot] || me.Downed || me.Slots[metSlot].Id != AbilityId.Meteor || metT >= MeteorHoldMax || State == MatchState.GameOver)
                {
                    metSlot = -1;
                    if (IsHost)
                        HostAbilityUp(MyId);
                    else
                        session.SendToHost(Proto.End(Proto.Begin(Msg.AbilityUp)));
                }
            }
            me.MetHeld = metSlot >= 0;
        }

        /// A bot keeps the key down until it's full, or lets go early with trouble coming or nobody left to drop it on.
        bool BotKeepsMeteor(Enemy target) => metSlot >= 0 && target != null && metT < MeteorFull + 0.1f && !(BotDanger > 1.5f && metT > 0.4f);
    }
}
