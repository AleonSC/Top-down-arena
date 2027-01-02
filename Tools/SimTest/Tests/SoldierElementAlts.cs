using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of SoldierElement (Assets/Scripts/Core/Weapons/Elementalist/SoldierElementAlts.cs): Radiant Orb Supernova, Chain Light's Chain Wheel (its Fire: ChainLight.cs). (The Burst SMG's: BurstSmg.cs.)
static partial class Program
{
    static void SoldierElementAltsTest(float dt)
    {
        SupernovaTest(dt);
        ChainWheelTest(dt);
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
            foreach (var e in r.Keep) { e.Pos = r.At[e]; e.FrozenT = Math.Max(e.FrozenT, 0.1f); e.WasIced = false; e.FireT = 9f; }  // (held, not iced: a stun over it would "melt" it wet, Steam.cs)
            r.Me.Pos = r.MePos;
            r.G.Players[2].Pos = r.FriendPos; r.Client.Game.Players[2].Pos = r.FriendPos;
            r.Host.Poll(); r.G.FixedStep(dt0, new PlayerInput { Fire = fire, AimAt = aim }); r.G.Update(dt0);
            r.Client.Poll(); r.Client.Game.FixedStep(dt0, new PlayerInput { AimAt = r.FriendPos + new V2(0f, 100f) }); r.Client.Game.Update(dt0);
            foreach (var b in r.G.Bullets.Values)
                if (b.Owner == 1 && r.Shots.Add(b.Id))
                    r.NewShots++;
        }
    }

    static void AltPress(AltRig r, byte kind, V2 at) => typeof(Game).GetMethod("HostWeaponDash", NonPub).Invoke(r.G, new object[] { 1, (int)kind, at });

    static bool ClientSees(AltRig r, FxKind kind) => r.Client.Game.Effects.Any(fx => fx.Kind == kind);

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

    static void ChainWheelTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 1);
        var me = r.Me; var friend = r.G.Players[2];
        Check(me.Weapon.Id == WeaponId.ChainLight, "the Elementalist Healer's second weapon is Chain Light");
        V2 aim = new V2(700f, 450f), at = r.MePos;
        r.FriendPos = at + new V2(-60f, 70f);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", NonPub);
        Func<EnemyType, V2, Enemy> put = (type, by) =>
        {
            var e = (Enemy)spawn.Invoke(r.G, new object[] { type, at + by, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; e.Speed = 0f; e.FrozenT = 5f;
            r.Free.Add(e);
            return e;
        };
        var round = new[] { put(EnemyType.Grunt, new V2(70f, 10f)), put(EnemyType.Grunt, new V2(5f, -75f)), put(EnemyType.Grunt, new V2(-72f, -10f)) };
        var held = AltDummy(r, at + new V2(85f, -50f));  // kept in place: every turn goes over it
        var big = put(EnemyType.Gnomon, new V2(20f, 80f));
        var far = AltDummy(r, at + new V2(300f, 0f));
        AltPlay(r, 0.1f, false, aim);
        foreach (var e in round) e.FrozenT = 5f;
        V2 bigAt = big.Pos; V2[] was = round.Select(e => e.Pos).ToArray();
        me.Stats.CritChance = 0f;
        friend.Hp = friend.MaxHp * 0.3f;
        float aura = -friend.Hp;  // (your healing aura, on its own)
        AltPlay(r, Game.ChainWheelTo + 0.05f, false, aim);
        aura += friend.Hp;
        float h0 = held.Hp, f0 = friend.Hp;
        var shot = (byte)10;  // an enemy's plain shot, and a red one
        var fly = typeof(Game).GetMethod("SpawnBullet", NonPub);
        AltPress(r, WeaponAlt.ChainWheel, aim);
        AltPlay(r, 0.5f, true, aim);
        var plain = (Bullet)fly.Invoke(r.G, new object[] { shot, at + new V2(0f, 105f), new V2(0f, 1f), 0f, 3f, 5f, 0, false, 0f });
        var red = (Bullet)fly.Invoke(r.G, new object[] { Defs.PierceShot, at + new V2(0f, -105f), new V2(0f, -1f), 0f, 3f, 5f, 0, false, 0f });
        AltPlay(r, 0.1f, true, aim);
        Check(!r.G.Bullets.ContainsKey(plain.Id) && r.G.Bullets.ContainsKey(red.Id), "enemy shots break on the Chain Wheel, the red ones get through");
        Check(me.LiveLinks.Count == 0 && ClientSees(r, FxKind.ChainWheel), "Fire waits while it turns, and your friend sees it");
        AltPlay(r, Game.ChainWheelTo - 0.6f + 0.05f, false, aim);
        float turns = h0 - held.Hp, healed = friend.Hp - f0 - aura;
        Console.WriteLine("  chain wheel: three turns {0:0.0} on one, your friend +{1:0.0}, pushed {2}", turns, healed, string.Join(" / ", round.Select((e, i) => (e.Pos.DistanceTo(at) - was[i].DistanceTo(at)).ToString("0"))));
        Check(Math.Abs(turns - 3f * Game.ChainWheelDmg) < 0.5f, "the chain goes over an enemy three times, 12 each (" + turns.ToString("0.0") + ")");
        Check(Math.Abs(healed - 3f * Game.ChainWheelHeal) < 3f, "an ally inside is healed 10 a turn (" + healed.ToString("0.0") + ")");
        Check(round.Select((e, i) => e.Pos.DistanceTo(at) > was[i].DistanceTo(at) + 20f).All(x => x), "enemies are shoved out");
        Check(big.Hp < 1e5f && big.Pos.DistanceTo(bigAt) < 1f, "a Heavy is hurt but stands where it was");
        float h1 = held.Hp;
        AltPlay(r, Game.ChainWheelCrack - Game.ChainWheelTo + 0.1f, false, aim);
        Check(Math.Abs(h1 - held.Hp - Game.ChainWheelCrackDmg) < 0.5f && ClientSees(r, FxKind.ChainCrack), "then it's cracked down for 40, and your friend sees it");
        Check(far.Hp == 1e5f, "nothing past it is hit");
        AltPlay(r, 0.5f, false, aim);
        AltPress(r, WeaponAlt.ChainWheel, aim);
        Check(me.WheelT < 0f, "the Chain Wheel waits for its 9 s cooldown");
        me.ChainWheelReadyAt = 0f;
        AltPress(r, WeaponAlt.ChainWheel, aim);
        AltPlay(r, 0.3f, false, aim);
        Check(me.WheelT > 0f, "...and turns again after it");
        me.StunT = 0.2f;
        AltPlay(r, 0.1f, false, aim);
        Check(me.WheelT < 0f, "a stun breaks it off");
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 0);
        me.ChainWheelReadyAt = 0f; me.StunT = 0f;
        AltPress(r, WeaponAlt.ChainWheel, aim);
        Check(me.WheelT < 0f, "it does nothing with another weapon");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
