using UnityEngine;

namespace Arena
{
    /// The boss gate (Core/BossGate.cs) on screen: a hologram projector on the hub floor with the coming boss standing in its light (GateHolo.cs draws
    /// it). It opens over 0.9 s, timed from when this screen saw it; the boss turns solid as the team's fill rises; as the team is beamed off (or the
    /// fight starts) it goes in a flash and folds away. A chime on your screen as each player steps in, a low pulse while it waits. Its colour leans
    /// toward the coming boss's (BossGateInk). It also shows on the minimap (DrawGateOnMap, RoomsLook.cs) and as an arrow at the edge of a zoomed
    /// view (DrawGateMarker, OffscreenMarkers.cs).
    public partial class ArenaApp
    {
        static readonly Rgba BgRed = new Rgba(1f, 0.22f, 0.25f), BgHot = new Rgba(1f, 0.72f, 0.45f);

        const float GateOpenTime = 0.9f, GateGoTime = 1f;  // seconds it takes to open, and to go
        const float GateGoAfter = 0.3f;                    // into the beam that takes the team up (BossBeamLook.cs: they go at 0.8 s, and at 1 s it cuts to the boss's arena)
        float gateSeenAt = -1f;  // Time.time when this screen saw the gate open (-1: it's shut)
        float gateGoneAt = -1f;  // and when it goes, or went (-1: it's waiting)
        float gateFillWas;       // its fill, its place, its boss and the players it's for when last seen open
        V2 gateWasAt;
        EnemyType gateBossWas;
        int gateAliveWas;
        internal float gateAgeOverride = -1f;  // Tools/Preview: a fixed age
        internal float gateGoOverride = -1f;   // Tools/Preview: how far it has gone (0 to 1)
        int gateInsideWas;       // players in it last frame (the chime as one more steps in)
        float gateHumAt;         // Time.unscaledTime of the next low pulse while it's open (the hum)
        public const float GateToastTime = 4f;  // seconds the "boss gate is open" toast stays up
        Rgba gateRed = BgRed, gateHot = BgHot;  // this frame's colours (BossGateInk)

        /// The boss it opens for.
        EnemyType GateBoss => game.BossAt(game.Hunt != null ? game.Wave + 1 : game.Wave);

        /// The coming boss's colour, leaned on the gate's red so it still reads as the boss gate.
        Rgba BossGateInk() => BossGateInk(GateBoss);
        static Rgba BossGateInk(EnemyType boss) => BgRed.Mix(Defs.Get(boss).Color.WithAlpha(1f), 0.6f);

        internal static System.Action<ArenaApp, V2, float, float, float, int, int, float> gateDraw;  // (another look in its place: Tools/Preview/ShotGateMock.cs)

        void DrawBossGate(float t)
        {
            bool preview = gateAgeOverride >= 0f;
            if (game.GateUp)
            {
                if (gateSeenAt < 0f)
                {
                    gateSeenAt = Time.time;
                    gateGoneAt = -1f;
                    gateInsideWas = 0;
                }
                gateWasAt = game.GatePos;
                if (gateGoneAt < 0f)
                {
                    gateBossWas = GateBoss;
                    gateFillWas = Mathf.Clamp01(game.GateFill);
                    if (gateFillWas > 0.9f && BeamShowing && !preview)
                        gateGoneAt = Time.time + GateGoAfter;
                }
                else if (!BeamShowing && Time.time - gateGoneAt > 2f)  // (it went, but the fight never came: open again)
                {
                    gateSeenAt = Time.time;
                    gateGoneAt = -1f;
                }
            }
            else if (gateSeenAt >= 0f && gateGoneAt < 0f && gateFillWas > 0.5f)
                gateGoneAt = Time.time;  // the fight started with no beam
            else if (gateSeenAt >= 0f && (gateGoneAt < 0f || Time.time - gateGoneAt >= GateGoTime))
                gateSeenAt = gateGoneAt = -1f;
            float go = gateGoOverride >= 0f ? gateGoOverride : gateGoneAt < 0f ? 0f : Mathf.Clamp01((Time.time - gateGoneAt) / GateGoTime);
            gcReach = 0f;
            if (gateSeenAt < 0f || go >= 1f || go > 0f && game.BossArenaUp)  // (in the boss's arena already: it was left behind in the hub)
                return;
            gateRed = BossGateInk(gateBossWas);
            gateHot = gateRed.Mix(new Rgba(1f, 0.92f, 0.75f), 0.6f);
            float open = Mathf.Clamp01((preview ? gateAgeOverride : Time.time - gateSeenAt) / GateOpenTime);
            float fill = gateGoneAt >= 0f ? 1f : gateFillWas;
            int alive = gateAliveWas, inside = alive;
            if (game.GateUp && gateGoneAt < 0f)
            {
                game.GateCount(out alive, out inside);
                gateAliveWas = alive;
                if (!preview)
                    GateSounds(alive, inside, fill);
            }
            if (go > 0f)
                inside = alive;  // (it takes them all)
            open *= 1f - Mathf.Clamp01((go - 0.72f) / 0.26f);  // what's left folds away
            float age = preview ? gateAgeOverride : Time.time - gateSeenAt;
            GcSpread(gateWasAt, Mathf.Clamp01(age / GateOpenTime), age, fill, go * GateGoTime, preview ? Mathf.Repeat(Time.time, GcHum) : Time.unscaledTime - gateHumAt + GcHum, !BeamShowing);
            DrawGateCorrupt();
            GtAim();
            if (gateDraw != null)
                gateDraw(this, gateWasAt, open, fill, go, inside, alive, t);
            else
                DrawGateHolo(gateWasAt, gateBossWas, open, fill, go, inside, alive, t);
        }

        void GateSounds(int alive, int inside, float fill)
        {
            if (inside > gateInsideWas)
                sounds.Play(Sfx.BossChime, 0.4f + 0.2f * inside / Mathf.Max(1, alive), Time.unscaledTime);  // one more in
            gateInsideWas = inside;
            if (fill < 1f && Time.unscaledTime >= gateHumAt)  // the hum: a soft low pulse every GcHum seconds while it waits, a front running out with it (GateCorrupt.cs)
            {
                gateHumAt = Time.unscaledTime + GcHum;
                sounds.Play(Sfx.BossRumble, 0.14f, Time.unscaledTime);
            }
        }

        /// The HUD (Hud.cs): for GateToastTime after the gate opens, a toast at the top saying so, unless the wave box is
        /// open on screen (its Gate tab already says it). Fades out over its last second.
        void DrawGateToast(Player me)
        {
            if (!game.GateUp || gateSeenAt < 0f || WaveBoxShown(me))
                return;
            float age = gateAgeOverride >= 0f ? gateAgeOverride : Time.time - gateSeenAt;
            if (age > GateToastTime)
                return;
            float a = Mathf.Clamp01((GateToastTime - age) / 1f) * Mathf.Clamp01(age / 0.25f);
            var ink = BossGateInk();
            var col = ink.ToColor().WithAlpha(a);
            float y = 110f;  // (near the top, clear of the minimized chip in the corner)
            var r = new Rect(W / 2f - 260f, y, 520f, 54f);
            var was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            DkHud(r, col);
            GUI.color = was;
            string boss = Defs.Get(GateBoss).Name.ToUpperInvariant();
            HudCrt(new Rect(r.x, r.y + 5f, r.width, 24f), "THE BOSS GATE IS OPEN", 22, col, TextAnchor.MiddleCenter);
            int alive, inside;
            game.GateCount(out alive, out inside);
            HudCrt(new Rect(r.x, r.y + 29f, r.width, 18f), "STAND IN IT TOGETHER TO FACE " + boss + "  ·  " + inside + " / " + alive + " IN", 14,
                new Color(1f, 1f, 1f, 0.8f * a), TextAnchor.MiddleCenter);
        }

        /// The minimap (RoomsLook.cs): a small ring in the gate's colour where it stands, pulsing.
        void DrawGateOnMap(System.Func<V2, V2> M)
        {
            if (!game.GateUp)
                return;
            V2 c = M(game.GatePos);
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            var ink = BossGateInk();
            Arc(c, 6f, 2f, ink.WithAlpha(0.6f + 0.4f * pulse), 16);
            MapRect(c.X - 2f, c.Y - 2f, 4f, 4f, ink);
        }

        /// A zoomed view (OffscreenMarkers.cs): an arrow at the edge pointing at the gate when it's off screen.
        void DrawGateMarker(V2 mid, float fade)
        {
            if (!game.GateUp)
                return;
            V2 at = ToUi(game.GatePos);
            if (OffBy(at, Game.GateR * UiWorldScale) <= 0f)
                return;
            V2 dir = (at - mid).Normalized(), tip = EdgePoint(mid, at);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            var ink = BossGateInk();
            MarkArrow(tip, dir, 19f, ink.WithAlpha(fade * pulse));
            Arc(tip - dir * 8f, 25f, 3f, ink.WithAlpha(fade * 0.6f * pulse), 24);
        }
    }
}
