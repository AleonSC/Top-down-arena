using UnityEngine;

namespace Arena
{
    /// The Hive Queen's faction as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): one flying insect filled in
    /// from the same sizes as its top-down look (HiveSpecOf, HiveLook.cs), so a lance or a comb plate reaches exactly as far.
    ///   Worker  small and plain          Soldier  plated, jaws that snap near you     Comb Shield  a wall of wax cells before it
    ///   Honey Lobber  stands, its belly a honey pot   Stinger, Needler  slim, a lance   Bumble  fat and furred   Hornet  a white lance
    public partial class ArenaApp
    {
        void MsInsect(Enemy e, Rgba col, float t)
        {
            if (BmBee(e, t))  // (made in Blender: HiveBlender.cs)
                return;
            var o = HiveSpecOf(e.Type);
            float k = MsUnits * 1.45f / ((2f * o.AbdX + o.Th * 1.5f + 1.5f * o.Head) * 0.5f), q = k * 0.8f;  // figure units to one of the spec's: along the floor, and for the body
            bool lob = e.Type == EnemyType.HoneyLobber, plated = Game.SoldierCharging(e);
            float glow = 0f, jaw = -1f;
            if (lob && GasLobOf(e, out float age, out float throwAt, out float flight))
                glow = age < throwAt ? 0.2f + 0.6f * Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : Mathf.Max(0f, 0.8f - (age - throwAt) / Mathf.Max(0.01f, flight) * 2f);
            if (e.Type == EnemyType.Soldier)
            {
                float near = HiveNearestPlayer(e.Disp);
                jaw = near < e.Radius * 3.4f ? 0.5f + 0.5f * Mathf.Sin(t * 28f) : 0.2f + 0.5f * Mathf.Clamp01(1f - near / 240f);
            }
            Rgba shell = new Rgba(0.13f, 0.09f, 0.1f), hot = o.Col.Mix(col, 0.5f), band = o.Stripe.Mix(o.Col, 0f), lit = hot.Mix(new Rgba(1f, 0.85f, 0.45f), 0.45f);
            bool lime = e.Type == EnemyType.Stinger;
            float th = o.Th * q * 0.88f, hd = o.Head * q * 0.72f, bob = lob ? Mathf.Sin(t * 3f + e.Id) * 0.5f : Mathf.Sin(t * 5f + e.Id) * 1.5f, flap = Mathf.Sin(t * o.Flap + e.Id);
            MsPart(V3(0f, 0f, (lob ? 17f : 27f) + bob), lob ? -0.12f : 0.12f);
            msGloss = o.Fuzz > 0 ? 0.1f : 0.8f;
            MsBlob(0f, 0f, 0f, th, th * 0.82f, th * 0.82f, hot);              // the thorax and its dark saddle
            if (!o.Armor)
            {
                m3Bias = 1f; MsBlob(-th * 0.12f, 0f, th * 0.24f, th * 0.76f, th * 0.54f, th * 0.68f, o.Fuzz > 0 ? lit : shell); m3Bias = 0f;
            }
            int bands = o.Stripes * 2 + (o.AbdX > 8.4f ? 1 : 2);               // the abdomen, in bands
            float len = o.AbdX * 2f * q * (o.Fuzz > 0 || lob ? 0.78f : 0.86f), droop = lob ? -4f : o.Fuzz > 0 ? 3f : 9f, end = -th * 0.75f - len;
            for (int i = 0; i < bands; i++)
            {
                float u = (i + 0.5f) / bands, w = o.AbdY * q * 0.92f * Mathf.Sin(Mathf.PI * (0.22f + 0.66f * u));
                Rgba c = i % 2 == 0 ? hot : lime ? band : shell;
                if (glow > 0f)
                    c = c.Mix(o.GlowCol, glow);
                MsBlob(V3(-th * 0.75f - len * u, 0f, 1f - u * u * droop), Vector3.right, Vector3.up, Vector3.forward, len / bands * 0.95f + 1f, w, w * 0.95f, c, glow < 0.35f);
            }
            MsSpike(V3(end + 1f, 0f, -droop * 0.85f), V3(end - 5f, 0f, -droop - 5f), 1.6f, shell);
            for (int s = -1; s <= 1; s += 2)
                for (int n = 0; n < 3; n++)
                {
                    float x = th * (0.6f - n * 0.6f);
                    Vector3 hip = V3(x, s * th * 0.5f, -th * 0.45f), foot = lob ? V3((1 - n) * 13f, s * (th + 11f), -16.5f - bob + (1 - n) * 1.6f) : V3(x - 5f - n * 1.5f, s * th * 1.15f, -15f + Mathf.Sin(t * 6f + n) * 0.8f);
                    MsArm(hip, foot, V3(0.4f, s * 1f, 0.9f), lob ? 26f : 17f, lob ? 1.8f : 1.1f, lob ? 1.4f : 0.9f, 0.6f, shell, shell);
                }
            if (o.Armor)                                                      // the plates, closed up and white as it charges
            {
                Rgba plate = plated ? hot.Mix(Rgba.White, 0.65f) : hot.Mix(MsBoot, 0.35f);
                float up = plated ? 1.12f : 1f;
                m3Bias = 1f;
                MsO(0f, th * 0.1f, th * 1.18f * up, th * 1.05f * up); MsO(0f, th * 0.55f, th * 1.02f * up, th * 0.92f * up); MsO(0f, th * 0.95f, th * 0.6f * up, th * 0.55f * up);
                MsLathe(plate, 0, 6);
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(V3(0f, s * th * 0.95f, th * 0.1f), Vector3.right, Vector3.up, Vector3.forward, th * 0.66f, th * 0.3f, th * 0.55f, plate);
                m3Bias = 0f;
            }
            if (o.Fuzz > 0)                                                   // fur, bristling
                for (int n = 0; n < (msSeg < 0.6f ? 9 : 18); n++)
                {
                    float a = n * 2.4f, z = 0.95f - n * 0.075f, c = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z)), j = 1f + 0.12f * Mathf.Sin(t * 9f + n * 1.7f);
                    Vector3 d = V3(Mathf.Cos(a) * c, Mathf.Sin(a) * c, z);
                    MsSpike(d * (th * 0.72f), d * (th * 1.22f * j) + V3(-2f, 0f, 0f), th * 0.24f, n % 2 == 0 ? lit : hot, 5);
                }
            // the head: eyes, feelers, jaws, the lance
            float hx = th * 0.95f + hd * 0.6f, tip = (o.Th * 0.95f + o.Head * 1.5f + o.Lance) * k;
            MsBlob(hx, 0f, -0.5f, hd, hd * 1.12f, hd * 1.04f, hot);
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 1f; MsBlob(hx + hd * 0.3f, s * hd * 0.8f, hd * 0.24f, hd * 0.6f, hd * 0.48f, hd * 0.68f, new Rgba(0.09f, 0.05f, 0.08f)); m3Bias = 2f;
                MsGlow(hx + hd * 0.62f, s * hd * 0.94f, hd * 0.56f, 0.7f, 0.7f, 0.9f, lit); m3Bias = 0f;
                MsArm(V3(hx + hd * 0.3f, s * hd * 0.36f, hd * 0.8f), V3(hx + hd * 1.7f, s * hd * 1.4f, hd * 1.8f), V3(-0.3f, 0f, 1f), 12f, 0.7f, 0.6f, 0.5f, shell, shell);
                if (jaw < 0f)
                    MsSpike(V3(hx + hd * 0.7f, s * hd * 0.52f, -hd * 0.52f), V3(hx + hd * 1.7f, s * hd * 0.16f, -hd * 0.8f), 1.3f, shell, 5);
                else
                {
                    Vector3 a = V3(hx + hd * 0.7f, s * hd * 0.5f, -hd * 0.4f), m = V3(hx + hd + 5f, s * (hd * 0.9f + jaw * 8f), -hd * 0.5f), z = V3(hx + hd + 13f, s * (1.4f + jaw * 6f), -hd * 0.6f);
                    MsLimb(a, m, 2.4f, 2f, shell, 7);
                    MsSpike(m, z, 2f, plated ? Rgba.White : lit, 6);
                }
            }
            if (o.Lance > 0f)
            {
                msGloss = 1f;
                MsLimb(V3(hx + hd * 0.5f, 0f, -1.6f), V3(hx + hd * 1.7f, 0f, -1.8f), 2f, 1.6f, shell);
                MsSpike(V3(hx + hd * 1.7f, 0f, -1.8f), V3(tip, 0f, -2f), 1.7f, o.LanceCol.Mix(Rgba.White, 0.2f));
                if (e.Winding)
                    MsGlow(tip, 0f, -2f, 2f + Mathf.Sin(t * 40f) * 0.6f, 2f, 2f, o.Tip.Mix(Rgba.White, 0.4f));
            }
            // the wings: two pairs, their veins in the hot colour
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)
                for (int n = 0; n < 2; n++)
                {
                    float wl = o.WingL * q * 1.18f, lift = flap * (n == 0 ? 7f : -5f), wing = n == 0 ? wl : wl * 0.68f, x0 = 1f - n * 4f, sweep = (n == 0 ? -0.36f : -0.56f) * wl, z0 = th * 0.7f;
                    var pane = new Rgba(1f, 0.93f, 0.85f, 0.42f);
                    for (int i = 0; i <= 5; i++)
                    {
                        float u = i / 5f, wd = o.WingW * q * (n == 0 ? 0.8f : 0.66f) * Mathf.Sin(Mathf.PI * (0.12f + 0.84f * u)), x = x0 + sweep * u * u, y = s * (th * 0.35f + wing * u), z = z0 + (lift + 6f) * u;
                        MsE(V3(x + wd * 0.7f, y, z), V3(x - wd, y, z - 0.5f));
                    }
                    MsSheet(pane, 3f, false);
                    m3Bias = 4f;
                    MsLimb(V3(x0 + 0.8f, s * th * 0.35f, z0), V3(x0 + sweep * 0.6f + 2.2f, s * (th * 0.35f + wing * 0.8f), z0 + (lift + 6f) * 0.8f), 0.7f, 0.35f, hot, 5);
                    m3Bias = 0f;
                }
            MsWhole();
            if (e.Type == EnemyType.CombShield)
                MsCombPlate(e, k / o.S * 0.66f, t);  // (stood up it's as tall as it's wide: smaller, to see over)
        }

        /// The Comb Shield's plate, standing: seven wax cells full of honey, lost and cracked as in DrawCombPlate (HiveLook.cs). `w`: figure units
        /// to one of the mockup's.
        void MsCombPlate(Enemy e, float w, float t)
        {
            byte st = Game.RiotState(e), crack = Game.RiotCrack(e);
            if (crack >= Game.RiotCracked)
                return;
            bool low = st == Game.RiotLow, flash = st == Game.RiotWinding && Mathf.Floor(t * 14f) % 2f == 0f || st == Game.RiotLunging;
            float x = (30f + (st == Game.RiotLunging ? 14f : 0f)) * w, y = low ? 14f * w : 0f, z = low ? 15f : 26f, R = 8f * w;
            int lost = Mathf.Min(7, crack * 2);
            msGloss = 0.6f;
            for (int cell = 0; cell < 7; cell++)
            {
                int rank = System.Array.IndexOf(CombLoss, cell);
                if (rank < lost)
                    continue;
                float an = Mathf.PI / 6f + (cell - 1) * Mathf.PI / 3f, d = cell > 0 ? R * 1.74f : 0f;
                bool cracked = crack > 0 && rank == lost;
                Rgba wax = flash ? HiveWhite : cracked ? HiveWax.Mix(MsLeather, 0.5f) : HiveWax.Mix(new Rgba(0.9f, 0.6f, 0.15f), 0.3f);
                MsPart(V3(x, y + Mathf.Sin(an) * d, z - Mathf.Cos(an) * d), 1.57f + (low ? 0.3f : 0f));
                MsO(0f, -2f, R * 0.97f, R * 0.97f); MsO(0f, 1.4f, R * 0.97f, R * 0.97f); MsO(0f, 2f, R * 0.84f, R * 0.84f);
                MsLathe(wax, 0, 6);
                m3Bias = 1.2f;
                MsO(0f, 1.9f, R * 0.7f, R * 0.7f); MsO(0f, 2.5f, R * 0.62f, R * 0.62f);
                MsLathe(cracked ? new Rgba(0.25f, 0.15f, 0.06f) : new Rgba(1f, 0.66f, 0.12f), 0, 6, 0f, 0f, 0f, cracked);
                m3Bias = 0f;
            }
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
                MsLimb(V3(9f, s * 5f, 23f), V3(x - 2f, y + s * 5f, z - 2f), 1.3f, 1f, new Rgba(0.13f, 0.09f, 0.1f), 6);
        }
    }
}
