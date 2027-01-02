using System;
using System.Linq;
using Arena;

static partial class Program
{
    /// Sigil of Ruin (Core/SigilOfRuin.cs) and Phase Step (Core/PhaseStep.cs): the DPS Arcanist's 1st-ability keys 2 and 3.
    static void ArcanistDpsTest(float dt)
    {
        RuinTest(dt);
        PhaseStepTest(dt);
    }

    static void RuinTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags, null, new[] { typeof(Enemy), typeof(float), typeof(int) }, null);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Dps", Role.Dps, 0, 1, Kit.Arcanist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        Check(me.Slots[0].Id == AbilityId.SigilOfRuin, "the DPS Arcanist's 1st-ability key 2 is Sigil of Ruin");
        g.Enemies.Clear();
        V2 mePos = new V2(500f, 450f);
        Func<EnemyType, V2, float, Enemy> add = (t, at, hp) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { t, at, 0f, 0, false });
            e.SpawnT = 0f;
            e.Hp = e.MaxHp = hp;
            return e;
        };
        var pinned = new System.Collections.Generic.Dictionary<int, V2>();
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = mePos;
                me.InvulnT = 1f;
                foreach (var e in g.Enemies.Values)
                {
                    e.FireT = 99f;
                    V2 at;
                    if (!pinned.TryGetValue(e.Id, out at))
                        pinned[e.Id] = at = e.Pos;
                    e.Pos = at;  // (held in place: the reach is what's tested)
                }
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = mePos });
            }
        };
        var marked = add(EnemyType.Brute, new V2(750f, 450f), 5000f);
        var near = add(EnemyType.Brute, new V2(750f, 510f), 5000f);
        var far = add(EnemyType.Brute, new V2(750f, 700f), 5000f);
        step(0.2f);

        // Cast: the enemy nearest the cursor is marked.
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, marked.Pos + new V2(10f, 0f), false });
        Check(marked.RuinT > Game.RuinTime - 0.01f && marked.RuinBy == 1 && near.RuinT <= 0f, "Sigil of Ruin marks the enemy nearest the cursor");

        // It stores 40% of what it takes.
        hurt.Invoke(g, new object[] { marked, 100f, 1 });
        Check(Math.Abs(marked.RuinStored - 40f) < 0.01f, "the mark stores 40% of a hit (" + marked.RuinStored + ")");
        step(0.3f);
        var seen = client.Game.Enemies.Values.FirstOrDefault(e => e.Id == marked.Id);
        Check(seen != null && seen.RuinT > 3f && Math.Abs(seen.RuinStored - 40f) < 1f, "the client sees the mark and what it stored");

        // Time up: it bursts on the enemy for the stored amount, half on those within reach.
        float hp0 = marked.Hp, near0 = near.Hp, far0 = far.Hp;
        step(Game.RuinTime);
        Check(marked.RuinT <= 0f && Math.Abs(hp0 - marked.Hp - 40f) < 0.5f, "the mark bursts on the enemy for what it stored (" + (hp0 - marked.Hp) + ")");
        Check(Math.Abs(near0 - near.Hp - 20f) < 0.5f && far.Hp == far0, "half on the enemies around it, none on one far off (" + (near0 - near.Hp) + ")");
        step(0.2f);
        seen = client.Game.Enemies.Values.FirstOrDefault(e => e.Id == marked.Id);
        Check(seen != null && seen.RuinT <= 0f, "the client sees it gone");

        // The marked enemy dies first: it bursts at once on the ones around it.
        var weak = add(EnemyType.Grunt, new V2(750f, 470f), 50f);
        step(0.05f);
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, weak.Pos, false });
        Check(weak.RuinT > 0f, "a weak enemy marked");
        near0 = near.Hp;
        hurt.Invoke(g, new object[] { weak, 200f, 1 });  // (only its 50 health left counts: 20 stored)
        step(0.1f);
        Check(!g.Enemies.ContainsKey(weak.Id) && Math.Abs(near0 - near.Hp - 10f) < 0.5f, "killed while marked, it bursts on the ones around it (" + (near0 - near.Hp) + ")");

        // Nothing in reach: most of the cooldown comes back.
        g.Enemies.Clear();
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, mePos + new V2(600f, 0f), false });
        Check(me.Slots[0].Charges >= 1 || me.Slots[0].Timer < 14f * 0.5f, "nothing in reach: most of the cooldown back");

        // Deep Mark (Rare): the mark lasts 2 s longer and its burst reaches 30% wider.
        var recalc = typeof(Game).GetMethod("Recalc", flags);
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Deep Mark"));
        recalc.Invoke(g, new object[] { me });
        pinned.Clear();
        var m2 = add(EnemyType.Brute, new V2(750f, 450f), 5000f);
        var wide = add(EnemyType.Brute, new V2(750f, 450f + Game.RuinSplash + m2.Radius * 2f + 10f), 5000f);  // past the old splash, inside the new one
        step(0.1f);
        me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1;
        hostAbility.Invoke(g, new object[] { 1, 0, m2.Pos, false });
        Check(m2.RuinT > Game.RuinTime + 1.9f, "Deep Mark: the mark lasts 2 s longer (" + m2.RuinT.ToString("0.0") + " s)");
        hurt.Invoke(g, new object[] { m2, 100f, 1 });
        float w0 = wide.Hp;
        step(Game.RuinTime + 2.2f);
        Check(m2.RuinT <= 0f && w0 - wide.Hp > 15f, "Deep Mark: the burst reaches an enemy past the old splash (" + (w0 - wide.Hp) + ")");

        // Crushing Will (Rare, Telekinetic Crush): every card the DPS Arcanist's 1st abilities have, one below very rare.
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Crushing Will"));
        recalc.Invoke(g, new object[] { me });
        Check(Math.Abs(me.Stats.CrushGripMult - 1.2f) < 0.001f && Math.Abs(me.Stats.CrushSlamMult - 1.3f) < 0.001f, "Crushing Will: Telekinetic Crush's grip 20% wider, its slam 30% harder");
        // Heavy Knot (Kinetic Grasp) and Soul Anchor (Arcane Tether): their stats.
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Heavy Knot"));
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Soul Anchor"));
        recalc.Invoke(g, new object[] { me });
        Check(Math.Abs(me.Stats.GraspHitMult - 1.3f) < 0.001f && Math.Abs(me.Stats.GraspBurstMult - 1.25f) < 0.001f, "Heavy Knot: Kinetic Grasp's knot 30% harder, its burst 25% wider");
        Check(Math.Abs(me.Stats.ArcTetherReach - 1.25f) < 0.001f && Math.Abs(me.Stats.ArcTetherHeal - 1.4f) < 0.001f, "Soul Anchor: Arcane Tether reaches 25% farther, heals 40% more");
        foreach (var ab in new[] { AbilityId.TelekineticCrush, AbilityId.SigilOfRuin, AbilityId.PhaseStep, AbilityId.KineticGrasp, AbilityId.ArcaneTether, AbilityId.Possess })
            Check(Upgrades.All.Count(u => u.RequiresAbility == ab && u.Rarity == Rarity.Rare) == 1, ab + " has a Rare card");

        foreach (var x in s) x.Leave("");
    }

    static void PhaseStepTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Dps", Role.Dps, 0, 2, Kit.Arcanist);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Knight);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        Check(me.Slots[0].Id == AbilityId.PhaseStep && me.Slots[0].MaxCharges == 2, "the DPS Arcanist's 1st-ability key 3 is Phase Step, with 2 charges");
        g.Enemies.Clear();
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        V2 start = new V2(500f, 450f);
        me.Pos = me.Disp = start;
        var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, start + new V2(0f, 40f), 0f, 0, false });
        e.SpawnT = 0f;
        e.Hp = e.MaxHp = 5000f;
        bool press = false;
        V2 aim = start + new V2(600f, 0f);
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                foreach (var x in g.Enemies.Values) { x.FireT = 99f; x.StunT = 1f; }
                host.Poll(); client.Poll();
                g.FixedStep(dt, new PlayerInput { AimAt = aim, Ability = press });
                press = false;
            }
        };
        step(0.1f);
        me.Pos = me.Disp = start;
        me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f;
        V2 ePos = e.Pos;
        press = true;
        step(dt);
        Check(me.Pos.DistanceTo(start + new V2(Game.PhaseRange, 0f)) < 3f, "Phase Step blinks you " + Game.PhaseRange + " px toward the cursor (" + me.Pos.DistanceTo(start) + ")");
        Check(me.InvulnT > 0f && me.Slots[0].Charges == 1, "untouchable for a moment; one charge spent");
        float hp0 = e.Hp;
        step(Game.PhaseDelay - 0.15f);
        Check(e.Hp == hp0, "the rune hasn't gone off yet");
        step(0.3f);
        Check(Math.Abs(hp0 - e.Hp - Game.PhaseDmg) < 0.5f, "the rune where you stood blows up for " + Game.PhaseDmg + " (" + (hp0 - e.Hp) + ")");
        step(0.4f);
        Check(e.Pos.DistanceTo(ePos) > 15f, "and shoves the enemy away (" + e.Pos.DistanceTo(ePos) + " px)");

        // The second charge, then none left.
        V2 at2 = me.Pos;
        press = true;
        step(dt);
        Check(me.Pos.DistanceTo(at2) > 100f && me.Slots[0].Charges == 0, "the second charge blinks again");
        V2 at3 = me.Pos;
        step(0.1f);
        press = true;
        step(dt);
        Check(me.Pos.DistanceTo(at3) < 5f, "with no charge left, nothing happens");

        // Unstable Rune (Rare): the rune blows up 40% harder and 25% wider.
        var recalc = typeof(Game).GetMethod("Recalc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        me.Taken.Add(Array.FindIndex(Upgrades.All, u => u.Name == "Unstable Rune"));
        recalc.Invoke(g, new object[] { me });
        step(0.5f);
        me.Pos = me.Disp = start;
        e.Pos = start + new V2(0f, Game.PhaseBlast + e.Radius + 8f);  // (past the old blast, inside the new one)
        e.Speed = 0f;  // (it stays there: a Brute walks out of the blast while the rune waits)
        me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f;
        float hpR = e.Hp;
        press = true;
        step(Game.PhaseDelay + 0.2f);
        Check(Math.Abs(hpR - e.Hp - Game.PhaseDmg * 1.4f) < 0.5f, "Unstable Rune: the rune hits 40% harder, reaching an enemy just past its old blast (" + (hpR - e.Hp) + ")");

        foreach (var x in s) x.Leave("");
    }
}
