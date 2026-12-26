using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Where the account rank shows (Docs/Rank.md, Docs/Mockups/rank-screens.html): the strip at the foot of the run's results,
    /// the hover card on a badge, and the Rank section of Records with the reward ladder and the equipped cosmetics.
    public partial class ArenaApp
    {
        // --- End of run ---------------------------------------------------------------------------------------

        /// The rank strip under the results cards: the badge, the XP bar filling by what the run earned (k 0..1 = how far it has
        /// played), the total, how it was worked out, and a RANK UP! with what it unlocked.
        void DrawRankStrip(Rect r, float k, float now)
        {
            var g = game.LastGain;
            if (g == null)
                return;
            var info = Rank.Of(g.Before + (long)(g.Award.Total * Ease(k)));
            bool up = info.Rank > g.RankBefore;
            var col = RankLook.TierColor(info.Rank);
            DkPanel(r);  // a panel like the rest of the results (HudSummary.cs); gold rim on a rank up
            if (up)
            {
                var rim = CrtStyle.Gold.WithAlpha(0.9f);
                CrtKit.Frame(r, 2f, rim);
            }

            // Badge on the left, then RANK n · title over the XP bar over the "how it was worked out" line, and the +XP at the right.
            float pop = up ? 1f + 0.18f * Mathf.Max(0f, Mathf.Sin(now * 6f)) * Mathf.Clamp01(1f - (k - 0.9f) * 6f) : 1f;
            float bs = 52f * pop;
            RankLook.Draw(new Rect(r.x + 16f + (52f - bs) / 2f, r.y + 11f + (52f - bs) / 2f, bs, bs), info.Rank);
            float bx = r.x + 84f, rightW = 150f, bw = r.width - 84f - rightW - 14f;
            Color tier = Color.Lerp(col, Color.white, 0.4f);
            CrtUi.Title(new Rect(bx, r.y + 4f, 130f, 26f), "RANK " + info.Rank, 26, tier, TextAnchor.MiddleLeft, fxReduced);
            CrtUi.Title(new Rect(bx + 118f, r.y + 6f, 200f, 24f), Rank.Title(info.Rank), 22, col, TextAnchor.MiddleLeft, fxReduced);
            CrtUi.Title(new Rect(bx + bw - 200f, r.y + 6f, 200f, 24f), info.Into.ToString("N0") + " / " + info.Need.ToString("N0") + " XP", 21, Color.white, TextAnchor.MiddleRight, true);
            var track = new Rect(bx, r.y + 33f, bw, 10f);  // the XP bar: a dark track, a lit phosphor fill with a bright end cap
            Ui.Fill(new Rect(track.x - 1f, track.y - 1f, track.width + 2f, track.height + 2f), new Color(1f, 1f, 1f, 0.07f));
            Ui.Fill(track, CrtStyle.StatTrack.WithAlpha(0.95f));
            var fill = new Rect(track.x, track.y, Mathf.Max(2f, track.width * Mathf.Clamp01(info.Fraction)), track.height);
            if (!fxReduced)
                Ui.Glow(fill, col, 0.06f);
            Ui.Fill(fill, Color.Lerp(col, new Color(0f, 0f, 0f), 0.3f));
            Ui.Fill(new Rect(fill.x, fill.y, fill.width, fill.height * 0.6f), Color.Lerp(col, Color.white, 0.12f));
            Ui.Fill(new Rect(fill.xMax - 2f, fill.y - 2f, 2f, fill.height + 4f), Color.white);

            Ui.Fill(new Rect(r.xMax - rightW, r.y + 12f, 1f, r.height - 24f), CrtStyle.Ink.WithAlpha(0.35f));
            CrtUi.Title(new Rect(r.xMax - rightW, r.y + 6f, rightW, 38f), "+" + g.Award.Total.ToString("N0"), 36, CrtStyle.Gold, TextAnchor.MiddleCenter, fxReduced);
            Ui.Label(new Rect(r.xMax - rightW, r.y + 46f, rightW, 16f), "XP EARNED", 10, CrtStyle.Dim, TextAnchor.MiddleCenter, true);

            // How it was worked out, then the modifiers behind the multiplier, or on a rank up what it unlocked.
            var parts = new List<string>();
            foreach (var l in g.Award.Lines)
                parts.Add(l.Label.Split(' ')[0] + " " + l.Xp);
            if (g.Cores > 0)
                parts.Add("Cores +" + g.Cores);
            string how = string.Join("  ·  ", parts.ToArray());
            float mult = g.Award.ModMult * g.Award.DiffMult;
            if (Mathf.Abs(mult - 1f) > 0.001f)
                how += "  ×" + mult.ToString("0.##");
            float hw = bw * (parts.Count > 4 ? 0.64f : 0.52f);
            DrawOneLine(new Rect(bx, r.y + 50f, hw, 18f), how, 12, 10, CrtStyle.Dim, false);
            float tx = bx + hw + 8f, tw = bw - hw - 8f;
            if (up)
            {
                string line = "RANK UP!";
                if (g.Unlocked.Count > 0)
                {
                    var names = new List<string>();
                    foreach (var c in g.Unlocked)
                        names.Add(c.Name);
                    line += "  Unlocked: " + string.Join(", ", names.ToArray());
                }
                else if (Rank.Title(g.RankAfter) != Rank.Title(g.RankBefore))
                    line += "  New title: " + Rank.Title(g.RankAfter);
                DrawOneLine(new Rect(tx, r.y + 50f, tw, 18f), line, 12, 10, CrtStyle.Gold, true);
            }
            else if (g.Award.ModNotes.Count > 0)
                DrawOneLine(new Rect(tx, r.y + 50f, tw, 18f), string.Join(", ", g.Award.ModNotes.ToArray()), 11, 9, new Color(0.78f, 0.65f, 1f), false);
        }

        /// A player's rank for the results cards: yours from the profile (it's just been paid out), the others' as the lobby knew it.
        int RankOfPlayer(Player p)
        {
            if (p.Id == game.MyId)
                return Profile.Current.RankNow;
            LobbyEntry e;
            return session.Lobby.TryGetValue(p.Id, out e) ? e.Rank : 1;
        }

        // --- The generic player ---------------------------------------------------------------------------

        /// GL (inside BeginUiGl, after UiModelAt): a neutral top-down figure for the menu chip: no role, class or weapon, just a
        /// body, shoulders, two hands out front and a head, turning slowly. The costume colours come from cosmetics later.
        void DrawGenericPlayer(float t, float? aim = null)
        {
            if (PwOn)  // (standing up: Views/ThreeD/PreviewFigures.cs)
            {
                PwGeneric(t, aim);
                return;
            }
            float a = -0.5f + 0.9f * Mathf.Sin(t * 0.7f), c = Mathf.Cos(a), s = Mathf.Sin(a);
            System.Func<float, float, V2> at = (x, y) => new V2(x * c - y * s, x * s + y * c);  // along the aim, to the right
            var skin = new Rgba(0.86f, 0.88f, 0.95f);
            var cloth = new Rgba(0.5f, 0.58f, 0.76f);
            Circle(V2.Zero, 21f, new Rgba(0.06f, 0.08f, 0.14f, 0.9f), 24);
            Line(at(2f, -11f), at(24f, -7f), 5f, cloth);   // arms out to the hands
            Line(at(2f, 11f), at(24f, 7f), 5f, cloth);
            Circle(at(24f, -7f), 3.4f, skin, 8);
            Circle(at(24f, 7f), 3.4f, skin, 8);
            Circle(V2.Zero, 17f, cloth, 24);                // the body
            Circle(at(-1f, -11f), 7f, new Rgba(0.62f, 0.7f, 0.88f), 12);  // shoulders
            Circle(at(-1f, 11f), 7f, new Rgba(0.62f, 0.7f, 0.88f), 12);
            Circle(at(1f, 0f), 9f, skin, 16);               // the head
            Line(at(5f, -4f), at(5f, 4f), 2f, new Rgba(0.25f, 0.3f, 0.45f));  // a visor line, so you can tell which way it faces
        }

        // --- The rank report (the results screen's second page) ----------------------------------------------------

        bool resultsRankPage;     // the results show the rank report instead of the stat cards
        float rankPageAt;         // when it was opened (its rows tick in and its bar fills from then)
        RankGain rankGainSeen;    // which run's gain the page choice belongs to

        void OpenRankReport(float now)
        {
            resultsRankPage = true;
            rankPageAt = now;
        }

        /// The full report (Docs/Mockups/rank-screens.html, screen 1): your badge and bar with the XP breakdown ticking in under
        /// it, the rank-up, your party's ranks, and the reward you've just earned or the next one to go for. rt is the seconds
        /// since the page opened.
        void DrawRankReport(Rect r, float rt)
        {
            var g = game.LastGain;
            if (g == null)
                return;
            float now = Time.unscaledTime;
            const float RowAt = 0.45f, RowGap = 0.32f;

            // The breakdown, as rows.
            var rows = new List<string[]>();  // label, detail, value, kind (0 normal, 1 muted, 2 modifier, 3 total)
            foreach (var l in g.Award.Lines)
                rows.Add(new[] { l.Label, l.Detail, l.Xp.ToString("N0"), "0" });
            bool hasMult = Mathf.Abs(g.Award.ModMult - 1f) > 0.001f, hasDiff = Mathf.Abs(g.Award.DiffMult - 1f) > 0.001f;
            if (hasMult || hasDiff)
                rows.Add(new[] { "Subtotal", "", g.Award.Subtotal.ToString("N0"), "1" });
            if (hasMult)
                rows.Add(new[] { "Modifiers", string.Join(", ", g.Award.ModNotes.ToArray()), "×" + g.Award.ModMult.ToString("0.##"), "2" });
            if (hasDiff)
                rows.Add(new[] { "Difficulty", "", "×" + g.Award.DiffMult.ToString("0.##"), "2" });
            rows.Add(new[] { "Total", "", "+" + g.Award.Total.ToString("N0") + " XP", "3" });
            float barAt = RowAt + RowGap * rows.Count + 0.25f;
            float k = Seg(rt, barAt, barAt + 1.7f);
            var info = Rank.Of(g.Before + (long)(g.Award.Total * Ease(k)));
            bool up = info.Rank > g.RankBefore;
            var col = RankLook.TierColor(info.Rank);

            // Left: you.
            var left = new Rect(r.x, r.y, RackLW, r.height);  // (the results' columns, HudSummary.cs)
            DkPanel(left);
            if (up)
                CrtKit.Frame(left, 2f, CrtStyle.Gold.WithAlpha(0.9f));
            DlHeading(left.x + 16f, left.y + 12f, left.width - 32f, "YOUR RANK");
            float crossAt = barAt + 1.7f * 0.5f, since = rt - crossAt;
            float pop = up ? 1f + 0.22f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp(since * 4f, 0f, Mathf.PI))) : 1f;
            float bs = 112f * pop;
            RankLook.Draw(new Rect(left.x + 26f + (112f - bs) / 2f, left.y + 40f + (112f - bs) / 2f, bs, bs), info.Rank);
            DkTitle(new Rect(left.x + 156f, left.y + 40f, 380f, 36f), nameText, 28, Color.Lerp(col, Color.white, 0.4f), TextAnchor.MiddleLeft);
            Ui.Label(new Rect(left.x + 156f, left.y + 78f, 320f, 22f), Rank.Title(info.Rank) + "  ·  Rank " + info.Rank, 16, col, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(left.xMax - 226f, left.y + 78f, 200f, 22f), info.Into.ToString("N0") + " / " + info.Need.ToString("N0") + " XP", 14, CrtStyle.Text, TextAnchor.MiddleRight, true);
            Ui.Bar(new Rect(left.x + 156f, left.y + 112f, left.width - 182f, 20f), info.Fraction, col);
            if (up && since > 0f && since < 0.5f)  // a flash across the bar as the rank turns over
                Ui.Fill(new Rect(left.x + 156f, left.y + 112f, left.width - 182f, 20f), new Color(1f, 1f, 1f, 0.5f * (1f - since / 0.5f)));
            if (up && since > 0f)
                DkTitle(new Rect(left.x + 330f, left.y + 36f, 340f, 40f), "RANK UP!", 30, CrtStyle.Gold, TextAnchor.MiddleRight);

            // The breakdown ticking in.
            float y = left.y + 158f;
            float rowStep = Mathf.Min(34f, (left.yMax - 12f - y) / rows.Count);  // (a win with modifiers and grades has ten rows)
            for (int i = 0; i < rows.Count; i++)
            {
                float a = Seg(rt, RowAt + RowGap * i, RowAt + RowGap * i + 0.3f);
                if (a <= 0f)
                    continue;
                var row = rows[i];
                int kind = int.Parse(row[3]);
                var rr = new Rect(left.x + 20f + 24f * (1f - Ease(a)) * -1f, y + i * rowStep, left.width - 40f, rowStep - 4f);
                WithAlpha(a, () =>
                {
                    if (kind == 3)
                        Ui.Pill(rr, CrtStyle.Gold.WithAlpha(0.12f));
                    else if (kind == 2)
                        Ui.Pill(rr, new Color(0.7f, 0.45f, 1f, 0.12f));
                    Ui.Label(new Rect(rr.x + 14f, rr.y, 230f, rr.height), row[0], kind == 3 ? 18 : 15, kind == 3 ? CrtStyle.Gold : kind == 1 ? CrtStyle.Muted : CrtStyle.Text, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(rr.x + 230f, rr.y, rr.width - 360f, rr.height), row[1], 12, kind == 2 ? new Color(0.78f, 0.65f, 1f) : CrtStyle.Muted, TextAnchor.MiddleLeft);
                    Ui.Label(new Rect(rr.xMax - 150f, rr.y, 136f, rr.height), row[2], kind == 3 ? 20 : 16, kind == 3 ? CrtStyle.Gold : kind == 2 ? new Color(0.78f, 0.65f, 1f) : Color.white, TextAnchor.MiddleRight, true);
                });
            }

            // Right, top: the party's ranks.
            var party = new Rect(r.x + RackR - RackL, r.y, RackRW, 196f);
            DkPanel(party);
            DlHeading(party.x + 16f, party.y + 12f, party.width - 32f, "PARTY");
            float py = party.y + 38f;
            foreach (var pl in game.Players.Values)
            {
                if (py + 46f > party.yMax)
                    break;
                int pr = pl.Id == game.MyId ? info.Rank : RankOfPlayer(pl);
                var pc = pl.Def.Color.ToColor();
                RankLook.Draw(new Rect(party.x + 22f, py, 40f, 40f), pr);
                Ui.Label(new Rect(party.x + 74f, py - 2f, party.width - 100f, 24f), pl.Name + (pl.Id == game.MyId ? "  (you)" : ""), 16, Color.Lerp(pc, Color.white, 0.25f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(party.x + 74f, py + 20f, party.width - 100f, 18f), Rank.Title(pr) + "  ·  Rank " + pr, 12, RankLook.TierColor(pr), TextAnchor.MiddleLeft, true);
                py += 50f;
            }

            // Right, bottom: the reward you earned, or the next one.
            var rw = new Rect(party.x, party.yMax + 12f, party.width, r.yMax - party.yMax - 12f);
            DkPanel(rw);
            LadderRow shown = null;
            bool earned = false;
            if (g.Unlocked.Count > 0)
            {
                earned = true;
                shown = new LadderRow { Rank = g.Unlocked[0].Rank, Name = g.Unlocked[0].Name, Kind = g.Unlocked[0].Kind.ToString(), Cosmetic = g.Unlocked[0] };
            }
            else if (g.RankedUp && Rank.Title(g.RankAfter) != Rank.Title(g.RankBefore))
            {
                earned = true;
                shown = new LadderRow { Rank = g.RankAfter, Name = Rank.Title(g.RankAfter), Kind = "Title" };
            }
            else
                foreach (var row in Ladder())
                    if (row.Rank > g.RankAfter) { shown = row; break; }
            bool got = earned && up;  // shown once the bar has crossed
            DlHeading(rw.x + 16f, rw.y + 12f, rw.width - 32f, earned ? (got ? "NEW REWARD" : "REWARD AT RANK " + shown.Rank) : "NEXT REWARD");
            if (shown == null)
                Ui.Label(new Rect(rw.x + 22f, rw.y + 60f, rw.width - 44f, 40f), "You've earned every reward.", 15, CrtStyle.Text, TextAnchor.UpperLeft, true, true);
            else
            {
                DrawRewardPreview(new Rect(rw.x + 22f, rw.y + 38f, rw.width - 44f, 110f), shown, now, !(earned && got));
                DkTitle(new Rect(rw.x + 22f, rw.y + 154f, rw.width - 44f, 32f), shown.Name, 22, earned && got ? CrtStyle.Gold : CrtStyle.Muted, TextAnchor.MiddleCenter);
                string line = earned && got ? shown.Kind + ". Equip it from your name chip on the main menu."
                    : shown.Kind + "  ·  rank " + shown.Rank + "  ·  " + Mathf.Max(0L, Rank.XpAt(shown.Rank) - (g.Before + (long)(g.Award.Total * Ease(k)))).ToString("N0") + " XP to go";
                Ui.Label(new Rect(rw.x + 22f, rw.y + 188f, rw.width - 44f, 36f), line, 12, CrtStyle.Muted, TextAnchor.UpperCenter, false, true);
            }
        }

        /// A picture of a reward in a box: a frame's rim round the figure, a trail behind it, a background, or a title in words.
        void DrawRewardPreview(Rect b, LadderRow row, float t, bool dim)
        {
            Ui.Pill(b, CrtStyle.PanelShade.WithAlpha(0.55f));
            if (row.Cosmetic == null)
            {
                int rk = row.Rank;
                DkTitle(b, row.Name, 34, RankLook.TierColor(rk), TextAnchor.MiddleCenter);
            }
            else if (row.Cosmetic.Kind == CosmeticKind.NameEffect)
                DrawName(b, nameText, 26, Rank.NameFxIndex(row.Cosmetic.Id), t, Color.white, TextAnchor.MiddleCenter);
            else if (row.Cosmetic.Kind == CosmeticKind.Emote)
            {
                if (BeginUiGl()) { UiModelAt(new V2(b.center.x, b.center.y + 24f), 1.3f); DrawGenericPlayer(t); EndUiGl(); }
                DrawEmote(Rank.EmoteIndex(row.Cosmetic.Id), new Vector2(b.center.x, b.center.y - 10f), 0.85f, 1f);
            }
            else if (row.Cosmetic.Kind == CosmeticKind.CardBackground)
            {
                var card = new Rect(b.x + 10f, b.y + b.height / 2f - 30f, b.width - 20f, 60f);
                DkBox(card, CrtStyle.Corner, 0.6f);
                DrawCardBackground(card, Rank.CardBgIndex(row.Cosmetic.Id), t);
                Ui.Label(new Rect(card.x + 12f, card.y, card.width - 24f, card.height), nameText, 18, Color.white, TextAnchor.MiddleLeft, true);
            }
            else if (row.Cosmetic.Kind == CosmeticKind.Background)
            {
                if (BeginUiGl())
                {
                    int keep = menuBg;
                    int idx = BackgroundIndexOfCosmetic(row.Cosmetic.Id);
                    menuBg = idx;
                    BackgroundThumb(b, BackgroundAccents[idx], 0.4f);
                    menuBg = keep;
                    EndUiGl();
                }
            }
            else
            {
                if (row.Cosmetic.Kind == CosmeticKind.Frame)
                    FrameOutline(new Rect(b.x + b.width * 0.3f, b.y + 14f, b.width * 0.4f, b.height - 28f), (Rank.FrameColor(Rank.FrameIndex(row.Cosmetic.Id))).ToColor());
                if (BeginUiGl())
                {
                    var kind = row.Cosmetic.Kind;
                    UiScene("reward", new V2(b.center.x + (kind == CosmeticKind.Trail ? 40f : kind == CosmeticKind.AimLine ? -b.width * 0.3f : 0f), b.center.y), 1.3f, b, () =>
                    {
                        if (kind == CosmeticKind.Trail)
                            DrawTrailSample(Rank.TrailIndex(row.Cosmetic.Id), 80f, t, 12f);
                        else if (kind == CosmeticKind.AimLine)
                            DrawAimLook(Rank.AimLineIndex(row.Cosmetic.Id), new V2(14f, 0f), new V2(1f, 0f), 110f, t, AimSampleColor, true);
                        DrawGenericPlayer(t, kind == CosmeticKind.Trail || kind == CosmeticKind.AimLine ? (float?)PwAcross : null);
                    }, true);
                    if (row.Cosmetic.Kind == CosmeticKind.Cursor)
                        DrawCursorSample(Rank.CursorIndex(row.Cosmetic.Id), new V2(b.center.x + b.width * 0.22f, b.center.y), t);
                    EndUiGl();
                }
            }
            if (dim)
            {
                Ui.Fill(b, CrtStyle.DeepShade.WithAlpha(0.55f));
                Ui.Icon(new Rect(b.center.x - 14f, b.center.y - 14f, 28f, 28f), PixelArt.Get("ui_lock"), CrtStyle.Muted);
            }
        }

        // --- Dev tool ----------------------------------------------------------------------------------------------

        /// F1 > Tools > Account rank: set this computer's rank straight away (1 to Rank.MaxRank). Cosmetics the new rank hasn't
        /// reached come off, and the lobby is told. MAX also unlocks everything (Profile.DevAllUnlocked); RESET (rank 1) locks it again.
        void DevSetRank(int rank)
        {
            var p = Profile.Current;
            rank = Mathf.Clamp(rank, 1, Rank.MaxRank);
            p.Xp = Rank.XpAt(rank);
            if (rank == Rank.MaxRank)
                p.DevAllUnlocked = true;
            else if (rank == 1)
            {
                p.DevAllUnlocked = false;
                Perks.Clean(p);  // perks only the dev unlock gave come off
            }
            foreach (CosmeticKind kind in System.Enum.GetValues(typeof(CosmeticKind)))
                if (!Rank.Owns(p.RankNow, p.Equipped(kind)))
                {
                    if (kind == CosmeticKind.Background)
                        SetRewardBackgroundEquipped("");  // back to your own pick (MenuBackgrounds.cs)
                    else
                        p.Equip(kind, "");
                }
            p.Save();
            session.ShareCosmetics();
        }

        // --- Hover card ---------------------------------------------------------------------------------------

        /// Hovering a rank badge: its title and rank, and (for yours) the XP towards the next. Call between TipClear and DrawTip.
        void RankBadgeTip(Rect r, int rank, bool mine)
        {
            if (!r.Contains(Event.current.mousePosition))
                return;
            var col = RankLook.TierColor(rank);
            TipStart(r, Rank.Title(rank), Color.Lerp(col, Color.white, 0.3f));
            TipAdd("RANK " + rank, 10, col, true);
            if (mine)
            {
                var info = Rank.Of(Profile.Current.Xp);
                TipAdd(info.Into.ToString("N0") + " / " + info.Need.ToString("N0") + " XP to rank " + (rank + 1), 12, CrtStyle.Text);
            }
        }

        // --- Records: the Rank section -------------------------------------------------------------------------

        /// One row of the reward ladder: a title that comes with a tier, or a cosmetic.
        class LadderRow
        {
            public int Rank;
            public string Name, Kind;
            public CosmeticDef Cosmetic;  // null for a title
        }

        static List<LadderRow> Ladder()
        {
            var rows = new List<LadderRow>();
            for (int t = 1; t < Rank.TierNames.Length; t++)
            {
                int at = Rank.TierStarts[t];
                rows.Add(new LadderRow { Rank = at, Name = Rank.TierNames[t], Kind = "Title" });
            }
            foreach (var c in Rank.Cosmetics)
                rows.Add(new LadderRow { Rank = c.Rank, Name = c.Name, Kind = c.Kind == CosmeticKind.CardBackground ? "Card background" : c.Kind == CosmeticKind.AimLine ? "Aim line" : c.Kind == CosmeticKind.Cursor ? "Cursor" : c.Kind == CosmeticKind.NameEffect ? "Name effect" : c.Kind.ToString(), Cosmetic = c });
            rows.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : string.CompareOrdinal(a.Kind, b.Kind));
            return rows;
        }
    }
}
