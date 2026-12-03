using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The new-enemy chips (option B of Docs/Mockups/new-enemy-banner.html): under the between-waves box (and under the
    /// GET READY band), one CRT key per enemy type the next wave brings that this profile has not met yet: the job's
    /// marker, its name, the job, a gold NEW tag and one line on what to do about it (Game.EnemyNote). A type counts as met
    /// once it has carried its name tag in a fight (EnemyTagLook.cs, Profile.TagSeen), so a chip shows until you have
    /// seen the enemy. At most three chips; boss waves show none. Front end only.
    public partial class ArenaApp
    {
        const float ChipW = 250f, ChipH = 60f, ChipGap = 10f;  // (room for a two-line note: the longest are about 90 characters)
        const int ChipMax = 3;
        readonly List<EnemyType> chipTypes = new List<EnemyType>();
        readonly List<EnemyType> chipAll = new List<EnemyType>(), chipFresh = new List<EnemyType>();
        int chipWave = -1;  // (the fight the chips are for: track wave, shown wave and whether the boss comes first)

        /// The types to show for the next fight: new on it (Game.NextFightTypes), not yet met, with a note.
        List<EnemyType> ChipsFor()
        {
            int key = game.NextTrackWave * 4096 + game.ShownWave * 2 + (game.BossNext ? 1 : 0);
            if (chipWave != key || game.Profile == null)
            {
                chipWave = key;
                chipTypes.Clear();
                game.NextFightTypes(chipAll, chipFresh);
                if (game.Profile != null)
                    foreach (var t in chipFresh)
                    {
                        game.Profile.TagSeen.TryGetValue(t.ToString(), out int met);
                        if (met == 0 && Game.EnemyNote(t).Length > 0 && chipTypes.Count < ChipMax)
                            chipTypes.Add(t);
                    }
            }
            return chipTypes;
        }

        /// Draws the chips in a centred row, their tops at `top`, fading in over `ease` (0-1).
        void DrawNewEnemyChips(float top, float ease)
        {
            var list = ChipsFor();
            if (list.Count == 0 || ease <= 0f)
                return;
            float oldAlpha = Ui.Alpha;
            Ui.Alpha *= ease;
            float total = list.Count * ChipW + (list.Count - 1) * ChipGap, x = W / 2f - total / 2f;
            foreach (var t in list)
            {
                DrawEnemyChip(new Rect(x, top, ChipW, ChipH), t);
                x += ChipW + ChipGap;
            }
            Ui.Alpha = oldAlpha;
        }

        void DrawEnemyChip(Rect r, EnemyType t)
        {
            var d = Defs.Get(t);
            int job = (int)Game.JobOf(t);
            Color jc = JobColors[job].ToColor();
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.95f));  // opaque enough to read over the arena
            CrtKit.SoftBox(r, CrtStyle.Ink, false, false, false);
            Ui.Fill(new Rect(r.x, r.y, 3f, r.height), jc);  // the job's colour down the left edge
            DrawJobGlyph(new Rect(r.x + 10f, r.y + 6f, 16f, 16f), (EnemyJob)job, jc);
            HudCrt(new Rect(r.x + 32f, r.y + 4f, 160f, 17f), d.Name.ToUpperInvariant(), 17, Color.white);
            HudCrt(new Rect(r.x + 32f, r.y + 20f, 120f, 12f), JobNames[job], 11, jc);
            var tag = new Rect(r.xMax - 8f - 32f, r.y + 6f, 32f, 14f);
            Ui.Fill(tag, CrtStyle.Gold);
            WcTagText(tag, "NEW", 12, new Color(0.11f, 0.07f, 0f));
            Ui.Label(new Rect(r.x + 10f, r.y + 33f, r.width - 18f, 26f), Game.EnemyNote(t), 10, CrtStyle.Dim, TextAnchor.UpperLeft, true, true);
        }

        /// The job marker's shape in HUD space (the same five shapes as the one under the enemy, JobMarkerLook.cs).
        void DrawJobGlyph(Rect b, EnemyJob job, Color c)
        {
            Vector2 m = b.center;
            switch (job)
            {
                case EnemyJob.Pressure:
                    Ui.Dot(new Rect(m.x - 6f, m.y - 6f, 12f, 12f), c);
                    break;
                case EnemyJob.Zoner:
                    Ui.Dot(new Rect(m.x - 8f, m.y - 8f, 16f, 16f), c, true);
                    break;
                case EnemyJob.Anchor:
                    Ui.Fill(new Rect(m.x - 7f, m.y - 7f, 14f, 14f), c);
                    break;
                case EnemyJob.Disruptor:  // a diamond, row by row
                    for (int i = -9; i <= 9; i++)
                    {
                        float half = 10f - Mathf.Abs(i);
                        Ui.Fill(new Rect(m.x - half, m.y + i - 0.5f, half * 2f, 1f), c);
                    }
                    break;
                default:  // Hunter: a V, as under the enemy (JobMarkerLook.cs)
                    StampLine(m + new Vector2(-7f, -4f), m + new Vector2(0f, 5f), 3f, c);
                    StampLine(m + new Vector2(7f, -4f), m + new Vector2(0f, 5f), 3f, c);
                    break;
            }
        }

        /// A thick line as a row of small squares: no GUI.matrix rotation, which ignores the HUD's scale and threw the
        /// bars far off the chip.
        static void StampLine(Vector2 a, Vector2 b, float w, Color c)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
            for (int i = 0; i <= n; i++)
            {
                var p = a + (b - a) * ((float)i / n);
                Ui.Fill(new Rect(p.x - w / 2f, p.y - w / 2f, w, w), c);
            }
        }
    }
}
