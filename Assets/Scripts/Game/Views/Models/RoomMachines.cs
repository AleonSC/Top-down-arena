using UnityEngine;

namespace Arena
{
    /// The buff rooms' machines, sculpted in the 3D view (Core/BuffRooms.cs, Docs/BuffRooms.md; the kit: Sculpt.cs), one a room, standing where its
    /// cell's design puts it (RoomArea.Spot). Dark and still while its guards stand; once they fall it lights up in its room's colour and runs:
    ///   Foundry      a furnace with a chimney, its hammer striking a hot ingot     Server Room  two racks, their lights blinking, a turning core
    ///   Bunker       a pillbox behind sandbags, a shield turning over it           Infirmary    a healing tank between two cabinets, a cross over it
    ///   Mint         a coin press with stacks of vector coins                      Academy      an open book between two columns, a star over it
    ///   Treasury     a vault, its wheel turning, gold bars before it               Loot Room    a locked strongbox (its chests take its place)
    /// Its floor, rings and tag are BuffRoomLook.cs's.
    public partial class ArenaApp
    {
        const int MachineIds = 60000000;  // (with MsThingIds: past every zone's)

        static readonly Rgba RmDark = new Rgba(0.1f, 0.115f, 0.145f), RmSteel = new Rgba(0.24f, 0.27f, 0.33f), RmLight = new Rgba(0.5f, 0.54f, 0.62f),
            RmCold = new Rgba(0.2f, 0.215f, 0.25f), RmBrass = new Rgba(0.95f, 0.72f, 0.26f), RmSand = new Rgba(0.52f, 0.45f, 0.32f);
        Rgba rmLit, rmHot;  // this machine's lights: grey while it's off
        float rmOn, rmT;

        /// Room `index`'s machine at `at`; `on`: 0 off, 1 running (between: starting up).
        void DrawRoomMachine(int index, V2 at, BuffRoomId id, float on, float t, Rgba ink)
        {
            rmOn = on; rmT = on > 0f ? t : 0f;
            float flicker = on < 1f && on > 0f ? (Mathf.Sin(t * 47f) > on * 2f - 1f ? 0.35f : 1f) : 1f;  // (starting up: the lights catch)
            rmLit = RmCold.Mix(ink, on * flicker); rmHot = RmCold.Mix(ink.Mix(Rgba.White, 0.55f), on * flicker);
            if (id == BuffRoomId.LootRoom && on > 0f)
                return;
            int pose = on > 0f ? 1 + ((int)(t * 20f) & 4095) : 0;
            if (!MsThingBegin(MachineIds + index, at, MathX.Pi, 1.2f, RmLight.Mix(ink, on).WithAlpha(0.45f + 0.55f * on), 80f, pose))
                return;
            msGloss = 0.6f;
            MsO(0f, 0f, 54f, 54f); MsO(0f, 3.4f, 54f, 54f); MsO(0f, 6f, 48f, 48f);  // its plate, a lamp at each corner
            MsLathe(RmDark, 8, 8, 0f, MathX.Tau / 16f);
            m3Bias = 1f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * MathX.Tau / 8f;
                bool lit = on <= 0f || ((int)(t * 5f) + k) % 8 < 5;
                MsGlow(Mathf.Cos(a) * 45f, Mathf.Sin(a) * 45f, 6.2f, 3f, 3f, 1.3f, lit ? rmLit : rmLit.Mix(RmDark, 0.6f));
            }
            m3Bias = 0f;
            switch (id)
            {
                case BuffRoomId.Foundry: RmFoundry(); break;
                case BuffRoomId.ServerRoom: RmServers(); break;
                case BuffRoomId.Bunker: RmBunker(); break;
                case BuffRoomId.Infirmary: RmInfirmary(); break;
                case BuffRoomId.Mint: RmMint(); break;
                case BuffRoomId.Academy: RmAcademy(); break;
                case BuffRoomId.Treasury: RmTreasury(); break;
                default: RmStrongbox(); break;
            }
            MsWhole(); msPlain = false;
            MsThingEnd();
        }

        /// A light that isn't round: a flat bar of one colour.
        void RmBar(float x, float y, float z, float hx, float hy, float hz, Rgba col)
        {
            msPlain = true; MsBox(x, y, z, hx, hy, hz, 0f, col); msPlain = false;
        }

        void RmFoundry()
        {
            Rgba brick = new Rgba(0.36f, 0.2f, 0.16f);
            MsPart(V3(-13f, -8f, 6f), 0f);
            MsO(0f, 0f, 26f, 26f); MsO(0f, 14f, 28f, 28f); MsO(0f, 30f, 24f, 24f); MsO(0f, 38f, 14f, 14f);
            MsLathe(brick, 18);
            m3Bias = 1f; MsHoop2(V3(0f, 0f, 8f), Vector3.forward, 27.6f, 1.8f, RmSteel, 18); MsHoop2(V3(0f, 0f, 26f), Vector3.forward, 26f, 1.8f, RmSteel, 18); m3Bias = 0f;
            MsLimb(V3(0f, -5f, 34f), V3(0f, -5f, 66f), 8.6f, 7.4f, RmSteel, 12);
            m3Bias = 1f; MsHoop2(V3(0f, -5f, 66f), Vector3.forward, 8f, 1.8f, RmLight, 12); MsGlow(0f, -5f, 68f, 6f, 6f, 1.6f, rmHot);
            MsBox(0f, 25f, 12f, 13f, 4f, 11f, 2f, RmSteel);
            m3Bias = 2f; MsGlow(0f, 29.4f, 11f, 9.5f, 1.4f, 8f + Mathf.Sin(rmT * 9f) * 0.8f * rmOn, rmHot); m3Bias = 0f;
            MsWhole();
            MsBox(31f, 15f, 11f, 6f, 5f, 5f, 1f, RmDark);                                                        // the anvil, its horn, the ingot
            MsBox(31f, 15f, 19f, 11f, 6.4f, 3.4f, 1.4f, RmLight);
            MsSpike(V3(41f, 15f, 19.6f), V3(53f, 15f, 20.6f), 4f, RmLight);
            m3Bias = 1f; MsGlow(30f, 15f, 23.6f, 6.4f, 2.8f, 1.5f, rmHot); m3Bias = 0f;
            float up = rmOn * 13f * Mathf.Abs(Mathf.Cos(rmT * 3.2f));                                            // the hammer, on its arm
            MsLimb(V3(31f, -8f, 6f), V3(31f, -8f, 57f), 3f, 2.7f, RmSteel, 8); MsLimb(V3(31f, -8f, 57f), V3(31f, 15f, 57f), 2.7f, 2.7f, RmSteel, 8);
            MsLimb(V3(31f, 15f, 57f), V3(31f, 15f, 34f + up), 1.9f, 1.9f, RmLight, 7);
            MsBox(31f, 15f, 30f + up, 6f, 5f, 4.6f, 1.2f, RmLight);
            if (rmOn > 0f)
                for (int k = 0; k < 6; k++)                                                                      // embers off the chimney, sparks off the ingot
                {
                    float ph = Mathf.Repeat(rmT * 0.55f + k / 6f, 1f), s = 1.7f * (1f - ph) * rmOn;
                    MsGlow(-13f + Mathf.Sin(k * 2.1f + rmT * 1.3f) * (3f + 9f * ph), -13f, 74f + 40f * ph, s, s, s, rmHot);
                    float q = Mathf.Repeat(rmT * 3.2f / MathX.Pi + 0.5f, 1f), a = k * 1.05f;
                    if (q < 0.4f)
                        MsGlow(30f + Mathf.Cos(a) * 34f * q, 15f + Mathf.Sin(a) * 26f * q, 25f + 30f * q * (0.6f - q) * 4f, 1.3f, 1.3f, 1.3f, rmHot);
                }
        }

        void RmServers()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 24f;
                MsBox(x, -8f, 36f, 14f, 12f, 30f, 1.6f, RmDark.Mix(RmSteel, 0.35f));
                m3Bias = 1f;
                for (int r = 0; r < 6; r++)
                {
                    float z = 13f + r * 9f;
                    MsBox(x, 4.4f, z, 12f, 0.9f, 3.4f, 0.4f, RmSteel);
                    m3Bias = 2f;
                    for (int q = 0; q < 4; q++)
                    {
                        int h = (r * 7 + q * 13 + (s + 1) * 5 + (int)(rmT * (4f + q))) * 2654435 >> 7;
                        MsGlow(x - 8f + q * 4.4f, 5.7f, z + 0.2f, 1.4f, 0.6f, 1.1f, (h & 3) != 0 ? rmHot : rmLit.Mix(RmDark, 0.65f));
                    }
                    RmBar(x + 9f, 5.5f, z, 1.6f, 0.5f, 1.8f, rmLit);
                    m3Bias = 1f;
                }
                m3Bias = 0f;
                MsLimb(V3(x, -10f, 65f), V3(x * 0.45f, -10f, 73f), 1.7f, 1.7f, RmSteel, 7); MsLimb(V3(x * 0.45f, -10f, 73f), V3(0f, -10f, 71f), 1.7f, 1.7f, RmSteel, 7);
            }
            MsLimb(V3(0f, 12f, 6f), V3(0f, 12f, 16f), 7f, 5f, RmSteel, 10);                                      // the core over its stand, between the racks
            float bob = rmOn * Mathf.Sin(rmT * 2.2f) * 2f;
            MsGlow(0f, 12f, 33f + bob, 5.6f, 5.6f, 5.6f, rmHot);
            for (int k = 0; k < 2; k++)
            {
                float a = rmT * (k == 0 ? 1.4f : -1.9f) + k * 1.2f;
                MsHoop2(V3(0f, 12f, 33f + bob), V3(Mathf.Sin(a) * 0.9f, Mathf.Cos(a) * 0.5f, 0.75f), 10.5f + k * 2.6f, 0.9f, rmLit, 18);
            }
        }

        void RmBunker()
        {
            Rgba wall = new Rgba(0.4f, 0.44f, 0.4f);
            MsPart(V3(0f, -9f, 6f), 0f);
            MsO(0f, 0f, 36f, 36f); MsO(0f, 12f, 35f, 35f); MsO(0f, 24f, 27f, 27f); MsO(0f, 30f, 13f, 13f);
            MsLathe(wall, 10, 10, 0f, MathX.Tau / 20f);
            m3Bias = 2f;
            MsBox(0f, 32f, 13f, 19f, 4f, 5f, 1.2f, RmDark);
            RmBar(0f, 36.4f, 13f, 15.5f, 0.6f, 1.9f, rmHot);
            m3Bias = 0f;
            MsWhole();
            for (int row = 0; row < 2; row++)                                                                    // sandbags, two rows, laid like bricks
                for (int k = 0; k < 6 - row; k++)
                {
                    float a = MathX.Pi / 2f + (k - (5 - row) / 2f) * 0.34f;
                    Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), side = V3(-o.y, o.x, 0f);
                    MsBlob(o * 46f + V3(0f, 0f, 10f + row * 7.4f), side, o, Vector3.forward, 8.6f, 5.6f, 4.6f, (k + row) % 2 == 0 ? RmSand : RmSand.Mix(RmDark, 0.18f));
                }
            float spin = rmT * 1.3f, w = 11f;                                                                    // the shield over it
            Vector3 u = V3(Mathf.Cos(spin), Mathf.Sin(spin), 0f);
            float z0 = 58f + rmOn * Mathf.Sin(rmT * 2.4f) * 2f;
            msPlain = true;
            MsE(u * -w + V3(0f, 0f, z0 + 13f), u * w + V3(0f, 0f, z0 + 13f)); MsE(u * -w + V3(0f, 0f, z0 + 3f), u * w + V3(0f, 0f, z0 + 3f));
            MsE(u * (-w * 0.62f) + V3(0f, 0f, z0 - 5f), u * (w * 0.62f) + V3(0f, 0f, z0 - 5f)); MsE(V3(0f, 0f, z0 - 12f), V3(0f, 0f, z0 - 12.1f));
            MsSheet(rmLit.WithAlpha(0.85f), 0f, false);
            msPlain = false;
            m3Bias = 1f; MsVein(V3(0f, 0f, z0 + 11f), V3(0f, 0f, z0 - 9f), 1.1f, rmHot); MsVein(u * -(w - 1f) + V3(0f, 0f, z0 + 4f), u * (w - 1f) + V3(0f, 0f, z0 + 4f), 1.1f, rmHot); m3Bias = 0f;
        }

        void RmInfirmary()
        {
            Rgba white = new Rgba(0.78f, 0.83f, 0.86f);
            MsO(0f, 6f, 21f, 21f); MsO(0f, 13f, 19f, 19f); MsLathe(RmSteel, 16);                                 // the tank: its foot, what's in it, its cap
            MsPart(V3(0f, 0f, 0f), 0f);
            MsO(0f, 13f, 15.5f, 15.5f); MsO(0f, 48f, 15.5f, 15.5f);
            MsLathe(rmLit.Mix(RmDark, 0.35f), 16, 0, 0f, 0f, 0f, false);
            m3Bias = 2f;
            for (int k = 0; k < 6; k++)
            {
                float ph = Mathf.Repeat(rmT * 0.45f + k * 0.618f, 1f), x = Mathf.Sin(k * 2.7f) * 9f;
                if (rmOn > 0f)
                    MsGlow(x, Mathf.Sqrt(Mathf.Max(0f, 15.8f * 15.8f - x * x)), 15f + 31f * ph, 1.6f, 0.9f, 1.6f, rmHot);
            }
            MsVein(V3(-9f, 13f, 17f), V3(-9f, 13f, 44f), 0.8f, Rgba.White.WithAlpha(0.55f));
            m3Bias = 0f;
            MsO(0f, 48f, 18.5f, 18.5f); MsO(0f, 54f, 17f, 17f); MsO(0f, 57f, 9f, 9f); MsLathe(RmSteel, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(s * 35f, -4f, 18f, 9f, 9f, 12f, 1.8f, white);
                m3Bias = 1f; RmBar(s * 35f, 5.4f, 19f, 5.4f, 0.6f, 1.7f, rmLit); RmBar(s * 35f, 5.4f, 19f, 1.7f, 0.6f, 5.4f, rmLit); m3Bias = 0f;
                MsArm(V3(s * 35f, -4f, 31f), V3(s * 16f, -4f, 52f), V3(0f, 0f, 1f), 36f, 1.8f, 1.8f, 1.8f, RmLight, RmLight);
            }
            float z = 76f + rmOn * Mathf.Sin(rmT * 2.6f) * 2.4f, turn = rmT * 0.9f;                              // the cross over it
            Vector3 u = V3(Mathf.Cos(turn), Mathf.Sin(turn), 0f), v = V3(-u.y, u.x, 0f);
            msPlain = true;
            MsBox(V3(0f, 0f, z), u, v, Vector3.forward, V3(12f, 2.6f, 4f), 0f, rmHot); MsBox(V3(0f, 0f, z), u, v, Vector3.forward, V3(4f, 2.6f, 12f), 0f, rmHot);
            msPlain = false;
        }

        void RmMint()
        {
            float beat = Mathf.Repeat(rmT * 0.9f, 1f), down = rmOn * (beat < 0.18f ? beat / 0.18f : Mathf.Clamp01(1f - (beat - 0.3f) / 0.5f));  // (a quick strike, a slow lift)
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(s * 21f, -6f, 6f), V3(s * 21f, -6f, 58f), 4.4f, 3.8f, RmSteel, 10);
                m3Bias = 1f; MsHoop2(V3(s * 21f, -6f, 12f), Vector3.forward, 4.8f, 1.2f, RmLight, 10); m3Bias = 0f;
            }
            MsBox(0f, -6f, 60f, 28f, 9f, 5.4f, 2f, RmSteel);
            m3Bias = 1f; RmBar(0f, 3.4f, 60f, 20f, 0.6f, 1.2f, rmLit); m3Bias = 0f;
            float zp = 45f - 12f * down;
            MsLimb(V3(0f, -6f, zp), V3(0f, -6f, 80f - 12f * down), 3.2f, 3.2f, RmLight, 9);
            float w = zp * 0.22f;                                                                               // the wheel over it, turned by the screw
            Vector3 hub = V3(0f, -6f, 80f - 12f * down);
            MsHoop2(hub, Vector3.forward, 14f, 1.7f, RmLight, 18);
            for (int k = 0; k < 2; k++)
            {
                Vector3 o = V3(Mathf.Cos(w + k * MathX.Pi / 2f), Mathf.Sin(w + k * MathX.Pi / 2f), 0f) * 14f;
                MsLimb(hub - o, hub + o, 1.3f, 1.3f, RmLight, 6);
            }
            MsBox(0f, -6f, zp, 13f, 8f, 4.4f, 1.4f, RmLight);
            MsBox(0f, -4f, 14f, 17f, 12f, 8f, 2f, RmDark.Mix(RmSteel, 0.4f));
            RmCoin(V3(0f, -2f, 22.4f), 9f, beat < 0.5f ? rmHot : rmLit);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 7; k++)
                {
                    bool far = k >= 4;
                    RmCoin(V3(s * (far ? 40f : 29f) + Mathf.Sin(k * 3.1f) * 0.8f, (far ? 6f : 22f) + Mathf.Cos(k * 2.3f) * 0.8f, 6f + (far ? k - 4 : k) * 3.6f), 8f, k % 2 == 0 ? rmLit : rmLit.Mix(RmDark, 0.22f));
                }
            if (rmOn > 0f)
                MsGlow(0f, -2f, 26f + 34f * beat, 1.8f * (1f - beat), 1.8f * (1f - beat), 1.8f * (1f - beat), rmHot);
        }

        void RmCoin(Vector3 at, float r, Rgba col)
        {
            MsPart(at, 0f);
            MsO(0f, 0f, r, r); MsO(0f, 3f, r, r);
            MsLathe(col, 14);
            MsWhole();
        }

        void RmAcademy()
        {
            Rgba stone = new Rgba(0.58f, 0.56f, 0.68f), wood = new Rgba(0.3f, 0.2f, 0.36f), page = new Rgba(0.88f, 0.86f, 0.96f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 36f;
                MsBox(x, -8f, 9f, 8f, 8f, 3f, 1f, stone);
                MsLimb(V3(x, -8f, 12f), V3(x, -8f, 46f), 5.2f, 4.6f, stone, 10);
                MsBox(x, -8f, 49f, 7.6f, 7.6f, 2.8f, 1f, stone);
                MsGlow(x, -8f, 58f + rmOn * Mathf.Sin(rmT * 2f + s) * 1.5f, 4f, 4f, 4f, rmLit);
            }
            MsBox(0f, 0f, 9f, 15f, 11f, 3f, 1f, wood); MsBox(0f, 0f, 21f, 7f, 6f, 10f, 1.4f, wood);              // the lectern, the book open on it
            MsPart(V3(0f, 2f, 34f), 0f, 0f, -0.5f);
            MsBox(0f, 0f, 0f, 22f, 13f, 1.8f, 0.8f, wood);
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 ax = V3(Mathf.Cos(0.16f), 0f, s * Mathf.Sin(0.16f));
                MsBox(V3(s * 9.6f, 0f, 3.8f), ax, Vector3.up, V3(-ax.z, 0f, ax.x), V3(9.4f, 10.6f, 1.1f), 0.5f, page);
                m3Bias = 2f;
                for (int r = 0; r < 4; r++)
                    RmBar(s * 9.6f, -6.4f + r * 4.2f, 5.5f, r == 3 ? 4f : 6.6f, 0.55f, 0.2f, rmLit);
                m3Bias = 1f;
            }
            m3Bias = 0f;
            MsWhole();
            float z = 72f + rmOn * Mathf.Sin(rmT * 2.2f) * 2.2f, turn = rmT * 1.1f;                              // the star over it: two crossed spikes, a ring round them
            Vector3 c = V3(0f, 0f, z), u = V3(Mathf.Cos(turn), Mathf.Sin(turn), 0f);
            msPlain = true;
            foreach (var d in new[] { Vector3.forward * 13f, Vector3.forward * -13f, u * 10f, u * -10f })
                MsSpike(c, c + d, 3.6f, rmHot, 6);
            msPlain = false;
            MsGlow(0f, 0f, z, 4.6f, 4.6f, 4.6f, rmHot);
            MsHoop2(c, V3(Mathf.Sin(turn * 0.7f) * 0.7f, 0.35f, 0.75f), 16f, 0.9f, rmLit, 21);
        }

        void RmTreasury()
        {
            MsBox(0f, -14f, 37f, 36f, 14f, 31f, 2.6f, RmDark.Mix(RmSteel, 0.55f));
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(s * 33f, -1f, 37f, 3.4f, 2f, 31f, 1f, RmBrass); MsBox(0f, -1f, 37f + s * 28f, 34f, 2f, 3.4f, 1f, RmBrass);
            }
            MsHoop2(V3(0f, 1f, 37f), Vector3.up, 23f, 2.6f, RmBrass, 21);
            m3Bias = 2f;
            MsPart(V3(0f, 0f, 37f), 0f, 0f, -MathX.Pi / 2f);                                                     // (its axis out of the door)
            MsO(0f, 0f, 20.5f, 20.5f); MsO(0f, 4f, 19.5f, 19.5f); MsO(0f, 5.4f, 8f, 8f);
            MsLathe(RmLight, 18);
            m3Bias = 3f;
            MsHoop2(V3(0f, 0f, 2.6f), Vector3.forward, 21.6f, 0.8f, rmLit, 21);
            MsHoop2(V3(0f, 0f, 10f), Vector3.forward, 10f, 1.6f, RmBrass, 15);
            float turn = rmT * 0.8f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 o = V3(Mathf.Cos(turn + k * MathX.Pi / 3f), Mathf.Sin(turn + k * MathX.Pi / 3f), 0f) * 14f;
                MsLimb(V3(-o.x, -o.y, 10f), V3(o.x, o.y, 10f), 1.5f, 1.5f, RmBrass, 6);
            }
            m3Bias = 4f; MsGlow(0f, 0f, 11.6f, 3.4f, 3.4f, 2f, rmHot); m3Bias = 0f;
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)                                                                      // gold bars, two and one on top
                    MsBox(s * (k == 2 ? 36f : 31f + k * 10f), 18f, k == 2 ? 15f : 9f, 4.4f, 10f, 2.9f, 1.1f, k == 1 ? RmBrass.Mix(RmDark, 0.12f) : RmBrass);
            m3Bias = 1f; RmBar(0f, 0.6f, 71f, 22f, 0.6f, 1.6f, rmLit); m3Bias = 0f;
        }

        void RmStrongbox()
        {
            Rgba red = new Rgba(1f, 0.3f, 0.3f);
            MsBox(0f, 0f, 22f, 30f, 20f, 16f, 2.4f, RmSteel); MsBox(0f, 0f, 42f, 31f, 21f, 4.4f, 1.6f, RmLight.Mix(RmDark, 0.3f));
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(s * 19f, 0f, 26f, 3f, 21.4f, 20.4f, 1f, RmBrass.Mix(RmDark, 0.3f));
                MsLimb(V3(s * 31f, -6f, 26f), V3(s * 31f, 6f, 26f), 1.8f, 1.8f, RmLight, 7);
            }
            MsBox(0f, 20.6f, 32f, 7f, 2f, 7f, 1.2f, RmDark);
            m3Bias = 2f; MsGlow(0f, 23f, 32f, 3f, 1f, 3f, red); m3Bias = 0f;
        }
    }
}
