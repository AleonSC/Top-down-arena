using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Records > Recent runs, phases 2-4 (Docs/RecentRuns.md): the Damage tab (damage by source, the ability timeline,
    /// kills by enemy), the Survival tab (what hurt you, where, and your health), the Team tab (a radar and the party's
    /// totals), the player picker the breakdown tabs share, arrow-key stepping through the runs, and deleting a run.
    /// The breakdowns are RunBreakdown.cs's, saved in each run's file (an older file has none: those tabs say so).
    public partial class ArenaApp
    {
        int recentPlayer;       // whose breakdown the Damage and Survival tabs show (an index into the timeline's players)
        int recentDeleteArm = -1;  // the run whose DELETE was pressed once (a second press deletes it)

        static readonly string[] SrcNames = { "Weapon", "Abilities", "Minions", "Other" };
        static readonly Rgba[] SrcColors = { GGold, GCyan, GPurple, new Rgba(0.55f, 0.58f, 0.66f) };

        /// Left and right step through the runs while the page is open.
        void RecentRunKeys(List<RankLog> runs)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || runs.Count == 0)
                return;
            int step = e.keyCode == KeyCode.LeftArrow ? -1 : e.keyCode == KeyCode.RightArrow ? 1 : 0;
            if (step == 0)
                return;
            recentSel = Mathf.Clamp(recentSel + step, 0, runs.Count - 1);
            recentDeleteArm = -1;
            e.Use();
        }

        /// The DELETE key under the tiles: pressed once it asks (CONFIRM), again it removes the run and its file.
        void RecentDeleteKey(Profile p, Rect r)
        {
            bool armed = recentDeleteArm == recentSel;
            if (!DkKey(r, armed ? "CONFIRM" : "DELETE", false, FxCalm, size: 12, minSize: 9, danger: armed))
                return;
            if (!armed)
            {
                recentDeleteArm = recentSel;
                return;
            }
            var l = p.Recent[recentSel];
            RunTimelineStore.Delete(l.File);
            p.Recent.RemoveAt(recentSel);
            p.Save();
            recentDeleteArm = -1;
            recentTlFile = "";
            recentTl = null;
            recentSel = Mathf.Clamp(recentSel, 0, Mathf.Max(0, p.Recent.Count - 1));
        }

        /// The player picker for the breakdown tabs (only in a party run): You, then the others by name. Returns the pick.
        int RecentPlayerPicker(RunTimeline tl, float x, float y, float w)
        {
            if (recentPlayer < 0 || recentPlayer >= tl.Players.Count)
                recentPlayer = tl.Mine;
            if (tl.Players.Count < 2)
                return recentPlayer;
            float bw = Mathf.Min(120f, (w - 8f * (tl.Players.Count - 1)) / tl.Players.Count);
            for (int i = 0; i < tl.Players.Count; i++)
            {
                var pl = tl.Players[i];
                string name = pl.Mine ? "YOU" : (pl.Name.Length > 0 ? pl.Name.ToUpperInvariant() : "PLAYER " + (i + 1));
                if (DkKey(new Rect(x + w - (tl.Players.Count - i) * (bw + 8f) + 8f, y, bw, 24f), name, i == recentPlayer, FxCalm, size: 11, minSize: 8))
                    recentPlayer = i;
            }
            return recentPlayer;
        }

        static void NoBreakdown(Rect box)
        {
            Ui.Pill(box, new Color(1f, 1f, 1f, 0.03f));
            Ui.Label(new Rect(box.x + 24f, box.y + 20f, box.width - 48f, 60f), "No breakdown for this run. Breakdowns are kept for runs played from now on.", 13, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
        }

        // --- Damage tab ------------------------------------------------------------------------------------------

        void DrawDamageTab(RunTimeline tl, float x, float cy, float w, float ch)
        {
            int pl = RecentPlayerPicker(tl, x + 520f, cy - 33f, w - 520f - 96f);
            var br = tl.Players[pl].Br;
            if (br == null)
            {
                NoBreakdown(new Rect(x, cy, w, ch * 2f + 8f));
                return;
            }
            float hw = (w - 8f) / 2f;
            DrawSourceBars(tl, br, new Rect(x, cy, hw, ch));
            DrawCastStrip(tl, br, new Rect(x + hw + 8f, cy, hw, ch));
            DrawKillBars(br, new Rect(x, cy + ch + 8f, w, ch));
        }

        /// Damage dealt by source: one long bar split by share, then a row each with its total.
        void DrawSourceBars(RunTimeline tl, RunBreakdown br, Rect box)
        {
            float total = br.DealtTotal;
            var plot = ChartFrame(box, "DAMAGE BY SOURCE", total > 0f ? ShortNumber(total) + " in all" : "");
            if (total <= 0f)
            {
                Ui.Label(plot, "No damage dealt", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
                return;
            }
            float bx = plot.x - 34f, bw = plot.width + 34f, at = bx;
            for (int i = 0; i < br.Dealt.Length; i++)
            {
                float sw = bw * br.Dealt[i] / total;
                if (sw >= 0.5f)
                    Ui.Fill(new Rect(at, plot.y + 2f, sw, 18f), SrcColors[i].ToColor());
                at += sw;
            }
            for (int i = 0; i < br.Dealt.Length; i++)
            {
                float ry = plot.y + 30f + i * 22f;
                if (ry + 18f > plot.yMax + 14f)
                    break;
                Ui.Fill(new Rect(bx, ry + 4f, 10f, 10f), SrcColors[i].ToColor());
                Ui.Label(new Rect(bx + 16f, ry, bw * 0.5f, 18f), SrcNames[i], 12, Color.white, TextAnchor.MiddleLeft);
                Ui.Label(new Rect(bx + bw * 0.45f, ry, bw * 0.55f, 18f), ShortNumber(br.Dealt[i]) + "   " + Mathf.RoundToInt(br.Dealt[i] / total * 100f) + "%", 12, CrtStyle.Muted, TextAnchor.MiddleRight);
            }
        }

        /// The ability timeline: each press a tick along the run's clock, one row per ability.
        void DrawCastStrip(RunTimeline tl, RunBreakdown br, Rect box)
        {
            float tmax = Mathf.Max(1f, Mathf.Max(tl.Seconds, tl.Samples.Count > 0 ? tl.Samples[tl.Samples.Count - 1].T : 0f));
            var plot = ChartFrame(box, "ABILITY TIMELINE", br.Casts.Count + " presses");
            if (br.Casts.Count == 0)
            {
                Ui.Label(plot, "No abilities used", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
                return;
            }
            var ids = new List<AbilityId>();
            foreach (var c in br.Casts)
                if (!ids.Contains(c.Id))
                    ids.Add(c.Id);
            int rows = Mathf.Min(ids.Count, 5);
            float rh = plot.height / Mathf.Max(1, rows);
            AxisTime(plot, tmax);
            for (int r = 0; r < rows; r++)
            {
                float ry = plot.y + r * rh;
                Ui.Fill(new Rect(plot.x, ry + rh - 1f, plot.width, 1f), GridLine);
                Ui.Label(new Rect(box.x + 6f, ry, 38f, rh), Upgrades.Ability(ids[r]).Name, 8, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                var col = GPlayers[r % GPlayers.Length].ToColor();
                foreach (var c in br.Casts)
                    if (c.Id == ids[r])
                        Ui.Fill(new Rect(plot.x + plot.width * Mathf.Clamp01(c.T / tmax) - 1f, ry + rh * 0.2f, 2f, rh * 0.6f), col);
            }
        }

        /// Kills by enemy: the eight most killed, longest bar first.
        void DrawKillBars(RunBreakdown br, Rect box)
        {
            var kills = new List<KeyValuePair<EnemyType, int>>(br.Kills);
            kills.Sort((a, b) => b.Value.CompareTo(a.Value));
            int total = 0;
            foreach (var kv in kills)
                total += kv.Value;
            var plot = ChartFrame(box, "KILLS BY ENEMY", total + " kills");
            if (kills.Count == 0)
            {
                Ui.Label(plot, "No kills", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
                return;
            }
            int n = Mathf.Min(kills.Count, 8);
            float rh = Mathf.Min(22f, (plot.height + 14f) / n), top = kills[0].Value, lx = plot.x - 34f, lw = 150f, bx = lx + lw, bw = plot.xMax - bx - 40f;
            for (int i = 0; i < n; i++)
            {
                float ry = plot.y - 4f + i * rh;
                Ui.Label(new Rect(lx, ry, lw - 8f, rh), Defs.Get(kills[i].Key).Name, 11, Color.white, TextAnchor.MiddleLeft, false, true);
                Ui.Fill(new Rect(bx, ry + rh * 0.2f, Mathf.Max(2f, bw * kills[i].Value / top), rh * 0.6f), GRed.ToColor());
                Ui.Label(new Rect(bx + bw + 4f, ry, 40f, rh), kills[i].Value.ToString(), 11, CrtStyle.Muted, TextAnchor.MiddleLeft);
            }
        }

        // --- Survival tab ----------------------------------------------------------------------------------------

        void DrawSurvivalTab(RunTimeline tl, float x, float cy, float w, float ch)
        {
            int pl = RecentPlayerPicker(tl, x + 520f, cy - 33f, w - 520f - 96f);
            var br = tl.Players[pl].Br;
            if (br == null)
            {
                NoBreakdown(new Rect(x, cy, w, ch));
            }
            else
            {
                float hw = (w - 8f) / 2f;
                DrawTakenBars(br, new Rect(x, cy, hw, ch));
                DrawHeatMap(br, new Rect(x + hw + 8f, cy, hw, ch));
            }
            if (tl.Samples.Count >= 2)
                DrawHealthChart(tl, new Rect(x, cy + ch + 8f, w, ch));
        }

        /// What hurt you most: the biggest sources of damage taken (the rest as "Other").
        void DrawTakenBars(RunBreakdown br, Rect box)
        {
            var top = br.TakenTop();
            float total = 0f;
            foreach (var kv in top)
                total += kv.Value;
            var plot = ChartFrame(box, "HURT MOST BY", total > 0f ? ShortNumber(total) + " taken" : "");
            if (top.Count == 0 || total <= 0f)
            {
                Ui.Label(plot, "Never hurt", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
                return;
            }
            int n = Mathf.Min(top.Count, 7);
            float rh = Mathf.Min(22f, (plot.height + 14f) / n), lx = plot.x - 34f, lw = (plot.xMax - lx) * 0.5f, bx = lx + lw, bw = plot.xMax - bx - 34f, most = top[0].Value;
            for (int i = 0; i < n; i++)
            {
                float ry = plot.y - 4f + i * rh;
                Ui.Label(new Rect(lx, ry, lw - 8f, rh), top[i].Key, 10, Color.white, TextAnchor.MiddleLeft, false, true);
                Ui.Fill(new Rect(bx, ry + rh * 0.2f, Mathf.Max(2f, bw * top[i].Value / most), rh * 0.6f), GRed.ToColor().WithAlpha(0.85f));
                Ui.Label(new Rect(bx + bw + 4f, ry, 34f, rh), Mathf.RoundToInt(top[i].Value / total * 100f) + "%", 10, CrtStyle.Muted, TextAnchor.MiddleLeft);
            }
        }

        /// Where you were hurt: the map in a 12 x 8 grid, each cell as red as the damage taken in it.
        void DrawHeatMap(RunBreakdown br, Rect box)
        {
            float most = 0f, total = 0f;
            foreach (var v in br.Grid)
            {
                most = Mathf.Max(most, v);
                total += v;
            }
            var plot = ChartFrame(box, "WHERE YOU WERE HURT", "the map, hottest red");
            float cw = Mathf.Min(plot.width / RunBreakdown.GridW, (plot.height + 14f) / RunBreakdown.GridH);
            float mw = cw * RunBreakdown.GridW, mh = cw * RunBreakdown.GridH, mx = plot.x - 34f + (plot.width + 34f - mw) / 2f, my = plot.y - 4f;
            Ui.Fill(new Rect(mx, my, mw, mh), new Color(1f, 1f, 1f, 0.03f));
            if (total <= 0f)
            {
                Ui.Label(new Rect(mx, my, mw, mh), "Never hurt", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
                return;
            }
            var mouse = Event.current.mousePosition;
            int hover = -1;
            for (int gy = 0; gy < RunBreakdown.GridH; gy++)
                for (int gx = 0; gx < RunBreakdown.GridW; gx++)
                {
                    int i = gy * RunBreakdown.GridW + gx;
                    var cr = new Rect(mx + gx * cw + 1f, my + gy * cw + 1f, cw - 2f, cw - 2f);
                    float u = br.Grid[i] / most;
                    if (u > 0f)
                        Ui.Fill(cr, GRed.ToColor().WithAlpha(0.12f + 0.78f * Mathf.Sqrt(u)));
                    if (cr.Contains(mouse))
                        hover = i;
                }
            if (hover >= 0 && br.Grid[hover] > 0f)
                ChartTip("This part of the map", new List<KeyValuePair<string, Color>> { Row(ShortNumber(br.Grid[hover]) + " taken  ·  " + Mathf.RoundToInt(br.Grid[hover] / total * 100f) + "%", GRed.ToColor()) });
        }

        // --- Team tab --------------------------------------------------------------------------------------------

        static readonly string[] RadarAxes = { "Damage", "Healing", "Kills", "Accuracy", "Revives", "Toughness" };

        void DrawTeamTab(RunTimeline tl, float x, float cy, float w, float ch)
        {
            if (tl.Samples.Count < 2)
            {
                NoBreakdown(new Rect(x, cy, w, ch * 2f + 8f));
                return;
            }
            int n = tl.Players.Count;
            var vals = new float[n, RadarAxes.Length];
            var top = new float[RadarAxes.Length];
            for (int p = 0; p < n; p++)
            {
                float shots = tl.Total(p, TL.Shots), taken = tl.Total(p, TL.Taken);
                vals[p, 0] = tl.Total(p, TL.Dealt);
                vals[p, 1] = tl.Total(p, TL.Heal);
                vals[p, 2] = tl.Total(p, TL.Kills);
                vals[p, 3] = shots > 0f ? Mathf.Min(1f, tl.Total(p, TL.Hits) / shots) : 0f;
                vals[p, 4] = tl.Total(p, TL.Revives);
                vals[p, 5] = 1f / (1f + taken / 1000f + tl.Total(p, TL.Downs));  // (less taken, fewer downs: tougher)
                for (int a = 0; a < RadarAxes.Length; a++)
                    top[a] = Mathf.Max(top[a], vals[p, a]);
            }
            float hw = (w - 8f) * 0.45f;
            DrawRadar(tl, vals, top, new Rect(x, cy, hw, ch * 2f + 8f));
            DrawTeamTable(tl, new Rect(x + hw + 8f, cy, w - hw - 8f, ch * 2f + 8f));
        }

        /// The run's shape: each player a polygon over six axes, each axis scaled to the party's best.
        void DrawRadar(RunTimeline tl, float[,] vals, float[] top, Rect box)
        {
            ChartFrame(box, "RUN SHAPE", tl.Players.Count > 1 ? "each axis: the party's best at the rim" : "");
            int axes = RadarAxes.Length, n = tl.Players.Count;
            V2 c = P2(box.center.x, box.y + 28f + (box.height - 48f) / 2f);
            float r = Mathf.Min(box.width, box.height - 60f) * 0.36f;
            for (int a = 0; a < axes; a++)
            {
                float ang = -Mathf.PI / 2f + a * Mathf.PI * 2f / axes;
                var tip = P2(c.X + Mathf.Cos(ang) * (r + 22f), c.Y + Mathf.Sin(ang) * (r + 14f));
                Ui.Label(new Rect(tip.X - 40f, tip.Y - 8f, 80f, 16f), RadarAxes[a], 10, CrtStyle.Muted, TextAnchor.MiddleCenter);
            }
            if (!BeginUiGl())
                return;
            for (int ring = 1; ring <= 3; ring++)
                for (int a = 0; a < axes; a++)
                {
                    float a0 = -Mathf.PI / 2f + a * Mathf.PI * 2f / axes, a1 = -Mathf.PI / 2f + (a + 1) * Mathf.PI * 2f / axes, rr = r * ring / 3f;
                    Line(P2(c.X + Mathf.Cos(a0) * rr, c.Y + Mathf.Sin(a0) * rr), P2(c.X + Mathf.Cos(a1) * rr, c.Y + Mathf.Sin(a1) * rr), 1f, new Rgba(1f, 1f, 1f, 0.1f));
                }
            for (int p = n - 1; p >= 0; p--)
            {
                var col = GPlayers[p % GPlayers.Length];
                for (int a = 0; a < axes; a++)
                {
                    int b = (a + 1) % axes;
                    float ua = top[a] > 0f ? vals[p, a] / top[a] : 0f, ub = top[b] > 0f ? vals[p, b] / top[b] : 0f;
                    float a0 = -Mathf.PI / 2f + a * Mathf.PI * 2f / axes, a1 = -Mathf.PI / 2f + b * Mathf.PI * 2f / axes;
                    Line(P2(c.X + Mathf.Cos(a0) * r * ua, c.Y + Mathf.Sin(a0) * r * ua), P2(c.X + Mathf.Cos(a1) * r * ub, c.Y + Mathf.Sin(a1) * r * ub), p == tl.Mine ? 2.5f : 1.5f, col);
                }
            }
            EndUiGl();
        }

        /// The party's totals side by side.
        void DrawTeamTable(RunTimeline tl, Rect box)
        {
            var plot = ChartFrame(box, "THE PARTY", tl.Players.Count + (tl.Players.Count == 1 ? " player" : " players"));
            string[] heads = { "DAMAGE", "TAKEN", "HEALING", "KILLS", "DOWNS", "REVIVES" };
            TL[] chans = { TL.Dealt, TL.Taken, TL.Heal, TL.Kills, TL.Downs, TL.Revives };
            float lx = plot.x - 34f, nameW = 130f, colW = (plot.xMax - lx - nameW) / heads.Length;
            for (int h = 0; h < heads.Length; h++)
                Ui.Label(new Rect(lx + nameW + h * colW, plot.y - 2f, colW, 16f), heads[h], 9, CrtStyle.Muted, TextAnchor.MiddleRight, true);
            for (int p = 0; p < tl.Players.Count; p++)
            {
                float ry = plot.y + 20f + p * 26f;
                var pl = tl.Players[p];
                Ui.Fill(new Rect(lx, ry + 7f, 8f, 8f), GPlayers[p % GPlayers.Length].ToColor());
                Ui.Label(new Rect(lx + 14f, ry, nameW - 14f, 22f), pl.Mine ? "You" : pl.Name, 12, pl.Mine ? CrtStyle.Gold : Color.white, TextAnchor.MiddleLeft, false, true);
                for (int h = 0; h < heads.Length; h++)
                {
                    float v = tl.Total(p, chans[h]);
                    Ui.Label(new Rect(lx + nameW + h * colW, ry, colW, 22f), h <= 2 ? ShortNumber(v) : Mathf.RoundToInt(v).ToString(), 12, Color.white, TextAnchor.MiddleRight);
                }
            }
        }
    }
}
