using UnityEngine;

namespace Arena
{
    /// The Healer's Revolver rounds in flight and where they land, with Visual effects on: a brass magnum round with glowing green grooves,
    /// spinning, two threads of vapour wound round its path by the rifling. Drawing only (the rounds are Core/Weapons.cs
    /// FireRevolver and Core/PistolWhip.cs FanRound; the gun's own kick and smoke GunBowLooks.cs).
    public partial class ArenaApp
    {
        static readonly Rgba RevGreen = new Rgba(0.32f, 1f, 0.55f), RevHot = new Rgba(0.9f, 1f, 0.93f), RevBrass = new Rgba(1f, 0.8f, 0.36f);

        /// A tail behind the round, `len` px at most (never longer than it has flown): soft edges, `w` px to each side at the round, gone at its end.
        void RevTail(V2 at, V2 dir, float len, float w, Rgba c, float alpha)
        {
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                float f0 = 1f - i / (float)n, f1 = 1f - (i + 1) / (float)n;
                Ribbon(at - dir * (len * (1f - f0)), at - dir * (len * (1f - f1)), w * f0, w * f1, c.WithAlpha(alpha * f0 * f0), c.WithAlpha(alpha * f1 * f1));
            }
        }

        /// Two threads of vapour wound round the path by the barrel's rifling, widening and thinning behind the round.
        void RevRifling(V2 at, V2 dir, float len, float wide, float phase, Rgba c, float alpha)
        {
            V2 side = dir.Orthogonal();
            int n = Mathf.Max(4, (int)(len / 6f));
            for (int s = 0; s < 2; s++)
            {
                V2 prev = at;
                for (int i = 1; i <= n; i++)
                {
                    float f = i / (float)n, a = alpha * (1f - f);
                    V2 pt = at - dir * (len * f) + side * (Mathf.Sin(phase - f * len * 0.13f + s * MathX.Pi) * wide * (0.45f + 0.55f * f));
                    Ribbon(prev, pt, 1.7f, 1.7f, c.WithAlpha(a), c.WithAlpha(alpha * (1f - f) * 0.95f));
                    prev = pt;
                }
            }
        }

        /// The round (ShotLooks.cs DrawWeaponShot): its trails, then its model in the 3D view, or a flat one top-down.
        void DrawRevolverRound(Bullet b, V2 dir, float t)
        {
            float k = b.Radius / 6f, flown = Mathf.Max(0f, (b.Life0 - b.Life) * b.Vel.Length), roll = t * 26f + b.Id;
            V2 tail = b.Pos - dir * (6f * k), side = dir.Orthogonal();
            RevTail(tail, dir, Mathf.Min(flown, 120f * k), 7f * k, RevGreen, 0.5f);
            RevRifling(tail, dir, Mathf.Min(flown, 110f * k), 8f * k, t * 30f + b.Id, RevGreen, 0.75f);
            RevTail(tail, dir, Mathf.Min(flown, 80f * k), 2.8f * k, RevHot, 0.95f);
            if (ShotFlies("RevMagnum", b, ThrownFile))  // (the 3D view: Views/Models/ShotModels.cs)
            {
                wpTint = Rgba.White; wpHot = default(Rgba);  // (its own colours, not the last weapon's)
                ShotPart("RevMagnum", b, b.Pos, dir.Angle, k, 0f, roll);
                return;
            }
            float l = 10f * k, h = 4f * k;
            SetColor(RevBrass);
            Quad(b.Pos + dir * (l * 0.3f) + side * h, b.Pos + dir * (l * 0.3f) - side * h, b.Pos - dir * l - side * h, b.Pos - dir * l + side * h);
            Tri(b.Pos + dir * (l * 1.3f), b.Pos + dir * (l * 0.3f) + side * h, b.Pos + dir * (l * 0.3f) - side * h);
            Line(b.Pos - dir * (l * 0.55f) + side * h, b.Pos - dir * (l * 0.55f) - side * h, 2.2f * k, RevGreen);
            Circle(b.Pos + dir * (l * 0.8f), h * 0.45f, RevHot, 8);
        }

        /// Its glow in the glow pass: green round it, white-hot at the nose.
        void RevolverRoundGlow(Bullet b)
        {
            float k = b.Radius / 6f;
            V2 dir = b.Vel.Normalized();
            GlowDisc(b.Pos, 22f * k, RevGreen, 0.45f);
            GlowDisc(b.Pos + dir * (7f * k), 9f * k, RevHot, 0.55f);
        }

        /// A round has struck an enemy: a starred flash, an arc of light thrown back, and sparks punched through the far side.
        void RevolverRoundHit(ShotSeen s, V2 dir, float crowd)
        {
            float k = s.Radius / 6f;
            AddPart(new Part { Kind = PMuzzle, Pos = s.Pos, Rot = dir.Angle, Life = 0.12f, Max = 0.12f, Size = 34f * k, Col = RevGreen });
            AddPart(new Part { Kind = PSnap, Pos = s.Pos - dir * (4f * k), Rot = dir.Angle + MathX.Pi, Life = 0.2f, Max = 0.2f, Size = 30f * k, Col = RevGreen, A0 = 1f, A1 = 2.2f });
            int n = crowd < 3f ? 9 : crowd < 6f ? 4 : 1;
            for (int i = 0; i < n; i++)
            {
                float a = dir.Angle + Rnd(-0.55f, 0.55f) + (i % 3 == 2 ? MathX.Pi : 0f), life = Rnd(0.16f, 0.34f);
                AddPart(new Part { Kind = PSpark, Pos = s.Pos, Vel = V2.FromAngle(a) * Rnd(160f, 420f), Life = life, Max = life, Size = 2.4f * k, Col = i % 2 == 0 ? RevBrass : RevGreen });
            }
        }
    }
}
