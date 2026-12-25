using UnityEngine;

namespace Arena
{
    /// The ten entrances (BossShow.cs): how each boss's body comes in, and what happens round it, by the second. The clips in Tools/Blender/<boss>_moves.py ("shows")
    /// strike on the same times.
    ///   Warden       his Lockdown cell closes, the bars drop, he breaks out of it (WardenIntro.cs)     Hive Queen  down out of a swirl of bees, 1.55 lands, 2.25 shrieks
    ///   Reapers      out of a pool each, their scythes going round, 2.2 planted                          Singularity a point draws everything in, 1.7 it opens
    ///   Colossus     the floor cracks, 0.6 it climbs out of it, 2.62 both fists down                     Duelist     0.75 drops into the spotlight, 1.1 lands, 2.5 salutes
    ///   Lich         a grave drawn in green fire, 0.95 he climbs out, 2.3 his staff comes down           Herald      0.7 thrown down by lightning, 2.2 calls it again
    ///   Devourer     something under the floor, 1.05 it breaks through, 1.95 it roars                    Eclipse     the sun comes up, 2.2 the moon shuts it
    public partial class ArenaApp
    {
        static readonly Rgba ShowGreen = new Rgba(0.42f, 1f, 0.6f), ShowViolet = new Rgba(0.62f, 0.4f, 1f), ShowLava = new Rgba(1f, 0.5f, 0.14f), ShowHoney = new Rgba(1f, 0.74f, 0.2f),
            ShowStorm = new Rgba(0.5f, 0.78f, 1f), ShowRose = new Rgba(0.95f, 0.16f, 0.32f), ShowGore = new Rgba(0.8f, 0.14f, 0.2f), ShowSun = new Rgba(1f, 0.76f, 0.3f), ShowStone = new Rgba(0.6f, 0.52f, 0.44f),
            ShowBone = new Rgba(0.88f, 0.86f, 0.76f), ShowSteel = new Rgba(0.62f, 0.68f, 0.8f), ShowVoid = new Rgba(0.02f, 0.01f, 0.05f), ShowBlack = new Rgba(0f, 0f, 0f);

        static Rgba SoulOf(BossShow b) => b.E.Type == EnemyType.ReaperOfDusk ? DuskCol : b.E.Type == EnemyType.ReaperOfDawn ? DawnCol : DualGold;

        void PoseIn(BossShow b, float s, ref ShowPose p)
        {
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                    p.A = (s - WiSeen) / 0.65f;
                    p.Ink = new Rgba(0.16f, 0.08f, 0.13f); p.Tint = 0.9f * (1f - Mathf.Clamp01((s - WiLit) / 0.4f));
                    break;
                case EnemyType.HiveQueen:
                    p.A = s / 0.5f;
                    p.Z = 330f * (1f - Smooth(s, 0f, 1.62f)) + 5f * Mathf.Sin(s * 9f) * Mathf.Clamp01(1.4f - s);
                    p.K = 1f + 0.45f * (1f - Smooth(s, 0f, 1.6f));
                    break;
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn:
                    p.Z = -88f * (1f - Smooth(s, 0.35f, 1.55f)); p.A = (s - 0.35f) / 0.35f;
                    p.K = 0.6f + 0.4f * Smooth(s, 0.35f, 1.4f);
                    p.Ink = SoulOf(b); p.Tint = 0.8f * (1f - Smooth(s, 0.9f, 1.7f));
                    break;
                case EnemyType.Singularity:
                    p.A = (s - 1.6f) / 0.12f;
                    p.K = 0.05f + 0.95f * TEase((s - 1.65f) / 0.5f) + 0.22f * Hop(Mathf.Clamp01((s - 1.65f) / 0.7f));
                    p.Tint = 1f - Mathf.Clamp01((s - 1.7f) / 0.35f);
                    break;
                case EnemyType.Colossus:
                    p.Z = -120f * (1f - Smooth(s, 0.55f, 1.75f)); p.A = (s - 0.5f) / 0.2f;
                    p.K = 0.7f + 0.3f * Smooth(s, 0.55f, 1.5f);
                    p.Ink = ShowLava; p.Tint = 0.55f * (1f - Smooth(s, 0.9f, 2f));
                    break;
                case EnemyType.Duelist:
                    p.A = (s - 0.72f) / 0.08f;
                    p.Z = 420f * (1f - Fall2(Mathf.Clamp01((s - 0.72f) / 0.38f)));
                    p.K = 1f + 0.5f * p.Z / 420f;
                    break;
                case EnemyType.Lich:
                    p.Z = -92f * (1f - Smooth(s, 0.85f, 1.95f)); p.A = (s - 0.8f) / 0.25f;
                    p.K = 0.65f + 0.35f * Smooth(s, 0.85f, 1.8f);
                    p.Ink = ShowGreen; p.Tint = 0.75f * (1f - Smooth(s, 1.2f, 2.1f));
                    break;
                case EnemyType.StormHerald:
                    p.A = (s - 0.72f) / 0.06f;
                    p.Tint = 1f - Mathf.Clamp01((s - 0.8f) / 0.45f);
                    break;
                case EnemyType.Devourer:
                    p.A = (s - 1f) / 0.1f;
                    p.Z = s < 1.45f ? Mathf.Lerp(-150f, 46f, TEase((s - 1f) / 0.45f)) : 46f * (1f - Fall2(Mathf.Clamp01((s - 1.45f) / 0.22f)));
                    p.K = 0.75f + 0.25f * Smooth(s, 1f, 1.4f);
                    break;
                case EnemyType.Eclipse:
                    p.A = (s - 0.15f) / 0.6f;
                    p.Z = -60f * (1f - Smooth(s, 0f, 1.5f)); p.K = 0.25f + 0.75f * Smooth(s, 0.1f, 1.6f) + 0.12f * Hop(Mathf.Clamp01((s - 2.15f) / 0.5f));
                    p.Ink = new Rgba(1f, 0.95f, 0.8f); p.Tint = 0.9f * (1f - Smooth(s, 0.5f, 1.7f)) + 0.8f * Hop(Mathf.Clamp01((s - 2.15f) / 0.35f));
                    break;
            }
        }

        /// Before the enemies: what a show does to the floor.
        void DrawBossShowsUnder(float t)
        {
            if (!fxOn || showGame != game)
                return;
            foreach (var b in bossShows)
                if (b.Falls)
                    FallUnder(b, ShowT(b), t);
                else
                    EntranceUnder(b, ShowT(b), t);
        }

        /// After them: what's in the air round it.
        void DrawBossShowsOver(float t)
        {
            if (!fxOn || showGame != game)
                return;
            for (int i = 0; i < bossShows.Count; i++)
            {
                var b = bossShows[i];
                if (!b.Falls && b.E.Type == EnemyType.Warden)
                    DrawWardenIntro(b, ShowT(b));  // its Lockdown cell (WardenIntro.cs)
                if (!BsBegin(b.At, i, b.D.Ink))
                    continue;
                if (b.Falls)
                    FallOver(b, ShowT(b), t);
                else
                    EntranceOver(b, ShowT(b), t);
                BsEnd();
            }
        }

        void EntranceUnder(BossShow b, float s, float t)
        {
            V2 c = b.At;
            float r = b.R;
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                    BsShine(c, 150f, WiInk, 0.34f * Mathf.Clamp01((s - WiLit) / 0.3f) * (1f - Smooth(s, WiBreak, WiBreak + 0.7f)));
                    BsShock(c, s, WiClose1, 0.45f, 70f, 210f, 6f, ShowSteel);
                    BsCracks(c, TEase((s - WiBreak) / 0.2f), 150f, 9, WiInk.WithAlpha(0.8f), 1f - Smooth(s, WiBreak + 0.6f, WiBreak + 1.8f), b.Seed);
                    break;
                case EnemyType.HiveQueen:
                {
                    float near = Smooth(s, 0f, 1.55f);
                    Circle(c, r * (0.5f + 0.7f * near), new Rgba(0f, 0f, 0f, 0.42f * near * (1f - Smooth(s, 1.6f, 1.9f))), 28);  // her shadow as she comes down
                    ShowComb(c, s, 1.55f, 3.6f, b.Seed);
                    BsShock(c, s, 1.55f, 0.6f, r, 260f, 9f, ShowHoney); BsShock(c, s, 2.25f, 0.55f, r, 330f, 7f, ShowHoney); BsShock(c, s, 2.42f, 0.55f, r, 330f, 5f, ShowHoney); BsShock(c, s, 2.59f, 0.6f, r, 360f, 4f, ShowHoney);
                    break;
                }
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn:
                {
                    var soul = SoulOf(b);
                    float open = TEase(s / 0.5f) * (1f - Smooth(s, 1.9f, 2.5f));
                    BsShine(c, 190f * open, soul, 0.35f * open);
                    BsPool(c, r * 1.45f * open, ShowVoid, soul, 1f);
                    BsSigil(c, r * 2.1f, 6, 2, t * (b.E.Type == EnemyType.ReaperOfDusk ? 0.7f : -0.7f), Mathf.Clamp01(s / 0.8f), soul, 0.8f * (1f - Smooth(s, 2.2f, 2.9f)));
                    BsShock(c, s, 2.2f, 0.55f, r, 230f, 8f, soul);
                    BsCracks(c, TEase((s - 2.2f) / 0.15f), 110f, 7, soul, 1f - Smooth(s, 2.6f, 3.8f), b.Seed);
                    break;
                }
                case EnemyType.Singularity:
                {
                    float pull = Smooth(s, 0f, 1.6f) * (1f - Smooth(s, 1.65f, 1.8f));
                    FanGradient(c, 420f, ShowVoid.WithAlpha(0.75f * pull), ShowVoid.WithAlpha(0f), 40);
                    for (int i = 0; i < 4; i++)  // rings of the floor's light falling in
                    {
                        float k = 1f - MathX.Fmod(s * 0.9f + i * 0.25f, 1f);
                        Arc(c, 30f + 330f * k * k, 2.5f, ShowViolet.WithAlpha(0.7f * pull * (1f - k)), 48);
                    }
                    BsShine(c, 300f, ShowViolet, 0.7f * Hop(Mathf.Clamp01((s - 1.6f) / 0.8f)));
                    BsShock(c, s, 1.7f, 0.7f, 20f, 420f, 12f, ShowViolet); BsShock(c, s, 1.85f, 0.8f, 20f, 330f, 6f, new Rgba(1f, 0.75f, 0.45f)); BsShock(c, s, 2.4f, 0.6f, 40f, 240f, 5f, ShowViolet);
                    break;
                }
                case EnemyType.Colossus:
                {
                    float gone = 1f - Smooth(s, 3.6f, 5.1f), heat = 0.6f + 0.25f * Mathf.Sin(t * 11f);
                    BsShine(c, 230f, ShowLava, 0.5f * Smooth(s, 0.1f, 0.6f) * (1f - Smooth(s, 1.8f, 2.6f)));
                    BsCracks(c, Mathf.Clamp01(s / 0.6f), 210f, 13, ShowLava.WithAlpha(heat * (1f - Smooth(s, 2.6f, 4.4f))), gone, b.Seed);
                    BsPool(c, r * 1.35f * Smooth(s, 0.45f, 0.7f) * (1f - Smooth(s, 1.7f, 2.3f)), new Rgba(0.16f, 0.05f, 0.02f), ShowLava, 1f);
                    BsShock(c, s, 2.62f, 0.7f, r, 380f, 14f, new Rgba(1f, 0.8f, 0.5f)); BsShock(c, s, 2.72f, 0.8f, r, 300f, 6f, ShowLava);
                    BsCracks(c, TEase((s - 2.62f) / 0.12f), 290f, 9, ShowLava.WithAlpha(1f - Smooth(s, 2.8f, 4.2f)), gone, b.Seed + 7);
                    break;
                }
                case EnemyType.Duelist:
                {
                    float light = Smooth(s, 0f, 0.35f) * (1f - Smooth(s, 2.9f, 3.6f));
                    var warm = new Rgba(1f, 0.9f, 0.72f);
                    FanGradient(c, 420f, new Rgba(0f, 0f, 0f, 0f), new Rgba(0.05f, 0f, 0.03f, 0.55f * light), 40);
                    Circle(c, 92f, warm.WithAlpha(0.2f * light), 44); Circle(c, 76f, warm.WithAlpha(0.16f * light), 40); Arc(c, 92f, 2f, warm.WithAlpha(0.6f * light), 48);
                    Circle(c, r * (0.4f + 0.7f * Smooth(s, 0.6f, 1.1f)), new Rgba(0f, 0f, 0f, 0.4f * Smooth(s, 0.6f, 1.1f) * (1f - Smooth(s, 1.1f, 1.3f))), 24);
                    BsShock(c, s, 1.1f, 0.5f, r * 0.6f, 170f, 6f, ShowRose); BsShock(c, s, 2.5f, 0.5f, r, 240f, 4f, new Rgba(1f, 0.85f, 0.5f));
                    break;
                }
                case EnemyType.Lich:
                {
                    float open = Smooth(s, 0.45f, 0.95f) * (1f - Smooth(s, 2f, 2.6f)), a = 1f - Smooth(s, 2.7f, 3.8f);
                    BsShine(c, 240f, ShowGreen, 0.4f * Smooth(s, 0f, 0.8f) * a);
                    BsSigil(c, 118f, 7, 3, t * 0.35f, Mathf.Clamp01(s / 0.9f), ShowGreen, a);
                    BsPool(c, r * 1.5f * open, ShowVoid, ShowGreen, 1f);
                    BsShock(c, s, 2.3f, 0.7f, r, 340f, 12f, ShowGreen); BsShock(c, s, 2.45f, 0.7f, r, 250f, 5f, ShowBone);
                    BsCracks(c, TEase((s - 2.3f) / 0.15f), 170f, 9, ShowGreen, 1f - Smooth(s, 2.9f, 4.4f), b.Seed);
                    break;
                }
                case EnemyType.StormHerald:
                {
                    float mark = Smooth(s, 0f, 0.3f) * (1f - Smooth(s, 0.7f, 0.75f)), a = 1f - Smooth(s, 2.6f, 4.2f);
                    for (int i = 0; i < 3; i++)
                        Arc(c, 26f + 90f * MathX.Fmod(1f - s * 1.4f + i / 3f, 1f), 2.5f, ShowStorm.WithAlpha(0.8f * mark), 32);
                    BsShine(c, 330f, ShowStorm, Mathf.Max(0.9f * (1f - Smooth(s, 0.7f, 1.15f)) * (s >= 0.7f ? 1f : 0f), 0.6f * (1f - Smooth(s, 2.2f, 2.6f)) * (s >= 2.2f ? 1f : 0f)));
                    if (s >= 0.7f)
                        FanGradient(c, 96f, new Rgba(0f, 0f, 0.02f, 0.75f * a), new Rgba(0f, 0f, 0f, 0f), 30);  // the crater
                    BsCracks(c, TEase((s - 0.7f) / 0.12f), 190f, 12, ShowStorm.WithAlpha(0.35f + 0.65f * HHash((int)(s * 22f) + b.Seed)), a, b.Seed);
                    BsShock(c, s, 0.7f, 0.6f, 20f, 380f, 13f, ShowStorm); BsShock(c, s, 2.2f, 0.6f, r, 280f, 7f, ShowStorm);
                    break;
                }
                case EnemyType.Devourer:
                {
                    float a = 1f - Smooth(s, 2.7f, 4.4f), stir = Smooth(s, 0f, 0.9f), shut = 1f - Smooth(s, 1.5f, 2.1f);
                    for (int i = 0; i < 3; i++)  // the floor heaving over it
                        Arc(c, 30f + 100f * MathX.Fmod(s * 1.2f + i / 3f, 1f), 5f * (1f - MathX.Fmod(s * 1.2f + i / 3f, 1f)) + 1f, ShowStone.WithAlpha(0.7f * stir * (1f - Smooth(s, 0.95f, 1.05f))), 36);
                    BsCracks(c, 0.55f * stir + 0.45f * TEase((s - 1.05f) / 0.12f), 230f, 13, ShowGore.WithAlpha(0.85f * (1f - Smooth(s, 1.9f, 3f))), a, b.Seed);
                    BsPool(c, r * 1.7f * TEase((s - 0.95f) / 0.2f) * shut, new Rgba(0.12f, 0.01f, 0.03f), ShowGore, 1f);
                    BsShock(c, s, 1.05f, 0.65f, r, 330f, 12f, new Rgba(0.9f, 0.7f, 0.6f)); BsShock(c, s, 1.67f, 0.5f, r, 220f, 8f, ShowStone);
                    BsShock(c, s, 1.95f, 0.5f, r, 330f, 7f, ShowGore); BsShock(c, s, 2.1f, 0.5f, r, 330f, 5f, ShowGore); BsShock(c, s, 2.25f, 0.55f, r, 350f, 4f, ShowGore);
                    break;
                }
                case EnemyType.Eclipse:
                {
                    float day = Smooth(s, 0f, 1.4f), shut = Smooth(s, 1.5f, 2.2f), a = 1f - Smooth(s, 3f, 4.6f);
                    FanGradient(c, 760f, new Rgba(0f, 0f, 0.03f, 0f), new Rgba(0f, 0f, 0.05f, 0.72f * shut * a), 48);  // the light going out of the arena
                    BsShine(c, 300f, ShowSun, 0.55f * day * (1f - 0.75f * shut) * a);
                    BsRays(c, 16, 380f * day, t * 0.25f, 0.09f, ShowSun, 0.42f * day * (1f - shut) + 0.5f * Mathf.Clamp01((s - 2.2f) * 8f) * (1f - Smooth(s, 2.4f, 3.6f)));
                    BsShock(c, s, 2.2f, 0.8f, r, 460f, 12f, new Rgba(1f, 0.93f, 0.75f)); BsShock(c, s, 2.35f, 0.8f, r, 320f, 5f, ShowSun);
                    break;
                }
            }
        }

        void EntranceOver(BossShow b, float s, float t)
        {
            float r = b.R, u = r / 23f;
            int seed = b.Seed;
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                {
                    float drop = 1f - Fall2(Mathf.Clamp01((s - WiClose1 + 0.28f) / 0.28f)), blow = Mathf.Clamp01((s - WiBreak) / 0.6f);
                    if (s > WiClose1 - 0.28f && blow < 1f)
                        ShowCage(r * 1.55f, 62f * u, 300f * drop, blow, ShowSteel.Mix(WiInk, 0.35f * Mathf.Clamp01((s - WiLit) / 0.3f)), 1f - blow);
                    BsBurst(s, WiBreak, WiBreak + 1.6f, 18, 300f, 260f, V3(0f, 0f, 20f * u), 5f, ShowSteel.Mix(ShowBlack, 0.35f), true, seed);
                    BsBurst(s, WiBreak, WiBreak + 0.9f, 22, 380f, 220f, V3(0f, 0f, 24f * u), 3f, WiInk, false, seed + 3);
                    BsDust(s, WiClose1, 0.6f, 100f, 12, new Rgba(0.4f, 0.36f, 0.4f, 0.4f), seed);
                    break;
                }
                case EnemyType.HiveQueen:
                {
                    float z = 330f * (1f - Smooth(s, 0f, 1.62f)), a = Smooth(s, 0f, 0.3f);
                    BsSwarm(t, 26, 95f + z * 0.35f, 110f + z, 3.2f, 3.4f, ShowHoney, a * (1f - Smooth(s, 2.25f, 2.8f)), seed, false);
                    float out_ = TEase((s - 2.25f) / 0.8f);
                    if (s > 2.25f)
                        BsSwarm(t, 26, 90f + 330f * out_, 120f, 2.2f, 3.4f, ShowHoney, 1f - Smooth(s, 2.5f, 3.1f), seed + 5, false);
                    BsDust(s, 1.55f, 0.75f, 150f, 14, new Rgba(0.75f, 0.6f, 0.35f, 0.5f), seed);
                    BsBurst(s, 1.55f, 2.4f, 14, 230f, 190f, V3(0f, 0f, 6f), 3.2f, ShowHoney, false, seed);
                    break;
                }
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn:
                {
                    var soul = SoulOf(b);
                    BsPillar(0f, 0f, r * 1.2f, 260f, soul, 0.75f * Smooth(s, 0f, 0.4f) * (1f - Smooth(s, 1.1f, 1.9f)));
                    BsRise(s, 0.1f, 2.4f, 18, r * 1.7f, 150f, soul, 3.6f, 0.2f, seed);
                    BsBurst(s, 2.2f, 3f, 16, 260f, 170f, V3(0f, 0f, 4f), 3f, soul, false, seed);
                    BsDust(s, 2.2f, 0.6f, 100f, 9, soul.Mix(ShowBlack, 0.55f).WithAlpha(0.4f), seed);
                    break;
                }
                case EnemyType.Singularity:
                {
                    Vector3 mid = V3(0f, 0f, 24f * u);
                    BsGather(s, 0.05f, 1.65f, 46, 380f, 150f, mid, ShowViolet, 4f, seed); BsGather(s, 0.3f, 1.65f, 26, 300f, 190f, mid, new Rgba(1f, 0.7f, 0.45f), 3f, seed + 9);
                    float grow = Smooth(s, 0.1f, 1.55f) * (1f - Smooth(s, 1.62f, 1.7f));
                    BsLight(mid, (5f + 12f * grow) * (1f + 0.15f * Mathf.Sin(t * 30f)), Rgba.White, grow);
                    if (s < 1.68f)
                        BsBall(mid, 7f * grow, ShowVoid);
                    float pop = Mathf.Clamp01((s - 1.65f) / 0.45f);
                    if (pop > 0f && pop < 1f)
                        BsGlow(mid, 90f + 330f * TEase(pop), new Rgba(0.85f, 0.75f, 1f), 1f - pop);
                    BsBurst(s, 1.7f, 2.8f, 34, 460f, 240f, mid, 3.6f, ShowViolet.Mix(Rgba.White, 0.3f), false, seed + 2, 200f);
                    break;
                }
                case EnemyType.Colossus:
                    BsBurst(s, 0.55f, 3.4f, 26, 270f, 420f, V3(0f, 0f, 0f), 10f, ShowStone, true, seed); BsBurst(s, 0.6f, 1.8f, 22, 220f, 460f, V3(0f, 0f, 0f), 4f, ShowLava, false, seed + 4);
                    BsDust(s, 0.5f, 1.2f, 170f, 16, ShowStone.WithAlpha(0.6f), seed);
                    BsRise(s, 0.6f, 2.6f, 22, r * 1.6f, 170f, ShowLava, 2.6f, 0.06f, seed, 1f);
                    BsDust(s, 2.62f, 1f, 260f, 20, ShowStone.WithAlpha(0.65f), seed + 1); BsBurst(s, 2.62f, 4.6f, 20, 330f, 300f, V3(0f, 0f, 0f), 7f, ShowStone, true, seed + 2);
                    break;
                case EnemyType.Duelist:
                {
                    float light = Smooth(s, 0f, 0.35f) * (1f - Smooth(s, 2.9f, 3.6f));
                    BsPillar(0f, 0f, 74f, 430f, new Rgba(1f, 0.9f, 0.7f), 0.32f * light);
                    BsSwarm(t, 34, 74f + 46f * Smooth(s, 1.1f, 1.5f), 150f, 1.5f, 5f, ShowRose, Smooth(s, 0.15f, 0.7f) * (1f - Smooth(s, 2.6f, 3.6f)), seed, true);
                    if (s > 0.7f && s < 1.25f)  // his fall, a red line down the light
                        BsStreak(V3(0f, 0f, 420f), V3(0f, 0f, 420f * (1f - Fall2(Mathf.Clamp01((s - 0.72f) / 0.38f))) + 20f), 14f * (1f - Smooth(s, 1.05f, 1.25f)), ShowRose.WithAlpha(0.55f));
                    BsBurst(s, 1.1f, 2.2f, 22, 230f, 230f, V3(0f, 0f, 5f), 3.4f, ShowRose, false, seed, 330f);
                    BsDust(s, 1.1f, 0.5f, 80f, 9, new Rgba(0.7f, 0.55f, 0.5f, 0.35f), seed);
                    break;
                }
                case EnemyType.Lich:
                    for (int i = 0; i < 14; i++)  // green fire round the grave
                    {
                        float an = MathX.Tau * i / 14f, lit = Mathf.Clamp01(s * 14f / 0.9f - i) * (1f - Smooth(s, 2.6f, 3.3f)), f = 0.7f + 0.3f * Mathf.Sin(t * 17f + i * 2.3f);
                        Vector3 at = V3(Mathf.Cos(an) * 94f, Mathf.Sin(an) * 94f, 0f);
                        BsLight(at + V3(0f, 0f, 7f), 7f * f, ShowGreen, 0.85f * lit); BsLight(at + V3(0f, 0f, 17f * f), 4.5f * f, ShowGreen, 0.7f * lit); BsLight(at + V3(0f, 0f, 27f * f), 2.6f, ShowGreen.Mix(Rgba.White, 0.4f), 0.6f * lit);
                    }
                    BsPillar(0f, 0f, r * 1.1f, 240f, ShowGreen, 0.65f * Smooth(s, 0.8f, 1.1f) * (1f - Smooth(s, 1.7f, 2.2f)));
                    BsBurst(s, 0.8f, 2.6f, 14, 130f, 260f, V3(0f, 0f, 0f), 4.5f, ShowBone, true, seed);
                    BsRise(s, 0.7f, 2.9f, 20, r * 1.9f, 180f, ShowGreen, 4f, 0.22f, seed);
                    BsBurst(s, 2.3f, 3.4f, 26, 360f, 210f, V3(0f, 0f, 6f), 3.6f, ShowGreen, false, seed + 3);
                    break;
                case EnemyType.StormHerald:
                {
                    if (s < 0.7f)
                        for (int i = 0; i < 5; i++)  // static running in along the floor
                        {
                            float an = MathX.Tau * (i / 5f + TH(i + seed)) + (int)(t * 12f) * 0.7f;
                            BsBolt(V3(Mathf.Cos(an) * 120f, Mathf.Sin(an) * 120f, 3f), V3(0f, 0f, 3f), 1.2f, ShowStorm, (int)(t * 18f) + i * 13, 0.7f * Smooth(s, 0f, 0.5f));
                        }
                    ShowStrike(V3(0f, 0f, 2f), s - 0.7f, 0.5f, 7f, seed);
                    ShowStrike(V3(0f, 0f, 62f * u), s - 2.2f, 0.4f, 5f, seed + 40);
                    BsBurst(s, 0.7f, 2.2f, 30, 380f, 300f, V3(0f, 0f, 4f), 3.4f, ShowStorm, false, seed); BsBurst(s, 0.7f, 3f, 12, 240f, 260f, V3(0f, 0f, 0f), 6f, ShowStone.Mix(ShowBlack, 0.5f), true, seed + 1);
                    BsDust(s, 0.72f, 1.3f, 130f, 14, new Rgba(0.32f, 0.36f, 0.46f, 0.55f), seed);
                    for (int i = 0; i < 4; i++)  // it goes on crackling over him
                        if (HHash((int)(t * 15f) + i * 31) > 0.55f && s > 0.75f && s < 2.9f)
                        {
                            float an = MathX.Tau * HHash((int)(t * 15f) + i * 7), hi = 40f * u * HHash((int)(t * 15f) + i * 11);
                            BsBolt(V3(Mathf.Cos(an) * r * 0.5f, Mathf.Sin(an) * r * 0.5f, hi), V3(Mathf.Cos(an) * r * 1.7f, Mathf.Sin(an) * r * 1.7f, 2f), 1f, ShowStorm, (int)(t * 15f) * 3 + i, 0.9f);
                        }
                    break;
                }
                case EnemyType.Devourer:
                    BsBurst(s, 0.25f, 1.6f, 12, 110f, 170f, V3(0f, 0f, 0f), 4f, ShowStone, true, seed + 5);
                    BsBurst(s, 1f, 4f, 30, 330f, 470f, V3(0f, 0f, 0f), 10f, ShowStone.Mix(ShowGore, 0.2f), true, seed); BsBurst(s, 1f, 2f, 26, 300f, 420f, V3(0f, 0f, 0f), 4.4f, ShowGore, false, seed + 2);
                    BsDust(s, 0.2f, 0.9f, 110f, 10, ShowStone.WithAlpha(0.35f), seed); BsDust(s, 1.02f, 1.1f, 210f, 18, ShowStone.WithAlpha(0.6f), seed + 1);
                    BsBurst(s, 1.95f, 2.9f, 22, 380f, 150f, V3(0f, 0f, 30f * u), 3.4f, new Rgba(1f, 0.55f, 0.5f), false, seed + 3);
                    break;
                case EnemyType.Eclipse:
                {
                    Vector3 mid = V3(0f, 0f, 24f * u);
                    BsGather(s, 0f, 1.5f, 40, 340f, 130f, mid, ShowSun, 4f, seed);
                    BsRise(s, 0.2f, 2.3f, 20, r * 1.8f, 130f, ShowSun, 3f, 0.1f, seed, 2f);
                    float gem = Mathf.Clamp01((s - 2.12f) / 0.6f);
                    if (gem > 0f && gem < 1f)  // the last of the sun at the moon's edge
                    {
                        Vector3 at = mid + V3(-0.62f, 0.2f, 0.62f) * (r * 1.05f);
                        BsLight(at, 5f * (1f - gem), Rgba.White, 1f - gem); BsGlow(at, 40f + 170f * Hop(Mathf.Min(1f, gem * 1.3f)), Rgba.White, 1f - gem);
                        BsStreak(at + V3(-1f, 0f, -0.35f) * 130f * (1f - gem), at + V3(1f, 0f, 0.35f) * 130f * (1f - gem), 5f * (1f - gem), Rgba.White.WithAlpha(1f - gem));
                        BsStreak(at + V3(0.3f, 0f, -1f) * 90f * (1f - gem), at + V3(-0.3f, 0f, 1f) * 90f * (1f - gem), 4f * (1f - gem), Rgba.White.WithAlpha(1f - gem));
                    }
                    BsBurst(s, 2.2f, 3.3f, 34, 440f, 230f, mid, 3.8f, ShowSun, false, seed + 1, 260f);
                    break;
                }
            }
        }

        // --- Pieces of their own ------------------------------------------------------------------------------------------------------

        /// A round cell of steel bars, `high` tall, `up` off the floor (coming down), `blow` of the way thrown apart.
        void ShowCage(float r, float high, float up, float blow, Rgba col, float a)
        {
            const int N = 14;
            float o = TEase(blow);
            for (int i = 0; i < N; i++)
            {
                float an = MathX.Tau * (i + 0.5f) / N, d = r + 300f * o * (0.6f + 0.4f * TH(i * 2.3f)), z = up + 90f * Hop(Mathf.Min(1f, blow * 1.1f)) * TH(i * 5.7f), tip = 1.5f * o * (TH(i * 3.1f) - 0.2f);
                Vector3 at = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, z), way = V3(Mathf.Cos(an) * Mathf.Sin(tip), Mathf.Sin(an) * Mathf.Sin(tip), Mathf.Cos(tip)) * high;
                BsBar(at, at + way, 3.2f, col.WithAlpha(a));
            }
            if (blow > 0f)
                return;
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < N; i++)
                {
                    float a0 = MathX.Tau * (i + 0.5f) / N, a1 = MathX.Tau * (i + 1.5f) / N, z = up + high * (k == 0 ? 0.04f : k == 1 ? 0.52f : 1f);
                    BsBar(V3(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, z), V3(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, z), k == 2 ? 3.6f : 2.6f, col.WithAlpha(a));
                }
        }

        void BsBar(Vector3 a, Vector3 b, float w, Rgba col)
        {
            if (col.A <= 0.02f)
                return;
            if (bsSolid)
            {
                MsLimb(a, b, w * 0.7f, w * 0.7f, col, 6);
                return;
            }
            Line(BsAbove(a), BsAbove(b), w * 1.6f, new Rgba(0.08f, 0.08f, 0.12f, 0.8f * col.A));
            Line(BsAbove(a), BsAbove(b), w * 0.9f, col);
        }

        /// A bolt out of the sky into `to`, `age` seconds ago: it flickers `len` long and lights what it hit.
        void ShowStrike(Vector3 to, float age, float len, float w, int seed)
        {
            if (age < 0f || age >= len)
                return;
            float k = age / len;
            int now = seed + (int)(age * 26f) * 17;
            BsPillar(to.x, to.y, 46f * (1f - k), 430f, ShowStorm, 0.55f * (1f - k) * (1f - k));
            for (int i = 0; i < (k < 0.5f ? 3 : 1); i++)
                BsBolt(to + V3((HHash(now + i) - 0.5f) * 150f, (HHash(now + i * 3) - 0.5f) * 60f, 430f), to, w * (i == 0 ? 1f : 0.45f) * (1f - 0.6f * k), ShowStorm, now + i * 71, 1f - k * k);
            BsGlow(to, 260f * (1f - 0.5f * k), ShowStorm, (1f - k) * (1f - k));
        }

        /// Comb spreading over the floor from c, cell by cell, each lit as it's laid.
        void ShowComb(V2 c, float s, float at, float gone, int seed)
        {
            if (s < at || s > gone)
                return;
            const float Side = 25f;
            float run = 250f * TEase((s - at) / 0.8f), a = 1f - Smooth(s, gone - 0.9f, gone);
            for (int q = -6; q <= 6; q++)
                for (int k = -6; k <= 6; k++)
                {
                    V2 p = new V2(Side * 1.5f * q, Side * 1.732f * (k + (q & 1) * 0.5f));
                    float d = p.Length + 40f * TH(q * 7.3f + k * 3.1f + seed);
                    if (d > run)
                        continue;
                    float fresh = Mathf.Clamp01(1f - (run - d) / 70f), far = Mathf.Clamp01(1.15f - d / 270f);
                    Polygon(c + p, Side * 0.9f, 6, 0f, ShowHoney.WithAlpha((0.07f + 0.5f * fresh) * a * far));
                    Arc(c + p, Side * 0.9f, 2f, ShowHoney.WithAlpha((0.4f + 0.6f * fresh) * a * far), 6);
                }
        }
    }
}
