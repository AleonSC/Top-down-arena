using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Warden's iron ball, the first thing he does in every phase (Count, Lockdown, Riot, Last Stand): he slams his baton down
    /// (WardenState.CallT, IronCall s: no other move) and a ball on a chain drops beside each player. Its place follows you until IronLock s
    /// before it lands; IronSnap s in, its shackle snaps shut on you: a dodge as it does (or being IronGrab away) escapes it. Shackled, you
    /// walk at IronSlow and haul it about on IronReach px of chain: it has weight, rolls on and slides. It hurts nobody and never lets go by itself:
    /// shoot the ball apart (anyone can). It also goes with the phase, the Warden, and a player who's downed or taken to a Holding Cell.
    ///   The ball is an enemy (EnemyType.IronBall), so whatever finds or hurts enemies hits it with no code of its own; planted (Turnkey.cs
    ///   IsPlanted) and drawn by its own look (IsHidden; Game/WardenBallLook.cs). LinkId: its player, PhaseT: its age, Phase: BallFalling..BallMissed
    ///   (SyncIronBall). The host moves it; each player's own game slows them (IronBallSlow).
    public partial class Game
    {
        public const float IronCall = 1.2f, IronFall = 0.55f, IronLand = 1.5f, IronLock = 0.25f, IronSnap = 1.95f, IronLinger = 0.6f;
        public const float IronSlow = 0.62f, IronReach = 105f, IronGrab = 260f;
        public const byte BallFalling = 0, BallLanded = 1, BallOn = 2, BallMissed = 3;
        const float IronHaul = 300f, IronLost = IronReach * 3f;  // the most the chain's pull rolls it at; left this far behind (a portal, a wall in between), it's put down beside you
        static readonly V2 IronBeside = new V2(-78f, 26f);

        readonly List<Enemy> ironScratch = new List<Enemy>();

        static void IronBallBrains(Brain[] t)
        {
            t[(int)EnemyType.IronBall] = new Brain { Move = new StillMove() };  // (TickIronBalls moves it)
        }

        /// The ball shackled to `p`, or null.
        public Enemy IronBallOf(Player p)
        {
            if (p != null)
                foreach (var e in EnemiesOf(EnemyType.IronBall))
                    if (e.Phase == BallOn && e.LinkId == p.Id && e.Hp > 0f && StillIn(e))
                        return e;
            return null;
        }

        /// How fast you walk with it on (your own game moves you).
        float IronBallSlow(Player me) => IronBallOf(me) != null ? IronSlow : 1f;

        // --- Host -------------------------------------------------------------------------------------

        /// A phase starts: he slams his baton, and a ball comes down on everyone up.
        void CallIronBalls(Enemy boss, WardenState w)
        {
            w.BallsCalled = true;
            w.CallT = IronCall;
            ClearIronBalls();
            foreach (var p in Players.Values)
                if (!p.Downed && !InCellZone(p.Pos))
                    NewIronBall(p);
            BroadcastSound(Sfx.BossLaserWarn);
            DoLog("the Warden calls down " + CountIronBalls() + " iron balls");
        }

        int CountIronBalls()
        {
            int n = 0;
            foreach (var e in EnemiesOf(EnemyType.IronBall))
                if (StillIn(e))
                    n++;
            return n;
        }

        /// Made directly, as a turret's stand-in is: no elite, variant or trait rolls (and no random numbers used). Its health grows with the
        /// wave but not with the party: everyone has their own.
        Enemy NewIronBall(Player p)
        {
            var d = Defs.Get(EnemyType.IronBall);
            float hp = SpawnHp(EnemyType.IronBall, Wave) / Math.Max(0.01f, PartyHpScale(false));
            var e = new Enemy { Id = nextEnemyId++, Type = EnemyType.IronBall, Def = d, Radius = d.Radius, Speed = 0f, Score = 0, MaxHp = hp, Hp = hp };
            e.Pos = e.Disp = e.Waypoint = ClampToArena(p.Pos + IronBeside, d.Radius);
            e.FireT = 99f;
            e.SpawnT = IronLand;  // (nothing can hit it in the air)
            e.LinkId = p.Id;
            Enemies[e.Id] = e;
            return e;
        }

        /// Every host tick, whatever his turn (WardenSpecial).
        void TickIronBalls(float dt)
        {
            ironScratch.Clear();
            foreach (var e in EnemiesOf(EnemyType.IronBall))
                if (StillIn(e) && e.Hp > 0f)
                    ironScratch.Add(e);
            foreach (var e in ironScratch)
            {
                Player p;
                Players.TryGetValue(e.LinkId, out p);
                bool gone = p == null || p.Downed || InCellZone(p.Pos);
                e.PhaseT += dt;
                switch (e.Phase)
                {
                    case BallFalling:
                        if (!gone && e.PhaseT < IronLand - IronLock)
                            e.Pos = e.Disp = ClampToArena(p.Pos + IronBeside, e.Radius);
                        if (e.PhaseT >= IronLand)
                        {
                            e.Phase = BallLanded;
                            e.SpawnT = 0f;
                            BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.6f, 0.3f), 60f, 0.3f, Sfx.BossCage);
                        }
                        break;
                    case BallLanded:
                        if (e.PhaseT < IronSnap)
                            break;
                        bool caught = !gone && CageCatches(p) && p.Pos.CloserThan(e.Pos, IronGrab);
                        e.Phase = caught ? BallOn : BallMissed;
                        BroadcastFx(FxKind.Spark, caught ? p.Pos : e.Pos, new Rgba(0.75f, 0.82f, 0.95f), 26f, 0.3f, Sfx.Clang);
                        DoLog(caught ? "an iron ball is shackled to player " + p.Id : "an iron ball's shackle misses");
                        break;
                    case BallOn:
                        if (gone)
                            Enemies.Remove(e.Id);
                        else
                            HaulIronBall(e, p, dt);
                        break;
                    case BallMissed:
                        if (e.PhaseT >= IronSnap + IronLinger)
                            Enemies.Remove(e.Id);
                        break;
                }
            }
        }

        /// The ball on its chain: slack, it rolls to a stop; taut, it's hauled along after its player.
        void HaulIronBall(Enemy e, Player p, float dt)
        {
            float ticks = Math.Min(2f, dt * 60f);
            V2 to = p.Pos - e.Pos;
            float far = to.Length;
            if (far > IronLost)
            {
                e.Pos = e.Disp = ClampToArena(p.Pos - to / far * IronReach, e.Radius);
                e.BallVel = V2.Zero;
                return;
            }
            if (far > IronReach)
            {
                V2 d = to / far;
                float need = Math.Min((far - IronReach) / Math.Max(0.001f, dt), IronHaul);
                e.BallVel += d * (Math.Max(0f, need - e.BallVel.Dot(d)) * Math.Min(1f, 0.22f * ticks));
                e.Pos += d * ((far - IronReach) * Math.Min(1f, 0.16f * ticks));
            }
            e.Pos = ClampToArena(e.Pos + e.BallVel * dt, e.Radius);  // (walls: MoveEnemy)
            float speed = e.BallVel.Length;
            e.BallVel = speed < 0.5f ? V2.Zero : e.BallVel * Math.Max(0f, 1f - (0.9f + 34f / speed) * dt);
        }

        /// The phase is over (StartWardenTransition), or a new one's balls are coming.
        void ClearIronBalls()
        {
            ironScratch.Clear();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.IronBall)
                    ironScratch.Add(e);
            foreach (var e in ironScratch)
                Enemies.Remove(e.Id);
        }

        /// From EnemyDied: a ball shot apart lets its player go (no kill, no reward), and the Warden's own death lets everyone go. True if `e` was a ball.
        bool IronBallDown(Enemy e)
        {
            if (e.Type == EnemyType.Warden)
                ClearIronBalls();
            if (e.Type != EnemyType.IronBall)
                return false;
            Enemies.Remove(e.Id);
            BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.6f, 0.3f), 70f, 0.35f, Sfx.BossCrack);
            DoLog("the iron ball on player " + e.LinkId + " breaks");
            return true;
        }

        // --- Every game -------------------------------------------------------------------------------

        void SyncIronBall(NetSync s, Enemy e)
        {
            s.Float(ref e.PhaseT);
            s.Int(ref e.LinkId);
        }
    }
}
