using System;
using System.Collections.Generic;

namespace Arena
{
    /// A room turret's stand-in (owner Dec 5, the turret damage audit): every standing map turret (RoomTraps.cs) has a hidden,
    /// still enemy of type EnemyType.RoomTurret at its place, so whatever finds or hurts enemies (shots, lock-ons like Arc
    /// Lightning, chains, beams, blasts, zones, melee, minions) hits the turret with no turret code of its own. Before, only
    /// bullets and five hand-wired melee paths could, and every new weapon had to remember them.
    ///   Host: SyncTurretStandIns (from TickRoomTraps) spawns one per turret, pins it there, takes away any whose turret is
    ///   gone, and turns a drop in its health into a hit on the turret (TurretWorn: trapHp, the Msg.TrapHit bar); its death
    ///   wrecks the turret (TurretStandInDown, from EnemyDied: no kill, XP or reward but the turret's coins).
    ///   Planted (IsPlanted): it doesn't hold a wave open, enemies don't bump into it, it deals no contact damage, Force Pact
    ///   and Possess can't take it; bots go for it last (BotBrain.cs). Not drawn (the turret is: RoomTrapLook.cs; IsHidden).
    ///   Its health can't go up (an enemy healer's heal is undone).
    ///   Guests get it in the snapshot like any enemy, so their lock-ons and aim find it too.
    public partial class Game
    {
        public const float TurretBarGap = 0.1f;
        readonly Dictionary<long, int> turretStandIns = new Dictionary<long, int>();  // host: a turret's TrapKey -> its stand-in's enemy id
        readonly HashSet<int> standInsKept = new HashSet<int>();
        readonly List<int> standInsGone = new List<int>();

        /// A stand-in for something drawn elsewhere: the front end draws no body, bar, shadow or marker for it.
        public static bool IsHidden(Enemy e) => e.Type == EnemyType.RoomTurret || e.Type == EnemyType.IronBall || e.GulpBy != 0;  // (swallowed: SwallowWhole.cs; an iron ball: WardenBallLook.cs)

        /// Host, every tick: one stand-in per standing turret, pinned to it, at the turret's health.
        void SyncTurretStandIns()
        {
            standInsKept.Clear();
            if (TrapsLive)
            {
                var traps = RoomTrapList;
                float full = RoomTraps.TurretHp(Wave);
                for (int i = 0; i < traps.Count; i++)
                {
                    var t = traps[i];
                    if (t.Kind != TrapKind.Turret)
                        continue;
                    long key = TrapKey(t.Pos);
                    float hp = trapHp.TryGetValue(key, out float h) ? h : full;
                    Enemy e = turretStandIns.TryGetValue(key, out int id) && Enemies.TryGetValue(id, out e) && e.Type == EnemyType.RoomTurret ? e : null;
                    if (e == null)
                    {
                        e = NewStandIn(t.Pos, full);
                        e.Hp = hp;
                        turretStandIns[key] = e.Id;
                    }
                    else if (!trapHp.ContainsKey(key) && e.Hp >= e.MaxHp)
                        e.Hp = full;  // (untouched: at the wave's full health)
                    else if (e.Hp < hp && e.Hp > 0f)
                        trapHp[key] = hp = e.Hp;  // hits landed since the last tick (a death is EnemyDied's)
                    else if (e.Hp > hp)
                        e.Hp = hp;  // (a turret takes no heals)
                    if (trapHp.ContainsKey(key) && TurretHitAgo(t.Pos) >= TurretBarGap && Math.Abs(TurretHpFrac(t.Pos) - hp / full) > 0.002f)
                        TurretWorn(t.Pos, hp);  // its bar on every screen, at most every TurretBarGap (a stream or a cone hits every tick)
                    e.MaxHp = full;
                    e.Pos = t.Pos;  // pinned: nothing pulls, shoves or pushes it out of its post
                    e.KnockLeft = V2.Zero;
                    standInsKept.Add(e.Id);
                }
            }
            standInsGone.Clear();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.RoomTurret && !standInsKept.Contains(e.Id))
                    standInsGone.Add(e.Id);  // its turret is wrecked or gone, the traps are off, or it came back in a loaded run
            foreach (int id in standInsGone)
                Enemies.Remove(id);  // (no kill, no reward)
            if (standInsGone.Count > 0 || turretStandIns.Count != standInsKept.Count)
            {
                var stale = new List<long>();
                foreach (var kv in turretStandIns)
                    if (!standInsKept.Contains(kv.Value))
                        stale.Add(kv.Key);
                foreach (long k in stale)
                    turretStandIns.Remove(k);
            }
        }

        static void StandInBrains(Brain[] t)
        {
            t[(int)EnemyType.RoomTurret] = new Brain { Move = new StillMove() };
        }

        /// A stand-in made directly: no wave health, elite, variant, trait or mutation rolls (and no random numbers used).
        Enemy NewStandIn(V2 at, float hp)
        {
            var d = Defs.Get(EnemyType.RoomTurret);
            var e = new Enemy { Id = nextEnemyId++, Type = EnemyType.RoomTurret, Def = d, Radius = d.Radius, Speed = 0f, Score = 0, MaxHp = hp, Hp = hp };
            e.Pos = e.Disp = e.Waypoint = at;
            e.FireT = 99f;
            Enemies[e.Id] = e;
            return e;
        }

        /// From EnemyDied: a stand-in shot down wrecks its turret; true if `e` was one.
        bool TurretStandInDown(Enemy e)
        {
            if (e.Type != EnemyType.RoomTurret)
                return false;
            foreach (var kv in turretStandIns)
                if (kv.Value == e.Id)
                {
                    turretStandIns.Remove(kv.Key);
                    TurretWrecked(kv.Key, e.Pos);
                    break;
                }
            Enemies.Remove(e.Id);
            return true;
        }

        /// Host, on a map reset: the stand-ins go (SyncTurretStandIns brings them back at full health).
        void DropTurretStandIns()
        {
            standInsGone.Clear();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.RoomTurret)
                    standInsGone.Add(e.Id);
            foreach (int id in standInsGone)
                Enemies.Remove(id);
            turretStandIns.Clear();
        }
    }
}
