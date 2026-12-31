using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Healer Knight's fourth weapon, the Vowguard (Vowguard.cs, VowguardMotion.cs).
static partial class Program
{
    /// The chains: packed, saved and sent with the run's start to every game; each stance plays its own chain in order and
    /// round again; Valor links light Faith and a finisher spends it; Alt switches stance and both keep their place; Sanctuary
    /// is slower and its shield stops small shots at the front only; the heals, ward and dome; Cover Ally's guard; the parry
    /// starts both chains over; the other screen sees the stance and the places.
    static void VowguardTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);

        // the pack, its line in the profile, and what is refused
        var V = new[] { VgMove.EdgeCut, VgMove.RisingCut, VgMove.VowLance };
        var S = new[] { VgMove.Halo, VgMove.Rampart };
        var pack = VowguardMotion.Pack(V, S);
        Check(VowguardMotion.Valid(pack) && VowguardMotion.Chain(pack, 0).SequenceEqual(V) && VowguardMotion.Chain(pack, 1).SequenceEqual(S), "a chain pair packs and unpacks");
        Check(VowguardMotion.SamePack(VowguardMotion.FromLine(VowguardMotion.ToLine(pack)), pack), "and goes through the profile's line unchanged (" + VowguardMotion.ToLine(pack) + ")");
        Check(!VowguardMotion.Valid(VowguardMotion.Pack(new[] { VgMove.Halo }, S)), "a Sanctuary move in the Valor chain is refused");
        Check(!VowguardMotion.Valid(VowguardMotion.Pack(V, new[] { VgMove.Slam })), "and so is the switch's Slam in a chain");
        Check(!VowguardMotion.Valid(VowguardMotion.Pack(Enumerable.Repeat(VgMove.EdgeCut, 11).ToArray(), S)), "and a chain of 11");
        Check(VowguardMotion.Valid(VowguardMotion.Pack(Enumerable.Repeat(VgMove.EdgeCut, 10).ToArray(), S)), "10 is fine");
        Check(VowguardMotion.SamePack(VowguardMotion.FromLine("Nonsense;Junk"), VowguardMotion.DefaultPack), "a broken line loads as the default chains");
        Check(VowguardMotion.SamePack(VowguardMotion.FromLine("EdgeCut,LungeThrust;RallyTap,AegisDome"), VowguardMotion.DefaultPack), "and so does one saved with the old moves");
        Check(VowguardMotion.Chain(VowguardMotion.DefaultPack, 0).SequenceEqual(new[] { VgMove.EdgeCut, VgMove.BackCut, VgMove.RisingCut, VgMove.ShieldToss, VgMove.VowLance })
            && VowguardMotion.Chain(VowguardMotion.DefaultPack, 1).SequenceEqual(new[] { VgMove.Halo, VgMove.Rampart }), "the default chains are the owner's picks");
        // the drawn motion (Radiant): same ends as the host's poses, a hold on each hit, still done on time
        foreach (var mv in VowguardMotion.Moves)
        {
            VgPose hostA = VowguardMotion.PoseAt(mv, 0f), drawnA = VowguardMotion.ShownPoseAt(mv, 0f), hostB = VowguardMotion.PoseAt(mv, 1f), drawnB = VowguardMotion.ShownPoseAt(mv, 1f);
            bool same = Math.Abs(hostA.Sword - drawnA.Sword) < 0.01f && Math.Abs(hostB.Sword - drawnB.Sword) < 0.01f && Math.Abs(hostB.ShieldD - drawnB.ShieldD) < 0.01f;
            bool stop;
            bool onTime = Math.Abs(VowguardMotion.ShownT(mv, mv.Dur, out stop) - mv.Dur) < 0.001f && VowguardMotion.ShownT(mv, 0f, out stop) == 0f;
            if (!same || !onTime || mv.Id != VowguardMotion.Moves[(int)mv.Id].Id)
                Check(false, mv.Name + "'s drawn motion starts and ends with the host's");
        }
        var cut = VowguardMotion.Of(VgMove.EdgeCut);
        bool held;
        float hitAt = cut.Hits[0].T * cut.Dur, shownMid = VowguardMotion.ShownT(cut, hitAt + 0.03f, out held);
        Check(held && Math.Abs(shownMid - hitAt) < 0.001f, "Edge Cut's drawing holds on its hit (" + shownMid.ToString("0.000") + " s shown at " + (hitAt + 0.03f).ToString("0.000") + ")");
        Check(VowguardMotion.ShownPoseAt(cut, 0.12f).Sword > VowguardMotion.PoseAt(cut, 0.12f).Sword, "and pulls the sword back before the cut");
        foreach (var preset in VowguardMotion.Presets)
            Check(VowguardMotion.Valid(VowguardMotion.Pack(preset[0], preset[1])), "every preset is a valid pair");

        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 3 };
        var prof = new Profile { VgChain = pack };
        host.Game.ProfileOverride = prof;
        HostAs(host, port, false, "Shield", Role.Healer, 3, 0, Kit.Knight);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true);
        Check(me.Weapon.Id == WeaponId.Vowguard && me.Weapon.Melee && Defs.WeaponCount(Role.Healer, Kit.Knight) == 4, "the Healer Knight's fourth key is the Vowguard (" + me.Weapon.Id + ")");
        Check(VowguardMotion.SamePack(me.VgChain, pack) && VowguardMotion.SamePack(client.Game.Players[1].VgChain, pack), "your chains reach the run on both screens");

        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f), far = from + new V2(400f, 0f);
        var dummies = new HashSet<int>();
        Func<EnemyType, V2, Enemy> Spawn = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            dummies.Add(d.Id);
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<V2, V2, Bullet> Shot = (at, vel) => (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, at, vel, 0f, 4f, 5f, 0, false, 0f });
        V2 allyAt = from + new V2(-80f, 40f);
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; ally.Pos = allyAt; client.Game.Players[2].Pos = allyAt; queue.Clear();
                foreach (var id in g.Enemies.Keys.Where(id => !dummies.Contains(id)).ToList()) g.Enemies.Remove(id);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = far, Fire = fire && f < 2, WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        };
        Action Press = () => { me.FireCd = 0f; Step(dt * 2f, true, false); };
        Action Clear = () => { queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear(); dummies.Clear(); };
        float mult = me.Stats.DmgMult;
        me.Stats.AuraRangeMult = 0f;  // (the Healer's aura off, so a heal measured is the move's own)
        Clear();

        // Valor: Edge Cut, Rising Cut, Vow Lance, in order; the links light Faith, the finisher spends it
        var d1 = Spawn(EnemyType.Brute, from + new V2(90f, 0f));
        float[] want = { 16f, 16f, 40f + Game.VgFaithDmg * 2f };
        for (int k = 0; k < 3; k++)
        {
            float before = d1.Hp;
            if (k == 2)
            {
                d1.AirT = 0f;  // (Rising Cut threw it: back on the floor, or the Lance's hit gets the air bonus)
                allyAt = from + new V2(220f, 10f);
                ally.Hp = ally.MaxHp * 0.4f;
            }
            float allyWas = ally.Hp;
            Press();
            Check(me.VgMoveId == (byte)V[k] && me.VgAtV == (k + 1) % 3, "press " + (k + 1) + " is " + VowguardMotion.Of(V[k]).Name + " (next " + me.VgAtV + ")");
            Step(VowguardMotion.Of(V[k]).Dur + 0.1f, false, false);
            float took = before - d1.Hp;
            Check(Math.Abs(took - want[k] * mult) < 1f, VowguardMotion.Of(V[k]).Name + " deals " + want[k] + " to an enemy 90 px ahead (" + took.ToString("0.#") + ")");
            if (k < 2)
                Check(me.VgFaith == k + 1, "and lights a Faith (" + me.VgFaith + ")");
            else
                Check(Math.Abs(ally.Hp - allyWas - (10f + Game.VgFaithHeal * 2f)) < 0.6f, "Vow Lance heals an ally it crosses, more for the Faith (+" + (ally.Hp - allyWas).ToString("0.#") + ")");
        }
        Check(me.VgFaith == 0, "the finisher spent the Faith");
        Check(g.Effects.Any(e => e.Kind == FxKind.VgStep && Math.Round(e.Radius) == 100 + (int)VgMove.VowLance), "each step is sent as FxKind.VgStep (id 1, the move)");

        // Rising Cut throws a small foe up
        Clear();
        var small = Spawn(EnemyType.Grunt, from + new V2(70f, 0f));
        me.VgAtV = 1; Press(); Step(0.25f, false, false);
        Check(Game.Airborne(small), "Rising Cut throws a small foe into the air");

        // the chain's window: a long wait starts it over; a short one keeps the place
        Step(2f, false, false);
        Press(); Step(0.5f, false, false);
        Check(me.VgAtV == 1, "after a step the chain waits at step 2");
        Step(Game.VgChainWindow + 0.2f, false, false);
        Check(me.VgAtV == 0, "but " + Game.VgChainWindow + " s idle and it starts over");

        // Shield Toss: three foes of four, then the hurt ally, then home
        Clear();
        me.VgChain = VowguardMotion.Pack(new[] { VgMove.ShieldToss }, S);
        var foes = new[] { Spawn(EnemyType.Brute, from + new V2(140f, 0f)), Spawn(EnemyType.Brute, from + new V2(220f, 80f)), Spawn(EnemyType.Brute, from + new V2(280f, -40f)), Spawn(EnemyType.Brute, from + new V2(340f, 60f)) };
        allyAt = from + new V2(-80f, 40f);
        ally.Hp = ally.MaxHp * 0.4f;
        me.VgFaith = 0; me.VgAtV = 0;
        float ally0 = ally.Hp;
        Press(); Step(0.2f, false, false);
        Check(g.Effects.Any(e => e.Kind == FxKind.VgToss), "Shield Toss sends the shield flying (FxKind.VgToss)");
        Step(1.4f, false, false);
        int struck = foes.Count(f => Math.Abs(f.MaxHp - f.Hp - VowguardMotion.TossDmg * mult) < 1f), spared = foes.Count(f => f.Hp == f.MaxHp);
        Check(struck == VowguardMotion.TossHops && spared == 1, "it bounces through 3 foes, 14 each (" + struck + " struck, " + spared + " spared)");
        Check(Math.Abs(ally.Hp - ally0 - VowguardMotion.TossHeal) < 0.6f, "and mends the hurt ally on the way home (+" + (ally.Hp - ally0).ToString("0.#") + ")");
        Check(me.VgFaith == 3, "a Faith a foe (" + me.VgFaith + ")");

        // Valor's shield doesn't guard
        Clear();
        var b0 = Shot(from + new V2(60f, 0f), new V2(-300f, 0f));
        Step(0.25f, false, false);
        Check(!g.Bullets.ContainsKey(b0.Id) && Game.VgGuardHalf(me) == 0f, "in Valor the shield doesn't guard (the shot reached you)");

        // Alt: Sanctuary with a Slam: small shots round you pop and foes are shoved; slower; both places kept
        Clear();
        me.VgChain = pack;
        me.VgAtV = 2;
        float speed = me.Speed;
        var near = Spawn(EnemyType.Grunt, from + new V2(0f, 80f));
        var back = Shot(from + new V2(-100f, 0f), new V2(20f, 0f));
        Step(dt * 4f, false, true);
        Check(me.VgStance == 1 && me.VgMoveId == (byte)VgMove.Slam, "Alt switches to Sanctuary with a Slam");
        Step(0.4f, false, false);
        Check(!g.Bullets.ContainsKey(back.Id), "which pops a small shot behind you");
        Check(near.Pos.DistanceTo(from) > 100f, "and shoves a foe away (" + near.Pos.DistanceTo(from).ToString("0") + " px)");
        Check(Math.Abs(me.Speed - speed * Game.VgSanctSlow) < 0.5f, "you walk at 80% in it (" + me.Speed.ToString("0") + " of " + speed.ToString("0") + ")");
        Check(client.Game.Players[1].VgStance == 1 && client.Game.Players[1].VgAtV == 2, "the other screen sees the stance and the Valor place");

        // Sanctuary's guard: a small shot in front stops and lights Faith; one from behind doesn't
        Clear();
        byte faith = me.VgFaith = 0;
        var b1 = Shot(from + new V2(60f, 5f), new V2(-300f, 0f));
        Step(0.2f, false, false);
        Check(!g.Bullets.ContainsKey(b1.Id) && me.VgFaith == faith + 1, "a small shot at the front stops on the shield and lights a Faith (" + me.VgFaith + ")");
        Shot(from + new V2(-60f, 0f), new V2(300f, 0f));
        Step(0.2f, false, false);
        Check(me.VgFaith == faith + 1, "one from behind isn't stopped (Faith " + me.VgFaith + ")");

        // Halo: ward, heal and push
        Clear();
        var pushed = Spawn(EnemyType.Grunt, from + new V2(0f, -100f));
        allyAt = from + new V2(-80f, 40f);
        ally.Hp = ally.MaxHp * 0.4f; ally.ShieldHp = 0f;
        float allyHp = ally.Hp;
        me.VgFaith = 2; me.VgAtS = 0;
        Press();
        Check(me.VgMoveId == (byte)VgMove.Halo && me.VgAtS == 1 && me.VgAtV == 2, "Fire plays Sanctuary's own first step, the Halo, and Valor keeps its place");
        Step(0.7f, false, false);
        Check(ally.ShieldHp >= VowguardMotion.WardAmt - 0.01f, "the Halo wards an ally near you (" + ally.ShieldHp.ToString("0") + ")");
        Check(Math.Abs(ally.Hp - allyHp - (10f + Game.VgFaithHeal * 2f)) < 0.6f, "and heals them, more for the Faith (+" + (ally.Hp - allyHp).ToString("0.#") + ")");
        Check(pushed.Pos.DistanceTo(from) > 130f, "and pushes a foe out (" + pushed.Pos.DistanceTo(from).ToString("0") + " px)");

        // Rampart: a wall ahead that stops shots coming in, wider than the shield, and heals behind it
        Clear();
        me.VgFaith = 0;
        Press(); Step(0.4f, false, false);
        Check(g.Effects.Any(e => e.Kind == FxKind.VgWall), "Rampart raises a wall (FxKind.VgWall)");
        V2 wide = V2.FromAngle(1.15f);  // (outside the shield's 50 degrees, inside the wall's 74)
        var b2 = Shot(from + wide * 130f, wide * -300f);
        var out2 = Shot(from + new V2(20f, 0f), new V2(200f, 0f));
        Step(0.25f, false, false);
        Check(!g.Bullets.ContainsKey(b2.Id) && me.VgFaith == 0, "a shot coming in stops on the wall, out past the shield's reach");
        Check(g.Bullets.ContainsKey(out2.Id), "one going out from behind it flies on");
        ally.Hp = ally.MaxHp * 0.4f;
        allyHp = ally.Hp;
        Step(1f, false, false);
        Check(ally.Hp - allyHp > 2.5f && ally.Hp - allyHp < 3.6f, "an ally behind it heals about 3 a second (+" + (ally.Hp - allyHp).ToString("0.#") + ")");
        Step(VowguardMotion.WallLife, false, false);
        g.Bullets.Clear();
        var late = Shot(from + wide * 130f, wide * -300f);
        Step(0.25f, false, false);
        Check(me.VgFaith == 0 && late.Pos.DistanceTo(from) < 70f || !g.Bullets.ContainsKey(late.Id) && me.VgFaith == 0, "the wall is gone after 3 s");

        // the parry starts both chains over
        me.VgAtV = 2; me.VgAtS = 1;
        typeof(Game).GetMethod("ResetAttackChains", flags).Invoke(g, new object[] { me });
        Check(me.VgAtV == 0 && me.VgAtS == 0, "raising the parry sends both chains back to their first step");

        // Alt back to Valor: the shield snaps out and back; a second switch inside the cooldown is plain
        Clear();
        Step(Game.VgAltCd, false, false);
        var line = Spawn(EnemyType.Brute, from + new V2(180f, 0f));
        float lineHp = line.Hp;
        Step(dt * 4f, false, true);
        Check(me.VgStance == 0 && me.VgMoveId == (byte)VgMove.Snap, "Alt goes back to Valor with a Snap");
        Step(0.5f, false, false);
        Check(Math.Abs(lineHp - line.Hp - Game.VgSnapDmg * mult) < 1f, "the flung shield deals 20 down the line (" + (lineHp - line.Hp).ToString("0.#") + ")");
        Step(dt * 4f, false, true); Step(0.4f, false, false);
        Check(me.VgStance == 1 && me.VgMoveId == (byte)VgMove.Slam, "the Slam is ready again by now");
        byte count = me.VgCount;
        Step(dt * 4f, false, true); Step(0.4f, false, false);
        Check(me.VgStance == 0 && me.VgCount == count, "but the Snap is still cooling, so that switch is plain");
    }
}
