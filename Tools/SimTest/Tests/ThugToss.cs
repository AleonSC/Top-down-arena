using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

static partial class Program
{
    /// A fight with nobody in it but these, each held where it's put till the wave starts: a Thug at `at`, Rioters at `rioters`; you (player 1) at `home`, the friend out of it.
    sealed class ThugFight
    {
        public Session[] S; public Game G, Guest; public Player Me; public Enemy Thug; public List<Enemy> Rioters = new List<Enemy>(); public V2 Home;
        readonly FieldInfo queue = typeof(Game).GetField("spawnQueue", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly MethodInfo Spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance),
            Hurt = typeof(Game).GetMethod("HurtEnemy", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Enemy), typeof(float), typeof(int) }, null);
        static readonly FieldInfo Src = typeof(Game).GetField("dmgSrc", BindingFlags.NonPublic | BindingFlags.Instance);
        public readonly HashSet<Enemy> Mine = new HashSet<Enemy>();

        public ThugFight(float dt, int wave, V2 home, V2 at, params V2[] rioters)
        {
            S = StartPlain(dt, wave);
            G = S[0].Game; Guest = S[1].Game; Me = G.Players[1]; Home = home;
            Run(S, dt, 8f, () => G.State == MatchState.Fighting);
            foreach (var x in S) x.Game.Bot = false;  // (they stand where they are put)
            foreach (var e in G.Enemies.Values) e.Hp = 0f;
            Clean();
            Run(S, dt, 0.2f);
            Thug = Add(EnemyType.Thug, at);
            Thug.Hp = Thug.MaxHp = 1000f;
            foreach (var r in rioters)
                Rioters.Add(Add(EnemyType.Rioter, r));
            Run(S, dt, 15f, () => G.State == MatchState.Fighting, () => { Clean(); Put(at, rioters); });
            Put(at, rioters);
        }

        public Enemy Add(EnemyType type, V2 at)
        {
            var e = (Enemy)Spawn.Invoke(G, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Traits = 0; e.Variant = EnemyVariant.None; e.Hp = e.MaxHp = 200f;
            Mine.Add(e);
            return e;
        }

        public void Put(V2 at, V2[] rioters)
        {
            Thug.Pos = at; Thug.LarderStage = Game.LarderIdle; Thug.LarderCd = 0f; Thug.ChargeCd = 0f; Thug.TossCd = 0f; Thug.ThugHeld = 0; Thug.ThugHeld = 0;
            for (int i = 0; i < Rioters.Count; i++) { Rioters[i].Pos = rioters[i]; Rioters[i].Phase = 2; }  // (no bottles)
        }

        public void Hit(Enemy e, float dmg) => Hurt.Invoke(G, new object[] { e, dmg, 0 });

        /// Your own weapon's hit (one that can count as a counter).
        public void WeaponHit(Enemy e, float dmg)
        {
            object was = Src.GetValue(G);
            Src.SetValue(G, "weapon");
            Hurt.Invoke(G, new object[] { e, dmg, 1 });
            Src.SetValue(G, was);
        }

        /// Nobody else, no shots, you on your spot and whole.
        public void Clean()
        {
            ((List<EnemyType>)queue.GetValue(G)).Clear(); ClearSquads(G);
            foreach (var o in G.Enemies.Values) if (!Mine.Contains(o)) o.Hp = 0f;
            G.Bullets.Clear();
            G.Players[2].Downed = true; Me.InvulnT = 0f; Me.Pos = Home;
        }
    }

    /// The Rioter Toss (ThugToss.cs).
    static void ThugTossTest(float dt)
    {
        V2 home = new V2(800f, 450f), at = home + new V2(-240f, 0f), near = at + new V2(-90f, 30f);

        // Standing still you're hit, once, where the ring stopped; he can't be hurt in its hands, and gets up after.
        var f = new ThugFight(dt, 1, home, at, near);
        var r = f.Rioters[0]; f.Thug.ChargeCd = 100f;
        float held = 0f, highest = 0f, guestHigh = 0f, t = 0f, grabbed = -1f, locked = -1f, landed = -1f, hurt = 0f, prev = f.Me.Hp; int hits = 0; bool rHurt = false; var spot = V2.Zero; float slid = 0f;
        byte last = 0;
        Run(f.S, dt, 5f, () => landed >= 0f && t > landed + 0.3f, () =>
        {
            t += dt; f.Clean(); if (landed < 0f) f.Thug.ChargeCd = 100f;
            if (f.Me.Hp < prev - 0.5f) { hits++; hurt += prev - f.Me.Hp; } prev = f.Me.Hp;
            if (f.Thug.LarderStage == Game.ThugHefting && last == 0) grabbed = t;
            if (Game.HeldUp(r)) { held += dt; float hp = r.Hp; f.Hit(r, 20f); rHurt |= r.Hp < hp; }
            highest = Math.Max(highest, Game.AirHeight(r));
            Enemy gr; if (f.Guest.Enemies.TryGetValue(r.Id, out gr)) guestHigh = Math.Max(guestHigh, Game.AirHeight(gr));
            if (f.Thug.LarderStage == Game.ThugTossing) { if (last != Game.ThugTossing) { locked = t; spot = f.Thug.ThugSpot; } slid = Math.Max(slid, spot.DistanceTo(f.Thug.ThugSpot)); }
            if (locked >= 0f && landed < 0f && r.TossBy == 0 && r.AirT <= 0f && !Game.HeldUp(r)) landed = t;
            last = f.Thug.LarderStage;
        });
        Console.WriteLine("  toss: grabbed {0:0.00} s, ring stops {1:0.00}, lands {2:0.00}; held {3:0.00} s, up to {4:0} px (guest {5:0}); {6} hit(s) for {7:0}; he's {8:0} px from the ring", grabbed, locked, landed, held, highest, guestHigh, hits, hurt, r.Pos.DistanceTo(spot));
        Check(grabbed >= 0f && landed > 0f, "it calls a Rioter over and throws him");
        Check(landed - locked > 0.9f && landed - locked < 1.15f, "the ring stops about a second before he lands");
        Check(slid < 1f && spot.CloserThan(home, 2f), "on where you were");
        Check(hits == 1 && Math.Abs(hurt - Game.TossDamage) < 1.5f, "standing still, he lands on you once");
        Check(held > 0.9f && !rHurt, "nothing hurts him in its hands");
        Check(highest > 50f && guestHigh > 45f, "he's lifted and thrown in every game");
        Check(r.Hp > 0f && r.Pos.CloserThan(spot, 30f) && r.FrozenT > 0.2f, "he comes down on the ring, stunned and alive");
        Run(f.S, dt, 1.2f, null, () => { f.Clean(); f.Me.Hp = f.Me.MaxHp; });
        Check(r.FrozenT <= 0f, "then fights on");
        Check(f.Thug.TossCd > 0f, "the next throw waits");

        // Out of the ring once it stops: missed.
        f.Thug.Hp = f.Thug.MaxHp; bool thrown = false; float hp0 = 0f; t = 0f; landed = -1f;
        f.Put(at, new[] { near }); r.FrozenT = r.StunT = 0f; f.Me.Hp = f.Me.MaxHp;
        Run(f.S, dt, 4f, () => landed >= 0f, () =>
        {
            f.Clean(); if (f.Thug.LarderStage == 0) f.Thug.ChargeCd = 100f;
            if (f.Thug.LarderStage == Game.ThugTossing) { if (!thrown) hp0 = f.Me.Hp; thrown = true; }
            if (thrown) f.Me.Pos = home + new V2(0f, 80f);
            if (thrown && r.TossBy == 0 && r.AirT <= 0f && !Game.HeldUp(r)) landed = 1f;
        });
        Check(thrown && landed > 0f && f.Me.Hp >= hp0 - 0.5f, "out of the ring, he misses you");

        // Hurt it enough while it has him up: it drops him and both are dazed.
        f.Put(at, new[] { near }); r.FrozenT = r.StunT = 0f; f.Thug.Hp = f.Thug.MaxHp; bool struck = false; float dazed = 0f, moved = 0f; V2 stood = V2.Zero; hp0 = f.Me.Hp;
        Run(f.S, dt, 4f, null, () =>
        {
            f.Clean(); f.Thug.ChargeCd = 100f; if (struck) f.Thug.TossCd = 9f;
            if (f.Thug.LarderStage == Game.ThugAloft && !struck) { struck = true; f.Hit(f.Thug, f.Thug.MaxHp * (Game.ThugDropShare + 0.01f)); stood = f.Thug.Pos; }
            if (f.Thug.LarderStage == Game.ThugFumbled) { dazed += dt; moved = Math.Max(moved, f.Thug.Pos.DistanceTo(stood)); }
        });
        Console.WriteLine("  dropped: dazed {0:0.00} s, moved {1:0.0} px meanwhile", dazed, moved);
        Check(struck && Math.Abs(dazed - Game.FumbleDaze) < 0.1f && moved < 20f, "enough damage while it has him up: it drops him and stands dazed");
        Check(f.Me.Hp >= hp0 - 0.5f, "and nobody lands on you");

        // One well-timed hit while it holds him (a counter hit) does it too, however small.
        f.Put(at, new[] { near }); r.FrozenT = r.StunT = 0f; f.Thug.Hp = f.Thug.MaxHp; struck = false; bool fumbled = false; int counters = f.Me.Run.Counters;
        Run(f.S, dt, 4f, null, () =>  // (till the daze is over)
        {
            f.Clean(); f.Thug.ChargeCd = 100f; if (struck) f.Thug.TossCd = 9f;
            if (f.Thug.LarderStage == Game.ThugAloft && !struck) { struck = true; f.WeaponHit(f.Thug, 5f); fumbled = f.Thug.LarderStage == Game.ThugFumbled; }
        });
        Check(struck && fumbled && f.Me.Run.Counters == counters + 1, "a counter hit makes it drop him");

        // Killed with him in the air: he lands on nobody. None near it: no throw.
        f.Put(at, new[] { near }); r.FrozenT = r.StunT = 0f; f.Thug.Hp = f.Thug.MaxHp; bool dead = false; hp0 = f.Me.Hp; float after = 0f;
        Run(f.S, dt, 5f, () => after > 1f, () =>
        {
            f.Clean(); f.Thug.ChargeCd = 100f;
            if (r.TossBy != 0 && !dead) { dead = true; f.Thug.Hp = 0f; }
            if (dead) { after += dt; r.Pos = r.AirT > 0f ? r.Pos : at; }
        });
        Check(dead && f.Me.Hp >= hp0 - 0.5f && !Game.HeldUp(r) && r.TossBy == 0, "its Thug killed, he hurts nobody");
        f = new ThugFight(dt, 1, home, at, at + new V2(-Game.TossGrab - 260f, 0f));
        bool grab = false;
        Run(f.S, dt, 0.8f, null, () => { f.Clean(); f.Thug.ChargeCd = 100f; f.Rioters[0].Pos = f.Thug.Pos + new V2(-Game.TossGrab - 60f, 0f); grab |= f.Thug.LarderStage >= Game.ThugHefting; });
        Check(!grab, "no Rioter near it, no throw");

        // A Guard's to bat (GuardBat.cs), or a Thug's to throw: never both.
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        MethodInfo free = typeof(Game).GetMethod("Free", F, null, new[] { typeof(Enemy) }, null), ball = typeof(Game).GetMethod("NearBall", F);
        var guard = f.Add(EnemyType.Guard, at); r = f.Rioters[0];
        r.FrozenT = r.StunT = r.DazeT = r.AirT = 0f; r.KnockLeft = V2.Zero; guard.Pos = at; r.Pos = at + new V2(30f, 0f); f.Thug.LarderStage = Game.LarderIdle; f.Thug.ThugHeld = 0;
        bool bothFree = (bool)free.Invoke(f.G, new object[] { r }) && ball.Invoke(f.G, new object[] { guard }) == r;
        r.BatBy = guard.Id;
        bool guards = !(bool)free.Invoke(f.G, new object[] { r });
        r.BatBy = 0; f.Thug.LarderStage = Game.ThugHefting; f.Thug.ThugHeld = r.Id;
        bool thugs = ball.Invoke(f.G, new object[] { guard }) == null;
        Check(bothFree && guards && thugs, "a Rioter in a Guard's hands isn't a Thug's to take, nor the other way round");
    }

    /// The Bull Rush through its own prisoners and into a wall (ThugPunch.cs).
    static void ThugRushTest(float dt)
    {
        V2 home = new V2(900f, 450f), at = home + new V2(-250f, 0f);
        var f = new ThugFight(dt, 1, home, at, at + new V2(110f, 6f));
        var r = f.Rioters[0]; f.Thug.TossCd = 100f; float up = 0f, hp = r.Hp, stun = 0f; V2 was = r.Pos; float shoved = 0f; bool rushed = false;
        Run(f.S, dt, 3f, () => rushed && f.Thug.LarderStage == 0, () =>
        {
            f.Clean(); f.Thug.TossCd = 100f; f.Me.Hp = f.Me.MaxHp;
            if (!Game.Airborne(r) && shoved == 0f && !rushed) r.Pos = was;
            rushed |= Game.ThugRushing(f.Thug);
            up = Math.Max(up, Game.AirHeight(r)); stun = Math.Max(stun, r.StunT); shoved = Math.Max(shoved, Math.Abs(r.Pos.Y - was.Y));
        });
        Console.WriteLine("  bowled over: up {0:0} px, {1:0} px aside, stunned {2:0.0} s", up, shoved, stun);
        Check(rushed && up > 25f && shoved > 40f && stun > 1.3f && r.Hp >= hp, "a Rioter in its way is thrown aside, stunned and unhurt");

        // Into the arena's edge.
        home = new V2(Game.Width - 40f, 450f); at = home + new V2(-200f, 0f);
        f = new ThugFight(dt, 1, home, at);
        float idle = f.Thug.Hp; f.Hit(f.Thug, 10f); idle -= f.Thug.Hp; f.Thug.Hp = f.Thug.MaxHp;
        float dazed = 0f, extra = 0f; bool away = false;
        Run(f.S, dt, 6f, null, () =>
        {
            f.Clean(); f.Thug.TossCd = 100f;
            away |= f.Thug.LarderStage == Game.ThugLocked && f.Thug.LarderT < 0.1f;
            if (away) f.Me.Pos = home + new V2(-20f, 200f);
            if (Game.ThugCrashedOut(f.Thug)) { if (dazed == 0f) { float h = f.Thug.Hp; f.Hit(f.Thug, 10f); extra = h - f.Thug.Hp; f.Thug.Hp = f.Thug.MaxHp; } dazed += dt; }
        });
        Enemy gt; f.Guest.Enemies.TryGetValue(f.Thug.Id, out gt);
        Console.WriteLine("  into a wall: dazed {0:0.00} s, hit for {1:0.0} (idle {2:0.0}), plates gone {3} (guest {4})", dazed, extra, idle, f.Thug.ThugBare, gt != null && gt.ThugBare);
        Check(Math.Abs(dazed - Game.CrashDaze) < 0.1f, "into a wall, it's dazed");
        Check(Math.Abs(extra / idle - Game.CrashMult) < 0.03f, "and takes more meanwhile");
        Check(f.Thug.ThugBare && gt != null && gt.ThugBare, "its plates are gone, in every game");
        f.Thug.LarderStage = Game.ThugAiming; f.Thug.LarderT = 0.5f;
        Check(!Game.ThugArmored(f.Thug), "so its next charge has no armour");
    }
}
