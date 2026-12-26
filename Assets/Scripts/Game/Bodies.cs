using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Bodies that react to a melee blow, in the 3D view, on this screen only (nothing sent, the game untouched):
    ///   swings   where each player's weapon is heading, from its own model's parts (SeeSwing, from WpFlush): the way a blow pushes (BlowWay)
    ///   you      lean into your run and squash as you stop (HeroLean, MoveFeel.cs's stretch), step and turn into each swing (SwingLunge, BmHero)
    ///   enemies  tip away from the blow, their feet planted, and spring back (Flinch, EnemyLean)
    ///   kills    are knocked off their feet the way you hit them, then break (ThrowKill, DrawThrown)
    ///   camera   leans a little along your own blow (BlowKick)
    /// Every figure is leaned by M3Lean (Views/Models/Solids.cs). Reduced effects leaves the bodies and the camera still.
    public partial class ArenaApp
    {
        // --- Swings -------------------------------------------------------------------------------------------------------

        sealed class SwingSeen
        {
            public readonly List<V2> Tips = new List<V2>(), Butts = new List<V2>();  // each part's far end and its origin, from the player
            public float At = -9f, Fast, Lunge;  // when last seen (juiceClock), its quickest end's speed (px a second), how far into a step (0-1)
            public V2 Way = new V2(1f, 0f);
            public float WayAt = -9f;            // when it last cut that way
            public int Foot = 1;                 // which foot steps (1 its right)
        }
        readonly Dictionary<int, SwingSeen> swings = new Dictionary<int, SwingSeen>();
        readonly List<V2> swingTips = new List<V2>();

        const float SwingCuts = 260f, SwingFull = 1100f;  // a weapon's end moving this fast (px a second) is a swing; this fast, a full one
        const float BlowFresh = 0.3f;                     // how long after it a hit still counts as that swing's

        /// A player's weapon as posed this frame (its parts still waiting: WpFlush).
        void SeeSwing(Player p)
        {
            if (!Juicy || pwSalt != 0)
                return;  // (a menu's preview)
            if (!swings.TryGetValue(p.Id, out var s))
                swings[p.Id] = s = new SwingSeen();
            float dt = juiceClock - s.At;
            if (dt <= 0f)
                return;  // (drawn again in the same moment)
            swingTips.Clear(); s.Butts.Clear();
            foreach (var w in wpItems)
                if (w.Arm == 0)
                {
                    float far = WpReachOf(w.G) * w.Px * w.Sx;
                    swingTips.Add(new V2(w.At.x + w.X.x * far, w.At.y + w.X.y * far));
                    s.Butts.Add(new V2(w.At.x, w.At.y));
                }
            float fast = 0f;
            if (dt < 0.1f && swingTips.Count == s.Tips.Count)
                for (int i = 0; i < swingTips.Count; i++)
                {
                    V2 d = swingTips[i] - s.Tips[i];
                    float v = d.Length / dt;
                    if (v <= fast || d.Length > 130f)  // (a jump: another pose, not a move)
                        continue;
                    fast = v;
                    if (v > SwingCuts)
                    {
                        s.Way = d / d.Length;
                        s.WayAt = juiceClock;
                    }
                }
            s.Tips.Clear(); s.Tips.AddRange(swingTips);
            s.At = juiceClock;
            s.Fast = fast;
            float want = Mathf.Clamp01((fast - SwingCuts) / (SwingFull - SwingCuts));
            if (want > 0.3f && s.Lunge < 0.1f)
                s.Foot = -s.Foot;  // (the other foot, each swing)
            s.Lunge += (want - s.Lunge) * (1f - Mathf.Exp(-dt * (want > s.Lunge ? 30f : 7f)));
        }

        /// How far a part of a weapon goes along what it points, in its own units.
        static float WpReachOf(WpGroup g)
        {
            if (g.Reach < 0f)
            {
                g.Reach = 0f;
                foreach (var v in g.M.Part(g.Name, 9).V)
                    g.Reach = Mathf.Max(g.Reach, v.x);
            }
            return g.Reach;
        }

        const float LungeFar = 1.6f;  // a deep lunge (picked from the artifact "Melee bodies: pick a look": Bolder)

        /// How far into a step this player's swing has it (0-LungeFar, less with a smaller weapon), and the foot it's on.
        float SwingLunge(Player p, out int foot)
        {
            foot = 1;
            if (FxCalm || !swings.TryGetValue(p.Id, out var s) || juiceClock - s.At > 0.25f)
                return 0f;
            foot = s.Foot;
            return s.Lunge * LungeFar * Heft(p) * lungeK;
        }

        /// How hard a player's melee weapon moves bodies, by its size (MeleeHit.cs): a big one's step, tip and throw are whole.
        static float Heft(Player p)
        {
            var size = p.Weapon == null ? MeleeSize.Medium : Game.MeleeSizeOf(p.Weapon.Id);
            return size == MeleeSize.Big ? 1f : size == MeleeSize.Small ? HeftSmall : HeftMedium;
        }
        const float HeftSmall = 0.4f, HeftMedium = 0.65f;

        /// Whose melee blow just landed on something `r` wide at `at` (null: nobody's).
        Player BlowBy(V2 at, float r)
        {
            Player by = null;
            float near = 1e9f;
            foreach (var p in game.Players.Values)
            {
                if (p.Downed || p.Weapon == null || !p.Weapon.Melee)
                    continue;
                if (In3D && swings.TryGetValue(p.Id, out var s) && juiceClock - s.At < 0.25f && juiceClock - s.WayAt > BlowFresh)
                    continue;  // (its weapon isn't swinging)
                float d = p.Disp.DistanceTo(at);
                if (d < near && d < p.Weapon.Reach * 1.4f + r + 40f)
                {
                    near = d;
                    by = p;
                }
            }
            return by;
        }

        /// The way that player's blow pushes something at `at`: away from them, turned along the swing.
        V2 BlowWay(Player by, V2 at)
        {
            V2 way = at - by.Disp;
            way = way.Length > 1f ? way.Normalized() : V2.FromAngle(by.Aim);
            if (swings.TryGetValue(by.Id, out var s) && juiceClock - s.WayAt < BlowFresh)
            {
                V2 turned = way * 0.75f + s.Way * 0.7f;
                if (turned.Length > 0.2f)
                    way = turned.Normalized();
            }
            return way;
        }

        // --- Your body ----------------------------------------------------------------------------------------------------

        /// After MsBegin, for a player's body and again for its weapon: leaning into its run or dash, squashed as it stops (MoveFeel.cs).
        void HeroLean(Player p)
        {
            if (FxCalm || p == null || p.Downed || pwSalt != 0 || !feel.TryGetValue(p.Id, out var s) || Mathf.Abs(s.S) < 0.01f)
                return;
            float along = (s.S > 0f ? 0.35f : 0.7f) * s.S, tall = 1f + (s.S > 0f ? -0.15f : 0.8f) * s.S;
            V2 d = s.Dir;
            M3Lean(new Vector3(1f + d.X * d.X * along, d.X * d.Y * along, 0f), new Vector3(d.X * d.Y * along, 1f + d.Y * d.Y * along, 0f),
                new Vector3(d.X * s.S * 0.7f, d.Y * s.S * 0.7f, tall));
        }

        // --- Enemies: the flinch ------------------------------------------------------------------------------------------

        const float FlinchKick = 30.4f, FlinchSpring = 420f, FlinchDamp = 17f, FlinchMost = 0.7f;  // (a big weapon's nearly bowls them over: Bolder, the same pick)

        /// SeeEnemy: a melee blow landed on it (`struck`), and the spring that stands it up again.
        void Flinch(Enemy e, EnemySeen s, bool struck, float lost, float dt)
        {
            if (struck)
            {
                var by = BlowBy(e.Disp, e.Radius);
                if (by != null)
                {
                    V2 way = BlowWay(by, e.Disp);
                    float size = e.Def.IsBoss ? 0.2f : e.Def.Mini || e.Def.Heavy ? 0.45f : 1f;
                    s.TipV += way * (FlinchKick * flinchK * Heft(by) * size * (1f - 0.55f * e.FlashHeat));
                    if (by == game.Me)
                    {
                        blowWay += way;
                        blowHard = Mathf.Max(blowHard, lost / Mathf.Max(0.01f, by.Stats.DmgMult));
                    }
                }
            }
            if (s.Tip.LengthSq < 1e-6f && s.TipV.LengthSq < 1e-4f)
            {
                s.Tip = s.TipV = V2.Zero;
                return;
            }
            while (dt > 0f)
            {
                float h = Mathf.Min(dt, 1f / 60f);
                s.TipV += (s.Tip * -FlinchSpring - s.TipV * FlinchDamp) * h;
                s.Tip = (s.Tip + s.TipV * h).LimitLength(FlinchMost);
                dt -= h;
            }
        }

        /// After MsBegin, for an enemy's figure: tipped by the last blow, or thrown by the one that killed it.
        void EnemyLean(Enemy e)
        {
            if (thrownOn)
            {
                float c = Mathf.Cos(thrownTurn), k = Mathf.Sin(thrownTurn);
                V2 w = thrownWay;
                Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f);
                M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, new Vector3(w.X * k, w.Y * k, c));
                return;
            }
            if (FxCalm || pwSalt != 0 || !Juicy || !seenEnemies.TryGetValue(e.Id, out var s) || s.Tip.LengthSq < 1e-5f)
                return;
            M3Lean(Vector3.right, Vector3.up, new Vector3(s.Tip.X, s.Tip.Y, 1f - 0.3f * s.Tip.Length));
        }

        // --- Your own blow: the camera ------------------------------------------------------------------------------------

        V2 blowWay;
        float blowHard, blowAt = -9f;
        const float BlowGap = 0.1f, BlowLight = 1.6f, BlowHeavy = 6f;  // px the view leans along a light blow and a heavy one

        /// Once a frame, after the enemies: the view leans along what you just hit (as KillNudgePx does for a kill).
        void BlowKick()
        {
            if (blowHard > 0f && juiceClock - blowAt >= BlowGap && blowWay.Length > 0.01f)
            {
                blowAt = juiceClock;
                TankGunPan(blowWay.Normalized(), Mathf.Lerp(BlowLight, BlowHeavy, Mathf.Clamp01((blowHard - 8f) / 32f)), 0f);
            }
            blowWay = V2.Zero;
            blowHard = 0f;
        }

        // --- Kills: knocked flying ----------------------------------------------------------------------------------------

#pragma warning disable 0649, 0414  // Tools/Preview sets them to compare
        static int killLook = 2;  // 0 breaks where it stood, 1 its pieces fly along the blow, 2 the body flies, then breaks
        static float lungeK = 1f, flinchK = 1f;
#pragma warning restore 0649, 0414

        struct Thrown { public Enemy E; public V2 From, Way; public float At, Far, Rot, R; public int Sides; public Rgba Col; }
        readonly List<Thrown> thrown = new List<Thrown>();
        const float ThrownTime = 0.24f, ThrownNear = 60f, ThrownFar = 125f, ThrownHigh = 26f;
        const int ThrownMost = 14;

        bool thrownOn;  // the figure being drawn is one of them (EnemyLean, PvSculptModel)
        float thrownTurn, thrownWhite;
        V2 thrownWay;

        /// EnemiesGone: a kill of a melee blow, not a boss's. False: it breaks as any other does (Shatter).
        bool ThrowKill(EnemySeen s)
        {
            if (killLook == 0 || fxReduced || s.Boss || !In3D)
                return false;
            var by = BlowBy(s.Pos, s.R);
            if (by == null)
                return false;
            V2 way = BlowWay(by, s.Pos);
            float hard = Mathf.Clamp01((Heft(by) - HeftSmall) / (1f - HeftSmall));  // (a big weapon throws it farthest)
            Ring(s.Pos, s.R * 3.2f, 0.22f, Rgba.White, PFlash);
            SparksAlong(s.Pos, way, s.Col, 12, 420f);
            if (s.Big)
            {
                Shake(0.12f);
                Hold(0.05f);
            }
            var b = new Thrown { E = s.E, From = s.Pos, Way = way, At = juiceClock, Far = Mathf.Lerp(ThrownNear, ThrownFar, hard) * (s.Big ? 0.6f : 1f), Rot = s.Rot, R = s.R, Sides = s.Sides, Col = s.Col };
            if (killLook == 1 || s.E == null || thrown.Count >= ThrownMost || !msOn || MsLookOf(s.E.Type) == null || s.E.Type == EnemyType.Shard)
            {
                BreakAlong(b, s.Pos);
                return true;
            }
            while (b.Far > 10f && game.WallCuts(s.Pos, s.Pos + way * (b.Far + s.R), 0f))
                b.Far -= 15f;  // (short of the wall behind it)
            thrown.Add(b);
            return true;
        }

        /// It breaks: its pieces keep going the way it was hit.
        void BreakAlong(Thrown b, V2 at)
        {
            int sides = Mathf.Clamp(b.Sides, 3, 10);
            for (int k = 0; k < sides; k++)
            {
                float a0 = b.Rot + MathX.Tau * k / sides, a1 = b.Rot + MathX.Tau * (k + 1) / sides, mid = (a0 + a1) / 2f;
                AddPart(new Part { Kind = PShard, Pos = at, Vel = V2.FromAngle(mid) * Rnd(70f, 170f) + b.Way * Rnd(150f, 420f), A0 = a0 - mid, A1 = a1 - mid, Size = b.R, Rot = mid, Spin = Rnd(-10f, 10f),
                    Life = 0.7f, Max = 0.7f, Col = b.Col });
            }
            AddPart(new Part { Kind = PKillPop, Pos = at, Size = b.R, Rot = b.Rot, A0 = sides, Life = KillPopLife, Max = KillPopLife });
            SparksAlong(at, b.Way, b.Col, 10, 300f);
            Scorch(at, b.R * 3.4f);
            if (b.R >= 25f)
                ripples.Add(new Ripple { Pos = at, Power = 0.6f });
        }

        void SparksAlong(V2 at, V2 way, Rgba col, int n, float speed)
        {
            V2 side = way.Orthogonal();
            for (int i = 0; i < n; i++)
            {
                float life = Rnd(0.2f, 0.45f);
                AddPart(new Part { Kind = PSpark, Pos = at, Vel = way * Rnd(speed * 0.4f, speed) + side * Rnd(-0.35f, 0.35f) * speed, Life = life, Max = life, Size = 2.4f, Col = i % 3 == 0 ? Rgba.White : col });
            }
        }

        /// Once a frame: the ones that have landed break.
        void ThrownLand()
        {
            for (int i = thrown.Count - 1; i >= 0; i--)
                if (juiceClock - thrown[i].At >= ThrownTime)
                {
                    BreakAlong(thrown[i], thrown[i].From + thrown[i].Way * thrown[i].Far);
                    thrown.RemoveAt(i);
                }
        }

        /// DrawWorld, after the enemies: the ones in the air, turning over the way they were hit.
        void DrawThrown(float t)
        {
            if (!Juicy || !Pv3D)
                return;
            foreach (var b in thrown)
            {
                float u = Mathf.Clamp01((juiceClock - b.At) / ThrownTime), go = 1f - (1f - u) * (1f - u), mid = b.R * 1.3f;
                thrownOn = true;
                thrownWay = b.Way;
                thrownTurn = 1.45f * go;
                thrownWhite = 0.55f * (1f - u) * (1f - u);
                // its middle flies in an arc and it turns about that, so the feet kick up
                float high = mid + ThrownHigh * 4f * u * (1f - u) - mid * 0.6f * u;
                V2 at = b.From + b.Way * (b.Far * go - mid * Mathf.Sin(thrownTurn));
                V2 was = b.E.Disp;
                b.E.Disp = at;
                thrownRise = high - mid * Mathf.Cos(thrownTurn);
                PvStandEnemy(b.E);
                PvSculptModel(b.E, at, b.R, b.Col, t);
                PvEnemyDone();
                b.E.Disp = was;
                thrownOn = false;
            }
        }
        float thrownRise;

        void ClearBodies()
        {
            swings.Clear(); thrown.Clear();
            blowWay = V2.Zero;
            blowHard = 0f;
        }
    }
}
