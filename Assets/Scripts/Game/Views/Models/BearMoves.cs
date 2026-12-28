using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Bear Totem's moves in the 3D view (Core/BearClaws.cs: Swat, Swat, Maul, and Bear Rush): the whole body throws the paw, rears up and
    /// slams, or runs on all fours, and the Bear does the big ones beside you.
    /// A move is a few poses in time in the Katana's words (KtClip, KatanaMoves.cs): h the right paw, l the left, b how far each is rolled over,
    /// e and E how much each tears the air (right, left). A new count in Player.Combo starts one, each from the pose the last left you in, at
    /// the pace you strike. The body takes it in BmHero and HeroLean (KtOf), the paws in BearHands, the Bear in BearBeside (BmBear).
    /// What a move leaves behind (tears hanging in the air, furrows in the floor, dust) are BearMarks, noted as its moment passes and drawn from their age.
    public partial class ArenaApp
    {
        // --- The moves ---------------------------------------------------------------------------------------------------------

        /// The guard, then each by its step in Combo; seconds from the press.
        static readonly string[] BearMoves =
        {
            "h 0 15 15 24|l 0 17 -14 24|b 0 0 0|c 0 4|n 0 13|R 0 -6 8 0|L 0 8 -7 0",
            // Swat: the right paw, from behind the shoulder and across, the whole back in it (lands at Game.BearSwatAt)
            "h 0 12 18 27,.04 -4 25 33,.09 22 12 27,.125 22 -14 21,.25 16 -8 22,.42 15 15 24|l 0 17 -14 24,.04 15 -15 25,.125 12 -17 26,.25 13 -19 28,.42 17 -14 24"
                + "|b 0 0 0,.04 -90 0,.16 -90 0,.28 0 0|w 0 20,.04 42,.11 -40,.25 -34,.42 0|n 0 10,.04 4,.11 26,.36 11|c 0 5,.04 7,.11 8,.25 6,.42 4"
                + "|R 0 -6 8 0,.04 -9 9 0,.125 12 8 0,.32 11 8 0,.42 -6 8 0|L 0 8 -7 0,.04 9 -8 0,.125 -8 -8 0,.32 -8 -8 0,.42 8 -7 0|e 0 0,.06 0,.08 1,.135 1,.17 0",
            // Swat: the left, back across
            "l 0 8 -20 29,.04 -4 -25 33,.09 22 -12 27,.125 22 14 21,.25 16 8 22,.42 17 -14 24|h 0 14 12 25,.04 13 17 25,.125 12 17 26,.42 15 15 24"
                + "|b 0 0 0,.04 0 90,.16 0 90,.28 0 0|w 0 -30,.04 -46,.11 40,.25 34,.42 0|n 0 14,.04 8,.11 28,.36 12|c 0 6,.04 8,.11 8,.25 6,.42 4"
                + "|R 0 -7 8 0,.04 -8 9 0,.42 -6 8 0|L 0 -6 -8 0,.04 -9 -9 0,.125 12 -8 0,.32 11 -8 0,.42 8 -7 0|E 0 0,.06 0,.08 1,.135 1,.17 0",
            // Maul: reared up off the floor, and both down (lands at Game.BearMaulAt)
            "h 0 12 16 26,.12 4 13 50,.22 6 11 57,.3 26 9 12,.52 24 10 12,.8 15 15 24|l 0 12 -16 26,.12 4 -13 50,.22 6 -11 57,.3 26 -9 12,.52 24 -10 12,.8 17 -14 24"
                + "|b 0 0 0|w 0 0|n 0 20,.18 -20,.3 48,.54 42,.8 13|p 0 0,.1 0,.2 -12,.3 10,.6 0|u 0 0,.06 0,.18 13,.3 0|c 0 5,.05 9,.18 0,.3 13,.55 11,.8 4"
                + "|R 0 -8 9 0,.18 -4 8 5,.3 -10 11 0,.6 -10 11 0,.8 -6 8 0|L 0 8 -9 0,.18 -4 -8 5,.3 12 -11 0,.6 12 -11 0,.8 8 -7 0"
                + "|e 0 0,.23 0,.25 1,.31 1,.34 0|E 0 0,.23 0,.25 1,.31 1,.34 0",
            // Bear Rush: down on all fours, galloping, then up under them with both (Game.BearRushFinAt)
            "h 0 6 15 24,.1 24 12 16,.23 6 14 14,.36 26 11 14,.49 6 14 14,.6 18 12 6,.65 12 13 8,.74 26 9 38,.84 14 10 56,1.1 15 14 26"
                + "|l 0 6 -15 24,.1 8 -14 14,.23 26 -11 14,.36 6 -14 14,.49 26 -11 14,.6 18 -12 6,.65 12 -13 8,.74 26 -9 38,.84 14 -10 56,1.1 17 -14 26"
                + "|b 0 0 0,.5 0 0,.63 -180 180,.86 -180 180,1.1 -360 360|w 0 0|n 0 24,.1 40,.6 48,.7 20,.84 -18,1.15 12|p 0 0,.1 34,.6 34,.74 -8,1 0"
                + "|u 0 0,.1 3,.2 0,.3 5,.4 0,.5 5,.62 0,.76 9,.92 0|c 0 12,.1 5,.56 7,.64 12,.76 1,1.1 4"
                + "|R 0 -8 9 0,.1 -18 7 5,.23 10 6 2,.36 -18 7 5,.49 10 6 2,.62 -8 9 0,1.1 -6 8 0|L 0 8 -9 0,.1 10 -6 2,.23 -18 -7 5,.36 10 -6 2,.49 -18 -7 5,.62 10 -9 0,1.1 8 -7 0"
                + "|e 0 0,.66 0,.69 1,.82 1,.86 0|E 0 0,.66 0,.69 1,.82 1,.86 0",
        };
        /// The Bear's part in a Maul, then in a Bear Rush: p reared up, c its fore paws out, u and up, n its jaw, w running.
        static readonly string[] BearBesides =
        {
            "p 0 0,.14 1.15,.24 1.2,.32 -.05,.58 0|c 0 0,.14 .5,.26 1,.42 0|u 0 0,.14 1,.24 .8,.32 -.3,.6 0|n 0 0,.12 1,.36 .6,.6 0|w 0 1,.12 0",
            "p 0 0,.6 0,.74 .7,1 0|c 0 0,.58 0,.72 1,1 0|u 0 0,.58 0,.74 1,1 0|n 0 0,.05 1,.8 .8,1.05 0|w 0 .3,.1 1,.62 1,.74 0",
        };
        static readonly KtClip[] bearClips = new KtClip[BearMoves.Length], bearBesides = new KtClip[BearBesides.Length];
        static KtClip BearClipOf(int i) => bearClips[i] ?? (bearClips[i] = new KtClip(BearMoves[i]));
        static readonly float[] BearLegs = { 0f, 0.28f, 0.28f, 0.6f, 0.95f };  // s into each its feet are the move's own
        static readonly int[] BearRound = { KtYaw, KtPitch, KtRoll, KtBlade, KtBlade + 1 };

        const float BearBig = 1.62f, BearClawLong = 0.8f, BearClawWide = 2.3f;  // the paw's and the claws' size on the models
        const int BearClawN = 4;

        // --- A player's pose now ----------------------------------------------------------------------------------------------

        /// Where a paw's claws were: the middle of their tips, and from one to the next (arena px, z up).
        struct BearTear { public Vector3 At, Across; public float T, E; }

        sealed class BearBody
        {
            public readonly KtBody K = new KtBody();
            public int Step, Count = -1;
            public float At, Clock = -99f, Pace = 1f, Aim;
            public V2 Disp;
            public bool With;   // the Bear does this one too
            public V2 BearAt;   // where it is
            public readonly List<BearTear>[] Tears = { new List<BearTear>(), new List<BearTear>() };
        }
        readonly Dictionary<int, BearBody> bearBodies = new Dictionary<int, BearBody>();

        bool BearHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.BearTotem && !p.Downed;
        bool BearOn(Player p) => BearHas(p) && WpReady;
        BearBody BearBodyOf(Player p) => bearBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Clock == KtClock ? b : BearTick(p);

        BearBody BearTick(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!bearBodies.TryGetValue(key, out var b))
                bearBodies[key] = b = new BearBody();
            float now = KtClock;
            int count = p.Combo >> 3, step = Mathf.Min(Game.BearStepOf(p.Combo), Game.BearRushStep);
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Step = 0; b.Count = count; b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp; b.At = now - 9f; b.With = false;
                b.Tears[0].Clear(); b.Tears[1].Clear();
                BearGuarding(now, b.K.Now);
            }
            Minion bear = null;
            foreach (var m in game.Minions.Values)
                if (m.Owner == p.Id && m.Companion && m.Kind == MinionKind.Bear)
                    bear = m;
            if (count != b.Count)
            {
                b.Count = count;
                if (step > 0)
                {
                    System.Array.Copy(b.K.Now, b.K.From, KtN);
                    foreach (int k in BearRound)
                        b.K.From[k] -= 360f * Mathf.Round(b.K.From[k] / 360f);
                    b.Step = step;
                    b.At = Mathf.Max(b.Clock, now - 0.02f);
                    b.Pace = step == Game.BearRushStep ? 1f : game.BearPace(p);
                    b.With = step >= 3 && bear != null && bear.Disp.DistanceTo(p.Disp) < Game.BearJoinReach;
                }
            }
            if (bear == null)
                b.With = false;
            else
                b.BearAt = bear.Disp;

            // from the last frame to this one in small steps, for the claws' path through the air
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), turn = MathX.WrapPi(p.Aim - b.Aim);
            int n = b.Step > 0 && (now - b.At) * b.Pace < 1f ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.004f), 1, 12) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                BearShown(b, t, b.K.Now);
                for (int h = 0; h < 2; h++)
                {
                    float e = Mathf.Clamp01(b.K.Now[h == 0 ? KtCut : TmCut]);
                    var path = b.Tears[h];
                    if (e <= 0.01f && (path.Count == 0 || path[path.Count - 1].E <= 0f))
                        continue;
                    Vector3 at = BearFist(b.K.Now, h == 0 ? 1 : -1, out Vector3 way, out Vector3 across, out Vector3 back);
                    Vector3 tip = at + way * (6f * BearBig + 10f * BearClawLong * 2f + 5f) - back * 1.5f;
                    V2 where = b.Disp + (p.Disp - b.Disp) * f;
                    float aim = b.Aim + turn * f, u = HeroUnit(p);
                    Vector3 mid = KtAt(b.K.Now, where, aim, u, tip);
                    path.Add(new BearTear { At = mid, Across = KtAt(b.K.Now, where, aim, u, tip + across * (4.4f * BearBig)) - mid, T = t, E = e });
                }
            }
            for (int h = 0; h < 2; h++)
                while (b.Tears[h].Count > 0 && now - b.Tears[h][0].T > BearTearLife)
                    b.Tears[h].RemoveAt(0);
            SmCastOver(p, b.K, b.Step <= 0 || (now - b.At) * b.Pace > BearClipOf(b.Step).End, now);  // (its abilities: SummonerMoves.cs)
            b.K.Stepped = b.Step > 0; b.K.At = b.At; b.K.Legs = BearLegs[b.Step] / b.Pace;
            if (b.Step > 0 && now > b.Clock)
                BearMoments(p, b, (b.Clock - b.At) * b.Pace, (now - b.At) * b.Pace);
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return b;
        }

        static void BearGuarding(float t, float[] v)
        {
            var c = BearClipOf(0);
            for (int k = 0; k < KtN; k++)
                v[k] = c.At(k, 0f, 0f);
            float breath = 0.4f * Mathf.Sin(t * 2.6f);
            v[KtHand + 2] += breath; v[KtLeft + 2] += breath; v[KtCrouch] -= 0.6f * breath;
        }

        /// The pose at `t`: the step's, out of the last one and back into the guard.
        static void BearShown(BearBody b, float t, float[] v)
        {
            BearGuarding(t, v);
            if (b.Step <= 0)
                return;
            float s = (t - b.At) * b.Pace, into = KtSoft(s / KtIn);
            var c = BearClipOf(b.Step);
            float back = KtSoft((s - c.End) / 0.25f);
            for (int k = 0; k < KtN; k++)
            {
                float at = c.At(k, s, v[k]), rest = v[k];
                if (System.Array.IndexOf(BearRound, k) >= 0)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                at += (rest - at) * back;
                v[k] = into >= 1f ? at : b.K.From[k] + (at - b.K.From[k]) * into;
            }
        }

        // --- The paws ----------------------------------------------------------------------------------------------------------

        /// A hand, the way it points, across it and out of its back, in the figure's frame.
        static Vector3 BearFist(float[] v, int s, out Vector3 way, out Vector3 across, out Vector3 back)
        {
            Vector3 at = KtV(v, s > 0 ? KtHand : KtLeft), sh = new Vector3(0f, 11.5f * s, 31.5f), d = at - sh;
            if (d.magnitude > 27f)
                at = sh + d.normalized * 27f;
            Vector3 elbow = Vector3.Lerp(sh, at, 0.45f) + new Vector3(-3f, 3f * s, -4f) * Mathf.Clamp01(1.3f - d.magnitude / 27f) * 2f;
            way = (at - elbow).normalized;
            float roll = v[s > 0 ? KtBlade : KtBlade + 1] * Mathf.Deg2Rad;
            Vector3 y = Vector3.Cross(Vector3.forward, way);
            y = y.magnitude < 0.15f ? Vector3.up : y.normalized;
            Vector3 z = Vector3.Cross(way, y);
            across = y * Mathf.Cos(roll) + z * Mathf.Sin(roll);
            back = z * Mathf.Cos(roll) - y * Mathf.Sin(roll);
            return at;
        }

        /// Both arms, paws and claws in the move's pose, and the carved bear on the back. False: drawn as from above.
        bool BearHands(Player p)
        {
            if (!BearOn(p) || !WpPose(p.Disp, 1f, "BearPaw", p))
                return false;
            var v = BearBodyOf(p).K.Now;
            float u = HeroUnit(p), glow = 0f;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 at = BearFist(v, s, out Vector3 way, out Vector3 across, out Vector3 back);
                float roll = v[s > 0 ? KtBlade : KtBlade + 1] * Mathf.Deg2Rad, lit = Mathf.Clamp01(v[s > 0 ? KtCut : TmCut]);
                glow = Mathf.Max(glow, lit);
                KtArm(-s, at, across, u, dir, side);  // (h is on its left here, l on its right)
                Vector3 paw = at + way * (2.5f * BearBig);
                BearPart("BearPaw", paw, way, roll, BearBig, 1f, u, dir, side, BearPawTint, default(Rgba));
                for (int k = 0; k < BearClawN; k++)
                {
                    float f = k - (BearClawN - 1) * 0.5f, fan = f * (0.10f + 0.06f * lit);
                    BearPart("BearClaw", paw + way * (3.6f * BearBig) + across * (f * 3.1f * BearBig) + back * (1.2f * BearBig), (way + across * fan + back * 0.10f).normalized, roll,
                        BearClawWide, BearClawLong * (k == 0 || k == BearClawN - 1 ? 0.86f : 1f), u, dir, side, BearHorn, lit > 0.2f ? new Rgba(1f, 0.45f, 0.2f) : default(Rgba));
                }
            }
            BearPart("BearMask", new Vector3(-10.5f, 0f, 31f - v[KtCrouch]), Vector3.right, 0f, 1f, 1f, u, dir, side, Rgba.White.Mix(new Rgba(1.35f, 1.2f, 0.95f), glow), default(Rgba));
            WpDone();
            return true;
        }
        static readonly Rgba BearPawTint = new Rgba(0.62f, 0.52f, 0.5f), BearHorn = new Rgba(0.62f, 0.5f, 0.42f);

        void BearPart(string part, Vector3 at, Vector3 x, float roll, float size, float sx, float u, V2 dir, V2 side, Rgba tint, Rgba hot)
        {
            var g = WpFind(part, wpP.Kit);
            if (g != null)
                wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), Roll = roll, Px = u * size, Sx = sx, A = 1f, Tint = tint, Hot = hot });
        }

        // --- The Bear beside you -----------------------------------------------------------------------------------------------

        /// BmBear: its part in its owner's Maul or Bear Rush. False: it's on its own.
        bool BearBeside(Minion m, BearView v)
        {
            if (!m.Companion || !game.Players.TryGetValue(m.Owner, out var p) || !BearOn(p))
                return false;
            var b = BearBodyOf(p);
            int i = b.Step - 3;
            if (!b.With || i < 0)
                return false;
            var c = bearBesides[i] ?? (bearBesides[i] = new KtClip(BearBesides[i]));
            float t = (KtClock - b.At) * b.Pace;
            if (t > c.End)
                return false;
            float run = c.At(KtTwist, t, 0f);
            BmBearBody(c.At(KtPitch, t, 0f), c.At(KtCrouch, t, 0f), c.At(KtUp, t, 0f), c.At(KtLean, t, 0f), i == 0 ? run * v.Run : run, i == 0 ? v.Phase * 1.2f : t * 15f);
            return true;
        }

        /// Its body: reared up by `rear` (rad), its fore paws out by `reach` and up by `lift`, its jaw, running.
        void BmBearBody(float rear, float reach, float lift, float jaw, float run, float phase)
        {
            Vector3 hind = V3(-10.6f, 0f, 9f);
            var body = BmBone.Root.Turn(hind, -rear + 0.07f * run * Mathf.Sin(phase * 2f), 0f, 0.05f * run * Mathf.Sin(phase), V3(-4f * Mathf.Sin(Mathf.Max(0f, rear)), 0f, 5f * Mathf.Sin(Mathf.Max(0f, rear)) + run * 1.4f * Mathf.Abs(Mathf.Cos(phase))));
            BmHang("body", body);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, p = phase + (i < 2 ? 0f : 2.6f) + s * 0.35f, st = Mathf.Max(0f, Mathf.Sin(p));
                var j = i < 2 ? bearGait.Fore : bearGait.Hind;
                Vector3 hip = body.At(V3(j.x, s * j.y, j.z)), foot = V3(j.x - Mathf.Cos(p) * 8f * run, s * j.y * 1.1f, 2f + st * 3.6f * run);
                if (i < 2 && (rear > 0.05f || reach > 0f))
                    foot = Vector3.Lerp(foot, hip + body.Way(V3(4f + 8f * reach, s * 2f, -5f + 14f * lift)).normalized * 12.6f, Mathf.Clamp01(Mathf.Max(rear * 2.2f, reach)));
                foot.z = Mathf.Max(2f, foot.z);
                AbLeg(i < 2 ? "foreU" : "hindU", i < 2 ? "foreL" : "hindL", "paw", 6.6f, 6.6f, hip, foot, V3(i < 2 ? -1f : 1f, 0f, 0.1f), 2f, i < 2 ? -0.6f * Mathf.Clamp01(rear) : 0f);
            }
            var neck = body.Turn(V3(8f, 0f, 18f), 0.5f * rear - 0.12f * jaw);
            BmHang("neckF", neck);
            var head = neck.Turn(V3(15f, 0f, 20f), 0.3f * rear - 0.25f * jaw);
            bmHot = jaw > 0.5f ? BeastRage : default(Rgba);
            BmHang("head", head, 0.5f);
            bmHot = default(Rgba);
            BmHang("jaw", head.Turn(V3(17f, 0f, 17.8f), 0.08f + 0.75f * jaw), 0.5f);
        }

        // --- What a move leaves behind -------------------------------------------------------------------------------------------

        enum BearMarkKind { Tear, Rip, Slam, Dust, Blood }

        struct BearMark
        {
            public BearMarkKind Kind;
            public V2 At;
            public float T, Aim, Size, Tilt, Z;
            public int Seed;
        }
        readonly List<BearMark> bearMarks = new List<BearMark>();
        const float BearMarkLife = 1.7f, BearTearLife = 0.16f;

        static readonly Rgba TearDark = new Rgba(0.33f, 0.02f, 0.03f), TearRed = new Rgba(0.86f, 0.09f, 0.08f), TearHot = new Rgba(1f, 0.82f, 0.55f), TearGlow = new Rgba(1f, 0.42f, 0.12f), SlamDust = new Rgba(1f, 0.66f, 0.36f);

        void BearNote(BearMarkKind kind, V2 at, float aim, float size, float tilt = 0f, float z = 0f)
        {
            if (bearMarks.Count > 90)
                bearMarks.RemoveAt(0);
            bearMarks.Add(new BearMark { Kind = kind, At = at, T = juiceClock, Aim = aim, Size = size, Tilt = tilt, Z = z, Seed = (int)(at.X * 3f + at.Y * 7f) + bearMarks.Count * 19 });
        }

        /// The move went from `was` to `now` s: what happens in between.
        void BearMoments(Player p, BearBody b, float was, float now)
        {
            V2 dir = V2.FromAngle(p.Aim), side = dir.Orthogonal(), at = p.Disp;
            if (b.Step < 3)
            {
                if (was < Game.BearSwatAt && now >= Game.BearSwatAt)
                    BearCuts(p, at, p.Weapon.Reach, 0.9f, b.Step == 1 ? -0.35f : MathX.Pi + 0.35f);
                return;
            }
            if (b.Step == 3)
            {
                if (was >= Game.BearMaulAt || now < Game.BearMaulAt)
                    return;
                for (int s = -1; s <= 1; s += 2)
                    BearNote(BearMarkKind.Rip, at + dir * 28f + side * (13f * s), p.Aim + 0.12f * s, 88f);
                BearNote(BearMarkKind.Slam, at + dir * 44f, p.Aim, 98f);
                if (b.With)
                {
                    BearNote(BearMarkKind.Rip, b.BearAt + dir * 20f, p.Aim, 62f);
                    BearNote(BearMarkKind.Slam, b.BearAt + dir * Game.BearSlamAhead, p.Aim, 66f);
                }
                BearCuts(p, at, p.Weapon.Reach + Game.BearMaulReach, 0.96f, float.NaN);
                if (p == game.Me)
                    Shake(0.14f);
                return;
            }
            for (int k = 0; k < 8; k++)  // running: dust, and the floor torn under four paws
            {
                float then = 0.06f + 0.075f * k;
                if (was >= then || now < then)
                    continue;
                BearNote(BearMarkKind.Dust, at - dir * 12f, p.Aim, 1f);
                if (k % 2 == 0)
                    BearNote(BearMarkKind.Rip, at + dir * 8f + side * (k % 4 == 0 ? 10f : -10f), p.Aim, 26f);
                if (!b.With)
                    continue;
                BearNote(BearMarkKind.Dust, b.BearAt - dir * 14f, p.Aim, 1f);
                if (k % 2 == 1)
                    BearNote(BearMarkKind.Rip, b.BearAt + dir * 8f + side * (k % 4 == 1 ? 9f : -9f), p.Aim, 24f);
            }
            if (was < Game.BearRushFinAt && now >= Game.BearRushFinAt)
            {
                BearNote(BearMarkKind.Tear, at + dir * 50f, p.Aim, 120f, 1.35f, 40f);
                BearNote(BearMarkKind.Slam, at + dir * 36f, p.Aim, 62f);
                if (b.With)
                {
                    BearNote(BearMarkKind.Tear, b.BearAt + dir * 44f, p.Aim, 88f, 1.6f, 34f);
                    BearNote(BearMarkKind.Slam, b.BearAt + dir * 32f, p.Aim, 50f);
                }
                BearCuts(p, at, Game.BearRushFinReach, 1.13f, float.NaN);
                if (p == game.Me)
                    Shake(0.12f);
            }
        }

        /// Who the blow reaches: blood off each, and a tear in the air over the nearest, leaning `lean` from your aim (NaN: none).
        void BearCuts(Player p, V2 at, float reach, float half, float lean)
        {
            Enemy near = null;
            float best = 1e9f;
            int n = 0;
            foreach (var e in game.Enemies.Values)
            {
                V2 d = e.Disp - at;
                float far = d.Length - e.Radius;
                if (e.Spawning || far > reach * p.Stats.ClawReachMult || far > p.Def.BodyR && Mathf.Abs(MathX.WrapPi(d.Angle - p.Aim)) > half + 0.25f)
                    continue;
                if (n++ < 5)
                    BearNote(BearMarkKind.Blood, e.Disp, p.Aim, 1f, 0f, 22f);
                if (far < best)
                {
                    best = far;
                    near = e;
                }
            }
            if (near == null || float.IsNaN(lean))
                return;
            V2 on = near.Disp, ahead = on + V2.FromAngle(p.Aim) * 20f;
            Vector3 way = EfCam(EfV(ahead, 0f)) - EfCam(EfV(on, 0f));  // (your aim, as the screen has it)
            BearNote(BearMarkKind.Tear, on + V2.FromAngle(p.Aim) * 10f, p.Aim, 96f, Mathf.Atan2(way.y, way.x) + lean, 26f);
        }

        /// With the Katana's trails: the claws' tears and the marks; the world's pass (what covers), then the glow's (what shines).
        void BearDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!BearOn(p) || !bearBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || b.Tears[0].Count + b.Tears[1].Count < 2)
                    continue;
                EfBegin(p.Disp);
                bool both = b.Step >= 3;  // (side by side: thinner still, so the eight stay apart)
                float thin = both ? 0.5f : 0.62f;
                for (int layer = glow ? 3 : 0; layer < (glow ? 4 : 3); layer++)  // every tear's dark edge, then its red, then its heart
                    for (int h = 0; h < 2; h++)
                        for (int k = 0; k < BearClawN; k++)
                        {
                            float f = (k - (BearClawN - 1) * 0.5f) * 1.15f;
                            int seed = k * 101 + h * 34;
                            if (layer == 0) BearRibbon(b.Tears[h], f, 0.15f, 13f * thin, TearDark, 0.92f, 0.45f, seed);
                            else if (layer == 1) BearRibbon(b.Tears[h], f, 0.13f, 8.5f * thin, TearRed, 0.96f, 0.35f, seed + 3);
                            else if (layer == 2) BearRibbon(b.Tears[h], f, 0.08f, 4.2f * thin, TearHot, 1f, 0.15f, seed + 5);
                            else BearRibbon(b.Tears[h], f, 0.11f, 20f * thin, new Rgba(1f, 0.35f, 0.12f), 0.24f * thin, 0f, seed);
                        }
                EfEnd();
            }
            for (int i = bearMarks.Count - 1; i >= 0; i--)
            {
                var m = bearMarks[i];
                float a = juiceClock - m.T;
                if (a > BearMarkLife || a < 0f)
                {
                    bearMarks.RemoveAt(i);
                    continue;
                }
                if (m.Kind == BearMarkKind.Tear ? a > 0.3f : m.Kind == BearMarkKind.Slam ? a > 0.9f : m.Kind == BearMarkKind.Dust ? a > 0.7f || glow : m.Kind == BearMarkKind.Blood ? a > 0.45f || glow : glow)
                    continue;
                EfBegin(m.At);
                switch (m.Kind)
                {
                    case BearMarkKind.Tear: BearGash(m.At, m.Z, m.Tilt, m.Size, a, m.Size > 100f ? 0.3f : 0.24f, BearClawN, m.Size * 0.135f, 8.5f, TearRed, TearHot, glow); break;
                    case BearMarkKind.Rip: BearFurrows(m.At, m.Aim, m.Size, a, m.Size > 40f ? 9f : 5f, TearGlow, m.Size > 40f ? BearClawN : 3); break;
                    case BearMarkKind.Slam: BearSlamFx(m.At, m.Size, a, SlamDust, glow, m.Seed); break;
                    case BearMarkKind.Blood: BearSpray(m.At, m.Z, m.Aim, a, m.Seed); break;
                    case BearMarkKind.Dust:
                    {
                        V2.Axes(m.Aim, out V2 along, out V2 across);
                        for (int s = -1; s <= 1; s += 2)
                            EfPuff(m.At - along * (26f * KnUp(a / 0.7f)) + across * (9f * s + 5f * EfNoise(m.Seed + s)), 5f + 14f * a, 9f + 16f * a, new Rgba(0.5f, 0.47f, 0.45f, 0.4f * (1f - a / 0.7f)));
                        break;
                    }
                }
                EfEnd();
            }
        }

        /// One claw's tear through the air: along the last `life` s of its path, `wide` px at its middle, sharp at both ends, ragged by `rag`.
        void BearRibbon(List<BearTear> path, float f, float life, float wide, Rgba col, float alpha, float rag, int seed)
        {
            Vector3 l = Vector3.zero, r = l, across = l;
            float before = 0f;
            bool on = false;
            if (path.Count > 0)
                EfSliceAt(new V2(path[path.Count - 1].At.x, path[path.Count - 1].At.y));  // (one slice for it all, or its pieces cross each other)
            for (int i = 0; i < path.Count; i++)
            {
                var q = path[i];
                float k = 1f - (juiceClock - q.T) / life, grain = q.T * 36f;  // (how it's ragged, along the path)
                if (k < 0f)
                    continue;
                Vector3 at = q.At + q.Across * f;
                var o = path[i + 1 < path.Count ? i + 1 : i - 1 < 0 ? 0 : i - 1];
                Vector3 d = (o.At + o.Across * f - at) * (i + 1 < path.Count ? 1f : -1f);
                float a = alpha * q.E * Mathf.Clamp01(k * 2.2f), w = wide * 0.5f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.04f + 0.9f * k)), 0.8f) * (1f + rag * Mathf.Lerp(EfNoise(seed + (int)grain), EfNoise(seed + (int)grain + 1), grain - (int)grain));
                if (d.sqrMagnitude > 1e-4f)
                {
                    Vector3 x = EfAcross(d);
                    across = Vector3.Dot(x, across) < 0f ? -x : x;
                }
                Vector3 c = EfCam(at), h = across * w;
                if (on && a + before > 0.01f)
                {
                    Color ca = EfInk(col.WithAlpha(before)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; before = a; on = true;
            }
        }

        /// Four furrows torn in the floor from `at` along `ang`, `len` px, `a` s ago.
        void BearFurrows(V2 at, float ang, float len, float a, float spread, Rgba heat, int claws = 4)
        {
            if (a < 0f || a > 1.7f)
                return;
            float cool = Mathf.Clamp01(1f - a / 0.55f), left = Mathf.Clamp01((1.7f - a) / 0.5f), grow = KnUp(a / 0.1f);
            V2.Axes(ang, out V2 along, out V2 across);
            EfDown();
            for (int k = 0; k < claws; k++)
            {
                float f = k - (claws - 1) * 0.5f, L = len * (1f - 0.13f * Mathf.Abs(f)) * grow;
                for (int pass = 0; pass < (cool > 0.01f ? 3 : 2); pass++)  // the lip thrown up, the groove, its heat
                {
                    const int n = 16;
                    V2 l = V2.Zero, r = V2.Zero;
                    SetColor(pass == 0 ? new Rgba(0.56f, 0.56f, 0.6f, 0.6f * left) : pass == 1 ? new Rgba(0.05f, 0.045f, 0.05f, 0.95f * left) : heat.WithAlpha(0.95f * cool));
                    for (int i = 0; i <= n; i++)
                    {
                        float x = (float)i / n, w = 3.6f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.06f + 0.94f * x)), 0.7f) * (1f + 0.22f * EfNoise(k * 53 + i * 11));
                        w = Mathf.Max(0f, w) * (pass == 0 ? 1.55f : pass == 1 ? 1f : 0.45f);
                        V2 q = at + across * (f * spread * (1f + 0.3f * x) + 1.5f * Mathf.Sin(x * 7f + k * 2.1f) - (pass == 0 ? 0.8f : 0f)) + along * (L * x);
                        V2 q0 = q + across * w, q1 = q - across * w;
                        if (i > 0)
                            Quad(l, q0, q1, r);
                        l = q0; r = q1;
                    }
                }
            }
            EfUp();
        }

        /// A slam: dust rolling out, stones up, a low wave.
        void BearSlamFx(V2 at, float r, float a, Rgba col, bool glow, int seed)
        {
            if (a < 0f || a > 0.9f)
                return;
            float u = Mathf.Clamp01(a / 0.32f), fade = 1f - u;
            if (glow)
            {
                EfPuff(at, 6f, r * (0.4f + 0.4f * KnUp(u)), col.WithAlpha(0.55f * fade * fade));
                return;
            }
            if (u < 1f)
            {
                EfWave(at, r * KnUp(u), 22f * fade + 3f, col.WithAlpha(0.75f * fade));
                EfWave(at, r * 0.8f * KnUp(u), 10f * fade + 2f, Rgba.White.WithAlpha(0.6f * fade));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.85f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 5f + 12f * v, r * (0.13f + 0.14f * v), new Rgba(0.5f, 0.47f, 0.45f, 0.34f * (1f - v)));
            }
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + EfNoise(seed + i * 3), v = a / (0.5f + 0.2f * EfNoise(seed + i * 11));
                if (v < 1f)
                {
                    V2 q = at + V2.FromAngle(g) * (r * (0.2f + (0.7f + 0.3f * EfNoise(seed + i)) * v));
                    EfShard(EfV(q, 2f + 4f * (28f + 14f * EfNoise(seed + i * 9)) * v * (1f - v)), 4.2f + 1.6f * EfNoise(seed + i * 17), a * 14f + i, new Rgba(0.4f, 0.4f, 0.44f), 0.55f);
                }
            }
        }

        /// A slash hanging in the air over a hit: `n` torn lines at angle `tilt` up the screen, `len` long.
        void BearGash(V2 at, float z, float tilt, float len, float a, float life, int n, float gap, float wide, Rgba outer, Rgba core, bool glow)
        {
            if (a < 0f || a > life)
                return;
            float grow = KnUp(a / 0.05f), fade = Mathf.Clamp01((life - a) / (life * 0.6f)), thin = 0.35f + 0.65f * fade;
            Vector3 mid = EfCam(EfV(at, z)), d = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt), 0f), o = new Vector3(-d.y, d.x, 0f);
            EfSliceAt(at + new V2(0f, 26f));
            for (int k = 0; k < n; k++)
            {
                float f = k - (n - 1) * 0.5f, L = len * (1f - 0.12f * Mathf.Abs(f));
                for (int pass = glow ? 2 : 0; pass < (glow ? 3 : 2); pass++)
                {
                    float w = wide * thin * (pass == 0 ? 1.5f : pass == 1 ? 0.7f : 3f);
                    Rgba c = (pass == 1 ? core : outer).WithAlpha((pass == 2 ? 0.28f : 0.96f) * fade);
                    Color ink = EfInk(c);
                    Vector3 p = Vector3.zero; float pw = 0f;
                    const int m = 12;
                    for (int i = 0; i <= m; i++)
                    {
                        float x = -1f + 2f * grow * i / m, bow = (1f - x * x) * len * 0.1f, ww = w * 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.7f) * (1f + (pass < 2 ? 0.28f : 0f) * EfNoise(k * 13 + i * 5));
                        Vector3 q = mid + d * (x * L * 0.5f) + o * (f * gap + bow);
                        if (i > 0)
                            EfQuadCam(p + o * pw, q + o * ww, q - o * ww, p - o * pw, ink, ink, ink, ink);
                        p = q; pw = ww;
                    }
                }
            }
        }

        void BearSpray(V2 at, float z, float ang, float a, int seed, int n = 11)
        {
            float u = a / 0.45f;
            if (a < 0f || u > 1f)
                return;
            for (int i = 0; i < n; i++)
            {
                float g = ang + 0.8f * EfNoise(seed + i), far = (26f + 44f * (0.5f + 0.5f * EfNoise(seed + i * 3))) * KnUp(u), up = z + 60f * u * (0.6f + 0.4f * EfNoise(seed + i * 7)) - 95f * u * u;
                if (up > 0f)
                    EfBall(at + V2.FromAngle(g) * far, up, 2.7f * (1f - 0.6f * u), new Rgba(0.78f, 0.04f, 0.08f), 7);
            }
        }
    }
}
