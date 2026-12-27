using UnityEngine;

namespace Arena
{
    /// The looks of the late Alts of the Spirit Fan and the Engineer's robot weapons (Core/NinjaEngineerAlts.cs):
    ///   - Spirit Gale (FxKind.SpiritGale): a jade half-disc of wind racing out, a bright double front, streaks and curling spirit
    ///     wisps; the shots it turned (gust shots marked by Game.SgShotSpin) fly as bright jade darts with a wind tail (DrawGaleShot).
    ///   - Ram: while it charges (Minion.Stacks NeBitRam) the Tank Bot leans into an amber plough wedge with speed lines
    ///     behind; at the end (FxKind.BotRam) a scarred lane from where it set off and a taunt shockwave out to its reach, with
    ///     amber chevrons pointing in.
    ///   - Triage: the Medic Bot's dash (NeBitTriage) leaves a green streak; on landing (FxKind.BotTriage) a green line from where it
    ///     set off, and a bloom of rings and a rising plus on the healed player.
    ///   - Overdrive: the Assault Bot glows hot while it lasts (NeBitOverdrive: a pulsing heat ring, vents of heat rising, a red-hot
    ///     muzzle) and bursts into sparks as it starts (FxKind.BotOverdrive).
    public partial class ArenaApp
    {
        static float NeHash(float x) { float s = Mathf.Sin(x * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// FxKind.SpiritGale: Pos2 = (aim, half-angle), Radius the reach.
        void DrawSpiritGaleFx(Effect fx)
        {
            float aim = fx.Pos2.X, half = fx.Pos2.Y, reach = fx.Radius, k = Mathf.Clamp01(fx.T / fx.Dur);
            float front = reach * Game.TtEase(k * 1.6f), al = 1f - k * k;
            V2 c = fx.Pos;
            Rgba col = fx.Color;
            float seed = fx.Pos.X * 0.37f + fx.Pos.Y * 0.71f;
            EfDown();
            TtCone(c, aim, half, front, col.WithAlpha(0.12f * al));
            TtCone(c, aim, half, front * 0.55f, col.WithAlpha(0.08f * al));
            EfUp();
            EfWave(c, front * 0.92f, 22f + 44f * al, col.WithAlpha(0.6f * al), 40, aim - half, 2f * half, 0.6f);  // (3D: the gale's front, standing)
            EfWave(c, front * 0.66f, 14f + 24f * al, col.WithAlpha(0.3f * al), 32, aim - half * 0.8f, 1.6f * half, 0.6f);
            Arc(c, front, 10f * al + 2f, col.WithAlpha(0.8f * al), 40, aim - half, 2f * half);
            Arc(c, front - 13f, 3.5f, Rgba.White.WithAlpha(0.6f * al), 36, aim - half * 0.92f, 1.84f * half);
            Arc(c, front * 0.72f, 2f, col.WithAlpha(0.45f * al), 30, aim - half * 0.8f, 1.6f * half);
            for (int s = -1; s <= 1; s += 2)  // the edges
            {
                V2 d = V2.FromAngle(aim + s * half);
                Line(c + d * 18f, c + d * front, 1.6f, col.WithAlpha(0.45f * al));
            }
            int streaks = fxReduced ? 16 : 48;
            for (int i = 0; i < streaks; i++)
            {
                float a = aim + (NeHash(seed + i) - 0.5f) * 2f * half, sp = 0.6f + 0.4f * NeHash(seed + i * 2.3f);
                float d = Mathf.Min(reach, reach * Game.TtEase(k * 1.5f * sp) + 16f), len = 14f + 28f * NeHash(seed + i * 3.9f);
                V2 dir = V2.FromAngle(a);
                Line(c + dir * Mathf.Max(10f, d - len), c + dir * d, i % 3 == 0 ? 2.2f : 1.3f, (i % 2 == 0 ? col : Rgba.White).WithAlpha(0.7f * al));
            }
            int wisps = fxReduced ? 5 : 11;
            for (int i = 0; i < wisps; i++)  // curling spirit wisps riding the gust
            {
                float a = aim + (NeHash(seed + i * 5.1f) - 0.5f) * 1.8f * half, d = front * (0.35f + 0.6f * NeHash(seed + i * 7.3f));
                V2 at = c + V2.FromAngle(a) * d;
                float r = 6f + 5f * NeHash(seed + i * 1.7f), spin = fx.T * 14f + i;
                Arc(at, r, 2f, col.WithAlpha(0.85f * al), 12, spin, 4.2f);
                Arc(at, r * 0.5f, 1.5f, Rgba.White.WithAlpha(0.7f * al), 8, spin + 1f, 3.6f);
                Line(at + V2.FromAngle(a + MathX.Pi) * r, at + V2.FromAngle(a + MathX.Pi) * (r + 12f), 1.2f, col.WithAlpha(0.5f * al));
            }
            GlowDisc(c + V2.FromAngle(aim) * front * 0.7f, reach * 0.45f, col, 0.2f * al);
        }

        /// A shot the Spirit Gale turned: a jade dart with a white core and a wind tail.
        void DrawGaleShot(Bullet b, float t)
        {
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), side = dir.Orthogonal();
            Rgba c = Game.SgJade;
            Line(b.Pos - dir * 22f, b.Pos - dir * 4f, 3f, c.WithAlpha(0.3f));
            Line(b.Pos - dir * 12f, b.Pos - dir * 3f, 1.6f, Rgba.White.WithAlpha(0.6f));
            Circle(b.Pos, 7.5f, c.WithAlpha(0.25f), 12);
            SetColor(c);
            Tri(b.Pos + dir * 8f, b.Pos - dir * 3f + side * 4.5f, b.Pos - dir * 3f - side * 4.5f);
            SetColor(Rgba.White.WithAlpha(0.9f));
            Tri(b.Pos + dir * 5f, b.Pos - dir * 1f + side * 2f, b.Pos - dir * 1f - side * 2f);
            Arc(b.Pos, 6f, 1.3f, c.WithAlpha(0.7f), 8, b.Vel.Angle + t * 14f + b.Id, 2.4f);
        }

        /// A robot's Alt state (Minion.Stacks bits), under its model: Overdrive's heat, a Ram charge, a Triage dash.
        void DrawBotAltUnder(Minion m, float t)
        {
            float r = m.Def.Radius;
            V2 c = m.Disp, fwd = V2.FromAngle(m.Aim), side = fwd.Orthogonal();
            if ((m.Stacks & Game.NeBitOverdrive) != 0)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 16f + m.Id);
                Rgba heat = Game.OdHeat;
                GlowDisc(c, r * 3.2f, heat, 0.35f + 0.15f * pulse);
                Circle(c, r * 1.55f, heat.WithAlpha(0.16f + 0.08f * pulse), 24);
                IndRim(c, r * 1.55f + 2f * pulse, 2.5f, heat.WithAlpha(0.75f), 28, 6f + 3f * pulse, t * 4f, MathX.Tau * 0.8f);  // (Views/Models/Indicators.cs)
                IndRim(c, r * 1.85f, 1.5f, new Rgba(1f, 0.85f, 0.35f, 0.6f), 24, 4f, -t * 6f, MathX.Tau * 0.45f);
            }
            if ((m.Stacks & Game.NeBitRam) != 0)
            {
                Rgba amber = Game.BdzAmber;
                Line(c - fwd * (r * 0.5f), c - fwd * (r + 90f), r * 1.9f, amber.WithAlpha(0.07f));  // the wake it leaves
                Line(c - fwd * (r * 0.5f), c - fwd * (r + 60f), r * 1.1f, amber.WithAlpha(0.1f));
                for (int i = -3; i <= 3; i++)  // speed lines streaming off behind it
                {
                    float ph = (t * 6f + NeHash(i + m.Id * 0.1f)) % 1f;
                    V2 a = c - fwd * (r + 6f + 24f * ph) + side * (i * r * 0.36f);
                    Line(a, a - fwd * (30f + 18f * NeHash(i * 3.1f)), i == 0 ? 3.5f : 2.2f, (i % 2 == 0 ? amber : Rgba.White).WithAlpha(0.9f * (1f - ph)));
                }
                for (int i = 0; i < 4; i++)  // dust kicked up
                {
                    float ph = (t * 3f + i * 0.25f) % 1f;
                    V2 a = c - fwd * (r + 20f + 50f * ph) + side * ((i % 2 == 0 ? 1f : -1f) * (r * 0.9f + 14f * ph));
                    Circle(a, 5f + 8f * ph, new Rgba(0.75f, 0.68f, 0.55f, 0.4f * (1f - ph)), 10);
                }
            }
            if ((m.Stacks & Game.NeBitTriage) != 0)
            {
                Rgba g = m.Def.Color;
                Line(c - fwd * (r + 4f), c - fwd * (r + 70f), r * 1.1f, g.WithAlpha(0.18f));
                Line(c - fwd * (r + 2f), c - fwd * (r + 50f), 3f, Rgba.White.WithAlpha(0.6f));
                for (int i = 0; i < 4; i++)
                {
                    V2 at = c - fwd * (r + 14f + i * 16f) + side * ((i % 2 == 0 ? 1f : -1f) * r * 0.6f);
                    NePlus(at, 4f - i * 0.6f, g.WithAlpha(0.85f - i * 0.18f));
                }
            }
        }

        /// Over the robot's model: Overdrive's red-hot muzzle and the heat rising off its vents.
        void DrawBotAltOver(Minion m, float t)
        {
            float r = m.Def.Radius;
            V2 c = m.Disp, fwd = V2.FromAngle(m.Aim), side = fwd.Orthogonal();
            if ((m.Stacks & Game.NeBitRam) != 0)  // the plough of force it leans into: a chevron ahead of it
            {
                Rgba amber = Game.BdzAmber;
                V2 tip = c + fwd * (r + 24f), l = c + fwd * (r * 0.55f) + side * (r * 1.5f), rr = c + fwd * (r * 0.55f) - side * (r * 1.5f);
                SetColor(amber.WithAlpha(0.3f));
                Tri(tip, l, rr);
                Line(l, tip, 4.5f, amber.WithAlpha(0.95f));
                Line(rr, tip, 4.5f, amber.WithAlpha(0.95f));
                Line(l + fwd * 6f, tip - fwd * 4f, 1.6f, Rgba.White.WithAlpha(0.8f));
                Line(rr + fwd * 6f, tip - fwd * 4f, 1.6f, Rgba.White.WithAlpha(0.8f));
            }
            if ((m.Stacks & Game.NeBitOverdrive) == 0)
                return;
            Rgba heat = Game.OdHeat;
            V2 muzzle = c + fwd * (r + 6f) + side * (r * 0.35f);
            float flick = 0.6f + 0.4f * Mathf.Sin(t * 40f + m.Id);
            Circle(muzzle, 5f * flick + 2f, heat.WithAlpha(0.55f), 10);
            Circle(muzzle, 2.5f, new Rgba(1f, 0.95f, 0.6f, 0.95f), 8);
            for (int i = 0; i < 5; i++)  // heat wisps rising off it (screen up)
            {
                float ph = (t * 1.6f + i * 0.2f + m.Id * 0.07f) % 1f;
                float x = (i - 2f) * r * 0.42f + Mathf.Sin(t * 5f + i * 1.7f) * 3f;
                V2 a = c + new V2(x, -r * 0.6f - ph * r * 1.6f);
                Line(a, a + new V2(Mathf.Sin(t * 7f + i) * 2.5f, -7f), 2f, (i % 2 == 0 ? heat : new Rgba(1f, 0.85f, 0.4f)).WithAlpha(0.8f * (1f - ph)));
            }
        }

        /// FxKind.BotOverdrive: sparks bursting off the robot as it heats up.
        void DrawBotOverdriveFx(Effect fx, float f)
        {
            float r = fx.Radius, al = 1f - f;
            Rgba heat = fx.Color;
            Arc(fx.Pos, r * (1.3f + 2.2f * f), 4f * al + 1f, heat.WithAlpha(0.9f * al), 28);
            Arc(fx.Pos, r * (1.1f + 1.4f * f), 2f, new Rgba(1f, 0.9f, 0.5f, 0.8f * al), 24);
            for (int i = 0; i < 12; i++)
            {
                float a = i * MathX.Tau / 12f + NeHash(fx.Pos.X + i) * 0.4f, d0 = r * (1.2f + 2.4f * f), len = 10f * al + 3f;
                V2 dir = V2.FromAngle(a);
                Line(fx.Pos + dir * d0, fx.Pos + dir * (d0 + len), 2f, (i % 2 == 0 ? heat : Rgba.White).WithAlpha(0.9f * al));
            }
            GlowDisc(fx.Pos, r * 4f, heat, 0.5f * al);
        }

        /// FxKind.BotRam: the lane it ploughed (Pos to Pos2) and the taunt's shockwave out to Radius round where it stopped.
        void DrawBotRamFx(Effect fx, float f)
        {
            Rgba amber = fx.Color;
            V2 a = fx.Pos, b = fx.Pos2, d = b - a;
            float len = d.Length, al = 1f - f;
            if (len > 4f)
            {
                V2 dir = d / len, side = dir.Orthogonal();
                float w = 26f;
                Line(a, b, w * 2f, amber.WithAlpha(0.1f * al));
                for (int s = -1; s <= 1; s += 2)  // the scarred edges of the lane
                    Line(a + side * (s * w), b + side * (s * w), 2f, amber.WithAlpha(0.6f * al));
                int puffs = Mathf.Clamp((int)(len / 40f), 2, 12);
                for (int i = 0; i < puffs; i++)  // dust kicked up along it
                {
                    float u = (i + 0.5f) / puffs, sw = (NeHash(i + a.X) - 0.5f) * 2f;
                    V2 at = a + d * u + side * (sw * w * (1f + f));
                    Circle(at, 5f + 9f * f, new Rgba(0.75f, 0.68f, 0.55f, 0.35f * al), 10);
                }
            }
            float ring = fx.Radius * Game.TtEase(Mathf.Min(1f, f * 2.2f));
            Circle(b, ring, amber.WithAlpha(0.08f * al), 40);
            Arc(b, ring, 6f * al + 1.5f, amber.WithAlpha(0.9f * al), 48);
            Arc(b, ring * 0.82f, 2f, Rgba.White.WithAlpha(0.5f * al), 40);
            for (int i = 0; i < 10; i++)  // chevrons pointing in: they come for it
            {
                float ang = i * MathX.Tau / 10f + f * 0.6f;
                V2 dir = V2.FromAngle(ang), sd = dir.Orthogonal(), at = b + dir * (fx.Radius * (0.95f - 0.25f * f));
                Line(at + sd * 7f, at - dir * 8f, 2.5f, amber.WithAlpha(0.85f * al));
                Line(at - sd * 7f, at - dir * 8f, 2.5f, amber.WithAlpha(0.85f * al));
            }
            if (f < 0.35f)
                Circle(b, 30f * (1f - f / 0.35f), Rgba.White.WithAlpha(0.5f * (1f - f / 0.35f)), 16);
        }

        /// FxKind.BotTriage: the dash's streak (Pos to Pos2) and the heal blooming on the player it reached (Radius their id).
        void DrawBotTriageFx(Effect fx, float f)
        {
            Rgba g = fx.Color;
            float al = 1f - f;
            Player q;
            V2 at = game.Players.TryGetValue((int)fx.Radius, out q) ? q.Disp : fx.Pos2;
            float body = q != null ? q.Def.BodyR : 18f;
            if (fx.Pos.DistanceTo(fx.Pos2) > 4f && f < 0.6f)
            {
                float k = 1f - f / 0.6f;
                Line(fx.Pos, fx.Pos2, 12f * k, g.WithAlpha(0.3f * k));
                Line(fx.Pos, fx.Pos2, 2f, Rgba.White.WithAlpha(0.5f * k));
            }
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Clamp01(f * 1.6f - i * 0.18f);
                if (u <= 0f || u >= 1f)
                    continue;
                Arc(at, body + 4f + 48f * Game.TtEase(u), 4f * (1f - u) + 1.5f, g.WithAlpha(0.9f * (1f - u)), 32);
            }
            Circle(at, body + 6f, g.WithAlpha(0.2f * al), 20);
            NePlus(at + new V2(0f, -body - 14f - 22f * f), 11f, g.WithAlpha(al));
            NePlus(at + new V2(0f, -body - 14f - 22f * f), 6f, Rgba.White.WithAlpha(al));
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathX.Tau / 6f + 0.3f;
                NePlus(at + V2.FromAngle(a) * (body + 10f + 30f * f) + new V2(0f, -14f * f), 4.5f, g.WithAlpha(0.9f * al));
            }
            GlowDisc(at, body * 3f, g, 0.4f * al);
        }

        /// A small plus (a heal mark).
        void NePlus(V2 at, float r, Rgba c)
        {
            Line(at - new V2(r, 0f), at + new V2(r, 0f), r * 0.6f, c);
            Line(at - new V2(0f, r), at + new V2(0f, r), r * 0.6f, c);
        }
    }
}
