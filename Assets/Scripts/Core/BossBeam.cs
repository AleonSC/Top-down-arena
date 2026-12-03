using System;
using System.Collections.Generic;

namespace Arena
{
    /// The boss wave's beam-in (Docs/Mockups/boss-teleport.html, option A). When the boss is next, the wave doesn't start until the team
    /// has been beamed to where it is fought: a pillar of light takes them up from where they stand, they are moved at BeamMoveAt and a
    /// second pillar sets them down. With the boss's own arena drawn (Docs/BossArenas.md, BossArenaGame.cs) everyone goes, into that
    /// arena (any mode); otherwise, with the rooms up, everyone outside the hub goes, into the hub (PullIntoHub stays as the fallback
    /// for anything that gets past this). After the boss falls each one is beamed back to the spot they left (the rooms come back up).
    ///   0.0 s    the call: a landing ring for each, the pillar comes down on them, they can't move or shoot
    ///   0.8 s    they go up it with a ring and a flash
    ///   1.0 s    the host moves them (Msg.Teleport), the arena goes up (or down); every screen cuts to it
    ///   1.1 s    a pillar comes down on the landing ring, 1.35 s: they re-form, 1.9 s: the wave starts
    /// The look is Game/BossBeamLook.cs (FxKind.BossBeam: Pos = where they stood, Pos2 = where they land, Radius = their id).
    public partial class Game
    {
        public const float BeamMoveAt = 1.0f, BeamTotal = 1.9f;
        /// After the boss falls, this long before the beam back (its fall plays out first).
        public const float BeamBackDelay = 1.5f;

        sealed class BeamJob { public Player P; public V2 To; }

        readonly List<BeamJob> beams = new List<BeamJob>();
        float beamClock = -1f;  // host: seconds since a beam (in, back, or a TEST) began; below 0 when there's none
        int beamArena = -1;     // host: the arena this beam puts up as it moves the team (-1: none)
        bool beamOut;           // host: this beam is the one back (the arena goes as it moves the team)
        readonly Dictionary<int, V2> beamHomes = new Dictionary<int, V2>();  // host: where each beamed player stood (they go back there after the boss)
        int beamHomeMap;        // host: MapNumber then (a new map since: no spot to go back to)
        float backClock = -1f;  // host: seconds since the fight the beam-in was for ended; below 0 when not waiting
        bool arenaFought;       // host: that fight has been on (the beam back waits for its end)

        /// Host, as the intermission runs out: true while the boss wave is held for the beam-in (Waves.cs).
        bool BossBeamHold(float dt)
        {
            if (beamClock >= 0f)
                return true;
            if (!BossNext || backClock >= 0f)
                return false;
            int arena = DrawnArenaComing();
            if (arena >= 0)
            {
                if (BossArenaUp && arenaIdx == arena)
                    return false;  // (in it already: the beam is done)
                return BeginBeams(BossArenas.Plan(BossArenas.All[arena]), arena, true);
            }
            if (!BossStartsNext || !RoomsOn)
                return false;
            return BeginBeams(null, -1, false);
        }

        /// Host: the beam-in starts: to arena `pl` (everyone, when `all`), or into the hub (everyone outside it). False: nobody to beam.
        bool BeginBeams(BossArenaPlan pl, int arena, bool all)
        {
            V2 lo = pl != null ? pl.Min : V2.Zero, hi = pl != null ? pl.Max : new V2(Width, Height);
            var hub = new RoomArea { Min = V2.Zero, Max = new V2(Width, Height) };
            beams.Clear();
            scratchPts.Clear();
            foreach (var p in Players.Values)
            {
                if (!all && hub.Contains(p.Pos, -1f))
                    continue;
                V2 at;
                if (pl != null)
                    at = ArenaLanding(pl, p.Pos, p.Def.BodyR, scratchPts);
                else
                {
                    at = p.Pos.Clamp(lo + new V2(110f, 110f), hi - new V2(110f, 110f));
                    for (int tries = 0; tries < 6; tries++)  // (not on top of another's landing ring)
                    {
                        bool near = false;
                        foreach (var q in scratchPts)
                            near |= q.CloserThan(at, 60f);
                        if (!near)
                            break;
                        at += (lo + (hi - lo) * 0.5f - at).Normalized() * 60f;
                    }
                    at = PushOutOfProps(at, p.Def.BodyR);
                }
                scratchPts.Add(at);
                beams.Add(new BeamJob { P = p, To = at });
            }
            if (beams.Count == 0)
                return false;
            beamClock = 0f;
            beamArena = arena;
            beamOut = false;
            backClock = -1f;
            arenaFought = false;
            beamHomes.Clear();
            beamHomeMap = MapNumber;
            foreach (var j in beams)
                beamHomes[j.P.Id] = j.P.Pos;
            StartBeamFx("boss beam: " + beams.Count + (pl != null ? " into the " + pl.Arena.Name + " arena" : " outside the hub"));
            return true;
        }

        void StartBeamFx(string log)
        {
            foreach (var j in beams)
            {
                j.P.WarpT = BeamTotal;
                BroadcastFx(FxKind.BossBeam, j.P.Pos, j.To, j.P.Def.Color, j.P.Id, BeamTotal, Sfx.None);
            }
            BroadcastSound(Sfx.BossWarp);
            DoLog(log);
        }

        /// Host, every tick of a run (Waves.cs): a beam under way moves on; after the fight the beam-in was for, the beam back.
        void TickBossBeams(float dt)
        {
            if (!IsHost)
                return;
            if (State == MatchState.Fighting && (BossArenaUp || beamHomes.Count > 0))
                arenaFought = true;
            if (beamClock >= 0f)
            {
                float before = beamClock;
                beamClock += dt;
                if (before < BeamMoveAt && beamClock >= BeamMoveAt)
                {
                    if (beamOut)
                    {
                        EndBossArena();
                        RaiseRoomsNow();  // (the rooms come back up for the spots out in them; only ever raises)
                    }
                    else if (beamArena >= 0)
                        StartBossArena(beamArena);
                    foreach (var j in beams)
                        MovePlayer(j.P, beamOut ? PushOutOfProps(j.To, j.P.Def.BodyR) : j.To);
                    BroadcastSound(Sfx.Blink);
                }
                if (beamClock < BeamTotal)
                    return;
                foreach (var j in beams)
                    j.P.WarpT = 0f;
                beams.Clear();
                beamClock = -1f;
                if (beamOut)
                    beamHomes.Clear();
                beamOut = false;
                return;
            }
            if (State != MatchState.Intermission || !arenaFought)
                return;
            if (backClock < 0f)
                backClock = 0f;
            backClock += dt;
            if (backClock < BeamBackDelay)
                return;
            backClock = -1f;
            arenaFought = false;
            BeginBeamBack();
        }

        /// Host: the beam back, each to the spot they left (if it's still there), anyone else left outside the hub into it.
        void BeginBeamBack()
        {
            beams.Clear();
            scratchPts.Clear();
            var hub = new RoomArea { Min = V2.Zero, Max = new V2(Width, Height) };
            bool rooms = RoomsUp || ArenaKind == ArenaLayout.Expanding && Expansion.Grown(Expanded) && !SurvivalOn;  // (the rooms up once the arena goes: RaiseRoomsNow)
            var world = rooms ? ExpansionWorld : null;
            foreach (var p in Players.Values)
            {
                V2 home;
                bool ok = beamHomes.TryGetValue(p.Id, out home) && beamHomeMap == MapNumber;
                if (ok)
                    ok = world != null ? world.Areas[world.AreaAt(home)].Contains(home, -p.Def.BodyR) : hub.Contains(home, -p.Def.BodyR);
                if (!ok)
                {
                    if (!BossArenaUp || hub.Contains(p.Pos, -p.Def.BodyR - 20f))
                        continue;  // (standing in the hub already)
                    home = p.Pos.Clamp(hub.Min + new V2(110f, 110f), hub.Max - new V2(110f, 110f));
                }
                if (home.CloserThan(p.Pos, 4f))
                    continue;
                scratchPts.Add(home);
                beams.Add(new BeamJob { P = p, To = home });
            }
            if (beams.Count == 0)
            {
                EndBossArena();
                RaiseRoomsNow();
                beamHomes.Clear();
                return;
            }
            beamClock = 0f;
            beamArena = -1;
            beamOut = true;
            StartBeamFx("boss beam: " + beams.Count + " back");
        }

        readonly List<V2> scratchPts = new List<V2>();
    }
}
