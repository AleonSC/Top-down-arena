using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of SoldierElement (Assets/Scripts/Core/SoldierElementAlts.cs): the Burst SMG's fire modes (BurstSmg.cs), Radiant Orb Supernova, Chain Light Storm Rod.
static partial class Program
{
    static void SoldierElementAltsTest(float dt)
    {
        SmgModeTest(dt);
        SupernovaTest(dt);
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
        public readonly List<Enemy> Free = new List<Enemy>();  // kept alive, but not held in place
        public V2 MePos = new V2(400f, 450f), FriendPos = new V2(400f, 850f);
        public readonly HashSet<int> Shots = new HashSet<int>();  // your bullets seen so far
        public int NewShots;  // your bullets spawned in the last Play
        public bool RodBoltSeen;  // the client saw a light bolt leave a Storm Rod's tip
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
            foreach (var e in r.G.Enemies.Values) if (!r.Keep.Contains(e) && !r.Free.Contains(e)) e.Hp = 0f;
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

    static void SmgModeTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Soldier, 3);
        var me = r.Me;
        V2 aim = new V2(700f, 450f);
        Check(me.Weapon.Id == WeaponId.BurstSmg, "the Healer Soldier's fourth weapon is the Burst SMG");
        AltDummy(r, new V2(650f, 450f));
        AltPress(r, WeaponAlt.SmgMode, aim);
        AltPlay(r, 0.1f, false, aim);
        Check(me.SmgBurst && r.Client.Game.Players[1].SmgBurst, "Alt switches to burst, and your friend sees it");
        bool part = false;
        for (int i = 0; i < 20; i++) { AltPlay(r, dt0, true, aim); part |= r.Client.Game.Players[1].SmgShot > 0; }
        Check(part, "your friend sees the burst running down");
        var orbs = new HashSet<int>();
        for (int i = 0; i < 60; i++) { AltPlay(r, 0.2f, true, aim); foreach (var o in r.G.Orbs.Values) if (o.Tiny) orbs.Add(o.Id); }
        Check(orbs.Count >= 1 && orbs.Count <= 9, "12 s on one enemy knocks a few tiny health orbs loose, never more than one every 1.5 s (" + orbs.Count + ")");
        // your own key: one press, one switch; a second in the same moment does nothing
        AltPlay(r, 0.5f, false, aim);
        var local = typeof(Game).GetMethod("LocalSoldierElementAlts", NonPub);
        bool a = (bool)local.Invoke(r.G, new object[] { me, aim, true, true, false, 1f });
        bool b2 = (bool)local.Invoke(r.G, new object[] { me, aim, true, true, false, dt0 });
        Check(a && !b2 && !me.SmgBurst, "your key: one press, back to automatic");
        // put away: it comes back out in automatic
        AltPlay(r, 0.5f, false, aim);
        AltPress(r, WeaponAlt.SmgMode, aim);
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 1);
        AltPlay(r, 0.1f, false, aim);
        Check(!me.SmgBurst, "put away, it goes back to automatic");
        AltPress(r, WeaponAlt.SmgMode, aim);
        Check(!me.SmgBurst, "the switch does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }

    static void SupernovaTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 0);
        var me = r.Me;
        var friend = r.G.Players[2];
        Check(me.Weapon.Id == WeaponId.RadiantOrb, "the Elementalist Healer's first weapon is the Radiant Orb");
        V2 at = new V2(650f, 450f);
        Func<V2, Enemy> grunt = pos =>
        {
            var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", NonPub).Invoke(r.G, new object[] { EnemyType.Grunt, pos, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; e.Speed = 0f;
            r.Free.Add(e);
            return e;
        };
        var near = new[] { grunt(at + new V2(90f, -30f)), grunt(at + new V2(-80f, 60f)) };
        var far = AltDummy(r, at + new V2(260f, 0f));
        var big = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", NonPub).Invoke(r.G, new object[] { EnemyType.Gnomon, at + new V2(20f, -90f), 0f, 0, false });
        big.Hp = big.MaxHp = 1e5f; big.SpawnT = 0f; big.FireT = 99f; big.Speed = 0f; big.FrozenT = 5f;
        r.Free.Add(big);
        V2 bigAt = big.Pos;
        r.FriendPos = at + new V2(-20f, 100f);
        friend.Hp = friend.MaxHp * 0.3f;
        AltPress(r, WeaponAlt.Supernova, at);
        AltPlay(r, 0.2f, false, at);
        Check(ClientSees(r, FxKind.Supernova) && near.All(e => e.Hp == e.MaxHp), "Supernova goes out to your cursor, and your friend sees it");
        var d0 = near.Select(e => e.Pos.DistanceTo(at)).ToArray();
        AltPlay(r, 0.7f, false, at);
        var d1 = near.Select(e => e.Pos.DistanceTo(at)).ToArray();
        Console.WriteLine("  supernova: dragged from {0} to {1} px off; the heavy moved {2:0.0}", string.Join("/", d0.Select(x => x.ToString("0"))), string.Join("/", d1.Select(x => x.ToString("0"))), big.Pos.DistanceTo(bigAt));
        Check(near.Select((e, i) => d1[i] < d0[i] * 0.5f && e.StunT > 0f).All(x => x) && big.Pos.DistanceTo(bigAt) < 3f, "it drags enemies in and holds them; a heavy one stays where it is");
        float f0 = friend.Hp, farHp = far.Hp;
        AltPlay(r, 0.12f, true, at);
        float want = Game.SupernovaDmg * me.Stats.DmgMult;
        var took = near.Concat(new[] { big }).Select(e => e.MaxHp - e.Hp).ToArray();
        Console.WriteLine("  supernova: took {0}, the one outside {1:0}; the friend healed {2:0.0}", string.Join("/", took.Select(x => x.ToString("0.0"))), farHp - far.Hp, friend.Hp - f0);
        Check(took.All(x => x >= want * 0.9f && x <= want * 1.4f) && far.Hp == farHp, "then goes off: 70 to everyone within 130 px, the heavy too, nothing past it");
        Check(near.All(e => Game.Airborne(e)) && !Game.Airborne(big), "and throws the light ones up");
        Check(friend.Hp - f0 >= Game.SupernovaHeal * 0.9f && friend.Hp - f0 <= Game.SupernovaHeal * 1.8f && ClientSees(r, FxKind.SupernovaBlast), "and heals allies there for 25");
        Check(!me.RadiantOn && me.Orb.Swing < 0, "Fire held, no ball yet");
        AltPlay(r, 0.6f, true, at);
        Check(me.RadiantOn || me.Orb.Step != Game.OrbServe, "then it has gathered again and the chain runs");
        AltPlay(r, 2f, false, at);
        var hp1 = far.Hp;
        r.At[far] = at;
        AltPress(r, WeaponAlt.Supernova, at);
        AltPlay(r, 1.2f, false, at);
        Check(far.Hp == hp1, "it waits for its 8 s cooldown");
        // with the ball in flight: that ball is the one that goes
        me.SupernovaReadyAt = 0f;
        AltPlay(r, 0.25f, true, at);
        Check(me.RadiantOn, "(the ball is out)");
        AltPress(r, WeaponAlt.Supernova, at);
        AltPlay(r, 0.1f, true, at);
        Check(!me.RadiantOn && me.Orb.Way.Count == 0, "with the ball in flight, it breaks off to go");
        // another weapon: nothing
        AltPlay(r, 1.5f, false, at);
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 1);
        me.SupernovaReadyAt = 0f;
        hp1 = far.Hp;
        AltPress(r, WeaponAlt.Supernova, at);
        AltPlay(r, 1.2f, false, at);
        Check(far.Hp == hp1, "Supernova does nothing with another weapon");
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
        AltPress(r, WeaponAlt.StormRod, me.Pos + (rodAt - me.Pos) * 3f);  // 900 px away: it stops at 400
        Check(me.ChainRodT > 0f && me.ChainRodPos.DistanceTo(me.Pos) <= Game.ChainRodMaxReach + 0.5f, "the rod is planted toward the cursor, at most 400 px from you (" + me.ChainRodPos.DistanceTo(me.Pos).ToString("0") + ")");
        me.ChainRodReadyAt = 0f;
        AltPress(r, WeaponAlt.StormRod, rodAt);  // (again, in the middle of the pack)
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
        AltPress(r, WeaponAlt.StormRod, rodAt);
        Check(me.ChainRodT == 0f, "Storm Rod waits for its 10 s cooldown");
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 0);
        me.ChainRodReadyAt = 0f;
        AltPress(r, WeaponAlt.StormRod, rodAt);
        Check(me.ChainRodT == 0f, "Storm Rod does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
