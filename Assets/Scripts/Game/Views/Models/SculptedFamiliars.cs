using UnityEngine;

namespace Arena
{
    /// The minions that are things rather than creatures, sculpted (SculptedMinions.cs): the Sentry, the walls of blocks and basalt golems,
    /// the storm cloud, the lantern, the Arcanist's shards, blades, glyphs and book, the scythes, crystals and lights.
    public partial class ArenaApp
    {
        // How the Sentry stands this frame (DrawSentryBody sets it for its figure)
        float msGunAng, msGunOpen, msGunHead, msGunEye, msGunKick, msGunShot;
        int msGunBarrel;
        bool msGunWarn, msGunBlink;

        void MsFamiliar(Minion m, Enemy e, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.Turret: MsSentry(m, t); break;
                case MinionKind.VectorBlock: MsVectorBlock(m); break;
                case MinionKind.BasaltGolem: MsBasalt(m, e, t); break;
                case MinionKind.Nimbus: MsNimbus(m, t); break;
                case MinionKind.SoulLantern: MsLantern(m, t); break;
                case MinionKind.OrbitShard: MsShard(m, t); break;
                case MinionKind.DancingBlade: MsDancer(m, t); break;
                case MinionKind.Glyph: MsGlyph(m, t); break;
                case MinionKind.Grimoire: MsTome(m, t); break;
                case MinionKind.TwinScythe: MsScythe(TwinScytheCol(m), 38f, 0f); break;
                case MinionKind.ThrownScythe: MsScythe(DuskCol, 58f, 0f); MsScythe(DawnCol, 58f, Mathf.PI); break;
                case MinionKind.ClotCrystal: MsGarnet(m, t); break;
                case MinionKind.StormOrb: MsStormOrb(m, t); break;
                case MinionKind.BileBall: MsBile(m, t); break;
                case MinionKind.LightOrb: MsLightOrb(m, t); break;
                case MinionKind.Sprite: case MinionKind.Wisp: MsWisp(m, t); break;
            }
        }

        // --- The Sentry ---------------------------------------------------------------------------------------------------

        /// Three legs folding out, a turning head with twin barrels that kick, an eye; before it lands, its pod.
        void MsSentry(Minion m, float t)
        {
            Rgba cy = Game.SentryColor, eye = msGunWarn ? (msGunBlink ? SnAmber : SnAmber.Darkened(0.5f)) : cy, dark = SnSteel0.Mix(SnSteel1, 0.5f), plate = SnSteel2.Mix(MWhite, 0.15f);
            float o = Mathf.Clamp01(msGunOpen), h = 9f + 9f * o;
            msGloss = 0.9f;
            if (msGunOpen <= 0f)
            {
                MsO(0f, 2f, 6f, 6f); MsO(0f, 6f, 10f, 10f); MsO(0f, 18f, 10f, 10f); MsO(0f, 25f, 6f, 6f); MsO(0f, 28f, 1.4f, 1.4f); MsLathe(SnSteel1, 16);
                MsBand(V3(0f, 0f, 12f), Vector3.right, Vector3.up, 9.6f, 11.4f, cy);
                for (int k = 0; k < 3; k++)
                    MsSpike(MsRound(k * 2.094f, 9f, 18f), MsRound(k * 2.094f, 15f, 27f), 2.2f, dark, 5);
                return;
            }
            float back = m.Id * 1.9f - msGunAng;
            for (int k = 0; k < 3; k++)
            {
                float a = -back + k * 2.094f;
                Vector3 hip = MsRound(a, 5f, h - 2f), knee = MsRound(a, 7f + 7f * o, h + 1f), foot = MsRound(a, 7f + 13f * o, 1f);
                MsLimb(hip, knee, 2.4f, 2.2f, dark, 8); MsLimb(knee, foot, 2.2f, 1.6f, plate, 8);
                MsBlob(foot.x, foot.y, 1.2f, 3.4f, 3.4f, 1.4f, dark);
                m3Bias = 1f; MsBlob(knee.x, knee.y, knee.z, 2.7f, 2.7f, 2.7f, dark); MsGlow(knee.x, knee.y, knee.z + 2.2f, 1.1f, 1.1f, 0.8f, cy); m3Bias = 0f;
            }
            MsO(0f, h - 5f, 5f, 5f); MsO(0f, h - 2f, 9f, 9f); MsO(0f, h + 1f, 9f, 9f); MsO(0f, h + 3f, 5f, 5f); MsLathe(SnSteel1, 16);
            MsBand(V3(0f, 0f, h - 0.6f), Vector3.right, Vector3.up, 8.6f, 10f, cy);
            float s = msGunHead;
            MsPart(V3(0f, 0f, h + 3f + 7f * s), 0f);
            MsBox(-1.5f * s, 0f, 0f, 9f * s, 8f * s, 6f * s, 2.6f * s, plate);
            MsBox(-11f * s, 0f, 0f, 3f * s, 5f * s, 4f * s, 1.2f * s, dark);
            m3Bias = 1f;
            MsBox(7f * s, 0f, 1.6f * s, 1.6f * s, 5f * s, 3.4f * s, 0.9f * s, dark);
            for (int k = -1; k <= 1; k += 2)
                MsVein(V3(-9f, k * 8.2f, 2.6f) * s, V3(5f, k * 8.2f, 2.6f) * s, 0.8f * s, cy);
            m3Bias = 2f;
            MsGlow(8.6f * s, 0f, 2f * s, 1.2f * s, 2.6f * s, 2f * s, eye.Mix(dark, 1f - msGunEye));
            m3Bias = 0f;
            for (int b = 0; b < 2; b++)
            {
                float y = b == 0 ? 4.4f : -4.4f, r = b == msGunBarrel ? msGunKick : 0f;
                MsLimb(V3(4f - r, y, -2f) * s, V3(20f - r, y, -2f) * s, 1.9f * s, 1.7f * s, SnSteel1, 9);
                MsLimb(V3(18f - r, y, -2f) * s, V3(22f - r, y, -2f) * s, 2.4f * s, 2.4f * s, dark, 9);
                if (b == msGunBarrel && msGunShot < 0.07f)
                {
                    float k = 1f - msGunShot / 0.07f;
                    MsGlow(24f * s, y * s, -2f * s, (3f + 6f * k) * s, 3.4f * k * s, 3.4f * k * s, SnHot);
                }
            }
            MsLimb(V3(-6f, -4f, 5f) * s, V3(-7f, -4.6f, 13f) * s, 0.6f, 0.4f, dark, 5); MsGlow(-7f * s, -4.6f * s, 13.4f * s, 1f, 1f, 1f, eye);
            MsWhole();
        }

        // --- Walls --------------------------------------------------------------------------------------------------------

        /// One tile of a Vector Wall: a dark slab of glass with lit edges, brighter the more it can still soak.
        void MsVectorBlock(Minion m)
        {
            const float w = 17f, d = 7f, h = 15f;
            Rgba ink = EngInk.Mix(EngPlate, 0.45f * (1f - Mathf.Clamp01(m.GuardFrac)));
            msGloss = 1f;
            MsBox(0f, 0f, h, d, w - 0.6f, h, 1.6f, EngPlate.Mix(EngInk, 0.16f));
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(s * d, 0f, h, 0.7f, w - 5f, h - 4f, 0.4f, EngPlate.Mix(EngInk, 0.34f));
                MsVein(V3(s * d, -w, 2f * h), V3(s * d, w, 2f * h), 0.7f, ink); MsVein(V3(s * d, -w, 1f), V3(s * d, w, 1f), 0.7f, ink);
                for (int q = -1; q <= 1; q += 2)
                    MsVein(V3(s * d, q * w, 1f), V3(s * d, q * w, 2f * h), 0.7f, ink);
                MsVein(V3(s * (d + 0.8f), -w * 0.4f, h - 5f), V3(s * (d + 0.8f), 0f, h + 4f), 0.7f, ink); MsVein(V3(s * (d + 0.8f), 0f, h + 4f), V3(s * (d + 0.8f), w * 0.4f, h - 5f), 0.7f, ink);
            }
            m3Bias = 0f;
        }

        /// A basalt golem, arms crossed before it: the quarry's golem in black stone, ember light in its cracks, wider with every hit.
        void MsBasalt(Minion m, Enemy e, float t)
        {
            float dmg = 1f - Mathf.Clamp01(m.GuardFrac), heat = Mathf.Clamp01(0.45f + dmg * 0.7f);
            Rgba ember = GwEmber.Mix(GwHot, 0.5f + 0.3f * Mathf.Sin(t * 3f + m.Id)).Mix(GwDark, 1f - heat);
            MsGolem(e, GwLight.Mix(GwDust, 0.12f), V3(17f, 7f, 27f), V3(19f, -7f, 21f), 0f, t, ember.WithAlpha(1f));
            m3Bias = 3f;
            int cracks = Mathf.Min(8, (int)(dmg * 8f + 0.0001f));                                                                    // a new crack every eighth of its health
            for (int i = 0; i < cracks; i++)
            {
                float a = GwCrack(1, i, 0) * 1.5f, z = 24f + (i * 37 % 13);
                MsVein(MsRound(a, 14.6f, z), MsRound(a + 0.3f, 14f, z + 6f), 0.5f + dmg * 0.4f, GwEmber); MsVein(MsRound(a + 0.3f, 14f, z + 6f), MsRound(a + 0.1f, 11f, z + 11f), 0.5f + dmg * 0.4f, GwEmber);
            }
            m3Bias = 0f;
        }

        // --- What floats ----------------------------------------------------------------------------------------------------

        /// The storm cloud, high over its rain: heaped puffs, dark under and lit on top, two eyes; the rain falling from it.
        void MsNimbus(Minion m, float t)
        {
            const float z = 74f;
            bool hot = mWhite > 0f;
            float bob = Mathf.Sin(t * 2f) * 2f, r = (game.Players.TryGetValue(m.Owner, out var owner) ? Game.NimbusRainRadius(owner) : Game.NimbusRain) * 0.8f;
            int n = msSeg < 0.8f ? 14 : 30;
            for (int i = 0; i < n; i++)                                                                                                 // rain, from its belly to the floor
            {
                float a = i * 2.4f, q = Mathf.Sqrt((i + 0.5f) / n), f = MathX.Fmod(t * 1.9f + i * 0.37f, 1f), top = z - 8f, y = top - (top + 10f) * f;
                Vector3 at = V3(Mathf.Cos(a) * q * Mathf.Lerp(26f, r, f), Mathf.Sin(a) * q * Mathf.Lerp(26f, r, f), Mathf.Max(0f, y));
                MsGlow(at.x, at.y, at.z + 5f, 0.5f, 0.5f, 5.5f, RainColor.WithAlpha(0.7f));
            }
            msGloss = 0.05f;
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.898f + t * 0.1f;
                MsBlob(Mathf.Cos(a) * 17f, Mathf.Sin(a) * 21f, z - 4f + bob, 13f, 13f, 9f, CloudBelly.Mix(CloudMid, 0.35f));
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + 0.4f + t * 0.14f;
                MsBlob(Mathf.Cos(a) * 14f, Mathf.Sin(a) * 18f, z + 5f + bob + (i % 2) * 3f, 14f, 14f, 11f, CloudMid.Mix(CloudTop, 0.5f));
            }
            MsBlob(0f, 0f, z + 12f + bob, 17f, 18f, 12f, CloudTop);
            for (int i = 0; i < 4; i++)
                MsBlob(MsRound(i * 1.571f + 0.3f - t * 0.2f, 11f, z + 21f + bob), Vector3.right, Vector3.up, Vector3.forward, 10f, 10f, 7.4f, CloudTop.Mix(CloudEdge, 0.4f));
            m3Bias = 4f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(26f, s * 7f, z + 2f + bob, 1.6f, 2.6f, 3.2f, hot ? CloudBody : CloudEye);
            m3Bias = 0f;
        }

        /// The Soul Lantern: a soul's flame in an iron cage, a chain's ring on top.
        void MsLantern(Minion m, float t)
        {
            float z = 24f + 3f * Mathf.Sin(t * 2.3f + m.Id), lean = Mathf.Sin(t * 6f + m.Id) * 2f;
            Rgba iron = LanternIron;
            MsGlow(0f, 0f, z + 1f, 6.4f, 6.4f, 7f, LanternTeal); m3Bias = 1f; MsGlow(0f, 0f, z - 1f, 3.6f, 3.6f, 4.4f, new Rgba(0.9f, 1f, 0.98f)); m3Bias = 0f;
            MsSpike(V3(0f, 0f, z + 5f), V3(lean, lean * 0.5f, z + 16f), 4.6f, LanternTeal, 8);
            MsGlow(0f, 0f, z + 1f, 15f, 15f, 16f, LanternTeal.WithAlpha(0.12f));
            msGloss = 0.8f;
            MsO(0f, z - 14f, 8f, 8f); MsO(0f, z - 12f, 12f, 12f); MsO(0f, z - 9.6f, 12f, 12f); MsO(0f, z - 8.6f, 9f, 9f); MsLathe(iron, 14);
            MsO(0f, z + 11f, 12.6f, 12.6f); MsO(0f, z + 13f, 12.6f, 12.6f); MsO(0f, z + 18f, 6f, 6f); MsO(0f, z + 21f, 1.6f, 1.6f); MsLathe(iron, 14);
            for (int k = 0; k < 6; k++)
                MsLimb(MsRound(k * 1.047f, 10.6f, z - 9f), MsRound(k * 1.047f, 11.2f, z + 11.6f), 0.9f, 0.9f, iron.Mix(MWhite, 0.12f), 6);
            MsScreen(V3(0f, 0f, z + 24f), out Vector3 right, out Vector3 up, out Vector3 to);
            MsBand(V3(0f, 0f, z + 24.4f), right, up, 2.6f, 4.2f, iron.Mix(MWhite, 0.2f));
        }

        /// A crystal shard, cut in long facets.
        void MsShard(Minion m, float t)
        {
            bool lance = m.Wind > 0.7f && m.Wind < 0.9f;
            Vector3 c = V3(1.5f, 0f, 18f + (m.Wind > 0f ? 0f : Mathf.Sin(t * 3f + m.Id) * 1.4f));
            msGloss = 1f; msFlat = true;
            MsSpike(c, c + V3(14f, 0f, 0f), 5.4f, ArcLite, 6); MsSpike(c, c - V3(12f, 0f, 0f), 5.4f, ArcDeep.Mix(ArcLite, 0.25f), 6);
            msFlat = false;
            m3Bias = 2f; MsVein(c + V3(-6f, 0f, 3.6f), c + V3(9f, 0f, 2.6f), 0.6f, ArcPale); m3Bias = 0f;
            if (lance)
                MsRays(c + V3(14f, 0f, 0f), 1f, 6f, t * 4f, ArcGold, 0.9f);
        }

        /// A dancing blade: a gold-hilted sword hanging in the air, its fuller alight.
        void MsDancer(Minion m, float t)
        {
            float z = 19f + (m.Wind > 0f ? 0f : Mathf.Sin(t * 3f + m.Id * 1.7f) * 1.6f);
            msGloss = 1f; msFlat = true;
            MsBlob(V3(4f, 0f, z), Vector3.right, Vector3.up, Vector3.forward, 11f, 3.3f, 1.4f, ArcPale); MsSpike(V3(10f, 0f, z), V3(24f, 0f, z), 2.6f, ArcPale, 4);
            msFlat = false;
            m3Bias = 1.5f; MsVein(V3(-4f, 0f, z + 1.3f), V3(15f, 0f, z + 1.1f), 0.7f, ArcViolet); m3Bias = 0f;
            MsLimb(V3(-6f, -7.6f, z), V3(-6f, 7.6f, z), 1.7f, 1.7f, ArcGold, 7);
            MsLimb(V3(-6f, 0f, z), V3(-14f, 0f, z), 1.5f, 1.5f, new Rgba(0.42f, 0.28f, 0.16f), 7); MsBlob(-15.4f, 0f, z, 2.4f, 2.4f, 2.4f, ArcGold);
        }

        /// A glyph: a dark tablet on its corner in a turning ring, its rune alight, facing you.
        void MsGlyph(Minion m, float t)
        {
            bool mend = Game.GlyphIsMend(m), fly = Game.GlyphState(m) == Game.GlyFly;
            Rgba c = GlyphCol(mend), hot = GlyphHot(mend);
            const float s = GlyphS;
            float rot = fly ? t * 14f + m.Id : Mathf.Sin(t * 2f + m.Id) * 0.25f, spin = fly ? -t * 14f : -t * 1.5f + m.Id;
            Vector3 at = V3(0f, 0f, 21f + (fly ? 0f : Mathf.Sin(t * 3f + m.Id) * 2f));
            MsScreen(at, out Vector3 right, out Vector3 up, out Vector3 to);
            Vector3 x = right * Mathf.Cos(rot) - up * Mathf.Sin(rot), y = -right * Mathf.Sin(rot) - up * Mathf.Cos(rot);                          // (y down the tablet, as the rune is written)
            msGloss = 0.9f;
            MsBox(at, (x + y).normalized, (y - x).normalized, to, V3(s * 0.84f, s * 0.84f, 2f), 1f, ArcInk.Mix(c, 0.12f));
            MsBand(at, right, up, s * 1.42f, s * 1.62f, c);
            m3Bias = 2f;
            for (int k = 0; k < 4; k++)
            {
                Vector3 d = right * Mathf.Cos(spin + k * 1.571f) + up * Mathf.Sin(spin + k * 1.571f);
                MsVein(at + d * s * 1.3f, at + d * s * 1.8f, 0.8f, c);
            }
            var r = GlyphRunes[((m.Id / 2 % GlyphRunes.Length) + GlyphRunes.Length) % GlyphRunes.Length];
            for (int i = 0; i < r.Length; i += 4)
                MsVein(at + to * 2.4f + (x * (r[i] * 0.55f) + y * (r[i + 1] * 0.75f)) * s, at + to * 2.4f + (x * (r[i + 2] * 0.55f) + y * (r[i + 3] * 0.75f)) * s, 0.9f, hot);
            m3Bias = 0f;
        }

        /// The Rift Grimoire: an open book tipped toward you, a page turning over, its spell's sign floating above.
        void MsTome(Minion m, float t)
        {
            bool held = Game.GrimoireHeld(m);
            float bob = Mathf.Sin(t * 2.4f + m.Id) * 1.4f, turn = m.Wind > 0.02f ? 1f - m.Wind : -1f;
            Vector3 c = V3(0f, 0f, 20f + bob), top = V3(-0.86f, 0f, 0.5f), side = V3(0f, 1f, 0f);                                                      // (its face is x: MsMinion turns that toward you)
            Rgba ink = held ? ArcGold : ArcLite;
            msGloss = 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 across = (side * (s * 0.94f) + V3(0.16f, 0f, 0.3f)).normalized, n = Vector3.Cross(top, across) * -s;
                MsBox(c + across * 7f - n * 1.2f, across, top, n, V3(7.6f, 11.4f, 0.8f), 0.5f, TomeCover);
                MsBox(c + across * 6.6f + n * 0.6f, across, top, n, V3(6.4f, 10f, 1.1f), 0.6f, TomePage);
                m3Bias = 1.5f;
                for (int l = 0; l < 4; l++)
                    MsVein(c + across * 2.6f + n * 1.9f + top * (6.6f - l * 4.2f), c + across * (l == 3 ? 7f : 10.6f) + n * 1.9f + top * (6.6f - l * 4.2f), 0.45f, ArcDeep);
                m3Bias = 0f;
            }
            MsLimb(c - top * 11.4f, c + top * 11.4f, 1.3f, 1.3f, ArcGold, 7);
            if (turn >= 0f)
            {
                float a = turn * Mathf.PI;
                Vector3 across = side * Mathf.Cos(a) + V3(0.5f, 0f, 0.86f) * Mathf.Sin(a);
                MsE(c - top * 9.6f, c + top * 9.6f); MsE(c + across * 6f - top * 9.8f, c + across * 6f + top * 9.8f); MsE(c + across * 12f - top * 9.4f, c + across * 12f + top * 9.4f);
                MsSheet(RiftWhite, 2f);
            }
            if (held)
                MsLimb(c - top * 11f + V3(0.6f, 0f, 0f), c - top * 19f + V3(1f, 1f, 0f), 1.1f, 0.8f, ArcGold, 5);
            Vector3 g = c + V3(-6f, 0f, 19f + 1.5f * Mathf.Sin(t * 3f));
            MsScreen(g, out Vector3 right, out Vector3 up, out Vector3 to);
            m3Bias = 3f;
            switch (Game.GrimoirePage(m))
            {
                case Game.GrBolt:
                    MsVein(g - right * 7f - up * 3f, g + right * 4f + up * 2f, 1.1f, ink); MsSpike(g + right * 3f + up * 1.6f, g + right * 10f + up * 4.6f, 2.8f, ink, 5);
                    break;
                case Game.GrArc:
                    MsVein(g - right * 7f + up * 4f, g - right * 1f - up * 2f, 1.1f, ink); MsVein(g - right * 1f - up * 2f, g + right * 1f + up * 3f, 1.1f, ink); MsVein(g + right * 1f + up * 3f, g + right * 7f - up * 4f, 1.1f, ink);
                    break;
                default:
                    MsBand(g, right, up, 3.8f, 5.6f, ink);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 d = right * Mathf.Cos(t * 1.5f + k * 1.571f) + up * Mathf.Sin(t * 1.5f + k * 1.571f);
                        MsVein(g + d * 7f, g + d * 10f, 0.9f, ink);
                    }
                    break;
            }
            m3Bias = 0f;
        }

        /// A Reaper's scythe lying level in the air, turned `turn` from its aim.
        void MsScythe(Rgba col, float len, float turn)
        {
            Vector3 d = V3(Mathf.Cos(turn), Mathf.Sin(turn), 0f), o = V3(-Mathf.Sin(turn), Mathf.Cos(turn), 0f);
            MsReaperScythe(d * -len * 0.42f + V3(0f, 0f, 20f), d, o, len, col, 1f);
        }

        /// A garnet of clotted blood: long facets, a light in it, cracked as it's worn.
        void MsGarnet(Minion m, float t)
        {
            float z = 19f + (m.Stacks == Game.CryIdle ? Mathf.Sin(t * 3f + m.Id * 2f) * 1.5f : 0f), frac = Mathf.Clamp01(m.GuardFrac), pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f + m.Id);
            Vector3 c = V3(3f, 0f, z);
            msGloss = 1f; msFlat = true;
            MsLimb(c - V3(6f, 0f, 0f), c + V3(5f, 0f, 0f), 8f, 8.8f, CryRed, 6);
            MsSpike(c + V3(4.6f, 0f, 0f), c + V3(18f, 0f, 0f), 8.8f, CryLit.Mix(CryRed, 0.4f), 6); MsSpike(c - V3(5.6f, 0f, 0f), c - V3(17f, 0f, 0f), 8f, CryMid, 6);
            msFlat = false;
            m3Bias = 2f;
            MsVein(c + V3(-6f, 0f, 7.4f), c + V3(9f, 0f, 6.4f), 0.8f + 0.5f * pulse, CryLit.Mix(Rgba.White, 0.35f));
            for (int i = 0; i < 4 && frac < 0.8f - i * 0.2f; i++)
                MsVein(c + V3(-6f + i * 4f, -5f + i * 2f, 7f), c + V3(-3f + i * 4f, 3f - i, 8f), 0.6f, CryMid.Darkened(0.5f));
            m3Bias = 0f;
        }

        void MsStormOrb(Minion m, float t)
        {
            Vector3 c = V3(0f, 0f, 24f + Mathf.Sin(t * 2.6f + m.Id) * 2f);
            MsGlow(c.x, c.y, c.z, 6.6f, 6.6f, 6.6f, Rgba.White); MsGlow(c.x, c.y, c.z, 12f, 12f, 12f, StormBlue.WithAlpha(0.35f));
            int seed = (int)(t * 20f) + m.Id;
            for (int k = 0; k < 5; k++)
            {
                float a = t * 7f + m.Id + k * 1.257f;
                MsArcing(c + MsRound(a, 7f, Mathf.Sin(a * 1.7f) * 6f), c + MsRound(a + 0.9f, 15f, Mathf.Sin(a * 2.3f) * 10f), 0.8f, StormBlue.Mix(Rgba.White, 0.4f), seed + k, 3);
            }
        }

        void MsBile(Minion m, float t)
        {
            float w = Mathf.Sin(t * 16f + m.Id) * 0.07f;
            Rgba skin = new Rgba(0.5f, 0.6f, 0.15f);
            msGloss = 1f;
            MsBlob(0f, 0f, 16f, 12f * (1f + w), 12f * (1f - w), 12f * (1f - w), BileGreen);
            m3Bias = 0.6f;
            for (int k = 0; k < 6; k++)
            {
                Vector3 p = V3(0f, 0f, 16f) + MsRound(k * 2.4f + t * 5f, 8.6f, Mathf.Sin(k * 1.9f + t * 3f) * 7f);
                MsBlob(p.x, p.y, p.z, 4f, 4f, 4f, k % 2 == 0 ? skin : BileGreen.Mix(Rgba.White, 0.3f));
            }
            m3Bias = 0f;
            for (int k = 1; k <= 3; k++)                                                                                                                // drips falling off behind it
                MsBlob(-8f - k * 7f, Mathf.Sin(t * 20f + k) * 3f, 15f - k * 3.4f, 4.6f - k, 3.8f - k * 0.8f, 3.8f - k * 0.8f, skin);
        }

        void MsLightOrb(Minion m, float t)
        {
            Rgba col = m.Def.Color;
            float z = 20f + Mathf.Sin(t * 3f + m.Id) * 1.4f;
            MsGlow(0f, 0f, z, 5.4f, 5.4f, 5.4f, col.Mix(Rgba.White, 0.6f)); MsGlow(0f, 0f, z, 9f, 9f, 9f, col.WithAlpha(0.35f));
            Vector3 c = V3(0f, 0f, z), u = MsRound(t * 1.7f + m.Id, 1f, 0f), v = (MsRound(t * 1.7f + m.Id + 1.571f, 0.5f, 0.86f)).normalized;
            MsBand(c, u, v, 10f, 11.6f, col.Mix(Rgba.White, 0.25f));
        }

        void MsWisp(Minion m, float t)
        {
            Rgba col = m.Def.Color;
            float z = 14f + Mathf.Sin(t * 4f + m.Id) * 2f;
            MsFlame(V3(0f, 0f, z), 6.6f, 17f, col, col.Mix(Rgba.White, 0.6f), t, m.Id);
        }
    }
}
