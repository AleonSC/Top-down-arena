using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Healer Hemomancer's Transfusion Darts: Thirsty Darts (picked from Docs/TransfusionDartsRework.md), a chain of four presses, or Fire held:
    ///   - a pair of empty glass darts off the right hand, a pair off the left, at your cursor;
    ///   - a low run-up that throws DartBunch more out of both, shared out between the enemies ahead of you, nearest your cursor first (your cursor on a hurt
    ///     ally: all of them to that ally);
    ///   - the tear: every dart that stuck comes out, TearDmg each, dragging who it was in toward you, and up into a ring over the crowd. A moment later they
    ///     all dive: one in three into the most hurt player near you (DiveHeal each), the rest into the enemies under the ring (DiveDmg each), throwing them up.
    /// A dart (Defs.TransfuseShot) hurts the enemy it hits, gives you TransfuseSteal back and sticks in it, filling with what it drinks; or it heals the first
    /// hurt ally it touches by TransfuseHeal for TransfuseCost of your health, and sticks in them. They fall out after DartTime; one whose enemy dies lies where
    /// that enemy was, and still comes when you tear them out.
    /// The host plays it (Player.Thirst, TickThirstyDarts): a press starts a move, and it lands DartWind later. A press ahead of time counts for the next one;
    /// left alone for DartReset, or with nothing stuck to tear out, the chain starts over. Every screen gets one FxKind.DartSwing a move, FxKind.DartIn for
    /// each dart that sticks, FxKind.DartTear for the ring and FxKind.DartDive for each dart in it, FxKind.DartLand where they come down and FxKind.DartHeal
    /// (Game/Views/Models/DartMoves.cs). The Alt, Full Draw: FullDraw.cs. Generous Blood (Stats.TransfuseMult) strengthens all of the healing.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef TransfusionDartsDef() => new WeaponDef
        {
            Damage = 9f, FireInterval = DartBaseInterval, Speed = 1500f, Life = 0.45f,
            Id = WeaponId.TransfusionDarts, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 0, Sound = Sfx.DartThrow,
            BotAlt = TransfusionDartsBotAlt,
            Name = "Transfusion Darts",
            Desc = "Primary Fire: Two pairs of empty darts, then five at a run. They stick in enemies and drink, or heal a hurt ally for more than they cost you. Then you tear them all out: they ring overhead and dive back down, a third of them into the most hurt player (8 HP each), the rest into the enemies.\n\nAlternative Fire: Full Draw: dash in and drive a giant syringe into the enemy near your cursor for 20, drink 20 from it and from everyone close by, then kick off it and ram it all out in a cone: 55 damage that throws them up, and a 30 HP heal for the most hurt player (9 s cooldown).",
            ExtraDesc = "+1 dart on every throw",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef TransfusionDartsCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TransfusionDarts }, MaxStacks = 2, Name = "Generous Blood", Desc = "The Transfusion Darts and Full Draw heal 30% more, for the same cost",
            Apply = s => { s.TransfuseMult += 0.3f; } };

        public const float TransfuseCost = 0.03f, TransfuseHeal = 20f, TransfuseSteal = 0.5f;  // a dart gives an ally a lot, costs you a little (a share of your max health); each enemy hit steals a sliver

        public const int DartRight = 0, DartLeft = 1, DartRun = 2, DartRip = 3, DartSteps = 4, DartBroken = 4;  // the chain; a DartSwing's step: DartBroken takes the last one back (a parry)
        public static readonly float[] DartWind = { 0.12f, 0.12f, 0.185f, 0.26f };  // s from a move starting to its darts leaving the hands, or being torn out
        static readonly float[] DartRest = { 0.11f, 0.06f, 0.255f, 1f };            // ... and from there until the next one may start
        public const float DartBaseInterval = 0.5f;  // the weapon's FireInterval these times are for
        public const float DartReset = 1.5f, DartSwingTail = 0.5f;
        public const int DartPair = 2, DartBunch = 5, DartMost = 24;
        public const float DartTime = 4f, TearDmg = 2f, DiveDmg = 4f, DiveHeal = 8f;
        public const float DartDiveAt = 0.3f, DartLandAt = 0.41f;  // s after the tear: the ring comes down, and is down
        public const float DartRingHigh = 92f, DartDiveTail = 0.5f, DartLandTime = 1.15f, DartHealTime = 0.9f;  // the ring's height, px; how long the effects are seen
        const float DartCrowd = 130f, DartHealReach = 600f, DartPull = 16f, DartShove = 42f, DartTearAir = 0.18f, DartAir = 0.46f;
        const float DartBunchHalf = 0.7f, DartOnAlly = 60f;  // how far to either side the run-up looks (radians); your cursor this near a hurt ally is on them
        public static readonly Rgba DartRed = new Rgba(0.84f, 0.04f, 0.1f);

        /// How far a dart flies.
        public static float DartReach(Player p) => p.Weapon.Speed * p.Weapon.Life * p.Stats.ShotSpeedMult;

        float DartPace(Player p) => FireRate(p) * DartBaseInterval / p.Weapon.FireInterval;

        // --- The chain -------------------------------------------------------------------------------------------------------------

        /// Host, from TickPlayers with the weapon in hand and nothing in its way.
        void TickThirstyDarts(Player p, float dt)
        {
            var n = p.Thirst;
            if (p.Firing && !n.Held)
                n.Want = true;
            n.Held = p.Firing;
            if (n.Swing >= 0 && (n.Wind -= dt) <= 0.0001f)
                DartLands(p);
            n.Idle = n.Swing >= 0 ? 0f : n.Idle + dt;
            if (n.Idle > DartReset)
                n.Step = DartRight;
            if (p.ParryActive || State == MatchState.GameOver || DrawOf(p) != null)
            {
                n.Want = false;
                return;
            }
            if (!p.Firing && !n.Want || n.Swing >= 0 || p.FireCd > 0f)
                return;
            if (n.Step == DartRip && n.In.Count == 0 && !DartFlying(p))
                n.Step = DartRight;  // (nothing stuck in anybody: nothing to tear out)
            n.Want = false;
            n.Swing = n.Step;
            n.Wind = DartWind[n.Step] / DartPace(p);
            BroadcastFx(FxKind.DartSwing, p.Pos, new V2(p.Id, n.Swing), DartRed, n.Wind, n.Wind + DartSwingTail, Sfx.None);
        }

        bool DartFlying(Player p)
        {
            foreach (var b in Bullets.Values)
                if (b.Kind == Defs.TransfuseShot && b.Owner == p.Id)
                    return true;
            return false;
        }

        void DartLands(Player p)
        {
            var n = p.Thirst;
            int step = n.Swing;
            n.Swing = -1;
            n.Step = (step + 1) % DartSteps;
            p.FireCd = DartRest[step] / DartPace(p);
            if (step == DartRip)
                TearDarts(p);
            else if (step == DartRun)
                ThrowBunch(p);
            else
            {
                int count = DartPair + ExtraShots(p);
                for (int i = 0; i < count; i++)
                    ThrowDart(p, Fanned(p.Aim, i, count, 0.05f), p.Weapon.Damage * p.Stats.DmgMult);
                BroadcastSound(Sfx.DartThrow);
            }
        }

        void ThrowDart(Player p, float ang, float dmg)
        {
            var w = p.Weapon;
            V2 dir = V2.FromAngle(ang);
            bool was = firingWeapon;
            firingWeapon = true;  // counted as the weapon's shots (accuracy, mods)
            var b = SpawnBullet(Defs.TransfuseShot, p.Pos + dir * (p.Def.BodyR + 4f), dir * w.Speed, 0f, w.Life, dmg, p.Id);
            b.HealAlly = TransfuseHeal * 9f / w.Damage * p.Stats.TransfuseMult;  // (HealAllyHit scales it by Dmg / 9; the dart costs you TransfuseCost when it heals)
            firingWeapon = was;
        }

        /// The run-up: out of both hands at once, one after another to whoever is ahead of you; nobody there, fanned at your cursor.
        void ThrowBunch(Player p)
        {
            int count = DartBunch + ExtraShots(p);
            float reach = DartReach(p) * 0.9f, dmg = p.Weapon.Damage * p.Stats.DmgMult;
            var spots = new List<KeyValuePair<float, V2>>();  // (how far from your cursor, where)
            Player mate = null;
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Hp < q.MaxHp && q.Pos.CloserThan(p.AimAt, DartOnAlly) && q.Pos.CloserThan(p.Pos, reach) && (mate == null || q.Pos.DistanceSq(p.AimAt) < mate.Pos.DistanceSq(p.AimAt)))
                    mate = q;
            if (mate != null)
                spots.Add(new KeyValuePair<float, V2>(0f, mate.Pos));
            else
                foreach (var e in AllFoes(by: p.Id))
                {
                    V2 rel = e.Pos - p.Pos;
                    float d = rel.Length;
                    if (Targetable(e) && d < reach + e.Radius && Math.Abs(MathX.WrapPi(rel.Angle - p.Aim)) < DartBunchHalf + BodySlack(d, e.Radius))
                        spots.Add(new KeyValuePair<float, V2>(e.Pos.DistanceTo(p.AimAt), e.Pos));
                }
            spots.Sort((a, b) => a.Key.CompareTo(b.Key));
            int some = Math.Min(spots.Count, count);
            for (int i = 0; i < count; i++)
            {
                if (some == 0)
                {
                    ThrowDart(p, Fanned(p.Aim, i, count, 0.1f), dmg);
                    continue;
                }
                V2 to = spots[i % some].Value - p.Pos;
                ThrowDart(p, (to + to.Normalized().Orthogonal() * (4f * (i / some - (count - 1) / some * 0.5f))).Angle, dmg);  // (side by side into the same body)
            }
            BroadcastSound(Sfx.DartVolley);
        }

        /// The tear: every dart of yours that's in somebody comes out and up, and is on its way down again.
        void TearDarts(Player p)
        {
            var n = p.Thirst;
            if (n.In.Count == 0)
                return;
            float pace = DartPace(p);
            V2 mid = V2.Zero, all = V2.Zero;
            int bled = 0;
            var from = new List<Enemy>();
            foreach (var d in n.In)
            {
                all += d.At;
                Enemy e;
                if (d.Given)
                    continue;
                mid += d.At;
                bled++;
                if (TryFoe(d.On, out e) && Targetable(e) && e.Hp > 0f && !from.Contains(e))
                    from.Add(e);
            }
            mid = bled > 0 ? mid / bled : all / n.In.Count;
            BroadcastFx(FxKind.DartTear, mid, new V2(p.Id, n.In.Count), DartRed, pace, DartLandAt / pace + DartDiveTail, Sfx.DartTear);
            foreach (var e in from)
            {
                int k = 0;
                foreach (var d in n.In)
                    if (d.On == e.Id && !d.Given)
                        k++;
                float dmg = TearDmg * k * p.Stats.DmgMult;
                V2 home = AwayFrom(p.Pos, e.Pos, V2.FromAngle(p.Aim) * -1f);
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.TransfuseShot, home);
                if (StaysDown(e) || e.Hp <= 0f)
                {
                    RockBack(e, home * DartPull);
                    continue;
                }
                KnockEnemy(e, home * DartPull);
                Launch(e, DartTearAir);
            }

            // whom they come down on: one in three into the most hurt of you, the rest into whoever they were in and whoever else is under the ring
            var fl = new DartFlock { Owner = p.Id, T = DartLandAt / pace, Mid = mid };
            var mend = MostHurt(p, DartHealReach);
            from.RemoveAll(e => e.Hp <= 0f);
            foreach (var e in FoesInCircle(mid, from.Count > 0 ? DartCrowd : DartCrowd * 2f, by: p.Id))
                if (Targetable(e) && e.Hp > 0f && !from.Contains(e))
                    from.Add(e);
            int into = 0;
            for (int i = 0; i < n.In.Count; i++)
            {
                int to = mend != null && i % 3 == 1 ? StandBase - mend.Id : from.Count > 0 ? from[into++ % from.Count].Id : 0;
                if (to != 0)
                {
                    int had;
                    fl.Into.TryGetValue(to, out had);
                    fl.Into[to] = had + 1;
                }
                fl.Mend |= mend != null && i % 3 == 1;
                BroadcastFx(FxKind.DartDive, n.In[i].At, new V2(p.Id * 100 + i, to), DartRed, n.In[i].Size, DartLandAt / pace + DartDiveTail, Sfx.None);
            }
            if (fl.Mend)
                fl.MendId = mend.Id;
            n.In.Clear();
            dartFlocks.Add(fl);
        }

        /// The darts come down.
        void DartsDown(DartFlock fl)
        {
            Player p;
            if (!Players.TryGetValue(fl.Owner, out p))
                return;
            bool loud = false;
            foreach (var kv in fl.Into)
            {
                if (fl.Mend && kv.Key == StandBase - fl.MendId)
                {
                    Player q;
                    if (!Players.TryGetValue(fl.MendId, out q) || q.Downed)
                        continue;
                    DartsHeal(p, q, DiveHeal * kv.Value);
                    continue;
                }
                Enemy e;
                if (!TryFoe(kv.Key, out e) || !Targetable(e) || e.Hp <= 0f)
                    continue;
                float dmg = DiveDmg * kv.Value * p.Stats.DmgMult;
                V2 away = AwayFrom(e.Pos, fl.Mid, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                BroadcastFx(FxKind.DartLand, e.Pos, new V2(p.Id, e.Id), DartRed, e.Radius, DartLandTime, loud ? Sfx.None : Sfx.DartDive);
                loud = true;
                WeaponHurt(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.TransfuseShot, away);
                if (StaysDown(e) || e.Hp <= 0f)
                {
                    RockBack(e, away * DartShove);
                    continue;
                }
                KnockEnemy(e, away * DartShove);
                Launch(e, DartAir, again: true);
            }
        }

        /// Healing out of the darts or the syringe's blood.
        void DartsHeal(Player p, Player q, float amount)
        {
            Heal(q, amount * p.Stats.TransfuseMult, p);
            BroadcastFx(FxKind.DartHeal, q.Pos, new V2(q.Id, 0f), DartRed, q.Def.BodyR, DartHealTime, Sfx.DartMend);
        }

        /// The most hurt player within `reach` of you, you included; nobody hurt: null.
        Player MostHurt(Player p, float reach)
        {
            Player best = null;
            foreach (var q in Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp - 0.5f && q.Pos.WithinReach(p.Pos, reach) && MoreHurt(q, best))
                    best = q;
            return best;
        }

        /// Parry: a move that hasn't landed yet never does. The chain keeps its place, and the darts stay in.
        void ResetThirstyDarts(Player p)
        {
            var n = p.Thirst;
            n.Want = false;
            p.FireCd = 0f;
            if (n.Swing < 0)
                return;
            n.Swing = -1;
            BroadcastFx(FxKind.DartSwing, p.Pos, new V2(p.Id, DartBroken), DartRed, 0f, 0.1f, Sfx.None);
        }

        /// Down, or put away: the chain at its start, and the darts fall out.
        void ClearThirstyDarts(Player p)
        {
            var n = p.Thirst;
            n.Step = DartRight;
            n.Swing = -1;
            n.Want = false;
            n.Idle = 0f;
            if (n.In.Count == 0)
                return;
            n.In.Clear();
            BroadcastFx(FxKind.DartTear, p.Pos, new V2(p.Id, 0f), DartRed, 1f, 0.3f, Sfx.None);  // (none in the ring: every screen takes them away)
        }

        // --- Darts in somebody, and in the air -----------------------------------------------------------------------------------------

        /// A dart touched somebody and sticks: an enemy (OnBulletHit), or an ally it healed (HealAllyHit).
        void DartSticks(Bullet b, int on, V2 at, float size, bool given)
        {
            Player p;
            if (b.Kind != Defs.TransfuseShot || b.Id == 0 || !Players.TryGetValue(b.Owner, out p) || p.Weapon.Id != WeaponId.TransfusionDarts)
                return;
            var n = p.Thirst;
            int slot = 0;
            foreach (var d in n.In)
                if (d.On == on)
                    slot++;
            if (n.In.Count >= DartMost)
                n.In.RemoveAt(0);
            n.In.Add(new DartStuck { On = on, At = at, T = DartTime, Size = size, Given = given });
            BroadcastFx(FxKind.DartIn, at, new V2(on, (b.Vel * -1f).Angle), DartRed, p.Id * 100 + slot % 100, DartTime, Sfx.None);
        }

        /// Host, every tick (TickHemomancerAlts): the darts that are in somebody go where they go and fall out; those in the air come down.
        void TickDartsOut(float dt)
        {
            foreach (var p in Players.Values)
            {
                var n = p.Thirst;
                for (int i = n.In.Count - 1; i >= 0; i--)
                {
                    var d = n.In[i];
                    Enemy e;
                    if (d.Given)
                        d.At = Players.ContainsKey(StandBase - d.On) ? Players[StandBase - d.On].Pos : d.At;
                    else if (TryFoe(d.On, out e))
                        d.At = e.Pos;
                    if ((d.T -= dt) <= 0f)
                        n.In.RemoveAt(i);
                }
            }
            for (int i = dartFlocks.Count - 1; i >= 0; i--)
                if ((dartFlocks[i].T -= dt) <= 0.0001f)
                {
                    var fl = dartFlocks[i];
                    dartFlocks.RemoveAt(i);
                    DartsDown(fl);
                }
        }

        /// Torn out and on their way down.
        class DartFlock
        {
            public int Owner, MendId;
            public float T;
            public V2 Mid;
            public bool Mend;
            public readonly Dictionary<int, int> Into = new Dictionary<int, int>();  // whom (an enemy's id, StandBase - a player's), and how many
        }
        readonly List<DartFlock> dartFlocks = new List<DartFlock>();

        /// Transfusion Darts cost the healer some of their own health for each ally they heal.
        void TransfusionCost(Bullet b)
        {
            Player p;
            if (b.Kind == Defs.TransfuseShot && Players.TryGetValue(b.Owner, out p))
                PayHealth(p, p.MaxHp * TransfuseCost, p.Weapon.Name);
        }
    }

    /// Host: one of your darts in somebody (TransfusionDarts.cs).
    public class DartStuck
    {
        public int On;      // an enemy's id, or StandBase - a player's
        public V2 At;       // where they are, or were last
        public float T, Size;
        public bool Given;  // it healed them
    }

    /// Host: where one player is in Thirsty Darts (TransfusionDarts.cs).
    public class ThirstPlay
    {
        public int Step, Swing = -1;  // the chain's next move; the one being made (-1: none)
        public float Wind, Idle;      // until it lands; how long since the last one
        public bool Want, Held;
        public readonly List<DartStuck> In = new List<DartStuck>();
    }
}
