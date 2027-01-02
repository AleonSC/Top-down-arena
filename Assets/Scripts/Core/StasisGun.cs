using System;

namespace Arena
{
    /// The Stasis Gun (Healer Engineer) and its Medic Bot. Fire, held: a field that holds enemies. Alt, Triage: the bot dashes to the most hurt ally
    /// and heals them. What the three robot weapons share: EngineerBots.cs (the robots), NinjaEngineerAlts.cs (their Alts).
    public partial class Game
    {
        /// Its entry (EngineerWeapons, Engineer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef StasisGunDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = 0.1f, Reach = StasisReach, BotRange = 250f,
            Id = WeaponId.StasisGun, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Healer, Choice = 0, Sound = Sfx.StasisShot,
            Range = (g, p, w, x) => StasisReach * p.Stats.ShotSpeedMult,
            BotAlt = StasisGunBotAlt,
            Name = "Stasis Gun",
            Desc = "Primary Fire: Summon a Medic Bot that shoots rivets and heals nearby allies. With the bot out, hold to freeze enemies in place at your cursor.\n\nAlternative Fire: Triage, the Medic Bot dashes to the most hurt ally near it, you included, and heals them 40 at once (8 s cooldown).",
            ExtraDesc = "the stasis field is 8 px wider",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef MedicBotMinion() => new MinionDef { Name = "Medic Bot", Radius = 19f, Sides = 6, Color = new Rgba(0.44f, 0.94f, 0.66f), Move = MinionMove.Static, Speed = 150f,
            Interval = 0.4f, Damage = 9f, Range = 330f, HealRate = 9f };

        public const float TriageCd = 8f, TriageReach = 500f, TriageHeal = 40f, TriageSpeed = 1400f;
        public const float MedicBotHp = 420f;
        public const float MedicBotTaunt = 150f;
        public const float MedicBotHealR = 110f;
        const float StasisPulseEvery = 0.45f;  // the Stasis Gun's hum (HeldCue, SoldierCallings.cs)
        public const float StasisReach = 300f, StasisRadius = 60f, StasisGrow = 8f, StasisHold = 0.15f, StasisBossSlow = 0.5f;

        /// Triage when someone near its robot is under 60%.
        static bool StasisGunBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f ? null : g.NeReadyBot(v.Me);
            var q = bot != null ? g.NeTriagePick(bot.Pos) : null;
            return g.Tap(q != null && q.Hp < q.MaxHp * 0.6f, 1f);
        }

        /// The player's stasis field, or null.
        Zone StasisOf(Player p)
        {
            foreach (var z in Zones.Values)
                if (z.Owner == p.Id && z.Kind == ZoneKind.Stasis)
                    return z;
            return null;
        }

        public float StasisRadiusOf(Player p) => (StasisRadius + StasisGrow * ExtraShots(p)) * AreaMult(p);

        /// The Stasis Gun held: its field sits at the cursor (up to StasisReach away), holding and hurting the enemies in it.
        void HoldStasis(Player p, float dt)
        {
            V2 at = ClampToArena(p.Pos + (p.AimAt - p.Pos).LimitLength(StasisReach * p.Stats.ShotSpeedMult), 10f);
            var z = StasisOf(p);
            float r = StasisRadiusOf(p);
            if (z == null)
            {
                z = AddZone(ZoneKind.Stasis, p, at, r, 100000f);
                BroadcastFx(FxKind.Ring, at, z.Def.Color, r, 0.3f, Sfx.Freeze);
                HeldCue(p, p.Weapon.Sound, 0f, silent: true);  // (its hum starts a pulse after the Freeze)
            }
            else
                HeldCue(p, p.Weapon.Sound, StasisPulseEvery);  // its icy hum, pulsing while held (GunWeaponSoundBank.cs; the field's first moment has Freeze)
            z.Pos = at;
            z.Radius = r;
            z.T = 100000f;
            float dps = p.Weapon.Damage * p.Stats.DmgMult;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (e.Pos.FartherThan(at, r + e.Radius * 0.5f))
                    continue;
                HurtEnemy(e, dps * dt, p.Id);
                if (Heavy(e))
                    Slow(e, StasisHold, StasisBossSlow);
                else
                {
                    e.FrozenT = Math.Max(e.FrozenT, StasisHold);
                    e.KnockLeft = V2.Zero;  // held: no sliding out
                }
            }
        }

        void EndStasis(Player p)
        {
            var z = StasisOf(p);
            if (z != null)
                Zones.Remove(z.Id);
        }
    }
}
