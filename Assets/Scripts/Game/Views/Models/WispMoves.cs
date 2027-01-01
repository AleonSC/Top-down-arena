using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Wisp Lantern's wisps and its Lock-Up in the 3D view (rules: Core/WispLantern.cs, Core/LockUp.cs; what was picked: Docs/WispLanternRework.md).
    ///   - The body's five steps and the throw are SummonerMoves.cs's (its SmKit), begun as FxKind.WispStep and FxKind.LockUp come in.
    ///   - A wisp is one of its owner's companions, and circles them as MinionMoves.cs has it. Sent out (WispTick, once a frame) it goes by the newest
    ///     WispFlight, WispHaunt or WispHome for its place among them, or by a LockUp, which has them all: from where it was last drawn, after whoever
    ///     it's going for as they are on this screen. DrawMinion leaves it alone for as long (WispOut).
    ///   - DrawWisps: the wisps out and their wakes, a pop at every hit, who they're in burning, the line that draws them out, the bursts, the cage.
    /// With Visual effects off: the wisps, the cage, and plain rings on the floor. The view from above (retired) shows only the wisps round you.
    public partial class ArenaApp
    {
        static readonly Rgba WispCore = new Rgba(0.94f, 1f, 0.98f), WispHot = new Rgba(0.6f, 1f, 0.92f), WispMid = new Rgba(0.22f, 0.82f, 0.95f), WispDeep = new Rgba(0.1f, 0.3f, 0.85f);
        const float WispTrail = 0.36f, WispPopLife = 0.22f, WispBodyR = 14f;  // s; s; the size of enemy the flames are made for
        const float WispLampOut = 15f;  // from the hand to the lantern's hook

        sealed class WispAt
        {
            public Effect Now;            // what it's doing, or was
            public bool Out, In, Torn;    // away from its ring; in an enemy; drawn fast and wide
            public Vector3 At, From;
            public float Size = 1f, A, B, LastT, OutAt = -9f;  // (A, B: s into a flight that it goes through them)
            public int Foe, Foe2, Turn;   // who it goes for; which of the step's wisps it is
            public V2 Spot, Spot2;        // where they were last seen
            public readonly List<OrbWas> Path = new List<OrbWas>();
        }
        struct WispPop { public Vector3 P; public float R, T; }

        readonly Dictionary<int, WispAt> wispsOut = new Dictionary<int, WispAt>();  // by its minion's id
        readonly List<WispPop> wispPops = new List<WispPop>();
        readonly List<Minion> wispMine = new List<Minion>();
        readonly Minion wispBody = new Minion { Kind = MinionKind.Wisp, Companion = true };  // what a wisp out is drawn with

        /// Whether it's drawn here, not as a companion round its owner.
        bool WispOut(Minion m) => m.Kind == MinionKind.Wisp && !PwLone && Ef3D && wispsOut.TryGetValue(m.Id, out var w) && w.Out;

        /// The newest Lock-Up of `p`'s.
        Effect WispCageOf(Player p)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.LockUp))
                if (fx.Kind == FxKind.LockUp && (int)fx.Radius / 1000 == p.Id && fx.T < fx.Dur && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Whether `p`'s lantern is off its stick, thrown (HeldWeaponsBlender.cs).
        bool WispThrown(Player p)
        {
            if (PwLone || !Ef3D)
                return false;
            var cage = WispCageOf(p);
            return cage != null && cage.T > Game.LockUpLeaves && cage.T < Game.LockUpBack && WispSplit();
        }

        // --- Where they are ------------------------------------------------------------------------------------------------------

        /// Once a frame, before they're drawn.
        void WispTick()
        {
            wispPops.RemoveAll(q => juiceClock - q.T > WispPopLife || q.T > juiceClock);
            if (!In3D)
            {
                wispsOut.Clear();
                return;
            }
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.WispLantern)
                    continue;
                wispMine.Clear();
                foreach (var m in game.Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.Wisp)
                        wispMine.Add(m);
                wispMine.Sort((a, b) => a.Id.CompareTo(b.Id));
                var cage = WispCageOf(p);
                for (int i = 0; i < wispMine.Count; i++)
                {
                    if (!wispsOut.TryGetValue(wispMine[i].Id, out var w))
                        wispsOut[wispMine[i].Id] = w = new WispAt();
                    WispPlace(p, w, wispMine[i], i, cage);
                }
            }
            if (wispsOut.Count > 0 && juiceFrame % 60 == 0)  // (those gone for good)
            {
                wispGone.Clear();
                foreach (int id in wispsOut.Keys)
                    if (!game.Minions.ContainsKey(id))
                        wispGone.Add(id);
                foreach (int id in wispGone)
                    wispsOut.Remove(id);
            }
        }
        readonly List<int> wispGone = new List<int>();

        /// The newest thing told of wisp `rank` of `owner`'s.
        Effect WispNewest(int owner, int rank)
        {
            Effect best = null;
            for (int k = 0; k < 3; k++)
            {
                var kind = k == 0 ? FxKind.WispFlight : k == 1 ? FxKind.WispHaunt : FxKind.WispHome;
                foreach (var fx in FxOf(kind))
                {
                    if (fx.Kind != kind || best != null && fx.T >= best.T)
                        continue;
                    Game.WispUnpack(fx.Radius, out int whose, out int which, out _, out _);
                    if (whose == owner && which == rank)
                        best = fx;
                }
            }
            return best;
        }

        void WispPlace(Player p, WispAt w, Minion m, int rank, Effect cage)
        {
            Vector3 ring = Orb3(m.Disp, 15f * m.Scale);
            var now = WispNewest(p.Id, rank);
            if (cage != null && (now == null || cage.T <= now.T))
                now = cage;
            if (now != null && now != w.Now && (w.Now == null || now.T < w.Now.T))  // (one older than what it did last is over)
                WispBegins(p, w, now, rank, ring);
            bool was = w.Out;
            w.Out = w.In = w.Torn = false;
            float t = w.Now == null ? 9f : w.Now.T;
            if (w.Now != null && t < w.Now.Dur && !p.Downed)
                switch (w.Now.Kind)
                {
                    case FxKind.WispFlight: WispFly(p, w, ring, t); break;
                    case FxKind.WispHaunt: WispHaunting(p, w, t, rank); break;
                    case FxKind.WispHome: WispComesHome(p, w, ring, t, rank); break;
                    default: WispCaged(p, w, ring, t, rank); break;
                }
            w.LastT = t;
            if (w.Out)
                w.OutAt = juiceClock;
            else
            {
                w.At = ring;
                w.Size = 1f;
                if (was && juiceClock - w.OutAt > 0.5f)
                    w.Path.Clear();
            }
            w.Path.RemoveAll(q => juiceClock - q.T > WispTrail || q.T > juiceClock);
            if (w.Out || w.Path.Count > 0 && juiceClock - w.OutAt < 0.1f)
                w.Path.Add(new OrbWas { P = w.At, T = juiceClock });
        }

        void WispBegins(Player p, WispAt w, Effect fx, int rank, Vector3 ring)
        {
            w.From = w.Out ? w.At : ring;
            w.Now = fx;
            w.LastT = 0f;
            w.Turn = rank;
            if (fx.Kind == FxKind.WispHaunt)
            {
                w.Foe = Mathf.RoundToInt(fx.Pos2.X);
                w.Spot = fx.Pos;
                w.B = -1f;
            }
            else if (fx.Kind == FxKind.WispFlight)
            {
                Game.WispUnpack(fx.Radius, out int owner, out _, out int step, out bool two);
                w.Turn = 0;
                foreach (var o in FxOf(FxKind.WispFlight))  // (the step's others: they take turns at the sides)
                {
                    if (o == fx || o.Kind != FxKind.WispFlight || Mathf.Abs(o.T - fx.T) > 0.01f)
                        continue;
                    Game.WispUnpack(o.Radius, out int whose, out int which, out int at, out _);
                    Game.WispUnpack(fx.Radius, out _, out int mine, out _, out _);
                    if (whose == owner && at == step && which < mine)
                        w.Turn++;
                }
                w.Foe = WispFoeAt(fx.Pos);
                w.Foe2 = two ? WispFoeAt(fx.Pos2) : 0;
                w.Spot = fx.Pos; w.Spot2 = fx.Pos2;
                Game.WispWay(p.Disp, fx.Pos, fx.Pos2, two, step, out w.A, out w.B, out float end);
                w.A *= fx.Dur / end; w.B *= fx.Dur / end;
            }
        }

        int WispFoeAt(V2 at)
        {
            int best = 0;
            float near = 50f;
            foreach (var e in game.Enemies.Values)
                if (e.Disp.DistanceTo(at) < near)
                {
                    near = e.Disp.DistanceTo(at);
                    best = e.Id;
                }
            return best;
        }

        /// Where who it goes for is now, or was last.
        V2 WispMark(int foe, ref V2 spot)
        {
            if (foe != 0 && game.Enemies.TryGetValue(foe, out var e))
                spot = e.Disp;
            return spot;
        }

        /// From `a` to `b`, `u` of the way: `arc` up and `side` out to its right in the middle.
        static Vector3 WispBow(Vector3 a, Vector3 b, float u, float arc, float side)
        {
            V2 s = (OrbXY(b) - OrbXY(a)).Normalized().Orthogonal();
            float h = 4f * u * (1f - u);
            Vector3 r = Vector3.Lerp(a, b, u);
            return new Vector3(r.x + s.X * side * h, r.y + s.Y * side * h, Mathf.Max(1f, r.z + arc * h));
        }

        void WispPops(Vector3 p, float r)
        {
            foreach (var q in wispPops)
                if (juiceClock - q.T < 0.05f && (q.P - p).magnitude < 12f)
                    return;  // (two of them on the same one)
            wispPops.Add(new WispPop { P = p, R = r, T = juiceClock });
        }

        /// Out through them and back: Flick straight, Cross from both sides, wide.
        void WispFly(Player p, WispAt w, Vector3 ring, float t)
        {
            Game.WispUnpack(w.Now.Radius, out _, out _, out int step, out bool two);
            bool cross = step == Game.WispCross, odd = w.Turn % 2 == 1;
            Vector3 a = Orb3(WispMark(w.Foe, ref w.Spot), 20f), b = two ? Orb3(WispMark(w.Foe2, ref w.Spot2), 20f) : a;
            w.Out = true;
            w.Size = 1.1f;
            if (t < w.A)
                w.At = WispBow(w.From, a, t / w.A, cross ? 20f : 8f, cross ? (odd ? -80f : 56f) : -12f);
            else if (t < w.B)
                w.At = WispBow(a, b, (t - w.A) / (w.B - w.A), 0f, cross ? (odd ? -20f : 20f) : -10f);
            else
                w.At = WispBow(two ? b : a, ring, OrbSoft(t, w.B, w.Now.Dur), cross ? 22f : 14f, cross && !odd ? -60f : 70f);
            for (int k = 0; k < (two ? 2 : 1); k++)
            {
                float hit = k == 0 ? w.A : w.B;
                if (w.LastT >= hit || t < hit || (k == 0 ? w.Foe : w.Foe2) == 0)
                    continue;
                WispPops(new Vector3(k == 0 ? a.x : b.x, k == 0 ? a.y : b.y, 22f), 24f);
                if (k == 0 && p.Id == game.MyId)
                    OrbBlow(cross ? 0.04f : 0.03f, cross ? 3f : 2f);  // ClipFeel.cs
            }
        }

        /// How big an enemy is beside the one the flames are made for.
        float WispFoeSize(int foe) => game.Enemies.TryGetValue(foe, out var e) ? Mathf.Clamp(e.Radius / WispBodyR, 1f, 3f) : 1f;

        /// Into an enemy, and burning over it.
        void WispHaunting(Player p, WispAt w, float t, int rank)
        {
            float way = Mathf.Max(0.01f, w.Now.Pos2.Y), big = WispFoeSize(w.Foe);
            V2 at = WispMark(w.Foe, ref w.Spot);
            float lift = game.Enemies.TryGetValue(w.Foe, out var e) ? Game.AirHeight(e) : 0f;
            Vector3 into = Orb3(at, 20f + lift);
            w.Out = true;
            if (t < way)
            {
                w.At = WispBow(w.From, into, t / way, 16f, rank % 3 == 0 ? -14f : rank % 3 == 1 ? 30f : -34f);
                w.Size = 1.1f;
                return;
            }
            float k = t - way;
            w.In = true;
            w.At = Vector3.Lerp(into, Orb3(at, 38f * big + lift + 3f * Mathf.Sin(juiceClock * 7f + rank)), OrbSoft(k, 0f, 0.14f));
            w.Size = Mathf.Lerp(0.85f, 1.5f, WispDrawn(p)) * (0.4f + 0.6f * OrbSoft(k, 0.02f, 0.16f));
            if (w.LastT >= way)
                return;
            WispPops(Orb3(at, 22f + lift), 26f);
            if (p.Id == game.MyId && !WispHop(w.Now))
                OrbBlow(0.03f, 2.5f);
        }

        static bool WispHop(Effect fx)
        {
            Game.WispUnpack(fx.Radius, out _, out _, out _, out bool hop);
            return hop;
        }

        /// Tear out: how far the lantern has drawn them out, 0-1.
        float WispDrawn(Player p)
        {
            var step = CmFx(FxKind.WispStep, p, 0);
            return step == null || (int)step.Pos2.Y != Game.WispTearOut ? 0f : OrbSoft(step.T * step.Radius, 0.03f, 0.37f);
        }

        /// Home: torn out of them over the lantern, or just back.
        void WispComesHome(Player p, WispAt w, Vector3 ring, float t, int rank)
        {
            Game.WispUnpack(w.Now.Radius, out _, out _, out _, out bool torn);
            float d = w.Now.Dur;
            w.Out = true;
            if (!torn)
            {
                w.At = WispBow(w.From, ring, OrbSoft(t, 0f, d), 18f, rank % 2 == 0 ? 30f : -30f);
                w.Size = 1.1f;
                return;
            }
            float u = 1f - OrbLin(t, 0f, d * 0.42f);
            u = 1f - u * u;
            float b = OrbSoft(t, d * 0.38f, d);
            Vector3 rip = new Vector3(w.From.x, w.From.y, Mathf.Max(46f, w.From.z)), over = Orb3(p.Disp + new V2(0f, 10f), 52f);
            w.Torn = true;
            w.At = Vector3.Lerp(Vector3.Lerp(rip, over, u), ring, b) + new Vector3(0f, (rank % 3 - 1) * 26f * Mathf.Sin(MathX.Pi * u), 18f * Mathf.Sin(MathX.Pi * u));
            w.Size = Mathf.Lerp(1.9f, 1.1f, OrbSoft(t, 0.05f, 0.43f));
            if (w.LastT < d * 0.38f && t >= d * 0.38f)
                WispPops(WispLamp(p), 20f);
        }

        /// Lock-Up: into the cage as it drops, round and round in it, and sprung out as it blows.
        void WispCaged(Player p, WispAt w, Vector3 ring, float t, int rank)
        {
            float late = 0.03f * Mathf.Min(rank, 5), a = 10f * (t - Game.LockUpFall) + rank * MathX.Tau / Mathf.Max(3, wispMine.Count);
            float on = OrbSoft(t, Game.LockUpPull + late, 0.78f + late), off = OrbSoft(t, Game.LockUpBlow + late, 2.1f + late);
            w.Out = off < 1f;
            if (!w.Out)
                return;
            float r = 46f * (w.Now.Radius % 1000f) / Game.LockUpRadius;
            Vector3 cage = Orb3(w.Now.Pos + V2.FromAngle(a) * r, 34f + 14f * Mathf.Sin(a * 0.7f + rank));
            w.At = Vector3.Lerp(Vector3.Lerp(w.From, ring, OrbSoft(t, 0f, 0.35f)), cage, on) + new Vector3(0f, 0f, 44f * Mathf.Sin(MathX.Pi * on));
            w.At = Vector3.Lerp(w.At, ring, off) + new Vector3(0f, 0f, 60f * Mathf.Sin(MathX.Pi * off));
            w.Size = 1.2f;
        }

        // --- How your own feels --------------------------------------------------------------------------------------------------

        /// Juice's new-effects pass (EffectFeel); each wisp's own hits: WispFly, WispHaunting.
        void WispFeel(Effect fx, Player me)
        {
            bool tear = fx.Kind == FxKind.WispTear, blast = fx.Kind == FxKind.LockUpBlast;
            if (me == null || !tear && !blast && fx.Kind != FxKind.LockUpShut || tear && fx.Pos2.Y < 0.5f)
                return;
            if ((int)fx.Pos2.X == game.MyId)
                OrbBlow(tear ? 0.09f : blast ? 0.07f : 0.06f, tear ? 8f : blast ? 10f : 9f);
            else if (trauma < 0.3f && me.Pos.DistanceTo(fx.Pos) < 500f)
                Shake(blast ? 0.12f : 0.06f);
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Wisp Lanterns'.
        void DrawWisps(float t)
        {
            if (!Ef3D)
                return;
            foreach (var fx in FxOf(FxKind.LockUp))
                if (fx.Kind == FxKind.LockUp && fx.T < fx.Dur)
                    WispCage(fx);
            wispDone.Clear();
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon == null || p.Weapon.Id != WeaponId.WispLantern || p.Downed)
                    continue;
                float drawn = WispDrawn(p);
                foreach (var m in game.Minions.Values)
                {
                    if (m.Owner != p.Id || m.Kind != MinionKind.Wisp || !wispsOut.TryGetValue(m.Id, out var w))
                        continue;
                    if (w.In && fxOn)
                    {
                        if (wispDone.Add(w.Foe))
                            WispBurning(w, drawn);
                        if (drawn > 0f)
                            WispSoul(WispLamp(p), w, drawn, m.Id);
                    }
                    if (fxOn && !w.In && w.Path.Count > 2)
                        WispWake(w, w.Torn ? 0.24f : 0.17f, w.Torn ? 30f : 15f);
                    if (w.Out && p.VanishT <= 0f)
                        WispDraw(m, w);
                }
                if (drawn > 0f && fxOn)
                {
                    Vector3 lamp = WispLamp(p);
                    EfPuff(OrbXY(lamp), lamp.z, 13f + 7f * drawn, WispHot.WithAlpha(0.5f * drawn));
                    WispGlow(OrbXY(lamp), 74f, 0.45f * drawn);
                }
            }
            if (fxOn)
                foreach (var q in wispPops)
                    WispPopped(q.P, q.R, juiceClock - q.T);
            foreach (var fx in FxOf(FxKind.WispTear))
                WispBurst(fx.Pos, fx.Radius, fx.T, 31 + (int)fx.Pos.X % 50, 0f);
            foreach (var fx in FxOf(FxKind.LockUpBlast))
                WispBurst(fx.Pos, fx.Radius, fx.T, 81, 210f);
        }
        readonly HashSet<int> wispDone = new HashSet<int>();

        void WispDraw(Minion m, WispAt w)
        {
            if (w.Size < 0.05f)
                return;
            var b = wispBody;
            b.Id = m.Id; b.Owner = m.Owner; b.T = m.T; b.Scale = w.Size * m.Scale;
            b.Pos = b.Disp = OrbXY(w.At);
            WispGlow(b.Disp, 26f * Mathf.Min(b.Scale, 2f), 0.3f);
            MsMinion(b, game.AnimT, 1f, 1f, w.At.z - 15f * b.Scale);
        }

        /// An enemy with a wisp in it: alight from inside.
        void WispBurning(WispAt w, float drawn)
        {
            float k = w.Now.T - w.Now.Pos2.Y, a = OrbLin(k, 0f, 0.1f), t = juiceClock, big = WispFoeSize(w.Foe), p = 0.5f + 0.5f * Mathf.Sin(t * 25f + w.Foe);
            float lift = game.Enemies.TryGetValue(w.Foe, out var e) ? Game.AirHeight(e) : 0f;
            V2 at = w.Spot;
            WispGlow(at, (40f + 22f * drawn) * big, (0.5f + 0.2f * p) * a);
            EfPuff(at, 20f * big + lift, (19f + 6f * p + 8f * drawn) * big, WispMid.WithAlpha((0.42f + 0.2f * drawn) * a));
            int n = FxCalm ? 4 : 7;
            for (int j = 0; j < n; j++)
            {
                V2 o = V2.FromAngle(j * MathX.Tau / n + t * 1.3f) * ((15f + 3f * drawn) * big);
                EfFlame(at + o, 2f + lift, 11f * big, (26f + 9f * OrbRnd(j + w.Foe * 9) + 16f * drawn) * a * big, WispHot.WithAlpha(0.85f * a), WispDeep.WithAlpha(0.8f * a), t, j + w.Foe * 3.1f);
            }
        }

        /// Tear out: a soul on the line from the lantern to who it's in.
        void WispSoul(Vector3 lamp, WispAt w, float drawn, int seed)
        {
            float t = juiceClock, lift = game.Enemies.TryGetValue(w.Foe, out var foe) ? Game.AirHeight(foe) : 0f;
            Vector3 q = lamp, e = Orb3(w.Spot, 26f + lift);
            V2 side = (OrbXY(e) - OrbXY(lamp)).Normalized().Orthogonal();
            for (int j = 1; j <= 14; j++)
            {
                float u = j / 14f, wave = 7f * drawn * Mathf.Sin(u * 15f - t * 30f + seed) * Mathf.Sin(u * MathX.Pi);
                Vector3 n = Vector3.Lerp(lamp, e, u) + new Vector3(side.X * wave, side.Y * wave, 14f * Mathf.Sin(u * MathX.Pi));
                WispRay(q, n, 1.6f + 1.6f * drawn, drawn);
                q = n;
            }
            for (int j = 0; j < 4; j++)
            {
                float u = 1f - MathX.Fmod(t * 2.6f + j * 0.25f, 1f);
                WispMote(Vector3.Lerp(lamp, e, u) + new Vector3(0f, 0f, 14f * Mathf.Sin(u * MathX.Pi)), 3f, drawn);
            }
        }

        /// The middle of `p`'s lantern; `tip`: where it hangs from.
        Vector3 WispLamp(Player p) => WispTip(p) - new Vector3(0f, 0f, 7f);
        Vector3 WispTip(Player p)
        {
            if (!SmOn(p))
                return OrbBy(p, 28f, 12f, 33f);
            var v = SmBodyOf(p).K.Now;
            return KtAt(v, p.Disp, p.Aim, HeroUnit(p), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * WispLampOut);
        }

        // --- Lock-Up's cage ------------------------------------------------------------------------------------------------------

        /// The lantern thrown over them, grown, dropped, and back (`fx` a LockUp).
        void WispCage(Effect fx)
        {
            const float fall = Game.LockUpFall, blow = Game.LockUpBlow, big0 = 14.5f, flat = 0.56f;
            float t = fx.T, R = fx.Radius % 1000f, wide = R / Game.LockUpRadius, big = big0 * wide, high = 14.9f * big * flat;
            V2 c = fx.Pos;
            bool here = game.Players.TryGetValue((int)fx.Radius / 1000, out var p) && !p.Downed;
            Vector3 tip = here ? WispTip(p) : Orb3(fx.Pos2, 34f);
            float trapped = OrbLin(t, fall, fall + 0.1f) * (1f - OrbLin(t, blow, blow + 0.06f));
            if (t > 0.3f && t < fall || !fxOn && trapped > 0f)
            {
                float k = OrbLin(t, 0.3f, fall);
                EfBegin(c);
                EfDown();
                Circle(c, R, new Rgba(0f, 0.03f, 0.1f, 0.5f * k), 44);  // its shadow coming down
                Arc(c, R, 2.4f, WispHot.WithAlpha(0.9f), 52);
                EfUp();
                EfEnd();
            }
            if (trapped > 0f && fxOn)
            {
                float fill = OrbSoft(t, 0.7f, 1.45f);
                EfBegin(c);
                EfDown();
                FanGradient(c, R * 0.97f, WispHot.WithAlpha((0.35f + 0.4f * fill) * trapped), WispDeep.WithAlpha(0.3f * trapped), 40);
                EfUp();
                EfEnd();
                int fires = FxCalm ? 8 : 16;
                for (int i = 0; i < fires; i++)
                    WispFire(c + V2.FromAngle(i * 2.4f) * (R * 0.8f * Mathf.Sqrt((i + 0.5f) / fires)), 19f, (26f + 44f * fill) * (0.7f + 0.5f * OrbRnd(i)), trapped * OrbLin(t, 0.7f, 0.85f), t + i * 0.4f, i);
                EfPuff(c, 46f, 56f * wide, WispMid.WithAlpha((0.12f + 0.3f * fill) * trapped));
            }
            if (t > Game.LockUpLeaves && t < Game.LockUpBack && WispSplit())
            {
                float fly = OrbEase(t, Game.LockUpLeaves, 0.46f), down = OrbLin(t, 0.46f, fall), back = OrbSoft(t, blow, Game.LockUpBack - 0.02f), rattle = FxCalm ? 0f : trapped * (1.2f + 2.4f * OrbLin(t, 1f, blow)), size, tall;
                Vector3 top;
                down *= down;
                if (t < fall)
                {
                    top = Vector3.Lerp(tip, Orb3(c, 200f), fly);
                    top.z = Mathf.Lerp(top.z + 20f * Mathf.Sin(MathX.Pi * fly), high, down);
                    size = Mathf.Lerp(1.2f, 6f * wide, fly) + (big - 6f * wide) * OrbSoft(t, 0.44f, 0.6f);
                    tall = Mathf.Lerp(1f, flat, down);
                }
                else
                {
                    float sq = 1f - 0.16f * Mathf.Sin(MathX.Pi * OrbLin(t, fall, fall + 0.16f));
                    top = Vector3.Lerp(Orb3(c, high * sq), tip, back);
                    top.z += 70f * Mathf.Sin(MathX.Pi * back);
                    size = Mathf.Lerp(big, 1.2f, OrbEase(t, blow, 1.78f));
                    tall = Mathf.Lerp(flat * sq, 1f, back);
                }
                V2 at = OrbXY(top);
                WispLampAt((int)fx.Radius / 1000, at, top, new Vector3(0.02f * rattle * Mathf.Sin(t * 41f), 0.02f * rattle * Mathf.Cos(t * 37f), 1f), size, t < fall ? 6f * (1f - fly) : back * 9f, t < 0.5f || back > 0.4f ? 1.3f : 0f, tall);
                if (t < fall || back > 0f)
                    WispGlow(at, 40f + 5f * size, 0.4f);
            }
            float l = t - fall;
            if (l > 0f && l < 0.5f && fxOn)
            {
                float k = l / 0.5f, e = OrbEase(k, 0f, 1f);
                EfWave(c, R * 0.97f + 60f * e, 34f * (1f - k), WispHot.WithAlpha(0.85f * (1f - k)), 48);
                for (int i = 0; i < 16; i++)
                    EfPuff(c + V2.FromAngle(i * MathX.Tau / 16f) * (R + 2f + 46f * e), 7f + 10f * k, 13f * (1f - 0.4f * k), new Rgba(0.6f, 0.68f, 0.78f, 0.5f * (1f - k)));  // dust
            }
        }

        /// WeaponsSummoner's lantern in two, by whole pieces: what hangs (WispLamp, its hook at 0) and the stick (WispStick).
        static bool WispSplit()
        {
            var model = BmModel.Get("WeaponsSummoner");
            return model != null && model.Cut("WispLantern", "WispLamp", "WispStick", new Vector3(WispLampOut, 0f, 0.4f), low => low.x > 13.5f || low.x > 9.3f && low.z < -3f);
        }

        /// The lantern by itself, its top at `top`, hanging along -`up`; `tall`: its height for its width; `fire`: how big its flame is.
        void WispLampAt(int id, V2 stand, Vector3 top, Vector3 up, float size, float turn, float fire, float tall)
        {
            if (!PvModelBegin(stand))
                return;
            MsBegin(stand, 0f, 1f, WispHot, Mathf.Max(20f, 15f * size));
            Vector3 d = top - new Vector3(stand.X, stand.Y, 0f), at = WispIn3(d), z = WispIn3(up).normalized, x = Vector3.Cross(Mathf.Abs(z.y) < 0.9f ? Vector3.up : Vector3.right, z).normalized, y = Vector3.Cross(z, x);
            bmM = BmModel.Get("WeaponsSummoner"); bmLv = BmLevel; bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            Vector3 x1 = x * c + y * s, y1 = y * c - x * s;
            BmHang("WispLamp", new BmBone { O = at, X = x1, Y = y1, Z = z * tall }, 0f, size);
            if (fire > 0f)
                BmHang("WispFlame", new BmBone { O = at - z * (7.8f * size * tall), X = x1, Y = y1, Z = z * tall }, 0f, size * fire);
            MsEnd(9200 + id, 0f, 0);
            PvModelEnd();
        }
        Vector3 WispIn3(Vector3 v) => V3(v.x * mDir.X + v.y * mDir.Y, v.x * mSide.X + v.y * mSide.Y, v.z);

        // --- Pieces --------------------------------------------------------------------------------------------------------------

        void WispGlow(V2 c, float r, float a)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, r, WispMid.WithAlpha(a), WispMid.WithAlpha(0f), 32);
            EfUp();
            EfEnd();
        }

        void WispMote(Vector3 p, float s, float a)
        {
            if (a <= 0f || s < 0.2f)
                return;
            p.z = Mathf.Max(1f, p.z);
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = OrbFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f);
                EfStick(p - d, p + d, s * 0.7f, s * 0.7f, WispCore.WithAlpha(a), WispHot.WithAlpha(a));
            }
        }

        void WispRay(Vector3 a, Vector3 b, float w, float al)
        {
            EfStick(a, b, w * 2.6f, w * 2.6f, WispDeep.WithAlpha(0.35f * al), WispDeep.WithAlpha(0.35f * al));
            EfStick(a, b, w, w, WispHot.WithAlpha(0.95f * al), WispHot.WithAlpha(0.95f * al));
            EfStick(a, b, w * 0.4f, w * 0.4f, Rgba.White.WithAlpha(al), Rgba.White.WithAlpha(al));
        }

        /// Ghost fire standing on the floor: a few tongues, hot at the foot.
        void WispFire(V2 at, float w, float h, float a, float t, int seed)
        {
            if (a <= 0.02f)
                return;
            for (int i = 0; i < 3; i++)
            {
                bool mid = i == 1;
                EfFlame(at + new V2((i - 1) * w * 0.36f, (mid ? 1f : -1f) * w * 0.08f), 0.5f, w * (mid ? 0.8f : 0.55f), h * (mid ? 1f : 0.66f), (mid ? WispCore : WispHot).WithAlpha(0.9f * a), WispDeep.WithAlpha(0.9f * a), t, seed + i * 1.7f);
            }
        }

        /// Where it was `back` s ago.
        static Vector3 WispWas(WispAt w, float now, float back)
        {
            float at = now - back;
            for (int i = w.Path.Count - 1; i > 0; i--)
                if (at >= w.Path[i - 1].T)
                    return Vector3.Lerp(w.Path[i - 1].P, w.Path[i].P, OrbLin(at, w.Path[i - 1].T, w.Path[i].T));
            return w.Path[0].P;
        }

        const int WakeBits = 18;
        readonly Vector3[] wakeAt = new Vector3[WakeBits + 1];
        readonly float[] wakeHot = new float[WakeBits + 1];

        /// Its wake: fire torn off it, `len` s of where it's been; only while it's fast.
        void WispWake(WispAt w, float len, float wide)
        {
            int m = WakeBits;
            for (int i = 0; i <= WakeBits; i++)
            {
                wakeAt[i] = WispWas(w, juiceClock, len * i / WakeBits);
                if (i > 0 && (wakeAt[i] - wakeAt[i - 1]).magnitude > 140f)
                {
                    m = i - 1;
                    break;
                }
            }
            if (m < 2)
                return;
            for (int i = 0; i <= m; i++)
            {
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(m, i + 1);
                float gone = (wakeAt[i1] - wakeAt[i0]).magnitude / (i1 - i0);
                wakeHot[i] = Mathf.Clamp01(gone / (len / WakeBits) / 420f - 0.3f) * (1f - i / (float)m);
            }
            for (int lay = 0; lay < 2; lay++)
            {
                float a = lay == 0 ? 0.55f : 0.95f, fat = wide * (lay == 0 ? 0.5f : 0.21f);
                Rgba c = lay == 0 ? WispMid : WispCore;
                for (int i = 0; i < m; i++)
                {
                    if (wakeHot[i] <= 0.01f || (wakeAt[i] - wakeAt[i + 1]).magnitude < 0.3f)
                        continue;
                    EfSolidAt(OrbXY((wakeAt[i] + wakeAt[i + 1]) * 0.5f));
                    EfStroke(EfCam(wakeAt[i]), EfCam(wakeAt[i + 1]), WakeAcross(i, m) * (fat * (1f - i / (float)m)), WakeAcross(i + 1, m) * (fat * (1f - (i + 1f) / m)), c.WithAlpha(a * wakeHot[i]), c.WithAlpha(a * wakeHot[i + 1]));
                    EfSolidDone();
                }
            }
            if (wakeHot[0] <= 0.01f || FxCalm)
                return;
            for (int i = 0; i < 9; i++)  // what it sheds
            {
                float u = OrbRnd(i + 70), back = WispTrail * 0.94f * u;
                if (juiceClock - back < w.Path[0].T)
                    continue;
                V2 d = V2.FromAngle(OrbRnd(i + 20) * MathX.Tau);
                WispMote(WispWas(w, juiceClock, back) + new Vector3(d.X, d.Y, OrbRnd(i) + 0.3f) * (4f + 18f * u), 2.1f * (1f - u), 1f - u);
            }
        }
        /// (Shared by the two pieces that meet there, or the ribbon breaks at every joint.)
        Vector3 WakeAcross(int i, int m) => EfAcross(wakeAt[Mathf.Max(0, i - 1)] - wakeAt[Mathf.Min(m, i + 1)]);

        /// What one does to an enemy it goes through, or into.
        void WispPopped(Vector3 p, float r, float age)
        {
            if (age < 0f || age > WispPopLife)
                return;
            float k = age / WispPopLife, e = OrbEase(k, 0f, 1f);
            EfPuff(OrbXY(p), p.z, r * 0.9f * (1f - k), WispHot.WithAlpha(0.95f));
            OrbHoop(p, r * (0.5f + 1.3f * e), 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - k) + 0.4f, WispHot.WithAlpha(1f - k), 20);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 9f + p.x);
                EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * e)), 3f * (1f - k), 0.4f, WispCore.WithAlpha(1f - k), WispMid.WithAlpha(1f - k));
            }
        }

        /// Ghost fire going off on the floor; `pillar`: how high it stands in the middle.
        void WispBurst(V2 at, float R, float age, int seed, float pillar)
        {
            if (age < 0f || age > Game.WispTearTime)
                return;
            float e = OrbEase(age, 0f, 0.32f), k = OrbLin(age, 0f, 0.42f), f = 1f - OrbLin(age, 0.1f, Game.WispTearTime);
            EfBegin(at);
            EfDown();
            if (fxOn)
                FanGradient(at, R, WispHot.WithAlpha(0.7f * f), WispDeep.WithAlpha(0.14f * f), 40);
            if (k < 1f)
                Arc(at, R * e, 6f * (1f - k) + 1.5f, WispCore.WithAlpha(1f - k), 56);
            Arc(at, R, 2f, WispMid.WithAlpha(0.8f * f), 56);
            EfUp();
            if (fxOn && k < 1f)
            {
                EfWave(at, R * e, 46f * (1f - k) + 5f, WispHot.WithAlpha(0.85f * (1f - k)), 52);
                EfWave(at, R * 0.62f * e, 70f * (1f - k), WispMid.WithAlpha(0.7f * (1f - k)), 44);
            }
            EfEnd();
            if (!fxOn)
                return;
            if (age < 0.22f)
            {
                float q = age / 0.22f, o = OrbEase(q, 0f, 1f);
                EfDome(at, R * (0.35f + 0.6f * o), R * (0.3f + 0.45f * o), WispHot.WithAlpha(0.6f * (1f - q)));
                EfPuff(at, 20f, R * 0.5f * (0.6f + 0.6f * q), WispCore.WithAlpha(0.95f * (1f - q)));
            }
            int fires = FxCalm ? 6 : 12, sparks = FxCalm ? 8 : 24;
            for (int i = 0; i < fires; i++)
            {
                float an = (i + 0.6f * OrbRnd(i + seed)) * MathX.Tau / fires, far = R * (0.3f + 0.6f * OrbRnd(i + seed + 40)) * (0.5f + 0.5f * e);
                WispFire(at + V2.FromAngle(an) * far, 15f + 9f * OrbRnd(i + seed + 9), (40f + 34f * OrbRnd(i + seed + 60)) * (1f - 0.5f * k), f * f * OrbLin(age, 0f, 0.05f), age + i, seed + i);
            }
            for (int i = 0; i < 14 && k < 1f; i++)  // spikes of light thrown out
            {
                float an = (i + 0.7f * OrbRnd(i + seed)) * MathX.Tau / 14f, up = 0.15f + 0.75f * OrbRnd(i + seed + 40), far = R * (0.75f + 0.5f * OrbRnd(i + seed + 80));
                V2 d = V2.FromAngle(an);
                float u0 = e * (0.2f + 0.75f * k);
                EfStick(Orb3(at + d * (far * u0), 12f + far * 0.55f * up * u0), Orb3(at + d * (far * e), 12f + far * 0.55f * up * e), 5f * (1f - k), 0.6f, WispCore.WithAlpha(1f - k), WispMid.WithAlpha(0.8f * (1f - k)));
            }
            for (int i = 0; i < sparks; i++)
            {
                float an = OrbRnd(i + seed + 9) * MathX.Tau, sp = R * (0.5f + 1.1f * OrbRnd(i + seed + 31)), life = 0.45f + 0.5f * OrbRnd(i + seed + 57);
                if (age > life)
                    continue;
                float u = age / life;
                WispMote(Orb3(at + V2.FromAngle(an) * (sp * (1f - (1f - u) * (1f - u))), 14f + 90f * OrbRnd(i + seed + 77) * u * (1.5f - u)), 2.8f * (1f - 0.6f * u), 1f - u);
            }
            if (pillar <= 0f || age >= 0.6f)
                return;
            float on = 1f - OrbLin(age, 0.08f, 0.6f);
            for (int j = -2; j <= 2; j++)
                EfFlame(at + new V2(j * R * 0.16f, 0f), 1f, R * 0.5f * on, pillar * (1f - 0.18f * Mathf.Abs(j)) * on, WispCore.WithAlpha(0.85f * on), WispDeep.WithAlpha(0.8f * on), age, (j + 2) * 2.2f);
        }
    }
}
