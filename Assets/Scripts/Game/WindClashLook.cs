using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Wind Clash's look (Docs/WindClashRework.md; the rules: Core/WindClash.cs, its numbers: Core/WindClashMotion.cs). Drawing only.
    ///   - WgDraw (KtTrails): each move's wind in the 3D view from its FxKind.WindStep, built of Views/Models/WindClashWind.cs's pieces, at the same spots and times as the
    ///     hits; a mark on each enemy struck (WindHit). What a blow throws stays where you stood when it began (WgPlace).
    ///   - WgBlow, WgFeel: your own moves' hit-stop and shake (ClipFeel.cs).
    ///   - DrawWindStepFlat: a move as a plain outline, with Visual effects off or from above. DrawWindCatch: a shot the Thunderclap bursts (FxKind.WindCatch).
    /// The figure's moves: Views/Models/WindClashMoves.cs.
    public partial class ArenaApp
    {
        static readonly Rgba WcCore = new Rgba(0.95f, 0.99f, 1f), WcMid = new Rgba(0.56f, 0.89f, 0.95f), WcDeep = new Rgba(0.18f, 0.62f, 0.75f);
        static readonly Rgba WcShot = new Rgba(1f, 0.82f, 0.63f);

        static WindClashMotion.Move WgMoveOf(Effect fx) => WindClashMotion.Of(Mathf.RoundToInt(fx.Radius) % 100);
        static int WgOwnerOf(Effect fx) => Mathf.RoundToInt(fx.Radius) / 100;
        static float WgRate(Effect fx, WindClashMotion.Move m) => m.Len / Mathf.Max(0.05f, fx.Dur - Game.WcFxTail);

        /// How far into its own line a move is (s: WindClashMotion's times, at any fire rate), and past its end on real time.
        static float WgShown(Effect fx, WindClashMotion.Move m)
        {
            float dur = Mathf.Max(0.05f, fx.Dur - Game.WcFxTail);
            return fx.T < dur ? fx.T / dur * m.Len : m.Len + fx.T - dur;
        }

        /// The move `p` is in (or has just been in), its newest; null: none, or the parry or a plain change of stance took it back.
        Effect WgPlaying(Player p, out WindClashMotion.Move move)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.WindStep))
                if (fx.Kind == FxKind.WindStep && fx.T < fx.Dur && WgOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                    best = fx;
            move = best == null ? null : WgMoveOf(best);
            if (move == null || p.Parrying || move.To != p.WcStance && best.T > 0.12f)  // (a guest may see the move before the stance, or after)
                return null;
            return best;
        }

        // --- Where each blow began ------------------------------------------------------------------------------------------------

        struct WgSpot { public float S; public V2 At; }

        sealed class WgPlace
        {
            public float Shown = -1f;
            public readonly bool[] On = new bool[3];     // its blows, then (2) the jet under a jump
            public readonly V2[] O = new V2[3];
            public readonly float[] Aim = new float[3];
            public readonly List<WgSpot> Way = new List<WgSpot>();  // Tailwind: where you have been
        }

        readonly Dictionary<Effect, WgPlace> wgPlaces = new Dictionary<Effect, WgPlace>();
        readonly List<Effect> wgGone = new List<Effect>();

        /// When a move's jet blows you off the floor (s; -1: it doesn't).
        static float WgJetAt(WcMove m) => m == WcMove.Downburst ? 0.16f : m == WcMove.Tailwind ? 0.14f : -1f;

        void WgStep(Effect fx, WindClashMotion.Move m, Player p, WgPlace f)
        {
            float was = f.Shown, s = f.Shown = WgShown(fx, m);
            for (int i = 0; i < 3; i++)
            {
                float at = i == 2 ? WgJetAt(m.Id) : i < m.Blows.Length ? m.Blows[i].At : -1f;
                if (at < 0f || was >= at || s < at)
                    continue;
                f.On[i] = true;
                f.O[i] = p.Disp;
                f.Aim[i] = p.Aim;
            }
            if (m.Id == WcMove.Tailwind && s < 0.6f)
                f.Way.Add(new WgSpot { S = s, At = p.Disp });
            if (p.Id == game.MyId)
                WgFeel(m.Id, was, s);
        }

        /// Where you were `s` into the move.
        static V2 WgWas(List<WgSpot> way, float s)
        {
            int i = way.Count - 1;
            while (i > 0 && way[i - 1].S > s)
                i--;
            if (i == 0 || way[i].S <= s)
                return way[i].At;
            WgSpot a = way[i - 1], b = way[i];
            return a.At + (b.At - a.At) * Mathf.Clamp01((s - a.S) / Mathf.Max(0.0001f, b.S - a.S));
        }

        // --- The moves ------------------------------------------------------------------------------------------------------------

        /// KtTrails: Wind Clash's effects; `glow`: the additive pass.
        void WgDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.WindStep))
            {
                var m = fx.Kind == FxKind.WindStep ? WgMoveOf(fx) : null;
                if (m == null || fx.T >= fx.Dur)
                    continue;
                if (!wgPlaces.TryGetValue(fx, out var f))
                    wgPlaces[fx] = f = new WgPlace();
                game.Players.TryGetValue(WgOwnerOf(fx), out var p);
                bool live = p != null && !p.Downed && WgPlaying(p, out _) == fx;
                if (!glow && live)
                    WgStep(fx, m, p, f);
                if (!fxOn)
                    continue;
                wgT = WgShown(fx, m);
                WgMove(m, f, live ? p : null, (fx.Pos2 - fx.Pos).Length / Game.WcUnit, glow);
            }
            if (fxOn)
                foreach (var fx in FxOf(FxKind.WindHit))
                {
                    if (fx.Kind != FxKind.WindHit || fx.T >= fx.Dur)
                        continue;
                    int code = Mathf.RoundToInt(fx.Pos2.Y);
                    oaCol = WcMid;
                    EfBegin(fx.Pos, 26f);
                    OaHit(EfV(fx.Pos, 26f), fx.Radius, WgHitSize((WcMove)(code % Game.WcHitMore)), fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                    EfEnd();
                }
            if (!glow || wgPlaces.Count == 0)
                return;
            wgGone.Clear();
            foreach (var f in wgPlaces)
                if (f.Key.T >= f.Key.Dur || !game.Effects.Contains(f.Key))
                    wgGone.Add(f.Key);
            foreach (var fx in wgGone)
                wgPlaces.Remove(fx);
        }

        /// Going round in a Twister: the wind is all the trail it leaves (AirTrailLooks.cs).
        bool WgRides(Enemy e)
        {
            if (wgPlaces.Count == 0 || !Game.Airborne(e))
                return false;
            foreach (var k in wgPlaces)
            {
                var m = WgMoveOf(k.Key);
                if (m == null || m.Id != WcMove.Twister || !k.Value.On[0] || k.Key.T >= k.Key.Dur)
                    continue;
                float size = (k.Key.Pos2 - k.Key.Pos).Length / Game.WcUnit;
                if (e.Disp.CloserThan(k.Value.O[0] + V2.FromAngle(k.Value.Aim[0]) * (m.Blows[0].From * size), m.Blows[0].Reach * size + e.Radius))
                    return true;
            }
            return false;
        }

        static float WgHitSize(WcMove m) => m == WcMove.PointBlank ? 1.35f : m == WcMove.Thunderclap ? 1.25f : m == WcMove.Downburst ? 1.2f : m == WcMove.DragWind ? 0.85f : 1f;

        /// Blow `i`'s place, if it has begun.
        bool WgOn(WgPlace f, int i)
        {
            if (f.On[i])
                WgFrame(f.O[i], f.Aim[i]);
            return f.On[i];
        }

        /// A move's wind, `size` x the base. `p`: you're still in it (what goes round you goes with you); null: only what has left you.
        void WgMove(WindClashMotion.Move m, WgPlace f, Player p, float size, bool glow)
        {
            var b = m.Blows[0];
            switch (m.Id)
            {
                case WcMove.TwinPalms:
                    for (int i = 0; i < 2; i++)
                        if (WgOn(f, i))
                        {
                            b = m.Blows[i];
                            Vector3 palm = new Vector3(b.From, b.Side * 0.5f, 31f);
                            WgBall(palm, b.Turn, b.Reach * size - b.From, b.Half * size, b.At, b.Dur, glow);
                            WgPuff(palm, b.At, 20f, glow);
                        }
                    break;
                case WcMove.ScytheKick:
                    if (WgOn(f, 0))
                        WgBlade(b.At, b.Dur, b.From, b.Reach * size, b.Half, -1f, 22f, 7f, glow);
                    break;
                case WcMove.Updraft:
                    if (WgOn(f, 0))
                        WgGeyser(new Vector3(76f * size, 0f, 0f), b.At, 62f * size, 112f, glow);
                    break;
                case WcMove.PointBlank:
                    if (p != null)
                    {
                        WgFrame(p.Disp, p.Aim);
                        var body = CmOf(p);
                        WgGather(new Vector3((body != null ? body.Now[KtHand] : -6f) * 1.35f - 2f, 16f, 29f), 0.05f, 0.36f, glow);
                    }
                    if (WgOn(f, 0))
                    {
                        Vector3 palms = new Vector3(b.From, 0f, 30f);
                        WgRam(palms, b.Reach * size - b.From, b.Half * size, b.At, b.Dur, glow);
                        WgPuff(palms, b.At, 44f, glow);
                        WgRing(b.At, 62f, 20f, glow);
                    }
                    break;
                case WcMove.DragWind:
                    if (WgLive(f, p))
                        WgSuck(b.At, 0.24f, b.Reach * size, 28, glow);
                    break;
                case WcMove.WindWheel:
                    if (WgLive(f, p))
                        WgTurn(0.1f, 0.62f, b.Reach * size, glow);
                    break;
                case WcMove.Twister:
                    if (WgOn(f, 0))
                        WgTwister(b.From * size, size, b.At, b.At + b.Dur, glow);
                    break;
                case WcMove.Downburst:
                    if (WgOn(f, 2))
                        WgJet(WgJetAt(m.Id), 0f, glow);
                    if (WgLive(f, f.On[0] ? null : p))
                    {
                        WgFall(b.At - 0.01f, b.Reach * 0.95f * size, glow);
                        WgRing(b.At - 0.01f, b.Reach * 0.95f * size, 34f, glow);
                    }
                    break;
                case WcMove.Tailwind:
                    if (WgOn(f, 2))
                        WgJet(WgJetAt(m.Id), 1f, glow);
                    if (WgOn(f, 0) && f.Way.Count > 1)
                        WgWake(s => WgWas(f.Way, s), Mathf.Max(b.At, wgT - 0.24f), Mathf.Min(wgT, 0.44f), 1f - WgSoft(wgT, 0.44f, 0.68f), glow);
                    if (p != null)
                    {
                        WgFrame(p.Disp, p.Aim);
                        WgTurn(0.4f, 0.78f, 72f * size, glow);
                    }
                    break;
                case WcMove.Thunderclap:
                    b = m.Blows[1];
                    if (WgLive(f, p))
                        WgSuck(0.08f, 0.18f, 190f * size, 24, glow);
                    if (WgOn(f, 1))
                        WgClap(new Vector3(27f, 0f, 34f), b.At, b.Reach * size, glow);
                    break;
            }
        }

        /// What goes with you: round you while you're in the move, then round where its first blow began.
        bool WgLive(WgPlace f, Player p)
        {
            if (p == null)
                return WgOn(f, 0);
            WgFrame(p.Disp, p.Aim);
            return true;
        }

        // --- The feel -------------------------------------------------------------------------------------------------------------

        /// Your own move goes off: it shakes whether or not it hits.
        void WgFeel(WcMove m, float was, float s)
        {
            float at = m == WcMove.PointBlank ? 0.38f : m == WcMove.Twister ? 0.24f : m == WcMove.Downburst ? 0.56f : m == WcMove.Thunderclap ? 0.31f : -1f;
            if (at < 0f || was >= at || s < at)
                return;
            switch (m)
            {
                case WcMove.PointBlank: ClipBlow(0.05f, 6f); break;
                case WcMove.Twister: ClipBlow(0.03f, 4f); break;
                case WcMove.Downburst: ClipBlow(0.1f, 11f); break;
                default: ClipBlow(0.1f, 12f); break;
            }
        }

        /// FxKind.WindHit, your own: an enemy struck, the first of a blow harder than the rest.
        void WgBlow(int code)
        {
            bool first = code < Game.WcHitMore;
            switch ((WcMove)(code % Game.WcHitMore))
            {
                case WcMove.TwinPalms: ClipBlow(first ? 0.03f : 0.008f, first ? 3.5f : 1f); break;
                case WcMove.ScytheKick: ClipBlow(first ? 0.045f : 0.01f, first ? 4.5f : 1.2f); break;
                case WcMove.Updraft: ClipBlow(first ? 0.06f : 0.01f, first ? 6f : 1.5f); break;
                case WcMove.PointBlank: ClipBlow(first ? 0.08f : 0.012f, first ? 9f : 2f); break;
                case WcMove.Downburst: ClipBlow(0.006f, first ? 3f : 0.6f); break;
                case WcMove.Tailwind: ClipBlow(first ? 0.04f : 0.006f, first ? 5f : 1f); break;
                case WcMove.Thunderclap: ClipBlow(first ? 0.02f : 0.006f, first ? 4f : 1f); break;
                default: ClipBlow(first ? 0.035f : 0.008f, first ? 4f : 1.2f); break;
            }
        }

        // --- Plain, and from above ------------------------------------------------------------------------------------------------

        /// FxKind.WindStep where its wind isn't drawn (Visual effects off, or the view from above): each blow's outline, as far as it has got.
        void DrawWindStepFlat(Effect fx)
        {
            var m = WgMoveOf(fx);
            if (m == null || fxOn && Ef3D)
                return;
            game.Players.TryGetValue(WgOwnerOf(fx), out var p);
            float s = WgShown(fx, m), aim = (fx.Pos2 - fx.Pos).Angle, size = (fx.Pos2 - fx.Pos).Length / Game.WcUnit;
            V2 o = p != null ? p.Disp : fx.Pos, dir = V2.FromAngle(aim);
            foreach (var b in m.Blows)
            {
                float age = s - b.At, last = Mathf.Max(b.Dur, 0.24f);
                if (age < 0f || age > last || b.Shape == WcShape.Catch)
                    continue;
                float u = age / last, front = WindClashMotion.Front(b, age) * size, r = b.Reach * size;
                Rgba col = WcMid.WithAlpha(0.8f * (1f - u * u));
                switch (b.Shape)
                {
                    case WcShape.Ball:
                        Circle(o + V2.FromAngle(aim + b.Turn) * front, b.Half * size, col, 14);
                        break;
                    case WcShape.Blade:
                        Arc(o, front, 5f, col, 20, aim - b.Half, b.Half * 2f);
                        break;
                    case WcShape.Ram:
                    case WcShape.Dash:
                        Line(o + dir * 20f, o + dir * (b.Shape == WcShape.Dash ? r * u : front), b.Half * size, col.WithAlpha(0.5f * col.A));
                        break;
                    case WcShape.Spout:
                        Arc(o + dir * (r * 0.6f), b.Half * size * (0.6f + 0.4f * u), 4f, col, 24);
                        break;
                    case WcShape.Twister:
                        Arc(o + dir * (b.From * size), r, 3f, col, 32);
                        break;
                    case WcShape.Pull:
                        Arc(o, r * (1f - 0.7f * u), 4f, col, 32);
                        break;
                    default:
                        Arc(o, b.Shape == WcShape.Clap ? front : r * (0.7f + 0.3f * u), 4f, col, 32);
                        break;
                }
            }
        }

        static float WcHash(float x) { float s = Mathf.Sin(x * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// FxKind.WindCatch: an enemy shot caught by the Thunderclap's gathering wind spins round its player, shrinking, then bursts into a puff.
        void DrawWindCatch(Effect fx)
        {
            Player p;
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out p))
                return;
            V2 c = p.Disp, rel = fx.Pos - p.Pos;
            float tau = fx.T, a = Mathf.Atan2(rel.Y, rel.X) + 6f * tau + 7f * tau * tau, r = Mathf.Max(18f, rel.Length - 70f * tau);
            V2 at = c + V2.FromAngle(a) * r;
            float f = Mathf.Clamp01(tau / Game.WindCatchTime);
            if (f < 0.85f)
                Circle(at, 3.5f * (1f - f * 0.8f), WcShot, 10);
            if (f > 0.6f)
            {
                float q = (f - 0.6f) / 0.4f;
                for (int k = 0; k < 6; k++)
                {
                    V2 d = V2.FromAngle(k * MathX.Tau / 6f + WcHash(fx.Pos.X + k));
                    Circle(at + d * (q * 14f), 2f + q * 4f, WcCore.WithAlpha(0.5f * (1f - q)), 8);
                }
            }
        }

        /// Wind Clash's hands from above (model frame: +x your aim): both thrust out with each blow, then ease back.
        void WcHandPose(Player p, ref float rhx, ref float rhy, ref float lhx, ref float lhy)
        {
            var fx = WgPlaying(p, out var m);
            if (fx == null)
                return;
            float s = WgShown(fx, m), out_ = 0f;
            foreach (var b in m.Blows)
                if (s > b.At - 0.08f)
                    out_ = Mathf.Max(out_, 1f - Mathf.Abs(Mathf.Clamp((s - b.At) / (s < b.At ? 0.08f : 0.25f), -1f, 1f)));
            float wide = m.Stance == 1 && m.Id != WcMove.Thunderclap ? 15f : 3f;
            rhx = Mathf.Lerp(rhx, 23f, out_); rhy = Mathf.Lerp(rhy, wide, out_);
            lhx = Mathf.Lerp(lhx, 23f, out_); lhy = Mathf.Lerp(lhy, -wide, out_);
        }
    }
}
