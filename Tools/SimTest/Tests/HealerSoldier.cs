using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Healer Soldier's Mend Pulse (MendPulse.cs) and Pill Mortar (PillMortar.cs), as reworked in Docs/HealerSoldierRework.md: the heartbeat line going
// round (one beat each as it passes, its close, its cards and mastery) and the pill mortar (whom it fires at, what lands, the giant one).
static partial class Program
{
    sealed class MedicRig
    {
        public Session Host, Client;
        public Game G;
        public Player Me, Ally;
        public Action<float> Run;                   // everyone held where they're put
        public Func<V2, bool, Zone> Cast;           // mastered?
        public Func<EnemyType, V2, Enemy> Foe;
        public readonly Dictionary<Enemy, V2> Pinned = new Dictionary<Enemy, V2>();
        public V2 MeAt = new V2(600f, 450f), AllyAt = new V2(680f, 450f);
        public Action Clean;
        public readonly List<float> MeGot = new List<float>(), AllyGot = new List<float>();  // heals that came in one go (not the aura's trickle)
    }

    static MedicRig Medic(float dt, int choice, AbilityId id, ZoneKind kind)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var r = new MedicRig();
        r.Host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Medic", Role.Healer, 0, choice, Kit.Soldier);
        r.Client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { r.Host, r.Client };
        WaitForGame(r.Host, r.Client, dt);
        var g = r.G = r.Host.Game;
        g.Bot = r.Client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        r.Me = g.Players[1]; r.Ally = g.Players[2];
        Check(r.Me.Slots[0].Id == id, "(the Healer Soldier's choice " + (choice + 1) + " is " + Upgrades.Ability(id).Name + ")");
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Action hold = () =>
        {
            r.Me.Pos = r.MeAt; r.Ally.Pos = r.Client.Game.Players[2].Pos = r.AllyAt;
            foreach (var e in g.Enemies.Values) { e.FireT = 99f; V2 at; if (r.Pinned.TryGetValue(e, out at) && !Game.Airborne(e)) e.Pos = at; }
            g.Bullets.Clear();
        };
        r.Run = secs => { for (int f = 0; f < secs / dt - 0.5f; f++) { hold(); float a = r.Me.Hp, b = r.Ally.Hp; foreach (var x in s) Step(x, dt); if (r.Me.Hp - a > 5f) r.MeGot.Add(r.Me.Hp - a); if (r.Ally.Hp - b > 5f) r.AllyGot.Add(r.Ally.Hp - b); } };
        r.Foe = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f;
            r.Pinned[e] = at;
            return e;
        };
        r.Clean = () =>
        {
            r.MeGot.Clear(); r.AllyGot.Clear();
            g.Enemies.Clear(); r.Pinned.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear(); g.Orbs.Clear();
            r.Me.MasteryXp.Remove(id);
            foreach (var p in g.Players.Values) { p.Downed = false; p.Hp = p.MaxHp; p.Wound = p.ShieldHp = p.ShieldT = 0f; }
            r.Foe(EnemyType.Grunt, new V2(1500f, 950f));  // out of the way, so the wave goes on
            hold();
        };
        r.Cast = (at, cap) =>
        {
            if (cap) r.Me.MasteryXp[id] = 1e9f;
            r.Me.Slots[0].Charges = 1;
            r.Me.Aim = 0f;
            int top = g.Zones.Count == 0 ? -1 : g.Zones.Keys.Max();
            cast.Invoke(g, new object[] { 1, 0, at, true });
            return g.Zones.Values.FirstOrDefault(z => z.Kind == kind && z.Id > top);
        };
        r.Clean();
        return r;
    }

    static void MendPulseTest(float dt)
    {
        var r = Medic(dt, 0, AbilityId.MendPulse, ZoneKind.MendPulse);
        var g = r.G; Player me = r.Me, ally = r.Ally;
        float dmg = me.Stats.DmgMult;

        // One beat each, as the line passes: the ally a quarter of the way round, a grunt half way, a heavy three quarters.
        r.AllyAt = r.MeAt + new V2(0f, 120f);
        r.Clean();
        var half = r.Foe(EnemyType.Grunt, r.MeAt + new V2(-130f, 0f));
        var heavy = r.Foe(EnemyType.Thunderhead, r.MeAt + new V2(0f, -130f));
        var far = r.Foe(EnemyType.Grunt, r.MeAt + new V2(-300f, 0f));
        me.Hp = ally.Hp = 10f;
        var z = r.Cast(r.MeAt, false);
        Check(z != null && z.Pos.DistanceTo(r.MeAt) < 1f && Math.Abs(z.Radius - 220f) < 0.1f, "the line runs round where your fist lands, 220 px wide");
        r.Run(Game.PulseFist - 0.05f);
        Check(r.MeGot.Count + r.AllyGot.Count == 0, "nothing before the fist lands");
        r.Run(0.1f);
        Check(r.MeGot.Count == 1 && Math.Abs(r.MeGot[0] - 15f) < 0.5f && r.AllyGot.Count == 0, "your own beat comes as it lands, worth 15");
        r.Run(Game.PulseSweep * 0.25f);
        Check(r.AllyGot.Count == 1 && Math.Abs(r.AllyGot[0] - 15f) < 0.5f && half.Hp == half.MaxHp, "the ally a quarter of the way round gets a beat worth 15 as the line passes, the enemy half way nothing yet");
        r.Run(Game.PulseSweep * 0.25f);
        Check(Math.Abs(half.MaxHp - half.Hp - Game.PulseBeatDamage * dmg) < 1f && Game.Airborne(half), "then the enemy: 25 damage, popped off its feet");
        r.Run(Game.PulseSweep * 0.25f);
        Check(heavy.Hp < heavy.MaxHp && !Game.Airborne(heavy), "a heavy one is hurt but keeps its feet");
        int beats = g.Effects.Count(e => e.Kind == FxKind.PulseBeat);
        Check(beats >= 3, "every beat is sent as a look");
        r.Run(Game.PulseSweep * 0.25f - 0.05f);
        Check(half.Hp > half.MaxHp - 40f && r.AllyGot.Count == 1 && r.MeGot.Count == 1, "nobody gets a second beat");
        Check(r.Client.Game.Zones.Values.Any(q => q.Kind == ZoneKind.MendPulse && Math.Abs(Game.PulseHead(q) - Game.PulseHead(z)) < 0.15f), "the other screens see the line where it is");
        r.Run(Game.PulseShut + 0.1f);
        Console.WriteLine("  mend pulse: you {0:0}, the ally {1:0} of a start at 10; the grunt took {2:0}", me.Hp, ally.Hp, half.MaxHp - half.Hp);
        Check(r.MeGot.Count == 2 && r.AllyGot.Count == 2 && Math.Abs(r.MeGot.Sum() - 60f) < 1f && Math.Abs(r.AllyGot.Sum() - 60f) < 1f, "the close heals everyone inside: 60 in all");
        Check(Math.Abs(half.MaxHp - half.Hp - (Game.PulseBeatDamage + Game.PulseCloseDamage) * dmg) < 1f && far.Hp == far.MaxHp, "and hits enemies inside for 40 more; one outside isn't touched");
        r.Run(0.3f);
        Check(!g.Zones.ContainsKey(z.Id), "then it's gone");

        // The close picks the downed up, at half health; walking off doesn't take the line along.
        r.Clean();
        ally.Downed = true; ally.Hp = 0f;
        z = r.Cast(r.MeAt, false);
        r.Run(0.3f);
        r.MeAt += new V2(-100f, 0f);
        r.Run(Game.PulseFist + Game.PulseSweep - 0.3f);
        Check(ally.Downed && z.Pos.DistanceTo(r.MeAt) > 90f, "the line stays where it was set; a downed ally waits for the close");
        r.Run(Game.PulseShut + 0.1f);
        Check(!ally.Downed && Math.Abs(ally.Hp - ally.MaxHp * 0.5f) < 3f, "which gets them up at half health");
        r.MeAt += new V2(100f, 0f);

        // Mastered: the close erases enemy bullets inside. Greater Mending: more, farther.
        var shoot = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (bool cap in new[] { false, true })
        {
            r.Clean();
            r.Cast(r.MeAt, cap);
            r.Run(Game.PulseFist + Game.PulseSweep + Game.PulseShut - 3f * dt);
            shoot.Invoke(g, new object[] { Defs.SmallShot, r.MeAt + new V2(0f, -60f), new V2(1f, 0f), 0f, 6f, 1f, 0, false, 0f });
            for (int f = 0; f < 8; f++) { Step(r.Host, dt); Step(r.Client, dt); }
            Check(g.Bullets.Values.Any(b => b.Owner == 0) == !cap, cap ? "mastered, the close erases enemy bullets inside" : "enemy bullets live through a plain one");
        }
        r.Clean();
        var card = Upgrades.All.First(u => u.Name == "Greater Mending");
        card.Apply(me.Stats);
        me.Hp = 1f; me.MaxHp = Math.Max(me.MaxHp, 200f);
        z = r.Cast(r.MeAt, false);
        r.Run(Game.PulseFist + Game.PulseSweep + Game.PulseShut + 0.1f);
        Check(Math.Abs(z.Radius - 275f) < 0.5f && me.Hp > 1f + 60f * 1.6f - 2f, "Greater Mending: 60% more health, 25% farther (" + me.Hp.ToString("0") + ", " + z.Radius.ToString("0") + " px)");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void PillMortarTest(float dt)
    {
        var r = Medic(dt, 2, AbilityId.PillMortar, ZoneKind.PillMortar);
        var g = r.G; Player me = r.Me, ally = r.Ally;
        float dmg = me.Stats.DmgMult;
        Func<List<Effect>> fired = () => g.Effects.Where(e => e.Kind == FxKind.MedPill).ToList();
        V2 cursor = r.MeAt + new V2(260f, 0f);

        // Nobody hurt: three pills at the enemy nearest the cursor, then the giant one at the cursor.
        r.AllyAt = r.MeAt + new V2(-60f, 200f);
        r.Clean();
        var near = r.Foe(EnemyType.Grunt, cursor + new V2(0f, -110f));
        var brute = r.Foe(EnemyType.Thunderhead, cursor + new V2(0f, 120f));
        var z = r.Cast(cursor, false);
        Check(z != null && Math.Abs(z.Pos.DistanceTo(r.MeAt) - Game.PillMortarAhead) < 1f && Game.PillMortarPillsOf(z) == 3, "the case stands in front of you, with 3 pills and the giant one");
        r.Run(Game.PillMortarFirst - 0.05f);
        Check(fired().Count == 0, "it opens first");
        r.Run(0.1f);
        Check(fired().Count == 1 && fired()[0].Pos2.DistanceTo(near.Pos) < 5f, "nobody hurt: the first pill goes for the enemy nearest the cursor");
        Check(near.Hp == near.MaxHp, "it's in the air first");
        r.Run(Game.PillMortarPillFly);
        Check(Math.Abs(near.MaxHp - near.Hp - Game.PillMortarPillDamage * dmg) < 1f && brute.Hp == brute.MaxHp, "and hits what it lands on for 45, 90 px round");
        r.Run(Game.PillMortarEvery * 2f);
        Check(fired().All(e => e.Radius < 100f) && near.Hp < near.MaxHp - Game.PillMortarPillDamage * dmg * 2.9f, "three of those");
        r.MeAt += new V2(-200f, 0f);  // (walking off: it fires on)
        r.Run(Game.PillMortarBigWait + Game.PillMortarBigFly - Game.PillMortarPillFly + 0.05f);
        var big = g.Effects.FirstOrDefault(e => e.Kind == FxKind.MedPill && e.Radius > 100f) ?? g.Effects.FirstOrDefault(e => e.Kind == FxKind.MedPillLand && e.Radius > 100f);
        Check(big != null, "then the giant one, though you've walked off");
        r.Run(0.1f);
        Check(Math.Abs(brute.MaxHp - brute.Hp - Game.PillMortarBigDamage * dmg) < 1f && !Game.Airborne(brute) && Game.Airborne(near), "70 damage within 160 px of the cursor; the light ones are thrown");
        Check(r.Client.Game.Effects.Any(e => e.Kind == FxKind.MedPillLand), "the other screens see it land");
        r.Run(0.6f);
        Check(!g.Zones.ContainsKey(z.Id), "then the case is gone");
        r.MeAt += new V2(200f, 0f);

        // The downed come first, then the worst hurt, and a pill on its way counts.
        r.Clean();
        r.Foe(EnemyType.Grunt, cursor);
        ally.Downed = true; ally.Hp = 0f; me.Hp = me.MaxHp - 50f;
        r.Cast(cursor, false);
        r.Run(Game.PillMortarFirst + 0.05f);
        Check(fired()[0].Pos2.DistanceTo(r.AllyAt) < 5f, "a downed ally in reach comes first");
        r.Run(Game.PillMortarEvery);
        Check(fired().Last().Pos2.DistanceTo(r.MeAt) < 30f, "then whoever is hurt, you too");
        r.Run(Game.PillMortarPillFly - Game.PillMortarEvery);
        Check(!ally.Downed && ally.Hp >= ally.MaxHp * 0.3f - 1f && ally.Hp < ally.MaxHp * 0.4f, "a pill gets a downed ally up at 30%");
        float hp = me.Hp;
        r.Run(Game.PillMortarEvery);
        Console.WriteLine("  pill mortar: a pill healed {0:0}", me.Hp - hp);
        Check(me.Hp - hp >= 34f && me.Hp - hp < 40f, "and heals 35");

        // Mastered: 5 pills. Field Surgeon: one more, each healing 10 more.
        r.Clean();
        Check(Game.PillMortarPillsOf(r.Cast(cursor, true)) == 5, "mastered: 5 pills");
        var card = Upgrades.All.First(u => u.Name == "Field Surgeon");
        card.Apply(me.Stats);
        r.Clean();
        me.Hp = me.MaxHp - 60f;
        hp = me.Hp;
        z = r.Cast(cursor, false);
        r.Run(Game.PillMortarFirst + Game.PillMortarPillFly + 0.1f);
        Check(Game.PillMortarPillsOf(z) == 4 && me.Hp - hp >= 44f && me.Hp - hp < 50f, "Field Surgeon: a 4th pill, each worth 45");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
