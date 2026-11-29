using UnityEngine;

namespace Arena
{
    /// The 3D desk's way into the lobby and the lobby's background while the 3D DESK switch is on (owner, Nov 28): New run tips the
    /// synthwave menu's camera down until it looks straight down at its neon grid (DrawDeskGridDive, from DrawDeskNewRunWipe in
    /// LobbyCrt.cs): the sun, the mountains and the sky slide up and away and the panels fade, and the lobby sits over that grid seen
    /// from above (DrawGridLobby), scrolling slowly, with pulses running along its lines, crossings flaring and a beat ripple from
    /// the middle (MenuBeat.cs). Its boxes are see-through (LobbyBoxAlpha, LobbyKit.WashAlpha).
    /// Preview: any lobby shot (the switch is on by default), BEAT=<0-1>; CRT=<s> shot.sh x lobby for the dive (0 to 1.2 s).
    public partial class ArenaApp
    {
        const float LobbyBoxAlpha = 0.88f;  // how opaque the lobby's boxes are (LobbyKit.WashAlpha)
        const float DeskPanelAlpha = 0.80f;  // how opaque the 3D menu's panels are (LobbyKit.WashAlpha)
        const float GridFocal = 620f, GridCamH = 1f, GridStep = 0.16f, GridHorizon = 360f;

        /// A point on the grid's ground (x across, z ahead) seen from a camera GridCamH above it, tipped down by pitch (0: at the horizon,
        /// as the menu's floor; pi/2: straight down). False when it's behind the camera.
        static bool GridProject(float x, float z, float pitch, out V2 p)
        {
            float sp = Mathf.Sin(pitch), cp = Mathf.Cos(pitch);
            float d = GridCamH * sp + z * cp, vy = -GridCamH * cp + z * sp;
            p = new V2(W / 2f + GridFocal * x / Mathf.Max(d, 0.02f), GridHorizon - GridFocal * vy / Mathf.Max(d, 0.02f));
            return d > 0.02f;
        }

        /// Where on screen the camera's centre looks: the horizon line at pitch 0, sliding up out of sight as it tips down.
        static float GridHorizonY(float pitch) => GridHorizon - GridFocal * Mathf.Tan(Mathf.Min(pitch, 1.45f));

        /// GL: the neon grid at pitch, its rows scrolling toward you (scroll in grid steps), cut to the ground in front of the camera.
        /// Rows reach as wide as the view at their distance; rows bunched toward the horizon are skipped, and both fade with distance.
        void DrawGridAt(float pitch, float scroll, Rgba col, float t)
        {
            float k = pitch / (MathX.Pi / 2f);
            float zFar = Mathf.Lerp(30f, 1.4f, k), zNear = -1.4f;  // (cut to what's in front of the camera, zClip: no rows popping in as it tips)
            float xMax = Mathf.Lerp(14f, 2.4f, k);
            float sp = Mathf.Sin(pitch), cp = Mathf.Cos(pitch);
            float zClip = cp > 1e-3f ? Mathf.Max(zNear, (0.05f - GridCamH * sp) / cp) : zNear;  // nearer than this is behind the camera
            float off = MathX.Fmod(scroll, 1f) * GridStep, lastY = 1e9f;
            for (float z = Mathf.Ceil(zNear / GridStep) * GridStep - off; z < zFar; z += GridStep)
            {
                if (z < zClip)
                    continue;
                float half = Mathf.Min(xMax, Mathf.Max(2.4f, Mathf.Abs(z) * 1.2f + 1f));
                if (!GridProject(-half, z, pitch, out var a) || !GridProject(half, z, pitch, out var b))
                    continue;
                if (Mathf.Abs(a.Y - lastY) < 5f)
                    continue;  // rows bunched up toward the horizon
                lastY = a.Y;
                float fade = Mathf.Clamp01(1.15f - Mathf.Abs(z) / zFar) * FarEdge(z, zFar, k);
                Line(a, b, 1.4f, col.WithAlpha(col.A * fade));
            }
            for (float x = -Mathf.Floor(xMax / GridStep) * GridStep; x <= xMax + 0.001f; x += GridStep)
            {
                float side = Mathf.Lerp(1f, Mathf.Clamp01((xMax - Mathf.Abs(x)) / (2f * GridStep)), k);  // tipping, the outer columns fade out instead of popping off
                if (side <= 0f)
                    continue;
                const int pieces = 3;  // (straight on screen; in pieces only so it fades with distance)
                float z0All = Mathf.Max(zClip, Mathf.Abs(x) / 1.2f - 1f);  // a column starts where the view is wide enough to hold it
                if (z0All >= zFar)
                    continue;
                for (int i = 0; i < pieces; i++)
                {
                    float z0 = Mathf.Lerp(z0All, zFar, i / (float)pieces), z1 = Mathf.Lerp(z0All, zFar, (i + 1) / (float)pieces);
                    if (!GridProject(x, z0, pitch, out var a) || !GridProject(x, z1, pitch, out var b))
                        continue;
                    float fade = Mathf.Clamp01(1.15f - Mathf.Abs(z0 + z1) / 2f / zFar) * side;
                    Line(a, b, 1.4f, col.WithAlpha(col.A * fade));
                }
            }
        }

        /// Tipping (k above 0), rows fade out toward the far end instead of popping in and out there as they scroll and zFar shrinks.
        static float FarEdge(float z, float zFar, float k) => k <= 0f ? 1f : Mathf.Lerp(1f, Mathf.Clamp01((zFar - Mathf.Abs(z)) / (0.15f * zFar)), k);

        /// New run from the 3D desk's menu, e seconds in (to CrtGrowTo): the camera tips down to look straight at the grid. The sky,
        /// sun, equalizer and mountains slide up and away with the horizon, the title and panels fade, and the grid is left below.
        void DrawDeskGridDive(float e, float t)
        {
            float k = Seg(e, 0.05f, 1f);  // (straight down by 1 s, so the lobby's grid fades in over the same grid, not one at another angle)
            float pitch = (MathX.Pi / 2f) * k * k * (3f - 2f * k);
            Color ink = CrtStyle.Ink, neon = new Color(0.32f, 0.78f, 1f);
            var full = new Rect(0f, 0f, W, H);
            Ui.Fill(full, new Color(0.01f, 0.015f, 0.045f));
            // the sky and everything on it, riding up with the horizon
            float dy = GridHorizonY(pitch) - GridHorizon;
            if (dy > -H)
            {
                var old = GUI.matrix;
                float sc = old.m00;
                GUI.matrix = Matrix4x4.TRS(new Vector3(old.m03, old.m13 + sc * dy, 0f), Quaternion.identity, new Vector3(sc, sc, 1f));
                var oldShift = uiShift;
                uiShift = new V2(oldShift.X, oldShift.Y + dy);
                DrawSynthScene(t, true, neon, ink, false);
                uiShift = oldShift;
                GUI.matrix = old;
                Ui.Fill(new Rect(0f, Mathf.Max(0f, GridHorizon + dy), W, H), new Color(0.01f, 0.015f, 0.045f));  // the ground under the new horizon
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DrawGridAt(pitch, fxReduced ? 0f : t * 0.6f, Rg(neon, 0.5f + 0.1f * k), t);
                EndUiGl();
            }
            // the title and panels, fading and dropping as the camera leaves them
            float menuA = 1f - Seg(e, 0.05f, 0.45f);
            if (menuA > 0f)
            {
                var old = GUI.matrix;
                float drop = 60f * Seg(e, 0.05f, 0.45f);
                GUI.matrix = Matrix4x4.TRS(new Vector3(old.m03, old.m13 + old.m00 * drop, 0f), Quaternion.identity, new Vector3(old.m00, old.m00, 1f));
                var oldShift = uiShift;
                uiShift = new V2(oldShift.X, oldShift.Y + drop);
                bool noHit = Ui.NoHit;
                Ui.NoHit = true;
                deskMenuNoScene = true;  // (and no glass: the lobby's stays on over the whole dive, LobbyCrt.cs)
                deskMenuNoModels = true;
                deskMenuClipY = 0f;
                WithAlpha(menuA, () => DrawDeskMenu(false));
                deskMenuNoScene = false;
                deskMenuNoModels = false;
                Ui.NoHit = noHit;
                uiShift = oldShift;
                GUI.matrix = old;
            }
            // settling into the lobby's own background
            float lobbyA = Seg(e, 0.95f, 1.18f);
            if (lobbyA > 0f)
                DrawGridLobby(t, lobbyA);
        }

        /// The lobby's background with the 3D desk on: the grid from straight above, at alpha a.
        void DrawGridLobby(float t, float a)
        {
            if (Event.current.type != EventType.Repaint || a <= 0f)
                return;
            ReactTick(t);  // the music (MenuBeat.cs)
            bool still = fxReduced || !fxOn;
            var neon = new Color(0.32f, 0.78f, 1f);
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.01f, 0.015f, 0.045f, a));
            Ui.RadialGlow(new Rect(-160f, -200f, W + 320f, H + 400f), new Color(0.1f, 0.3f, 0.8f, 0.22f * a));
            float beat = BeatPulse;
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                float pitch = MathX.Pi / 2f, scroll = still ? 0f : t * 0.6f;
                DrawGridAt(pitch, scroll, Rg(neon, 0.42f * a), t);
                // the cell size on screen from above, and the grid's scroll there
                float cell = GridFocal * GridStep / GridCamH, sy = MathX.Fmod(scroll, 1f) * cell;
                int cols = Mathf.CeilToInt(W / cell) + 2, rows = Mathf.CeilToInt(H / cell) + 2;
                float x0 = W / 2f - Mathf.Floor(W / 2f / cell) * cell - cell, y0 = GridHorizon - Mathf.Floor(GridHorizon / cell) * cell - cell + sy;
                // pulses running along the lines, each a bright head and a fading tail
                for (int i = 0; i < 26; i++)
                {
                    bool across = i % 2 == 0;
                    float speed = 0.35f + Hash(i * 7 + 1) * 0.5f, u = MathX.Fmod((still ? 0.3f : t) * speed + Hash(i * 13 + 2), 1f);
                    float len = across ? W + 2f * cell : H + 2f * cell, head = u * len;
                    int lane = Mathf.FloorToInt(Hash(i * 17 + 3) * (across ? rows : cols));
                    for (int s = 0; s < 8; s++)
                    {
                        float p0 = head - s * 14f, p1 = head - (s + 1) * 14f;
                        var c = new Rgba(0.75f, 0.94f, 1f, (0.75f - s * 0.09f) * a);
                        if (across)
                            Line(new V2(p1 - cell, y0 + lane * cell), new V2(p0 - cell, y0 + lane * cell), 2.4f, c);
                        else
                            Line(new V2(x0 + lane * cell, p1 - cell), new V2(x0 + lane * cell, p0 - cell), 2.4f, c);
                    }
                    var at = across ? new V2(head - cell, y0 + lane * cell) : new V2(x0 + lane * cell, head - cell);
                    Circle(at, 7f, new Rgba(0.6f, 0.88f, 1f, 0.2f * a), 12);
                }
                // crossings flaring now and then (more on the beat)
                for (int i = 0; i < 18; i++)
                {
                    float ph = MathX.Fmod((still ? 0.5f : t) * (0.3f + Hash(i * 5) * 0.4f) + Hash(i * 11 + 4), 1f);
                    float glow = Mathf.Max(0f, 1f - ph * 4f) + beat * 0.5f * Hash(i * 3 + 9);
                    if (glow <= 0.02f)
                        continue;
                    var at = new V2(x0 + Mathf.Floor(Hash(i * 19 + 6) * cols) * cell, y0 + Mathf.Floor(Hash(i * 23 + 7) * rows) * cell);
                    Circle(at, 10f + 8f * glow, new Rgba(0.45f, 0.8f, 1f, 0.16f * glow * a), 16);
                    FillRect(at.X - 3f, at.Y - 3f, 6f, 6f, new Rgba(0.85f, 0.97f, 1f, 0.8f * Mathf.Min(1f, glow) * a));
                }
                // a ripple from the middle on each beat
                if (beat > 0.05f)
                    Arc(new V2(W / 2f, H / 2f), 120f + (1f - beat) * 360f, 3f, new Rgba(0.6f, 0.88f, 1f, 0.35f * beat * a), 64);
                EndUiGl();
            }
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.005f, 0.01f, 0.03f, 0.3f * a));  // dimmed, so the lobby's boxes read over it
        }
    }
}
