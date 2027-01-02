using UnityEngine;

namespace Arena
{
    /// The Singularity's faction, the Infall, as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): cultists of the void,
    /// stars and holes afloat. A Pulsar's beams stay InfallLook.cs's.
    ///   Debris  a tumbling rock        Void Acolyte  a black hole in its hands    Pulsar  a star in a gyroscope    Graviton  a hulk lifting a well
    ///   Small Well  a black hole      Orbiter  three orbs round a core           Collapsar  a star shrinking as it's hurt
    ///   Lens  a tall lens before it   White Dwarf  a white star, spiked           Implosion  a core closing in
    public partial class ArenaApp
    {
        static readonly Rgba MsVoid = new Rgba(0.05f, 0.03f, 0.09f), MsNight = new Rgba(0.17f, 0.12f, 0.26f);

        /// A flat ring round `c` in the plane of `u` and `v`, from `r0` to `r1` out.
        void MsBand(Vector3 c, Vector3 u, Vector3 v, float r0, float r1, Rgba col, float from = 0f, float span = MathX.Tau, bool edge = false)
        {
            if (gmOn && !edge)
            {
                float am = from + span * 0.5f, off = span > 6.2f ? 0f : (r0 + r1) * 0.5f;  // (a whole ring by its middle)
                GmSolid(GmSoBand, c + (u * Mathf.Cos(am) + v * Mathf.Sin(am)) * off, MsW(c), MsTurn(u) * mU, MsTurn(v) * mU, MsTurn(Vector3.Cross(u, v)), new Vector4(from, span, r0, r1), Mathf.Max(r0, r1) * mU, col, !msPlain, false);
                return;
            }
            for (int k = 0; k < 12; k++)
            {
                float a = from + span * k / 11f;
                Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                MsE(c + d * r0, c + d * r1);
            }
            MsSheet(col, 0f, edge);
        }

        /// A black hole at `c`: a black ball with a lit rim, a tilted disc of violet and pink wheeling round it in arms.
        void MsHole(Vector3 c, float R, float t, float hot)
        {
            Vector3 u = V3(0.94f, 0f, -0.34f), v = V3(0f, 1f, 0f);
            for (int k = 0; k < 3; k++)
            {
                float a0 = -t * 4f + k * MathX.Tau / 3f;
                for (int i = 0; i < 11; i++)
                {
                    float f = i / 10f, a = a0 - f * 2.4f, rr = R * (1.25f + f * 1.25f), w = R * 0.42f * (1f - f * 0.8f);
                    Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    MsE(c + d * (rr - w), c + d * (rr + w));
                }
                MsSheet((k == 0 ? InfPink : InfViolet).Mix(Rgba.White, 0.15f + 0.4f * hot), 0f, false);
            }
            MsBand(c, u, v, R * 1.06f, R * 1.3f, InfPink.Mix(Rgba.White, 0.35f + 0.4f * hot));
            MsBlob(c.x, c.y, c.z, R, R, R, InfVoid);
        }

        /// Debris: a dark rock with violet in its cracks, tumbling at you, two chips drifting with it.
        void MsDebris(Enemy e, Rgba col, float t)
        {
            if (BmDebris(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float rot = t * 2.4f + e.Id * 1.7f, z = 21f + Mathf.Sin(t * 3f + e.Id) * 1.5f;
            Rgba stone = new Rgba(0.27f, 0.22f, 0.36f);
            msFlat = true;
            msGloss = 0.1f;
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = MsRound(-rot * 0.7f + k * 2.6f, 23f, z + (k == 0 ? 9f : -7f));
                MsRock(p, 4f, 4f, 3.6f, k + 3 + e.Id % 3, stone, 6);
            }
            MsPart(V3(0f, 0f, z), rot, 0.3f);
            MsRock(Vector3.zero, 18f, 16f, 16f, e.Id % 5 + 2, stone, 9);
            MsRock(V3(10f, 6f, 7f), 7f, 7f, 6f, 4, stone.Mix(Rgba.White, 0.08f), 6);
            m3Bias = 3f;
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.571f + 0.4f;
                Vector3 d = MsArcXZ(a, 1f), q = MsArcXZ(a + 1.571f, 1f);
                MsVein(d * 16.6f + V3(0f, -6f, 0f), d * 17f + q * 3f, 1f, col);
                MsVein(d * 17f + q * 3f, d * 16f + V3(0f, 7f, 0f) - q * 2f, 1f, col);
            }
            m3Bias = 0f;
            msFlat = false;
            MsWhole();
        }

        /// The Void Acolyte: a hooded robe, a tiny black hole between its hands that swells as it winds up.
        void MsVoidAcolyte(Enemy e, Rgba col, float t)
        {
            if (BmVoidAcolyte(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f, R = 4.6f + 3.4f * wind;
            Rgba robe = MsNight.Mix(col, 0.16f), deep = MsVoid.Mix(col, 0.08f), trim = col.Mix(InfViolet, 0.25f);
            float b = MsRobe(e, robe, deep, trim, t);
            Vector3 c = V3(21f, 0f, 29f + b);
            MsSleeves(c + V3(-4f, R + 4f, -2f), c + V3(-4f, -R - 4f, -2f), robe, new Rgba(0.72f, 0.6f, 0.8f), b);
            MsHole(c, R, t, wind);
            MsHood(robe, trim, col.Mix(Rgba.White, 0.45f), b);
        }

        /// The Pulsar: a neutron star afloat in two turning hoops, red at its poles where the beams leave.
        void MsPulsar(Enemy e, Rgba col, float t)
        {
            if (BmPulsar(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            bool live = e.Phase == 1 || e.Phase == 2;
            float z = 24f + Mathf.Sin(t * 2f + e.Id) * 1.4f, spin = t * (live ? 9f : 3f), pulse = live ? 0.5f + 0.5f * Mathf.Sin(t * 20f) : 0f;
            Vector3 c = V3(0f, 0f, z);
            MsGlow(0f, 0f, z, 19f + 2f * pulse, 19f + 2f * pulse, 19f + 2f * pulse, InfCyan.WithAlpha(0.13f + 0.1f * pulse));
            msGloss = 1f;
            MsBlob(0f, 0f, z, 11.5f, 11.5f, 11.5f, new Rgba(0.35f, 0.6f, 0.85f).Mix(Rgba.White, 0.25f + 0.4f * pulse));
            m3Bias = 2f;
            for (int k = 0; k < 3; k++)                                          // bands of light round it
            {
                float x = (k - 1) * 6f, r = Mathf.Sqrt(Mathf.Max(0f, 11.9f * 11.9f - x * x));
                for (int i = 0; i < 12; i++)
                {
                    float a = MathX.Tau * i / 11f;
                    Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a)) * (r + 0.2f);
                    MsE(c + d + V3(x - 0.8f, 0f, 0f), c + d + V3(x + 0.8f, 0f, 0f));
                }
                MsSheet(InfCyan.Mix(Rgba.White, 0.5f), 0f, false);
            }
            m3Bias = 0f;
            for (int k = 0; k < 2; k++)                                          // the hoops, turning about its axis and across it
            {
                float a = spin + k * 1.571f, R = 17f + k * 3.4f;
                Vector3 u = k == 0 ? V3(1f, 0f, 0f) : V3(Mathf.Cos(a * 0.6f), Mathf.Sin(a * 0.6f), 0f), v = k == 0 ? V3(0f, Mathf.Cos(a), Mathf.Sin(a)) : V3(0f, 0f, 1f);
                for (int i = 0; i < 12; i++)
                {
                    float q = MathX.Tau * i / 12f, q2 = MathX.Tau * (i + 1) / 12f;
                    MsLimb(c + (u * Mathf.Cos(q) + v * Mathf.Sin(q)) * R, c + (u * Mathf.Cos(q2) + v * Mathf.Sin(q2)) * R, 1.2f, 1.2f, k == 0 ? MsPlate : col, 5);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(s * 12f, 0f, z), V3(s * 21f, 0f, z), 3f, 2f, MsGun, 8);
                MsGlow(s * 23f, 0f, z, live ? 4f + pulse : 2.4f, live ? 4f + pulse : 2.4f, live ? 4f + pulse : 2.4f, live ? InfRed.Mix(Rgba.White, 0.3f * pulse) : InfCyan);
            }
        }

        /// The Graviton: a squat hulk in void plate, a reactor on its back, a well wheeling over its right hand, lifted as it winds up.
        void MsGraviton(Enemy e, Rgba col, float t)
        {
            if (BmGraviton(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float lift = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 16f) : 0f;
            Rgba cloth = MsNight, plate = MsNight.Mix(col, 0.4f), dark = MsVoid.Mix(col, 0.12f);
            float b = MsLegs(e, 16f, 7f, 4.6f, cloth, plate, dark, 7f);
            MsTorso(cloth, plate, dark, b, 1.2f);
            msGloss = 0.7f;
            MsBox(-11f, 0f, 28f + b, 4.4f, 8f, 8f, 1.6f, dark);
            MsGlow(-15.4f, 0f, 28f + b, 1f, 4f, 4f, col.Mix(Rgba.White, 0.3f));
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-11f, s * 6f, 34f + b), V3(-14f, s * 9f, 45f + b), 2f, 1.6f, plate, 7);
                MsGlow(-14.4f, s * 9.4f, 46.4f + b, 1.9f, 1.9f, 1.9f, col);
            }
            Vector3 hand = V3(17f, 9f, 24f + b + lift * 10f);
            MsHands(hand, V3(9f, -17f, 15f + b), cloth, plate, b, 1.2f);
            MsBlob(9f, -17f, 15f + b, 4.6f, 4.4f, 4.4f, plate);
            MsHole(hand + V3(2f, 0f, 11f), 5.6f, t, lift);
            MsHelm(plate, col.Mix(Rgba.White, 0.4f), dark, b, 3f);
        }

        void MsSmallWell(Enemy e, Rgba col, float t)
        {
            if (!BmSmallWell(e, t))  // (made in Blender: InfallBlender.cs)
                MsHole(V3(0f, 0f, 20f), 13f, t, 0f);
        }

        /// The Orbiter: a dark core with an eye, three orbs wheeling round it at the distance they hit; the one it throws flares toward you.
        void MsOrbiter(Enemy e, Rgba col, float t)
        {
            if (BmOrbiter(e, col, t))  // (made in Blender: InfallBlender.cs)
                return;
            float z = 23f + Mathf.Sin(t * 2.4f + e.Id) * 1.2f, R = Game.OrbiterOrbit / mU;
            msGloss = 0.9f;
            MsBlob(0f, 0f, z, 14f, 14f, 14f, MsNight.Mix(col, 0.12f));
            for (int k = 0; k < 6; k++)                                           // plates over it
            {
                float a = k * MathX.Tau / 6f + 0.52f;
                Vector3 d = MsRound(a, 1f, 0f);
                MsSpike(V3(0f, 0f, z) + d * 11f + V3(0f, 0f, 6f), V3(0f, 0f, z) + d * 21f + V3(0f, 0f, 13f), 4f, MsNight.Mix(col, 0.35f), 5);
            }
            m3Bias = 4f;
            MsGlow(11.6f, 0f, z + 1f, 3.4f, 6f, 6f, col.Mix(Rgba.White, 0.3f));
            m3Bias = 5.6f;
            MsGlow(14.4f, 0f, z + 1f, 1.6f, 2.4f, 3.8f, InfVoid);
            m3Bias = 0f;
            int gone = (e.Phase + 2) % 3;
            float regrow = Mathf.Clamp01(e.SeenT / 0.9f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = MsRound(t * 3f + k * MathX.Tau / 3f + e.Id - e.Facing, R, z);
                float sz = (k == gone ? 7.6f * regrow : 7.6f);
                if (sz < 0.8f)
                    continue;
                MsGlow(at.x, at.y, at.z, sz * 1.8f, sz * 1.8f, sz * 1.8f, col.WithAlpha(0.2f));
                MsBlob(at.x, at.y, at.z, sz, sz, sz, col.Mix(Rgba.White, 0.15f));
            }
            if (e.Winding)
            {
                float fl = 0.6f + 0.4f * Mathf.Sin(t * 30f);
                MsGlow(R, 0f, z, 20f * fl, 20f * fl, 20f * fl, col.WithAlpha(0.3f));
                MsGlow(R, 0f, z, 9f, 9f, 9f, Rgba.White);
            }
        }

        /// The Collapsar: a pink star in broken plates that shrinks and darkens as it's hurt, its core showing through.
        void MsCollapsar(Enemy e, Rgba col, float t)
        {
            if (BmCollapsar(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float hp = e.MaxHp > 0f ? Mathf.Clamp01(e.Hp / e.MaxHp) : 1f, hurt = 1f - hp, R = 21f * (0.6f + 0.4f * hp), z = 28f + Mathf.Sin(t * 1.6f + e.Id);
            MsGlow(0f, 0f, z, R * 1.35f, R * 1.35f, R * 1.35f, InfPink.WithAlpha(0.1f + 0.08f * hurt));
            msGloss = 0.7f;
            MsBlob(0f, 0f, z, R * 0.8f, R * 0.8f, R * 0.8f, col.Mix(Rgba.White, 0.2f).Mix(InfVoid, hurt * 0.85f));
            msFlat = true;
            for (int k = 0; k < 10; k++)                                          // its crust, coming apart
            {
                float a = k * 2.4f - t * 0.5f, v = -0.75f + 1.5f * (k + 0.5f) / 10f, h = Mathf.Sqrt(1f - v * v), out1 = R * (0.86f + 0.16f * hurt);
                MsRock(V3(Mathf.Cos(a) * h * out1, Mathf.Sin(a) * h * out1, z + v * out1), R * 0.32f, R * 0.32f, R * 0.3f, k + 3, MsNight.Mix(col, 0.3f), 6);
            }
            msFlat = false;
            Vector3 c = V3(0f, 0f, z);
            for (int k = 0; k < 2; k++)
            {
                float a = -t * 1.5f + k * 2f;
                MsBand(c, V3(Mathf.Cos(a), Mathf.Sin(a), 0.3f * (k == 0 ? 1f : -1f)), V3(-Mathf.Sin(a), Mathf.Cos(a), 0f), R * 1.32f, R * 1.46f, InfPink.Mix(Rgba.White, 0.25f), 0f, 4.2f);
            }
        }

        /// The Lens: a hooded walker holding a tall lens of cyan glass before it in both hands.
        void MsLens(Enemy e, Rgba col, float t)
        {
            if (BmLens(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            Rgba robe = new Rgba(0.18f, 0.22f, 0.32f).Mix(col, 0.1f), deep = new Rgba(0.11f, 0.13f, 0.2f), rim = InfCyan.Mix(Rgba.White, 0.25f);
            float b = MsRobe(e, robe, deep, col.Mix(Rgba.White, 0.1f), t), x = 22f, z = 28f, ry = 27f, rz = 24f;
            MsSleeves(V3(x - 2f, 13f, 17f + b), V3(x - 2f, -13f, 17f + b), robe, new Rgba(0.6f, 0.66f, 0.76f), b);
            MsHood(robe, col, rim, b);
            for (int i = 0; i < 16; i++)                                          // the frame
            {
                float a = MathX.Tau * i / 16f, a2 = MathX.Tau * (i + 1) / 16f;
                MsLimb(V3(x, Mathf.Cos(a) * ry, z + Mathf.Sin(a) * rz), V3(x, Mathf.Cos(a2) * ry, z + Mathf.Sin(a2) * rz), 1.6f, 1.6f, rim, 6);
            }
            msGloss = 1f;
            m3Bias = 2f;
            MsBlob(V3(x, 0f, z), Vector3.right, Vector3.up, Vector3.forward, 5f, ry - 1f, rz - 1f, InfCyan.WithAlpha(0.3f), false);
            float g = 0.62f + 0.08f * Mathf.Sin(t * 4f + e.Id);
            m3Bias = 6f;
            MsVein(V3(x + 4.4f, -ry * 0.55f * g, z + rz * g * 0.75f), V3(x + 5f, -ry * 0.75f * g, z - rz * 0.1f), 1.2f, Rgba.White);
            MsGlow(x + 4f, -ry * 0.62f * g, z - rz * 0.35f, 1f, 1.4f, 1.6f, Rgba.White);
            m3Bias = 0f;
        }

        /// A star's spikes: six round it and up and down, `len` past `R`, wheeling.
        void MsRays(Vector3 c, float R, float len, float spin, Rgba col, float thick)
        {
            for (int k = 0; k < 4; k++)
                MsSpike(c + MsRound(spin + k * 1.571f, R * 0.7f, 0f), c + MsRound(spin + k * 1.571f, R + len, 0f), thick, col, 5);
            MsSpike(c + V3(0f, 0f, R * 0.7f), c + V3(0f, 0f, R + len), thick, col, 5);
            MsSpike(c - V3(0f, 0f, R * 0.7f), c - V3(0f, 0f, R + Mathf.Min(len, c.z - R - 1f)), thick, col, 5);
        }

        /// The White Dwarf: a small white star, spiked; it swells and blazes before its pulse.
        void MsWhiteDwarf(Enemy e, Rgba col, float t)
        {
            if (BmWhiteDwarf(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float flash = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.WhiteFlash) : 0f, R = 14f * (0.85f + 0.3f * flash), z = 25f + Mathf.Sin(t * 3f + e.Id) * 1.4f;
            Vector3 c = V3(0f, 0f, z);
            for (int k = 0; k < 2; k++)
            {
                float g = R * (1.35f + 0.35f * k) * (1f + 0.5f * flash);
                MsGlow(0f, 0f, z, g, g, g, InfCyan.Mix(Rgba.White, 0.6f).WithAlpha(0.12f + 0.12f * flash));
            }
            MsRays(c, R, 9f + 10f * flash, t * 2.6f, InfCyan.Mix(Rgba.White, 0.55f), 3.4f);
            msGloss = 0.2f;
            MsBlob(0f, 0f, z, R, R, R, new Rgba(0.93f, 0.97f, 1f).Mix(Rgba.White, flash));
            Vector3 u = V3(0.9f, 0f, 0.43f), v = V3(0f, 1f, 0f);
            MsBand(c, u, v, R * 1.25f, R * 1.42f, InfCyan.Mix(Rgba.White, 0.2f));
        }

        /// An Implosion: rings closing in on a black core that shrinks to nothing.
        void MsImplosion(Enemy e, Rgba col, float t)
        {
            if (BmImplosion(e, t))  // (made in Blender: InfallBlender.cs)
                return;
            float k = Mathf.Clamp01(e.SeenT / Game.ImplosionTime), u = MsUnits / e.Radius, R = Mathf.Lerp(12f, 3f, k) * u;
            Vector3 c = V3(0f, 0f, 20f);
            MsGlow(0f, 0f, 20f, 15f * u * 0.8f, 15f * u * 0.8f, 15f * u * 0.8f, Rgba.White.WithAlpha(0.12f + 0.25f * k));
            for (int i = 0; i < 3; i++)
            {
                float ring = MathX.Fmod(t * 2.2f + i / 3f, 1f), rr = R + 26f * (1f - ring), a = i * 1.05f;
                MsBand(c, V3(Mathf.Cos(a), Mathf.Sin(a), 0f), V3(-Mathf.Sin(a) * 0.5f, Mathf.Cos(a) * 0.5f, 0.86f), rr, rr + 2.4f * ring + 0.4f, InfPink.Mix(Rgba.White, ring * 0.6f));
            }
            MsBlob(0f, 0f, 20f, R, R, R, InfVoid);
        }

        /// On the floor: a well's pull drawn in, an Orbiter's circle, where a Lens bends shots (a White Dwarf's pulse: DrawFoeZone, ZoneLook.cs).
        void MsInfallTells(Enemy e, V2 pos, float r, float t)
        {
            switch (e.Type)
            {
                case EnemyType.SmallWell:
                    for (int k = 0; k < 3; k++)
                    {
                        float ring = MathX.Fmod(t * 0.9f + k / 3f, 1f);
                        Arc(pos, Game.SmallWellDriftRange * 0.45f * (1f - ring) + r, 1.2f, InfViolet.WithAlpha(0.3f * ring), 32);
                    }
                    Circle(pos, Game.SmallWellBendRange, InfViolet.WithAlpha(0.035f), 32);
                    break;
                case EnemyType.Orbiter: Arc(pos, Game.OrbiterOrbit, 1f, InfViolet.WithAlpha(0.18f), 28); break;
                case EnemyType.Lens: Arc(pos, Game.LensRange + r, 1.2f, InfCyan.WithAlpha(0.16f), 24, e.Facing - Game.LensArc, Game.LensArc * 2f); break;
                case EnemyType.Implosion:
                    for (int k = 0; k < 3; k++)
                    {
                        float ring = MathX.Fmod(t * 2.2f + k / 3f, 1f);
                        Arc(pos, Game.ImplosionDriftRange * 0.4f * (1f - ring) + 6f, 1.6f, InfPink.WithAlpha(0.6f * ring), 40);
                    }
                    break;
            }
        }
    }
}
