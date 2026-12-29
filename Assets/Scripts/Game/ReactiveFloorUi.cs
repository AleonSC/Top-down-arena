using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Profile > Look > Reactive floor design (hidden while the 2D game is retired: `Flat2D`, Views/ViewMode.cs): the arena floor's pattern (FloorStylesLook.cs, FloorGridLook.cs) as the Hangar's
    /// last slot (ProfileHangar.cs). The scope shows the real floor code live: a player walking a loop over it and a kill's
    /// ripple every few seconds (`DrawFloorDemo`); a card per pattern under it (hover tries it on, click picks it), and in the
    /// sidebar Bending / Static and what it is. Local prefs ("floor_style", "floor_bend"), never synced; all are free.
    public partial class ArenaApp
    {
        const int FloorSection = 9;  // the Look tab's Reactive floor design slot (CosmeticSections' index)

        static readonly string[] FloorStyleNotes =
        {
            "Lines that bow round you like a stretched sheet",
            "Needles that swirl round you and comb outward",
            "Phosphor lines that lift and shake",
            "Plates that sink under you and flip",
            "Traces your footsteps send pulses along",
            "Tiles that light wherever you can see",
        };

        bool floorDemo;        // drawing the profile's preview: the floor code reads the walkers below instead of the game
        int floorDemoStyle;    // the pattern it draws
        readonly List<Ripple> floorDemoKeep = new List<Ripple>();

        /// The floor in `r`, drawn by the arena's own code at `zoom` with pattern `style` (its lines at alpha `ink`): one walker
        /// on a figure-eight (none with `walker` false) and a kill's ripple every 2.6 s. Call inside BeginUiGl.
        void DrawFloorDemo(Rect r, int style, float zoom, float t, Rgba col, bool walker, float ink)
        {
            float w = r.width / zoom, h = r.height / zoom;
            floorDemo = true;
            floorDemoStyle = style;
            floorDemoKeep.Clear();
            floorDemoKeep.AddRange(ripples);
            ripples.Clear();
            floorPulls.Clear();
            floorRigid.Clear();
            V2 me = V2.Zero;
            if (walker)
            {
                float a = t * 0.9f, ax = w * 0.3f, ay = h * 0.26f;
                me = new V2(w * 0.5f + Mathf.Sin(a) * ax, h * 0.5f + Mathf.Sin(2f * a) * ay);
                var vel = new V2(Mathf.Cos(a) * ax * 0.9f, Mathf.Cos(2f * a) * 2f * ay * 0.9f);
                floorPulls.Add(new FloorPull { Pos = me, Vel = vel, Col = col });
            }
            float rt = MathX.Fmod(t, 2.6f);
            if (rt < RippleLife)
                ripples.Add(new Ripple { Pos = new V2(w * (walker ? 0.82f : 0.5f), h * 0.5f), T = rt, Power = 0.9f });
            try
            {
                GatherFloorRigid();
                UiModelAt(new V2(r.x, r.y), zoom);
                UiClip(r);
                FillRect(0f, 0f, w, h, new Rgba(0.05f, 0.06f, 0.09f));
                DrawFloorGrid(V2.Zero, new V2(w, h), V2.Zero, new Rgba(1f, 1f, 1f).Mix(Ink, 0.75f).WithAlpha(ink));
                if (walker)
                {
                    UiModelAt(new V2(r.x, r.y) + me * zoom, zoom * 0.8f);
                    DrawGenericPlayer(t);  // (the floor itself stays flat: it only moves in Top-down)
                }
            }
            finally
            {
                ripples.Clear();
                ripples.AddRange(floorDemoKeep);
                floorPulls.Clear();
                floorRigid.Clear();
                floorDemo = false;
                floorFrame = -1;  // (the arena gathers its own again)
            }
        }

        /// The slot's page: the floor in the scope, the patterns under it, Bending / Static and the note in the sidebar.
        void DrawHangarFloor(Profile p, float t, bool calm)
        {
            var ev = Event.current;
            var m = ev.mousePosition;
            var acc = HbFrame(t, FloorSection);
            int n = FloorStyleNames.Length;
            var strip = HbStrip;
            const float gap = 8f;
            float cardW = (strip.width - (n - 1) * gap) / n;
            HbStripHead("PATTERNS", n, 0, n, calm);
            int hover = -1;
            for (int i = 0; i < n; i++)
                if (GUI.enabled && HgCardRect(strip, 0f, cardW, gap, i).Contains(m))
                    hover = i;
            int shown = hover >= 0 ? hover : floorStyle;
            var pcol = acc.ToRgba(1f);

            // The scope: the floor itself, live.
            LobbyKit.Heading(HbX2, HbTop, HbW2, "PREVIEW", hover >= 0 ? "TRYING ON" : "ON YOUR FLOOR", fxReduced, 14);
            var sc = HbScope;
            ModeScope(sc, "", "");
            if (BeginUiGl())
            {
                DrawFloorDemo(sc, shown, 1f, t, pcol, true, 0.07f);
                EndUiGl();
            }
            Ui.Fill(new Rect(sc.x, sc.yMax - 64f, sc.width, 64f), new Color(0.02f, 0.02f, 0.03f, 0.6f));
            HbScopeFinish(acc);
            Ui.Glitch(new Rect(sc.x, sc.yMax - 58f, sc.width, 34f), FloorStyleNames[shown], 24, Color.white, TextAnchor.MiddleCenter);
            LobbyKit.Spaced(new Rect(sc.x, sc.yMax - 24f, sc.width, 14f), FloorStyleNotes[shown].ToUpperInvariant(), 10, acc, TextAnchor.MiddleCenter, 2f);

            HbSlotList(p, t, FloorSection, acc);

            // The cards: each pattern live in its thumbnail.
            for (int i = 0; i < n; i++)
            {
                var r = HgCardRect(strip, 0f, cardW, gap, i);
                bool on = i == floorStyle;
                HbCard(r, true, on, i == hover, acc);
                var th = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, 58f);
                if (BeginUiGl())
                {
                    DrawFloorDemo(th, i, 0.6f, t + i * 0.7f, pcol, false, 0.14f);
                    EndUiGl();
                }
                CrtKit.Frame(th, 1f, CrtStyle.Ink.WithAlpha(0.3f));
                HbCardText(r, FloorStyleNames[i], true, on, i == hover, "", acc);
                if (!on && Ui.HitArea(r))
                {
                    floorStyle = i;
                    SaveFxSettings();
                }
            }

            // The sidebar: what's on, Bending / Static, what it is.
            float sy = HbTop;
            LobbyKit.Heading(HbSX, sy, HbSideW, CosmeticSections[FloorSection], null, fxReduced, 14);
            sy += 38f;
            HbRecord(sy, 0, "EQUIPPED", FloorStyleNames[floorStyle]);
            HbRecord(sy + 27f, 1, "UNLOCKED", n + " / " + n);
            sy += 54f + 14f;
            LobbyKit.Heading(HbSX, sy, HbSideW, "MOTION", null, fxReduced, 14);
            sy += 36f;
            float kw = (HbSideW - 8f) / 2f;
            if (DkKey(new Rect(HbSX, sy, kw, 32f), "BENDING", floorBend, calm, size: 13) && !floorBend)
            {
                floorBend = true;
                SaveFxSettings();
            }
            if (DkKey(new Rect(HbSX + kw + 8f, sy, kw, 32f), "STATIC", !floorBend, calm, size: 13) && floorBend)
            {
                floorBend = false;
                SaveFxSettings();
            }
            sy += 50f;
            LobbyKit.Heading(HbSX, sy, HbSideW, "ABOUT", null, fxReduced, 14);
            sy += 38f;
            string about = "The arena's floor. It reacts to the fight: it takes each player's colour near them, and kills, blasts and your Dodge send ripples through it. Static keeps its lines still. Only you see it.";
            if (!fxOn)
                about += "\n\nVisual effects are off (Settings), so the arena shows the plain grid.";
            Ui.Label(new Rect(HbSX, sy, HbSideW, 150f), about, 12, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
            LobbyGlowBox(HbPanel);
        }
    }
}
