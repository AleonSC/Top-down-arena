using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of Summoner (Assets/Scripts/Core/SummonerAlts.cs): Golem Staff Rally, Sprite Staff Bloom, Treant Rod Replant, Wisp Lantern Nova, Imp Caller Sacrifice.
static partial class Program
{
    /// One Summoner (the host, player 1) with a friend watching; enemies are still, unshooting dummies; me stands at `From`.
    class SumAltRig
    {
        public Session Host, Client;
        public Session[] All;
        public Game G;
        public Player Me;
        public V2 From = new V2(600f, 450f), Aim;
        public List<EnemyType> Queue;
        public System.Reflection.MethodInfo Spawn, Dash;
        public float Dt;

        public Enemy Dummy(V2 at, bool still = true)
        {
            var d = (Enemy)Spawn.Invoke(G, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.FireT = 99f; d.SpawnT = 0f;
            if (still) d.Speed = 0f;
            return d;
        }

        /// Plays `secs`; Alt pressed on the first ticks when `alt`.
        public void Step(float secs, bool alt = false)
        {
            for (int f = 0; f < secs / Dt; f++)
            {
                Me.Pos = From; Queue.Clear();
                foreach (var e in G.Enemies.Values) e.FireT = 99f;
                foreach (var x in All) { x.Poll(); x.Game.FixedStep(Dt, x == Host ? new PlayerInput { AimAt = Aim, WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        }

        /// The host's Alt handler called straight (skips your own screen's cooldown).
        public void HostAlt(byte kind, V2 at) => Dash.Invoke(G, new object[] { Me.Id, (int)kind, at });

        public int ClientFx(FxKind k) => Client.Game.Effects.Count(e => e.Kind == k);
        public void Clear() { G.Enemies.Clear(); G.Bullets.Clear(); }
    }

    static SumAltRig SumAltSetup(Role role, int weapon, float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Summoner", role, weapon, 0, Kit.Summoner);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var r = new SumAltRig
        {
            Host = host, Client = client, All = new[] { host, client }, G = g, Me = g.Players[1], Dt = dt,
            Queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g),
            Spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags), Dash = typeof(Game).GetMethod("HostWeaponDash", flags),
        };
        r.Aim = r.From + new V2(300f, 0f);
        r.Clear();
        return r;
    }

    static void SummonerAltsTest(float dt)
    {
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;

        // --- Golem Staff: Rally -------------------------------------------------------------------------------------------------
        {
            var r = SumAltSetup(Role.Tank, 0, dt);
            var me = r.Me; var g = r.G;
            Check(me.Weapon.Id == WeaponId.GolemStaff, "Rally: the Tank Summoner's first weapon is the Golem Staff (" + me.Weapon.Id + ")");
            r.Step(2.5f);
            var golem = g.Minions.Values.FirstOrDefault(m => m.Owner == me.Id && m.Kind == MinionKind.Golem);
            Check(golem != null && golem.Stood, "the staff's Golem is out and standing");
            var near = r.Dummy(r.Aim + new V2(55f, 0f));
            var mid = r.Dummy(r.Aim + new V2(0f, 130f));
            var far = r.Dummy(r.Aim + new V2(0f, 240f));
            int fx0 = r.ClientFx(FxKind.GolemRally);
            r.Step(0.25f, true);
            float flown = golem.Pos.DistanceTo(r.Aim);
            Check(me.RallyReadyAt > 0f && flown > 40f && golem.SlamT >= 0f, "Alt sends the Golem leaping, fists up, and starts the cooldown (" + flown.ToString("0") + " px to go)");
            r.Step(0.4f);
            float dmg = 40f * me.Stats.DmgMult;
            Console.WriteLine("  rally: landed {0:0} px from the cursor; near took {1:0.#}, mid {2:0.#}, far {3:0.#}", golem.Pos.DistanceTo(r.Aim), took(near), took(mid), took(far));
            Check(golem.Pos.DistanceTo(r.Aim) < 30f, "the Golem lands on the cursor");
            Check(Math.Abs(took(near) - dmg) < dmg * 0.2f && took(mid) == 0f && took(far) == 0f, "the slam hurts within 100 px for 40 (" + took(near).ToString("0.#") + "), not beyond");
            Check(near.ImpTauntId == golem.Id && mid.ImpTauntId == golem.Id && mid.ImpTauntT > 2.4f && far.ImpTauntT <= 0f, "enemies within 150 px are taunted onto the Golem for 3 s, not those beyond");
            var impTarget = typeof(Game).GetMethod("ImpTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            V2 goes = (V2)impTarget.Invoke(g, new object[] { mid, me.Pos });
            Check(goes.DistanceTo(golem.Pos) < 1f, "a taunted enemy heads for the Golem instead of you");
            Check(r.ClientFx(FxKind.GolemRally) > fx0 || r.Client.Game.Effects.Any(e => e.Kind == FxKind.TitanSlam), "the other screen sees the leap and the slam");
            var seen = r.Client.Game.Minions.Values.FirstOrDefault(m => m.Id == golem.Id);
            Check(seen != null && seen.Pos.DistanceTo(r.Aim) < 40f, "and the Golem where it landed");
            float ready = me.RallyReadyAt;
            V2 at = golem.Pos;
            r.Aim = r.From + new V2(-250f, 0f);
            r.Step(0.3f, true);
            r.HostAlt(WeaponAlt.Rally, r.Aim);
            r.Step(0.5f);
            Check(me.RallyReadyAt == ready && golem.Pos.DistanceTo(at) < 40f, "a second press during the 7 s cooldown does nothing");
            me.RallyReadyAt = 0f;
            foreach (var m in g.Minions.Values.Where(m => m.Owner == me.Id && m.Kind == MinionKind.Golem).ToList()) g.Minions.Remove(m.Id);
            r.HostAlt(WeaponAlt.Rally, r.Aim);
            Check(me.RallyReadyAt == 0f, "with no Golem out, nothing happens and no cooldown is spent");
            me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 0);
            r.HostAlt(WeaponAlt.Rally, r.Aim);
            Check(me.RallyReadyAt == 0f, "with another weapon, the Rally does nothing");
        }

        // --- Sprite Staff: Bloom -------------------------------------------------------------------------------------------------
        {
            var r = SumAltSetup(Role.Healer, 0, dt);
            var me = r.Me; var g = r.G;
            Check(me.Weapon.Id == WeaponId.SpriteStaff, "Bloom: the Healer Summoner's first weapon is the Sprite Staff (" + me.Weapon.Id + ")");
            r.Step(0.5f);
            var a = r.Dummy(r.From + new V2(200f, -60f));
            var b = r.Dummy(r.From + new V2(220f, 80f));
            var low = r.Dummy(r.From + new V2(-180f, 40f));
            var bare = r.Dummy(r.From + new V2(0f, 200f));
            low.Hp = 5f;
            foreach (var e in new[] { a, b, low }) { e.SeededBy = me.Id; e.SeededT = Game.SeedTime; }
            Func<int> freed = () => g.Minions.Values.Count(m => m.Owner == me.Id && m.Kind == MinionKind.Sprite && !m.Companion);
            int freed0 = freed(), fx0 = r.ClientFx(FxKind.SeedBloom);
            r.Step(0.2f, true);
            float dmg = 12f * me.Stats.DmgMult;
            Console.WriteLine("  bloom: seeded took {0:0.#} and {1:0.#}, unseeded {2:0.#}; sprites freed {3}", took(a), took(b), took(bare), freed() - freed0);
            Check(Math.Abs(took(a) - dmg) < dmg * 0.2f && Math.Abs(took(b) - dmg) < dmg * 0.2f && took(bare) == 0f, "every seeded enemy pops for 12; an unseeded one is untouched");
            Check(low.Hp <= 0f || !g.Enemies.ContainsKey(low.Id), "a pop can kill");
            Check(freed() - freed0 == 3, "each pop frees one healing sprite, and a pop that kills frees no second one (" + (freed() - freed0) + ")");
            Check(a.SeededT <= 0f && b.SeededT <= 0f, "the seeds are used up");
            Check(r.ClientFx(FxKind.SeedBloom) >= fx0 + 3, "the other screen sees the blooms");
            float hpA = a.Hp;
            a.SeededBy = me.Id; a.SeededT = Game.SeedTime;
            r.Step(0.2f, true);
            r.HostAlt(WeaponAlt.Bloom, r.Aim);
            Check(a.Hp == hpA && a.SeededT > 0f, "a second press during the 6 s cooldown does nothing");
            me.BloomReadyAt = 0f;
            me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 1);
            r.HostAlt(WeaponAlt.Bloom, r.Aim);
            Check(a.Hp == hpA && me.BloomReadyAt == 0f, "with another weapon, Bloom does nothing");
        }

        // --- Treant Rod: Replant -------------------------------------------------------------------------------------------------
        {
            var r = SumAltSetup(Role.Healer, 1, dt);
            var me = r.Me; var g = r.G;
            Check(me.Weapon.Id == WeaponId.TreantRod, "Replant: the Healer Summoner's second weapon is the Treant Rod (" + me.Weapon.Id + ")");
            r.Step(1f);
            var treant = g.Minions.Values.FirstOrDefault(m => m.Owner == me.Id && m.Kind == MinionKind.Treant && m.Companion);
            Check(treant != null, "the rod's Treant is out");
            var near = r.Dummy(r.Aim + new V2(70f, 0f), false);
            var far = r.Dummy(r.Aim + new V2(60f, 220f), false);
            V2 near0 = near.Pos, far0 = far.Pos;
            int fx0 = r.ClientFx(FxKind.TreantReplant), snare0 = r.ClientFx(FxKind.RootSnare);
            r.Step(dt * 3f, true);
            Check(treant.Pos.DistanceTo(r.Aim) < 5f && me.ReplantReadyAt > 0f, "Alt regrows the Treant at the cursor and starts the cooldown");
            r.Step(1.2f);
            Console.WriteLine("  replant: rooted enemy moved {0:0.#} px in 1.2 s, the one outside {1:0.#}", near.Pos.DistanceTo(near0), far.Pos.DistanceTo(far0));
            Check(near.Pos.DistanceTo(near0) < 3f && far.Pos.DistanceTo(far0) > 20f, "an enemy within 110 px of it is rooted; one outside walks on");
            Check(treant.Pos.DistanceTo(r.Aim) < 30f, "the Treant stays where it regrew");
            Check(r.ClientFx(FxKind.TreantReplant) > fx0 && r.ClientFx(FxKind.RootSnare) > snare0 || r.Client.Game.Minions.Values.Any(m => m.Id == treant.Id && m.Pos.DistanceTo(r.Aim) < 30f), "the other screen sees it regrow and the roots");
            Check(r.Client.Game.Minions.Values.Any(m => m.Id == treant.Id && m.Pos.DistanceTo(r.Aim) < 30f), "and the Treant at its new spot");
            r.Step(0.6f);
            Check(near.Pos.DistanceTo(near0) > 3f, "the root lets go after 1.5 s");
            float ready = me.ReplantReadyAt;
            r.HostAlt(WeaponAlt.Replant, r.From + new V2(-200f, 0f));
            Check(me.ReplantReadyAt == ready && treant.Pos.DistanceTo(r.Aim) < 40f, "a second press during the 8 s cooldown does nothing");
            me.ReplantReadyAt = 0f;
            r.HostAlt(WeaponAlt.Replant, r.From + new V2(0f, -900f));
            float d = treant.Pos.DistanceTo(r.From);
            Check(Math.Abs(d - Game.ReplantReach) < 30f, "a cursor farther than 350 px: it regrows 350 px out, inside its vine (" + d.ToString("0") + ")");
            me.ReplantReadyAt = 0f;
            me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 0);
            r.HostAlt(WeaponAlt.Replant, r.Aim);
            Check(me.ReplantReadyAt == 0f, "with another weapon, Replant does nothing");
        }

        // --- Wisp Lantern: Nova -------------------------------------------------------------------------------------------------
        {
            var r = SumAltSetup(Role.Dps, 1, dt);
            var me = r.Me; var g = r.G;
            Check(me.Weapon.Id == WeaponId.WispLantern, "Nova: the DPS Summoner's second weapon is the Wisp Lantern (" + me.Weapon.Id + ")");
            r.Step(1.5f);
            Func<List<Minion>> wisps = () => g.Minions.Values.Where(m => m.Owner == me.Id && m.Kind == MinionKind.Wisp).ToList();
            int n = wisps().Count;
            Check(n == 3, "three wisps orbit you (" + n + ")");
            int fx0 = r.ClientFx(FxKind.WispNova);
            r.Step(dt, true);
            var ws = wisps();
            Check(ws.All(m => m.Sent) && me.NovaReadyAt > 0f, "Alt sends every wisp out at once and starts the cooldown");
            var dirs = ws.Select(m => (m.Goal - r.From).Normalized()).ToList();
            float minGap = 9f;
            for (int i = 0; i < dirs.Count; i++)
                for (int j = i + 1; j < dirs.Count; j++)
                    minGap = Math.Min(minGap, (float)Math.Acos(Math.Max(-1f, Math.Min(1f, dirs[i].X * dirs[j].X + dirs[i].Y * dirs[j].Y))));
            Check(Math.Abs(minGap - MathX.Tau / n) < 0.05f && ws.All(m => Math.Abs(m.Goal.DistanceTo(r.From) - Game.WispReach) < 5f), "in an even ring, out to the wisps' 420 px reach");
            var first = dirs.Select(dd => r.Dummy(r.From + dd * 180f)).ToList();
            var behind = r.Dummy(r.From + dirs[0] * 330f);
            V2 between = (dirs[0] + dirs[1]).Normalized();
            var off = r.Dummy(r.From + between * 200f);
            r.Step(1.8f);
            float hit = me.Weapon.Damage * me.Stats.DmgMult;
            Console.WriteLine("  nova: first ring took {0}, the one behind {1:0.#}, the one between {2:0.#}", string.Join("/", first.Select(e => took(e).ToString("0.#"))), took(behind), took(off));
            Check(first.All(e => Math.Abs(took(e) - hit) < hit * 0.2f), "each wisp strikes the enemy on its line once for a full hit (22), out and back");
            Check(Math.Abs(took(behind) - hit) < hit * 0.2f, "it passes through: the enemy behind is hit too");
            Check(took(off) == 0f, "an enemy between the lines is missed");
            Check(wisps().All(m => !m.Sent), "the wisps come back");
            Check(r.ClientFx(FxKind.WispNova) > fx0, "the other screen sees the Nova");
            float ready = me.NovaReadyAt;
            r.HostAlt(WeaponAlt.WispNova, r.Aim);
            Check(me.NovaReadyAt == ready && wisps().All(m => !m.Sent), "a second press during the 6 s cooldown does nothing");
            me.NovaReadyAt = 0f;
            me.Weapon = Defs.Weapon(Role.Dps, Kit.Summoner, 2);
            r.HostAlt(WeaponAlt.WispNova, r.Aim);
            Check(me.NovaReadyAt == 0f, "with another weapon, Nova does nothing");
        }

        // --- Imp Caller: Sacrifice -----------------------------------------------------------------------------------------------
        {
            var r = SumAltSetup(Role.Dps, 2, dt);
            var me = r.Me; var g = r.G;
            Check(me.Weapon.Id == WeaponId.ImpCaller, "Sacrifice: the DPS Summoner's third weapon is the Imp Caller (" + me.Weapon.Id + ")");
            r.Step(6.5f);
            Func<int> imps = () => g.Minions.Values.Count(m => m.Owner == me.Id && m.Kind == MinionKind.Imp);
            int n = imps();
            Check(n == 5, "five imps wait by you (" + n + ")");
            var near = r.Dummy(r.From + new V2(80f, 0f));
            var far = r.Dummy(r.From + new V2(0f, 200f));
            V2 near0 = near.Pos;
            int fx0 = r.ClientFx(FxKind.ImpSacrifice);
            r.Step(dt * 3f, true);
            Check(imps() == 0 && me.SacrificeReadyAt > 0f, "Alt blows up every waiting imp and starts the cooldown");
            r.Step(0.6f);
            float dmg = 35f * n * me.Stats.DmgMult, shoved = near.Pos.DistanceTo(r.From) - near0.DistanceTo(r.From);
            Console.WriteLine("  sacrifice: {0} imps, near took {1:0.#} and was shoved {2:0} px, far took {3:0.#}", n, took(near), shoved, took(far));
            Check(Math.Abs(took(near) - dmg) < dmg * 0.2f && took(far) == 0f, "35 per imp to enemies within 120 px (" + took(near).ToString("0") + "), not beyond");
            Check(shoved > 55f && shoved < 95f, "and they are shoved about 80 px away");
            Check(r.ClientFx(FxKind.ImpSacrifice) > fx0, "the other screen sees the blast");
            r.Step(0.6f);
            Check(imps() >= 1 && imps() <= 2, "the imps come back at the usual rate (" + imps() + " after 1.2 s)");
            float ready = me.SacrificeReadyAt, hp = near.Hp;
            r.HostAlt(WeaponAlt.Sacrifice, r.Aim);
            Check(me.SacrificeReadyAt == ready && near.Hp == hp && imps() >= 1, "a second press during the 5 s cooldown does nothing");
            me.SacrificeReadyAt = 0f;
            foreach (var m in g.Minions.Values.Where(m => m.Owner == me.Id && m.Kind == MinionKind.Imp).ToList()) g.Minions.Remove(m.Id);
            r.HostAlt(WeaponAlt.Sacrifice, r.Aim);
            Check(me.SacrificeReadyAt == 0f, "with no imp waiting, nothing happens and no cooldown is spent");
            r.Step(1.2f);
            me.Weapon = Defs.Weapon(Role.Dps, Kit.Summoner, 1);
            r.HostAlt(WeaponAlt.Sacrifice, r.Aim);
            Check(me.SacrificeReadyAt == 0f, "with another weapon, Sacrifice does nothing");
        }
    }
}
