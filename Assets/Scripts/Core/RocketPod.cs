using System;
using System.Collections.Generic;

namespace Arena
{
    /// Missile Circus: the Rocket Pod's rework (Docs/CallingWeaponsRework.md, `pod-a`).
    ///   - Fire: the salvo goes out in one tight plait, straight at the cursor; after PodTogether s, or as soon as somebody is near, it comes undone and each rocket goes for an enemy of its own.
    ///   - Alt, Missile Circus (CallingAlts.cs): a laser sweeps over whoever is near the cursor, a mark a rocket (CircusEach at most on one that isn't big; the rest on the floor round them).
    ///     The rockets go straight up off the shoulder, over, and down on their marks, wherever those have gone by then. Walk as you like; a stun before one is off loses it.
    /// The host steers the salvo (Bullet.Pulled). Its look: Game/Views/Models/CircusMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef RocketPodDef() => new WeaponDef
        {
            Damage = 25f, FireInterval = 1.8f, Speed = 440f, Life = 1.5f, BotRange = 380f,
            Id = WeaponId.RocketPod, Calling = CallingId.RocketPod, Kit = Kit.Soldier, Role = Role.Dps, Sound = Sfx.RocketPodShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FirePod(p, aim, muzzle, dmg, extra),
            BotAlt = PodBotAlt,
            Name = "Rocket Pod",
            Desc = "Primary Fire: Plait. The salvo flies out wound together, then comes undone at the crowd, each rocket after an enemy of its own.\n\nAlternative Fire: Missile Circus. Sweep a laser over the enemies near the cursor; a dozen rockets climb, loop over and come down on their marks.",
            AreaDesc = "blasts 25% wider",
            ExtraDesc = "+1 rocket a salvo",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] RocketPodCards() => new[]
        {
            Call(Role.Dps, CallingId.RocketPod, "Call the Rocket Pod", "Calling: a Rocket Pod joins your weapon: press Swap weapon to switch. Salvos of 6 rockets that fly as one, then split at the crowd. Its Alternative Fire marks enemies and drops a dozen on them"),
            CallCard(Role.Dps, CallingId.RocketPod, "Extra Tubes", "+2 rockets a salvo, and in the Missile Circus", s => s.PodExtra += 2),
            CallCard(Role.Dps, CallingId.RocketPod, "Warheads", "Rocket blasts are 30% wider and hit 15% harder", s => { s.PodBlastMult += 0.3f; s.PodDmgMult += 0.15f; }),
            Capstone(Role.Dps, CallingId.RocketPod, "Cluster Payload", "Each rocket bursts into 2 bomblets", s => s.PodCluster = true),
        };

        // DPS
        public const float PodSpread = 0.9f, PodTurn = 4.5f, PodBlast = 38f;
        public const int PodRockets = 6;

        public const float PodTogether = 0.42f, PodSplits = 78f, PodSeek = 330f;
        public const int CircusRockets = 12, CircusEach = 3;
        public const float CircusCd = 10f, CircusFar = 460f, CircusR = 230f, CircusDmg = 16f, CircusSoft = 8f;
        public const float CircusMark = 0.1f, CircusMarkStep = 0.03f, CircusUp = 0.64f, CircusUpStep = 0.035f, CircusFlight = 0.78f, CircusDone = 1.5f;  // s after the press; its flight's length, s

        sealed class PodFlight
        {
            public float T;
            public int Target, K;
            public bool Apart;
        }

        sealed class CircusRocket
        {
            public int Owner, In;
            public V2 At;
            public float Up, Down;  // hostClock
        }

        readonly Dictionary<int, PodFlight> podFlights = new Dictionary<int, PodFlight>();  // host: bullet id -> its flight
        readonly List<CircusRocket> circus = new List<CircusRocket>();                      // host: marked, or on its way
        readonly List<int> podGone = new List<int>();
        readonly List<Enemy> podFoes = new List<Enemy>();

        /// When rocket `k` leaves, s after the press; and how long after it's marked.
        public static float CircusGoes(int k) => CircusUp + CircusUpStep * k;
        public static float CircusWait(int k) => CircusGoes(k) - CircusMark - CircusMarkStep * k;

        public static int CircusCount(Player p) => CircusRockets + p.Stats.PodExtra;

        void FirePod(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            int n = PodRockets + p.Stats.PodExtra + extra;
            for (int i = 0; i < n; i++)
            {
                var b = SpawnBullet(Defs.PodRocket, muzzle, V2.FromAngle(aim) * w.Speed, 0f, w.Life, w.Damage * dmg * p.Stats.PodDmgMult, p.Id);
                b.Splash = PodBlast * AreaMult(p) * p.Stats.PodBlastMult;
                b.Burst = 1;
                b.CallShot = (byte)CallingId.RocketPod;
                b.Pulled = true;  // (the host steers it: SendSteer)
                b.Homing = 0f;
                if (b.Sent != null)
                    b.Sent.Homing = 0f;
                podFlights[b.Id] = new PodFlight { K = i };
                if (p.Stats.PodCluster)
                    SetFrags(b, 2, Defs.GrenadeShot, w.Damage * 0.4f * dmg, 220f, 0.25f, 30f * AreaMult(p), false);
            }
        }

        /// Host, every tick before bullets move (PrepareNinjaBullets).
        void TickPodFlights(float dt)
        {
            if (!IsHost || podFlights.Count == 0)
                return;
            podGone.Clear();
            foreach (var kv in podFlights)
            {
                var f = kv.Value;
                Bullet b;
                if (!Bullets.TryGetValue(kv.Key, out b))
                {
                    podGone.Add(kv.Key);
                    continue;
                }
                f.T += dt;
                if (!f.Apart)
                {
                    Enemy near = f.T < PodTogether ? NearestEnemy(b.Pos, PodSplits, by: b.Owner) : null;
                    if (f.T < PodTogether && near == null)
                        continue;
                    f.Apart = true;
                    f.Target = PodPick(b, f.K);
                    if (f.Target == 0)
                        b.Vel = V2.FromAngle(b.Vel.Angle + ((f.K % 6) / 5f - 0.5f) * PodSpread) * b.Vel.Length;  // (nobody: they fan out)
                }
                Enemy e;
                if (f.Target == 0 || !TryFoe(f.Target, out e) || !Targetable(e))
                {
                    e = f.Target == 0 ? null : NearestEnemy(b.Pos, PodSeek, by: b.Owner);
                    if (e == null)
                        continue;
                    f.Target = e.Id;
                }
                V2 to = e.Pos - b.Pos;
                float turn = PodTurn * 2f * dt * (to.Length < 90f ? 2.5f : 1f), off = MathX.WrapPi(to.Angle - b.Vel.Angle);
                b.Vel = V2.FromAngle(b.Vel.Angle + Math.Max(-turn, Math.Min(turn, off))) * b.Vel.Length;
            }
            foreach (int id in podGone)
                podFlights.Remove(id);
        }

        /// Whose rocket `k` is: one each of those ahead, nearest first, round and round.
        int PodPick(Bullet b, int k)
        {
            podFoes.Clear();
            foreach (var e in FoesInCircle(b.Pos, PodSeek, by: b.Owner))
                if (Targetable(e) && (e.Pos - b.Pos).Dot(b.Vel) > -20f * b.Vel.Length)
                    podFoes.Add(e);
            if (podFoes.Count == 0)
                return 0;
            V2 at = b.Pos;
            podFoes.Sort((x, y) => at.DistanceSq(x.Pos).CompareTo(at.DistanceSq(y.Pos)));
            return podFoes[k % podFoes.Count].Id;
        }

        // --- Alt: Missile Circus ---

        static V2 CircusSpot(Player p, V2 to)
        {
            V2 way = to - p.Pos;
            return way.Length <= CircusFar ? to : p.Pos + way.Normalized() * CircusFar;
        }

        void HostCircus(Player p, V2 target)
        {
            V2 c = p.CallTo = CircusSpot(p, target);
            p.Marks.Clear();
            podFoes.Clear();
            foreach (var e in FoesInCircle(c, CircusR, by: p.Id))
                if (Targetable(e))
                    podFoes.Add(e);
            podFoes.Sort((x, y) => c.DistanceSq(x.Pos).CompareTo(c.DistanceSq(y.Pos)));
            int n = CircusCount(p);
            for (int round = 0; p.Marks.Count < n && round < n; round++)
            {
                bool any = false;
                foreach (var e in podFoes)
                    if (p.Marks.Count < n && (round < CircusEach || Heavy(e)))
                    {
                        any = true;
                        p.Marks.Add(e.Id);
                    }
                if (!any)
                    break;
            }
            while (p.Marks.Count < n)
                p.Marks.Add(0);  // (the floor round the cursor)
        }

        void TickCircusCast(Player p, float was)
        {
            for (int k = 0; k < p.Marks.Count; k++)
            {
                float t = CircusMark + CircusMarkStep * k;
                if (was >= t || p.CallT < t)
                    continue;
                Enemy e;
                bool on = p.Marks[k] != 0 && Enemies.TryGetValue(p.Marks[k], out e);
                V2 at = on ? Enemies[p.Marks[k]].Pos : ClampToArena(p.CallTo + V2.FromAngle(k * 2.4f) * (26f + 17f * (float)Math.Sqrt(k)), 10f);
                circus.Add(new CircusRocket { Owner = p.Id, In = on ? p.Marks[k] : 0, At = at, Up = hostClock + CircusWait(k), Down = hostClock + CircusWait(k) + CircusFlight });
                CallFx(p, CallMark, at, (on ? p.Marks[k] : 0) * 32f + k, k % 2 == 0 ? Sfx.CircusMark : Sfx.None);
            }
            if (was < CircusUp && p.CallT >= CircusUp)
                BroadcastSound(Sfx.CircusUp);
        }

        /// Host, every tick: those on their way.
        void TickCircus()
        {
            for (int i = circus.Count - 1; i >= 0; i--)
            {
                var r = circus[i];
                Player p;
                Enemy e;
                if (!Players.TryGetValue(r.Owner, out p) || hostClock < r.Up && p.CallT <= 0f)
                {
                    circus.RemoveAt(i);  // (cut short before it was off)
                    continue;
                }
                if (r.In != 0 && Enemies.TryGetValue(r.In, out e) && e.Hp > 0f)
                    r.At = e.Pos;
                else
                    r.In = 0;
                if (hostClock < r.Down)
                    continue;
                circus.RemoveAt(i);
                CircusLands(p, r);
            }
        }

        void CircusLands(Player p, CircusRocket r)
        {
            float blast = PodBlast * AreaMult(p) * p.Stats.PodBlastMult, dmg = CircusDmg * p.Stats.DmgMult * p.Stats.PodDmgMult;
            CallFx(p, CallCircusHit, r.At, blast, Sfx.CircusLand);
            string src = CreditTo("weapon");
            bool any = false;
            foreach (var e in FoesInCircle(r.At, blast, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                float hit = e.Id == r.In || r.In == 0 ? dmg : dmg * (CircusSoft / CircusDmg);  // (half to those beside its mark)
                V2 away = AwayFrom(e.Pos, r.At, V2.FromAngle(p.Aim));
                HurtEnemy(e, hit, p.Id);
                ModHit(e, p.Id, hit, Defs.PodRocket, away);
                Shove(e, away * 10f);
            }
            dmgSrc = src;
            if (any)
                p.Run.ShotsHit++;
            PropBlast(r.At, blast, p.Id);
            if (!p.Stats.PodCluster)
                return;
            float turn = RandAngle();
            for (int i = 0; i < 2; i++)
            {
                V2 d = V2.FromAngle(turn + MathX.Pi * i);
                var b = SpawnSecondary(Defs.GrenadeShot, r.At + d * 6f, d * 220f, 0.25f, dmg * 0.4f, p.Id);
                b.Splash = 30f * AreaMult(p);
                b.Bomblet = true;
                b.Burst = 1;
            }
        }

        /// WeaponDef.BotAlt: three or more together, or a big one.
        static bool PodBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || g.callLocalCd > 0f || v.ShootD > CircusFar)
                return false;
            if (!g.Tap(Heavy(e) || g.EnemiesNear(e.Pos, 160f) >= 3, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public readonly List<int> Marks = new List<int>();  // host: the enemies its Missile Circus marks, in order (0: the floor; RocketPod.cs)
    }
}
