using System;
using System.Collections.Generic;

namespace Arena
{
    /// Leech Tendrils (Hemomancer Tank): the Thresher (picked from Docs/LeechTendrilsRework.md). One press, or Fire held, is the whole move:
    ///   - three tendrils reach for the nearest enemies in the arc ahead (ThreshArc) and bite (ThreshBite), ThreshSeize s after the press;
    ///   - the first is slammed down to one side of your cursor, the second to the other (ThreshSlam; a lone one is used for both), each hitting all in ThreshR;
    ///   - then all of them are whirled up, cracked together overhead and driven into the floor at your cursor (ThreshDriveMult in ThreshDriveR), which
    ///     throws them out and up, and heals you ThreshHeal if it hits anyone.
    /// Whoever is held is stunned, and in the air while it's swung (Launch.cs). Heavies, bosses and what never moves (or another player already carries) are
    /// bitten but not lifted: the tendrils come down on them instead. With nobody in reach the tendrils do the slamming themselves.
    /// You can walk and aim meanwhile; each slam's spot is settled at its ThreshLock. A parry, a stun, going down, the Alt or another weapon drops everyone.
    /// The host plays it (Player.Thresh, TickThresher). Every screen gets FxKind.Thresh: the press, whom it seized, and each spot as it's settled, and works
    /// out the same ways through the air from them (ThreshAt; Game/Views/Models/LeechMoves.cs).
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef LeechTendrilsDef() => new WeaponDef
        {
            Damage = 19f, FireInterval = ThreshBaseInterval, Reach = 160f, Grow = 20f, BotRange = 130f,
            Id = WeaponId.LeechTendrils, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 2, Sound = Sfx.LeechLash,
            BotAlt = LeechTendrilsBotAlt,
            Range = (g, p, w, x) => g.ThreshReach(p),
            Name = "Leech Tendrils",
            Desc = "Primary Fire: Thresher, tendrils seize 3 enemies and use them as flails: one slammed down left, one right, then all of them cracked together overhead and driven into the floor at your cursor, healing you.\n\nAlternative Fire: Swallow Whole, a giant leech swallows up to 5 enemies at your cursor, heals you for each, and spits them out as a cannonball (9 s cooldown). It latches on to a boss or a heavy, drinks, and rips itself off.",
            ExtraDesc = "+1 tendril, +20 px reach and +15% damage",
            AreaDesc = "the slams, the bite and the cannonball 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef LeechTendrilsCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.LeechTendrils }, MaxStacks = 2, Name = "Hungry Tendrils", Desc = "Leech Tendrils heal you 30% more and hit 15% harder",
            Apply = s => { s.LeechDrainMult += 0.3f; s.LeechBlastBonus += 0.15f; } };

        public const float ThreshSeize = 0.26f, ThreshSlam1 = 0.6f, ThreshSlam2 = 0.87f, ThreshCrack = 1.24f, ThreshDrive = 1.46f, ThreshTime = 1.72f;  // s after the press; until the next one
        public const float ThreshPick = 0.14f, ThreshBaseInterval = 1.72f;  // when it picks whom to seize; the weapon's FireInterval these times are for
        public static readonly float[] ThreshLock = { 0.36f, 0.66f, 1.06f }, ThreshHit = { ThreshSlam1, ThreshSlam2, ThreshDrive };  // when each slam's spot is settled, and when it lands
        public const float ThreshR = 60f, ThreshDriveR = 95f, ThreshArc = 100f * MathX.Pi / 180f, ThreshHeal = 12f, ThreshFxTail = 1.1f;
        public const int ThreshTendrils = 3, ThreshMost = 8;  // seized at once (+1 an extra projectile or Barrage stack)
        const float ThreshBite = 0.5f, ThreshDriveMult = 2f, ThreshMore = 0.15f;  // x the weapon's Damage; an extra projectile or Barrage: this much harder
        const float ThreshNear = 80f, ThreshSide = 44f, ThreshKnock = 36f, ThreshHop = 0.35f, ThreshShove = 54f, ThreshAir = 0.55f, ThreshKept = 0.4f;  // ...with longer than that to wait, a press isn't kept
        /// FxKind.Thresh's Pos2.Y: the press; a slam's spot settled (+ which); dropped. From ThreshFxHold: 10 x how many are lifted + which, and from ThreshFxLatch those that aren't.
        public const int ThreshFxStart = 0, ThreshFxSpot = 1, ThreshFxCut = 4, ThreshFxHold = 100, ThreshFxLatch = 200;
        static Rgba LtRed => Defs.BulletColor(Defs.LeechShot);

        /// How far the tendrils reach (and how far out they can slam), from the middle of you. Velocity and Piercing Rounds stretch it.
        public float ThreshReach(Player p) => p.Def.BodyR + (p.Weapon.Reach + p.Weapon.Grow * ExtraShots(p)) * p.Stats.ShotSpeedMult * PierceReach(p);

        /// How wide a slam hits (`i`: 2 is the drive). Homing Rounds widen it.
        public static float ThreshRadius(Player p, int i) => (i == 2 ? ThreshDriveR : ThreshR) * AreaMult(p);

        float LeechPower(Player p) => p.Stats.DmgMult * (1f + ThreshMore * (ExtraShots(p) + p.Stats.Fan)) * (1f + p.Stats.LeechBlastBonus);  // (Hungry Tendrils: harder)

        // --- Their ways through the air ------------------------------------------------------------------------------------------

        [ThreadStatic] static float[] threshKeys;  // when, x, y, off the floor, how it gets there (0 stops, 1 goes through, 2 runs into it, 3 is flung from it)

        static int ThreshKey(float[] k, int n, float t, V2 at, float z, int how)
        {
            k[n] = t; k[n + 1] = at.X; k[n + 2] = at.Y; k[n + 3] = z; k[n + 4] = how;
            return n + 5;
        }

        /// Is the `k`th of `n` lifted used for slam `i`? (A lone one for both.)
        public static bool ThreshFlail(int k, int n, int i) => i == 2 || k % 3 == i || n == 1;

        /// Where the `k`th of `n` lifted is at `t`, and how high: seized at `from`, by a player at `you`, for the slams at `spots`.
        public static V2 ThreshAt(int k, int n, float t, V2 from, V2 you, V2[] spots, out float z)
        {
            var q = threshKeys ?? (threshKeys = new float[65]);
            V2 on = from, heap = V2.FromAngle(0.6f + k * MathX.Tau / Math.Max(1, n)) * (n > 1 ? 9f : 0f);
            int c = ThreshKey(q, 0, ThreshSeize, on, 0f, 0);
            for (int i = 0; i < 2; i++)
            {
                if (!ThreshFlail(k, n, i))
                    continue;
                V2 to = spots[i] + (k > 2 ? heap : V2.Zero), over = you + ((on - you) + (to - you)) * 0.42f;
                c = ThreshKey(q, c, ThreshLock[i], V2.Lerp(on, you, i == 0 ? 0.08f : 0f), i == 0 ? 2f : 0f, 0);  // (a tug; then up over your head, and down)
                c = ThreshKey(q, c, ThreshHit[i] - 0.12f, over, 112f, 1);
                c = ThreshKey(q, c, ThreshHit[i], to, 0f, 2);
                on = to;
            }
            V2 mid = spots[2];
            float lift = ThreshSlam2 + 0.09f, ring = (spots[2] - you).Angle + (k % 3 == 0 ? -0.4f : k % 3 == 1 ? 2.3f : -1.57f) + 0.5f * (k / 3);
            c = ThreshKey(q, c, lift, on, 0f, 0);
            c = ThreshKey(q, c, ThreshLock[2], V2.Lerp(on, you, 0.1f), 8f + 12f * (k % 3), 0);
            c = ThreshKey(q, c, ThreshCrack - 0.09f, mid + V2.FromAngle(ring) * 54f, 92f + 3f * k, 1);
            c = ThreshKey(q, c, ThreshCrack, mid + heap * 0.6f, 104f + 4f * (k % 3), 2);
            c = ThreshKey(q, c, ThreshCrack + 0.12f, mid + heap * 0.6f, 124f + 4f * (k % 3), 1);
            c = ThreshKey(q, c, ThreshDrive, mid + heap, 0f, 2);
            return KeyedWay(q, c / 5, t, out z);
        }

        /// The point at `t` on a way of `n` keys of five numbers (threshKeys).
        public static V2 KeyedWay(float[] k, int n, float t, out float z)
        {
            int a = 0;
            if (t >= k[n * 5 - 5])
            {
                z = k[n * 5 - 2];
                return new V2(k[n * 5 - 4], k[n * 5 - 3]);
            }
            while (a < n - 2 && k[a * 5 + 5] < t)
                a++;
            float t0 = k[a * 5], t1 = k[a * 5 + 5], d = t1 - t0, u = MathX.Clamp01((t - t0) / Math.Max(0.001f, d)), uu = u * u, u3 = uu * u;
            V2 r = new V2(KeyedOn(k, n, a, d, u, uu, u3, 1), KeyedOn(k, n, a, d, u, uu, u3, 2));
            z = Math.Max(0f, KeyedOn(k, n, a, d, u, uu, u3, 3));
            return r;
        }

        static float KeyedOn(float[] k, int n, int a, float d, float u, float uu, float u3, int w)
        {
            int i = a * 5, j = i + 5;
            float p = k[i + w], q = k[j + w], line = (q - p) * 2.2f;
            float m0 = k[i + 4] == 1f && a > 0 ? (q - k[i - 5 + w]) * (d / (k[j] - k[i - 5])) : k[i + 4] == 3f ? line : 0f;
            float m1 = k[j + 4] == 1f && a + 2 < n ? (k[j + 5 + w] - p) * (d / (k[j + 5] - k[i])) : k[j + 4] == 2f ? line : 0f;
            return p * (2f * u3 - 3f * uu + 1f) + m0 * (u3 - 2f * uu + u) + q * (3f * uu - 2f * u3) + m1 * (u3 - uu);
        }

        // --- The host's ------------------------------------------------------------------------------------------------------------

        /// Is it in some player's tendrils?
        bool IsThreshed(int id)
        {
            foreach (var p in Players.Values)
                if (p.Thresh.On && p.Thresh.Ids.Contains(id))
                    return true;
            return false;
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way.
        void ThreshTrigger(Player p)
        {
            var o = p.Thresh;
            if (p.Firing && !o.Held)
                o.Want = true;
            o.Held = p.Firing;
            if (p.ParryActive || p.FireCd > ThreshKept || State == MatchState.GameOver)
            {
                o.Want = false;
                return;
            }
            if (!p.Firing && !o.Want || o.On || p.FireCd > 0f)
                return;
            o.Want = false;
            o.On = true;
            o.Hit = false;
            o.T = 0f;
            o.Beat = 0;
            o.Pace = Math.Max(0.3f, FireRate(p) * ThreshBaseInterval / p.Weapon.FireInterval);
            o.Ids.Clear(); o.From.Clear(); o.Latched.Clear();
            p.FireCd = ThreshTime / o.Pace;
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.Thresh, p.Pos, new V2(p.Id, ThreshFxStart), LtRed, 0f, (ThreshTime + ThreshFxTail) / o.Pace, Sfx.LeechLash);
        }

        /// Host, every tick the weapon is out.
        void TickThresher(Player p, float dt)
        {
            var o = p.Thresh;
            if (!o.On)
                return;
            if (p.Downed || p.StunT > 0f || State == MatchState.GameOver)
            {
                DropThresh(p);
                return;
            }
            o.T += dt * o.Pace;
            // what comes when: whom to seize, the bite, then a spot settled and a slam, three times
            while (o.On && o.T >= ThreshBeat(o.Beat))
            {
                int b = o.Beat++;
                if (b == 0)
                    ThreshPicks(p);
                else if (b == 1)
                    ThreshBites(p);
                else if (b % 2 == 0)
                {
                    int i = b / 2 - 1;
                    o.Spots[i] = ThreshSpot(p, i);
                    BroadcastFx(FxKind.Thresh, o.Spots[i], new V2(p.Id, ThreshFxSpot + i), LtRed, ThreshRadius(p, i), (ThreshTime + ThreshFxTail - ThreshLock[i]) / o.Pace, Sfx.None);
                }
                else
                    ThreshLands(p, b / 2 - 1);
            }
            if (o.On && o.T >= ThreshSeize)
                ThreshCarry(p);
        }

        static float ThreshBeat(int b) => b == 0 ? ThreshPick : b == 1 ? ThreshSeize : b % 2 == 0 ? ThreshLock[b / 2 - 1] : ThreshHit[b / 2 - 1];

        /// Whom the tendrils go for: the nearest in the arc ahead (a shield turns them away).
        void ThreshPicks(Player p)
        {
            var o = p.Thresh;
            float reach = ThreshReach(p);
            graspNew.Clear();
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.DistanceTo(p.Pos) - e.Radius <= reach && InGraspArc(p.Pos, p.Aim, e.Pos, e.Radius, ThreshArc) && !BlocksShot(e, p.Pos))
                    graspNew.Add(e);
            graspFrom = p.Pos;
            graspNew.Sort(graspByDist ?? (graspByDist = (a, b) => a.Pos.DistanceSq(graspFrom).CompareTo(b.Pos.DistanceSq(graspFrom))));
            int most = Math.Min(ThreshMost, ThreshTendrils + ExtraShots(p) + p.Stats.Fan);
            for (int i = 0; i < graspNew.Count && i < most; i++)
                (Skewerable(graspNew[i]) ? o.Ids : o.Latched).Add(graspNew[i].Id);
            float dur = (ThreshTime + ThreshFxTail - ThreshPick) / o.Pace;
            Enemy on;
            for (int k = 0; k < o.Ids.Count + o.Latched.Count; k++)
            {
                bool lifts = k < o.Ids.Count;
                int id = lifts ? o.Ids[k] : o.Latched[k - o.Ids.Count];
                if (TryFoe(id, out on))
                    BroadcastFx(FxKind.Thresh, on.Pos, new V2(p.Id, lifts ? ThreshFxHold + 10 * o.Ids.Count + k : ThreshFxLatch + k), LtRed, id, dur, Sfx.None);
            }
        }

        void ThreshBites(Player p)
        {
            var o = p.Thresh;
            Enemy e;
            foreach (int id in o.Ids)
                o.From.Add(TryFoe(id, out e) ? e.Pos : p.Pos);
            if (o.Ids.Count + o.Latched.Count > 0)
                BroadcastSound(Sfx.LeechGrab);
            for (int i = 0; i < o.Ids.Count; i++)
                if (TryFoe(o.Ids[i], out e) && Targetable(e))
                    LeechHurt(p, e, ThreshBite, p.Pos);
            for (int i = 0; i < o.Latched.Count; i++)
                if (TryFoe(o.Latched[i], out e) && Targetable(e))
                    LeechHurt(p, e, ThreshBite, p.Pos);
        }

        /// Where slam `i` comes down: by your cursor (on a heavy it has hold of, rather), short of the first wall on the way.
        V2 ThreshSpot(Player p, int i)
        {
            V2 to = p.AimAt - p.Pos, dir = to.LengthSq > 1f ? to.Normalized() : V2.FromAngle(p.Aim), at = p.Pos + dir * Math.Max(ThreshNear, Math.Min(ThreshReach(p), to.Length));
            Enemy e;
            foreach (int id in p.Thresh.Latched)
                if (TryFoe(id, out e) && Targetable(e))
                {
                    at = e.Pos;
                    break;
                }
            return LeechLanding(p.Pos, at + dir.Orthogonal() * (i == 0 ? -ThreshSide : i == 1 ? ThreshSide : 0f));
        }

        /// The way from `from` to `to`, as far as the first wall.
        V2 LeechLanding(V2 from, V2 to)
        {
            float far = to.DistanceTo(from);
            V2 at = from, dir = far > 0.1f ? (to - from) / far : V2.Zero;
            for (float d = 0f; d < far;)
            {
                d = Math.Min(far, d + 12f);
                if (FangHitsWall(from + dir * d))
                    break;
                at = from + dir * d;
            }
            return at;
        }

        /// Whoever is held goes where the tendrils swing it.
        void ThreshCarry(Player p)
        {
            var o = p.Thresh;
            for (int k = 0; k < o.Ids.Count; k++)
            {
                Enemy e;
                if (!TryFoe(o.Ids[k], out e) || e.Hp <= 0f)
                    continue;  // (it died: its tendril goes on without it)
                float z;
                e.Pos = ClampToArena(ThreshAt(k, o.Ids.Count, o.T, o.From[k], p.Pos, o.Spots, out z), e.Radius);
                LeechHolds(e, z);
            }
        }

        /// In the tendrils, `z` off the floor: still, stunned, and in the air while it's up.
        static void LeechHolds(Enemy e, float z)
        {
            e.KnockLeft = V2.Zero;
            e.KnockSpeed = 0f;
            e.StunT = Math.Max(e.StunT, 0.2f);
            e.AirT = e.AirMax = z > 4f ? 0.4f : 0f;
            e.AirFrom = e.AirRestT = 0f;
        }

        /// A slam comes down: everyone round there, its flail too. `i` 2: the drive, and all are let go.
        void ThreshLands(Player p, int i)
        {
            var o = p.Thresh;
            V2 at = o.Spots[i], ahead = AwayFrom(at, p.Pos, V2.FromAngle(p.Aim));
            float r = ThreshRadius(p, i);
            bool drive = i == 2, any = false;
            for (int k = 0; k < o.Ids.Count; k++)
            {
                Enemy e;
                if (!ThreshFlail(k, o.Ids.Count, i) || !TryFoe(o.Ids[k], out e) || e.Hp <= 0f)
                    continue;
                float z;
                V2 to = ClampToArena(ThreshAt(k, o.Ids.Count, ThreshHit[i], o.From[k], p.Pos, o.Spots, out z), e.Radius);
                e.Pos = LayoutOn ? PushOutOfSolids(to, e.Radius * 0.8f) : to;
                e.AirT = 0f;  // (down with it: the slam itself has no +25%)
            }
            BroadcastSound(drive ? Sfx.LeechDrive : Sfx.LeechSlam);
            if (drive)
                o.On = false;
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                LeechHurt(p, e, drive ? ThreshDriveMult : 1f, at);
                RockBack(e, AwayFrom(e.Pos, at, ahead) * (drive ? RockHaul : ThreshKnock));  // (only the ones too heavy to throw: RockBack.cs)
                if (StaysDown(e) || e.Hp <= 0f || !drive && o.Ids.Contains(e.Id))
                    continue;
                ShoveFrom(e, at, drive ? ThreshShove : ThreshKnock, ahead);
                Launch(e, drive ? ThreshAir : ThreshHop, drive);
            }
            GateLockBlast(at, r, p.Id);  // Warden.cs
            PropBlast(at, r, p.Id);
            if (any && !o.Hit)
                p.Run.ShotsHit++;
            o.Hit |= any;
            if (!drive)
                return;
            if (any)
                Heal(p, ThreshHeal * p.Stats.LeechDrainMult, p, p.Weapon.Name);  // (Hungry Tendrils: more)
            o.Ids.Clear();
            o.Latched.Clear();
        }

        /// One hit of the tendrils', `mult` x the weapon's damage.
        void LeechHurt(Player p, Enemy e, float mult, V2 from)
        {
            float dmg = p.Weapon.Damage * mult * LeechPower(p);
            WeaponHurt(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.LeechShot, AwayFrom(e.Pos, from, V2.FromAngle(p.Aim)));  // weapon mods ride it
        }

        /// Cut short: whoever is held falls.
        void DropThresh(Player p)
        {
            var o = p.Thresh;
            o.Want = false;
            if (!o.On)
                return;
            o.On = false;
            for (int k = 0; k < o.Ids.Count && o.T >= ThreshSeize; k++)
            {
                Enemy e;
                if (!TryFoe(o.Ids[k], out e) || e.Hp <= 0f)
                    continue;
                float z;
                ThreshAt(k, o.Ids.Count, o.T, k < o.From.Count ? o.From[k] : e.Pos, p.Pos, o.Spots, out z);
                e.AirT = e.AirMax = z > 4f ? 0.2f : 0f;
                e.AirFrom = z;
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
            }
            o.Ids.Clear();
            o.Latched.Clear();
            p.FireCd = Math.Min(p.FireCd, ThreshKept);
            BroadcastFx(FxKind.Thresh, p.Pos, new V2(p.Id, ThreshFxCut), LtRed, 0f, 0.3f, Sfx.None);
        }
    }

    public partial class Player
    {
        public readonly ThreshPlay Thresh = new ThreshPlay();  // host: Leech Tendrils' Thresher (LeechTendrils.cs)
    }

    /// Host: one player's Thresher (LeechTendrils.cs).
    public class ThreshPlay
    {
        public bool On, Want, Held, Hit;
        public float T, Pace = 1f;  // how far into it, in its own time; how fast that runs
        public int Beat;            // what comes next (ThreshBeat)
        public readonly V2[] Spots = new V2[3];
        public readonly List<int> Ids = new List<int>(), Latched = new List<int>();  // whom it lifts; those too heavy to
        internal readonly List<V2> From = new List<V2>();  // where it seized each
    }
}
