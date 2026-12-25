using UnityEngine;

namespace Arena
{
    /// The Look and Rank tabs of your profile (ProfileUi.cs; Docs/Mockups/customization.html, look C, before the merge): a category
    /// row per cosmetic, and the open one on the right: a live preview of your look, a card showing how others see you, and the list
    /// to equip from. What's here is what Rank.cs unlocks. Equipping saves the profile and tells the lobby (Session.ShareCosmetics).
    public partial class ArenaApp
    {
        float ladderScroll = -1f;  // the reward ladder's scroll, in px (-1: it opens at your rank)
        bool editingName;  // the name in your profile is a text field while the pencil is on
        int cosmeticsSection;  // 0 Frame, 1 Trail, 2 Background, 3 Card background, 4 Name effect, 5 Aim line, 6 Cursor, 7 Weapon skin (WeaponSkinUi.cs; 8: the Reward ladder, which has its own panel), 9 Reactive floor design (ReactiveFloorUi.cs)

        static readonly string[] CosmeticSections = { "Frame", "Trail", "Background", "Card background", "Name effect", "Aim line", "Cursor", "Weapon skin", "Reward ladder", "Reactive floor design" };
        static readonly string[] CosmeticIcons = { "ui_frame", "ui_trail", "ui_scene", "ui_card", "ui_name", "ui_aim", "ui_cursor", "class_soldier", "ui_trophy", "ui_vector" };  // (Weapon skin shows the lobby class's icon: SkinIcon)

        static CosmeticKind KindOfSection(int s) => s == 0 ? CosmeticKind.Frame : s == 1 ? CosmeticKind.Trail : s == 3 ? CosmeticKind.CardBackground : s == 4 ? CosmeticKind.NameEffect : s == 5 ? CosmeticKind.AimLine : s == 6 ? CosmeticKind.Cursor : CosmeticKind.Background;

        static string EquippedName(Profile p, CosmeticKind kind)
        {
            var c = Rank.Cosmetic(p.Equipped(kind));
            return c != null ? c.Name : kind == CosmeticKind.Background ? "Deep Field" : kind == CosmeticKind.AimLine || kind == CosmeticKind.Cursor ? "Classic" : "None";
        }


        // --- The Look tab's pieces (the Hangar, ProfileHangar.cs, lays them out) --------------------------------------

        static readonly string[] LookSubs =
        {
            "A rim on your lobby party card and your menu chip.",
            "Drawn behind you in the run, for everyone to see.",
            "A digital look under the arena floor in your runs, only on your screen. The menus show Deep Field (the main menu keeps the Holo Floor unless you override it).",
            "The fill of your lobby party card, behind your name. Everyone in the lobby sees it.",
            "How your name looks to everyone: the lobby, the Hangout, and over your head in a run.",
            "The line from your weapon to the crosshair in a run. Only you see it. Classic is the default.",
            "Your crosshair in a run. Only you see it. Classic is the default.",
        };

        static string NoneName(CosmeticKind kind) => kind == CosmeticKind.Background ? "Deep Field" : kind == CosmeticKind.AimLine || kind == CosmeticKind.Cursor ? "Classic" : "None";

        /// Equip (or, with id "", take off) a cosmetic: the profile, the lobby, and for the background the menu itself.
        void EquipCosmetic(Profile p, CosmeticKind kind, string id)
        {
            if (kind == CosmeticKind.Background)
            {
                SetRewardBackgroundEquipped(id);  // MenuBackgrounds.cs: it keeps the profile too
                return;
            }
            p.Equip(kind, id);
            p.Save();
            session.ShareCosmetics();
        }

        /// A rim in four thin lines (soft glow under it), for a frame preview.
        static void FrameOutline(Rect r, Color c)
        {
            Ui.Fill(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, 7f), c.WithAlpha(0.1f));
            Ui.Fill(new Rect(r.x - 2f, r.yMax - 5f, r.width + 4f, 7f), c.WithAlpha(0.1f));
            CrtKit.Frame(r, 3f, c);
        }

        /// How your lobby party card looks to others: your figure, name, title and badge in your frame. The role and class
        /// aren't part of your look (they're picked in the lobby).
        void DrawLookCard(Rect r, Profile p, float t, CosmeticKind? tryKind = null, string tryId = null)
        {
            // (tryKind, tryId: a cosmetic being tried on, locked or not; it stands in for what is equipped)
            int rank = p.RankNow;
            int bg = tryKind == CosmeticKind.CardBackground ? Rank.CardBgIndex(tryId) : Rank.Owns(rank, p.CardBg) ? Rank.CardBgIndex(p.CardBg) : 0;
            int frame = tryKind == CosmeticKind.Frame ? Rank.FrameIndex(tryId) : Rank.Owns(rank, p.Frame) ? Rank.FrameIndex(p.Frame) : 0;
            int fx = tryKind == CosmeticKind.NameEffect ? Rank.NameFxIndex(tryId) : Rank.Owns(rank, p.NameFx) ? Rank.NameFxIndex(p.NameFx) : 0;
            if (frame > 0)
                DrawFrameCard(r, frame, t, true, bg);  // FrameLooks.cs
            else
            {
                DkBox(r, CrtStyle.Greyed ? CrtStyle.Ink : CrtStyle.Corner, 0.85f);  // (on a grey screen, its colour: the full-screen profile)
                DrawCardBackground(r, bg, t);  // CardBackgrounds.cs
            }
            var face = new Rect(r.x + 8f, r.y + 8f, 72f, 72f);
            Ui.Pill(face, new Color(0.06f, 0.09f, 0.16f, 0.9f));
            if (BeginUiGl())
            {
                UiModelAt(new V2(face.center.x, face.center.y), 0.95f);
                DrawGenericPlayer(t);
                EndUiGl();
            }
            RankLook.Draw(new Rect(face.xMax - 22f, face.yMax - 22f, 30f, 30f), rank);
            DrawName(new Rect(r.x + 96f, r.y + 8f, r.width - 106f, 26f), nameText, 19, fx, t, Color.white);  // NameEffects.cs
            Ui.Label(new Rect(r.x + 96f, r.y + 34f, r.width - 106f, 20f), Rank.Title(rank) + "  ·  Rank " + rank, 14, RankLook.TierColor(rank), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 96f, r.y + 56f, r.width - 106f, 20f), "Role and class: picked in the lobby", 11, CrtStyle.Muted, TextAnchor.MiddleLeft);
        }

        /// A small picture of one choice, in a 64 x 42 box: a frame's rim, a trail behind a figure, or a background.
        void RowThumb(Rect r, CosmeticKind kind, CosmeticDef c, Profile p, float t, bool ok)
        {
            if (kind == CosmeticKind.Background)
            {
                if (BeginUiGl())
                {
                    int idx = c != null ? BackgroundIndexOfCosmetic(c.Id) : PreviousBackground();
                    int keep = menuBg;
                    menuBg = idx;  // (only for the draw: nothing is saved)
                    BackgroundThumb(r, BackgroundAccents[idx], 0.3f);
                    menuBg = keep;
                    EndUiGl();
                }
            }
            else if (kind == CosmeticKind.NameEffect)
            {
                Ui.Pill(r, CrtStyle.PanelShade.WithAlpha(0.95f));
                DrawName(new Rect(r.x, r.y, r.width, r.height), "Name", 14, c != null ? Rank.NameFxIndex(c.Id) : 0, t, Color.white, TextAnchor.MiddleCenter);
            }
            else if (kind == CosmeticKind.CardBackground)
            {
                Ui.Pill(r, CrtStyle.PanelShade.WithAlpha(0.95f));
                if (c != null)
                    DrawCardBackground(new Rect(r.x - CardBgInset, r.y - CardBgInset, r.width + 2f * CardBgInset, r.height + 2f * CardBgInset), Rank.CardBgIndex(c.Id), t);
            }
            else if (kind == CosmeticKind.AimLine)
            {
                Ui.Pill(r, CrtStyle.PanelShade.WithAlpha(0.95f));
                if (BeginUiGl())
                {
                    UiScene("aim line " + (c != null ? c.Id : ""), new V2(r.x + 12f, r.center.y), 0.5f, r, () =>
                    {
                        DrawAimLook(c != null ? Rank.AimLineIndex(c.Id) : 0, new V2(12f, 0f), new V2(1f, 0f), 92f, t, AimSampleColor, true);
                        DrawGenericPlayer(t, PwAcross);
                    });
                    EndUiGl();
                }
            }
            else if (kind == CosmeticKind.Cursor)
            {
                Ui.Pill(r, CrtStyle.PanelShade.WithAlpha(0.95f));
                if (BeginUiGl())
                {
                    DrawCursorSample(c != null ? Rank.CursorIndex(c.Id) : 0, new V2(r.center.x, r.center.y), t);
                    EndUiGl();
                }
            }
            else
            {
                Ui.Pill(r, CrtStyle.PanelShade.WithAlpha(0.95f));
                if (kind == CosmeticKind.Frame)
                    FrameOutline(new Rect(r.x + 12f, r.y + 7f, r.width - 24f, r.height - 14f), c != null ? (Rank.FrameColor(Rank.FrameIndex(c.Id))).ToColor() : CrtStyle.Corner.WithAlpha(0.8f));
                if (BeginUiGl())
                {
                    bool trail = kind == CosmeticKind.Trail;
                    UiScene(trail && c != null ? "trail " + c.Id : "cosmetic", new V2(r.center.x + (trail ? 10f : 0f), r.center.y), trail ? 0.45f : 0.5f, r, () =>
                    {
                        if (trail && c != null)
                            DrawTrailSample(Rank.TrailIndex(c.Id), 56f, t, 6f);
                        DrawGenericPlayer(t, trail ? (float?)PwAcross : null);
                    });
                    EndUiGl();
                }
            }
            if (!ok)
                Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(0.55f));
        }

        // --- The reward ladder --------------------------------------------------------------------------------------
        // Docs/Mockups/reward-ladder-next.html, look 1: the next reward pinned in a box on the left, the ladder as a vertical
        // rail on the right (rank shields on a line, rewards beside them, a gold "you" marker at your rank).

        /// One thing on the rail: a tier banner, a rank's node (its rewards), or the "you are here" marker.
        class LadderItem
        {
            public int Kind;  // 0 tier banner, 1 node, 2 you
            public int Rank, Tier;
            public int First, Count;  // for a node: its rows in Ladder()
            public float Y, H;
        }

        const float LadderRowH = 52f, LadderRowGap = 6f;

        static Color LadderKindColor(string kind)
        {
            switch (kind)
            {
                case "Frame": return CrtStyle.Gold;
                case "Trail": return new Color(0.44f, 0.85f, 1f);
                case "Background": return new Color(0.5f, 0.7f, 1f);
                case "Card background": return new Color(0.31f, 0.88f, 0.75f);
                case "Emote": return new Color(1f, 0.56f, 0.75f);
                case "Aim line": return new Color(1f, 0.48f, 0.36f);
                case "Name effect": return new Color(0.73f, 0.54f, 1f);
                default: return CrtStyle.Text;  // Title
            }
        }

        static string LadderKindIcon(string kind)
        {
            switch (kind)
            {
                case "Frame": return "ui_frame";
                case "Trail": return "ui_trail";
                case "Background": return "ui_scene";
                case "Card background": return "ui_card";
                case "Emote": return "ui_emote";
                case "Aim line": return "ui_aim";
                case "Cursor": return "ui_cursor";
                case "Name effect": return "ui_name";
                default: return "ui_trophy";
            }
        }

        static int LadderTierOf(int rank) => Rank.Tier(rank);

        void DrawLadderPanel(Profile p, float k)
        {
            OpenSectionPanel("REWARD LADDER", CrtStyle.Gold, "What each rank unlocks. Titles come with your tier.", k);
            int rank = p.RankNow;
            var rows = Ladder();  // RankUi.cs
            LadderRow next = null;
            foreach (var r in rows)
                if (r.Rank > rank) { next = r; break; }
            float t = Time.unscaledTime;
            float top = DrawerPanel.y + 112f, viewH = DrawerPanel.height - 128f;

            // Left: the next reward.
            var box = new Rect(DrawerPanel.x + 26f, top, 280f, Mathf.Min(viewH, 360f));
            Ui.Fill(box, CrtStyle.Gold.WithAlpha(0.05f));
            CrtKit.Frame(box, 1f, CrtStyle.Gold.WithAlpha(0.45f));
            if (next == null)
            {
                Ui.Label(new Rect(box.x + 16f, box.y + 16f, box.width - 32f, 18f), "ALL DONE", 11, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(box.x + 16f, box.y + 50f, box.width - 32f, 60f), "You've earned every reward.", 17, Color.white, TextAnchor.MiddleCenter, true, true);
            }
            else
            {
                var kc = LadderKindColor(next.Kind);
                Ui.Label(new Rect(box.x + 16f, box.y + 14f, box.width - 32f, 18f), "NEXT REWARD  ·  RANK " + next.Rank, 11, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                DrawRewardPreview(new Rect(box.x + 16f, box.y + 40f, box.width - 32f, 120f), next, t, false);
                DkTitle(new Rect(box.x + 12f, box.y + 170f, box.width - 24f, 34f), next.Name, 22, CrtStyle.Gold, TextAnchor.MiddleCenter);
                Ui.Icon(new Rect(box.center.x - Ui.TextWidth(next.Kind.ToUpper(), 11, true) / 2f - 20f, box.y + 210f, 14f, 14f), PixelArt.Get(LadderKindIcon(next.Kind)), kc);
                Ui.Label(new Rect(box.x + 12f, box.y + 208f, box.width - 24f, 18f), next.Kind.ToUpper(), 11, kc, TextAnchor.MiddleCenter, true);
                long have = p.Xp, from = Rank.XpAt(rank), to = Rank.XpAt(next.Rank);
                float frac = to > from ? Mathf.Clamp01((float)(have - from) / (to - from)) : 1f;
                BlockBar(new Rect(box.x + 16f, box.y + 242f, box.width - 32f, 12f), frac, CrtStyle.Gold, 24);
                Ui.Label(new Rect(box.x + 12f, box.y + 258f, box.width - 24f, 18f), Mathf.Max(0L, to - have).ToString("N0") + " XP to go", 12, CrtStyle.Muted, TextAnchor.MiddleCenter);
            }

            // Right: the rail, built as a list so it can be measured, scrolled and drawn from one place.
            float rx = box.xMax + 18f, rw = DrawerPanel.xMax - 22f - rx;
            var items = new System.Collections.Generic.List<LadderItem>();
            float y = 0f, youY = 0f;
            int lastTier = -1;
            bool youDone = false;
            for (int i = 0; i < rows.Count;)
            {
                int j = i;
                while (j < rows.Count && rows[j].Rank == rows[i].Rank) j++;
                int rk = rows[i].Rank, tier = LadderTierOf(rk);
                if (tier != lastTier)
                {
                    items.Add(new LadderItem { Kind = 0, Rank = rk, Tier = tier, Y = y, H = 34f });
                    y += 34f;
                    lastTier = tier;
                }
                if (!youDone && rk > rank)
                {
                    items.Add(new LadderItem { Kind = 2, Rank = rank, Y = y, H = 46f });
                    youY = y;
                    y += 46f;
                    youDone = true;
                }
                float h = 8f + (j - i) * (LadderRowH + LadderRowGap);
                items.Add(new LadderItem { Kind = 1, Rank = rk, First = i, Count = j - i, Y = y, H = h });
                y += h;
                i = j;
            }
            if (!youDone)
            {
                items.Add(new LadderItem { Kind = 2, Rank = rank, Y = y, H = 46f });
                youY = y;
                y += 46f;
            }
            float contentH = y + 8f;

            var view = new Rect(rx, top, rw, viewH);
            var ev = Event.current;
            if (ladderScroll < 0f)
                ladderScroll = youY - viewH * 0.4f;  // first look: your place on the ladder
            if (ev.type == EventType.ScrollWheel && view.Contains(ev.mousePosition))
            {
                ladderScroll += ev.delta.y * 30f;
                ev.Use();
            }
            ladderScroll = Mathf.Clamp(ladderScroll, 0f, Mathf.Max(0f, contentH - viewH));
            float cx = 26f;  // the shields' centre line, in the group
            GUI.BeginGroup(view);
            foreach (var it in items)
            {
                float iy = it.Y - ladderScroll;
                if (iy + it.H < 0f || iy > viewH)
                    continue;
                if (it.Kind == 0)
                {
                    var tc = RankLook.TierColor(it.Rank);
                    var at = Rank.TierStarts;
                    string range = it.Tier + 1 < at.Length ? "ranks " + Mathf.Max(1, at[it.Tier]) + " to " + (at[it.Tier + 1] - 1) : "rank " + at[it.Tier];
                    string head = (Rank.TierNames[it.Tier] + " tier").ToUpper() + "  ·  " + range;
                    Ui.Label(new Rect(cx + 40f, iy + 8f, rw - cx - 40f, 22f), head, 12, tc, TextAnchor.MiddleLeft, true);
                    float lx = cx + 40f + Ui.TextWidth(head, 12, true) + 12f;
                    for (int s = 0; s < 20 && lx + s * 14f < rw - 8f; s++)
                        Ui.Fill(new Rect(lx + s * 14f, iy + 19f, 14f, 1f), tc.WithAlpha(0.5f * (1f - s / 20f)));
                }
                else if (it.Kind == 2)
                {
                    Ui.Fill(new Rect(cx - 1.5f, iy, 3f, it.H), new Color(0.14f, 0.17f, 0.28f));
                    Ui.Capsule(new Rect(cx - 12f, iy + it.H / 2f - 12f, 24f, 24f), CrtStyle.Gold.WithAlpha(0.22f));
                    Ui.Capsule(new Rect(cx - 7f, iy + it.H / 2f - 7f, 14f, 14f), CrtStyle.Gold);
                    long have = p.Xp;
                    LadderRow nx = null;
                    foreach (var r in rows) if (r.Rank > rank) { nx = r; break; }
                    long from = Rank.XpAt(rank), to = nx != null ? Rank.XpAt(nx.Rank) : from + 1;
                    Ui.Label(new Rect(cx + 40f, iy + 4f, 260f, 16f), "YOU  ·  RANK " + rank, 12, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(rw - 270f, iy + 4f, 262f, 16f), nx != null ? Mathf.Max(0L, to - have).ToString("N0") + " XP to rank " + nx.Rank : "Every reward unlocked", 12, CrtStyle.Text, TextAnchor.MiddleRight);
                    BlockBar(new Rect(cx + 40f, iy + 24f, rw - cx - 48f, 10f), nx != null ? Mathf.Clamp01((float)(have - from) / (to - from)) : 1f, CrtStyle.Gold, 32);
                }
                else
                {
                    bool got = it.Rank <= rank;
                    var tc = RankLook.TierColor(it.Rank);
                    Ui.Fill(new Rect(cx - 1.5f, iy, 3f, it.H), got ? tc.WithAlpha(0.8f) : new Color(0.14f, 0.17f, 0.28f));
                    RankLook.Draw(new Rect(cx - 20f, iy + 8f, 40f, 40f), it.Rank, got ? 1f : 0.45f);
                    for (int n = 0; n < it.Count; n++)
                    {
                        var row = rows[it.First + n];
                        var rr = new Rect(cx + 40f, iy + 8f + n * (LadderRowH + LadderRowGap), rw - cx - 48f, LadderRowH);
                        bool isNext = row == next;
                        var kc = LadderKindColor(row.Kind);
                        Ui.Fill(rr, isNext ? CrtStyle.Gold.WithAlpha(0.09f) : CrtStyle.Ink.WithAlpha(got ? 0.05f : 0.025f));
                        if (isNext)
                            CrtKit.Frame(rr, 1f, CrtStyle.Gold.WithAlpha(0.7f));
                        Ui.Icon(new Rect(rr.x + 12f, rr.center.y - 11f, 22f, 22f), PixelArt.Get(LadderKindIcon(row.Kind)), got ? kc : kc.WithAlpha(0.4f));
                        // Two lines (Docs/Mockups/reward-ladder-text.html, A): the name gets the width, the kind sits under it.
                        float nameW = rr.width - 46f - 100f;
                        Ui.Label(new Rect(rr.x + 46f, rr.y + 5f, nameW, 24f), row.Name, 16, got ? Color.white : CrtStyle.Muted, TextAnchor.MiddleLeft, true);
                        Ui.Label(new Rect(rr.x + 46f, rr.y + 28f, nameW, 16f), row.Kind.ToUpper(), 10, got ? kc : kc.WithAlpha(0.6f), TextAnchor.MiddleLeft, true);
                        Ui.Label(new Rect(rr.xMax - 100f, rr.y, 88f, rr.height), got ? "Unlocked" : isNext ? "Next" : "Locked", 12, got ? CrtStyle.Good : isNext ? CrtStyle.Gold : CrtStyle.Muted, TextAnchor.MiddleRight, true);
                    }
                }
            }
            GUI.EndGroup();
            if (contentH > viewH)
                Ui.Label(new Rect(view.x, view.yMax + 2f, view.width, 14f), "SCROLL FOR MORE", 9, CrtStyle.Muted, TextAnchor.MiddleCenter, true);
        }

        // --- Drawing helpers ---------------------------------------------------------------------------------------

        /// GL (after UiModelAt, the figure at the origin): a trail flowing off to the left, as RankTrails.cs draws it in the arena.
        void DrawTrailSample(int kind, float len, float t, float amp)
        {
            if (kind == 0)
                return;
            string id = Rank.TrailId(kind);
            if (id == CycleId)
            {
                DrawCycleSample(len, amp);  // LightCycleTrail.cs
                return;
            }
            const int n = 18;
            V2 prev = V2.Zero;
            for (int i = 1; i <= n; i++)
            {
                float f = i / (float)n;
                var pt = new V2(-f * len, Mathf.Sin(f * 5f + t * 3f) * amp * f);
                TrailPiece(id, pt, prev, i, f, t, V2.Zero);
                prev = pt;
            }
        }

        /// What the Background slot's "none" row is: Deep Field, the default.
        int PreviousBackground() => DeepFieldBg;

        /// Equip a reward background by cosmetic id, or with "" go back to Deep Field.
        void SetRewardBackgroundEquipped(string id) => SetBackground(id != "" ? BackgroundIndexOfCosmetic(id) : DeepFieldBg);
    }
}
