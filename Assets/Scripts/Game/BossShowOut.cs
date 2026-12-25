using UnityEngine;

namespace Arena
{
    /// The ten falls (BossShow.cs): how each boss's body goes, and what happens round it, by the second after the killing blow. All end in FallClimax's burst.
    ///   Warden       kneels, 1.45 his own cell comes down on him, 2.3 it crushes shut             Hive Queen  0.75 crashes, 1.3 her sac bursts, 2.1 nothing but bees
    ///   Reapers      0.9 on their knees, 1.3 the souls leave, 2.15 the robe is dust              Singularity drawn into itself, 2.0 a new star
    ///   Colossus     0.8 a knee, its cracks alight, 2.2 rubble                                   Duelist     0.9 a knee, 1.5 a last salute, 2.35 rose petals
    ///   Lich         0.9 his staff goes, his bones after it, 2.2 the green fire takes him          Herald      his own lightning, 1.2 lifts him, 2.15 the last bolt
    ///   Devourer     1.0 swells, 1.7 the hole opens under it, 2.3 it has eaten itself             Eclipse     the moon cracks, 2.4 it burns out, an ember falls
    public partial class ArenaApp
    {
        void PoseOut(BossShow b, float s, ref ShowPose p)
        {
            float go = b.D.Climax;
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                    p.K = 1f - 0.9f * Fall2(Mathf.Clamp01((s - go + 0.2f) / 0.2f)); p.A = s < go ? 1f : 0f;
                    p.Ink = WiInk; p.Tint = 0.7f * Smooth(s, go - 0.25f, go);
                    break;
                case EnemyType.HiveQueen:
                    p.A = 1f - Smooth(s, go - 0.05f, go + 0.3f); p.Ink = ShowHoney; p.Tint = 0.75f * Smooth(s, 1.5f, go);
                    p.Z = 30f * Hop(Mathf.Clamp01(s / 0.75f));
                    p.K = 1f - 0.25f * Smooth(s, go - 0.1f, go + 0.3f);
                    break;
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn: case EnemyType.DualReaper:
                    p.A = 1f - Smooth(s, go - 0.1f, go + 0.25f); p.Ink = SoulOf(b); p.Tint = 0.85f * Smooth(s, 1.4f, go);
                    p.K = 1f - 0.2f * Smooth(s, 1.4f, go);
                    break;
                case EnemyType.Singularity:
                    p.K = (1f + 0.18f * Hop(Mathf.Clamp01(s / 0.8f))) * (1f - 0.96f * Fall2(Mathf.Clamp01((s - 0.9f) / (go - 0.95f)))); p.A = s < go ? 1f : 0f;
                    p.Tint = 0.9f * Smooth(s, go - 0.5f, go);
                    break;
                case EnemyType.Colossus:
                    p.A = 1f - Smooth(s, go, go + 0.18f); p.Z = -34f * Smooth(s, go - 0.1f, go + 0.18f);
                    p.Ink = ShowLava; p.Tint = 0.6f * Smooth(s, 0.6f, go) * (0.75f + 0.25f * Mathf.Sin(s * 26f));
                    break;
                case EnemyType.Duelist:
                    p.A = 1f - Smooth(s, go - 0.05f, go + 0.35f); p.Ink = ShowRose; p.Tint = 0.85f * Smooth(s, go - 0.35f, go);
                    break;
                case EnemyType.Lich:
                    p.A = 1f - Smooth(s, go - 0.1f, go + 0.25f); p.Ink = ShowGreen; p.Tint = 0.85f * Smooth(s, 1.3f, go);
                    p.Z = 26f * Smooth(s, 1.4f, go);
                    break;
                case EnemyType.StormHerald:
                    p.A = 1f - Smooth(s, go + 0.02f, go + 0.16f); p.Z = 74f * Smooth(s, 1.1f, 2.05f) + 3f * Mathf.Sin(s * 40f) * Smooth(s, 1.2f, 1.6f);
                    p.Tint = Mathf.Max(0.8f * Mathf.Clamp01(1f - Mathf.Abs(s - 0.34f) / 0.12f), Mathf.Max(0.8f * Mathf.Clamp01(1f - Mathf.Abs(s - 0.99f) / 0.14f), Smooth(s, go - 0.35f, go)));
                    p.Ink = new Rgba(0.85f, 0.95f, 1f);
                    break;
                case EnemyType.Devourer:
                {
                    float down = Fall2(Mathf.Clamp01((s - 1.85f) / (go - 1.85f)));
                    p.K = (1f + 0.22f * Smooth(s, 0.9f, 1.6f) + 0.04f * Mathf.Sin(s * 30f) * Smooth(s, 0.9f, 1.6f)) * (1f - 0.65f * down); p.Z = -120f * down; p.A = s < go ? 1f : 0f;
                    p.Ink = ShowGore; p.Tint = 0.4f * Smooth(s, 0.9f, 1.7f);
                    break;
                }
                case EnemyType.Eclipse:
                    p.K = 1f + 0.06f * Mathf.Sin(s * 34f) * Smooth(s, 0.5f, 1.8f) - 0.35f * Smooth(s, 1.5f, go - 0.1f) + 0.7f * Smooth(s, go - 0.06f, go + 0.2f); p.A = 1f - Smooth(s, go + 0.02f, go + 0.25f);
                    p.Ink = new Rgba(1f, 0.95f, 0.82f); p.Tint = 0.35f * Smooth(s, 0.2f, 1.5f) + 0.65f * Smooth(s, go - 0.4f, go);
                    break;
            }
        }

        void FallUnder(BossShow b, float s, float t)
        {
            V2 c = b.At;
            float r = b.R, go = b.D.Climax, after = 1f - Smooth(s, go + 0.2f, b.D.Fall);
            BsShock(c, s, 0f, 0.5f, r, 210f, 6f, b.D.Ink);
            BsShock(c, s, go, 0.75f, 20f, b.Big ? 480f : 260f, 13f, b.D.Ink); BsShock(c, s, go + 0.12f, 0.75f, 20f, b.Big ? 340f : 180f, 5f, Rgba.White);
            BsShine(c, b.Big ? 420f : 240f, b.D.Ink, s < go ? 0f : 0.85f * (1f - Smooth(s, go, go + 0.7f)));
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                {
                    float close = Fall2(Mathf.Clamp01((s - 1.85f) / (go - 1.85f)));
                    BsShine(c, 170f, WiInk, 0.4f * Smooth(s, 1f, 1.45f) * (1f - Smooth(s, go, go + 0.2f)));
                    BsShock(c, s, 1.45f, 0.45f, r * 1.4f, 190f, 7f, ShowSteel);
                    if (s > 1.45f && s < go)
                        Arc(c, r * Mathf.Lerp(1.5f, 0.15f, close), 5f, WiInk, 40);
                    BsCracks(c, TEase((s - go) / 0.12f), 150f, 9, WiInk, after, b.Seed);
                    break;
                }
                case EnemyType.HiveQueen:
                    BsShock(c, s, 0.75f, 0.5f, r, 230f, 9f, ShowHoney);
                    ShowHoneyPool(c, s, 1.3f, after, b.Seed);
                    BsCracks(c, TEase((s - 0.75f) / 0.12f), 130f, 8, default(Rgba), after, b.Seed);
                    break;
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn: case EnemyType.DualReaper:
                {
                    var soul = SoulOf(b);
                    BsSigil(c, r * 2.2f, 6, 2, -t * 0.9f, Mathf.Clamp01((s - 0.7f) / 0.7f), soul, 0.8f * after);
                    BsPool(c, r * 1.4f * Smooth(s, 1.1f, 1.8f) * after, ShowVoid, soul, 1f);
                    break;
                }
                case EnemyType.Singularity:
                {
                    float pull = Smooth(s, 0f, 1f) * (1f - Smooth(s, go - 0.05f, go));
                    FanGradient(c, 460f, ShowVoid.WithAlpha(0.85f * pull), ShowVoid.WithAlpha(0f), 40);
                    for (int i = 0; i < 5; i++)
                    {
                        float k = 1f - MathX.Fmod(s * (0.9f + s) + i * 0.2f, 1f);
                        Arc(c, 20f + 360f * k * k, 3f, ShowViolet.WithAlpha(0.8f * pull * (1f - k)), 48);
                    }
                    BsRays(c, 18, 520f * TEase((s - go) / 0.4f), t * 0.3f, 0.08f, new Rgba(0.9f, 0.85f, 1f), s < go ? 0f : 0.7f * after);
                    BsShock(c, s, go + 0.3f, 0.8f, 20f, 420f, 6f, new Rgba(1f, 0.75f, 0.45f));
                    break;
                }
                case EnemyType.Colossus:
                    BsShock(c, s, 0.8f, 0.5f, r, 240f, 9f, ShowStone);
                    BsShine(c, 220f, ShowLava, 0.5f * Smooth(s, 0.8f, go) * after);
                    BsCracks(c, 0.45f * TEase((s - 0.8f) / 0.12f) + 0.55f * TEase((s - go) / 0.15f), 270f, 13, ShowLava.WithAlpha(0.9f), after, b.Seed);
                    break;
                case EnemyType.Duelist:
                {
                    float light = Smooth(s, 0.5f, 1f) * (1f - Smooth(s, go + 0.1f, b.D.Fall));
                    var warm = new Rgba(1f, 0.9f, 0.72f);
                    FanGradient(c, 420f, new Rgba(0f, 0f, 0f, 0f), new Rgba(0.05f, 0f, 0.03f, 0.5f * light), 40);
                    Circle(c, 84f, warm.WithAlpha(0.24f * light), 44); Arc(c, 84f, 2f, warm.WithAlpha(0.6f * light), 48);
                    break;
                }
                case EnemyType.Lich:
                    BsShine(c, 240f, ShowGreen, 0.45f * Smooth(s, 0.8f, go) * after);
                    BsSigil(c, 112f, 7, 3, -t * 0.8f, Mathf.Clamp01((s - 0.6f) / 0.9f), ShowGreen, after);
                    BsPool(c, r * 1.2f * Smooth(s, 1.5f, 2f) * after, ShowVoid, ShowGreen, 1f);
                    break;
                case EnemyType.StormHerald:
                    BsShine(c, 320f, ShowStorm, 0.8f * (Mathf.Clamp01(1f - Mathf.Abs(s - 0.36f) / 0.14f) + Mathf.Clamp01(1f - Mathf.Abs(s - 1f) / 0.14f)));
                    BsShock(c, s, 0.3f, 0.4f, r, 190f, 6f, ShowStorm); BsShock(c, s, 0.95f, 0.45f, r, 230f, 7f, ShowStorm);
                    if (s >= go)
                        FanGradient(c, 110f, new Rgba(0f, 0f, 0.02f, 0.8f * after), new Rgba(0f, 0f, 0f, 0f), 30);
                    BsCracks(c, 0.4f * TEase((s - 0.95f) / 0.12f) + 0.6f * TEase((s - go) / 0.12f), 230f, 13, ShowStorm.WithAlpha(0.35f + 0.65f * HHash((int)(s * 22f) + b.Seed)), after, b.Seed);
                    break;
                case EnemyType.Devourer:
                {
                    float open = Smooth(s, 1.55f, 1.95f) * (1f - Smooth(s, go, go + 0.18f));
                    BsCracks(c, Smooth(s, 1.3f, 1.9f), 220f, 12, ShowGore.WithAlpha(0.8f), after, b.Seed);
                    BsPool(c, r * 2.1f * open, new Rgba(0.09f, 0f, 0.02f), ShowGore, 1f);
                    for (int i = 0; i < 4; i++)
                        Arc(c, r * 2.1f * open * (1f - MathX.Fmod(s * 2f + i * 0.25f, 1f)), 3f, ShowGore.WithAlpha(0.8f * open), 36);
                    break;
                }
                case EnemyType.Eclipse:
                    FanGradient(c, 760f, new Rgba(0f, 0f, 0.03f, 0f), new Rgba(0f, 0f, 0.05f, 0.7f * Smooth(s, 0f, 0.9f) * (1f - Smooth(s, go, go + 0.4f))), 48);
                    BsRays(c, 14, 340f + 200f * TEase((s - go) / 0.3f), t * (0.4f + s * 0.5f), 0.07f, ShowSun, 0.5f * Smooth(s, 0.4f, 2f) * after);
                    BsShock(c, s, go + 0.25f, 0.8f, 20f, 560f, 6f, new Rgba(1f, 0.93f, 0.75f));
                    break;
            }
        }

        void FallOver(BossShow b, float s, float t)
        {
            float r = b.R, u = r / 23f, go = b.D.Climax, end = b.D.Fall;
            int seed = b.Seed;
            Vector3 mid = V3(0f, 0f, 22f * u);
            float pop = Mathf.Clamp01((s - go) / 0.4f);  // the flash it goes up in
            if (pop > 0f && pop < 1f)
                BsGlow(mid, (90f + 330f * TEase(pop)) * (b.Big ? 1f : 0.6f), b.D.Ink.Mix(Rgba.White, 0.5f), 1f - pop * pop);
            switch (b.E.Type)
            {
                case EnemyType.Warden:
                {
                    float close = Fall2(Mathf.Clamp01((s - 1.85f) / (go - 1.85f)));
                    if (s > 1.2f && s < go)
                        ShowCage(r * Mathf.Lerp(1.5f, 0.15f, close) + 1.5f * Mathf.Sin(t * 60f) * Smooth(s, 1.6f, 1.8f), 62f * u * (1f - 0.6f * close), 320f * (1f - Fall2(Mathf.Clamp01((s - 1.2f) / 0.25f))), 0f, ShowSteel.Mix(WiInk, 0.3f + 0.6f * close), 1f);
                    BsDust(s, 1.45f, 0.6f, 100f, 12, new Rgba(0.4f, 0.36f, 0.4f, 0.4f), seed);
                    BsGather(s, 1.7f, go, 24, 190f, 120f, mid, WiInk, 3.2f, seed);
                    BsBurst(s, go, end, 20, 330f, 300f, mid, 5.5f, ShowSteel.Mix(ShowBlack, 0.3f), true, seed); BsBurst(s, go, end, 30, 420f, 260f, mid, 3.4f, WiInk, false, seed + 1);
                    break;
                }
                case EnemyType.HiveQueen:
                {
                    BsDust(s, 0.75f, 0.8f, 150f, 14, new Rgba(0.75f, 0.6f, 0.35f, 0.5f), seed);
                    BsBurst(s, 1.3f, 2.4f, 26, 210f, 260f, V3(0f, 0f, 12f * u), 4.6f, ShowHoney, false, seed);
                    BsBurst(s, go, end, 16, 230f, 260f, mid, 4.5f, new Rgba(0.35f, 0.2f, 0.08f), true, seed + 2);
                    float out_ = Mathf.Clamp01((s - go + 0.2f) / (end - go + 0.2f));
                    BsSwarm(t, 18, 70f, 90f, 3.6f, 3.2f, ShowHoney, Smooth(s, 0.4f, 1f) * (1f - Smooth(s, go - 0.2f, go)), seed + 3, false);
                    if (out_ > 0f)  // all that's left of her flies off
                        BsSwarm(t, 48, 24f + 360f * out_, 40f + 260f * out_, 2.6f, 3.6f, ShowHoney, 1f - Smooth(s, end - 0.5f, end), seed, false);
                    break;
                }
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn: case EnemyType.DualReaper:
                {
                    var soul = SoulOf(b);
                    bool dual = b.E.Type == EnemyType.DualReaper;
                    BsRise(s, 1f, end, 22, r * 1.3f, 230f, dual ? DuskCol : soul, 4.2f, 0.24f, seed, 5f);
                    if (dual)
                        BsRise(s, 1f, end, 22, r * 1.3f, 230f, DawnCol, 4.2f, 0.24f, seed + 9, -5f);
                    BsPillar(0f, 0f, r * 1.1f, 300f, soul, 0.8f * Smooth(s, 1.3f, go) * (1f - Smooth(s, go, go + 0.5f)));
                    BsBurst(s, go, end, 34, 300f, 240f, mid, 3.4f, soul, false, seed + 1, 260f);
                    BsDust(s, go - 0.05f, 0.8f, 130f, 14, soul.Mix(ShowBlack, 0.6f).WithAlpha(0.55f), seed);
                    break;
                }
                case EnemyType.Singularity:
                {
                    BsGather(s, 0.1f, go, 56, 420f, 170f, mid, ShowViolet, 4.2f, seed); BsGather(s, 0.5f, go, 34, 340f, 200f, mid, new Rgba(1f, 0.7f, 0.45f), 3.4f, seed + 7);
                    float star = s < go ? 0f : 1f - Smooth(s, go + 0.35f, end);
                    if (s >= go)
                    {
                        float k = Mathf.Clamp01((s - go) / 0.55f);
                        BsGlow(mid, 120f + 420f * TEase(k), Rgba.White, 1f - k); BsLight(mid, 13f * star + 2f, new Rgba(0.9f, 0.85f, 1f), star);  // the star it leaves
                        BsStreak(mid - V3(210f, 0f, 0f) * star, mid + V3(210f, 0f, 0f) * star, 6f * star, Rgba.White.WithAlpha(0.8f * star)); BsStreak(mid - V3(0f, 0f, 60f) * star, mid + V3(0f, 0f, 150f) * star, 5f * star, Rgba.White.WithAlpha(0.7f * star));
                    }
                    BsBurst(s, go, end, 54, 520f, 330f, mid, 4f, ShowViolet.Mix(Rgba.White, 0.35f), false, seed + 1, 150f);
                    break;
                }
                case EnemyType.Colossus:
                    BsBurst(s, 0.1f, 1.8f, 12, 160f, 220f, V3(0f, 0f, 34f * u), 5.5f, ShowStone, true, seed + 1); BsBurst(s, 0.8f, 2.4f, 12, 200f, 200f, V3(0f, 0f, 10f * u), 6f, ShowStone, true, seed + 2);
                    BsDust(s, 0.8f, 0.7f, 150f, 12, ShowStone.WithAlpha(0.5f), seed);
                    BsRise(s, 0.9f, end, 26, r * 1.4f, 190f, ShowLava, 3f, 0.07f, seed, 1f);
                    BsBurst(s, go, end, 40, 210f, 240f, V3(0f, 0f, 26f * u), 13f, ShowStone, true, seed + 3); BsBurst(s, go, end, 30, 330f, 380f, mid, 4.6f, ShowLava, false, seed + 4);
                    BsDust(s, go, 0.95f, 260f, 22, ShowStone.WithAlpha(0.7f), seed + 1);
                    break;
                case EnemyType.Duelist:
                {
                    float light = Smooth(s, 0.5f, 1f) * (1f - Smooth(s, go + 0.1f, end)), out_ = Mathf.Clamp01((s - go) / (end - go));
                    BsPillar(0f, 0f, 68f, 430f, new Rgba(1f, 0.9f, 0.7f), 0.32f * light);
                    BsSwarm(t, 22, 80f, 130f, 1.1f, 5f, ShowRose, Smooth(s, 0.5f, 1.2f) * (1f - Smooth(s, go, go + 0.3f)), seed + 2, true);
                    if (s > go - 0.1f)  // he goes as rose petals
                        BsSwarm(t, 64, 16f + 260f * TEase(out_), 60f + 190f * out_, 1.7f, 6f, ShowRose, Mathf.Clamp01((s - go + 0.1f) / 0.15f) * (1f - Smooth(s, end - 0.45f, end)), seed, true);
                    break;
                }
                case EnemyType.Lich:
                    BsRise(s, 0.7f, end, 30, r * 1.5f, 260f, ShowGreen, 4.6f, 0.26f, seed, 4f);
                    BsPillar(0f, 0f, r * 1.2f, 320f, ShowGreen, 0.85f * Smooth(s, 1.4f, go) * (1f - Smooth(s, go, go + 0.6f)));
                    BsBurst(s, 0.05f, 1.9f, 10, 150f, 220f, V3(0f, 0f, 26f * u), 4.5f, ShowBone, true, seed + 1);
                    BsBurst(s, go, end, 26, 230f, 280f, mid, 6f, ShowBone, true, seed + 2); BsBurst(s, go, end, 34, 360f, 300f, mid, 4f, ShowGreen, false, seed + 3);
                    break;
                case EnemyType.StormHerald:
                {
                    float up = 74f * Smooth(s, 1.1f, 2.05f);
                    ShowStrike(V3(0f, 0f, 40f * u), s - 0.3f, 0.3f, 4f, seed); ShowStrike(V3(0f, 0f, 40f * u), s - 0.95f, 0.35f, 5f, seed + 20); ShowStrike(V3(0f, 0f, 2f), s - go, 0.6f, 10f, seed + 40); ShowStrike(V3(8f, 6f, 2f), s - go - 0.12f, 0.45f, 6f, seed + 60);
                    if (s > 1.1f && s < go)  // held up on his own storm
                        for (int i = 0; i < 7; i++)
                        {
                            float an = MathX.Tau * (i / 7f) + t * 2.5f;
                            BsBolt(V3(Mathf.Cos(an) * 10f, Mathf.Sin(an) * 10f, up + 14f * u), V3(Mathf.Cos(an) * r * 2.6f, Mathf.Sin(an) * r * 2.6f, 2f), 1.4f, ShowStorm, (int)(t * 20f) * 7 + i * 13, HHash((int)(t * 20f) + i * 5) > 0.35f ? Smooth(s, 1.1f, 1.4f) : 0f);
                        }
                    BsGather(s, 1.2f, go, 26, 260f, 200f, V3(0f, 0f, up + 22f * u), ShowStorm, 3.4f, seed);
                    BsBurst(s, go, end, 44, 460f, 340f, V3(0f, 0f, 30f), 3.8f, ShowStorm, false, seed + 1); BsBurst(s, go, end, 12, 240f, 260f, V3(0f, 0f, 0f), 6f, ShowStone.Mix(ShowBlack, 0.5f), true, seed + 2);
                    BsDust(s, go, 0.7f, 130f, 14, new Rgba(0.32f, 0.36f, 0.46f, 0.55f), seed);
                    break;
                }
                case EnemyType.Devourer:
                    BsBurst(s, 1f, 2f, 16, 190f, 220f, V3(0f, 0f, 30f * u), 4.4f, ShowGore, false, seed);
                    BsGather(s, 1.6f, go + 0.05f, 40, 300f, 30f, V3(0f, 0f, -10f), ShowGore, 4f, seed + 1);
                    ShowSwallow(s, 1.6f, go, 16, seed);
                    BsBurst(s, go, end, 40, 260f, 460f, V3(0f, 0f, 0f), 5.4f, ShowGore, false, seed + 2); BsBurst(s, go, end, 18, 220f, 420f, V3(0f, 0f, 0f), 7f, ShowBone, true, seed + 3);
                    BsDust(s, go, 0.7f, 150f, 14, ShowStone.Mix(ShowGore, 0.3f).WithAlpha(0.6f), seed);
                    break;
                case EnemyType.Eclipse:
                {
                    for (int i = 0; i < 3; i++)  // light through the cracks in it
                    {
                        float at = 0.1f + 0.62f * i, k = Mathf.Clamp01((s - at) / 0.5f), an = 0.8f + i * 2.2f;
                        if (k > 0f && s < go)
                            for (int q = 0; q < 4; q++)
                            {
                                float a = an + q * 1.57f + 0.3f * t;
                                Vector3 d = V3(Mathf.Cos(a) * 0.8f, Mathf.Sin(a) * 0.5f, Mathf.Sin(a));
                                BsStreak(mid + d * r * 0.7f, mid + d * (r * 0.7f + (60f + 120f * TH(q + i * 4.1f)) * TEase(k)), 7f, new Rgba(1f, 0.94f, 0.75f, 0.4f * (0.6f + 0.4f * Mathf.Sin(t * 21f + q))));
                            }
                    }
                    BsGather(s, 1f, go - 0.05f, 40, 330f, 160f, mid, ShowSun, 4f, seed);
                    BsBurst(s, go, end, 56, 540f, 330f, mid, 4.4f, ShowSun, false, seed + 1, 200f); BsBurst(s, go, end, 16, 260f, 300f, mid, 9f, new Rgba(0.22f, 0.2f, 0.27f), true, seed + 2);
                    if (s > go + 0.15f)  // the ember
                    {
                        float k = Mathf.Clamp01((s - go - 0.15f) / (end - go - 0.25f)), z = Mathf.Lerp(22f * u + 30f, 4f, Fall2(k));
                        BsLight(V3(9f * Mathf.Sin(k * 7f), 0f, z), 9f * (1f - 0.7f * k), ShowSun.Mix(new Rgba(1f, 0.3f, 0.1f), k), 1f - Fall2(k));
                    }
                    break;
                }
            }
        }

        /// Chunks of the floor dragged over it into the hole at its middle.
        void ShowSwallow(float s, float a, float b, int n, int seed)
        {
            if (s < a || s > b)
                return;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Clamp01((s - a) / (b - a) * 1.5f - 0.5f * TH(i * 2.7f + seed)), an = MathX.Tau * TH(i * 1.1f + seed) + 2f * k, d = (120f + 130f * TH(i * 4.9f + seed)) * (1f - k * k);
                if (k > 0f && k < 1f)
                    BsRock(V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, 5f + 26f * Hop(k)), 7f * (1f - 0.6f * k) * (0.6f + 0.6f * TH(i * 3.3f)), i + 9f * k, ShowStone);
            }
        }

        /// Honey spilt over the floor.
        void ShowHoneyPool(V2 c, float s, float at, float a, int seed)
        {
            float k = TEase((s - at) / 0.7f);
            if (s < at || a <= 0.02f)
                return;
            for (int i = 0; i < 9; i++)
            {
                float an = MathX.Tau * TH(i * 2.3f + seed), d = 95f * TH(i * 4.7f + seed) * k, w = (18f + 26f * TH(i * 6.1f + seed)) * k;
                Circle(c + V2.FromAngle(an) * d, w, new Rgba(0.86f, 0.52f, 0.08f, 0.62f * a), 20); Circle(c + V2.FromAngle(an) * d - new V2(w * 0.2f, w * 0.25f), w * 0.5f, new Rgba(1f, 0.82f, 0.4f, 0.4f * a), 14);
            }
        }
    }
}
