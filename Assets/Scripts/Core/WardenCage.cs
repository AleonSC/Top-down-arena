using System;
using System.Collections.Generic;

namespace Arena
{
    /// A cage of the Warden's cage drop: a shadow that follows a player, stands still for a moment, then the cage lands there.
    public class WardenCage
    {
        public V2 Pos;        // replicated: the shadow's middle, then the cage's
        public float T;       // replicated: seconds since its shadow appeared; it lands at Game.CageWarn
        public float Left;    // replicated: seconds until it opens by itself, with someone in it
        public float Up;      // replicated: empty: seconds since it started back up (below 0: still standing)
        public int Prisoner;  // replicated: who is in it (0: nobody)
        public int Target;    // host: who its shadow follows
        public float HitAt = -9f;  // host: when a teammate's last hit counted
    }

    /// The Warden's cage drop (Lockdown, WardenTurn.Cage): he radios the tower, and three times a shadow grows on the floor under one of you
    /// (two of a team of three). One of a team is always left free: with everyone else in a cage, that drop is left out. It follows you, stands still for the last CageLock seconds, then a cage slams down.
    /// Under it, you're hurt and locked in: you can still shoot, cast and sidestep his aimed bursts, but not get out until it opens. That takes
    /// CageHold seconds; every ability you cast inside takes CageSkillCut off, every hit on the bars CageHitCut: a teammate's shot, or anyone's
    /// swing, blast or beam (the Holding Cell's rules, HoldingCell.cs). He turns on whoever is still free, and keeps off the cage. One that catches nobody goes back up. How it looks: Game/WardenCageLook.cs.
    public partial class Game
    {
        public const float CageWarn = 1.4f, CageLock = 0.6f;     // its shadow, and how long of that it stands still
        public const float CageR = 56f;                          // the cage's radius: under it as it lands, you're caught
        public const float CageHold = 4f, CageSkillCut = 1f, CageHitCut = 0.35f;
        public const float CageHitGap = 0.1f;                    // at most one hit this often (a shotgun's pellets are one hit)
        public const float CageSit = 0.4f, CageUpTime = 0.6f;    // an empty one stands this long, then is hauled up in this long
        public const int CageDrops = 3;
        const float CageFirst = 1.2f, CageEvery = 1.7f, CageDamage = 14f, CageFollow = 9f;
        const float CageShotsAt = 2.2f;                          // his aimed bursts start once he's off the radio
        const float CageClear = 240f;                            // he keeps this far off a cage with someone in it, so its bars can be shot from every side
        const float CageOut = 1.6f;                              // blinked this many radii away: you're out

        /// The cage `p` is locked in, or null.
        public WardenCage CageOf(Player p)
        {
            var w = TheWarden()?.Warden;
            if (w != null && p != null)
                foreach (var c in w.Cages)
                    if (c.Prisoner == p.Id)
                        return c;
            return null;
        }

        public static bool CageDown(WardenCage c) => c.T >= CageWarn;

        // --- The turn (host) --------------------------------------------------------------------------

        /// The turn's drops, from WardenSpecial.
        void TickCageTurn(WardenState w)
        {
            if (w.GatesSent >= CageDrops || w.TurnT < CageFirst + w.GatesSent * CageEvery)
                return;
            w.GatesSent++;
            int free = 0, up = 0;
            foreach (var p in Players.Values)
            {
                if (!p.Downed && !InCellZone(p.Pos))
                    up++;
                if (CageCanTake(w, p))
                    free++;
            }
            int drops = up > 1 ? free - 1 : free;  // (a team: someone stays free to break the bars)
            if (drops <= 0)
                return;
            for (int n = 0; n < drops; n++, free--)
            {
                int pick = rng.Next(free);
                foreach (var p in Players.Values)
                    if (CageCanTake(w, p) && pick-- == 0)
                    {
                        w.Cages.Add(new WardenCage { Pos = ClampToArena(p.Pos, CageR), Target = p.Id });
                        break;
                    }
            }
            BroadcastSound(Sfx.BossLaserWarn);
        }

        /// Up, in the arena, and neither in a cage nor with a shadow on them already.
        bool CageCanTake(WardenState w, Player p)
        {
            if (p.Downed || InCellZone(p.Pos))
                return false;
            foreach (var c in w.Cages)
                if (c.Prisoner == p.Id || !CageDown(c) && c.Target == p.Id)
                    return false;
            return true;
        }

        /// Every host tick, whatever his turn: the shadows follow, the cages land, hold and go back up.
        void TickWardenCages(WardenState w, float dt)
        {
            for (int i = w.Cages.Count - 1; i >= 0; i--)
            {
                var c = w.Cages[i];
                bool falling = !CageDown(c);
                AdvanceCage(c, dt);
                if (falling)
                {
                    Player t;
                    if (c.T < CageWarn - CageLock && Players.TryGetValue(c.Target, out t) && !t.Downed && !InCellZone(t.Pos))
                        c.Pos = V2.Lerp(c.Pos, ClampToArena(t.Pos, CageR), 1f - (float)Math.Exp(-CageFollow * dt));
                    if (CageDown(c))
                        LandCage(w, c);
                }
                else if (c.Prisoner != 0)
                {
                    Player p;
                    if (!Players.TryGetValue(c.Prisoner, out p) || p.Downed || p.Pos.FartherThan(c.Pos, CageR * CageOut))
                        OpenCage(c, false);  // gone, downed (a teammate can get to them), or blinked out
                    else if (c.Left <= 0f)
                        OpenCage(c, true);
                }
                else if (c.Up >= CageUpTime)
                    w.Cages.RemoveAt(i);
            }
        }

        /// One a landing cage locks in: as Hittable, but the grace after a hit keeps only your health safe, not you out of it (a dodge does).
        static bool CageCatches(Player p) => Hittable(p) || !p.Downed && p.InvulnT > 0f && p.InvulnT <= p.HitGraceT && p.HorseId == 0 && !SacOn(p);

        void LandCage(WardenState w, WardenCage c)
        {
            Player caught = null;
            foreach (var p in Players.Values)
                if (CageCatches(p) && p.Pos.CloserThan(c.Pos, CageR) && !Caged(w, p) && (caught == null || p.Pos.DistanceSq(c.Pos) < caught.Pos.DistanceSq(c.Pos)))
                    caught = p;
            BroadcastFx(FxKind.Ring, c.Pos, new Rgba(0.75f, 0.82f, 0.95f), CageR + 34f, 0.35f, Sfx.BossCage);
            if (caught == null)
            {
                c.Up = -CageSit;
                return;
            }
            if (Hittable(caught))
                Damage(caught, CageDamage, "The Warden (cage)");
            if (caught.Downed)
            {
                c.Up = -CageSit;
                return;
            }
            c.Prisoner = caught.Id;
            c.Left = CageHold;
            var boss = TheWarden();  // and he turns on someone who's still free
            if (boss.TargetId == caught.Id)
                foreach (var p in Players.Values)
                    if (!p.Downed && !InCellZone(p.Pos) && !Caged(w, p))
                    {
                        boss.TargetId = p.Id;
                        boss.RetargetT = CageHold;
                        break;
                    }
            DoLog("a cage lands on player " + caught.Id);
        }

        /// Where he walks between crosses: `goal`, or as near it as leaves the cages room (CageClear).
        static V2 CageRoom(WardenState w, V2 from, V2 goal)
        {
            foreach (var c in w.Cages)
                if (c.Prisoner != 0 && goal.CloserThan(c.Pos, CageClear))
                    goal = c.Pos + (from.CloserThan(c.Pos, 1f) ? new V2(0f, -1f) : (from - c.Pos).Normalized()) * CageClear;
            return goal;
        }

        static bool Caged(WardenState w, Player p)
        {
            foreach (var c in w.Cages)
                if (c.Prisoner == p.Id)
                    return true;
            return false;
        }

        void OpenCage(WardenCage c, bool burst)
        {
            DoLog("the cage on player " + c.Prisoner + " opens");
            c.Prisoner = 0;
            c.Left = 0f;
            c.Up = 0f;
            BroadcastFx(burst ? FxKind.Boom : FxKind.Ring, c.Pos, new Rgba(1f, 0.82f, 0.35f), CageR + 20f, 0.35f, burst ? Sfx.BossCrack : Sfx.Clang);
        }

        /// Host, as an ability is cast (Abilities.cs): inside a cage it takes CageSkillCut off.
        void CageSkillUsed(Player p)
        {
            var c = CageOf(p);
            if (c != null)
                c.Left = Math.Max(0f, c.Left - CageSkillCut);
        }

        /// Host, in PlayerShotHits: a teammate's shot on the bars. The prisoner's own go out between them, and so do shots that heal.
        bool CageHit(Bullet b)
        {
            var w = TheWarden()?.Warden;
            if (w == null || w.Cages.Count == 0)
                return false;
            foreach (var c in w.Cages)
                if (c.Prisoner != 0 && c.Prisoner != b.Owner && b.Pos.CloserThan(c.Pos, CageR + b.Radius))
                {
                    TakeCageHit(c);
                    return b.HealAlly <= 0f && b.WardAlly <= 0f && !b.Medicine && !b.Talisman && b.Kind != Defs.SanguineShot;
                }
            return false;
        }

        /// Host: a blast, a swing or a beam (GateLockStrike's callers) that reaches the bars.
        void CageStrike(WardenState w, Func<V2, bool> reaches)
        {
            foreach (var c in w.Cages)
            {
                if (c.Prisoner == 0)
                    continue;
                bool hit = reaches(c.Pos);
                for (int k = 0; k < 8 && !hit; k++)
                    hit = reaches(c.Pos + V2.FromAngle(k * MathX.Tau / 8f) * CageR);
                if (hit)
                    TakeCageHit(c);
            }
        }

        void TakeCageHit(WardenCage c)
        {
            if (hostClock - c.HitAt < CageHitGap)
                return;  // (the shot still stops on it)
            c.HitAt = hostClock;
            c.Left = Math.Max(0f, c.Left - CageHitCut);
            BroadcastFx(FxKind.Spark, c.Pos, new Rgba(0.85f, 0.9f, 1f), 18f, 0.15f, Sfx.Hit);
        }

        // --- Every game -------------------------------------------------------------------------------

        /// Its clocks (the host's, and clients' between snapshots).
        static void AdvanceCage(WardenCage c, float dt)
        {
            bool down = CageDown(c);
            c.T += dt;
            if (down && c.Prisoner != 0)
                c.Left = Math.Max(0f, c.Left - dt);
            else if (down)
                c.Up += dt;
        }

        /// Your own game: the bars hold you in.
        void WardenCageHold(Player me)
        {
            var c = me.Downed ? null : CageOf(me);
            if (c == null)
                return;
            V2 d = me.Pos - c.Pos;
            float room = CageR - me.Def.BodyR * 0.6f, far = d.Length;
            if (far > room && far < CageR * CageOut)
                me.Pos = c.Pos + d * (room / far);
        }

        static void SyncCages(NetSync s, WardenState w)
        {
            int n = w.Cages.Count;
            s.Byte(ref n);
            if (s.Reading)
            {
                while (w.Cages.Count > n)
                    w.Cages.RemoveAt(w.Cages.Count - 1);
                while (w.Cages.Count < n)
                    w.Cages.Add(new WardenCage());
            }
            foreach (var c in w.Cages)
            {
                s.Vec(ref c.Pos);
                s.Float(ref c.T);
                s.Float(ref c.Left);
                s.Float(ref c.Up);
                s.Int(ref c.Prisoner);
            }
        }

        // --- Bots -------------------------------------------------------------------------------------

        /// A cage about to land covers `p` in `t` seconds (seen `react` seconds after its shadow stands still).
        static bool CageDanger(List<WardenCage> cages, V2 p, float t, float pad, float react)
        {
            foreach (var c in cages)
                if (!CageDown(c) && c.T >= CageWarn - CageLock + react && c.T + t >= CageWarn - 0.3f && p.CloserThan(c.Pos, CageR + pad))
                    return true;
            return false;
        }

        /// A bot's game: locked in a cage it casts everything it has; with a teammate in one, it walks into range and shoots the bars.
        void CageBot(Player me, ref V2 move, ref V2 aimAt, ref bool firing, bool[] held)
        {
            var w = TheWarden()?.Warden;
            if (w == null || w.Cages.Count == 0 || me.Downed)
                return;
            if (CageOf(me) != null)
            {
                for (int i = 0; i < held.Length; i++)
                    held[i] = MathX.Fmod(botT + i * 0.29f, 0.9f) < 0.12f;
                return;
            }
            WardenCage near = null;
            foreach (var c in w.Cages)
                if (c.Prisoner != 0 && c.Left > 0.6f && (near == null || c.Pos.DistanceSq(me.Pos) < near.Pos.DistanceSq(me.Pos)))
                    near = c;
            if (near == null)
                return;
            aimAt = near.Pos;
            firing = true;
            if (me.Pos.FartherThan(near.Pos, CageR + Math.Max(20f, Math.Min(360f, WeaponRange(me) * 0.75f))))
                move = (near.Pos - me.Pos).Normalized();
            me.Aim = (aimAt - me.Pos).Angle;
        }
    }
}
