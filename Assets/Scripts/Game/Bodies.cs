using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Bodies that react to a blow, in the 3D view, on this screen only (nothing sent, the game untouched):
    ///   swings   where each player's weapon is heading, from its own model's parts (SeeSwing, from WpFlush): the way a blow pushes (BlowWay)
    ///   you      lean into your run and squash as you stop (HeroLean, MoveFeel.cs's stretch), step and turn into each swing (SwingLunge, BmHero)
    ///   enemies  tip away from a swing, a shot or a blast, their feet planted, and spring back (Flinch, EnemyLean; what hit them: BodyBlows.cs)
    ///   kills    are knocked off their feet the way they were hit, then break (ThrowKill, DrawThrown); one with a wall in its way smacks into it
    ///            and slides down it first
    ///   camera   leans a little along your own blow (BlowKick)
    /// Every figure is leaned by M3Lean (Views/Models/Solids.cs). Reduced effects leaves the bodies and the camera still.
    public partial class ArenaApp
    {
        // --- Swings -------------------------------------------------------------------------------------------------------

        sealed class SwingSeen
        {
            public readonly List<V2> Tips = new List<V2>(), Butts = new List<V2>();  // each part's far end and its origin, from the player
            public float At = -9f, Lunge;  // when last seen (juiceClock), how far into a step (0-1)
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
            if (!Juicy || PwLone)
                return;  // (a lone figure in a menu)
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

        /// After MsBegin, for a player's body and again for its weapon: leaning into its run or dash, squashed as it stops (MoveFeel.cs), and its Dodge's move.
        void HeroLean(Player p)
        {
            if (FallLean())
                return;  // (down a pit: Views/ThreeD/ThreeDFalls.cs)
            if (KtBodyLean(p))
                return;  // (the Katana's and the Arc Knuckles' moves: Views/Models/KatanaMoves.cs)
            if (SgBodyLean(p))
                return;  // (Mag Dump, on a boss and flipping off it: Views/Models/SmgMoves.cs)
            if (DodgeLean(p))
                return;  // (its class's move: DodgeLook.cs)
            if (CmBodyLean(p))
                return;  // (an Elementalist's casting: Views/Models/SpellMoves.cs)
            if (FxCalm || p == null || p.Downed || PwLone || !feel.TryGetValue(p.Id, out var s) || Mathf.Abs(s.S) < 0.01f)
                return;
            float along = (s.S > 0f ? 0.35f : 0.7f) * s.S, tall = 1f + (s.S > 0f ? -0.15f : 0.8f) * s.S;
            V2 d = s.Dir;
            M3Lean(new Vector3(1f + d.X * d.X * along, d.X * d.Y * along, 0f), new Vector3(d.X * d.Y * along, 1f + d.Y * d.Y * along, 0f),
                new Vector3(d.X * s.S * 0.7f, d.Y * s.S * 0.7f, tall));
        }

        // --- Enemies: the flinch ------------------------------------------------------------------------------------------

        const float FlinchKick = 30.4f, FlinchSpring = 420f, FlinchDamp = 17f, FlinchMost = 0.7f;  // (a big weapon's nearly bowls them over: Bolder, the same pick)

        /// SeeEnemy: a hit landed on it (`struck`), and the spring that stands it up again.
        void Flinch(Enemy e, EnemySeen s, bool struck, float lost, float dt)
        {
            if (In3D && juiceClock - s.WallAt > 0.5f && KnockedIntoWall(e, out V2 into))
            {
                s.WallAt = juiceClock;
                s.TipV += into * (FlinchKick * flinchK * -0.7f);  // (thrown back off it)
            }
            else if (struck && BlowOn(e.Disp, e.Radius, lost, out var b))
            {
                float size = e.Def.IsBoss ? 0.2f : e.Def.Mini || e.Def.Heavy ? 0.45f : 1f;
                s.TipV += b.Way * (FlinchKick * flinchK * b.Hard * size * (1f - 0.55f * e.FlashHeat));
                if (b.By == null)
                {
                    s.BlowHard = b.Hard;
                    s.BlowAt = juiceClock;
                    if (b.Shot != null && b.Shot == game.Me)
                        ClipPellets();  // ClipFeel.cs
                }
                else if (b.By == game.Me)
                {
                    blowWay += b.Way;
                    blowHard = Mathf.Max(blowHard, lost / Mathf.Max(0.01f, b.By.Stats.DmgMult));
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
                s.TipV += (s.Tip * -FlinchSpring - s.TipV * FlinchDamp) * (h * (OaPins(e) ? 1.6f : s.Up ? AirLimp : 1f));  // (limp in the air: LaunchLook.cs; held fast between Out of Ammo's rifles)
                s.Tip = (s.Tip + s.TipV * h).LimitLength(FlinchMost);
                dt -= h;
            }
        }

        /// After MsBegin, for an enemy's figure: tipped by the last blow, strung up by Exsanguinate, or thrown by the one that killed it.
        void EnemyLean(Enemy e)
        {
            if (thrownOn)
            {
                float c = Mathf.Cos(thrownTurn), k = Mathf.Sin(thrownTurn);
                V2 w = thrownWay;
                float flat = 1f - thrownFlat, wide = 1f + 0.4f * thrownFlat;  // (squashed on the wall it hit)
                Vector3 along = new Vector3(w.X * c * flat, w.Y * c * flat, -k * wide), across = new Vector3(-w.Y * wide, w.X * wide, 0f);
                M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, new Vector3(w.X * k * flat, w.Y * k * flat, c * wide));
                return;
            }
            if (RhOver(e))
                return;  // (on its back under a Rescue Hound: Views/Models/RescueHoundsLook.cs)
            if (ExsLean(e))
                return;  // (strung up: ExsanguinateLook.cs)
            if (FxCalm || PwLone || !Juicy || !seenEnemies.TryGetValue(e.Id, out var s) || s.Tip.LengthSq < 1e-5f && s.Rock.LengthSq < 1e-5f)
                return;
            if (s.Rock.LengthSq >= 1e-5f)
            {
                RockLean(e, s);  // (RockBackLook.cs)
                return;
            }
            M3Lean(Vector3.right, Vector3.up, new Vector3(s.Tip.X, s.Tip.Y, 1f - 0.3f * s.Tip.Length));
        }

        // --- Your own blow: the camera ------------------------------------------------------------------------------------

        V2 blowWay;
        float blowHard, blowAt = -9f;
        const float BlowGap = 0.1f, BlowLight = 1.6f, BlowHeavy = 6f;  // px the view leans along a light blow and a heavy one

        /// Once a frame, after the enemies: the view leans along what you just hit (as KillNudgePx does for a kill).
        void BlowKick()
        {
            if (!ClippedNow && blowHard > 0f && juiceClock - blowAt >= BlowGap && blowWay.Length > 0.01f)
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

        struct Thrown
        {
            public Enemy E;
            public V2 From, Way;
            public float At, Far, High, Rot, R;
            public float Wall, Hit;  // the wall in its way, this far off (0: none), and how long until it's there
            public bool Smacked;     // it has hit it
            public int Sides;
            public Rgba Col;
        }
        readonly List<Thrown> thrown = new List<Thrown>();
        const float ThrownTime = 0.24f, ThrownNear = 60f, ThrownFar = 125f, ThrownHigh = 26f;
        const float ShotNear = 12f, ShotFar = 115f;      // a kill by a small round, and by the hardest
        const float WallStick = 0.07f, WallSlide = 0.3f;  // s flat on the wall, and sliding down it
        const int ThrownMost = 14;

        bool thrownOn;  // the figure being drawn is one of them (EnemyLean, PvSculptModel)
        float thrownTurn, thrownWhite, thrownFlat;
        V2 thrownWay;

        /// EnemiesGone: a kill by a swing, a shot or a blast, not a boss's. False: it breaks as any other does (Shatter).
        bool ThrowKill(EnemySeen s)
        {
            if (killLook == 0 || fxReduced || s.Boss || !In3D)
                return false;
            if (!BlowOn(s.Pos, s.R, 0f, out var w))
                return false;
            float far;
            if (w.By != null)
                far = Mathf.Lerp(ThrownNear, ThrownFar, Mathf.Clamp01((w.Hard - HeftSmall) / (1f - HeftSmall)));  // (a big weapon throws it farthest)
            else if (w.Blast)
                far = Mathf.Lerp(ThrownNear, ThrownFar * 1.2f, w.Hard * 2f - 1f);
            else
            {
                if (juiceClock - s.BlowAt < 0.5f)
                    w.Hard = Mathf.Max(w.Hard, s.BlowHard);
                far = Mathf.Lerp(ShotNear, ShotFar, w.Hard);
                w.High = 6f + 18f * w.Hard;
            }
            if (s.Big)
                far *= 0.6f;
            if (w.Hard > 0.35f)
                Ring(s.Pos, s.R * 3.2f, 0.22f, Rgba.White, PFlash);
            SparksAlong(s.Pos, w.Way, s.Col, 5 + (int)(7f * w.Hard), 420f);
            if (s.Big)
            {
                Shake(0.12f);
                Hold(0.05f);
            }
            var b = new Thrown { E = s.E, From = s.Pos, Way = w.Way, At = juiceClock, Far = far, High = w.High, Rot = s.Rot, R = s.R, Sides = s.Sides, Col = s.Col };
            if (killLook == 1 || s.E == null || thrown.Count >= ThrownMost || !msOn || MsLookOf(s.E.Type) == null || s.E.Type == EnemyType.Shard)
            {
                BreakAlong(b, s.Pos);
                return true;
            }
            float wall = WallAhead(s.Pos, w.Way, far + s.R * WallThick);
            if (wall > 0f)
            {
                b.Wall = wall;
                b.Far = Mathf.Max(0f, wall - s.R * WallThick);
                b.Hit = ThrownTime * (1f - Mathf.Sqrt(1f - Mathf.Min(0.96f, b.Far / far)));  // (as fast as it would have flown on)
            }
            else
                b.Hit = ThrownTime;
            thrown.Add(b);
            return true;
        }
        const float WallThick = 0.5f;  // how far a body's middle is from the wall its back is on, against its radius

        /// How far off a wall is that way (0: none within `far`).
        float WallAhead(V2 at, V2 way, float far)
        {
            if (!ThrownStops(at, at + way * far))
                return 0f;
            float lo = 0f, hi = far;
            for (int i = 0; i < 7; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (ThrownStops(at, at + way * mid))
                    hi = mid;
                else
                    lo = mid;
            }
            return hi;
        }

        bool ThrownStops(V2 from, V2 to)
        {
            if (game.WallCuts(from, to, 0f))
                return true;
            V2 lo = game.ArenaMin, hi = game.ArenaMax;  // (the wall round an arena with no rooms: PvGatherWalls)
            return game.Walled && !game.RoomsOn && !game.BossArenaOn && (to.X < lo.X || to.Y < lo.Y || to.X > hi.X || to.Y > hi.Y);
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

        /// Once a frame: the ones that have landed break, the ones at a wall smack into it.
        void ThrownLand()
        {
            for (int i = thrown.Count - 1; i >= 0; i--)
            {
                var b = thrown[i];
                float a = juiceClock - b.At - b.Hit;
                if (a < 0f)
                    continue;
                if (b.Wall > 0f && !b.Smacked)
                {
                    b.Smacked = true;
                    thrown[i] = b;
                    WallSmack(b);
                }
                if (a < (b.Wall > 0f ? WallStick + WallSlide : 0f))
                    continue;
                if (b.Wall > 0f)
                    b.Way = b.Way * -0.35f;  // (its pieces come off the wall)
                BreakAlong(b, b.From + thrown[i].Way * b.Far);
                thrown.RemoveAt(i);
            }
        }

        /// It hits the wall: a flash and sparks off it, dust along it, a thump.
        void WallSmack(Thrown b)
        {
            V2 at = b.From + b.Way * (b.Wall - 2f), side = b.Way.Orthogonal();
            float hard = Mathf.Clamp01(b.High / 40f), z = ThrownMid(b, 1f);
            partZ = z;
            Ring(at, b.R * (1.5f + hard), 0.16f, Rgba.White, PFlash);
            SparksAlong(at, -b.Way, b.Col, 7, 260f);
            for (int i = 0; i < 8; i++)
            {
                float u = Rnd(-1f, 1f), life = Rnd(0.35f, 0.7f);
                partZ = z * Rnd(0.5f, 1.4f);
                AddPart(new Part { Kind = PDust, Pos = at + side * (u * b.R * 0.8f), Vel = side * (u * 90f) - b.Way * Rnd(15f, 60f), Life = life, Max = life, Size = Rnd(5f, 9f), Col = new Rgba(0.62f, 0.62f, 0.66f, 0.4f) });
            }
            partZ = 0f;
            if (game.Me != null && game.Me.Disp.DistanceTo(at) < 500f)
                Shake(0.05f + 0.07f * hard);
        }

        /// How high the middle of a body in the air is, `u` of the way through its flight.
        static float ThrownMid(Thrown b, float u)
        {
            float k = u * b.Hit / ThrownTime, mid = b.R * 1.3f;
            return mid + b.High * 4f * k * (1f - k) - mid * 0.6f * k + (b.Wall > 0f ? b.R * 0.7f * u : 0f);  // (off its feet by the time it's at a wall)
        }

        /// DrawWorld, after the enemies: the ones in the air, turning over the way they were hit, and the ones sliding down a wall.
        void DrawThrown(float t)
        {
            if (!Juicy || !Pv3D)
                return;
            foreach (var b in thrown)
            {
                float a = juiceClock - b.At, u = b.Hit > 0f ? Mathf.Clamp01(a / b.Hit) : 1f, k = u * b.Hit / ThrownTime, full = 1f - (1f - b.Hit / ThrownTime) * (1f - b.Hit / ThrownTime);
                float go = full > 0f ? (1f - (1f - k) * (1f - k)) / full : 1f, mid = b.R * 1.3f;
                thrownOn = true;
                thrownWay = b.Way;
                thrownTurn = 1.45f * go * full;
                thrownWhite = 0.55f * (1f - k) * (1f - k);
                thrownFlat = 0f;
                // its middle flies in an arc and it turns about that, so the feet kick up
                float high = ThrownMid(b, u), off = 0f;
                if (b.Wall > 0f)
                {
                    thrownTurn *= 1f - 0.8f * u;  // (its back to the wall)
                    float s = a - b.Hit;
                    if (s > 0f)
                    {
                        float down = Mathf.Clamp01((s - WallStick) / WallSlide);
                        thrownFlat = 0.5f * Mathf.Exp(-s * 16f);
                        thrownWhite = 0.7f * Mathf.Exp(-s * 14f);
                        thrownTurn = Mathf.Lerp(thrownTurn, 1.05f, down * down);  // its feet go out from under it
                        high = Mathf.Lerp(high, mid * 0.55f, down * down);
                        off = mid * 0.75f * Mathf.Sin(thrownTurn) * down;
                    }
                }
                V2 at = b.From + b.Way * (b.Far * go - off - mid * Mathf.Sin(thrownTurn));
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
            swings.Clear(); thrown.Clear(); fallen.Clear(); blasts.Clear(); shotEnds.Clear();
            blowWay = V2.Zero;
            blowHard = 0f;
        }
    }
}
