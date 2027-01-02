using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Healer Ninja's Acupuncture Needles: Pincushion (picked from Docs/NeedlesRework.md), a chain of four presses, or Fire held:
    ///   - two throws, a needle from each hand at your cursor;
    ///   - a spinning leap that throws PinFanN more, shared out between the enemies and hurt allies ahead of you, nearest your cursor first;
    ///   - the palm thrust: every needle you have in an enemy is driven out through its back, PalmDmg each, shoving it and throwing it up (not Heavies and
    ///     bosses), and an ally with your needles in is healed PalmHeal.
    /// A needle (Defs.NeedleShot, Bullet.Medicine) hurts the enemy it hits and sticks in it, or sticks in the first hurt ally it touches and heals it
    /// NeedleHeal a second. Up to NeedleMax in one body; they all fall out NeedleTime after the last went in.
    /// The host plays it (Player.Pin, TickPincushion): a press starts a move, and it lands PinWind later. A press ahead of time counts for the next one; left
    /// alone for PinReset, the chain starts over. Every screen gets one FxKind.PinSwing a move, FxKind.NeedlePalm for the thrust, FxKind.NeedleBurst on every
    /// enemy it drives needles out of and FxKind.NeedleHeal on every ally (Game/Views/Models/NeedleMoves.cs). The Alt, the Straw Doll: StrawDoll.cs.
    /// Potent Dose (Stats.DoseMult) strengthens all of its healing, and the palm.
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef AcupunctureNeedlesDef() => new WeaponDef
        {
            Damage = 13f, FireInterval = 0.43f, Speed = 1300f, Life = 0.46f,
            Id = WeaponId.AcupunctureNeedles, Kit = Kit.Ninja, Role = Role.Healer, Choice = 0, Sound = Sfx.NeedleFlick,
            BotAlt = AcupunctureNeedlesBotAlt,
            Name = "Acupuncture Needles",
            Desc = "Primary Fire: Two needles and a leap that throws five more. They stick in enemies, and in hurt teammates to heal them. Then a palm thrust drives them all out: 6 damage each, or a 20 HP heal.\n\nAlternative Fire: Straw Doll: bind the enemies near your cursor to a doll and stab it. Giant needles drop on all of them: 3 x 16 damage, then 40 that throws them up. Heals the most hurt player for 25 (9 s cooldown).",
            ExtraDesc = "+1 needle on every throw",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef AcupunctureNeedlesCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.AcupunctureNeedles }, MaxStacks = 2, Name = "Potent Dose", Desc = "The Acupuncture Needles and the Straw Doll heal 30% more, and the palm thrust drives needles out 30% harder",
            Apply = s => { s.DoseMult += 0.3f; } };

        public const int PinRight = 0, PinLeft = 1, PinFan = 2, PinPalm = 3, PinSteps = 4, PinBroken = 4;  // the chain; a PinSwing's step: PinBroken takes the last one back (a parry)
        public static readonly float[] PinWind = { 0.11f, 0.11f, 0.17f, 0.35f };  // s from a move starting to its needles leaving the hand, or the palm striking
        static readonly float[] PinRest = { 0.1f, 0.105f, 0.265f, 0.5f };         // ... and from there until the next one may start
        public const float PinBaseInterval = 0.43f;  // the weapon's FireInterval these times are for
        public const float PinReset = 1.2f, PinSwingTail = 0.5f;
        public const int PinFanN = 5, NeedleMax = 5;
        public const float NeedleHeal = 3f, NeedleTime = 4f, PalmDmg = 6f, PalmHeal = 20f;
        public const float PalmTime = 0.45f, NeedleBurstTime = 0.95f, NeedleHealTime = 0.9f;  // how long the effects are seen
        const float PinFanMult = 6f / 8f, PinFanHalf = 0.7f, PinFanStep = 0.1f;  // a needle of the leap's against a thrown one; how far to either side it looks (radians); how far apart with nobody there
        const float PalmShove = 45f, PalmAir = 0.45f;
        public static readonly Rgba NeedleJade = new Rgba(0.3f, 0.95f, 0.6f), NeedleBlood = new Rgba(1f, 0.22f, 0.3f);

        /// How far a needle flies, and the palm reaches.
        public static float NeedleReach(Player p) => p.Weapon.Speed * p.Weapon.Life * p.Stats.ShotSpeedMult;

        float PinPace(Player p) => FireRate(p) * PinBaseInterval / p.Weapon.FireInterval;
        static float DosePower(Player p) => p.Stats.DmgMult * p.Stats.DoseMult;

        // --- The chain -------------------------------------------------------------------------------------------------------------

        /// Host, from TickPlayers with the weapon in hand and nothing in its way.
        void TickPincushion(Player p, float dt)
        {
            var n = p.Pin;
            if (p.Firing && !n.Held)
                n.Want = true;
            n.Held = p.Firing;
            if (n.Swing >= 0 && (n.Wind -= dt) <= 0.0001f)
                PinLands(p);
            n.Idle = n.Swing >= 0 ? 0f : n.Idle + dt;
            if (n.Idle > PinReset)
                n.Step = PinRight;
            if (p.ParryActive || State == MatchState.GameOver || DollOf(p) != null)
            {
                n.Want = false;
                return;
            }
            if (!p.Firing && !n.Want || n.Swing >= 0 || p.FireCd > 0f)
                return;
            n.Want = false;
            n.Swing = n.Step;
            n.Wind = PinWind[n.Step] / PinPace(p);
            BroadcastFx(FxKind.PinSwing, p.Pos, new V2(p.Id, n.Swing), NeedleJade, n.Wind, n.Wind + PinSwingTail, Sfx.None);
        }

        void PinLands(Player p)
        {
            var n = p.Pin;
            int step = n.Swing;
            n.Swing = -1;
            n.Step = (step + 1) % PinSteps;
            p.FireCd = PinRest[step] / PinPace(p);
            if (step == PinPalm)
                PalmThrust(p);
            else if (step == PinFan)
                ThrowFan(p);
            else
            {
                int count = 1 + ExtraShots(p);
                for (int i = 0; i < count; i++)
                    ThrowNeedle(p, Fanned(p.Aim, i, count, 0.08f), 1f);
                BroadcastSound(Sfx.NeedleFlick);
            }
        }

        void ThrowNeedle(Player p, float ang, float mult)
        {
            var w = p.Weapon;
            V2 dir = V2.FromAngle(ang);
            bool was = firingWeapon;
            firingWeapon = true;  // counted as the weapon's shots (accuracy, mods)
            var b = SpawnBullet(Defs.NeedleShot, p.Pos + dir * (p.Def.BodyR + 4f), dir * w.Speed, 0f, w.Life, w.Damage * mult * p.Stats.DmgMult, p.Id);
            b.Medicine = true;
            firingWeapon = was;
        }

        /// The leap: five at once, one after another to whoever is ahead of you; nobody there, fanned at your cursor.
        void ThrowFan(Player p)
        {
            int count = PinFanN + ExtraShots(p);
            float reach = NeedleReach(p) * 0.9f;
            var spots = new List<KeyValuePair<float, V2>>();  // (how far from your cursor, where)
            Action<V2, float> see = (at, r) =>
            {
                V2 rel = at - p.Pos;
                float d = rel.Length;
                if (d < reach + r && Math.Abs(MathX.WrapPi(rel.Angle - p.Aim)) < PinFanHalf + BodySlack(d, r))
                    spots.Add(new KeyValuePair<float, V2>(at.DistanceTo(p.AimAt), at));
            };
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e))
                    see(e.Pos, e.Radius);
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Hp < q.MaxHp)
                    see(q.Pos, q.Def.BodyR);
            spots.Sort((a, b) => a.Key.CompareTo(b.Key));
            int some = Math.Min(spots.Count, count);
            for (int i = 0; i < count; i++)
            {
                if (some == 0)
                {
                    ThrowNeedle(p, Fanned(p.Aim, i, count, PinFanStep), PinFanMult);
                    continue;
                }
                V2 to = spots[i % some].Value - p.Pos;
                ThrowNeedle(p, (to + to.Normalized().Orthogonal() * (3f * (i / some - (count - 1) / some * 0.5f))).Angle, PinFanMult);  // (side by side into the same body)
            }
            BroadcastSound(Sfx.NeedleFan);
        }

        /// The palm: every needle of yours that's in somebody within reach comes out.
        void PalmThrust(Player p)
        {
            float reach = NeedleReach(p);
            BroadcastFx(FxKind.NeedlePalm, p.Pos, new V2(p.Id, p.Aim), NeedleJade, reach, PalmTime, Sfx.NeedlePalm);
            foreach (var e in FoesInCircle(p.Pos, reach, by: p.Id))
            {
                if (!Targetable(e) || e.NeedlesIn == 0 || e.NeedleBy != p.Id)
                    continue;
                int n = e.NeedlesIn;
                e.NeedlesIn = 0;
                float dmg = PalmDmg * n * DosePower(p);
                BroadcastFx(FxKind.NeedleBurst, e.Pos, p.Pos, NeedleJade, n * 1000f + e.Radius, NeedleBurstTime, Sfx.None);  // (Radius: how many, and its body's)
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.NeedleShot, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                RockBack(e, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) * PalmShove);
                if (StaysDown(e) || e.Hp <= 0f)
                    continue;
                ShoveFrom(e, p.Pos, PalmShove, V2.FromAngle(p.Aim));
                Launch(e, PalmAir);
            }
            foreach (var q in Players.Values)
            {
                if (q.NeedleN == 0 || q.NeedleBy != p.Id || q.Downed || !q.Pos.WithinReach(p.Pos, reach + q.Def.BodyR))
                    continue;
                q.NeedleN = 0;
                q.NeedleT = 0f;
                NeedlesHeal(p, q, PalmHeal);
            }
        }

        void NeedlesHeal(Player p, Player q, float amount)
        {
            Heal(q, amount * DosePower(p), p);
            BroadcastFx(FxKind.NeedleHeal, q.Pos, new V2(q.Id, 0f), NeedleJade, q.Def.BodyR, NeedleHealTime, Sfx.NeedleHeal);
        }

        /// Parry: a move that hasn't landed yet never does. The chain keeps its place, and the needles stay in.
        void ResetPincushion(Player p)
        {
            var n = p.Pin;
            n.Want = false;
            p.FireCd = 0f;
            if (n.Swing < 0)
                return;
            n.Swing = -1;
            BroadcastFx(FxKind.PinSwing, p.Pos, new V2(p.Id, PinBroken), NeedleJade, 0f, 0.1f, Sfx.None);
        }

        /// Down, or put away: the chain at its start.
        static void ClearPincushion(Player p)
        {
            var n = p.Pin;
            n.Step = PinRight;
            n.Swing = -1;
            n.Want = false;
            n.Idle = 0f;
        }

        // --- Needles in somebody -------------------------------------------------------------------------------------------------------

        /// Host, in the shot loop: a needle touching a hurt teammate sticks in them. True when it is spent (else it may still hit an enemy).
        bool NeedleTouches(Bullet b)
        {
            foreach (var q in Players.Values)
            {
                float r = q.Def.BodyR + b.Radius;
                if (q.Id == b.Owner || q.Downed || q.Hp >= q.MaxHp || b.Pos.DistanceSq(q.Pos) >= r * r)
                    continue;
                var owner = PlayerOrNull(b.Owner);
                q.NeedleHps = NeedleHeal * (owner == null ? 1f : DosePower(owner));
                q.NeedleT = NeedleTime;
                q.NeedleBy = b.Owner;
                q.NeedleN = Math.Min(NeedleMax, q.NeedleN + 1);
                if (owner != null)
                    owner.Run.ShotsHit++;
                return true;
            }
            return false;
        }

        /// A needle in an enemy (OnBulletHit): it sticks.
        void NeedleHit(Bullet b, Enemy e)
        {
            if (!b.Medicine || e.Hp <= 0f)
                return;
            e.NeedlesIn = e.NeedlesIn > 0 && e.NeedleBy != b.Owner ? 1 : Math.Min(NeedleMax, e.NeedlesIn + 1);  // (another's are pushed out)
            e.NeedleT = NeedleTime;
            e.NeedleBy = b.Owner;
        }

        /// Host, every tick (TickNinjas): the needles in you heal until they fall out.
        void TickNeedlesInPlayer(Player p, float dt)
        {
            if (p.NeedleT <= 0f)
                return;
            p.NeedleT = p.Downed ? 0f : Math.Max(0f, p.NeedleT - dt);
            if (p.NeedleT > 0f)
                Heal(p, p.NeedleN * p.NeedleHps * dt, PlayerOrNull(p.NeedleBy));
            else
                p.NeedleN = 0;
        }

        /// Host, every tick for each enemy.
        void TickNeedlesIn(Enemy e, float dt)
        {
            if (e.NeedlesIn > 0 && (e.NeedleT -= dt) <= 0f)
                e.NeedlesIn = 0;
        }

        // --- Network: the player's Acupuncture Needles fields (SyncPlayer) ---

        void SyncNeedles(NetSync s, Player p)
        {
            s.Float(ref p.NeedleT);  // Acupuncture Needles in you
            s.Byte(ref p.NeedleN);
        }
    }

    /// Host: where one player is in the Pincushion (AcupunctureNeedles.cs).
    public class PinPlay
    {
        public int Step, Swing = -1;  // the chain's next move; the one being made (-1: none)
        public float Wind, Idle;      // until it lands; how long since the last one
        public bool Want, Held;
    }
}
