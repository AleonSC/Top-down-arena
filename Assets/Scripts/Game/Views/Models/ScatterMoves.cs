using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Scattergun with the whole body, in the 3D view (rules: Core/Scattergun.cs; what was picked: Docs/ScattergunRework.md). Two clips in KatanaMoves.cs's pose
    /// language, played through the Soldier's own body (SdTick, SoldierPose3D.cs), so it still walks, casts and dodges as with any gun:
    ///   - Slamfire (ScSlam): from the shoulder down to the hip as the blasts come faster, braced for the sixth, then two shells thumbed in. ScatGap's times are the
    ///     clip's (ScShotAt), so each blast puts the clip where it belongs.
    ///   - Skeet (ScToss): the grenade off its vest and up, the gun after it; the muzzle goes where the grenade is.
    ///   - ScDraw, in both passes: each blast's light, front of air, sparks and smoke (no muzzle flash), who the sixth throws (FxKind.ScatterSlam), the grenade
    ///     in the air and its lightning. Smaller blasts' pellets are the real rounds (ShotLooks.cs).
    public partial class ArenaApp
    {
        // h the grip, b the way the barrels point, g the left hand on the pump, l where that hand is otherwise, w n c the body, R L the feet, E: something in the left hand
        const string ScH0 = "13 7.5 28", ScL0 = "16 -8 24", ScR0 = "-7 6.6 0", ScF0 = "6.8 -4.6 0";
        static readonly KtClip ScSlam = new KtClip("h 0 " + ScH0 + ",.1 13 8 27,.5 11 10 24,1.0 9 11 22,1.4 7 12 21,1.7 7 12 21,1.78 2 13 20,1.95 7 12 22,2.1 11 9 23,2.62 11 9 23,2.85 " + ScH0
            + "|b 0 0 0,1.72 0 0,1.95 0 4,2.1 -28 18,2.62 -28 18,2.85 0 0|g 0 1,1.96 1,2.05 0,2.62 0,2.74 1"
            + "|l 0 " + ScL0 + ",1.96 20 -4 22,2.06 4 -10 16,2.13 4 -10 16,2.22 17 1 22,2.28 19 1 23,2.36 4 -10 16,2.41 4 -10 16,2.5 17 1 22,2.56 19 1 23,2.7 24 -2 26"
            + "|w 0 36,.5 30,1.0 24,1.45 20,1.72 18,1.8 34,2.1 22,2.6 22,2.85 36|n 0 4,.12 8,.5 10,1.0 14,1.45 20,1.7 24,1.78 -12,1.95 -4,2.1 12,2.6 12,2.85 4|c 0 2,.5 4,1.0 6,1.45 8,1.7 11,1.78 7,1.95 3,2.1 5,2.6 5,2.85 2"
            + "|R 0 " + ScR0 + ",1.5 " + ScR0 + ",1.58 -8 8 5,1.67 -13 10 0,2.05 -13 10 0,2.18 -10 8 3,2.32 " + ScR0 + "|L 0 " + ScF0 + ",1.38 " + ScF0 + ",1.5 10 -7 5,1.6 16 -9 0,2.2 16 -9 0,2.34 11 -7 3,2.48 " + ScF0
            + "|E 0 0,2.09 0,2.12 1,2.24 1,2.27 0,2.37 0,2.4 1,2.52 1,2.55 0");
        static readonly KtClip ScToss = new KtClip("h 0 " + ScH0 + ",.12 5 13 20,.5 5 13 20,.66 10 9 27,.76 12 8 29,1.1 12 8 29,1.45 " + ScH0 + "|b 0 0 0,.12 14 -22,.45 14 -18,.66 0 30,.76 0 31,1.05 0 28,1.45 0 0|g 0 1,.03 1,.1 0,.62 0,.72 1"
            + "|l 0 " + ScL0 + ",.12 3 -10 17,.18 3 -10 16,.28 4 -14 13,.36 19 -9 38,.42 14 -9 46,.52 14 -9 42,.66 24 -3 34|w 0 36,.12 10,.26 -14,.36 38,.5 34,.72 34,1.45 36|n 0 4,.12 12,.28 18,.37 -8,.5 -8,.72 -12,1.0 -10,1.45 4|c 0 2,.15 5,.28 9,.37 1,.6 3,1.45 2"
            + "|R 0 " + ScR0 + "|L 0 " + ScF0 + ",.2 " + ScF0 + ",.28 8 -7 5,.36 14 -8 0,1.15 14 -8 0,1.3 10 -6 3,1.45 " + ScF0 + "|E 0 1,.35 1,.351 0");
        static readonly float[] ScShotAt = { 0.15f, 0.53f, 0.85f, 1.1f, 1.3f, 1.72f }, ScHeats = { 0f, 0.05f, 0.12f, 0.3f, 0.55f, 1f };  // s into ScSlam each blast goes; how hot each leaves the barrels
        const float ScSlamEnd = 2.85f, ScTossFrom = 0.14f, ScTossUp = 0.35f, ScTossBang = 0.86f, ScTossEnd = 1.45f, ScTossRate = (ScTossBang - ScTossFrom) / Game.ScatFlight;
        const float ScTopZ = 104f;  // px: how high the grenade is as it's shot
        static readonly Rgba ScDart = new Rgba(0.42f, 0.78f, 1f), ScSpark = new Rgba(1f, 0.55f, 0.16f), ScRed = new Rgba(0.85f, 0.2f, 0.16f);

        struct ScShot { public float T, Dir, El, Kick, Far; public Vector3 At; public int Num, Seed; }  // Num: 1-6 Slamfire's, 0 Skeet's (Far: how far its pellets go)

        sealed class ScState
        {
            public int Seq = -1, Num;       // Player.ScatSeq as last seen; the last blast
            public float Fired = -9f, Told = -9f, Rate = 1f, Heat, Feet, Clock = -9f;  // when it went, by the round leaving; when Seq last rose
            public int Toss; public float TossAt = -9f, Turn, Up = 0.52f;  // Skeet: its zone, since when, where the grenade is off the aim and up (radians)
            public Vector3 Hand;            // where the left hand was last drawn, in the arena
            public readonly List<ScShot> Shots = new List<ScShot>();
        }
        readonly Dictionary<int, ScState> scStates = new Dictionary<int, ScState>();

        sealed class ScNade { public Vector3 From, Top; public bool Up, Shot; public float ShotAt; public readonly List<int> On = new List<int>(); }
        readonly Dictionary<int, ScNade> scNades = new Dictionary<int, ScNade>();

        float scFeet; Vector3 scFootR, scFootL;  // the Soldier being drawn: how far its feet are where the clip has them

        ScState ScOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!scStates.TryGetValue(key, out var s))
                scStates[key] = s = new ScState();
            return s;
        }

        void ClearScatterLooks() { scStates.Clear(); scNades.Clear(); }

        /// Juice, each frame: the blasts and grenades the game tells of.
        void UpdateScatterLooks()
        {
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.Scattergun)
                    continue;
                var s = ScOf(p);
                float dt = Mathf.Clamp(juiceClock - s.Clock, 0f, 0.1f);
                bool cold = s.Seq < 0 || juiceClock - s.Clock > 0.5f;
                s.Clock = juiceClock; s.Heat *= Mathf.Exp(-1.3f * dt);
                if (s.Seq != p.ScatSeq)
                {
                    s.Seq = p.ScatSeq;
                    if (!cold && p.ScatBlast > 0)
                    {
                        if (juiceClock - s.Fired > 0.12f)
                            s.Fired = juiceClock;  // (its rounds aren't here yet)
                        s.Told = juiceClock;
                        ScBlastIs(p, s, p.ScatBlast);
                    }
                }
                while (s.Shots.Count > 0 && juiceClock - s.Shots[0].T > 1.4f)
                    s.Shots.RemoveAt(0);
            }
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.ShockGrenade)
                    continue;
                if (!scNades.TryGetValue(z.Id, out var n))
                {
                    scNades[z.Id] = n = new ScNade { Top = new Vector3(z.Pos.X, z.Pos.Y, ScTopZ) };
                    if (game.Players.TryGetValue(z.Owner, out var o) && o.Weapon != null && o.Weapon.Id == WeaponId.Scattergun && z.Duration - z.T < Game.ScatFlight)
                    {
                        var s = ScOf(o); s.Toss = z.Id; s.TossAt = juiceClock - (z.Duration - z.T); s.Hand = Vector3.zero;
                    }
                }
                float age = z.Duration - z.T;
                game.Players.TryGetValue(z.Owner, out var by);
                if (!n.Up && age >= (ScTossUp - ScTossFrom) / ScTossRate)
                {
                    n.Up = true;
                    Vector3 hand = by == null ? Vector3.zero : ScOf(by).Hand;
                    n.From = hand.z > 1f ? hand : by != null ? new Vector3(by.Disp.X, by.Disp.Y, 40f) : n.Top;
                }
                if (by != null && ScOf(by).Toss == z.Id && !n.Shot)
                {
                    V2 d = z.Pos - by.Disp; var s = ScOf(by);
                    s.Turn = Mathf.Clamp(MathX.WrapPi(d.Angle - by.Aim), -1.3f, 1.3f); s.Up = Mathf.Clamp(Mathf.Atan2(ScTopZ - 34f, d.Length), 0.2f, 1.2f);
                }
                if (n.Shot || age < Game.ScatFlight)
                    continue;
                n.Shot = true; n.ShotAt = juiceClock;
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && e.Disp.DistanceTo(z.Pos) < z.Radius + e.Radius)
                        n.On.Add(e.Id);
            }
            altGone.Clear();
            foreach (int id in scNades.Keys)
                if (!game.Zones.ContainsKey(id))
                    altGone.Add(id);
            foreach (int id in altGone)
                scNades.Remove(id);
        }

        /// The blast that has just gone is Slamfire's `num`-th.
        void ScBlastIs(Player p, ScState s, int num)
        {
            s.Num = num; s.Rate = PwLone ? 1f : game.FireRate(p); s.Heat = Mathf.Max(s.Heat, ScHeats[num - 1]);
            int i = s.Shots.Count - 1;
            if (i >= 0 && s.Shots[i].Num > 0 && juiceClock - s.Shots[i].T < 0.12f)
            {
                var b = s.Shots[i]; b.Num = num; b.Kick = ScKick(num); s.Shots[i] = b;
            }
        }

        static float ScKick(int num) => num == 0 ? 1.1f : num == Game.ScatBlasts ? 2.1f : 0.7f + 0.05f * num;

        /// Its rounds have just left the muzzle at `at` (ScattergunShot). On a guest they may be ahead of the word on which blast it is: the next, then.
        void ScFired(Player p, Vector3 at)
        {
            var s = ScOf(p);
            int num = juiceClock - s.Told < 0.1f && s.Num > 0 ? s.Num : s.Num % Game.ScatBlasts + 1;
            s.Fired = juiceClock; s.Toss = 0;
            s.Shots.Add(new ScShot { T = juiceClock, At = at, Dir = p.Aim, Num = num, Kick = ScKick(num), Seed = (int)(juiceClock * 613f) % 9973 });
            if (num != s.Num)
                ScBlastIs(p, s, num);
            if (p == game.Me)
                ScatBlast(V2.FromAngle(p.Aim), num, ScKick(num));  // ClipFeel.cs
        }

        /// FxKind.Skeet: it shoots the grenade at fx.Pos2.
        void ScSkeetShot(Player p, Effect fx)
        {
            var s = ScOf(p);
            Vector3 top = new Vector3(fx.Pos2.X, fx.Pos2.Y, ScTopZ), at = new Vector3(fx.Pos.X, fx.Pos.Y, 34f);
            if (GunTipOf(p, 1, out V2 tip, out float z))
                at = new Vector3(tip.X, tip.Y, z);
            Vector3 d = top - at;
            s.Shots.Add(new ScShot { T = juiceClock, At = at, Dir = Mathf.Atan2(d.y, d.x), El = Mathf.Atan2(d.z, new Vector2(d.x, d.y).magnitude), Kick = ScKick(0), Far = d.magnitude, Seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973 });
            if (!tankSeen.TryGetValue(p.Id, out var seen))
                tankSeen[p.Id] = seen = new TankSeen();
            seen.T = juiceClock; seen.Ejected = false;
            s.Num = 0; s.Fired = -9f;
        }

        // --- The body ------------------------------------------------------------------------------------------------------------

        /// Where in which clip it is; null: in none (aiming, standing by, running: SoldierPose3D.cs).
        KtClip ScClipOf(Player p, out float at)
        {
            at = 0f;
            if (PwLone || p.Weapon.Id != WeaponId.Scattergun || !scStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) || juiceClock - s.Clock > 0.5f)
                return null;
            if (s.Toss != 0)
            {
                at = ScTossFrom + (juiceClock - s.TossAt) * ScTossRate;
                if (at < ScTossEnd)
                    return ScToss;
            }
            if (s.Num == 0)
                return null;
            float since = (juiceClock - s.Fired) * s.Rate;
            at = ScShotAt[s.Num - 1] + since;
            if (s.Num == Game.ScatBlasts)
                return at < ScSlamEnd ? ScSlam : null;
            if (since > Game.ScatGap[s.Num - 1] + 0.1f && !(SdFiring(p) && since < 1.5f))
                return null;
            at = Mathf.Min(at, ScShotAt[s.Num] - 0.02f);  // (waiting to fire)
            return ScSlam;
        }

        /// SdTick: its pose in that clip, `c` at `t` (the Grenade Launcher's too: NadeMoves.cs).
        SdPose ScPose(Player p, KtClip c, float t)
        {
            var s = ScOf(p);
            System.Func<int, Vector3> V = k => new Vector3(c.At(k, t, 0f), c.At(k + 1, t, 0f), c.At(k + 2, t, 0f));
            float bend = c.At(KtLean, t, 0f) * Mathf.Deg2Rad;
            var q = new SdPose
            {
                R = V(KtHand), L = V(KtLeft), Yaw = c.At(KtBlade, t, 0f) * Mathf.Deg2Rad, Pitch = c.At(KtBlade + 1, t, 0f) * Mathf.Deg2Rad, On = c.At(KtGrip, t, 0f),
                Twist = c.At(KtTwist, t, 0f) * Mathf.Deg2Rad, Lean = bend / 1.35f, Nod = 0.14f * bend, Crouch = c.At(KtCrouch, t, 0f), Bob = 0.5f, Sway = 0.15f,
            };
            if (c == ScToss)
            {
                float on = KtSoft((t - 0.45f) / 0.22f) * (1f - KtSoft((t - 1.08f) / 0.34f)), turn = s.Turn * on;  // the muzzle goes where the grenade is
                q.Pitch = Mathf.Lerp(q.Pitch, s.Up, on); q.Yaw += turn; q.Twist += 0.8f * turn;
                float cs = Mathf.Cos(turn), sn = Mathf.Sin(turn);
                q.R = new Vector3(q.R.x * cs - q.R.y * sn, q.R.x * sn + q.R.y * cs, q.R.z);
                q.Look = 0.2f * turn; q.Nod -= 0.5f * on * s.Up;
            }
            scFootR = V(KtFootR); scFootL = V(KtFootL);
            return q;
        }

        /// SdTick, whatever it's doing: its feet go into the clip's places and out of them (HeroBlender.cs has them walk instead when it does).
        void ScStand(Player p, bool on)
        {
            scFeet = 0f;
            if (PwLone || p.Weapon.Id != WeaponId.Scattergun && p.Weapon.Id != WeaponId.GrenadeLauncher)
                return;
            var s = ScOf(p);
            s.Feet = Mathf.MoveTowards(s.Feet, on ? 1f : 0f, Time.deltaTime / 0.12f);
            scFeet = KtSoft(s.Feet);
            if (!on)
            {
                scFootR = new Vector3(-7f, 6.6f, 0f); scFootL = new Vector3(6.8f, -4.6f, 0f);
            }
        }

        /// How hard its last shot kicks the body (SdHard).
        float ScHard(Player p)
        {
            if (PwLone || !scStates.TryGetValue(unchecked(p.Id + pwSalt), out var s))
                return 1f;
            return s.Num == 0 ? 0.9f : s.Num == Game.ScatBlasts ? 1.3f : 0.5f + 0.05f * s.Num;
        }

        /// How far the pump is back, `age` s after a blast: worked in the gap to the next.
        float ScPump(Player p, float age)
        {
            var s = ScOf(p);
            float gap = s.Num >= 1 && s.Num < Game.ScatBlasts - 1 ? Game.ScatGap[s.Num - 1] / s.Rate : 0.4f, u = (age - 0.32f * gap) / (0.52f * gap);
            return u > 0f && u < 1f ? Mathf.Sin(MathX.Pi * u) : 0f;
        }

        /// s after a blast its shell drops out: with the pump back.
        float ScEject(Player p)
        {
            var s = ScOf(p);
            return 0.58f * (s.Num >= 1 && s.Num < Game.ScatBlasts - 1 ? Game.ScatGap[s.Num - 1] / s.Rate : 0.4f);
        }

        /// Inside the figure's build (its own units): what the left hand at `at` holds: a shell, or the grenade.
        void ScHeld(Player p, Vector3 at)
        {
            var c = ScClipOf(p, out float t);
            if (c == null || c.At(TmCut, t, 0f) < 0.5f)
                return;
            msGloss = 0.8f;
            if (c == ScSlam)
            {
                MsLimb(at + new Vector3(0f, 0f, 1f), at + new Vector3(3.4f, 0f, 6.5f), 2f, 2f, ScRed, 9);
                MsLimb(at + new Vector3(-1f, 0f, -0.6f), at + new Vector3(0f, 0f, 1f), 2.2f, 2.2f, OaGold, 9);
                return;
            }
            Vector3 m = at + new Vector3(1.5f, 0f, 4f), d = new Vector3(0.35f, 0.25f, 0.9f).normalized;
            MsLimb(m - d * 5.6f, m + d * 5.6f, 3.6f, 3.6f, GrenadeBody, 9);
            MsLimb(m - d * 1.7f, m + d * 1.7f, 4f, 4f, ShockBlue, 9);
            for (int e = -1; e <= 1; e += 2)
                MsLimb(m + d * (5.6f * e), m + d * (8.6f * e), 0.9f, 0.7f, new Rgba(0.8f, 0.83f, 0.88f), 6);
        }

        // --- The light -----------------------------------------------------------------------------------------------------------

        void ScDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.Scattergun && scStates.TryGetValue(unchecked(p.Id + pwSalt), out var s))
                    foreach (var b in s.Shots)
                        ScBlast(b, juiceClock - b.T, glow);
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.ScatterSlam && fx.T < fx.Dur)
                {
                    oaCol = OaGold;
                    EfBegin(fx.Pos, 24f);
                    OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), fx.Radius, 1.25f, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                    EfEnd();
                }
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.ShockGrenade && scNades.TryGetValue(z.Id, out var n))
                {
                    if (n.Shot)
                        ScLightning(n, z.Radius, juiceClock - n.ShotAt, glow);
                    else if (n.Up)
                        ScGrenade(n, z.Duration - z.T, glow);
                }
        }

        /// A blast: light round the muzzle (no flash drawn), a front of air, sparks and smoke; Skeet's own pellets, up at the grenade.
        void ScBlast(ScShot b, float a, bool glow)
        {
            if (a < 0f)
                return;
            Vector3 at = b.At; V2 c = new V2(at.x, at.y); int seed = b.Seed;
            float dir = b.Dir, half = b.Num == 0 ? 0.09f : b.Num == Game.ScatBlasts ? 0.36f : 0.27f, k = Mathf.Sqrt(b.Kick), ce = Mathf.Cos(b.El), se = Mathf.Sin(b.El);
            EfBegin(c, Mathf.Max(6f, at.z));
            for (int i = 0; b.Num == 0 && i < 9; i++)
            {
                float s = 24f + 3400f * a, g = dir + half * (i / 4f - 1f), e = b.El + half * 0.7f * EfNoise(seed + i * 3);
                if (s - 80f > b.Far)
                    break;
                Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), head = at + d * Mathf.Min(s, b.Far), tail = at + d * Mathf.Max(0f, s - 80f);
                if (glow) { EfPuff(new V2(head.x, head.y), head.z, 7f, ScDart.WithAlpha(0.07f)); continue; }
                EfBar(tail, head, 0.3f, 3.4f, ScDart.WithAlpha(0f), ScDart.WithAlpha(1f)); EfBar(Vector3.Lerp(tail, head, 0.4f), head, 0.2f, 1.7f, Rgba.White.WithAlpha(0f), Rgba.White);
            }
            if (glow)
            {
                float u = a / 0.13f;
                if (u < 1f)
                    EfPuff(c, at.z, 60f * k * (1f - 0.3f * u), new Rgba(1f, 0.72f, 0.36f, 0.55f * (1f - u)));
                EfEnd();
                return;
            }
            float w = a / 0.2f;
            if (w < 1f && b.Num > 0)
                EfWave(c - V2.FromAngle(dir) * 18f, 22f + 74f * k * KnUp(w), 26f * k * (1f - w), new Rgba(1f, 0.88f, 0.66f, 0.55f * (1f - w)), 22, dir - half - 0.18f, 2f * half + 0.36f, 0.2f);
            for (int i = 0; i < 9 * k; i++)  // smoke
            {
                float v = Mathf.Clamp01((a - 0.02f) / (0.55f + 0.3f * Mathf.Abs(EfNoise(seed + i * 5)))), g = dir + (half * 0.8f + 0.1f) * EfNoise(seed + i * 3), far = (14f + 62f * k * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (far * ce), Mathf.Max(3f, at.z + far * se + 18f * v), 5f + 13f * k * v, new Rgba(0.62f, 0.62f, 0.66f, 0.3f * (1f - v)));
            }
            for (int i = 0; i < 12 * k && a < 0.32f; i++)  // sparks
            {
                float g = dir + (half + 0.15f) * EfNoise(seed + i * 17), sp = (300f + 260f * Mathf.Abs(EfNoise(seed + i * 19))) * k, u = a / 0.32f, l = sp * a * (1f - 0.6f * u), z = at.z + l * se + 26f * EfNoise(seed + i * 23) * u - 60f * u * u;
                if (z < 1f)
                    continue;
                V2 e = V2.FromAngle(g), q = c + e * (l * ce);
                EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - e.X * 11f * ce, q.Y - e.Y * 11f * ce, z - 11f * se), 2.2f * (1f - u), 0.3f, new Rgba(1f, 0.9f, 0.6f), ScSpark.WithAlpha(0f));
            }
            EfEnd();
        }

        /// The grenade `age` s after the press, on its way up: out of the hand, over the enemies.
        static Vector3 ScAlong(ScNade n, float age)
        {
            const float up = (ScTossUp - ScTossFrom) / ScTossRate, bow = 1.656f;
            float k = Mathf.Clamp01((age - up) / (Game.ScatFlight - up)), rise = Mathf.Sin(bow * k) / Mathf.Sin(bow);
            return new Vector3(Mathf.Lerp(n.From.x, n.Top.x, k), Mathf.Lerp(n.From.y, n.Top.y, k), Mathf.Lerp(n.From.z, n.Top.z, rise));
        }

        /// ...turning over, crackling.
        void ScGrenade(ScNade n, float age, bool glow)
        {
            Vector3 at = ScAlong(n, age); V2 c = new V2(at.x, at.y);
            EfBegin(c, at.z);
            if (glow)
            {
                EfPuff(c, at.z, 26f, ShockBlue.WithAlpha(0.5f));
                EfEnd();
                return;
            }
            float g = age * 13f + 1.2f; Vector3 d = new Vector3(Mathf.Cos(g), 0.25f, Mathf.Sin(g)).normalized;
            Rgba steel = new Rgba(0.8f, 0.83f, 0.88f);
            EfBar(at - d * 6.5f, at + d * 6.5f, 8f, 8f, new Rgba(0.2f, 0.24f, 0.3f), new Rgba(0.34f, 0.4f, 0.48f));
            EfBar(at - d * 2f, at + d * 2f, 9f, 9f, ShockBlue, ShockHot);
            for (int s = -1; s <= 1; s += 2)
                EfBar(at + d * (6.5f * s), at + d * (10f * s), 2f, 1.4f, steel, steel);
            EfBolt(at - d * 12f, at + d * 12f + new Vector3(0f, 0f, 0.1f), 0.8f, 6f, ShockBlue, ShockHot, (int)(juiceClock * 30f), 5);
            for (int i = 1; i < 7; i++)
            {
                Vector3 was = ScAlong(n, age - 0.012f * i);
                EfPuff(new V2(was.x, was.y), was.z, 4.4f - 0.55f * i, ShockBlue.WithAlpha(0.4f - 0.055f * i));
            }
            EfEnd();
        }

        /// ...shot: it bursts up there and its lightning comes down on everyone under it.
        void ScLightning(ScNade n, float r, float a, bool glow)
        {
            const float life = Game.ScatShockLinger;
            if (a < 0f || a > life)
                return;
            Vector3 at = n.Top; V2 c = new V2(at.x, at.y); float u = a / life, fade = 1f - u, pop = Mathf.Clamp01(1f - a / 0.16f), grow = KnUp(Mathf.Clamp01(a / 0.35f)); int fr = (int)(juiceClock * 24f);
            EfBegin(c, at.z);
            if (glow)
            {
                EfPuff(c, at.z, 60f + 50f * KnUp(u), ShockBlue.WithAlpha(0.55f * fade * fade + 0.35f * pop));
                EfPuff(c, 6f, r * 0.9f, ShockBlue.WithAlpha(0.3f * fade * fade));
                EfEnd();
                return;
            }
            EfPuff(c, at.z, 10f + 22f * pop, ShockHot.WithAlpha(0.9f * pop + 0.3f * fade));
            for (int i = 0; i < 9; i++)  // forks through the air round it
            {
                float g = i * MathX.Tau / 9f + EfNoise(fr + i), e = 0.7f * EfNoise(fr * 3 + i), l = (34f + 34f * Mathf.Abs(EfNoise(fr * 7 + i))) * Mathf.Clamp01(a / 0.05f);
                EfBolt(at, at + new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)) * l, 1.5f * fade, 9f, ShockBlue.WithAlpha(fade), ShockHot.WithAlpha(fade), fr * 11 + i, 5);
            }
            for (int i = 0; i < n.On.Count; i++)  // down into each
            {
                if (!game.Enemies.TryGetValue(n.On[i], out var foe))
                    continue;
                Vector3 to = new Vector3(foe.Disp.X, foe.Disp.Y, 26f + LiftOf(foe)); float hold = Mathf.Clamp01(1f - (a - 0.02f * Mathf.Min(i, 6)) / 0.42f);
                if (hold > 0f)
                {
                    EfBolt(at, to, 2.6f * hold, 15f, ShockBlue.WithAlpha(hold), ShockHot.WithAlpha(hold), fr * 5 + i * 31, 8);
                    EfBolt(at, to, 1.2f * hold, 22f, ShockBlue.WithAlpha(0.7f * hold), ShockHot.WithAlpha(0.8f * hold), fr * 9 + i * 37, 9);
                }
                if (EfNoise(fr * 3 + i) > -0.2f)  // still crackling
                    EfBolt(to + new Vector3(-13f, 6f * EfNoise(fr + i), 8f * EfNoise(fr * 2 + i)), to + new Vector3(13f, 6f * EfNoise(fr * 5 + i), 10f * EfNoise(fr * 4 + i)), 1.1f * fade, 7f, ShockBlue.WithAlpha(fade), ShockHot.WithAlpha(fade), fr + i * 7, 5);
            }
            EfWave(c, r * grow, 14f * fade + 2f, ShockBlue.WithAlpha(0.8f * fade));
            EfWave(c, r * 0.97f * grow, 6f * fade + 1f, ShockHot.WithAlpha(0.9f * fade));
            EfEnd();
        }
    }
}
