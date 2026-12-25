using UnityEngine;

namespace Arena
{
    /// When the arena crashes, slips and renders in (ArenaGlitch.cs draws it), read from the run's state on each screen, so nothing is sent:
    ///   the run begins   a hologram, until wave 1 starts and the first boss's look renders in from the hub
    ///   a wave clears    a ripple out from the hub, then a panel slips now and then, more of them the nearer the boss
    ///   the boss dies    a shockwave from where it stood turns everything to the hologram, until the next wave starts
    /// A boss without a theme gets the same: its plain neon walls, laid in pieces here (`ArPlainTheme`) for as long as something is going on.
    public partial class ArenaApp
    {
        public static bool ArByHand;  // previews: the ages are set for us (ShotGlitch.cs)
        const float ArSlipsMost = 0.8f;  // how much slips in the last break before a boss (ArUnstable)

        MatchState arWas;    // the run's state last frame (Idle: no run)
        bool arBossUp, arInArena;  // a boss stood last frame; its own arena was up
        V2 arBossAt;         // and where
        float arTickAt, arFar;

        void ArTick()
        {
            float dt = Mathf.Clamp(Time.time - arTickAt, 0f, 0.1f);
            arTickAt = Time.time;
            arCalm = FxCalm;
            if (ArByHand)
                return;
            var st = game.State;
            if (!game.Running || st == MatchState.Idle || game.ShowcaseMode || game.DrillOn || game.HangoutOn || game.CellEdOn || game.SurvivalOn)
            {
                ArSteady();
                arBossUp = false;
                arWas = MatchState.Idle;
                return;
            }
            if (ArCrashAge >= 0f) ArCrashAge += dt;
            if (ArLoadAge >= 0f) ArLoadAge += dt;
            if (ArRippleAge >= 0f) ArRippleAge += dt;

            bool boss = false;
            if (game.BossNow)
                foreach (var e in game.Enemies.Values)
                    if (e.Def.IsBoss)
                    {
                        boss = true;
                        arBossAt = e.Pos;
                    }
            boss |= BossFallStands;  // (it stands until the boss has gone up: BossShow.cs)
            bool down = ArCrashAge >= 0f && ArLoadAge < 0f;  // crashed, and not on its way back
            if (down && game.BossArenaOn != arInArena)
                ArCrashAge = 99f;  // (beamed back out of the boss's arena: nothing left standing out here either)
            arInArena = game.BossArenaOn;
            if (arBossUp && !boss && !down && (st == MatchState.Fighting || st == MatchState.Intermission || st == MatchState.Victory))
                ArCrash(0f);  // (its escorts may fight on)
            else if (st == MatchState.Intermission && arWas != st)
            {
                if (game.Wave == 0 || game.BossNow)
                {
                    if (!down)
                        ArCrash(99f);  // (a new run, or one continued after a boss)
                }
                else
                {
                    ArSteady();
                    if (arWas == MatchState.Fighting && !arCalm)
                    {
                        ArRippleAge = 0f;
                        ArFrom();
                    }
                }
            }
            else if (down && st == MatchState.Fighting && (arWas == MatchState.Intermission || boss))
            {
                ArLoadAge = 0f;
                ArFrom();
                arSweep = Mathf.Max(ArSweepSpeed, arFar / 2.6f);
            }
            if (ArLoadAge > arFar / arSweep + 2.3f)
                ArSteady();
            if (ArRippleAge > arFar / ArRippleSpeed + 0.2f || st != MatchState.Intermission)
                ArRippleAge = -1f;
            ArUnstable = st == MatchState.Intermission && !arCalm && ArCrashAge < 0f && ArRippleAge < 0f ? ArNearBoss() : 0f;
            arBossUp = boss;
            arWas = st;
        }

        void ArSteady()
        {
            ArCrashAge = ArLoadAge = ArRippleAge = -1f;
            ArUnstable = 0f;
        }

        void ArCrash(float age)
        {
            ArSteady();
            ArCrashAge = age;
            ArCrashAt = arBossAt;
        }

        /// The ripple and the render-in run out from the middle of the hub; how far they have to go.
        void ArFrom()
        {
            V2 lo = V2.Zero, hi = new V2(AW, AH);
            if (game.RoomsOn)
            {
                var hub = System.Array.Find(game.CurrentWorld.Areas, a => a.Hub);
                lo = hub.Min;
                hi = hub.Max;
            }
            else if (game.BossArenaOn)
            {
                lo = game.ArenaMin;
                hi = game.ArenaMax;
            }
            ArLoadFrom = (lo + hi) * 0.5f;
            ArFloorsNow();
            arFar = 0f;
            foreach (var r in arFloorsNow)
                arFar = Mathf.Max(arFar, new V2(Mathf.Max(ArLoadFrom.X - r.X0, r.X1 - ArLoadFrom.X), Mathf.Max(ArLoadFrom.Y - r.Y0, r.Y1 - ArLoadFrom.Y)).Length);
        }

        /// How much slips in this break: next to nothing after a boss, the most just before one.
        float ArNearBoss()
        {
            int next = game.Bosses.NextBossWaveFrom(Mathf.Max(1, game.Wave)), last = game.Bosses.LastBossWave(next - 1);
            float done = Mathf.Clamp01((game.Wave - last - (game.LongLegs && game.Leg == 0 ? 0.5f : 0f)) / Mathf.Max(1f, next - last));
            return Mathf.Lerp(0.05f, ArSlipsMost, done * done);
        }

        /// The boss whose look the arena has: the coming one. Once a beaten one's arena is all down, already the next, so its pictures are read during the break.
        EnemyType ArBossNext() =>
            ArCrashAge > ArCrashed && ArLoadAge < 0f && game.BossNow ? game.Bosses.BossAt(game.Bosses.NextBossWaveFrom(game.Wave + 1)) : game.ApproachBossAt(Mathf.Max(1, game.Wave));

        // --- The plain walls, in pieces -----------------------------------------------------------------------------------------------------

        sealed class PlainTheme : ArTheme
        {
            public PlainTheme() { Slabs = Tops = new[] { "" }; Drain = ""; LampReach = 1f; }
            public override string Panel(ArRun r, float s, float w, bool whole) => "";
            public override void DressRun(ArenaApp a, ArRun r) { }
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length) { }
            public override void DressFloor(ArenaApp a) { }
            public override void Crate(Prop p, out string top, out string side, out float h) { top = side = ""; h = 20f; }
        }

        static readonly ArTheme ArPlainTheme = new PlainTheme();
        bool ArPlain => arNow == ArPlainTheme;
        /// A boss's own arena is up (not the plain walls, whole or in pieces).
        bool ArOwn => arNow != null && arNow != ArPlainTheme;
        float arNeon = -1f;  // the plain walls' light on the floor, 0..1 (-1: not set yet)

        /// The plain walls just as PvBox and PvPillar draw them, so nothing moves as they take over.
        void ArLayPlain()
        {
            foreach (var r in arBoxes)
            {
                float x0 = r.X0, y0 = r.Y0, x1 = r.X1, y1 = r.Y1;
                PvOpen(true, y0, x0, x1, -1f); foreach (var iv in pvOpen) ArPlainFace(new V2(iv.x, y0), new V2(iv.y, y0), new V2(0f, -1f));
                PvOpen(true, y1, x0, x1, 1f); foreach (var iv in pvOpen) ArPlainFace(new V2(iv.y, y1), new V2(iv.x, y1), new V2(0f, 1f));
                PvOpen(false, x0, y0, y1, -1f); foreach (var iv in pvOpen) ArPlainFace(new V2(x0, iv.y), new V2(x0, iv.x), new V2(-1f, 0f));
                PvOpen(false, x1, y0, y1, 1f); foreach (var iv in pvOpen) ArPlainFace(new V2(x1, iv.x), new V2(x1, iv.y), new V2(1f, 0f));
                bool alongX = x1 - x0 >= y1 - y0;
                int n = Mathf.Max(1, Mathf.CeilToInt((alongX ? x1 - x0 : y1 - y0) / PvSeg));
                for (int i = 0; i < n; i++)
                {
                    float a = (float)i / n, b = (float)(i + 1) / n;
                    ArPlainTop(alongX ? Mathf.Lerp(x0, x1, a) : x0, alongX ? y0 : Mathf.Lerp(y0, y1, a), alongX ? Mathf.Lerp(x0, x1, b) : x1, alongX ? y1 : Mathf.Lerp(y0, y1, b), r);
                }
            }
            foreach (var s in arRounds)
                ArLayRound(s.Pos, s.R);
        }

        void ArPlainFace(V2 a, V2 b, V2 outward)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).Length / PvSeg));
            for (int i = 0; i < n; i++)
            {
                V2 p = V2.Lerp(a, b, (float)i / n), q = V2.Lerp(a, b, (float)(i + 1) / n), m = (p + q) * 0.5f;
                arPieces.Add(new ArPiece { Mid = new Vector3(m.X, m.Y, PvWallH * 0.5f), R = 46f, Out = outward, P = p, Q = q });
            }
        }

        void ArPlainTop(float x0, float y0, float x1, float y1, PvRect of)
        {
            var p = new ArPiece { Mid = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, PvWallH), R = new V2(x1 - x0, y1 - y0).Length * 0.5f, Top = true, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 };
            ArPlainLid(p, x0, y0, x1, y1);
            const float E = PvLidEdgeW;
            if (y0 == of.Y0) { PvOpen(true, y0, x0, x1, -1f); foreach (var iv in pvOpen) { ArRim(p, iv.x, y0, iv.y, y0 + E); ArPlainLid(p, iv.x, y0, iv.y, y0 + E); } }
            if (y1 == of.Y1) { PvOpen(true, y1, x0, x1, 1f); foreach (var iv in pvOpen) { ArRim(p, iv.x, y1 - E, iv.y, y1); ArPlainLid(p, iv.x, y1 - E, iv.y, y1); } }
            if (x0 == of.X0) { PvOpen(false, x0, y0, y1, -1f); foreach (var iv in pvOpen) { ArRim(p, x0, iv.x, x0 + E, iv.y); ArPlainLid(p, x0, iv.x, x0 + E, iv.y); } }
            if (x1 == of.X1) { PvOpen(false, x1, y0, y1, 1f); foreach (var iv in pvOpen) { ArRim(p, x1 - E, iv.x, x1, iv.y); ArPlainLid(p, x1 - E, iv.x, x1, iv.y); } }
            arPieces.Add(p);
        }

        static void ArPlainLid(ArPiece p, float x0, float y0, float x1, float y1) =>
            p.Quads.Add(new ArQuad { A = V3(x0, y1, PvWallH), B = V3(x1, y1, PvWallH), C = V3(x1, y0, PvWallH), D = V3(x0, y0, PvWallH), Out = V3(0f, 0f, 1f) });

        /// A piece of the plain walls; `dim`: its lines come on as a theme's lamps do.
        void ArPutPlain(ArPiece p, float dim)
        {
            float lit = arCalm ? dim : Mathf.Clamp01((dim - 0.42f) / 0.58f);
            if (!p.Top)
            {
                PvFacePart(p.P, p.Q, p.Out, lit);
                if (lit < 1f && !arCalm)  // (its mesh, till its own lines are on)
                {
                    var mesh = ArGlass.WithAlpha(0.3f * (1f - lit));
                    float w = (p.Q - p.P).Length;
                    ArFaceLine(p, 0f, 0f, 0f, PvWallH, 0.7f, mesh);
                    ArFaceLine(p, 0f, 36f, w, 36f, 0.6f, mesh);
                    ArFaceLine(p, 0f, 0f, w, PvWallH, 0.5f, mesh.WithAlpha(0.18f * (1f - lit)));
                    ArFaceLine(p, 0f, PvWallH - 0.7f, w, PvWallH - 0.7f, 0.7f, mesh);
                }
                return;
            }
            Color lid = PvLidColor(), ink = Ink.ToColor().WithAlpha(PvLidEdgeA * lit);
            for (int i = 0; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                Vector3 a = PvToCam(q.A.x, q.A.y, q.A.z), b = PvToCam(q.B.x, q.B.y, q.B.z), c = PvToCam(q.C.x, q.C.y, q.C.z);
                if (p.Round == 0f)
                {
                    ArTri2(a, b, c, PvToCam(q.D.x, q.D.y, q.D.z), i == 0 ? lid : ink);
                    if (i == 0 && lit < 1f && !arCalm)
                        ArTopLines(p, ArGlass.WithAlpha(0.3f * (1f - lit)), 0.6f);
                    continue;
                }
                float k = 1f - 2.5f / p.Round;  // (a pillar's: a slice, lit at the rim)
                Vector3 bi = Vector3.Lerp(a, b, k), ci = Vector3.Lerp(a, c, k);
                glCur = lid;
                PvVtx(a); PvVtx(bi); PvVtx(ci);
                ArTri2(bi, b, c, ci, ink);
            }
        }

        /// Rows of it torn out: gone dark, or apart into cyan and magenta, each panel its own bits of them.
        void ArPutPlainTorn(ArPiece p)
        {
            ArPutPlain(p, 1f);
            if (p.Top)
                return;
            const int rows = 9;
            const float h = PvWallH / rows;
            bool was = pvGlowNow;
            for (int k = 0; k < rows; k++)
            {
                float row = ArBeat(k * 19f, Mathf.Floor(p.Mid.y / 72f) * 7f + Mathf.Floor(p.Mid.x / 200f) * 31f, 11f, 81, out _), bit = ArBeat(p.Mid.x + k * 5f, p.Mid.y, 13f, 83, out _), z = k * h;
                if (row < 0.45f)
                    continue;
                pvGlowNow = false;
                ArFaceBand(p, z, z + h, 0f, ArVoid.WithAlpha(0.85f));
                pvGlowNow = true;
                ArFaceBand(p, z + h * 0.45f, z + h * 0.95f, 0f, ArGlass.WithAlpha(0.12f + 0.5f * bit));
                ArFaceBand(p, z, z + h * 0.4f, 0f, ArFringe.WithAlpha(0.08f + 0.35f * (1f - bit)));
            }
            pvGlowNow = was;
        }
    }
}
