using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Acupuncture Needles in the 3D view (rules: Core/AcupunctureNeedles.cs, Core/StrawDoll.cs; what was picked: Docs/NeedlesRework.md).
    ///   - The body: PinWhole is the whole Pincushion, cut into its four moves (PinMoves) that NinjaMoves.cs plays as FxKind.PinSwing comes in, each begun so far
    ///     in that the hand lets go when the host's does; DollGo is the Straw Doll's (NinjaAlts.cs, FxKind.StrawDoll).
    ///   - NeedleTick, once a frame: which way the needles in each body stand (towards whoever threw the first), and when each went in.
    ///   - DrawNeedles: needles in the air and in bodies, the breath gathered for the palm and shot out of it, needles driven out through a back; the straw doll,
    ///     the threads to everyone bound, and the giant needles that drop on them; the healing.
    /// With Visual effects off: the needles, and plain rings on the floor. The view from above (retired) gets flat ones (AcupunctureLook.cs).
    public partial class ArenaApp
    {
        static readonly Rgba NdJade = Game.NeedleJade, NdPale = new Rgba(0.8f, 1f, 0.9f), NdBlood = Game.NeedleBlood, NdRose = new Rgba(1f, 0.72f, 0.74f);
        static readonly Rgba NdSteel = new Rgba(0.78f, 0.84f, 0.88f);

        // --- What the body does (KatanaMoves.cs's language, as NinjaMoves.cs reads it) ------------------------------------------------

        /// One off the ear, one back across, a turn in the air and five out of it; both hands drawn in to a seal, and a palm thrust from the floor up.
        const string PinWhole =
            "h 0 13 15 33,.08 -9 15 42,.12 -12 14 42,.17 26 4 32,.25 24 0 29,.36 4 18 30,.5 2 24 34,.58 -6 24 40,.66 25 9 32,.8 24 11 31,.93 11 2 32,1.08 11 2 33,1.17 -7 11 29,1.24 29 2 31,1.5 28 2 31,1.9 13 15 33"
            + "|b 0 -10 20,.12 150 55,.17 0 0,.36 60 10,.58 120 50,.66 0 0,1.9 -10 20"
            + "|l 0 -2 -25 33,.16 -8 -18 26,.26 8 10 36,.32 5 13 38,.38 26 -4 32,.46 22 -14 30,.58 -6 -24 40,.66 25 -9 32,.8 24 -11 31,.93 11 -1.5 34,1.08 11 -1.5 34,1.17 14 -5 32,1.24 -9 -12 25,1.5 -9 -12 25,1.9 -2 -25 33"
            + "|g .88 0,.93 2,1.1 2,1.14 0|e 0 0,.86 0,.92 1,1.6 1,1.85 0"
            + "|w 0 14,.12 42,.17 -28,.3 -36,.38 26,.5 10,.58 0,.93 0,1.17 36,1.24 -38,1.5 -32,1.9 14|n 0 3,.12 -8,.17 24,.3 10,.38 24,.5 4,.58 -14,.66 30,.8 22,.93 4,1.17 -8,1.24 42,1.5 36,1.9 3"
            + "|c 0 -1.5,.17 5,.3 4,.38 5,.5 6,.58 -2,.66 7,.8 6,.93 4,1.17 9,1.24 11.5,1.5 10.5,1.9 -1.5|y .46 0,.65 -360|u 0 .6,.17 0,.48 0,.57 11,.66 0,1.9 .6"
            + "|R 0 0 1.5 0,.12 -8 6 0,.17 -10 7 0,.34 8 7 0,.56 -4 5 9,.66 -10 8 0,.93 -7 8 0,1.17 -10 9 0,1.24 -18 8 0,1.5 -18 8 0,1.9 0 1.5 0"
            + "|L 0 5 -4 10.5,.12 8 -5 4,.17 13 -5 0,.34 -9 -7 0,.56 4 -5 11,.66 12 -7 0,.93 8 -7 0,1.13 9 -7 7,1.24 20 -7 0,1.5 20 -7 0,1.9 5 -4 10.5";

        /// Its four moves, and s into each that it lands.
        static readonly NjMove[] PinMoves = { NjMove.Part(PinWhole, 0.06f, 0.3f), NjMove.Part(PinWhole, 0.27f, 0.5f), NjMove.Part(PinWhole, 0.46f, 0.86f), NjMove.Part(PinWhole, 0.9f, 1.9f) };
        static readonly float[] PinMeets = { 0.11f, 0.11f, 0.195f, 0.37f };

        /// A doll out of the sleeve, held up; three jabs, then it's slammed down and the nail driven through it.
        const string DollGo =
            "h 0 13 15 33,.14 4 6 26,.3 6 16 40,.42 -5 17 52,.5 17 1 41,.56 15 3 41,.64 -6 17 52,.72 17 1 39,.78 15 3 40,.86 -7 17 54,.94 18 0 40,1.0 15 4 40,1.18 -6 9 57,1.27 -7 8 58,1.36 20 1 13,1.66 20 1 13,2.05 13 15 33"
            + "|b 0 -10 20,.3 60 60,.42 60 90,.5 -60 -10,.64 60 90,.72 -60 -10,.86 60 90,.94 -60 -10,1.18 0 120,1.27 0 130,1.36 -6 -72,1.66 -6 -72,2.05 -10 20"
            + "|l 0 -2 -25 33,.14 2 -6 26,.28 18 -9 40,.5 17 -8 38,.56 18 -9 40,.72 17 -8 37,.78 18 -9 40,.94 17 -8 37,1.0 18 -9 40,1.18 17 -5 26,1.28 20 -4 5,1.66 20 -4 5,2.05 -2 -25 33"
            + "|w 0 14,.14 -16,.42 26,.5 -14,.64 26,.72 -14,.86 30,.94 -16,1.2 20,1.36 -10,1.66 -8,2.05 14|n 0 3,.14 14,.3 2,.42 -6,.5 14,.64 -6,.72 14,.86 -8,.94 16,1.27 4,1.36 52,1.66 48,2.05 3"
            + "|c 0 -1.5,.14 5,.3 2,.5 4,.64 2,.72 4,.86 1,.94 5,1.18 4,1.28 7,1.36 13,1.66 12.5,2.05 -1.5|u 0 .6,.14 0,1.12 0,1.24 8,1.36 0,2.05 .6"
            + "|R 0 0 1.5 0,.14 -7 7 0,1.1 -7 7 0,1.24 -6 6 7,1.36 -14 8 0,1.66 -14 8 0,2.05 0 1.5 0|L 0 5 -4 10.5,.14 8 -6 0,1.1 8 -6 0,1.24 6 -6 8,1.36 7 -10 0,1.66 7 -10 0,2.05 5 -4 10.5";

        /// A hand of its body, in the arena.
        Vector3 NdHand(Player p, bool left)
        {
            if (!NjOn(p))
                return OrbBy(p, 14f, left ? -8f : 8f, 30f);
            var v = NjOf(p).K.Now;
            int k = left ? KtLeft : KtHand;
            float u = HeroUnit(p), yaw = v[KtYaw] * Mathf.Deg2Rad, c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
            return OrbBy(p, (v[k] * c - v[k + 1] * s) * u, (v[k] * s + v[k + 1] * c) * u, (v[k + 2] + v[KtUp] - 0.4f * v[KtCrouch]) * u);
        }

        // --- What this screen keeps -------------------------------------------------------------------------------------------------------

        sealed class NdBody
        {
            public int N;
            public float From;  // the way to whoever threw the first
            public readonly float[] At = new float[Game.NeedleMax];
        }
        readonly Dictionary<int, NdBody> ndBodies = new Dictionary<int, NdBody>();  // enemies by id, players by -1 - id
        readonly List<int> ndGone = new List<int>();

        struct NdSeen { public V2 At; public float Z, T; }
        readonly Dictionary<int, NdSeen> ndSeen = new Dictionary<int, NdSeen>();  // whoever is bound, where they were last, and when
        float ndBlowAt = -9f;
        int ndDolls;

        /// Once a frame, before the bodies.
        void NeedleTick()
        {
            foreach (var e in game.Enemies.Values)
                if (e.NeedlesIn > 0 || ndBodies.Count > 0)
                    NdKeep(e.Id, e.NeedlesIn, e.Disp);
            foreach (var p in game.Players.Values)
                if (p.NeedleN > 0 || ndBodies.Count > 0)
                    NdKeep(-1 - p.Id, p.Downed ? 0 : p.NeedleN, p.Disp);
            ndGone.Clear();
            foreach (var id in ndBodies.Keys)
                if (id >= 0 ? !game.Enemies.ContainsKey(id) : !game.Players.ContainsKey(-1 - id))
                    ndGone.Add(id);
            foreach (int id in ndGone)
                ndBodies.Remove(id);
            bool bound = false;
            foreach (var fx in FxOf(FxKind.DollBind))
            {
                if (fx.Kind != FxKind.DollBind)
                    continue;
                bound = true;
                int id = (int)fx.Pos2.Y;
                if (game.Enemies.TryGetValue(id, out var e))
                    ndSeen[id] = new NdSeen { At = e.Disp, Z = LiftOf(e), T = juiceClock };
                else if (id <= Game.StandBase && game.Players.TryGetValue(Game.StandBase - id, out var q) && !q.Downed)  // (another player: Pvp.cs)
                    ndSeen[id] = new NdSeen { At = q.Disp, T = juiceClock };
            }
            if (!bound)
                ndSeen.Clear();
        }

        void NdKeep(int id, int n, V2 at)
        {
            ndBodies.TryGetValue(id, out var b);
            if (n <= 0)
            {
                if (b != null)
                    ndBodies.Remove(id);
                return;
            }
            if (b == null)
            {
                ndBodies[id] = b = new NdBody { From = id * 2.4f };
                float near = float.MaxValue;
                foreach (var p in game.Players.Values)
                    if (-1 - p.Id != id && p.Weapon != null && p.Weapon.Id == WeaponId.AcupunctureNeedles && p.Disp.DistanceTo(at) < near)
                    {
                        near = p.Disp.DistanceTo(at);
                        b.From = (p.Disp - at).Angle;
                    }
            }
            if (n > b.N)
            {
                for (int i = b.N; i < n && i < b.At.Length; i++)
                    b.At[i] = juiceClock;
                var mine = game.Me == null ? null : CmFx(FxKind.PinSwing, game.Me, 0);
                if (mine != null && mine.T < 0.6f && game.Me.Weapon.Id == WeaponId.AcupunctureNeedles)
                    NdBlow((int)mine.Pos2.Y == Game.PinFan ? 0.04f : 0.02f, (int)mine.Pos2.Y == Game.PinFan ? 3f : 1.5f);
            }
            b.N = n;
        }

        // --- How your own feels ---------------------------------------------------------------------------------------------------------------

        /// One however many it lands on.
        void NdBlow(float hold, float px)
        {
            if (juiceClock - ndBlowAt < 0.06f && juiceClock >= ndBlowAt)
                return;
            ndBlowAt = juiceClock;
            ClipBlow(hold, px);  // ClipFeel.cs
        }

        /// Juice's new-effects pass (EffectFeel).
        void NeedleFeel(Effect fx, Player me)
        {
            if (me == null)
                return;
            if (fx.Kind == FxKind.NeedleBurst && me.Weapon != null && me.Weapon.Id == WeaponId.AcupunctureNeedles && fx.Pos2.DistanceTo(me.Pos) < 40f)
                NdBlow(0.1f, 9f);
            else if (fx.Kind == FxKind.DollStab && (int)fx.Pos2.X == game.MyId)
            {
                int k = (int)fx.Pos2.Y;
                ClipBlow(k == 3 ? 0.11f : k == 2 ? 0.05f : 0.04f, k == 3 ? 11f : k == 2 ? 5f : 4f);
            }
        }

        // --- Drawn ------------------------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of theirs.
        void DrawNeedles(float t)
        {
            if (!Ef3D)
            {
                DrawNeedlesFlat();
                return;
            }
            ndDolls = 0;
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.NeedleShot)
                    NdFlying(b);
            foreach (var kv in ndBodies)
                NdStuck(kv.Key, kv.Value, t);
            foreach (var p in game.Players.Values)
            {
                if (p.Downed || p.Weapon == null || p.Weapon.Id != WeaponId.AcupunctureNeedles || p.VanishT > 0f)
                    continue;
                NdGather(p, t);
                NdDollOf(p);
            }
            foreach (var fx in FxOf(FxKind.NeedlePalm))
                if (fx.Kind == FxKind.NeedlePalm && fxOn && game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                    NdPalm(p, fx);
            foreach (var fx in FxOf(FxKind.NeedleBurst))
                if (fx.Kind == FxKind.NeedleBurst)
                    NdDriven(fx);
            foreach (var fx in FxOf(FxKind.NeedleHeal))
                if (fx.Kind == FxKind.NeedleHeal)
                    OrbMended(game.Players.TryGetValue((int)fx.Pos2.X, out var q) && !q.Downed ? q.Disp : fx.Pos, fx.T, (int)fx.Pos2.X * 13);  // (OrbMoves.cs)
            foreach (var fx in FxOf(FxKind.DollBind))
                if (fx.Kind == FxKind.DollBind)
                    NdBound(fx);
            foreach (var fx in FxOf(FxKind.DollWisp))
                if (fx.Kind == FxKind.DollWisp && fxOn)
                    NdWisp(fx);
        }

        /// One in the air, its streak behind it.
        void NdFlying(Bullet b)
        {
            if (b.Vel.IsZero)
                return;
            V2 dir = b.Vel.Normalized();
            float age = Mathf.Max(0f, b.Life0 - b.Life), back = Mathf.Min(b.Vel.Length * Mathf.Min(age, 0.05f), 70f);
            Vector3 d = new Vector3(dir.X, dir.Y, -0.05f), tip = Orb3(b.Pos + dir * 4f, 28f), h = tip - d * 17f;
            if (fxOn && back > 4f)
            {
                EfStick(h - d * back, h, 0.6f, 5f, NdJade.WithAlpha(0f), NdJade.WithAlpha(0.55f));
                EfStick(h - d * back, h, 0.4f, 2f, NdPale.WithAlpha(0f), Rgba.White.WithAlpha(0.9f));
            }
            NdNeedle(tip, d, 21f, NdJade);
        }

        static readonly float[] NdRound = { 0.1f, -0.75f, 0.5f, -0.35f, 0.9f }, NdUp = { 0.35f, 0.15f, 0.6f, 0.8f, 0.2f }, NdHigh = { 2f, 9f, 12f, 5f, -2f };

        /// Where needle `i` in a body of radius `r` goes in, and which way it points.
        static Vector3 NdIn(V2 c, float mid, float r, float from, int i, out Vector3 dir)
        {
            float a = from + NdRound[i % 5];
            var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), NdUp[i % 5]).normalized;
            dir = -o;
            return new Vector3(c.X + o.x * r * 0.42f, c.Y + o.y * r * 0.42f, mid + NdHigh[i % 5] * r / 16f);
        }

        static float NdMid(float r) => Mathf.Clamp(r * 1.25f, 14f, 60f);

        /// Those in a body; lit up, with a thread of breath to each, while the one who threw them gathers for the palm.
        void NdStuck(int id, NdBody b, float t)
        {
            V2 c;
            float r, mid;
            bool mate = id < 0;
            if (mate)
            {
                if (!game.Players.TryGetValue(-1 - id, out var q) || q.Downed || q.VanishT > 0f)
                    return;
                c = q.Disp; r = q.Def.BodyR; mid = 24f;
            }
            else
            {
                if (!game.Enemies.TryGetValue(id, out var e))
                    return;
                c = e.Disp; r = e.Radius; mid = NdMid(r) + LiftOf(e);
            }
            Player by = null;
            float charge = 0f, near = float.MaxValue;
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.AcupunctureNeedles || p.Downed || -1 - p.Id == id || p.Disp.DistanceTo(c) > Mathf.Min(near, Game.NeedleReach(p)))
                    continue;
                float q = NdCharge(p);
                if (q <= 0f)
                    continue;
                near = p.Disp.DistanceTo(c); by = p; charge = q;
            }
            if (by != null)
                NdMark(c, r + 14f - 10f * charge, Mathf.Min(1f, charge * 4f), t, NdJade);
            if (mate && fxOn)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                NdGlow(c, r + 14f, NdJade.WithAlpha(0.22f + 0.12f * pulse));
                for (int k = 0; k < 4; k++)  // motes rising off them while it heals
                {
                    float f = MathX.Fmod(t * 0.9f + k * 0.25f + id * 0.3f, 1f);
                    NdMote(Orb3(c + V2.FromAngle(k * 1.9f + id) * (r * 0.8f), 8f + 46f * f), 2.1f * (1f - 0.5f * f), 0.9f * Mathf.Min(1f, 4f * f) * (1f - f), NdJade);
                }
            }
            Vector3 seal = by == null ? Vector3.zero : Vector3.Lerp(NdHand(by, false), NdHand(by, true), 0.5f);
            for (int i = 0; i < b.N && i < Game.NeedleMax; i++)
            {
                Vector3 dir, tip = NdIn(c, mid, r, b.From, i, out dir);
                NdNeedle(tip, dir, 20f, NdJade.Mix(Rgba.White, 0.5f * charge));
                if (!fxOn)
                    continue;
                NdPop(tip, 13f, juiceClock - b.At[i], NdJade);
                if (by == null)
                    continue;
                Vector3 bead = tip - dir * 20f;
                EfPuff(OrbXY(bead), bead.z, 4f + 6f * charge, NdJade.WithAlpha(0.8f * charge));
                NdRay(seal, bead, 0.9f, 0.5f * charge * (0.7f + 0.3f * Mathf.Sin(t * 50f + id)), NdJade);
            }
        }

        /// How far `p` has gathered its breath for the palm.
        float NdCharge(Player p)
        {
            var fx = CmFx(FxKind.PinSwing, p, 0);
            return fx == null || (int)fx.Pos2.Y != Game.PinPalm || fx.T >= fx.Radius ? 0f : OrbSoft(fx.T, 0f, fx.Radius * 0.55f);
        }

        void NdGather(Player p, float t)
        {
            float charge = NdCharge(p);
            if (charge <= 0f || !fxOn)
                return;
            Vector3 m = Vector3.Lerp(NdHand(p, false), NdHand(p, true), 0.5f);
            EfPuff(OrbXY(m), m.z, 9f + 7f * charge, NdJade.WithAlpha(0.7f * charge));
            NdGlow(p.Disp, 60f, NdJade.WithAlpha(0.4f * charge));
            for (int i = 0; i < 14; i++)
            {
                float u = MathX.Fmod(OrbRnd(i) + t * 2.6f, 1f);
                Vector3 d = OrbFace(OrbRnd(i + 30) * MathX.Tau);
                EfStick(m + d * (42f * (1f - u)), m + d * (42f * (1f - u) + 9f), 2f, 0.3f, NdPale.WithAlpha(u * charge), NdJade.WithAlpha(0f));
            }
        }

        /// The palm: rings of breath shot forward.
        void NdPalm(Player p, Effect fx)
        {
            float g = fx.T;
            Vector3 hand = NdHand(p, false);
            V2 dir = V2.FromAngle(fx.Pos2.Y), side = dir.Orthogonal(), me = p.Disp;
            NdPop(hand, 26f, g, NdJade);
            for (int i = 0; i < 4; i++)
            {
                float u = OrbLin(g, 0.03f * i, 0.16f + 0.05f * i);
                if (u <= 0f || u >= 1f)
                    continue;
                float far = 18f + 190f * u;
                NdGust(hand + new Vector3(dir.X * far, dir.Y * far, -6f * u), dir, 10f + 34f * u, 4.4f * (1f - u) + 0.6f, NdPale.WithAlpha(0.95f * (1f - u)));
            }
            float f = 1f - OrbLin(g, 0.05f, 0.35f);
            if (f <= 0f)
                return;
            EfBegin(me);
            EfDown();
            VQuad(me + dir * 16f - side * 10f, NdPale.WithAlpha(0.6f * f), me + dir * 16f + side * 10f, NdPale.WithAlpha(0.6f * f), me + dir * 250f + side * 70f, NdJade.WithAlpha(0f), me + dir * 250f - side * 70f, NdJade.WithAlpha(0f));
            EfUp();
            EfEnd();
        }

        /// A ring standing across `dir`, leaning on ahead (it would be a bare line seen from the side).
        void NdGust(Vector3 c, V2 dir, float r, float w, Rgba col)
        {
            V2 side = dir.Orthogonal();
            Vector3 was = default(Vector3);
            for (int i = 0; i <= 26; i++)
            {
                float a = MathX.Tau * i / 26f, y = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                var at = new Vector3(c.x + side.X * y + dir.X * z * 0.6f, c.y + side.Y * y + dir.Y * z * 0.6f, Mathf.Max(0.6f, c.z + z * 0.85f));
                if (i > 0)
                    EfStick(was, at, w, w, col, col);
                was = at;
            }
        }

        /// Needles driven right through a body, and out of its back.
        void NdDriven(Effect fx)
        {
            int n = (int)fx.Radius / 1000;
            float r = fx.Radius % 1000f;
            V2 dir = (fx.Pos - fx.Pos2).IsZero ? new V2(1f, 0f) : (fx.Pos - fx.Pos2).Normalized(), side = dir.Orthogonal();
            NdBurst(fx.Pos + dir * 8f, Mathf.Max(46f, r + 26f), fx.T, 11 + n * 7, NdPale, NdJade, 110f);
            for (int i = 0; i < n && fx.T < 0.18f; i++)
            {
                float off = i - (n - 1) * 0.5f;
                Vector3 w = new Vector3(dir.X + side.X * 0.3f * off, dir.Y + side.Y * 0.3f * off, 0.12f).normalized, s = Orb3(fx.Pos + side * (3f * off), NdMid(r) + 5f * (i % 3 - 1));
                NdThrough(s, s + w * (100f + r), fx.T, 0.11f);
            }
        }

        void NdThrough(Vector3 a, Vector3 b, float t, float dur)
        {
            Vector3 d = (b - a).normalized, tip = Vector3.Lerp(a, b, t / dur), tail = Vector3.Lerp(a, b, OrbLin(t, 0.05f, dur + 0.07f));
            if (fxOn)
            {
                EfStick(tail, tip, 0.6f, 5.8f, NdJade.WithAlpha(0f), NdJade.WithAlpha(0.55f));
                EfStick(tail, tip, 0.4f, 2.3f, NdPale.WithAlpha(0f), Rgba.White.WithAlpha(0.9f));
            }
            if (t < dur)
                NdNeedle(tip, d, 20f, NdJade, 1f, 1.15f);
        }

        // --- The Straw Doll ----------------------------------------------------------------------------------------------------------------------

        /// Its owner's doll out now; null: none, or dropped.
        Effect NdDoll(Player p)
        {
            var fx = CmFx(FxKind.StrawDoll, p, 0);
            return fx == null || fx.Pos2.Y > 0.5f ? null : fx;
        }

        /// The doll slammed down: on the floor where its nail went in.
        Effect NdNail(Player p)
        {
            var fx = CmFx(FxKind.DollStab, p, 0);
            return fx != null && (int)fx.Pos2.Y == Game.DollStabs.Length - 1 ? fx : null;
        }

        /// Where its threads start from, `t` s in.
        Vector3 NdHeart(Player p, float t)
        {
            var nail = NdNail(p);
            return nail != null ? Orb3(nail.Pos, 6f) : t >= 1.3f ? OrbBy(p, Game.DollAhead, 0f, 6f) : NdHand(p, true) + new Vector3(0f, 0f, 4f);
        }

        void NdDollOf(Player p)
        {
            var fx = NdDoll(p);
            if (fx == null || fx.T < 0.14f || fx.T > 1.9f)
                return;
            float t = fx.T, j = 0f, gone = 1f - OrbLin(t, 1.75f, 1.9f);
            int n = 0;
            foreach (float s in Game.DollStabs)
            {
                if (t >= s && n < 3)
                    n++;
                if (t > s && t < s + 0.14f)
                    j = 2.4f * Mathf.Sin((t - s) * 90f) * (1f - (t - s) / 0.14f);
            }
            var nail = NdNail(p);
            bool down = nail != null || t >= 1.3f;
            V2 dir = V2.FromAngle(nail != null ? nail.Radius : p.Aim);
            V2 on = nail != null ? nail.Pos : p.Disp + dir * Game.DollAhead;
            Vector3 at = down ? Orb3(on, 1f) : NdHand(p, true) + new Vector3(dir.X * (3f + j), dir.Y * (3f + j), -11f);
            NdStraw(at, dir.Angle + (down ? 0.25f : -0.35f), (down ? 1.15f : 1f) * OrbLin(t, 0.14f, 0.24f) * gone + 0.02f, down ? 0 : n, down);
            if (nail != null)
                NdNeedle(Orb3(on, 2f), new Vector3(0.1f * dir.X, 0.1f * dir.Y, -1f), 34f, NdBlood, gone, 1.5f);
            if (!fxOn)
                return;
            Vector3 heart = NdHeart(p, t);
            for (int k = 0; k < Game.DollStabs.Length; k++)
                NdPop(heart, k == 3 ? 34f : 17f, t - Game.DollStabs[k], NdBlood);
        }

        /// The straw doll: its feet at `at` (lying: its middle), with `stuck` needles in it.
        void NdStraw(Vector3 at, float face, float size, int stuck, bool lies)
        {
            Rgba straw = new Rgba(0.86f, 0.7f, 0.36f), dark = new Rgba(0.62f, 0.45f, 0.2f), tie = new Rgba(0.8f, 0.12f, 0.16f);
            MsBegin(new V2(at.x, at.y), face, size, new Rgba(0.2f, 0.1f, 0.04f), 26f);
            float z = at.z / size;
            System.Func<float, float, float, Vector3> v = (x, y, h) => lies ? new Vector3(h - 11f, y, z + 2.5f + x) : new Vector3(x, y, z + h);
            MsLimb(v(0f, 0f, 9f), v(0f, 0f, 16f), 3.3f, 3f, straw);
            MsLimb(v(0f, -9f, 15.5f), v(0f, 9f, 15.5f), 1.9f, 1.9f, straw);
            MsLimb(v(0f, -1.6f, 9f), v(0f, -3.6f, 1f), 2f, 1.7f, straw);
            MsLimb(v(0f, 1.6f, 9f), v(0f, 3.6f, 1f), 2f, 1.7f, straw);
            MsBlob(v(0f, 0f, 22f), Vector3.right, Vector3.up, Vector3.forward, 4.2f, 4.2f, 4.4f, straw);
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(v(0f, s * 7.2f, 15.5f), v(0f, s * 8f, 15.5f), 2.4f, 2.4f, tie);
                MsLimb(v(0f, s * 3.2f, 2.4f), v(0f, s * 3.4f, 1.6f), 2.3f, 2.3f, tie);
                for (int i = 0; i < 3; i++)
                    MsLimb(v(0f, s * 9f, 15.5f), v((i - 1) * 1.6f, s * 12.5f, 15.5f + (i - 1) * 1.2f), 0.5f, 0.2f, dark);
            }
            MsLimb(v(0f, 0f, 18.2f), v(0f, 0f, 19f), 2.7f, 2.7f, tie);
            MsLimb(v(0f, 0f, 11.4f), v(0f, 0f, 12.6f), 3.7f, 3.7f, tie);
            MsLimb(v(3.6f, -1.6f, 22.6f), v(3.8f, -1.6f, 22.6f), 0.8f, 0.8f, dark);
            MsLimb(v(3.6f, 1.6f, 22.6f), v(3.8f, 1.6f, 22.6f), 0.8f, 0.8f, dark);
            MsEnd(MsHeroIds - 4700000 - ndDolls++, face, 0);
            V2 f = V2.FromAngle(face), r = f.Orthogonal();
            for (int i = 0; i < stuck; i++)
            {
                V2 o = f + r * ((i - 1) * 3f), d = f * -0.5f + r * (-0.5f + 0.5f * i);
                NdNeedle(at + new Vector3(o.X, o.Y, (12f + 2.5f * i) * size), new Vector3(d.X, d.Y, -0.3f), 15f, NdBlood, 1f, 0.8f);
            }
        }

        /// An enemy bound to a doll: its mark, the thread to it, and at each stab a needle as long as a spear out of the air.
        void NdBound(Effect fx)
        {
            int id = (int)fx.Pos2.Y;
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                return;
            var doll = NdDoll(p);
            if (doll == null || Mathf.Abs(doll.T - fx.T) > 0.1f)
                return;  // (dropped)
            float t = fx.T, last = Game.DollStabs[3], bound = OrbSoft(t, 0.26f, 0.44f), end = 1f - OrbLin(t, last + 0.05f, last + 0.35f), lost = 99f;
            V2 c = fx.Pos;
            float up = 0f;
            if (ndSeen.TryGetValue(id, out var seen))
            {
                c = seen.At; up = seen.Z;
                if (juiceClock - seen.T > 0.001f)  // (dead since)
                {
                    lost = t - (juiceClock - seen.T);
                    end *= 1f - OrbLin(t, lost, lost + 0.12f);
                }
            }
            float mid = NdMid(fx.Radius) + up;
            NdMark(c, fx.Radius + 9f, bound * end, -t, NdBlood);
            float flash = 0f;
            foreach (float s in Game.DollStabs)
                if (t >= s && t < s + 0.15f)
                    flash = 1f - (t - s) / 0.15f;
            if (bound > 0f && end > 0f)
            {
                Vector3 heart = NdHeart(p, t), to = Orb3(c, mid), q = heart;
                Rgba col = NdBlood.Mix(Rgba.White, 0.75f * flash).WithAlpha(0.85f * end);
                for (int i = 1; i <= 14 && i / 14f <= bound; i++)
                {
                    float u = i / 14f;
                    Vector3 n = Vector3.Lerp(heart, to, u) + new Vector3(0f, 0f, (16f + 3f * Mathf.Sin(t * 6f + id)) * Mathf.Sin(MathX.Pi * u));
                    EfStick(q, n, 1.3f + 2.6f * flash, 1.3f + 2.6f * flash, col, col);
                    q = n;
                }
            }
            for (int i = 0; i < Game.DollStabs.Length; i++)
            {
                float s = Game.DollStabs[i], big = i == 3 ? 1.9f : 1.15f;
                if (t < s - 0.09f || s > lost + 0.05f)
                    continue;
                float fall = OrbLin(t, s - 0.09f, s), a = 1f - OrbLin(t, s + (i == 3 ? 0.35f : 0.1f), s + (i == 3 ? 0.6f : 0.24f));
                if (a > 0f)
                {
                    Vector3 dir = new Vector3(i == 3 ? 0f : 0.28f * (i - 1), 0.1f, -1f).normalized, tip = Orb3(c, i == 3 ? 3f : 13f) - dir * (150f * (1f - fall * fall));
                    NdNeedle(tip, dir, 62f * big, NdBlood.Mix(NdRose, 0.25f), 0.92f * a, 2.1f * big);
                    if (fall < 1f && fxOn)
                        EfStick(tip - dir * (62f * big + 70f), tip - dir * (40f * big), 0.5f, 9f * big, NdBlood.WithAlpha(0f), NdRose.WithAlpha(0.6f));
                }
                if (fxOn)
                    NdPop(Orb3(c, i == 3 ? 8f : 22f), 20f * big, t - s, NdBlood);
            }
            if (last <= lost + 0.05f)
                NdBurst(c, Mathf.Max(44f, fx.Radius + 24f), t - last, 31 + 9 * (id & 15), NdRose, NdBlood, 0f);
        }

        /// Healing on its way from one of them.
        void NdWisp(Effect fx)
        {
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out var q))
                return;
            int seed = (int)fx.Pos2.Y * 7 + 1;
            Vector3 a = Orb3(fx.Pos, 26f), b = Orb3(q.Disp, 24f);
            V2 side = (OrbXY(b) - OrbXY(a)).Normalized().Orthogonal() * ((OrbRnd(seed) - 0.5f) * 90f);
            System.Func<float, Vector3> way = s =>
            {
                float u = OrbSoft(s, 0f, Game.DollWispTime), h = Mathf.Sin(MathX.Pi * u);
                return Vector3.Lerp(a, b, u) + new Vector3(side.X * h, side.Y * h, 42f * h);
            };
            Vector3 w = way(fx.T);
            for (int i = 1; i <= 9; i++)
            {
                Vector3 n = way(Mathf.Max(0f, fx.T - 0.014f * i));
                float f0 = 1f - (i - 1) / 9f, f1 = 1f - i / 9f;
                if ((n - w).sqrMagnitude > 0.3f)
                    EfStick(w, n, 5f * f0, 5f * f1, NdJade.WithAlpha(0.8f * f0), NdJade.WithAlpha(0.8f * f1));
                w = n;
            }
            w = way(fx.T);
            if (fx.T < Game.DollWispTime)
                EfPuff(OrbXY(w), w.z, 7f, NdPale);
        }

        // --- Pieces ---------------------------------------------------------------------------------------------------------------------------------

        /// An acupuncture needle: a fine steel shaft, a wound handle and a bead on it. `dir`: the way it points.
        void NdNeedle(Vector3 tip, Vector3 dir, float len, Rgba bead, float a = 1f, float k = 1f)
        {
            if (a <= 0.01f)
                return;
            dir = dir.normalized;
            Vector3 end = tip - dir * len, mid = tip - dir * (len * 0.56f);
            Rgba dark = EfShade(bead, 0.45f).WithAlpha(a), lit = bead.Mix(Rgba.White, 0.55f).WithAlpha(a);
            EfStick(mid, tip, 2.1f * k, 0.5f * k, NdSteel.WithAlpha(a), Rgba.White.WithAlpha(a));
            EfStick(end, mid, 3.3f * k, 2.9f * k, dark, bead.WithAlpha(a));
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Vector3.Lerp(end, mid, (i + 0.35f) / 4f);
                EfStick(p, p + dir * (len * 0.045f), 3.9f * k, 3.9f * k, lit, lit);
            }
            EfBall(OrbXY(end), end.z, 2.7f * k, bead.Mix(Rgba.White, 0.15f).WithAlpha(a), 10);
        }

        void NdGlow(V2 c, float r, Rgba col)
        {
            if (col.A <= 0.01f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, r, col, col.WithAlpha(0f), 32);
            EfUp();
            EfEnd();
        }

        void NdMote(Vector3 p, float s, float a, Rgba col)
        {
            if (a <= 0f || s < 0.2f)
                return;
            p.z = Mathf.Max(1f, p.z);
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = OrbFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f);
                EfStick(p - d, p + d, s * 0.7f, s * 0.7f, col.Mix(Rgba.White, 0.65f).WithAlpha(a), col.WithAlpha(a));
            }
        }

        void NdRay(Vector3 a, Vector3 b, float w, float al, Rgba col)
        {
            Rgba core = col.Mix(Rgba.White, 0.25f);
            EfStick(a, b, w * 2.4f, w * 2.4f, col.WithAlpha(0.3f * al), col.WithAlpha(0.3f * al));
            EfStick(a, b, w, w, core.WithAlpha(0.95f * al), core.WithAlpha(0.95f * al));
        }

        /// A hit: a flat ring facing you and a few sparks.
        void NdPop(Vector3 p, float r, float age, Rgba col)
        {
            if (age < 0f || age > 0.2f)
                return;
            float k = age / 0.2f, e = OrbEase(k, 0f, 1f);
            EfPuff(OrbXY(p), p.z, r * 0.8f * (1f - k), col.Mix(Rgba.White, 0.5f).WithAlpha(0.9f));
            OrbHoop(p, r * (0.4f + 1.1f * e), 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - k) + 0.4f, col.WithAlpha(1f - k), 20);
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 8f + p.x);
                EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.8f * e)), 2.6f * (1f - k), 0.4f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(1f - k));
            }
        }

        /// A ring on the floor round a body: it's marked.
        void NdMark(V2 c, float r, float a, float t, Rgba col)
        {
            if (a <= 0f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, r, col.WithAlpha(0.3f * a), col.WithAlpha(0.06f * a), 28);
            Arc(c, r, 2.2f, col.WithAlpha(0.9f * a), 32);
            for (int i = 0; i < 5; i++)
            {
                V2 d = V2.FromAngle(t * 1.6f + i * MathX.Tau / 5f);
                Line(c + d * (r - 5f), c + d * (r + 5f), 2.4f, col.Mix(Rgba.White, 0.4f).WithAlpha(a));
            }
            EfUp();
            EfEnd();
        }

        /// It goes off on the floor: `hot` its heart, `col` the rest, a shaft `pillar` high (0: none).
        void NdBurst(V2 at, float R, float age, int seed, Rgba hot, Rgba col, float pillar)
        {
            if (age < 0f || age > 0.95f)
                return;
            float e = OrbEase(age, 0f, 0.3f), k = OrbLin(age, 0f, 0.42f), f = 1f - OrbLin(age, 0.08f, 0.8f);
            EfBegin(at);
            EfDown();
            FanGradient(at, R, hot.WithAlpha(0.6f * f), col.WithAlpha(0.1f * f), 40);
            if (k < 1f)
                Arc(at, R * e, 6f * (1f - k) + 1.5f, hot.WithAlpha(1f - k), 56);
            EfUp();
            if (k < 1f && fxOn)
            {
                EfWave(at, R * e, 44f * (1f - k) + 4f, col.WithAlpha(0.85f * (1f - k)), 52);
                EfWave(at, R * 0.6f * e, 60f * (1f - k), hot.WithAlpha(0.6f * (1f - k)), 44);
            }
            EfEnd();
            if (!fxOn)
                return;
            if (age < 0.2f)
            {
                float q = age / 0.2f, big = OrbEase(q, 0f, 1f);
                EfDome(at, R * (0.35f + 0.55f * big), R * (0.3f + 0.4f * big), col.WithAlpha(0.55f * (1f - q)));
                EfPuff(at, 20f, R * 0.42f * (0.6f + 0.6f * q), hot.WithAlpha(0.95f * (1f - q)));
            }
            for (int i = 0; i < 14 && k < 1f; i++)
            {
                float far = R * (0.75f + 0.5f * OrbRnd(i + seed + 80)), up = far * 0.55f * (0.15f + 0.75f * OrbRnd(i + seed + 40)), a = e * (0.2f + 0.75f * k);
                V2 d = V2.FromAngle((i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / 14f);
                EfStick(Orb3(at + d * (far * a), 12f + up * a), Orb3(at + d * (far * e), 12f + up * e), 4.5f * (1f - k), 0.6f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(0.8f * (1f - k)));
            }
            for (int i = 0; i < 20; i++)
            {
                float life = 0.45f + 0.5f * OrbRnd(i + seed + 57), u = age / life;
                if (u > 1f)
                    continue;
                V2 d = V2.FromAngle(OrbRnd(i + seed + 9) * MathX.Tau) * (R * (0.5f + 0.9f * OrbRnd(i + seed + 31)) * (1f - (1f - u) * (1f - u)));
                NdMote(Orb3(at + d, 14f + 80f * OrbRnd(i + seed + 77) * u * (1.5f - u)), 2.6f * (1f - 0.6f * u), 1f - u, col);
            }
            if (pillar > 0f && age < 0.55f)
            {
                float q = 1f - OrbLin(age, 0.06f, 0.55f);
                OrbShaft(at, R * 0.9f * q + 6f, pillar, col.WithAlpha(0.6f * q));
                OrbShaft(at, R * 0.4f * q + 3f, pillar * 1.2f, hot.WithAlpha(0.9f * q));
            }
        }
    }
}
