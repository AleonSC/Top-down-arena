using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Falling down a pit in the 3D view (FxKind.PitFall, Core/Pits.cs): the body itself drops off the lip, turning over, and sinks into the dark of the shaft
    /// (ThreeDPits.cs), seen only through the opening (Projection/Holes.cs).
    ///   an enemy   keeps falling after it's gone from the game (`FallKill`, as Bodies.cs's thrown ones do): no shatter or blast on the lip
    ///   a player   falls weapon and all, then drops back in from above where they come out (`DrawFallingPlayer`, in their place in DrawWorld); down a
    ///              trapdoor too (Core/Trapdoors.cs, `DrawTrapdoorFaller`), from its ceiling into the room below
    /// The dust off the lip, the puff far below and the landing's ring are the effect's own (DrawPitFall, PitLook.cs), as is all of it from above (Top-down).
    /// Preview: `VIEW=3d GPU=1 PITCELL=1 PITFALL=<s> [PITFALLOF=<enemy>]` with the rest of ThreeDPits.cs's.
    public partial class ArenaApp
    {
        const float FallPull = 1500f;    // px a second a second
        const float FallTime = 0.62f;    // s: by then it's in the dark
        const float FallTurn = 5.6f;     // how fast it turns over (radians a second)
        const float FallEnds = 0.56f;    // s: a player's fall is over, the drop back in begins
        const float FallFrom = 210f;     // how high that starts

        struct Fallen
        {
            public Effect Fx;
            public Enemy E;
            public V2 From, Way;
            public int Pit;
            public float At, R, Turn;
            public Rgba Col;
        }
        readonly List<Fallen> fallen = new List<Fallen>();

        bool fallOn;           // a player's figure being drawn is falling (HeroLean)
        float fallTurn, fallMid;
        V2 fallWay;
        float fallDark;        // how much of the shaft's dark is on the figure being drawn, 0..1

        static bool IsEnemyFall(Effect fx) => fx.Kind == FxKind.PitFall && fx.Color.A > 0.4f && fx.Color.A < 0.6f;

        /// EnemiesGone: it fell down a pit. True: its body does the rest (DrawFallen).
        bool FallKill(EnemySeen s)
        {
            if (!Pv3D || !msOn || s.E == null || s.Boss || MsLookOf(s.E.Type) == null || s.E.Type == EnemyType.Shard)
                return false;
            Effect fell = null;
            float near = 70f;
            foreach (var fx in FxOf(FxKind.PitFall))
            {
                if (!IsEnemyFall(fx) || fx.T > 0.35f || Mathf.Abs(fx.Radius - s.R) > 3f || fallen.Exists(b => b.Fx == fx))
                    continue;
                float d = Mathf.Min(s.Pos.DistanceTo(fx.Pos), s.Pos.DistanceTo(fx.Pos2));
                if (d < near)
                {
                    near = d;
                    fell = fx;
                }
            }
            int pit = fell == null ? -1 : game.PitAt(fell.Pos, 4f);
            if (pit < 0)
                return false;
            V2 way = fell.Pos - fell.Pos2;
            way = way.Length > 1f ? way.Normalized() : V2.FromAngle(s.Rot);
            fallen.Add(new Fallen { Fx = fell, E = s.E, From = fell.Pos, Way = way, Pit = pit, At = juiceClock - fell.T, R = s.R, Turn = FallTurn * Mathf.Lerp(1.15f, 0.75f, Mathf.Clamp01((s.R - 12f) / 24f)), Col = s.Col });
            return true;
        }

        /// The blast an enemy's death plays is on the lip it fell off, not where it is: left out (Juice.cs, LightingLook.cs).
        bool IsFallBoom(Effect fx)
        {
            if (!Pv3D || !fxOn || fx.Kind != FxKind.Boom)
                return false;
            foreach (var f in FxOf(FxKind.PitFall))
                if (IsEnemyFall(f) && Mathf.Abs(f.T - fx.T) < 0.1f && f.Pos2.CloserThan(fx.Pos, 4f))
                    return true;
            return false;
        }

        bool FallShown(Effect fx) => Pv3D && fallen.Exists(b => b.Fx == fx);

        /// Where a body r wide that went over the lip at `from` is, `s` in: clear of the shaft's walls, a little further the way it went.
        V2 FallAt(int pit, V2 from, V2 way, float r, float s)
        {
            var b = game.ActivePits[pit];
            V2 to = from + way * 16f;
            float hx = Mathf.Max(0f, b.HW - r * 0.9f), hy = Mathf.Max(0f, b.HH - r * 0.9f), k = Mathf.Clamp01(s / 0.22f);
            to = new V2(Mathf.Clamp(to.X, b.Pos.X - hx, b.Pos.X + hx), Mathf.Clamp(to.Y, b.Pos.Y - hy, b.Pos.Y + hy));
            return from + (to - from) * (k * (2f - k));
        }

        static float FallDrop(float s) => 0.5f * FallPull * s * s;

        /// What's `down` a shaft sinks into its dark: the figure being built, once it's begun.
        void FallSink(float down)
        {
            fallDark = 1f - PitLit(Mathf.Max(0f, down));
            mTintCol = PitSunk(down);
            mTintA = Mathf.Max(mTintA, fallDark);
        }

        /// What it turns to on the way: the hologram's own light, then the dark.
        static Rgba PitSunk(float down)
        {
            float k = 0.42f * TdHoloLit(down);
            return new Rgba(PitDeep.r + ArGlass.r * k, PitDeep.g + ArGlass.g * k, PitDeep.b + ArGlass.b * k);
        }

        /// DrawWorld, after the enemies: the ones on their way down.
        void DrawFallen(float t)
        {
            for (int i = fallen.Count - 1; i >= 0; i--)
                if (juiceClock - fallen[i].At > FallTime || juiceClock < fallen[i].At - 0.1f || fallen[i].Pit >= game.ActivePits.Length)
                    fallen.RemoveAt(i);
            if (!Pv3D || fallen.Count == 0)
                return;
            SyncPitGroups(game.ActivePits);
            foreach (var b in fallen)
            {
                float s = Mathf.Max(0f, juiceClock - b.At), down = FallDrop(s), mid = b.R * 1.3f;
                thrownOn = true;
                thrownWay = b.Way;
                thrownTurn = b.Turn * s;
                thrownWhite = 0.4f * Mathf.Exp(-s * 12f);
                thrownFlat = 0f;
                thrownRise = mid - down - mid * Mathf.Cos(thrownTurn);  // (it turns about its middle)
                fallDown = down;
                V2 at = FallAt(b.Pit, b.From, b.Way, b.R, s) - b.Way * (mid * Mathf.Sin(thrownTurn)), was = b.E.Disp;
                b.E.Disp = at;
                PvFallBegin(pitGroups[pitGroupOf[b.Pit]]);
                PvStandEnemy(b.E);
                PvSculptModel(b.E, at, b.R, b.Col, t);
                PvEnemyDone();
                PvFallEnd();
                b.E.Disp = was;
                thrownOn = false;
                fallDown = 0f;
            }
        }
        float fallDown;  // how far down the shaft the enemy being drawn is (PvSculptModel)

        /// A player's fall that's still on, and whose it is: yours, or a teammate's at their spot (as PitHides).
        Effect FallOf(Player p)
        {
            if (p.Id == game.MyId && game.PitFallT <= 0f)
                return null;
            Effect best = null;
            foreach (var fx in FxOf(FxKind.PitFall))
                if (fx.Color.A > 0.95f && fx.T < Game.PitDrop && (p.Disp.CloserThan(fx.Pos, 30f) || p.Disp.CloserThan(fx.Pos2, 30f)) && SameRgb(fx.Color, p.Def.Color) && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        bool FallBodies => Pv3D && msOn && !PacSkin;

        /// In a player's place in DrawWorld: on their way down a pit, or dropping back in. False: they aren't.
        bool DrawFallingPlayer(Player p, float t)
        {
            if (!FallBodies || p.Downed || !ReferenceEquals(game, session.Game))
                return false;
            var fx = FallOf(p);
            if (fx == null)
                return DrawTrapdoorFaller(p, t);
            float s = fx.T, r = p.Def.BodyR;
            V2 way = fx.Pos - fx.Pos2;
            way = way.Length > 1f ? way.Normalized() : V2.FromAngle(p.Aim);
            int pit = game.PitAt(fx.Pos, 6f);
            if (s < FallEnds && pit < 0)
                return false;
            SyncPitGroups(game.ActivePits);
            if (s < FallEnds)
                DrawFaller(p, t, pitGroups[pitGroupOf[pit]], FallAt(pit, fx.Pos, way, r, s), way, FallDrop(s), FallTurn * s);
            else
                DrawFaller(p, t, null, fx.Pos2, way, FallFromAt((s - FallEnds) / (Game.PitDrop - FallEnds)), 0f);
            return true;
        }

        /// How far "down" one dropped in from above is, `u` of the way through it: feet first, landing at 1.
        static float FallFromAt(float u) => -FallFrom * (1f - Mathf.Clamp01(u) * Mathf.Clamp01(u));

        /// Player p at `at`, `down` the shaft of `hole` and `turn` over, the way they went in; no hole: dropping in from above, `down` under 0.
        void DrawFaller(Player p, float t, PitGroup hole, V2 at, V2 way, float down, float turn)
        {
            float r = p.Def.BodyR;
            V2 was = p.Disp;
            fallOn = true;
            fallWay = way;
            fallMid = r * 1.35f;
            fallTurn = turn;
            p.Disp = at;
            if (hole != null)
                PvFallBegin(hole);
            fallDown = Mathf.Max(0f, down);
            PvAloft(FloatLift(p, t) - down);  // (Footsteps.cs)
            PvStandPlayer(p);
            DrawPlayerModel(p, r, t, p.Def.Color);
            DrawHeld(p, t);
            WpFlush();
            PvFloor();
            PvAloft(0f);
            if (pvFallIn != null)
                PvFallEnd();
            fallOn = false;
            fallDown = 0f;
            mTintA = 0f;
            p.Disp = was;
        }

        // --- Down a trapdoor -------------------------------------------------------------------------------------------------------------------

        /// Where a player stood before a trapdoor took them to its middle, which one, and for how long it has.
        struct TrapdoorStep
        {
            public V2 From, Hole;
            public float Since;  // -1: not on one
        }
        readonly Dictionary<int, TrapdoorStep> trapdoorSteps = new Dictionary<int, TrapdoorStep>();
        const float TrapdoorIn = 0.18f;  // s: into the room below from its ceiling

        /// DrawFallingPlayer, not down a pit: dropping through a trapdoor, or into the room below it. Your own game says when (`TrapdoorFallT`); nothing is
        /// sent, so a teammate goes by the trapdoor holding them on its middle. False: they aren't, draw them as ever.
        bool DrawTrapdoorFaller(Player p, float t)
        {
            bool me = p.Id == game.MyId;
            if (!trapdoorSteps.TryGetValue(p.Id, out var step))
                step.Since = -1f;
            int i = p.IsBot || me && game.TrapdoorFallT <= 0f ? -1 : trapdoorsOpen.FindIndex(o => RoomTraps.InRect(o.Pos, p.Disp, me ? o.HX : 3f, me ? o.HY : 3f));
            if (i < 0)
            {
                trapdoorSteps[p.Id] = new TrapdoorStep { From = p.Disp, Since = -1f };
                return me && DrawTrapdoorLanding(p, t);
            }
            var tr = trapdoorsOpen[i];
            if (step.Since < 0f || !step.Hole.CloserThan(tr.Pos, 1f))
                step = new TrapdoorStep { From = step.From.CloserThan(tr.Pos, tr.HX + tr.HY) ? step.From : tr.Pos, Hole = tr.Pos, Since = 0f };
            else
                step.Since += trapdoorDt;
            trapdoorSteps[p.Id] = step;
            float s = me ? Trapdoors.Drop - game.TrapdoorFallT : step.Since;
            if (s > FallTime)
                return s < 1.2f;  // (gone; one still held here isn't falling)
            V2 way = tr.Pos - step.From;
            way = way.Length > 1f ? way.Normalized() : V2.FromAngle(p.Aim);
            float k = Mathf.Clamp01(s / 0.3f);  // (in off the edge they stepped over, to its middle)
            DrawFaller(p, t, TrapdoorHole(tr.Pos, tr.HX, tr.HY), step.From + (tr.Pos - step.From) * (k * (2f - k)), way, FallDrop(s), FallTurn * 0.7f * s);
            return true;
        }

        /// You, just through one: in from the ceiling, wherever you've walked since.
        bool DrawTrapdoorLanding(Player p, float t)
        {
            var fx = TrapdoorFx();
            if (fx == null || fx.T < Trapdoors.Drop - 0.05f || fx.T > Trapdoors.Drop + TrapdoorIn || !Game.InTrapdoorRoom(p.Disp))
                return false;
            DrawFaller(p, t, null, p.Disp, V2.FromAngle(p.Aim), FallFromAt((fx.T - Trapdoors.Drop) / TrapdoorIn), 0f);
            return true;
        }

        static bool IsTrapdoorFall(Effect fx) => fx.Color.A > 0.75f && fx.Color.A < 0.95f;

        Effect TrapdoorFx()
        {
            foreach (var fx in FxOf(FxKind.PitFall))
                if (IsTrapdoorFall(fx))
                    return fx;
            return null;
        }

        /// HeroLean, a player's body and its weapon alike: turning over about its middle as it falls.
        bool FallLean()
        {
            if (!fallOn)
                return false;
            float c = Mathf.Cos(fallTurn), k = Mathf.Sin(fallTurn);
            V2 w = fallWay;
            Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f), up = new Vector3(w.X * k, w.Y * k, c);
            M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, up, new Vector3(0f, 0f, fallMid) - up * fallMid);
            FallSink(fallDown);
            return true;
        }
    }
}
