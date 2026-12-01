using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of SoldierElement (Assets/Scripts/Core/SoldierElementAlts.cs): Burst SMG Mag Dump, Radiant Orb Flare, Chain Light Lightning Rod.
static partial class Program
{
    static void SoldierElementAltsTest(float dt)
    {
        MagDumpTest(dt);
        FlareTest(dt);
        ChainRodTest(dt);
    }

    /// A host (you, weapon `weapon` of role/kit) and a client friend, fighting, with a few frozen dummies the caller places.
    class AltRig
    {
        public Session Host, Client;
        public Game G;
        public Player Me;
        public readonly List<Enemy> Keep = new List<Enemy>();
        public readonly Dictionary<Enemy, V2> At = new Dictionary<Enemy, V2>();
        public V2 MePos = new V2(400f, 450f), FriendPos = new V2(400f, 850f);
        public readonly HashSet<int> Shots = new HashSet<int>();  // your bullets seen so far
        public int NewShots;  // your bullets spawned in the last Play
        public bool RodBoltSeen;  // the client saw a light bolt leave a Lightning Rod's tip
    }

    static readonly System.Reflection.BindingFlags NonPub = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    static AltRig AltRigFor(Role role, Kit kit, int weapon)
    {
        var r = new AltRig();
        int port = nextPort++;
        r.Host = HostAs(new Session { AutoStart = 2 }, port, false, "Me", role, weapon, 0, kit);
        r.Client = JoinAs(port, false, "Friend", role == Role.Healer ? Role.Dps : Role.Healer);
        WaitForGame(r.Host, r.Client, dt0);
        r.G = r.Host.Game;
        r.G.Bot = r.Client.Game.Bot = false;
        Run(new[] { r.Host, r.Client }, dt0, 6, () => r.G.State == MatchState.Fighting);
        r.Me = r.G.Players[1];
        r.G.DevSetGod(1, true); r.G.DevSetGod(2, true);
        return r;
    }

    const float dt0 = 1f / 60f;

    static Enemy AltDummy(AltRig r, V2 at)
    {
        var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", NonPub).Invoke(r.G, new object[] { EnemyType.Brute, at, 0f, 0, false });
        e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f;
        r.Keep.Add(e); r.At[e] = at;
        return e;
    }

    static void AltPlay(AltRig r, float secs, bool fire, V2 aim)
    {
        var queue = typeof(Game).GetField("spawnQueue", NonPub);
        r.NewShots = 0;
        for (int f = 0; f < Math.Round(secs * 60f); f++)
        {
            ((List<EnemyType>)queue.GetValue(r.G)).Clear(); ClearSquads(r.G);
            foreach (var e in r.G.Enemies.Values) if (!r.Keep.Contains(e)) e.Hp = 0f;
            foreach (var e in r.Keep) { e.Pos = r.At[e]; e.FrozenT = Math.Max(e.FrozenT, 0.1f); e.FireT = 9f; }
            r.Me.Pos = r.MePos;
            r.G.Players[2].Pos = r.FriendPos; r.Client.Game.Players[2].Pos = r.FriendPos;
            r.Host.Poll(); r.G.FixedStep(dt0, new PlayerInput { Fire = fire, AimAt = aim }); r.G.Update(dt0);
            r.Client.Poll(); r.Client.Game.FixedStep(dt0, new PlayerInput { AimAt = r.FriendPos + new V2(0f, 100f) }); r.Client.Game.Update(dt0);
            foreach (var b in r.G.Bullets.Values)
                if (b.Owner == 1 && r.Shots.Add(b.Id))
                    r.NewShots++;
            foreach (var rod in r.Client.Game.Effects.Where(fx => fx.Kind == FxKind.ChainRod))
                r.RodBoltSeen |= r.Client.Game.Effects.Any(fx => fx.Kind == FxKind.Bolt && fx.Pos.DistanceTo(Game.ChainRodTipOf(rod.Pos)) < 1f);
        }
    }

    static void AltPress(AltRig r, byte kind, V2 at) => typeof(Game).GetMethod("HostWeaponDash", NonPub).Invoke(r.G, new object[] { 1, (int)kind, at });

    static bool ClientSees(AltRig r, FxKind kind) => r.Client.Game.Effects.Any(fx => fx.Kind == kind);

    static void MagDumpTest(float dt)
    {
        var r = AltRigFor(Role.Dps, Kit.Soldier, 2);
        var me = r.Me;
        V2 aim = new V2(700f, 450f);
        Check(me.Weapon.Id == WeaponId.BurstSmg, "the Soldier DPS's third weapon is the Burst SMG");
        AltDummy(r, new V2(650f, 450f));
        AltPlay(r, 2.5f, true, aim);  // spun up
        AltPlay(r, 1f, true, aim);
        int normal = r.NewShots;
        AltPlay(r, 1f, false, aim);
        Check(r.NewShots == 0, "no shots without the trigger");
        me.SpinUp = 0f;
        AltPress(r, WeaponAlt.MagDump, aim);
        float spin = me.SpinUp;
        AltPlay(r, 0.1f, false, aim);
        var shot = r.G.Bullets.Values.Where(b => b.Owner == 1).OrderByDescending(b => b.Id).FirstOrDefault();
        float full = me.Weapon.Damage * (1f + Game.SmgSpinDamage) * me.Stats.DmgMult;
        int early = r.NewShots;
        AltPlay(r, Game.MagDumpTime - 0.1f, false, aim);
        int dumped = early + r.NewShots;
        Console.WriteLine("  mag dump: {0} shots in a second at full spin, {1} in the dump (trigger up); a dump round {2:0.0} (full spin {3:0.0})",
            normal, dumped, shot != null ? shot.Dmg : -1f, full);
        Check(spin == 1f && shot != null && Math.Abs(shot.Dmg - full) < 0.01f, "Mag Dump jumps to full spin: every round +60%");
        Check(dumped >= normal * 1.7f && dumped <= normal * 2.3f, "it empties the gun on its own at twice the rate for 1 s (" + dumped + " vs " + normal + ")");
        Check(ClientSees(r, FxKind.MagDump), "your friend sees the dump");
        AltPlay(r, 0.05f, true, aim);
        Check(me.SmgHeatT > 1f && ClientSees(r, FxKind.SmgOverheat), "then it overheats (your friend sees it)");
        AltPlay(r, Game.SmgOverheatTime - 0.15f, true, aim);
        Check(r.NewShots == 0, "no Fire while it's overheated, trigger held");
        AltPlay(r, 0.5f, true, aim);
        Check(r.NewShots > 0 && me.SmgHeatT == 0f, "then it fires again");
        AltPress(r, WeaponAlt.MagDump, aim);
        Check(me.MagDumpT == 0f, "Mag Dump waits for its 8 s cooldown");
        // your own key: the local cooldown blocks a second press
        var local = typeof(Game).GetMethod("LocalSoldierElementAlts", NonPub);
        me.MagDumpReadyAt = 0f;
        bool a = (bool)local.Invoke(r.G, new object[] { me, aim, true, true, false, dt0 });
        bool b2 = (bool)local.Invoke(r.G, new object[] { me, aim, true, true, false, dt0 });
        Check(a && !b2 && me.MagDumpT > 0f && r.G.SoldierElementAltCd(WeaponId.BurstSmg) > 0.9f, "your key: one press, then the cooldown (the ring under you)");
        AltPlay(r, 3f, false, aim);
        // another weapon: nothing
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0);
        me.MagDumpReadyAt = 0f;
        AltPress(r, WeaponAlt.MagDump, aim);
        Check(me.MagDumpT == 0f, "Mag Dump does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void FlareTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 0);
        var me = r.Me;
        var friend = r.G.Players[2];
        Check(me.Weapon.Id == WeaponId.RadiantOrb, "the Elementalist Healer's first weapon is the Radiant Orb");
        V2 orbAt = new V2(650f, 450f);
        var near = new[] { AltDummy(r, orbAt + new V2(40f, -30f)), AltDummy(r, orbAt + new V2(-50f, 40f)), AltDummy(r, orbAt + new V2(60f, 60f)) };
        var far = AltDummy(r, orbAt + new V2(200f, 0f));
        r.FriendPos = orbAt + new V2(-20f, 70f);
        AltPlay(r, 1.5f, true, orbAt);
        Check(me.RadiantOn && me.RadiantPos.DistanceTo(orbAt) < 5f, "the orb is out on the cursor");
        friend.Hp = friend.MaxHp * 0.3f; friend.Pos = r.FriendPos;
        float f0 = friend.Hp;
        var hp0 = near.Select(e => e.Hp).ToArray();
        float farHp = far.Hp;
        AltPress(r, WeaponAlt.Flare, orbAt + new V2(300f, 0f));  // (the orb, not the cursor, bursts)
        var took = near.Select((e, i) => hp0[i] - e.Hp).ToArray();
        float want = Game.FlareDmg * me.Stats.DmgMult;
        Console.WriteLine("  flare: enemies in it took {0}, the one outside {1:0}; stunned {2}; the friend healed {3:0.0}",
            string.Join("/", took.Select(x => x.ToString("0.0"))), farHp - far.Hp, string.Join("/", near.Select(e => e.StunT.ToString("0.0"))), friend.Hp - f0);
        Check(took.All(x => x >= want * 0.9f && x <= want * 1.3f) && far.Hp == farHp, "Flare: 30 damage to each enemy within 120 px of the orb, nothing past it");
        Check(near.All(e => e.StunT >= Game.FlareStun - 0.01f && e.DazzleT > 0f), "and stuns and dazzles them for a moment");
        Check(friend.Hp - f0 >= Game.FlareHeal * 0.8f && friend.Hp - f0 <= Game.FlareHeal * 2f, "and heals allies there for 20");
        Check(!me.RadiantOn, "the orb is gone");
        AltPlay(r, 0.15f, true, orbAt);
        Check(ClientSees(r, FxKind.RadiantFlare) && !r.Client.Game.Players[1].RadiantOn, "your friend sees the Flare and the orb gone");
        AltPlay(r, Game.FlareReform - 0.3f, true, orbAt);
        Check(!me.RadiantOn, "it stays gone while it reforms, Fire held");
        AltPlay(r, 0.5f, true, orbAt);
        Check(me.RadiantOn, "then it can be cast again");
        var hp1 = near.Select(e => e.Hp).ToArray();
        AltPress(r, WeaponAlt.Flare, orbAt);
        Check(me.RadiantOn && near.Select((e, i) => hp1[i] - e.Hp).All(x => x == 0f), "Flare waits for its 6 s cooldown");
        // with the orb not out: a flash at the cursor (within the orb's reach)
        AltPlay(r, 0.5f, false, orbAt);
        me.FlareReadyAt = 0f;
        hp1 = near.Select(e => e.Hp).ToArray();
        AltPress(r, WeaponAlt.Flare, orbAt);
        Check(near.Select((e, i) => hp1[i] - e.Hp).All(x => x >= want * 0.9f), "with the orb not out, it bursts at your cursor");
        // another weapon: nothing
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 1);
        me.FlareReadyAt = 0f; me.FlareGoneT = 0f;
        hp1 = near.Select(e => e.Hp).ToArray();
        AltPress(r, WeaponAlt.Flare, orbAt);
        Check(near.Select((e, i) => hp1[i] - e.Hp).All(x => x == 0f) && me.FlareGoneT == 0f, "Flare does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void ChainRodTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 1);
        var me = r.Me;
        Check(me.Weapon.Id == WeaponId.ChainLight, "the Elementalist Healer's second weapon is Chain Light");
        V2 aim = new V2(700f, 450f);
        var front = AltDummy(r, new V2(600f, 450f));  // in the cone, alone: each cast's whole damage
        V2 rodAt = new V2(400f, 750f);                // below you, outside the cone
        var pack = new[] { AltDummy(r, rodAt + new V2(-60f, -20f)), AltDummy(r, rodAt + new V2(70f, 10f)), AltDummy(r, rodAt + new V2(0f, 80f)) };
        var beyond = AltDummy(r, rodAt + new V2(260f, 0f));
        r.FriendPos = new V2(150f, 200f);
        Func<float> packHp = () => pack.Sum(e => e.Hp);
        AltPlay(r, 1f, false, aim);
        AltPress(r, WeaponAlt.LightningRod, me.Pos + (rodAt - me.Pos) * 3f);  // 900 px away: it stops at 400
        Check(me.ChainRodT > 0f && me.ChainRodPos.DistanceTo(me.Pos) <= Game.ChainRodMaxReach + 0.5f, "the rod is planted toward the cursor, at most 400 px from you (" + me.ChainRodPos.DistanceTo(me.Pos).ToString("0") + ")");
        me.ChainRodReadyAt = 0f;
        AltPress(r, WeaponAlt.LightningRod, rodAt);  // (again, in the middle of the pack)
        float f0 = front.Hp, p0 = packHp(), b0 = beyond.Hp;
        AltPlay(r, 2f, true, aim);
        float hitFront = f0 - front.Hp, hitPack = p0 - packHp();
        Console.WriteLine("  lightning rod: the enemy in the cone took {0:0}, the three by the rod {1:0} together ({2:0}%), the one past its reach {3:0}",
            hitFront, hitPack, 100f * hitPack / Math.Max(1f, hitFront), b0 - beyond.Hp);
        Check(hitFront > 0f && Math.Abs(hitPack / hitFront - Game.ChainRodShare) < 0.08f, "each cast also arcs from the rod to the enemies near it, sharing half its damage");
        Check(pack.All(e => e.Hp < 1e5f) && beyond.Hp == b0, "every enemy within 200 px of the rod is hit, none past it");
        Check(ClientSees(r, FxKind.ChainRod) && r.RodBoltSeen, "your friend sees the rod and its arcs from its tip");
        AltPlay(r, Game.ChainRodTime - 2f + 0.2f, false, aim);
        Check(me.ChainRodT == 0f, "the rod stands 5 s");
        p0 = packHp();
        AltPlay(r, 1.5f, true, aim);
        Check(packHp() == p0, "once it's gone, the casts don't reach them");
        AltPress(r, WeaponAlt.LightningRod, rodAt);
        Check(me.ChainRodT == 0f, "Lightning Rod waits for its 10 s cooldown");
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 0);
        me.ChainRodReadyAt = 0f;
        AltPress(r, WeaponAlt.LightningRod, rodAt);
        Check(me.ChainRodT == 0f, "Lightning Rod does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
