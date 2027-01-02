using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Vein Tithe in the 3D view: the Open Heart (Docs/VeinTitheRework.md; its rules: Core/Abilities/Hemomancer/VeinTithe.cs; his body: HmMove.Tithe, HmHold.Tithe and
    /// HmMove.TitheCrush, HemoClips.cs).
    ///   cast    his chest is torn open (OhTear), his own heart rises out of it and hangs huge over him on three cords.
    ///   held    an artery with a barb on it shoots out of the heart into each enemy (OhArtery) and jerks it towards him on every beat (OhCarry); a pulse of light runs out.
    ///   ending  the heart comes down between his hands and is crushed (FxKind.TitheCrush); the burst swells along the arteries and out of everyone (FxKind.TitheBurst).
    ///   one that dies, or all of them if he goes down: the artery is drawn back into the heart.
    /// All of it follows what's replicated (Player.TitheClock, Tithed, UltT); what each screen keeps for itself is only when it saw each of them taken and let go (OhHeart).
    public partial class ArenaApp
    {
        static readonly Rgba OhVessel = new Rgba(0.46f, 0.02f, 0.065f), OhDark = new Rgba(0.22f, 0.01f, 0.035f), OhEdge = new Rgba(0.8f, 0.07f, 0.13f);

        const float OhTear = 0.44f;  // when his chest gives (HmMove.Tithe)
        const float OhLinger = 0.6f;  // how long what's left of it is drawn once it's over

        /// An artery and who's on it.
        sealed class OhVein
        {
            public int Foe, Seed;
            public float From, Hit;     // when it left the heart and when it strikes (by the heart's clock)
            public V2 At;               // the enemy, where it was last seen
            public float R, Lift, Wait;  // ... Wait: how long after the crush it bursts
            public bool Heavy, Boss;
            public float Free = -1f;    // since it let go by itself
        }

        sealed class OhHeart
        {
            public int Owner;
            public float Clock = -9f, T, End = -1f, Over = -1f;  // last frame; since the cast; since he began to pull it down; since it was over
            public bool Crushed;                                 // ... by being crushed (not just let go)
            public Vector3 Mid;                                  // its middle, and how big it is a lobe
            public float Size;
            public int Taken;
            public float Thin = 1f;                              // how thick its arteries are: the more, the thinner, so he and the fight are still seen through them
            public readonly List<OhVein> Veins = new List<OhVein>();
        }
        readonly List<OhHeart> ohHearts = new List<OhHeart>();
        int ohPose;
        bool OhOn => In3D && msOn;  // (MsThings, before the frame is drawn)

        // --- Time ------------------------------------------------------------------------------------------------------------------

        static float OhL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float OhS(float t, float a, float b) { float u = OhL(t, a, b); return u * u * (3f - 2f * u); }
        static float OhOut(float t, float a, float b) => KnUp(OhL(t, a, b));

        /// Since its last beat (a long time before the first, and once he pulls it down).
        static float OhSinceBeat(OhHeart h)
        {
            int n = Game.TitheBeats(h.T);
            return n == 0 || h.End >= 0f || h.Over >= 0f ? 9f : h.T - Game.TitheBeatFrom - Game.TitheBeat * (n - 1);
        }
        static float OhBeat(OhHeart h) => Mathf.Exp(-6f * OhSinceBeat(h));

        /// UpdateJuice, once the poses are in: each heart's clock and its arteries, the shake of it, and who it holds jerked towards him.
        void OhCarry()
        {
            float now = KtClock;
            if (OhOn)
                foreach (var p in game.Players.Values)
                    if (Game.TitheActive(p) && !p.Downed && !ohHearts.Exists(x => x.Owner == p.Id && x.Over < 0f))
                        ohHearts.Add(new OhHeart { Owner = p.Id, Clock = now, T = p.TitheClock });
            for (int i = ohHearts.Count - 1; i >= 0; i--)
            {
                var h = ohHearts[i];
                float dt = now - h.Clock;
                h.Clock = now;
                if (!OhOn || dt < 0f || dt > 1f || h.Over > OhLinger || !game.Players.TryGetValue(h.Owner, out var p))
                {
                    ohHearts.RemoveAt(i);
                    continue;
                }
                OhStep(h, p, dt);
                OhPlace(h, p);
                foreach (var v in h.Veins)
                    OhJerk(h, v, p);
            }
        }

        void OhStep(OhHeart h, Player p, float dt)
        {
            bool mine = p.Id == game.MyId;
            float was = h.T;
            h.T += dt;
            if (h.Over >= 0f)
                h.Over += dt;
            else if (!Game.TitheActive(p) || p.Downed)
            {
                h.Over = 0f;
                h.Crushed = h.End > Game.TitheCrush * 0.5f && !p.Downed;
                if (h.Crushed)
                    OhShake(mine, 18f, 0.12f, 0.3f);
            }
            else
            {
                if (Mathf.Abs(h.T - p.TitheClock) > 0.12f)
                    h.T = p.TitheClock;
                h.End = !Game.TitheEnding(p) ? -1f : h.End < 0f ? 0f : h.End + dt;
                foreach (int id in p.Tithed)
                {
                    if (h.Veins.Exists(x => x.Foe == id && x.Free < 0f) || !game.Enemies.TryGetValue(id, out var e))
                        continue;
                    float since = h.T < Game.TitheOut ? 0f : h.T;
                    h.Veins.Add(new OhVein { Foe = id, Seed = h.Taken++, From = Mathf.Max(since, Game.TitheOut), Hit = Game.TitheStrikeAt(since, e.Disp.DistanceTo(p.Disp)), At = e.Disp, R = e.Radius, Heavy = e.Def.Heavy || e.Def.IsBoss, Boss = e.Def.IsBoss });
                }
                if (was < OhTear && h.T >= OhTear)
                    OhShake(mine, 9f, 0.06f, 0.22f);
                if (was < Game.TitheOut && h.T >= Game.TitheOut)
                    OhShake(mine, 7f, 0.03f, 0.22f);
                if (Game.TitheBeats(h.T) > Game.TitheBeats(was) && h.End < 0f)
                    OhShake(mine, 2.5f, 0f, 0.2f);
            }
            h.Thin = Mathf.MoveTowards(h.Thin, Mathf.Clamp(Mathf.Sqrt(9f / Mathf.Max(1, h.Veins.Count)), 0.42f, 1f), dt * (h.T < Game.TitheOut ? 9f : 1f));
            for (int k = h.Veins.Count - 1; k >= 0; k--)
            {
                var v = h.Veins[k];
                if (game.Enemies.TryGetValue(v.Foe, out var e) && e.Hp > 0f && v.Free < 0f)
                {
                    v.At = e.Disp;
                    v.Lift = LiftOf(e);
                }
                if (h.Over < 0f)
                {
                    v.Wait = Game.TitheBurstAfter(v.At.DistanceTo(p.Disp));
                    if (v.Free < 0f && !p.Tithed.Contains(v.Foe))
                        v.Free = 0f;
                    else if (was < v.Hit && h.T >= v.Hit && v.Seed == 0)
                        OhShake(mine, 4f, 0.015f, 0.2f);
                }
                if (v.Free >= 0f && (v.Free += dt) > 0.3f)
                    h.Veins.RemoveAt(k);
            }
        }

        /// The picture shakes for the one whose heart it is, and a little for the rest.
        void OhShake(bool mine, float px, float hold, float life)
        {
            if (mine)
                ClipBlow(hold, px, life);
            else
                Rattle(px * 0.35f, life);
        }

        /// Where the heart is: out of his chest, over him, down between his hands.
        void OhPlace(OhHeart h, Player p)
        {
            if (h.Over >= 0f)
                return;  // (where it was crushed)
            V2 ahead = V2.FromAngle(p.Aim);
            float up = OhOut(h.T, 0.45f, 0.72f), down = h.End < 0f ? 0f : OhS(h.End, 0f, 0.37f), squeezed = h.End < 0f ? 0f : OhL(h.End, 0.45f, Game.TitheCrush);
            float far = Mathf.Lerp(Mathf.Lerp(9f, 2f, up), 21f, down), z = Mathf.Lerp(Mathf.Lerp(24f, 78f + 2.5f * Mathf.Sin(h.T * 2.2f), up), 20f, down);
            h.Size = Mathf.Lerp(3.5f, 20f, OhOut(h.T, 0.45f, 0.78f)) * (1f - 0.28f * down) * (1f - 0.35f * squeezed) * (1f + 0.13f * OhBeat(h));
            V2 at = p.Disp + ahead * far;
            h.Mid = new Vector3(at.X, at.Y, z + 1.25f * h.Size);
        }

        /// Who's on it: thrown towards him as it strikes and a little on every beat, hauled at while he pulls the heart down. Only what's seen moves.
        void OhJerk(OhHeart h, OhVein v, Player p)
        {
            if (h.Over >= 0f || v.Free >= 0f || v.Boss || h.T < v.Hit || !game.Enemies.TryGetValue(v.Foe, out var e))
                return;
            float a = h.T - v.Hit, beat = OhBeat(h) * OhS(a, 0f, 0.4f), k = v.Heavy ? 0.35f : 1f;
            float pull = k * (15f * Mathf.Sin(MathX.Pi * Mathf.Sqrt(OhL(a, 0f, 0.4f))) + 9f * beat + (h.End < 0f ? 0f : 11f * OhS(h.End, 0f, 0.4f)));
            V2 to = p.Disp - e.Disp;
            e.Disp += to.Normalized() * Mathf.Min(pull, Mathf.Max(0f, to.Length - 40f));
            if (!FxCalm)
                e.Disp += new V2(1.1f * Mathf.Sin(h.T * 41f + v.Seed * 2f), 0.8f * Mathf.Sin(h.T * 37f + v.Seed)) * k;
            v.At = e.Disp;
        }

        // --- Solids ----------------------------------------------------------------------------------------------------------------

        /// Every heart with its cords and arteries, among the figures.
        void OhSolids()
        {
            if (!MsThings)
                return;
            foreach (var h in ohHearts)
            {
                if (h.T < 0.45f || !game.Players.TryGetValue(h.Owner, out var p))
                    continue;
                float let = h.Over < 0f || h.Crushed ? 1f : 1f - OhL(h.Over, 0f, 0.35f);  // (let go: it shrinks away)
                if (h.Over < 0f || !h.Crushed && let > 0.05f)
                {
                    float sq = Mathf.Max(OhBeat(h) * 0.9f, h.End < 0f ? 0f : OhL(h.End, 0.43f, Game.TitheCrush)), s = h.Size * let;
                    MsHeartForm(7900 + p.Id, OrbXY(h.Mid), s, h.Mid.z - 1.25f * s, OhVessel.Mix(BlWet, 0.55f), sq, h.T, 1f);
                    if (h.Over < 0f)
                        OhCords(h, p);
                }
                foreach (var v in h.Veins)
                    OhArtery(h, v);
            }
        }

        /// A thing round `at` with the blood's gloss; what's built in it is in px from there. True: build it, then MsThingEnd.
        bool OhThing(int id, V2 at, float tall, float white = 0f)
        {
            if (!MsThingBegin(FormThings + 960000 + id, at, 0f, 1f, OhEdge, tall, ++ohPose, 1f, white))
                return false;
            msGloss = 0.9f;
            return true;
        }

        /// A tube along a way given in the world's px round `o` (a thing's own y runs the other way).
        void OhTube(Func<float, Vector3> way, V2 o, Func<float, float> rad, Rgba col, int rings, int sides) => GkTube(u => OhIn(way(u), o), rad, col, rings, sides);
        static Vector3 OhIn(Vector3 w, V2 o) => new Vector3(w.x - o.X, o.Y - w.y, w.z);

        /// The three cords it still hangs on, out of his chest.
        void OhCords(OhHeart h, Player p)
        {
            V2 o = p.Disp;
            if (!OhThing(p.Id * 1000 + 999, o, 90f))
                return;
            V2 chest = o + V2.FromAngle(p.Aim) * 7f;
            Vector3 a = new Vector3(chest.X, chest.Y, 31f), b = h.Mid - new Vector3(0f, 0f, h.Size * 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float g = i * 2.1f + h.T;
                OhTube(u => Vector3.Lerp(a, b, u) + new Vector3(Mathf.Cos(g + u * 5f), Mathf.Sin(g + u * 5f), 0f) * (5f * Mathf.Sin(MathX.Pi * u)), o, u => Mathf.Lerp(1.3f, 2.2f, u), OhVessel, 11, 7);
            }
            MsThingEnd();
        }

        /// An artery out of the heart into one of them: shot out straight, then hanging slack and pulled tight on every beat, a thinner vessel wound round it, a barb on its end.
        void OhArtery(OhHeart h, OhVein v)
        {
            bool burst = h.Over >= 0f && h.Crushed;
            float grown = OhL(h.T, v.From, v.Hit), swell = burst ? OhL(h.Over, 0f, v.Wait) : 0f;
            float gone = burst ? OhL(h.Over, v.Wait, v.Wait + 0.22f) : v.Free >= 0f ? OhL(v.Free, 0f, 0.25f) : h.Over >= 0f ? OhL(h.Over, 0f, 0.3f) : 0f;
            if (grown <= 0f || gone >= 1f || burst && h.Over < 0f)
                return;
            Vector3 foe = new Vector3(v.At.X, v.At.Y, Mathf.Min(60f, v.R * 1.04f) + v.Lift), from = h.Mid, flat = foe - from;
            flat.z = 0f;
            Vector3 dir = flat.normalized, side = new Vector3(-dir.y, dir.x, 0f);
            from += dir * (h.Size * 0.85f) + new Vector3(0f, 0f, h.Size * 0.35f * EfNoise(v.Seed * 9));
            bool held = h.T > v.Hit, many = h.Veins.Count > 20;
            Vector3 end = Vector3.Lerp(from, foe + (held ? dir * (v.R * 0.9f) - new Vector3(0f, 0f, 4f) : Vector3.zero), grown);
            float since = h.T - v.Hit, beat = OhBeat(h), t = h.T, pulse = OhSinceBeat(h) / 0.42f, big = (v.Boss ? 1.9f : v.Heavy ? 1.45f : 1f) * h.Thin, bow = v.Seed % 2 == 0 ? 1f : -1f;
            float slack = OhS(since, 0f, 0.5f) * (1f - 0.75f * beat) * (h.End < 0f ? 1f : 1f - OhS(h.End, 0.05f, 0.4f)) * (h.Over < 0f ? 1f : 0f), whip = 1f - OhS(since, 0f, 0.3f);
            V2 o = OrbXY((from + foe) * 0.5f);
            if (!OhThing(h.Owner * 1000 + v.Seed % 900, o, Mathf.Max(110f, flat.magnitude * 0.65f), swell > 0f && swell < 1f ? 0.25f : 0f))
                return;
            Func<float, Vector3> way = u =>
            {
                float s = Mathf.Sin(MathX.Pi * u);
                Vector3 q = Vector3.Lerp(from, end, u) + side * (s * slack * (12f * bow + 5f * Mathf.Sin(t * 2.1f + v.Seed))) + new Vector3(0f, 0f, s * (9f * whip - 13f * slack));
                q.z = Mathf.Max(2f, q.z);
                return q;
            };
            // burst: what's left of it runs out to them; let go: it's drawn back into the heart
            float a0 = burst ? gone : 0f, a1 = burst ? 1f : 1f - gone, thin = burst ? 1f - 0.6f * gone : 1f;
            OhTube(u => way(Mathf.Lerp(a0, a1, u)), o, u =>
            {
                float q = Mathf.Lerp(a0, a1, u), b = (q - swell * 1.15f) / 0.12f, w = big * Mathf.Lerp(3.3f, 2.3f, q) * thin;
                float d = (q - pulse) / 0.13f;
                return w * (1f + (pulse < 1.1f ? 0.95f * Mathf.Exp(-d * d) : 0f) + (swell > 0f ? 2f * Mathf.Exp(-b * b) : 0f));
            }, OhVessel, many ? 15 : 22, many ? 7 : 9);
            if (!many)
                OhTube(u => { float q = Mathf.Lerp(a0, a1, u), g = q * 16f + t; return way(q) + (side * Mathf.Cos(g) + Vector3.forward * Mathf.Sin(g)) * (big * Mathf.Lerp(3.5f, 2.5f, q)); }, o, u => 0.9f * big * (1f - gone), OhDark.Mix(OhVessel, 0.3f), 30, 6);
            if (!burst || gone <= 0f)  // the barb
            {
                float barb = Mathf.Max(big, 0.7f);
                Vector3 tip = OhIn(way(a1), o), ax = (tip - OhIn(way(a1 - 0.04f), o)).normalized, across = Vector3.Cross(ax, Vector3.forward).normalized, over = Vector3.Cross(ax, across);
                MsLimb(tip, tip + ax * (13f * barb), 3.6f * barb, 0.2f, BlWet.Mix(BlPink, 0.25f), 8);
                for (int i = 0; i < 4; i++)
                {
                    float g = i * MathX.Tau / 4f + 0.6f;
                    MsLimb(tip + ax * 3f, tip + ((across * Mathf.Cos(g) + over * Mathf.Sin(g)) * 10f - ax * 6f) * barb, 2f * barb, 0.2f, BlWet, 6);
                }
            }
            MsThingEnd();
        }

        // --- Blood and light -------------------------------------------------------------------------------------------------------

        static bool OhLive(float a, float life) => a >= 0f && a < life;

        /// KtTrails, both passes.
        void OhDraw(bool glow)
        {
            if (!fxOn || !MsThings)
                return;
            foreach (var h in ohHearts)
                if (game.Players.TryGetValue(h.Owner, out var p))
                    OhBlood(h, p, glow);
            var bursts = FxOf(FxKind.TitheBurst);
            bool many = bursts.Count > 14;
            foreach (var fx in bursts)
                if (fx.Kind == FxKind.TitheBurst && fx.T < fx.Dur)
                    OhBurst(fx, many, glow);
            foreach (var fx in FxOf(FxKind.TitheCrush))
                if (fx.Kind == FxKind.TitheCrush && fx.T < fx.Dur)
                    OhCrush(fx, glow);
        }

        void OhBlood(OhHeart h, Player p, bool glow)
        {
            V2 chest = p.Disp + V2.FromAngle(p.Aim) * 10f;
            float torn = h.T - OhTear, beat = OhBeat(h), since = OhSinceBeat(h);
            Vector3 wound = new Vector3(chest.X, chest.Y, 33f);
            if (OhLive(torn, 0.36f))
                BlCrack(wound, 1.5f, torn, 3, glow);
            if (OhLive(torn, 0.5f))
                for (int i = -1; i <= 1; i++)
                    BlHit(wound, p.Aim + 1.2f * i, i == 0 ? 1.7f : 1.3f, torn, 9 + i * 7, glow);
            if (OhLive(h.T - Game.TitheOut, 0.36f))
                BlCrack(h.Mid, 2f, h.T - Game.TitheOut, 5, glow);
            if (h.Over < 0f && since < 0.5f)  // a beat felt through the air, and over the floor as far as the heart reaches
            {
                float u = since / 0.5f;
                V2 c = OrbXY(h.Mid);
                EfBegin(c, 6f);
                EfWave(c, 30f + 190f * KnUp(u), (glow ? 22f : 9f) * (1f - u) + 1f, (glow ? BlGlow : BlPink).WithAlpha((glow ? 0.25f : 0.5f) * (1f - u)), 56);
                EfWave(c, Game.TitheRadius * (0.4f + 0.6f * KnUp(u)), (glow ? 9f : 4f) * (1f - u) + 1f, (glow ? BlGlow : BlPink).WithAlpha((glow ? 0.16f : 0.3f) * (1f - u)), 56);
                EfEnd();
            }
            if (glow && h.Over < 0f && h.T > 0.45f)
            {
                float hot = h.End < 0f ? 0f : OhL(h.End, 0.37f, Game.TitheCrush);
                OhPuff(h.Mid, h.Size * (2.5f + 1.4f * beat + 2f * hot), BlGlow.WithAlpha(0.28f + 0.35f * beat + 0.4f * hot));
            }
            foreach (var v in h.Veins)
            {
                Vector3 mid = new Vector3(v.At.X, v.At.Y, Mathf.Min(60f, v.R * 1.5f) + v.Lift);
                float a = h.T - v.Hit, pulse = since / 0.42f;
                if (OhLive(a, 0.5f) && v.Free < 0f)
                    BlHit(mid, (v.At - p.Disp).Angle, v.Heavy ? 1.4f : 1.15f, a, v.Seed * 37, glow);
                if (a < 0f || v.Free >= 0f || h.Over >= 0f)
                    continue;
                if (glow)
                {
                    if (pulse <= 1f)
                        OhPuff(Vector3.Lerp(h.Mid, mid, pulse), 15f, BlGlow.Mix(BlWhite, 0.35f).WithAlpha(0.65f));
                    float lit = pulse > 0.85f && pulse < 2f ? Mathf.Exp(-(pulse - 0.85f) * 2.6f) : 0f;
                    OhPuff(mid, v.R * 2.1f, BlGlow.WithAlpha(0.14f + 0.4f * lit));
                }
                else if (!FxCalm && a > 0.3f && h.Veins.Count <= 20)  // blood running off it
                    for (int i = 0; i < 4; i++)
                    {
                        float s = Mathf.Repeat(h.T * 1.5f + i * 0.25f + v.Seed * 0.13f, 1f) * 0.42f, g = i * 1.6f + v.Seed;
                        Vector3 w = new Vector3(v.At.X + Mathf.Cos(g) * v.R * 0.8f, v.At.Y + Mathf.Sin(g) * v.R * 0.8f, 16f + v.Lift);
                        EfBegin(OrbXY(w), w.z);
                        BlDrop(w, Vector3.zero, s, 2.4f, 1f);
                        EfEnd();
                    }
            }
        }

        void OhPuff(Vector3 w, float r, Rgba col)
        {
            EfBegin(OrbXY(w), w.z);
            EfPuff(OrbXY(w), w.z, r, col);
            EfEnd();
        }

        /// FxKind.TitheCrush (Pos2.X = whose): the heart gone between his hands.
        void OhCrush(Effect fx, bool glow)
        {
            Vector3 w = new Vector3(fx.Pos.X, fx.Pos.Y, 34f);
            var h = ohHearts.Find(x => x.Owner == (int)fx.Pos2.X && x.Crushed);
            if (h != null)
                w = h.Mid;
            else if (game.Players.TryGetValue((int)fx.Pos2.X, out var p))
            {
                V2 at = fx.Pos + V2.FromAngle(p.Aim) * 21f;
                w = new Vector3(at.X, at.Y, 34f);
            }
            if (fx.T < 0.36f)
                BlCrack(w, 3f, fx.T, 7, glow);
            if (fx.T < 0.95f)
                BlRing(new Vector3(w.x, w.y, 0f), fx.Radius, fx.T, 11, glow);
            for (int i = 0; i < 6; i++)
                if (OhLive(fx.T - 0.004f * i, 0.5f))
                    BlHit(w, i * 1.05f, 1.9f, fx.T - 0.004f * i, 40 + 31 * i, glow);
        }

        readonly Vector3[] ohRound = new Vector3[7];

        /// FxKind.TitheBurst (Pos2 = whose, who; Color.A 1 = a Heavy or a boss): one of them bursts: blood, a wave of it, thorns out of the floor.
        void OhBurst(Effect fx, bool many, bool glow)
        {
            int seed = (int)(fx.Pos.X * 3f + fx.Pos.Y * 7f);
            bool heavy = fx.Color.A > 0.75f;
            var p = game.Players.TryGetValue((int)fx.Pos2.X, out var q) ? q : null;
            Vector3 w = new Vector3(fx.Pos.X, fx.Pos.Y, 24f);
            if (fx.T < 0.5f)
                BlHit(w, p == null ? 0f : (fx.Pos - p.Disp).Angle, 1.7f, fx.T, seed, glow);
            if (fx.T < 0.95f)
                BlRing(new Vector3(w.x, w.y, 0f), heavy ? 88f : 74f, fx.T, seed + 3, glow);
            if (many)
                return;
            if (fx.T < 0.36f)
                BlCrack(w, 1.5f, fx.T, seed + 5, glow);
            if (fx.T < 0.75f)
            {
                for (int i = 0; i < ohRound.Length; i++)
                {
                    V2 at = fx.Pos + V2.FromAngle(i * MathX.Tau / ohRound.Length + seed) * (fx.Radius + 7f);
                    ohRound[i] = new Vector3(at.X, at.Y, 0f);
                }
                BlThorns(ohRound, fx.Pos, V2.Zero, heavy ? 54f : 44f, 0.5f, 0.004f, fx.T, seed, glow);
            }
        }

        /// The floor pass, under everyone: pools where his chest was torn, where the heart was crushed and under each that burst.
        void OhFloor()
        {
            if (!Pv3D || !fxOn || !MsThings)
                return;
            foreach (var h in ohHearts)
                if (h.T > 0.5f && h.T < 2.5f && game.Players.TryGetValue(h.Owner, out var p))
                    BlPool(p.Disp, 40f, h.T - 0.5f, 1.6f, 17);
            foreach (var fx in FxOf(FxKind.TitheBurst))
                if (fx.Kind == FxKind.TitheBurst && fx.T < fx.Dur)
                    BlPool(fx.Pos, fx.Color.A > 0.75f ? 66f : 52f, fx.T, fx.Dur - 0.4f, (int)(fx.Pos.X * 3f + fx.Pos.Y * 7f));
            foreach (var fx in FxOf(FxKind.TitheCrush))
                if (fx.Kind == FxKind.TitheCrush && fx.T < fx.Dur)
                    BlPool(fx.Pos, 92f, fx.T, fx.Dur - 0.4f, 29);
        }
    }
}
