using UnityEngine;

namespace Arena
{
    /// The boss gate (GateHolo.cs) corrupting the arena round it, in the look of the sector's own crash (ArenaGlitch.cs draws the pieces): floor and
    /// walls near it are down to the hologram, tiles lit cyan or bare grey and walls torn along the edge, panels just past it slipping for a moment.
    /// It spreads while the gate waits, further as the team fills it. Every hum of the gate sends a front out from it that pushes the edge a little.
    /// As it takes them a front brings the whole hub down; with no beam (the fight is in the hub) it renders back in from the gate out.
    /// GcStage says how a piece looks; from above the floor's squares are drawn flat by the same rule (GcFlat). Reduced effects: a small patch
    /// that holds still. Drawing only: the walls stand and stop shots all along.
    /// Preview: `GATE=0.3 GATEAGE=30 WALLBOSS=<boss> GPU=1 VIEW=3d` (ShotBossGate.cs), or gateclip.py.
    public partial class ArenaApp
    {
        static readonly Rgba GgCyan = new Rgba(0.373f, 0.941f, 1f), GgPink = new Rgba(1f, 0.22f, 0.72f);

        const float GcNear = 245f, GcFar = 420f, GcFills = 90f;  // how far it reaches as the gate opens, once it has waited GcCreep seconds, and more with the team in
        const float GcCreep = 20f;
        const float GcHum = 2.4f, GcFront = 620f;     // seconds from one hum to the next; px a second its front runs out
        const float GcCrash = 2800f, GcBack = 0.42f;  // the front as it takes them; seconds after which it renders back in
        V2 gcAt;
        float gcReach, gcSeen = -9f;      // px; when it was last set (Time.unscaledTime)
        float gcPulse, gcGo;              // seconds since the last hum, and since it began to take them (0: it's waiting)
        float gcHit;                      // seconds from a hum to its front reaching the edge
        bool gcBack;                      // it renders back in after

        /// Is the gate's corruption on the arena now?
        bool GcOn => gcReach > 1f && Time.unscaledTime - gcSeen < 0.3f;
        /// And is the arena up to be broken (not down as a hologram, or rendering in)?
        bool GcBreaks => GcOn && ArCrashAge < 0f && ArLoadAge < 0f;

        /// How far it reaches now (from DrawBossGate): `age` seconds open, the team's `fill`, `go` seconds into taking them, `pulse` since the last hum.
        void GcSpread(V2 at, float open, float age, float fill, float go, float pulse, bool back)
        {
            gcAt = at;
            gcSeen = Time.unscaledTime;
            gcGo = go;
            gcPulse = pulse;
            gcBack = back;
            if (FxCalm)
            {
                gcReach = GcNear * EaseOut3(open) * (1f - ArSmooth(0f, 0.8f, go));
                return;
            }
            float r = (Mathf.Lerp(GcNear, GcFar, ArSmooth(0f, GcCreep, age)) + GcFills * fill) * EaseOut3(open), hit = pulse - r / GcFront;
            gcHit = r / GcFront;
            gcReach = r + (hit > 0f ? 46f * Mathf.Min(1f, hit / 0.08f) * Mathf.Exp(-2.6f * hit) : 0f);
        }

        /// How a piece of the arena at x, y looks near the gate: false if it's left alone.
        bool GcStage(float x, float y, float dice, bool floor, ref ArStage s)
        {
            float dx = x - gcAt.X, dy = y - gcAt.Y, far = Mathf.Sqrt(dx * dx + dy * dy);
            float into = gcReach * (0.9f + 0.18f * Mathf.Sin(Mathf.Atan2(dy, dx) * 3f + 0.8f)) - 70f * dice - far;  // px inside its edge
            if (FxCalm)
            {
                if (into < 0f)
                    return false;
                s.Kind = ArKind.Holo;
                return true;
            }
            if (gcGo > 0f)
            {
                float up = gcBack ? gcGo - GcBack - far / GcCrash - dice * 0.03f : -1f, a = gcGo - far / GcCrash;
                if (up >= 0f)  // rendering back in: grey, then its pictures, then its lamps
                {
                    s.Flash = 0.8f * (1f - ArSmooth(0f, 0.1f, up));
                    if (up < 0.13f && !ArPlain) s.Kind = ArKind.Clay;
                    else s.Dim = Mathf.Lerp(0.5f, 1f, ArSmooth(0.13f, 0.3f, up));
                    return true;
                }
                if (a >= 0f)
                {
                    s.Flash = 0.9f * (1f - ArSmooth(0f, 0.16f, a));
                    s.Kind = into < 0f && a < 0.05f + 0.12f * dice ? ArKind.Torn : ArKind.Holo;
                    return true;
                }
            }
            if (into >= 0f)
            {
                float a = gcPulse - far / GcFront;
                s.Kind = ArKind.Holo;
                if (a >= 0f)
                    s.Flash = 0.55f * (1f - ArSmooth(0f, 0.32f, a));
                if (into < 52f)  // its edge: lit, bare or torn, each on its own beat
                {
                    float bit = ArBeat(x, y, 2.6f, 301, out float u);
                    s.Kind = !floor ? ArKind.Torn : bit < 0.42f ? ArKind.Clay : bit < 0.7f ? ArKind.Made : ArKind.Holo;
                    s.Flash = Mathf.Max(s.Flash, bit < 0.42f ? 0.3f : 1f - 0.55f * u);
                    if (ArPlain && s.Kind == ArKind.Clay)
                        s.Kind = ArKind.Made;
                }
                return true;
            }
            if (into > -150f)  // just past it a panel slips now and then
            {
                float odds = ArBeat(x, y, 0.9f, 311, out float u), at = u / 0.9f;
                if (odds < 0.34f * (1f + into / 150f) && at < 0.62f)
                {
                    s.Kind = at < 0.1f || at > 0.52f ? floor ? ArKind.Made : ArKind.Torn : ArKind.Holo;
                    s.Flash = at < 0.1f ? 0.7f : at > 0.52f ? 0.35f : 0f;
                    return true;
                }
            }
            return false;
        }

        // --- Its sounds (BossGateSoundBank.cs) ----------------------------------------------------------------------------------------------

        float gcGoWas, gcPulseWas, gcBurstAt;  // last frame's gcGo and gcPulse; Time.unscaledTime of the next burst
        int gcBursts;

        /// Every frame (ArenaApp.cs): the static swelling as it spreads, bursts of glitch more and more often and one each time a front
        /// reaches its edge, the crash as it takes the team and the hub coming back. Quieter away from it. Reduced effects: the static alone.
        void TickGateGlitch(bool heard)
        {
            Player me = null;
            if (!heard || !GcOn || !game.Players.TryGetValue(game.MyId, out me))
            {
                sounds?.SetGateStatic(0f, 0f);
                gcGoWas = gcPulseWas = 0f;
                return;
            }
            float now = Time.unscaledTime, spread = Mathf.Clamp01(gcReach / (GcFar + GcFills)), away = Mathf.Max(0f, me.Disp.DistanceTo(gcAt) - gcReach);
            float near = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(away / 700f)), bed = near * (0.25f + 0.75f * spread * spread);
            sounds?.SetGateStatic(bed * (1f - ArSmooth(0.1f, 0.5f, gcGo)), spread);
            if (!FxCalm)
            {
                if (gcGo > 0f)
                {
                    if (gcGoWas <= 0f)
                        sounds?.Play(Sfx.GateCrash, 0.9f * near, now);
                    if (gcBack && gcGo >= GcBack && gcGoWas < GcBack)
                        sounds?.Play(Sfx.GateMend, 0.7f * near, now);
                }
                else
                {
                    if (gcPulse >= gcHit && gcPulseWas < gcHit && gcPulse < gcHit + 0.2f)  // a front pushes its edge
                        sounds?.Play(Sfx.GateGlitch, near * (0.22f + 0.26f * spread), now);
                    else if (now >= gcBurstAt)
                    {
                        gcBursts++;
                        gcBurstAt = now + Mathf.Lerp(2.4f, 0.75f, spread) * (0.4f + 1.2f * ArDice(gcBursts, 11, 331));
                        sounds?.Play(Sfx.GateGlitch, near * (0.07f + 0.25f * spread * ArDice(gcBursts, 12, 331)), now);
                    }
                }
            }
            gcGoWas = gcGo;
            gcPulseWas = gcPulse;
        }

        // --- Flat on the floor (from DrawBossGate, under the gate) --------------------------------------------------------------------------

        void DrawGateCorrupt()
        {
            if (!GcOn)
                return;
            if (!Pv3D)
                GcFlat();
            if (!FxCalm && (!Pv3D || GcBreaks))
                GcRows();
        }

        /// From above there are no slabs to take down: its squares as the hologram's.
        void GcFlat()
        {
            const float cell = 50f;
            float most = gcGo > 0f ? 1100f : gcReach * 1.1f + 150f;
            int x0 = Mathf.FloorToInt((gcAt.X - most) / cell), x1 = Mathf.CeilToInt((gcAt.X + most) / cell), y0 = Mathf.FloorToInt((gcAt.Y - most) / cell), y1 = Mathf.CeilToInt((gcAt.Y + most) / cell);
            for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    float x = i * cell, y = j * cell, mx = x + cell * 0.5f, my = y + cell * 0.5f;
                    var s = new ArStage { Kind = ArKind.Made, Dim = 1f };
                    if (!GcStage(mx, my, ArDice(mx, my, 61), true, ref s) || FloorTileOnHole(mx, my, cell * 0.5f))
                        continue;
                    if (s.Kind == ArKind.Holo)
                    {
                        FillRect(x, y, cell, cell, new Rgba(0.03f, 0.05f, 0.072f));
                        FillRect(x, y, 1.2f, cell, GgCyan.WithAlpha(0.3f)); FillRect(x, y, cell, 1.2f, GgCyan.WithAlpha(0.3f));
                    }
                    else if (s.Kind == ArKind.Clay)
                    {
                        FillRect(x, y, cell, cell, new Rgba(0.2f, 0.21f, 0.23f));
                        FillRect(x, y, 1.2f, cell, GgCyan.WithAlpha(0.3f)); FillRect(x, y, cell, 1.2f, GgCyan.WithAlpha(0.3f));
                    }
                    if (s.Flash > 0.02f)
                        FillRect(x, y, cell, cell, GgCyan.WithAlpha(0.34f * s.Flash));
                }
        }

        /// The hologram's bad signal on the floor: rows of it torn out, their two colours apart (as on its walls: ArHoloNoise).
        void GcRows()
        {
            if (gcGo > 0f)
                return;
            for (int i = 0; i < 7; i++)
            {
                float odds = ArBeat(i * 31f, 7f, 1.3f, 321, out float u);
                if (odds > 0.6f || u > 0.45f)
                    continue;
                int n = Mathf.FloorToInt(Time.time * 1.3f + ArDice(i * 31f, 7f, 321) * 7f);
                V2 at = gcAt + V2.FromAngle(ArDice(i, n, 323) * MathX.Tau) * (gcReach * (0.3f + 0.45f * ArDice(i, n, 325)));
                float w = 60f + 130f * ArDice(i, n, 327), y = at.Y + Mathf.Floor(u * 12f) * 3f, a = 0.25f + 0.35f * ArBeat(i, 3f, 9f, 329, out _);
                GgBar(at.X - w * 0.5f, y, w, 5f, GgCyan.WithAlpha(a));
                GgBar(at.X - w * 0.5f + 7f, y + 5f, w, 3f, GgPink.WithAlpha(a * 0.8f));
            }
        }

        /// A piece of broken floor, unless there's no floor there.
        void GgBar(float x, float y, float w, float h, Rgba c)
        {
            if (!FloorTileOnHole(x + w * 0.5f, y + h * 0.5f, 3f))
                FillRect(x, y, w, h, c);
        }
    }
}
