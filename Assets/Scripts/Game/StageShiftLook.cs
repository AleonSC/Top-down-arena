using UnityEngine;

namespace Arena
{
    /// The phase changes of the Warden (5 s, Game.WardenTransTime) and the Hive Queen (2 s): on the floor, sirens (Warden) or wax cells
    /// spiralling in (Queen) and a pulsing tint; on the boss, energy streaming in, rings closing round it and
    /// shockwaves going out, then a flash as the new phase starts; on the HUD, a banner naming the new phase.
    public partial class ArenaApp
    {
        struct StageShift
        {
            public Enemy Boss;
            public float Progress;     // 0 -> 1 over the change
            public int Number;         // the phase it's changing to (2, 3)
            public int Of;             // how many phases it has (3, or 5 for the Eclipse)
            public string Name, Line;
            public Rgba Color, Second;
            public bool Warden, Reapers, Duelist;
            public bool Armor;         // the Warden armoring up for its last stand: calm (no pulse, no siren), plates lock on (WardenLook.cs)
        }

        static bool CurrentShift(Game g, out StageShift s)
        {
            s = default(StageShift);
            var R = g.Reapers;
            if (R != null && R.Trans != 0)
            {
                Enemy boss = null;
                foreach (var e in g.Enemies.Values)
                    if (e.Type == EnemyType.DualReaper || (boss == null && e.Type == EnemyType.ReaperOfDusk))
                        boss = e;
                if (boss != null)
                {
                    bool fuse = R.Trans == 1;
                    s = new StageShift
                    {
                        Boss = boss, Progress = Mathf.Clamp01(R.TransT / (fuse ? Game.FuseTime : Game.SplitTime)), Number = fuse ? 2 : 3, Reapers = true,
                        Name = fuse ? "THE DUAL REAPER" : "SUNDERED",
                        Line = fuse ? "Dusk and Dawn become one" : "The tether snaps",
                        Color = fuse ? Rgba.Gold : new Rgba(1f, 0.35f, 0.35f),
                        Second = fuse ? new Rgba(1f, 0.95f, 0.75f) : new Rgba(1f, 0.6f, 0.75f),
                    };
                    return true;
                }
            }
            foreach (var e in g.Enemies.Values)
            {
                if (e.Type == EnemyType.Warden && e.Warden != null && e.Warden.TransT > 0f)
                {
                    var to = e.Warden.TransTo;
                    if (to == WardenStage.LastStand)
                    {
                        s = new StageShift
                        {
                            Boss = e, Progress = Mathf.Clamp01(1f - e.Warden.TransT / Game.WardenTransTime), Number = 0, Armor = true,
                            Name = "ARMOR UP", Line = "Break his armor to reach what's left of him",
                            Color = new Rgba(0.55f, 0.72f, 0.95f), Second = new Rgba(0.85f, 0.9f, 1f),
                        };
                        return true;
                    }
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Warden.TransT / Game.WardenTransTime), Number = (int)to + 1, Warden = true,
                        Name = to == WardenStage.Lockdown ? "LOCKDOWN" : "RIOT",
                        Line = to == WardenStage.Lockdown ? "The bars come down" : "The prisoners are loose",
                        Color = to == WardenStage.Lockdown ? new Rgba(0.35f, 0.65f, 1f) : new Rgba(1f, 0.5f, 0.2f),
                        Second = to == WardenStage.Lockdown ? new Rgba(1f, 0.25f, 0.3f) : new Rgba(1f, 0.85f, 0.3f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.Singularity && e.Sing != null && e.Sing.TransT > 0f)
                {
                    bool acc = e.Sing.TransTo == SingStage.Accretion;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Sing.TransT / 2f), Number = (int)e.Sing.TransTo + 1,
                        Name = acc ? "ACCRETION" : "SPAGHETTIFY",
                        Line = acc ? "The wells fall in" : "Nothing escapes",
                        Color = acc ? new Rgba(0.75f, 0.45f, 1f) : new Rgba(1f, 0.45f, 0.85f),
                        Second = acc ? new Rgba(0.9f, 0.75f, 1f) : new Rgba(0.5f, 0.84f, 1f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.StormHerald && e.Herald != null && e.Herald.TransT > 0f)
                {
                    bool gale = e.Herald.TransTo == HeraldStage.Gale;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Herald.TransT / 2f), Number = (int)e.Herald.TransTo + 1,
                        Name = gale ? "GALE" : "SUPERCELL",
                        Line = gale ? "The wind gets up" : "The sky goes dark",
                        Color = gale ? new Rgba(0.5f, 0.7f, 1f) : new Rgba(0.66f, 0.55f, 1f),
                        Second = gale ? new Rgba(0.85f, 0.93f, 1f) : new Rgba(0.83f, 0.6f, 1f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.Eclipse && e.Eclipse != null && e.Eclipse.TransT > 0f)
                {
                    var to = e.Eclipse.TransTo;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Eclipse.TransT / Game.EclipseTransTime), Number = (int)to + 1, Of = 5,
                        Name = EclipseStageName(to),
                        Line = to == EclipseStage.Penumbra ? "The moon rises" : to == EclipseStage.Umbra ? "The light goes out"
                            : to == EclipseStage.Echoes ? "The fallen return" : "The sun is dying",
                        Color = to == EclipseStage.Penumbra ? new Rgba(1f, 0.7f, 0.36f) : to == EclipseStage.Umbra ? new Rgba(0.61f, 0.48f, 1f)
                            : to == EclipseStage.Echoes ? new Rgba(1f, 0.44f, 0.64f) : new Rgba(1f, 0.54f, 0.24f),
                        Second = to == EclipseStage.Umbra ? Rgba.Gold : new Rgba(0.79f, 0.82f, 0.89f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.Duelist && e.Duel != null && e.Duel.TransT > 0f)
                {
                    bool mask = e.Duel.TransTo == DuelStage.Masquerade;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Duel.TransT / 2f), Number = (int)e.Duel.TransTo + 1, Duelist = true,
                        Name = mask ? "MASQUERADE" : "TO THE DEATH",
                        Line = mask ? "Which one is real?" : "It draws the dueling circle",
                        Color = mask ? new Rgba(0.71f, 0.61f, 1f) : new Rgba(1f, 0.42f, 0.5f),
                        Second = mask ? new Rgba(0.85f, 0.87f, 1f) : Rgba.Gold,
                    };
                    return true;
                }
                if (e.Type == EnemyType.Lich && e.Lich != null && e.Lich.TransT > 0f)
                {
                    bool harvest = e.Lich.TransTo == LichStage.Harvest;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Lich.TransT / 2f), Number = (int)e.Lich.TransTo + 1,
                        Name = harvest ? "SOUL HARVEST" : "UNDEATH",
                        Line = harvest ? "Three jars hold its soul" : "Its body falls away",
                        Color = harvest ? new Rgba(0.37f, 0.85f, 1f) : new Rgba(0.7f, 0.55f, 1f),
                        Second = harvest ? new Rgba(0.43f, 1f, 0.69f) : new Rgba(0.91f, 0.89f, 0.8f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.Colossus && e.Colossus != null && e.Colossus.TransT > 0f)
                {
                    var to = e.Colossus.TransTo;
                    bool crumble = to == ColStage.Crumbling;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Colossus.TransT / 2f), Number = (int)to + 1,
                        Name = crumble ? "CRUMBLING" : "MOLTEN CORE",
                        Line = crumble ? "Its armour falls away" : "The shell splits open",
                        Color = crumble ? new Rgba(0.88f, 0.64f, 0.35f) : new Rgba(1f, 0.48f, 0.23f),
                        Second = crumble ? new Rgba(1f, 0.9f, 0.7f) : Rgba.Gold,
                    };
                    return true;
                }
                if (e.Type == EnemyType.Devourer && e.Devour != null && e.Devour.TransT > 0f)
                {
                    bool gorge = e.Devour.TransTo == DevourStage.Gorging;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Devour.TransT / 2f), Number = (int)e.Devour.TransTo + 1,
                        Name = gorge ? "GORGING" : "RAVENOUS",
                        Line = gorge ? "It has eaten, and it's bigger" : "Its mouth never closes",
                        Color = gorge ? new Rgba(0.78f, 0.88f, 0.35f) : new Rgba(1f, 0.24f, 0.37f),
                        Second = gorge ? new Rgba(0.95f, 0.75f, 0.6f) : new Rgba(1f, 0.6f, 0.68f),
                    };
                    return true;
                }
                if (e.Type == EnemyType.HiveQueen && e.Queen != null && e.Queen.TransT > 0f)
                {
                    var to = e.Queen.TransTo;
                    s = new StageShift
                    {
                        Boss = e, Progress = Mathf.Clamp01(1f - e.Queen.TransT / 2f), Number = (int)to + 1,
                        Name = to == QueenStage.Honeycomb ? "HONEYCOMB" : "FRENZY",
                        Line = to == QueenStage.Honeycomb ? "The hive takes shape" : "The hive is angry",
                        Color = to == QueenStage.Honeycomb ? new Rgba(1f, 0.67f, 0.15f) : new Rgba(1f, 0.38f, 0.22f),
                        Second = to == QueenStage.Honeycomb ? new Rgba(1f, 0.9f, 0.5f) : new Rgba(1f, 0.8f, 0.3f),
                    };
                    return true;
                }
            }
            return false;
        }

        static float Ease(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

        /// On the floor, under everything: sirens or wax, and the arena pulsing with the new phase's color.
        void DrawStageShiftFloor(float t)
        {
            StageShift s;
            if (!CurrentShift(game, out s))
                return;
            V2 c = s.Boss.Disp;
            float p = s.Progress;
            // The whole arena pulses, faster as the change builds.
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (6f + 14f * p));
            if (s.Armor)
                return;  // armoring up for the last stand: no pulse or siren (no flashing in the last stand); the plates are WardenLook's
            V2 lo = game.BossLo, hi = game.BossHi;  // over the arena's box (the hub's when none is up)
            FillRect(lo.X, lo.Y, hi.X - lo.X, hi.Y - lo.Y, s.Color.WithAlpha(0.04f + 0.05f * pulse * p));
            if (s.Warden)
            {
                // Siren beams: two lights spinning from the Warden, sweeping the whole arena.
                for (int k = 0; k < 2; k++)
                {
                    float a = t * 4.5f + k * MathX.Pi;
                    var col = (k == 0 ? s.Color : s.Second).WithAlpha(0.13f);
                    V2 d0 = V2.FromAngle(a - 0.22f), d1 = V2.FromAngle(a + 0.22f);
                    SetColor(col);
                    Tri(c, c + d0 * 1900f, c + d1 * 1900f);
                    SetColor(col.WithAlpha(0.1f));
                    Tri(c, c + V2.FromAngle(a - 0.08f) * 1900f, c + V2.FromAngle(a + 0.08f) * 1900f);
                }
            }
            else if (s.Reapers)
            {
                // Dusk's pink and Dawn's blue streaming in from the edges.
                for (int k = 0; k < 24; k++)
                {
                    float f = MathX.Fmod(t * 0.9f + k / 24f, 1f), a = k * 2.399f;
                    V2 at = c + V2.FromAngle(a) * (900f * (1f - Ease(f)) + 60f);
                    Line(at, at + V2.FromAngle(a) * 40f, 3f, (k % 2 == 0 ? new Rgba(1f, 0.35f, 0.6f) : new Rgba(0.45f, 0.55f, 1f)).WithAlpha(0.6f * Mathf.Sin(f * MathX.Pi)));
                }
            }
            else if (s.Duelist)
            {
                // Rapiers flying in from the edges, point first, crossing as they come.
                for (int k = 0; k < 16; k++)
                {
                    float f = MathX.Fmod(t * 0.8f + k / 16f, 1f), a = k * 2.399f + (k % 2 == 0 ? 0.3f : -0.3f) * f;
                    V2 dir = V2.FromAngle(a), at = c + dir * (900f * (1f - Ease(f)) + 70f);
                    float alpha = 0.6f * Mathf.Sin(f * MathX.Pi);
                    Line(at, at + dir * 46f, 2.5f, s.Second.WithAlpha(alpha));
                    Line(at + dir * 40f - dir.Orthogonal() * 7f, at + dir * 40f + dir.Orthogonal() * 7f, 3f, Rgba.Gold.WithAlpha(alpha));
                }
            }
            else
            {
                // Wax cells spiralling in from the edges toward her.
                for (int k = 0; k < 18; k++)
                {
                    float f = MathX.Fmod(p * 1.6f + k / 18f, 1f), a = k * 2.4f + f * 2.2f;
                    V2 at = c + V2.FromAngle(a) * (900f * (1f - Ease(f)) + 50f);
                    float size = 26f * (1f - f) + 6f;
                    HexOutline(at, size, 2f, s.Color.WithAlpha(0.55f * Mathf.Sin(f * MathX.Pi)));
                }
            }
        }

        /// On the boss: energy streaming in, segmented rings closing, shockwaves out, then a flash at the end.
        void DrawStageShiftBoss(Enemy e, V2 pos, float r, float t)
        {
            StageShift s;
            if (!CurrentShift(game, out s) || s.Boss != e)
                return;
            float p = s.Progress;
            if (s.Warden || s.Armor)  // the Warden's 5 s change: the power-up plays in its last 1.5 s
                p = Mathf.Clamp01((p * Game.WardenTransTime - (Game.WardenTransTime - 1.5f)) / 1.5f);
            if (p <= 0f)
            {
                Circle(pos, r + 10f + 3f * Mathf.Sin(t * 4f), s.Second.WithAlpha(0.1f), 32);  // a soft glow while he does his piece
                return;
            }
            // Streaks of light pulled in from all round.
            for (int k = 0; k < 28; k++)
            {
                float f = MathX.Fmod(t * 1.3f + k * 0.137f, 1f), a = k * 2.399f;
                float d0 = r + 30f + 380f * (1f - f), d1 = d0 + 40f + 50f * (1f - f);
                Line(pos + V2.FromAngle(a) * d0, pos + V2.FromAngle(a) * d1, 2f, (k % 2 == 0 ? s.Color : s.Second).WithAlpha(0.6f * f));
            }
            // Three segmented rings closing in and spinning opposite ways.
            for (int k = 0; k < 3; k++)
            {
                float rr = r + 20f + (140f - 40f * k) * (1f - Ease(p)), spin = t * (k % 2 == 0 ? 2.2f : -2.8f) + k;
                for (int seg = 0; seg < 6; seg++)
                    Arc(pos, rr, 3f, s.Color.Mix(Rgba.White, 0.3f * k).WithAlpha(0.75f), 8, spin + seg * MathX.Tau / 6f, 0.7f);
            }
            // Shockwaves going out, three of them across the change.
            for (int k = 0; k < 3; k++)
            {
                float f = MathX.Fmod(p * 1.5f + k / 3f, 1f);
                Arc(pos, r + 20f + 700f * Ease(f), 6f * (1f - f) + 1f, s.Color.WithAlpha(0.5f * (1f - f)), 64);
            }
            // The core glows hotter, and whites out right at the end.
            Circle(pos, r + 10f + 6f * Mathf.Sin(t * 20f), s.Second.WithAlpha(0.15f + 0.25f * p), 32);
            if (p > 0.85f)
            {
                float f = (p - 0.85f) / 0.15f;
                Circle(pos, r + 40f + 260f * f, Rgba.White.WithAlpha(0.35f * f), 40);
            }
        }

        /// The banner across the screen: the phase's number, its name and a line about it.
        void DrawStageBanner()
        {
            StageShift s;
            if (!CurrentShift(game, out s))
                return;
            float p = s.Progress;
            if (s.Warden || s.Armor)  // the Warden's 5 s change: the banner takes its first 1.5 s, leaving the floor clear to regroup
                p = Mathf.Clamp01(p * Game.WardenTransTime / 1.5f);
            float tIn = Mathf.Clamp01(p / 0.15f), tOut = Mathf.Clamp01((1f - p) / 0.12f), a = Ease(tIn) * tOut;
            float y = s.Warden || s.Armor ? 104f : H * 0.27f, h = 110f * Ease(tIn);  // the Warden's sits high, under his bar, so you can watch him
            var band = s.Color.ToColor();
            Ui.Fill(new Rect(0f, y + 55f - h / 2f, W, h), new Color(0.03f, 0.03f, 0.06f, 0.72f * a));
            Ui.Fill(new Rect(0f, y + 55f - h / 2f, W * Ease(tIn), 3f), band.WithAlpha(0.9f * a));
            Ui.Fill(new Rect(W * (1f - Ease(tIn)), y + 55f + h / 2f - 3f, W * Ease(tIn), 3f), band.WithAlpha(0.9f * a));
            // The name slides in from the right and settles, the small lines slide in from the left.
            float slide = (1f - Ease(tIn)) * 260f;
            Ui.Label(new Rect(-slide, y + 8f, W, 20f), s.Number == 0 ? "LAST STAND" : "STAGE " + s.Number + " / " + (s.Of > 0 ? s.Of : 3), 13, new Color(1f, 1f, 1f, 0.75f * a), TextAnchor.MiddleCenter, true);
            DkTitle(new Rect(slide, y + 26f, W, 56f), s.Name, 46, band.WithAlpha(a), TextAnchor.MiddleCenter);
            Ui.Label(new Rect(-slide, y + 82f, W, 20f), s.Line, 14, new Color(0.9f, 0.92f, 1f, 0.85f * a), TextAnchor.MiddleCenter);
        }
    }
}
