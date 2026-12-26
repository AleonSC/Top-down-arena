using UnityEngine;

namespace Arena
{
    /// Cavalry Call's lancer in the 3D view (CavalryCallLook.cs; the kit: Sculpt.cs): a barded warhorse at the gallop, its knight in the
    /// saddle and the couched lance with its pennant.
    public partial class ArenaApp
    {
        const int CavThings = 52000000;  // (their ids for MsThingBegin)

        void MsCavLancer(V2 pos, float face, float ridden, float alpha, int j, float age)
        {
            float run = ridden * 0.085f + j * 1.7f, drop = Mathf.Clamp01((age - Game.CavSpawnT) / 0.4f);
            if (!MsThingBegin(CavThings + j, pos, face, 1.1f, CavGold, 100f, Mathf.RoundToInt(run * 10f), alpha, 0f, 30f * (1f - drop) * (1f - drop)))
            {
                EfUp();
                return;
            }
            if (BmAb("Lancer"))  // (from Blender: AbilityRelics.cs)
            {
                AbLancer(run, Mathf.Clamp01(ridden / 40f), age);
                MsThingEnd();
                EfUp();
                return;
            }
            float going = Mathf.Clamp01(ridden / 40f), bob = Mathf.Abs(Mathf.Sin(run)) * 3f * going, tip = Mathf.Sin(run * 2f) * 0.05f * going, b = 27f + bob;
            Rgba horse = CavHorse, shade = CavHorseShade, cape = CavCape, steel = CavSteel, plate = CavArmour, gold = CavGold;
            msGloss = 0.25f;
            for (int k = 0; k < 4; k++)  // the legs: hip, knee, hoof
            {
                float fore = k < 2 ? 1f : -1f, sd = k % 2 == 0 ? -1f : 1f, sw = Mathf.Sin(run + (k < 2 ? 0f : 2.2f) + (sd > 0f ? 0.5f : 0f)) * going;
                Vector3 hip = V3(fore * 15f, sd * 6.5f, b - 3f), knee = V3(fore * 16f + sw * 9f, sd * 7f, b * 0.52f), hoof = V3(fore * 15f + sw * 19f - 3f * going, sd * 7f, Mathf.Max(1.5f, (1f - fore * sw) * 5f * going + 1.5f));
                MsLimb(hip, knee, 5.2f, 3f, horse, 8);
                MsLimb(knee, hoof, 2.8f, 2f, shade, 7);
                MsBox(hoof.x + 1f, hoof.y, hoof.z, 3f, 2.4f, 1.6f, 0.6f, plate);
            }
            MsPart(V3(0f, 0f, b), tip);
            MsLimb(V3(-17f, 0f, 1f), V3(16f, 0f, 1.5f), 11.5f, 11f, horse, 12);
            MsBlob(-18f, 0f, 1.5f, 10f, 10.5f, 11f, horse);
            MsBlob(17f, 0f, 2f, 9.5f, 10f, 11f, horse);
            for (int s = -1; s <= 1; s += 2)  // the caparison: cloth over its flanks, gold at the hem
            {
                MsBox(-15f, s * 11.4f, -3f, 11f, 0.9f, 9.5f, 0.6f, cape); MsBox(15f, s * 11f, -3f, 8.5f, 0.9f, 9.5f, 0.6f, cape);
                MsBox(-15f, s * 11.8f, -12f, 11.3f, 0.9f, 1.3f, 0.5f, gold); MsBox(15f, s * 11.4f, -12f, 8.8f, 0.9f, 1.3f, 0.5f, gold);
            }
            MsLimb(V3(18f, 0f, 6f), V3(32f, 0f, 21f), 9f, 6f, horse, 10);  // the neck, its mane, the head in its chanfron
            for (int i = 0; i < 5; i++)
                MsBox(16f + i * 3.4f, 0f, 16f + i * 3.6f, 2.6f, 1.4f, 3.8f, 0.7f, CavIvory);
            MsLimb(V3(31f, 0f, 22f), V3(45f, 0f, 14.5f), 5.8f, 3.8f, horse, 10);
            MsBlob(46f, 0f, 14f, 3.8f, 3.6f, 3.4f, shade);
            m3Bias = 1f;
            MsBox(38f, 0f, 21.5f, 6.5f, 3f, 1.4f, 0.7f, steel);
            MsSpike(V3(35f, 0f, 24f), V3(39f, 0f, 33f), 1.6f, gold, 6);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                MsSpike(V3(30f, s * 3.2f, 26f), V3(29f, s * 4.4f, 33f), 1.8f, horse, 5);
            float wag = Mathf.Sin(run * 1.3f) * 4f;
            MsLimb(V3(-27f, 0f, 6f), V3(-37f, wag * 0.5f, 4f), 3f, 3.4f, CavIvory, 7); MsLimb(V3(-37f, wag * 0.5f, 4f), V3(-45f, wag, -7f), 3.4f, 0.8f, CavIvory, 7);
            // the knight in the saddle
            MsBox(-3f, 0f, 12.5f, 9f, 7f, 2f, 1f, cape.Mix(shade, 0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-2f, s * 7f, 14f), V3(6f, s * 12f, 5f), 4.4f, 3.6f, plate, 8);
                MsLimb(V3(6f, s * 12f, 5f), V3(3f, s * 12.5f, -8f), 3.4f, 2.8f, steel, 8);
                MsBox(5f, s * 12.5f, -10f, 4.4f, 2.2f, 1.6f, 0.7f, plate);
            }
            MsLimb(V3(-3f, 0f, 14f), V3(0f, 0f, 29f), 7f, 8.4f, plate, 11);
            for (int s = -1; s <= 1; s += 2)
                MsBlob(0f, s * 9f, 30f, 5f, 4.6f, 4.4f, steel);
            float fl = Mathf.Sin(run * 1.7f) * 4f;  // the cape streaming back
            MsLimb(V3(-6f, 0f, 30f), V3(-18f, fl * 0.4f, 24f), 7f, 8f, cape, 8); MsLimb(V3(-18f, fl * 0.4f, 24f), V3(-32f, fl, 18f + fl * 0.4f), 8f, 2.5f, cape, 8);
            MsBlob(2f, 0f, 39f, 6.4f, 6f, 7f, steel);
            m3Bias = 1f; MsBox(7.4f, 0f, 39.4f, 1.2f, 4.4f, 0.9f, 0.3f, new Rgba(0.08f, 0.08f, 0.1f)); m3Bias = 0f;
            MsLimb(V3(1f, 0f, 45f), V3(-6f, fl * 0.3f, 50f), 2.4f, 3f, gold, 6); MsLimb(V3(-6f, fl * 0.3f, 50f), V3(-14f, fl * 0.6f, 46f), 3f, 0.8f, gold, 6);  // the plume
            MsLimb(V3(0f, 9f, 29f), V3(6f, 13f, 21f), 3.4f, 3f, plate, 8); MsLimb(V3(6f, 13f, 21f), V3(14f, 11f, 20f), 3f, 2.6f, steel, 8);
            MsLimb(V3(0f, -9f, 29f), V3(8f, -11f, 20f), 3.4f, 3f, plate, 8);
            MsLimb(V3(9f, -11.5f, 28f), V3(9f, -13.5f, 12f), 7.5f, 5f, cape, 6); MsBox(9.5f, -15.5f, 21f, 5f, 1f, 1.6f, 0.4f, gold); MsBox(9.5f, -15.5f, 21f, 1.6f, 1f, 6f, 0.4f, gold);  // the shield
            // the couched lance
            MsLimb(V3(-16f, 12f, 21f), V3(84f, 6f, 17f), 2.5f, 1.7f, CavShaft, 8);
            MsLimb(V3(18f, 10f, 19.6f), V3(24f, 9.6f, 19.4f), 6f, 2f, steel, 9);
            MsSpike(V3(83f, 6f, 17f), V3(108f, 4.6f, 16f), 4f, steel, 7);
            MsBox(70f, 6.8f, 13f, 1f, 0.8f, 5f, 0.4f, gold);
            MsLimb(V3(69f, 6.8f, 12.5f), V3(56f, 7.6f + fl, 12f), 4.8f, 3.4f, gold, 5); MsSpike(V3(56f, 7.6f + fl, 12f), V3(44f, 8f - fl, 11f), 3.4f, gold, 5);
            MsWhole();
            MsThingEnd();
            EfUp();
        }
    }
}
