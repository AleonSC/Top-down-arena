using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Healer Soldier's Mend Pulse in the 3D view (rules: Core/MendPulse.cs; "Heart Monitor", Docs/HealerSoldierRework.md).
    ///   - The moves (HealerSoldierMoves.cs plays them): two thumps on the chest and a fist in the floor; and, if he has stood there, both arms thrown down as
    ///     it goes off.
    ///   - The line (EcgLine, made by each screen from the zone): a heartbeat running round him, laid sample by sample as its head passes, drawn in through
    ///     everybody it goes by; it leaps where it beat somebody (FxKind.PulseBeat) and stands up all at once as it closes (FxKind.PulseClose).
    public partial class ArenaApp
    {
        static readonly KtClip EcgFistClip = new KtClip("h 0 9 12 21,.1 16 15 30,.19 7 2 31,.27 17 14 32,.35 7 2 31,.46 4 17 46,.52 2 15 50,.62 22 4 2,.74 22 4 2,.9 18 10 20,1.14 9 12 21"
            + "|l 0 11 -10 23,.3 -4 -15 24,.5 6 -18 36,.62 -8 -18 28,.82 -6 -19 30,1.14 11 -10 23|u .42 0,.5 7,.62 0|c 0 2,.19 4,.27 2,.35 5,.48 0,.62 15,.74 14,.9 5,1.14 2|n 0 4,.19 -4,.35 -6,.5 -12,.62 50,.74 44,.92 8,1.14 4"
            + "|R 0 -7 7 0,.35 -7 8 0,.5 -12 8 4,.62 -14 10 0,.82 -14 10 0,.95 -8 9 4,1.14 -7 7 0|L 0 7 -7 0,.35 7 -8 0,.5 8 -8 7,.62 13 -9 0,.9 13 -9 0,1.14 7 -7 0").Part(0.16f, 1.14f);
        static readonly KtClip EcgClapClip = new KtClip("h 0 9 12 21,.1 2 24 32,.24 6 13 54,.34 17 3 32,.5 17 3 31,.75 12 14 24,.95 9 12 21|l 0 11 -10 23,.1 2 -24 32,.24 6 -13 54,.34 17 -3 32,.5 17 -3 31,.75 12 -13 24,.95 11 -10 23"
            + "|u .1 0,.24 14,.34 0|c 0 2,.12 8,.24 -1,.34 11,.5 9,.8 2|n 0 4,.1 2,.24 -16,.34 26,.5 20,.8 4|R 0 -7 7 0,.1 -7 9 0,.24 -10 8 6,.34 -8 11 0,.8 -8 11 0,.95 -7 7 0|L 0 7 -7 0,.1 7 -9 0,.24 -2 -8 6,.34 8 -11 0,.8 8 -11 0,.95 7 -7 0");
        const float EcgClapAt = Game.PulseFist + Game.PulseSweep + Game.PulseShut - 0.34f;  // s into the pulse that the clap sets off, to land with it

        const int EcgN = 168;           // samples round the loop
        const float EcgOut = 0.8f;      // where it runs with nobody near, of its reach
        const float EcgFade = 0.6f;     // s it stands after it has closed

        struct EcgBeat { public float S, At; public bool Foe; }

        sealed class EcgLine
        {
            public V2 Pos;
            public float Aim, Reach, Age, Clock, Shut = -1f;
            public readonly float[] R = new float[EcgN + 1];
            public int Laid;
            public readonly List<EcgBeat> Beats = new List<EcgBeat>();
            public readonly HashSet<Effect> Seen = new HashSet<Effect>();
            public float Head => Mathf.Clamp01((Age - Game.PulseFist) / Game.PulseSweep);
            public Vector3 At(float s, float r, float z = 0.6f) => Mdc3(Pos + V2.FromAngle(Aim + MathX.Tau * s) * r, z);
        }
        readonly Dictionary<int, EcgLine> ecgLines = new Dictionary<int, EcgLine>();
        readonly List<int> ecgGone = new List<int>();

        /// Each frame, before it's drawn: every line's head moved on, and the beats that have come.
        void EcgTick()
        {
            float now = KtClock;
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.MendPulse && !ecgLines.ContainsKey(z.Id))
                    ecgLines[z.Id] = new EcgLine { Pos = z.Pos, Aim = z.Aim, Reach = z.Radius, Age = Game.PulseAge(z), Clock = now };
            ecgGone.Clear();
            foreach (var kv in ecgLines)
            {
                var m = kv.Value;
                if (now == m.Clock)
                    continue;
                m.Age = game.Zones.TryGetValue(kv.Key, out var z) ? Mathf.Max(m.Age, Game.PulseAge(z)) : m.Age + Mathf.Clamp(now - m.Clock, 0f, 0.1f);
                m.Clock = now;
                if (m.Age > Game.PulseFist + Game.PulseSweep + Game.PulseShut + EcgFade + 0.4f)
                {
                    ecgGone.Add(kv.Key);
                    continue;
                }
                foreach (var fx in FxOf(FxKind.PulseBeat))
                    if (fx.T < 0.4f && fx.Pos.CloserThan(m.Pos, m.Reach + 60f) && m.Seen.Add(fx) && fx.Pos.FartherThan(m.Pos, 6f))
                        m.Beats.Add(new EcgBeat { S = MathX.Fmod((fx.Pos - m.Pos).Angle - m.Aim + MathX.Tau * 2f, MathX.Tau) / MathX.Tau, At = m.Age - fx.T, Foe = fx.Pos2.X < 0f });
                foreach (var fx in FxOf(FxKind.PulseClose))
                    if (m.Shut < 0f && fx.Pos.CloserThan(m.Pos, 4f) && fx.T < 0.5f)
                        m.Shut = m.Age - fx.T;
                int to = m.Head <= 0f ? 0 : Mathf.Min(EcgN, Mathf.FloorToInt(m.Head * EcgN));
                for (; m.Laid < to + 1 && m.Head > 0f; m.Laid++)
                    m.R[m.Laid] = EcgWay(m, m.Laid / (float)EcgN);
            }
            foreach (int id in ecgGone)
                ecgLines.Remove(id);
        }

        /// How far out the line runs, `s` of the way round: through whoever is that way.
        float EcgWay(EcgLine m, float s)
        {
            float free = 1f, sum = 0f, all = 0f, g = m.Aim + MathX.Tau * s;
            foreach (var p in game.Players.Values)
                EcgPull(m, p.Disp, g, p.Downed ? 1f : 0.9f, ref free, ref sum, ref all);
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f)
                    EcgPull(m, e.Disp, g, 0.9f, ref free, ref sum, ref all);
            return (m.Reach * EcgOut * free + sum) / (free + all);
        }
        static void EcgPull(EcgLine m, V2 at, float g, float k, ref float free, ref float sum, ref float all)
        {
            V2 d = at - m.Pos;
            float far = d.Length;
            if (far < 30f || far > m.Reach)
                return;
            float w = 1f - Mathf.Abs(MathX.WrapPi(d.Angle - g)) / 0.3f;
            if (w <= 0f)
                return;
            w = w * w * (3f - 2f * w) * k;
            free *= 1f - w;
            sum += w * w * w * far;
            all += w * w * w;
        }

        /// How high it stands there: a low tick every so often, a leap where it beat somebody; `up`: all of it, as it closes.
        static float EcgHigh(EcgLine m, float s, float up)
        {
            float z = 3f, px = MathX.Tau * m.Reach * EcgOut, idle = MathX.Fmod(s * 9f + 0.5f, 1f) - 0.5f;
            z += (11f + 34f * up) * Mathf.Max(0f, 1f - Mathf.Abs(idle) * 11f);
            foreach (var b in m.Beats)
            {
                float d = s - b.S;
                d = (d - Mathf.Round(d)) * px;
                float w = Mathf.Abs(d);
                if (w > 46f)
                    continue;
                float age = m.Age - b.At, k = Mathf.Max(Mathf.Max(0.34f, 1.15f - age * 1.9f), up);
                z += k * (72f * Mathf.Max(0f, 1f - w / 8f) + 15f * Mathf.Exp(-(d - 27f) * (d - 27f) / 60f) + 8f * Mathf.Exp(-(d + 24f) * (d + 24f) / 40f) - 3f * Mathf.Exp(-(w - 10f) * (w - 10f) / 8f));
            }
            return Mathf.Clamp(z, 0.8f, 95f);
        }

        void EcgDraw(bool glow)
        {
            EcgTick();
            foreach (var m in ecgLines.Values)
                EcgLineDraw(m, glow);
            foreach (var fx in FxOf(FxKind.PulseBeat))
                EcgBeatDraw(fx, glow);
            foreach (var fx in FxOf(FxKind.PulseClose))
                EcgCloseDraw(fx, glow);
        }

        void EcgLineDraw(EcgLine m, bool glow)
        {
            V2 f = V2.FromAngle(m.Aim);
            for (int i = 0; i < 2; i++)  // the two thumps on his chest
            {
                float a = m.Age - (i == 0 ? 0.03f : 0.19f), u = a / 0.3f;
                if (a < 0f || u >= 1f)
                    continue;
                V2 c = m.Pos + f * 9f;
                EfBegin(c, 32f);
                if (glow)
                    EfPuff(c, 32f, 30f * (1f - u), MdcGreen.WithAlpha(0.6f));
                else
                    MdcHoop(Mdc3(c, 32f), Mdc3(f), 8f + 26f * KnUp(u), 4f * (1f - u) + 0.4f, MdcMint.WithAlpha(1f - u));
                EfEnd();
            }
            V2 fist = m.Pos + f * 23f + f.Orthogonal() * 4f;
            if (m.Age >= Game.PulseFist)
                BpSlam(fist, 62f, m.Age - Game.PulseFist, MdcSeed(m.Pos), MdcGreen, glow);
            float head = m.Head;
            if (head <= 0f || m.Laid < 2)
                return;
            float shut = m.Shut < 0f ? -1f : m.Age - m.Shut, fade = shut < 0f ? 1f : Mathf.Clamp01(1f - (shut - 0.1f) / EcgFade), up = shut < 0f ? 0f : Mathf.Clamp01(shut / 0.07f) * (1f - Mathf.Clamp01((shut - 0.07f) / 0.5f));
            if (fade <= 0f)
                return;
            EfBegin(m.Pos, 10f);
            Vector3 p = Vector3.zero, pf = Vector3.zero, lift = new Vector3(0f, 0f, 46f * up);
            int n = Mathf.Min(EcgN, m.Laid - 1), sub = fxReduced ? 1 : 2;
            for (int i = 0; i <= n * sub; i++)
            {
                float s = i / (float)(EcgN * sub);
                if (s > head)
                    break;
                int k = Mathf.Min(EcgN - 1, i / sub);
                float r = Mathf.Lerp(m.R[k], k < n ? m.R[k + 1] : m.R[k], i / (float)sub - k), near = Mathf.Exp(-(head - s) * 9f) * (shut < 0f ? 1f : fade), a = (0.55f + 0.45f * near) * fade, z = EcgHigh(m, s, up);
                Vector3 foot = m.At(s, r), q = foot + new Vector3(0f, 0f, z);
                if (i > 0)
                {
                    Rgba wall = MdcGreen.WithAlpha((glow ? 0.25f : 0.16f + 0.4f * Mathf.Clamp01(z / 30f)) * a), none = MdcGreen.WithAlpha(0.04f * a);
                    EfSolidAt(DzV(foot));
                    TmStrip(p, q, foot, pf, wall, wall, none, none);
                    if (up > 0.02f)
                        TmStrip(pf, foot, q + lift, p + lift, MdcGreen.WithAlpha(0.7f * up), MdcGreen.WithAlpha(0.7f * up), MdcGreen.WithAlpha(0f), MdcGreen.WithAlpha(0f));
                    EfSolidDone();
                    float w = 3f + 2.2f * near + 3f * up;
                    if (glow)
                    {
                        if (i % 8 == 0)
                            EfPuff(DzV(q), q.z, 9f + 8f * near, MdcGreen.WithAlpha(0.3f * a));
                    }
                    else
                    {
                        Rgba soft = MdcGreen.WithAlpha(0.45f * a), edge = MdcGreen.Mix(Rgba.White, Mathf.Max(0.8f * near, up)).WithAlpha(a);
                        EfStick(p, q, w + 2.6f, w + 2.6f, soft, soft);
                        EfStick(p, q, w * 0.6f, w * 0.6f, edge, edge);
                    }
                }
                p = q; pf = foot;
            }
            if (shut < 0f)
            {
                float cut = Mathf.Clamp01(1f - (m.Age - Game.PulseFist - 0.3f) / 0.5f);
                if (!glow && cut > 0f)  // from his fist out to where it starts
                {
                    Vector3 a = Mdc3(fist, 2f), b = m.At(0f, m.R[0], 2f);
                    EfStick(a, b, 5f, 5f, MdcGreen.WithAlpha(0.5f * cut), MdcGreen.WithAlpha(0.6f * cut));
                    EfStick(a, b, 2f, 2f, MdcMint.WithAlpha(cut), MdcMint.WithAlpha(cut));
                }
                EfPuff(DzV(p), p.z + 1f, glow ? 20f : 7f, glow ? MdcGreen.WithAlpha(0.9f) : Rgba.White);
                if (!glow)
                    EfBall(DzV(p), p.z + 1f, 4f, Rgba.White);
            }
            EfEnd();
            if (shut < 0f && !glow)
                MdcSparks(p, MathX.Fmod(m.Age, 0.05f) + 0.02f, 0.2f, 6, 70f, 60f, MdcGreen, (int)(m.Age * 20f) * 7, 1.8f);
        }

        /// Somebody beaten: healed, or a spike of light through them.
        void EcgBeatDraw(Effect fx, bool glow)
        {
            int seed = MdcSeed(fx.Pos);
            if (fx.Pos2.X >= 0f)
            {
                V2 at = game.Players.TryGetValue((int)fx.Pos2.X, out var p) ? p.Disp : fx.Pos;
                MdcHealed(at, fx.T, seed, glow, 1.3f);
                if (!glow)
                    MdcSwirl(at, fx.T, 0.8f, MdcMint, MdcGreen);
                return;
            }
            float u = fx.T / 0.32f;
            if (u < 1f)
            {
                EfBegin(fx.Pos, 20f);
                if (glow)
                    EfPuff(fx.Pos, 26f, 36f * (1f - u), MdcGreen.WithAlpha(0.7f));
                else
                {
                    EfStick(Mdc3(fx.Pos), Mdc3(fx.Pos, 104f), 17f * (1f - u), 0.6f, Rgba.White.Mix(MdcGreen, 0.25f + u * 0.6f).WithAlpha(1f - u * u), MdcGreen.WithAlpha(0f));
                    EfWave(fx.Pos, 8f + (fx.Radius + 16f) * KnUp(u), 18f * (1f - u) + 1f, MdcGreen.WithAlpha(0.8f * (1f - u)));
                }
                EfEnd();
            }
            if (!glow)
                MdcSparks(Mdc3(fx.Pos, 20f), fx.T, 0.4f, 12, 120f, 120f, MdcMint, seed);
        }

        /// It goes off: a wave out to its reach, everybody inside lit, a great heart beating over the middle.
        void EcgCloseDraw(Effect fx, bool glow)
        {
            float a = fx.T;
            MdcWave(fx.Pos, fx.Radius, a, MdcGreen, glow);
            foreach (var p in game.Players.Values)
                if (p.Disp.CloserThan(fx.Pos, fx.Radius))
                    MdcHealed(p.Disp, a, p.Id * 5, glow, 1.45f);
            foreach (var e in game.Enemies.Values)
                if (a < 0.3f && e.SpawnT <= 0f && e.Disp.CloserThan(fx.Pos, fx.Radius + e.Radius))
                    MdcFlash(Mdc3(e.Disp, 18f), a, 24f, Vector3.right, MdcMint, glow);
            float u = a / 0.8f;
            if (u >= 1f)
                return;
            EfBegin(fx.Pos, 70f);
            if (glow)
                EfPuff(fx.Pos, 84f, 44f * (1f - u), MdcGreen.WithAlpha(0.7f));
            else
            {
                EfDown();
                Circle(fx.Pos, fx.Radius * KnUp(a / 0.3f), MdcGreen.WithAlpha(0.2f * (1f - u) * (1f - u)), 56);
                EfUp();
                MdcHeart(Mdc3(fx.Pos, 82f + 14f * u), 15f * (0.4f + 0.6f * KnUp(a / 0.12f)) * (1f + 0.3f * Mathf.Max(0f, Mathf.Sin(a * 19f))), MdcGreen.WithAlpha(1f - u * u * u));
            }
            EfEnd();
        }

        /// WorldEnemies.cs: the zone with Visual effects off: an arc, as far round as the line is.
        void DrawMendPulseZone(Zone z)
        {
            if (fxOn)
                return;
            Arc(z.Pos, z.Radius, 1.5f, MdcGreen.WithAlpha(0.35f), 64);
            if (Game.PulseHead(z) > 0f)
                Arc(z.Pos, z.Radius * EcgOut, 4f, MdcGreen.WithAlpha(0.9f), 64, z.Aim, MathX.Tau * Game.PulseHead(z));
        }
    }
}
