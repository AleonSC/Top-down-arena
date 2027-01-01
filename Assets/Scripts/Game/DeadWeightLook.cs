using UnityEngine;

namespace Arena
{
    /// Dead Weight's look, the Implosion's Alt (Core/DeadWeight.cs; the one the owner picked, Docs/ImplosionRework.md): a dark circle with its own gravity, the floor
    /// in lumps and blood in balls hanging over it with everyone in it; then a press of rings comes down, the floor gives in, and a moment later gives in again.
    /// All of it drawn from FxKind.DeadWeight's own age. The body floats too: HmMove.DeadWeight (Views/Models/HemoClips.cs).
    public partial class ArenaApp
    {
        const float DwDrop = Game.DeadWeightFall - 0.07f;  // where the coming down begins

        /// ImTick: the two blows.
        void DwTick(Effect fx, ImMove m)
        {
            int n = fx.T >= Game.DeadWeightCrushAt ? 3 : fx.T >= Game.DeadWeightFall ? 2 : fx.T >= Game.DeadWeightRise ? 1 : 0;
            bool mine = Mathf.RoundToInt(fx.Pos2.X) == game.MyId;
            for (; m.Felt < n; m.Felt++)
            {
                if (m.Felt == 0)
                {
                    if (mine)
                        OrbBlow(0f, 2f);
                    continue;
                }
                bool slam = m.Felt == 1;
                foreach (var e in game.Enemies.Values)
                {
                    if (Game.IsHidden(e) || e.Disp.DistanceTo(fx.Pos) > fx.Radius + e.Radius)
                        continue;
                    if (slam)
                    {
                        m.In.Add(e.Id);
                        if (m.Lay.Count < 12)
                            m.Lay.Add(e.Disp);
                    }
                    ImBurst(Orb3(e.Disp, 12f), 24f, e.Id * 7);
                }
                if (In3D)
                    blasts.Add(new BlastSeen { At = fx.Pos, R = fx.Radius, T = juiceClock });  // BodyBlows.cs
                ImFelt(mine, fx.Pos, slam ? 0.1f : 0f, slam ? 14f : 5f);
            }
        }

        /// LiftOf: an enemy hanging in one (its height in `z`), or bouncing under it.
        bool DwHangs(Enemy e, out float z)
        {
            z = 0f;
            foreach (var kv in imMoves)
            {
                var fx = kv.Key;
                if (fx.Kind != FxKind.DeadWeight || fx.T > Game.DeadWeightCrushAt)
                    continue;
                if (fx.T >= Game.DeadWeightFall)
                {
                    if (!kv.Value.In.Contains(e.Id) || e.Def.IsBoss || e.Def.Heavy || Game.Airborne(e))
                        continue;
                    z = 9f * Mathf.Sin(MathX.Pi * OrbLin(fx.T, Game.DeadWeightFall, Game.DeadWeightCrushAt));
                    return true;
                }
                if (fx.T < Game.DeadWeightRise || !Game.Airborne(e) || e.Disp.DistanceTo(fx.Pos) > fx.Radius + e.Radius + 20f)
                    continue;
                float down = OrbLin(fx.T, DwDrop, Game.DeadWeightFall);
                z = (40f + 4f * (e.Id % 3) + 2.5f * Mathf.Sin(juiceClock * 5f + e.Id * 1.7f)) * OrbSoft(e.AirMax - e.AirT, 0f, 0.54f) * (1f - down * down);
                return true;
            }
            return false;
        }

        void DwDraw(Effect fx, ImMove m, float t)
        {
            V2 c = fx.Pos;
            float f = fx.T, R = fx.Radius, age = f - Game.DeadWeightFall;
            float on = OrbSoft(f, 0.06f, Game.DeadWeightRise + 0.1f) * (1f - OrbLin(f, DwDrop, Game.DeadWeightFall)), down = OrbLin(f, DwDrop, Game.DeadWeightFall);
            if (on > 0f)
                DwPull(c, R, on, t);
            if (f > Game.DeadWeightRise && age < 0f)
                DwAloft(c, R, f, down * down, t);
            if (age > -0.1f && age < 0.4f)
                DwPress(c, R, f, t);
            if (age >= 0f)
                DwDown(fx, m, age);
            if (on > 0f && game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) && !p.Downed)
            {
                V2 me = p.Disp;  // (who does it, up off the floor as well)
                EfBegin(me);
                EfDown();
                FanGradient(me, 42f, ImHot.WithAlpha(0.5f * on), ImHot.WithAlpha(0f), 30);
                Arc(me, 24f, 2f, ImPale.WithAlpha(0.7f * on), 30);
                EfUp();
                EfEnd();
                ImInfall((ImHandOf(p, 1) + ImHandOf(p, -1)) * 0.5f, 46f, t, on, 14, 211, 2f);
            }
        }

        /// The circle, and what rises all through it.
        void DwPull(V2 c, float R, float on, float t)
        {
            EfBegin(c);
            EfDown();
            FanGradient(c, R * 1.08f, ImVoid.WithAlpha(0.72f * on), ImVoid.WithAlpha(0.4f * on), 48);
            Arc(c, R, 3.4f, ImHot.WithAlpha(0.95f * on), 64);
            Arc(c, R + 6f, 1.4f, ImPale.WithAlpha(0.6f * on), 64);
            for (int i = 0; i < 24; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 24f + t * 0.7f);
                Line(c + d * (R - (i % 3 == 0 ? 13f : 6f)), c + d * R, 2f, ImHot.WithAlpha(0.8f * on));
            }
            for (int k = 0; k < 9; k++)  // cracks
            {
                float an = k * 0.7f + 0.2f;
                V2 p = c + V2.FromAngle(an) * 12f;
                for (int j = 0; j < 4; j++)
                {
                    an += (OrbRnd(k * 5 + j) - 0.5f) * 1.1f;
                    V2 q = p + V2.FromAngle(an) * (R * 0.2f);
                    Line(p, q, 4f - 0.7f * j, ImVoid.WithAlpha(on));
                    Line(p, q, 1.6f, ImHot.WithAlpha(0.8f * on));
                    p = q;
                }
            }
            EfUp();
            EfEnd();
            EfWave(c, R, 30f, ImHot.WithAlpha(0.5f * on), 52, 0f, MathX.Tau, 0f);
            for (int k = 0; k < 4; k++)
            {
                float u = MathX.Fmod(t * 0.9f + k / 4f, 1f);
                OrbHoop(Orb3(c, 90f * u), R * (1f - 0.12f * u), 0f, 0f, 1.8f, ImHot.WithAlpha(0.65f * on * Mathf.Sin(MathX.Pi * u)), 54);
            }
            for (int i = 0, n = ImMany(44); i < n; i++)
            {
                float u = MathX.Fmod(OrbRnd(i) + t * (0.7f + 0.6f * OrbRnd(i + 9)), 1f);
                V2 p = DwSpot(c, R * 0.95f, i, 0f);
                EfStick(Orb3(p, 110f * u), Orb3(p, 110f * u + 16f), 0.4f, 1.9f, ImHot.WithAlpha(0f), (i % 4 == 0 ? ImPale : ImHot).WithAlpha(0.75f * on * Mathf.Sin(MathX.Pi * u)));
            }
        }

        /// Somewhere in the circle, the same for the same `i`.
        static V2 DwSpot(V2 c, float R, int i, float turn) => c + V2.FromAngle(OrbRnd(i + 30) * MathX.Tau + turn) * (R * Mathf.Sqrt(OrbRnd(i + 60)));

        /// The floor in lumps, and blood in balls, hanging; `dn`: how far down they've come.
        void DwAloft(V2 c, float R, float f, float dn, float t)
        {
            for (int i = 0, n = ImMany(46); i < n; i++)
            {
                float s = Game.DeadWeightRise + 0.3f * OrbRnd(i + 3), up = OrbSoft(f, s, s + 0.5f);
                if (up <= 0f)
                    continue;
                float top = (22f + 66f * OrbRnd(i + 13)) * up * (1f - dn) + 2f * Mathf.Sin(t * 4f + i) * up;
                V2 p = DwSpot(c, R * 0.92f, i + 100, 0.25f * up);
                if (i % 2 == 0)
                    EfShard(Orb3(p, top + 3f), (2.2f + 4f * OrbRnd(i + 43)) * 1.9f, i + t * (0.8f + OrbRnd(i)), ImStone, 0.75f, 0.35f);
                else
                {
                    float r = (2f + 3.6f * OrbRnd(i + 53)) * up, wob = 1f + 0.16f * Mathf.Sin(t * 11f + i);
                    EfBall(p, top + 4f, r * wob + 0.9f, ImDeep, 12);
                    EfBall(p, top + 4f, r * wob, ImWet, 12);
                    EfBall(p + new V2(-r * 0.3f, 0f), top + 4f + r * 0.4f, r * 0.3f, ImPale, 6);
                }
                if (dn > 0f)
                    EfStick(Orb3(p, top + 30f * dn), Orb3(p, top + 4f), 0.4f, 4f, ImHot.WithAlpha(0f), ImPale.WithAlpha(0.8f));
            }
        }

        /// All the weight coming back at once: rings pressed down onto the floor.
        void DwPress(V2 c, float R, float f, float t)
        {
            float a = OrbLin(f, 1f, 1.05f) * (1f - OrbLin(f, 1.2f, 1.5f));
            OrbShaft(c, R * 2f, 190f, ImWet.WithAlpha(0.4f * a));
            for (int k = 0; k < 5; k++)
            {
                float u = OrbLin(f, 0.99f + 0.022f * k, 1.075f + 0.03f * k);
                if (u > 0f && u < 1f)
                    OrbHoop(Orb3(c, 170f * (1f - u * u)), R * (0.98f - 0.1f * k), 0f, 0f, 5f - 0.5f * k, ImPale.WithAlpha(0.95f * a), 54);
            }
            for (int i = 0, n = ImMany(34); i < n; i++)
            {
                float z = 180f * (1f - MathX.Fmod(OrbRnd(i) + t * 5f, 1f));
                V2 p = DwSpot(c, R, i, 0f);
                EfStick(Orb3(p, z + 34f), Orb3(p, z), 0.4f, 4f, ImHot.WithAlpha(0f), ImPale.WithAlpha(0.7f * a));
            }
        }

        /// The floor giving in, twice; the blood and the lumps thrown, and what's left.
        void DwDown(Effect fx, ImMove m, float age)
        {
            V2 c = fx.Pos;
            float R = fx.Radius, stay = fx.Dur - Game.DeadWeightFall - 0.4f, fade = 1f - OrbLin(age, stay, stay + 0.35f);
            if (fade > 0.05f)
            {
                EfBegin(c);
                BxCrater(c, R * 1.08f, age, 6);  // BloodBoxer3D.cs
                EfUp();
                EfEnd();
            }
            ImBlast(c, R * 1.2f, age, 163, 54f, stay);
            ImBlast(c, R * 0.72f, fx.T - Game.DeadWeightCrushAt, 173, 30f, stay - 0.22f);
            for (int k = 0; k < m.Lay.Count; k++)
                ImSplat(m.Lay[k], 30f * OrbEase(age, 0f, 0.1f), fade, 180 + k * 9);
            for (int i = 0, n = ImMany(18); i < n && age < 1f; i++)
            {
                float z = 8f + (90f + 120f * OrbRnd(i + 440)) * age - 420f * age * age;
                if (z > 2f)
                    EfShard(Orb3(c + V2.FromAngle(OrbRnd(i + 400) * MathX.Tau) * (30f + (80f + 120f * OrbRnd(i + 420)) * age), z), 7f + 6f * OrbRnd(i + 460), i + age * 9f, ImStone, 0.7f, 0.35f);
            }
        }
    }
}
