using System;
using System.Collections.Generic;

namespace Arena
{
    /// Catcher's Mitt: the Flak Mount's rework (Docs/CallingWeaponsRework.md, `flak-b`).
    ///   - It catches the nearest enemy bullet within FlakMountReachOf every FlakMountEvery s (TickFlakMount): the bullet is gone, and one more light goes round over your shoulder
    ///     (Player.CallingN, replicated, MittHolds at most).
    ///   - Full, with an enemy within MittThrow: it winds up (MittWind s, catching nothing), then throws them all at once in a fan (Defs.CaughtShot, MittDmg each), dealt out
    ///     among the enemies nearest you: each homes in on its own (TickCaught).
    ///   - Return Fire (the capstone): each one thrown back bursts on what it hits, MittBurst wide, for MittBurstShare of its damage.
    /// Its look: Game/Views/Models/MittMoves.cs.
    public partial class Game
    {
        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] FlakMountCards() => new[]
        {
            Call(Role.Tank, CallingId.FlakMount, "Call the Flak Mount", "Calling: a mitt on your shoulder for the rest of the run catches enemy bullets near you. At 10 it throws them all back, homing"),
            CallCard(Role.Tank, CallingId.FlakMount, "Quick Traverse", "The Flak Mount catches 30% faster", s => s.FlakMountRate += 0.3f),
            CallCard(Role.Tank, CallingId.FlakMount, "Wide Arc", "The Flak Mount reaches 60 px further", s => s.FlakMountReach += 60f),
            Capstone(Role.Tank, CallingId.FlakMount, "Return Fire", "Each bullet the Flak Mount throws back bursts on what it hits", s => s.ReturnFire = true),
        };

        public const float FlakMountEvery = 0.45f, FlakMountReach = 170f;

        public const int MittHolds = 10;
        public const float MittDmg = 14f, MittThrow = 900f, MittWind = 0.45f, MittFan = 1.7f, MittSpeed = 640f, MittTurn = 9f, MittLife = 1.5f, MittShove = 22f, MittBurst = 34f, MittBurstShare = 0.6f;

        readonly Dictionary<int, int> caughtFor = new Dictionary<int, int>();  // host: bullet id -> the enemy it's for
        readonly List<int> caughtGone = new List<int>();
        readonly List<Enemy> mittFoes = new List<Enemy>();

        void TickFlakMount(Player p, float dt)
        {
            if (p.MittT > 0f)
            {
                var at = NearestEnemy(p.Pos, by: p.Id);
                if (at != null)
                    p.MountAim = (at.Pos - p.Pos).Angle;
                if ((p.MittT -= dt) <= 0f)
                    MittThrows(p);
                return;
            }
            if (p.CallingN >= MittHolds && NearestEnemy(p.Pos, MittThrow, by: p.Id) != null)
            {
                p.MittT = MittWind;
                CallFx(p, CallMittWind, p.Pos, 0f, Sfx.MittWind);
                return;
            }
            if ((p.CallingCd -= dt) > 0f)
                return;
            Bullet best = null;
            float bestD = FlakMountReachOf(p);
            foreach (var o in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(o.Kind) || Defs.Unblockable(o.Kind))
                    continue;
                float d = o.Pos.DistanceTo(p.Pos);
                if (d < bestD)
                {
                    bestD = d;
                    best = o;
                }
            }
            if (best == null)
                return;
            p.CallingCd = FlakMountEvery / p.Stats.FlakMountRate;
            p.MountAim = (best.Pos - p.Pos).Angle;
            p.CallingN = Math.Min(MittHolds, p.CallingN + 1);
            CallFx(p, CallMittCatch, best.Pos, p.CallingN, Sfx.MittCatch);
            KillBullet(best.Id);
        }

        void MittThrows(Player p)
        {
            int n = p.CallingN;
            V2 from = MountPos(p);
            var e = NearestEnemy(p.Pos, by: p.Id);
            float aim = e != null ? (e.Pos - from).Angle : p.Aim;
            p.MittT = 0f;
            p.CallingN = 0;
            p.CallingCd = FlakMountEvery / p.Stats.FlakMountRate;
            p.MountAim = aim;
            CallFx(p, CallMittThrow, from, aim, Sfx.MittThrow);
            mittFoes.Clear();
            foreach (var o in FoesInCircle(p.Pos, MittThrow, by: p.Id))
                if (Targetable(o))
                    mittFoes.Add(o);
            mittFoes.Sort((a, b) => p.Pos.DistanceSq(a.Pos).CompareTo(p.Pos.DistanceSq(b.Pos)));
            int among = Math.Min(n, mittFoes.Count);
            mittFoes.Sort(0, among, Comparer<Enemy>.Create((a, b) => MathX.WrapPi((a.Pos - from).Angle - aim).CompareTo(MathX.WrapPi((b.Pos - from).Angle - aim))));  // (left to right, as they fan out)
            shotSfx = Sfx.None;  // (one throw, one sound)
            for (int i = 0; i < n; i++)
            {
                float a = aim + (n < 2 ? 0f : (i / (n - 1f) - 0.5f) * MittFan);
                var b = SpawnBullet(Defs.CaughtShot, from, V2.FromAngle(a) * (MittSpeed * (i % 2 == 0 ? 1f : 0.84f)), 0f, MittLife, MittDmg * p.Stats.DmgMult, p.Id);
                b.CallShot = (byte)CallingId.FlakMount;
                b.Pulled = true;  // (the host steers it: SendSteer)
                b.Homing = 0f;    // (it has its own way home, Homing Rounds or not)
                if (b.Sent != null)
                    b.Sent.Homing = 0f;
                if (among > 0)
                    caughtFor[b.Id] = mittFoes[i * among / n].Id;
            }
            shotSfx = null;
        }

        /// Host, every tick before bullets move (PrepareNinjaBullets): each turns toward the one it's for, or if that one's gone the nearest to it.
        void TickCaught(float dt)
        {
            if (!IsHost || caughtFor.Count == 0)
                return;
            caughtGone.Clear();
            mittFoes.Clear();
            foreach (var kv in caughtFor)
            {
                Bullet b;
                Enemy e;
                if (!Bullets.TryGetValue(kv.Key, out b) || !TryFoe(kv.Value, out e) && (e = NearestEnemy(b.Pos, MittThrow, by: b.Owner)) == null)
                {
                    caughtGone.Add(kv.Key);
                    continue;
                }
                V2 to = e.Pos - b.Pos;
                float turn = MittTurn * dt * (to.Length < 90f ? 2.5f : 1f), off = MathX.WrapPi(to.Angle - b.Vel.Angle);  // (close up it can't swing round and round them)
                b.Vel = V2.FromAngle(b.Vel.Angle + Math.Max(-turn, Math.Min(turn, off))) * b.Vel.Length;
            }
            foreach (int id in caughtGone)
                caughtFor.Remove(id);
        }

        /// From CallShotHit: one thrown back has hit.
        void MittHits(Player p, Bullet b, Enemy e)
        {
            Shove(e, b.Vel.Normalized() * MittShove);
            float r = p.Stats.ReturnFire ? MittBurst * AreaMult(p) : 0f;
            CallFx(p, CallMittHit, b.Pos, r);
            if (r <= 0f)
                return;
            foreach (var o in FoesInCircle(b.Pos, r, by: p.Id))
                if (o.Id != e.Id && Targetable(o))
                    HurtEnemy(o, b.Dmg * MittBurstShare, p.Id);
        }

        public static float FlakMountReachOf(Player p) => FlakMountReach + p.Stats.FlakMountReach;
    }

    public partial class Player
    {
        public float MittT;  // host: s left of the Catcher's Mitt's wind-up (0: not winding up)
    }
}
