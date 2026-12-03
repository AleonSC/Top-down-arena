using System;
using System.Collections.Generic;

namespace Arena
{
    /// A boss's own arena in the game (Docs/BossArenas.md, BossArenas.cs). The boss wave's beam-in (BossBeam.cs) puts the team in it;
    /// while it is up its box is the arena (ArenaMin / ArenaMax, walled all round: Walled), its plan the floor plan (ActiveLayout),
    /// its pits and set traps the ones in play, and the rooms are down (RoomsOn). After the boss falls everyone is beamed back
    /// and it goes. Only a drawn arena goes up: a plain one (the hub's box, nothing in it) plays as the hub always has.
    /// Every machine knows which: the boss of the wave (ArenaIndexNow); the host says when (BossArenaUp, the layout byte's 0x40 bit).
    public partial class Game
    {
        /// The boss's arena is up (host; synced in SyncLayout).
        public bool BossArenaUp;
        int arenaIdx = -1;     // the arena up: BossArenas.All's index (every machine: the host sets it, a client works it out as it goes up)
        int devArena = -1;     // host: the Cell Editor's TEST put this arena up (no boss)

        /// The arena of the boss being fought, just beaten or coming next (BossArenas.All's index, or -1).
        public int ArenaIndexNow() => BossArenas.IndexOf(BossAt(Bosses.NextBossWaveFrom(Math.Max(1, Wave))));

        /// A boss arena is the arena right now.
        public bool BossArenaOn => BossArenaUp && arenaIdx >= 0 && ModeRules.Extras && !ShowcaseMode;

        /// The arena up (BossArenas.All's index), or -1: the Cell Editor's THIS ROOM opens it.
        public int ArenaIndexUp => BossArenaOn ? arenaIdx : -1;

        /// The arena up, in the world (null when none).
        public BossArenaPlan ArenaPlan => BossArenaOn ? BossArenas.Plan(BossArenas.All[arenaIdx]) : null;

        /// The arena reaches past the hub somewhere: the camera follows you in it (CameraZoom.cs).
        public bool ArenaBeyondHub
        {
            get
            {
                var pl = ArenaPlan;
                return pl != null && (pl.Min.X < -0.5f || pl.Min.Y < -0.5f || pl.Max.X > Width + 0.5f || pl.Max.Y > Height + 0.5f);
            }
        }

        /// The box a boss fights in: its arena's while one is up, else the hub. Boss patterns that mean "the arena's edges" read these
        /// (step 3 of Docs/BossArenas.md); the ones that aim for the hub's middle keep Width / 2, Height / 2, the arena's anchor.
        public V2 BossLo => BossArenaOn ? ArenaPlan.Min : V2.Zero;
        public V2 BossHi => BossArenaOn ? ArenaPlan.Max : new V2(Width, Height);

        /// The boss arena the coming fight is in, if it is drawn (a plain one: -1, the hub as ever).
        int DrawnArenaComing()
        {
            if (!ModeRules.Extras || ShowcaseMode || SurvivalOn || DrillOn || HangoutOn)
                return -1;
            int i = ArenaIndexNow();
            return i >= 0 && !BossArenas.Plain(BossArenas.All[i]) ? i : -1;
        }

        /// Host: arena `index` goes up (as the beam-in moves the team, or as the boss wave starts without one).
        void StartBossArena(int index)
        {
            arenaIdx = index;
            BossArenaUp = true;
            LayoutAge = 0f;  // (its walls rise)
            DoLog("boss arena: " + BossArenas.All[index].Name + " up");
        }

        /// Host: the arena goes (the beam back). Its crates go with it; the next wave's come in the break (Props.cs BreakProps).
        void EndBossArena()
        {
            if (!BossArenaUp)
                return;
            BossArenaUp = false;
            devArena = -1;
            LayoutAge = 0f;
            ClearProps(false);
            DoLog("boss arena: down");
        }

        /// Host, as a boss wave starts (Props.cs WaveProps): the arena goes up if the beam-in didn't put it up (a run started on the boss,
        /// a continued save), anyone outside its box or in a wall moved in.
        void BossArenaWaveStart()
        {
            if (!IsHost || !BossNow)
                return;
            int i = DrawnArenaComing();
            if (i < 0 || BossArenaUp && arenaIdx == i)
                return;
            StartBossArena(i);
            devArena = -1;
            var pl = ArenaPlan;
            scratchPts.Clear();
            foreach (var p in Players.Values)
            {
                V2 at = ArenaLanding(pl, p.Pos, p.Def.BodyR, scratchPts);
                scratchPts.Add(at);
                if (at.FartherThan(p.Pos, 1f))
                    MovePlayer(p, at);
            }
        }

        /// Host, as a boss wave's props go down (after the clear, Props.cs WaveProps): the arena's crates, its sleepers and loot stashes.
        void BossArenaProps()
        {
            var pl = ArenaPlan;
            if (!IsHost || pl == null)
                return;
            foreach (var c in pl.Layout.Crates)
                AddProp(c.Heavy ? PropKind.HeavyCrate : PropKind.Crate, c.Pos);
            PlacePlanExtras(pl.Arena.Pieces, BossArenas.ToWorld, 1000 + arenaIdx, "the " + pl.Arena.Name + " arena", unchecked(expandSeed * 977L + MapNumber * 31L + 5000 + arenaIdx));
        }

        /// Where someone near `at` lands in the arena: inside its box, off its walls, pits and crates, not on another's landing ring.
        static V2 ArenaLanding(BossArenaPlan pl, V2 at, float r, List<V2> taken)
        {
            const float edge = 110f;
            V2 lo = pl.Min + new V2(edge, edge), hi = pl.Max - new V2(edge, edge);
            if (lo.X > hi.X) lo.X = hi.X = pl.Mid.X;
            if (lo.Y > hi.Y) lo.Y = hi.Y = pl.Mid.Y;
            V2 from = at.Clamp(lo, hi);
            for (int ring = 0; ring < 40; ring++)
            {
                int n = ring == 0 ? 1 : 8 + ring * 2;
                for (int k = 0; k < n; k++)
                {
                    V2 c = (from + V2.FromAngle(k * MathX.Tau / n) * (ring * 30f)).Clamp(lo, hi);
                    if (LandingClear(pl, c, r, taken))
                        return c;
                }
            }
            return pl.Mid;
        }

        static bool LandingClear(BossArenaPlan pl, V2 c, float r, List<V2> taken)
        {
            foreach (var s in pl.Layout.Solids)
                if (Layouts.Inside(s, c, r + 8f))
                    return false;
            foreach (var s in pl.Pits)
                if (Layouts.Inside(s, c, r + 8f))
                    return false;
            foreach (var k in pl.Layout.Crates)
                if (k.Pos.CloserThan(c, r + 34f))
                    return false;
            foreach (var t in pl.Traps)
                if (t.Kind != TrapKind.Laser && Math.Abs(t.Pos.X - c.X) < t.HalfX + r && Math.Abs(t.Pos.Y - c.Y) < t.HalfY + r)
                    return false;
            foreach (var q in taken)
                if (q.CloserThan(c, 60f))
                    return false;
            return true;
        }

        /// Client: the layout byte's arena bit (SyncLayout): which arena follows from the wave.
        void ReadBossArena(bool up)
        {
            if (up && (!BossArenaUp || arenaIdx < 0))
                arenaIdx = ArenaIndexNow();
            if (up != BossArenaUp)
                LayoutAge = 0f;
            BossArenaUp = up;
        }

        /// A new run or match: no arena, no beam.
        void ResetBossArena()
        {
            BossArenaUp = false;
            arenaIdx = devArena = -1;
            beams.Clear();
            beamClock = backClock = -1f;
            beamHomes.Clear();
            arenaFought = false;
        }

        /// Dev (the Cell Editor's TEST, host): beam the team into arena `index` now; they are beamed back after the next wave is cleared.
        public string DevTestBossArena(int index)
        {
            if (!IsHost || State == MatchState.Idle || Me == null)
                return "Start a run first (any mode), then open the editor from F1.";
            if (beamClock >= 0f || backClock >= 0f)
                return "A beam is under way: try again in a moment.";
            DevUsed("tested a boss arena");
            var a = BossArenas.All[index];
            var pl = BossArenas.Plan(a);
            BeginBeams(pl, index, true);
            devArena = index;
            DoLog("dev: boss arena test " + a.Name);
            return "";
        }
    }
}
