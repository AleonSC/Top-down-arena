using UnityEngine;

namespace Arena
{
    /// The Warden's prison standing up in the 3D view (its flat look, for Top-down: WardenLook.cs, WardenCageLook.cs), built with the kit (Sculpt.cs):
    ///   MsWatchtower   the corner tower on its four legs, its lamp turned to the pool, and PvLightCone, the light in the air between them
    ///   MsRiotDoor     the six barred double doors on the walls, shut until the riot bursts them open
    ///   MsYardGate     the Lockdown's gates: barred steel on rails with lit door posts, and the gold padlock
    ///   MsYardCage     the cage that drops on you, on its chain
    ///   MsYardNet      his net: flying, lying where it missed, or tight round the ones it caught
    /// Only the look: where they are, what they hit and when is Core/Warden.cs's, Core/WardenCage.cs's and Core/WardenNet.cs's. Each returns false when it isn't drawn this way.
    public partial class ArenaApp
    {
        const int MsYardIds = 1950000000;  // (theirs, for the kept triangles: the tower, + 10 the doors, + 100 the cages, + 200 the net, + 1000 the gates)
        const float YardLampZ = 126f, YardLampOut = 25f;  // the tower's lamp: how high, and how far from its middle toward the pool
        const float YardGateH = 34f, YardGateRun = 104f;  // a gate's height, and the longest piece of it built as one
        const float YardCageH = 66f, YardCageSky = 560f, YardCageFall = 0.34f;  // a cage's height to its shoulder; how far up it comes from, in how long
        static readonly Rgba YardSteel = new Rgba(0.42f, 0.47f, 0.58f), YardIron = new Rgba(0.2f, 0.225f, 0.29f), YardConcrete = WallConcrete.Mix(MWhite, 0.14f);
        static readonly Rgba YardGo = new Rgba(0.45f, 1f, 0.62f), YardGold = new Rgba(1f, 0.78f, 0.28f), YardBrass = new Rgba(0.76f, 0.53f, 0.13f), YardGoldDark = new Rgba(0.52f, 0.35f, 0.09f), YardRiot = new Rgba(1f, 0.5f, 0.16f);

        /// Start a thing of the yard's at `at`, `wide` to each side and `tall`. False: nothing to draw (it's out of the picture).
        bool YardBegin(V2 at, V2 group, float wide, float tall) =>
            !PvOffScreen(at.X - wide, at.Y - wide, 0f, at.X + wide, at.Y + wide, tall) && PvModelBegin(group);

        // --- The watchtower ----------------------------------------------------------------------------------------------

        /// Where the tower's lamp hangs while its light is on `pool`.
        static Vector3 YardLamp(V2 pool)
        {
            V2 d = (pool - Tower).Normalized() * YardLampOut;
            return new Vector3(Tower.X + d.X, Tower.Y + d.Y, YardLampZ);
        }

        bool MsWatchtower(V2 pool, bool lit, bool locked, bool alarm)
        {
            if (!MsFigures)
                return false;
            if (!YardBegin(Tower, Tower, 60f, 165f))
                return true;
            Rgba lamp = locked ? new Rgba(1f, 0.5f, 0.42f) : new Rgba(1f, 0.96f, 0.82f);
            V2 toward = (pool - Tower).Normalized();
            int phase = (lit ? 1 : 0) + (locked ? 2 : 0) + (alarm ? 4 : 0) + 8 * (int)((toward.Angle + MathX.Pi) * 60f);
            MsBegin(Tower, 0f, 1f, lit ? lamp.Mix(YardSteel, 0.35f) : YardSteel, 150f);
            msSeg = Mathf.Min(msSeg, 0.95f);  // (the same)
            if (!MsAgain(MsYardIds, 0f, phase))
            {
                msGloss = 0.5f;
                for (int k = 0; k < 4; k++)  // its legs on concrete feet, leaning in, braced on every side
                {
                    float x = (k & 1) == 0 ? -1f : 1f, y = (k & 2) == 0 ? -1f : 1f;
                    MsBox(x * 31f, y * 31f, 3f, 6.5f, 6.5f, 3f, 1.2f, YardConcrete);
                    MsLimb(V3(x * 31f, y * 31f, 5f), V3(x * 24f, y * 24f, 88f), 2.8f, 2.4f, YardIron.Mix(YardSteel, 0.4f), 7);
                }
                for (int side = 0; side < 4; side++)
                    for (int s = -1; s <= 1; s += 2)
                        MsLimb(YardSide(side, s * 29.5f, 24f, 29.5f), YardSide(side, -s * 25f, 78f, 25f), 1.2f, 1.2f, YardSteel.Darkened(0.2f), 5);
                MsBox(0f, 0f, 89f, 33f, 33f, 2.6f, 1f, YardIron);                                        // the deck and its rail
                for (int side = 0; side < 4; side++)
                {
                    for (int k = -1; k <= 1; k++)
                        MsLimb(YardSide(side, k * 31f, 91f, 31f), YardSide(side, k * 31f, 104f, 31f), 1.1f, 1.1f, YardSteel, 5);
                    MsLimb(YardSide(side, -31f, 104f, 31f), YardSide(side, 31f, 104f, 31f), 1.4f, 1.4f, SignYellow, 5);
                }
                msGloss = 0.12f;
                MsBox(0f, 0f, 104f, 19f, 19f, 13f, 1.4f, YardConcrete);                                  // the cabin, lit windows all round
                msPlain = true;
                m3Bias = 2f;
                for (int side = 0; side < 4; side++)
                    for (int s = -1; s <= 1; s += 2)
                        MsBox(YardSide(side, s * 8.6f, 109.5f, 19.4f), Vector3.right, Vector3.up, Vector3.forward, side < 2 ? V3(0.5f, 6.4f, 4.6f) : V3(6.4f, 0.5f, 4.6f), 0.1f, new Rgba(1f, 0.8f, 0.42f));
                msPlain = false;
                m3Bias = 0f;
                MsO(0f, 117f, 27f, 27f); MsO(0f, 119.5f, 27f, 27f); MsO(0f, 133f, 5f, 5f); MsO(0f, 135f, 0.2f, 0.2f);
                MsLathe(YardIron, 4, 4, 0f, MathX.Pi / 4f);
                // The searchlight: a drum on the rail, turned at its pool.
                Vector3 at = YardLamp(pool) - new Vector3(Tower.X, Tower.Y, 0f), aim = new Vector3(pool.X - Tower.X, pool.Y - Tower.Y, -YardLampZ).normalized;
                MsLimb(V3(at.x, at.y, 91f), at, 2.2f, 2.2f, YardIron, 6);
                msGloss = 0.9f;
                m3Bias = 3f;
                MsLimb(at - aim * 7f, at + aim * 4f, 6.5f, 9f, YardSteel, 12);
                m3Bias = 5f;
                MsGlow(at.x + aim.x * 11f, at.y + aim.y * 11f, at.z + aim.z * 11f, 7f, 7f, 7f, lit ? lamp : new Rgba(0.4f, 0.41f, 0.48f));
                if (lit)
                {
                    MsGlow(at.x + aim.x * 11f, at.y + aim.y * 11f, at.z + aim.z * 11f, 15f, 15f, 15f, lamp.WithAlpha(0.22f));
                    MsGlow(at.x + aim.x * 11f, at.y + aim.y * 11f, at.z + aim.z * 11f, 25f, 25f, 25f, lamp.WithAlpha(0.1f));
                }
                if (alarm)  // the last stand: a steady red beacon on its roof
                {
                    MsGlow(0f, 0f, 139f, 5.5f, 5.5f, 6.5f, new Rgba(1f, 0.25f, 0.2f));
                    MsGlow(0f, 0f, 139f, 15f, 15f, 15f, new Rgba(1f, 0.2f, 0.15f, 0.25f));
                }
                m3Bias = 0f;
                MsEnd(MsYardIds, 0f, phase);
            }
            PvModelEnd();
            return true;
        }

        /// A point on side `side` of a square thing: `along` it, `z` up, `out` from its middle.
        static Vector3 YardSide(int side, float along, float z, float outward) =>
            side == 0 ? V3(outward, along, z) : side == 1 ? V3(-outward, -along, z) : side == 2 ? V3(-along, outward, z) : V3(along, -outward, z);

        /// The searchlight's light in the air: a cone from the lamp to its pool on the floor, brightest at the lamp, dust drifting in it.
        void PvLightCone(V2 pool, float r, Rgba c, float on, float t)
        {
            const int n = 28;
            Vector3 from = YardLamp(pool);
            PvModelBegin((Tower + pool) * 0.5f);
            for (int layer = 0; layer < 2; layer++)
            {
                float wide = layer == 0 ? 1f : 0.55f, top = layer == 0 ? 0.17f : 0.13f, low = layer == 0 ? 0.035f : 0.025f;
                SetColor(c.WithAlpha(top * on));
                Color hi = glCur;
                SetColor(c.WithAlpha(low * on));
                Color lo = glCur;
                for (int i = 0; i < n; i++)
                {
                    V2 a = pool + V2.FromAngle(MathX.Tau * i / n) * (r * wide), b = pool + V2.FromAngle(MathX.Tau * (i + 1) / n) * (r * wide);
                    glCur = hi; PvVtx(PvToCam(from.x, from.y, from.z));
                    glCur = lo; PvVtx(PvToCam(a.X, a.Y, 0f)); PvVtx(PvToCam(b.X, b.Y, 0f));
                }
            }
            for (int k = 0; k < 22; k++)
            {
                float f = 0.12f + 0.84f * MathX.Fmod(k * 0.137f + t * 0.03f, 1f), a = k * 2.4f + t * 0.25f, out1 = r * f * (0.2f + 0.6f * MathX.Fmod(k * 0.61f, 1f));
                Vector3 p = Vector3.Lerp(from, new Vector3(pool.X, pool.Y, 0f), f) + new Vector3(Mathf.Cos(a) * out1, Mathf.Sin(a) * out1, 6f + 5f * Mathf.Sin(t * 0.8f + k));
                float s = 1f + (k % 3) * 0.5f;
                SetColor(c.WithAlpha(0.5f * on * (0.55f + 0.45f * Mathf.Sin(t * 2f + k))));
                Vector3 x = pvRight * s, y = pvUp * s;
                PvModelTri(p - x, p - y, p + x);
                PvModelTri(p - x, p + x, p + y);
            }
            PvModelEnd();
        }

        // --- The riot's doors ----------------------------------------------------------------------------------------------

        /// Riot door `k`: barred double doors in a concrete frame. `open`: 0 shut .. 1 thrown back, the riot's fires lit behind them.
        bool MsRiotDoor(int k, float open, float t)
        {
            V2 d = game.RiotDoorAt(k), f = Game.RiotDoorInward(k);
            if (!MsFigures)
                return false;
            if (!YardBegin(d, d + f * 10f, 75f, 90f))
                return true;
            const float half = 52f;
            bool near = f.Y < 0f;  // on the wall nearest the camera, which is cut away: low, so it hides nobody
            float top = near ? 26f : 62f, face = f.Angle, flick = open > 0f ? 0.8f + 0.2f * Mathf.Sin(t * 7f + k * 2f) * Mathf.Sin(t * 3.1f + k) : 0f;
            int phase = (int)(open * 200f) + 256 * (open > 0f ? (int)(flick * 12f) : 0);
            MsBegin(d, face, 1f, open > 0f ? YardRiot.Mix(YardSteel, 0.4f) : YardSteel, 70f);
            msSeg = Mathf.Min(msSeg, 0.95f);  // (it hardly moves: built every other frame at most)
            if (!MsAgain(MsYardIds + 10 + k, face, phase))
            {
                msPlain = true;
                MsBox(0.8f, 0f, top * 0.5f, 0.5f, half, top * 0.5f, 0.1f, new Rgba(0.035f, 0.035f, 0.055f).Mix(YardRiot, 0.75f * open * flick));  // what's behind it
                msPlain = false;
                msGloss = 0.12f;
                m3Bias = 1f;
                for (int s = -1; s <= 1; s += 2)
                    MsBox(5f, s * (half + 6f), top * 0.5f, 6f, 6f, top * 0.5f, 1.3f, YardConcrete);
                if (!near)
                {
                    MsBox(5f, 0f, top + 5f, 6f, half + 13f, 5.5f, 1.3f, YardConcrete);                       // the lintel, striped
                    m3Bias = 3f;
                    for (int q = 0; q < 9; q++)
                        MsVein(V3(11.6f, -half - 6f + q * (half * 2f + 4f) / 8f, top + 1.8f), V3(11.6f, -half + 2f + q * (half * 2f + 4f) / 8f, top + 8.2f), 1.8f, SignYellow);
                    MsGlow(6f, 0f, top + 13f, 5f, 5f, 5f, new Rgba(0.3f, 0.07f, 0.07f).Mix(AlarmRed, open));   // its lamp
                    if (open > 0f)
                        MsGlow(6f, 0f, top + 13f, 13f, 13f, 13f, AlarmRed.WithAlpha(0.22f * open));
                }
                msGloss = 0.85f;
                for (int s = -1; s <= 1; s += 2)  // the leaves, hung from the posts; thrown back past square, one of them off its top hinge
                {
                    float swing = open * (s < 0 ? 1.95f : 1.7f), sag = open * (s < 0 ? 0.09f : 0f);
                    Vector3 hinge = V3(8f, s * half, 0f), along = V3(Mathf.Sin(swing), -s * Mathf.Cos(swing), -sag).normalized, up = V3(0f, s * sag, 1f).normalized;
                    Rgba bar = YardSteel.Mix(YardRiot, 0.25f * open);
                    m3Bias = 2f;
                    for (int q = 0; q <= 5; q++)
                        MsLimb(hinge + along * (2f + q * 9.6f) + up * (3f + sag * 40f), hinge + along * (2f + q * 9.6f) + up * (top - 3f), 1.7f, 1.7f, bar, 7);
                    m3Bias = 3f;
                    for (int z = 0; z < 3; z++)
                    {
                        float h = z == 0 ? 4f : z == 1 ? top * 0.52f : top - 3f;
                        MsLimb(hinge + along * 1f + up * (h + (z == 0 ? sag * 40f : 0f)), hinge + along * 51f + up * (h + (z == 0 ? sag * 40f : 0f)), 2.3f, 2.3f, YardIron.Mix(YardSteel, 0.35f), 6);
                    }
                }
                m3Bias = 4f;
                if (open <= 0f)
                    MsBox(11f, 0f, top * 0.52f, 2f, 7f, 5f, 1f, YardBrass);                                      // the lock across them
                m3Bias = 0f;
                MsEnd(MsYardIds + 10 + k, face, phase);
            }
            PvModelEnd();
            return true;
        }

        /// The riot's firelight on the floor in front of an open door.
        void PvRiotGlow(int k, float open, float t)
        {
            float flick = 0.85f + 0.15f * Mathf.Sin(t * 7f + k * 2f) * Mathf.Sin(t * 3.1f + k);
            for (int i = 0; i < 9; i++)
                HalfDisc(game.RiotDoorAt(k), 46f + i * 13f, Game.RiotDoorInward(k).Angle, YardRiot.WithAlpha(0.05f * open * flick));
        }

        // --- The gates -------------------------------------------------------------------------------------------------------

        readonly float[] yardCuts = new float[6];

        /// A gate as barred steel sliding on its rails, rising out of the floor while it warns. The doors between its lit posts are where the push
        /// bullets leave a gap (DrawGate's), its lock a standing gold padlock. `nth`: which gate it is.
        bool MsYardGate(WardenGate g, int nth, float t)
        {
            if (!MsFigures)
                return false;
            V2 o = game.BossLo, m = game.BossHi;
            float back = Game.GateBack(g), mid = (g.Front + back) * 0.5f, deep = Mathf.Abs(g.Front - back) * 0.5f + Game.GateBulletR;
            if (g.Warn > 0f)
                mid = g.Dir > 0f ? o.Y + deep : m.Y - deep;
            float rise = g.Warn > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - g.Warn / Game.GateWarn)) : 1f, h = 5f + (YardGateH - 5f) * rise;
            float lockHalf = (g.LockOpen ? Game.LockDoor : Game.LockW) * 0.5f;
            yardCuts[0] = g.Gap1; yardCuts[1] = g.Gap1 + Game.GateDoor; yardCuts[2] = g.LockX - lockHalf; yardCuts[3] = g.LockX + lockHalf; yardCuts[4] = g.Gap2; yardCuts[5] = g.Gap2 + Game.GateDoor;
            int id = MsYardIds + 1000 + (nth & 7) * 100;
            float go = Game.GateHolding(g) || g.Warn > 0f ? 0.34f + 0.16f * Mathf.Sin(t * 12f) : 0.16f;
            for (int k = 0; k < 6; k += 2)  // the doors: green floor between the posts
                if (k != 2 || g.LockOpen)
                    FillRect(yardCuts[k], mid - deep - 3f, yardCuts[k + 1] - yardCuts[k], deep * 2f + 6f, YardGo.WithAlpha(go));
            float from = o.X;
            for (int k = 0; k <= 6; k += 2)
            {
                float to = k < 6 ? yardCuts[k] : m.X, len = to - from;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / YardGateRun));
                for (int i = 0; i < n && len > 4f; i++)
                    MsGateRun(id++, new V2(from + len * (i + 0.5f) / n, mid), len / n * 0.5f, deep, h, g.Dir);
                if (k < 6)
                {
                    if (k != 2 || g.LockOpen)
                    {
                        MsGatePost(id++, new V2(to, mid), deep, h, k == 2);
                        MsGatePost(id++, new V2(yardCuts[k + 1], mid), deep, h, k == 2);
                    }
                    else
                        MsGateLock(id++, new V2(g.LockX, mid), deep, h, g.LockHp, t);
                    from = yardCuts[k + 1];
                }
            }
            return true;
        }

        /// A stretch of gate, `half` to each side: two rails, bars in two staggered rows leaning together, and lit chevrons along the top, the way it shoves you.
        void MsGateRun(int id, V2 at, float half, float deep, float h, float dir)
        {
            int phase = (int)(half * 8f) * 64 + (int)h + (dir > 0f ? 0 : 1 << 20);
            if (!YardBegin(at, at, half + 4f, 40f))
                return;
            MsBegin(at, 0f, 1f, PushCol, 34f);
            if (!MsAgain(id, 0f, phase))
            {
                msGloss = 0.7f;
                MsBox(0f, 0f, 2.6f, half, deep, 2.6f, 0.8f, YardIron.Mix(PushCol, 0.18f));
                MsBox(0f, 0f, h - 2.4f, half, deep * 0.42f, 2.4f, 0.8f, YardIron.Mix(PushCol, 0.4f));
                int bars = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 15f));
                for (int i = 0; i < bars && h > 9f; i++)
                {
                    float x = -half + half * 2f * (i + 0.5f) / bars, y = (i & 1) == 0 ? deep * 0.75f : -deep * 0.75f;
                    MsLimb(V3(x, y, 4f), V3(x, y * 0.45f, h - 3f), 2f, 2f, PushCol, 6);
                }
                m3Bias = 3f;
                msPlain = true;
                int chevrons = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 26f));
                for (int i = 0; i < chevrons; i++)
                {
                    float x = -half + half * 2f * (i + 0.5f) / chevrons;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 arm = V3(s * 0.66f, -dir * 0.75f, 0f);
                        MsBox(V3(x + s * 3f, 0f, h + 0.4f), arm, V3(arm.y, -arm.x, 0f), Vector3.forward, V3(4.7f, 1.3f, 0.3f), 0f, PushLead);
                    }
                }
                msPlain = false;
                m3Bias = 0f;
                MsEnd(id, 0f, phase);
            }
            PvModelEnd();
        }

        /// A door's post, a green lamp on top; gold trimmed, the door a broken lock left.
        void MsGatePost(int id, V2 at, float deep, float h, bool broken)
        {
            int phase = (int)h + (broken ? 64 : 0);
            if (!YardBegin(at, at, 24f, 50f))
                return;
            MsBegin(at, 0f, 1f, YardGo, 40f);
            if (!MsAgain(id, 0f, phase))
            {
                msGloss = 0.6f;
                MsBox(0f, 0f, (h + 4f) * 0.5f, 3.6f, deep, (h + 4f) * 0.5f, 1f, broken ? YardGoldDark : YardIron.Mix(PushCol, 0.3f));
                m3Bias = 3f;
                MsVein(V3(0f, -deep * 0.8f, h + 5f), V3(0f, deep * 0.8f, h + 5f), 2.4f, YardGo);
                MsVein(V3(0f, deep + 0.5f, 4f), V3(0f, deep + 0.5f, h), 1.6f, YardGo);
                m3Bias = 0f;
                MsEnd(id, 0f, phase);
            }
            PvModelEnd();
        }

        /// The gold padlock in a gate's middle, cracking as it's shot.
        void MsGateLock(int id, V2 at, float deep, float h, int hp, float t)
        {
            float half = Game.LockW * 0.5f, body = h * 0.74f;
            int phase = (int)h + 64 * hp;
            Circle(at, 34f, YardGold.WithAlpha(0.1f + 0.05f * Mathf.Sin(t * 5f)), 24);
            if (!YardBegin(at, at, 24f, 50f))
                return;
            MsBegin(at, 0f, 1f, YardGold, 40f);
            if (!MsAgain(id, 0f, phase))
            {
                msGloss = 0.95f;
                MsBox(0f, 0f, body * 0.5f + 1f, half, deep + 3f, body * 0.5f, 2.2f, YardBrass);
                Vector3 last = Vector3.zero;
                for (int k = 0; k <= 6; k++)  // the shackle
                {
                    float a = MathX.Pi * k / 6f;
                    var p = V3(Mathf.Cos(a) * half * 0.62f, 0f, body + 2f + Mathf.Sin(a) * h * 0.42f);
                    if (k > 0)
                        MsLimb(last, p, 2.3f, 2.3f, new Rgba(0.82f, 0.86f, 0.94f), 7);
                    last = p;
                }
                m3Bias = 4f;
                var hole = new Rgba(0.16f, 0.09f, 0.02f);
                float z = body * 0.55f, y = deep + 3.4f;
                MsGlow(0f, y, z + 2f, 3f, 0.8f, 3f, hole);
                MsVein(V3(0f, y, z), V3(0f, y, z - 6f), 1.3f, hole);
                for (int i = 0; i < Game.LockHits - hp && i < 5; i++)
                {
                    float cx = -half + 4f + i * 7 % 16, cz = 5f + i * 11 % 15;
                    MsVein(V3(cx, y, cz), V3(cx + 5f, y, cz + 4f), 0.9f, hole);
                    MsVein(V3(cx + 5f, y, cz + 4f), V3(cx + 3f, y, cz + 9f), 0.8f, hole);
                }
                m3Bias = 0f;
                MsEnd(id, 0f, phase);
            }
            PvModelEnd();
        }

        // --- The cage ----------------------------------------------------------------------------------------------------------

        /// A cage `z` over the floor: a round of bars between two hoops, more of them closing over the top to a ring, the chain going up out of sight.
        /// `amber`: how much its bars glow (somebody's in it), `alpha`: its opacity. In two halves, so whoever's inside stands between them.
        bool MsYardCage(int nth, V2 c, float z, float amber, float alpha, float shake)
        {
            if (!MsFigures)
                return false;
            const int bars = 16;
            float r = Game.CageR, top = YardCageH;
            for (int half = 0; half < 2; half++)
            {
                float side = half == 0 ? -1f : 1f;  // the far half, then the near one
                if (!PvModelBegin(c + new V2(0f, side * r * 0.7f)))
                    return false;
                int id = MsYardIds + 100 + (nth & 31) * 2 + half, phase = (int)z + 1000 * (int)(amber * 10f) + 20000 * (int)(shake * 10f + 20f);
                MsBegin(c, 0f, 1f, YardSteel.Mix(YardGold, amber), 80f);
                mAlpha = alpha;
                m3Rise = z;
                if (!MsAgain(id, 0f, phase))
                {
                    Rgba bar = YardSteel.Mix(YardGold, 0.4f * amber), hoop = YardIron.Mix(YardSteel, 0.3f).Mix(YardGoldDark, 0.4f * amber);
                    msGloss = 0.85f;
                    var apex = V3(shake, 0f, top + 26f);
                    for (int k = 0; k < bars / 2; k++)
                    {
                        float a = side * (k + 0.5f) * MathX.Tau / bars, a1 = side * k * MathX.Tau / bars, a2 = side * (k + 1) * MathX.Tau / bars;
                        Vector3 foot = MsRound(a, r, 0f), neck = foot + V3(shake, 0f, top);
                        MsLimb(foot, neck, 2.2f, 2.2f, bar, 7);
                        Vector3 knee = Vector3.Lerp(neck, apex, 0.5f) + V3(0f, 0f, 9f);
                        MsLimb(neck, knee, 2f, 2f, bar, 6);
                        MsLimb(knee, apex, 2f, 2f, bar, 6);
                        for (int q = 0; q < 3; q++)  // the hoops
                        {
                            float hz = q == 0 ? 3f : q == 1 ? top * 0.5f : top;
                            Vector3 p = MsRound(a1, r, hz), n = MsRound(a2, r, hz);
                            MsBox((p + n) * 0.5f + V3(shake * hz / top, 0f, 0f), (n - p).normalized, MsRound(a, 1f, 0f), Vector3.forward, V3((n - p).magnitude * 0.5f + 0.5f, 2.6f, q == 1 ? 1.8f : 3f), 0.7f, hoop);
                        }
                    }
                    if (half == 1)
                    {
                        MsO(shake, top + 24f, 9f, 9f); MsO(shake, top + 30f, 9f, 9f); MsO(shake, top + 33f, 4f, 4f);
                        MsLathe(hoop, 12);
                        for (int k = 0; k < 22 && top + 36f + k * 13f + z < 620f; k++)  // the chain, link by link
                            MsBlob(V3(shake, 0f, top + 38f + k * 13f), Vector3.right, Vector3.up, Vector3.forward, k % 2 == 0 ? 1.4f : 3f, k % 2 == 0 ? 3f : 1.4f, 7f, YardSteel);
                        m3Bias = 4f;  // its lock, at the front
                        MsBox(shake * 0.5f, r + 3f, top * 0.5f, 6f, 3f, 6.5f, 1.4f, YardBrass.Mix(YardGold, amber));
                        m3Bias = 0f;
                    }
                    MsEnd(id, 0f, phase);
                }
                m3Rise = 0f;
                PvModelEnd();
            }
            return true;
        }

        // --- The net -----------------------------------------------------------------------------------------------------------

        /// On the floor, toward the camera.
        V2 YardToMe => new V2(-pvFwd.x, -pvFwd.y).Normalized();

        /// The net `z` over the floor, `r` wide to each side and `tall` in the middle, so it hangs like a bell (or lies flat): rows of diamond meshes from
        /// its middle out to a rope with a lead weight at each knot. `clock`: what its rim ripples by (0: it lies still). In two halves, the near one
        /// drawn after whoever is under it; both over the walls while it's higher than they are.
        bool MsYardNet(int nth, V2 c, float z, float r, float tall, float turn, float alpha, float clock)
        {
            if (!MsFigures)
                return false;
            if (PvOffScreen(c.X - r, c.Y - r, 0f, c.X + r, c.Y + r, z + tall))
                return true;
            V2 toMe = YardToMe;
            float first = toMe.Angle, ripple = clock == 0f ? 0f : 0.05f * r, thick = Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(r / Game.NetR));
            for (int half = 0; half < 2; half++)
            {
                if (!PvModelBegin(c + toMe * ((half == 0 ? -r * 0.6f : r * 0.8f) + z * 3f)))
                    return false;
                int id = MsYardIds + 200 + (nth & 7) * 2 + half, phase = Time.frameCount;
                MsBegin(c, 0f, 1f, NetCol, 90f);
                mAlpha = alpha;
                m3Rise = z;
                if (!MsAgain(id, 0f, phase))
                {
                    msGloss = 0.15f;
                    // (the knots go along with the net as it turns: this half has the ones on its side of it)
                    int k0 = Mathf.CeilToInt((first + (half == 0 ? 0.5f : -0.5f) * MathX.Pi - turn) / (MathX.Tau / NetKnots));
                    for (int row = 1; row <= NetRows; row++)
                        for (int k = k0; k < k0 + NetKnots / 2; k++)
                        {
                            Vector3 knot = NetKnot(turn, row, k, r, tall, ripple, clock);
                            if (row == 1)
                                MsLimb(V3(0f, 0f, tall + 1f), knot, thick, thick * 0.8f, NetCol, 4);
                            else
                                for (int s = 0; s < 2; s++)  // to the two it hangs from
                                    MsLimb(NetKnot(turn, row - 1, k + s - ((row & 1) == 0 ? 1 : 0), r, tall, ripple, clock), knot, thick, thick, NetCol, 4);
                            if (row < NetRows)
                                continue;
                            MsLimb(knot, NetKnot(turn, row, k + 1, r, tall, ripple, clock), thick * 1.5f, thick * 1.5f, NetCol.Darkened(0.25f), 5);
                            MsBlob(knot, Vector3.right, Vector3.up, Vector3.forward, thick * 2.6f, thick * 2.6f, thick * 2.6f, NetLead);
                        }
                    MsEnd(id, 0f, phase);
                }
                m3Rise = 0f;
                PvModelEnd();
            }
            return true;
        }

        /// Where knot `k` of row `row` is.
        static Vector3 NetKnot(float turn, int row, int k, float r, float tall, float ripple, float clock)
        {
            float f = NetOut(row), a = NetAngle(turn, row, k), outward = r * Mathf.Sin(f * MathX.Pi / 2f), wave = ripple * f * Mathf.Sin(clock * 15f + a * 3f);
            return V3(Mathf.Cos(a) * outward, Mathf.Sin(a) * outward, Mathf.Max(1.5f, tall * (1f - Mathf.Pow(f, 2.3f)) + wave + ripple * f));
        }
    }
}
