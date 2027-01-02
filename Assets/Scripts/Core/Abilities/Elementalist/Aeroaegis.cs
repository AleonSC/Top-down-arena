using System;

namespace Arena
{
    /// The Elementalist tank's Aeroaegis (once Arcane Aegis): a small wind vortex around the player the caster's cursor is
    /// nearest to (the caster too). Enemies can't walk into it, they are pressed out to its rim and swept round it; bullets
    /// that touch it are still reflected (Combat.cs). Player.AegisT is replicated, so every screen draws it on the right
    /// player (Docs/AeroaegisRework.md: Game/AeroaegisFxLook.cs in the 3D view, else Game/AeroaegisLook.cs).
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef AeroaegisDef() => new AbilityDef
        {
            Id = AbilityId.Aeroaegis, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 0,
            Name = "Aeroaegis", Cooldown = 11f, Desc = "A wind vortex wraps a player: enemies can't enter and bullets reflect back.",
            Capstone = "Lasts 4.5 s and reflects bullets for double damage.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef AeroaegisCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Aeroaegis, MaxStacks = 2, Name = "Eye of the Storm", Desc = "Aeroaegis's vortex lasts 1.5 s longer and the bullets it reflects hit 50% harder",
            Apply = s => { s.AegisBonusTime += 1.5f; s.AegisReflectBonus += 0.5f; } };

        const float AegisTime = 3f, AegisTimeMastered = 4.5f;
        const float AegisCapacity = 300f;  // the damage that breaks it
        public const float AegisRadius = 56f;
        const float AegisWhirlEvery = 0.5f;  // the storm's sound, spaced so its 0.75 s takes run together
        const float AegisSweep = 2.4f;  // radians a second an enemy slides round the rim

        /// Who the vortex goes to: the standing player nearest `cursor`, the caster if no one else is closer.
        Player AegisTarget(Player caster, V2 cursor)
        {
            Player best = caster;
            float bestD = caster.Pos.DistanceTo(cursor);
            foreach (var o in Players.Values)
            {
                if (o == caster || o.Downed)
                    continue;
                float d = o.Pos.DistanceTo(cursor);
                if (d < bestD)
                {
                    best = o;
                    bestD = d;
                }
            }
            return best;
        }

        /// Enemies can't be inside a vortex: anything that is (at the cast, or pressed in) is moved to its rim and slid round it.
        void KeepOutOfAegis(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.AegisT <= 0f || p.Downed)
                    continue;
                foreach (var e in Enemies.Values)
                {
                    if (e.SpawnT > 0f)
                        continue;
                    float lim = AegisRadius + e.Radius;
                    V2 off = e.Pos - p.Pos;
                    float d = off.Length;
                    if (d >= lim)
                        continue;
                    float a = d > 0.01f ? (float)Math.Atan2(off.Y, off.X) : (e.Id % 7) * 0.9f;
                    a += (e.Id % 2 == 0 ? 1f : -1f) * AegisSweep * dt;
                    e.Pos = ClampToArena(p.Pos + V2.FromAngle(a) * lim, e.Radius);
                }
            }
        }

        /// The cast (inside BeginCast/EndCast).
        void CastAeroaegis(Player p, V2 target, bool cap, float pw)
        {
            var s = p.Stats;
            var ward = AegisTarget(p, target);
            ward.AegisT = (cap ? AegisTimeMastered : AegisTime) + s.AegisBonusTime;  // Eye of the Storm
            ward.AegisHp = AegisCapacity * pw;
            ward.AegisReflectMult = pw * (cap ? 2f : 1f) * (1f + s.AegisReflectBonus);
            KeepOutOfAegis(0f);  // enemies already inside are put out at the rim
            BroadcastFx(FxKind.AeroaegisCast, ward.Pos, new V2(ward.Id + (cap ? 0.5f : 0f), ward.AegisT), AegisInk, AegisRadius + 70f, 0.5f, Sfx.AeroaegisCast);
            HeldCue(ward, Sfx.AeroaegisWhirl, AegisWhirlEvery, silent: true);
        }

        static readonly Rgba AegisInk = new Rgba(0.84f, 1f, 0.97f);

        /// Host, each step: its time runs, with its roar, and it lifts off.
        void TickAegis(Player p, float dt)
        {
            if (p.AegisT <= 0f)
                return;
            p.AegisT = Math.Max(0f, p.AegisT - dt);
            if (p.Downed)
                return;
            if (p.AegisT > 0f)
                HeldCue(p, Sfx.AeroaegisWhirl, AegisWhirlEvery);
            else
                BroadcastSound(Sfx.AeroaegisLift);
        }

        /// A shot met p's storm (Combat.cs): it goes straight back, and wears the storm down.
        void AegisTurns(Player p, Bullet b)
        {
            reflects.Add(new Bullet { Pos = b.Pos, Vel = b.Vel, Owner = p.Id, Dmg = p.AegisReflectMult, Kind = Defs.ArcaneShot });
            BroadcastFx(FxKind.AeroaegisTurn, b.Pos, new V2(p.Id, (-b.Vel).Angle), AegisInk, p.AegisReflectMult, 0.3f, Sfx.AeroaegisTurn);
            p.AegisHp -= BlockerWear(b);
            if (p.AegisHp > 0f)
                return;
            p.AegisT = 0f;
            BroadcastSound(Sfx.AeroaegisLift);
        }
    }
}
