using UnityEngine;

namespace Arena
{
    /// The 3D desk's way into the lobby and the lobby's background while the 3D DESK switch is on (owner, Nov 28): New run flies into
    /// the synthwave menu's sun (DrawDeskNewRunWipe, LobbyCrt.cs), and the lobby keeps that sun close up behind its boxes, alive with a
    /// digital pattern (DrawSunLobby): its stripes drifting down, rings of dashes turning both ways, circuit traces running out from
    /// the middle with pulses along them, a hexagon core and a ring of bars dancing to the music (MenuBeat.cs).
    /// Preview: any lobby shot (the switch is on by default), BEAT=<0-1> for the music; CRT=<s> shot.sh x lobby for the fly-in (0-1.2 s).
    public partial class ArenaApp
    {
        const float LobbyBoxAlpha = 0.68f;            // how opaque the lobby's boxes and the 3D menu's panels are (LobbyKit.WashAlpha)
        static readonly V2 SunAt = new V2(640f, 262f);  // the menu's sun (DeskMenu.cs DrawSynthScene)
        float crtSqCx = W / 2f, crtSqCy = H / 2f;      // where CanvasPx's squash or zoom is centred (WorldRenderer.cs)

        /// New run from the 3D desk's menu, e seconds in (to CrtGrowTo): the menu grows about the sun's middle, its panels and title
        /// flying past and fading, the sun filling the screen, a flash as you go through, and the sun's digital face settling in.
        void DrawDeskSunZoom(float e, float t)
        {
            float k = Seg(e, 0.05f, 1.05f);
            float zoom = 1f + 9f * k * k * k;
            float menuA = 1f - Seg(e, 0.55f, 1f);
            if (menuA > 0f)
            {
                var old = GUI.matrix;
                float sc = old.m00, tx = old.m03, ty = old.m13;
                GUI.matrix = Matrix4x4.TRS(new Vector3(tx + sc * SunAt.X * (1f - zoom), ty + sc * SunAt.Y * (1f - zoom), 0f), Quaternion.identity, new Vector3(sc * zoom, sc * zoom, 1f));
                crtSquashOn = true;
                crtSqX = crtSqY = zoom;
                crtSqCx = SunAt.X;
                crtSqCy = SunAt.Y;
                bool noHit = Ui.NoHit;
                Ui.NoHit = true;
                deskMenuNoModels = true;
                deskMenuClipY = 0f;
                WithAlpha(menuA, () => DrawDeskMenu(false));
                deskMenuNoModels = false;
                Ui.NoHit = noHit;
                crtSquashOn = false;
                crtSqX = crtSqY = 1f;
                crtSqCx = W / 2f;
                crtSqCy = H / 2f;
                GUI.matrix = old;
            }
            float sunA = Seg(e, 0.6f, 1.15f);
            if (sunA > 0f)
                DrawSunLobby(t, sunA);
            float flash = Seg(e, 0.7f, 0.85f) * (1f - Seg(e, 0.85f, 1.15f));  // going through the sun's face
            if (flash > 0f)
                Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.8f, 0.93f, 1f, 0.55f * flash));
        }

        /// The lobby's background with the 3D desk on: inside the sun, at alpha a.
        void DrawSunLobby(float t, float a)
        {
            if (Event.current.type != EventType.Repaint || a <= 0f)
                return;
            ReactTick(t);  // the music (MenuBeat.cs)
            bool still = fxReduced || !fxOn;
            var c = new V2(W / 2f, H / 2f + 40f);
            // the sky behind, then the sun's face: pale cyan at the top to the phosphor blue, its stripes drifting down
            for (int i = 0; i < 24; i++)
                Ui.Fill(new Rect(0f, i * 30f, W, 31f), Color.Lerp(new Color(0.01f, 0.02f, 0.07f), new Color(0.03f, 0.07f, 0.2f), i / 23f).WithAlpha(a));
            Ui.RadialGlow(new Rect(c.X - 900f, c.Y - 760f, 1800f, 1520f), new Color(0.45f, 0.75f, 1f, 0.35f * a));
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                float R = 700f, drift = still ? 0f : t * 18f;
                for (float y = 0f; y < H; y += 6f)
                {
                    float yy = y - c.Y;
                    if (Mathf.Abs(yy) >= R)
                        continue;
                    float u = (y + R - c.Y) / (2f * R);
                    float band = MathX.Fmod(y - drift, 48f);
                    if (u > 0.3f && band < 6f + u * 16f)
                        continue;  // the stripes, thicker toward the bottom
                    float hw = Mathf.Sqrt(R * R - yy * yy);
                    var col = Color.Lerp(new Color(0.55f, 0.82f, 1f), new Color(0.1f, 0.26f, 0.8f), u);
                    SetColor(col.ToRgba(0.24f * a));
                    Quad(new V2(c.X - hw, y), new V2(c.X + hw, y), new V2(c.X + hw, y + 6f), new V2(c.X - hw, y + 6f));
                }
                var ink = new Color(0.75f, 0.92f, 1f);
                // rings of dashes, turning both ways
                for (int ring = 0; ring < 5; ring++)
                {
                    float r = 150f + ring * 95f, spin = (still ? 0f : t) * (ring % 2 == 0 ? 0.12f : -0.08f) * (1f + ring * 0.2f);
                    int dashes = 24 + ring * 12;
                    for (int d = 0; d < dashes; d++)
                    {
                        if ((d + ring) % 4 == 3)
                            continue;
                        float a0 = spin + d * MathX.Tau / dashes;
                        Arc(c, r, ring == 0 ? 3f : 2f, ink.ToRgba((0.32f - ring * 0.04f) * a), 6, a0, MathX.Tau / dashes * 0.6f);
                    }
                }
                // circuit traces out from the middle: a run out, a step round, a run out, a node; a pulse rides each one
                for (int i = 0; i < 16; i++)
                {
                    float ang = i * MathX.Tau / 16f + 0.1f, turn = (i % 2 == 0 ? 0.09f : -0.09f);
                    V2 p0 = c + V2.FromAngle(ang) * 120f, p1 = c + V2.FromAngle(ang) * (260f + (i % 3) * 40f);
                    V2 p2 = c + V2.FromAngle(ang + turn) * (260f + (i % 3) * 40f), p3 = c + V2.FromAngle(ang + turn) * (520f + (i % 4) * 50f);
                    var line = ink.ToRgba(0.18f * a);
                    Line(p0, p1, 1.5f, line);
                    Line(p1, p2, 1.5f, line);
                    Line(p2, p3, 1.5f, line);
                    FillRect(p3.X - 4f, p3.Y - 4f, 8f, 8f, ink.ToRgba(0.4f * a));
                    if (!still)
                    {
                        float u = MathX.Fmod(t * 0.35f + i * 0.37f, 1f);  // the pulse, along the three runs
                        float l1 = (p1 - p0).Length, l2 = (p2 - p1).Length, l3 = (p3 - p2).Length, s = u * (l1 + l2 + l3);
                        V2 at = s < l1 ? p0 + (p1 - p0) * (s / l1) : s < l1 + l2 ? p1 + (p2 - p1) * ((s - l1) / l2) : p2 + (p3 - p2) * ((s - l1 - l2) / l3);
                        Circle(at, 7f, new Rgba(0.7f, 0.9f, 1f, 0.18f * a), 12);
                        Circle(at, 2.6f, new Rgba(1f, 1f, 1f, 0.85f * a), 8);
                    }
                }
                // the core: a hexagon breathing with the beat, and a ring of bars dancing to the music
                float beat = BeatPulse;
                var hex = new V2[6];
                for (int i = 0; i < 6; i++)
                    hex[i] = c + V2.FromAngle(i * MathX.Tau / 6f + (still ? 0f : t * 0.2f)) * (70f + 10f * beat);
                for (int i = 0; i < 6; i++)
                {
                    Line(hex[i], hex[(i + 1) % 6], 8f, ink.ToRgba(0.12f * a));
                    Line(hex[i], hex[(i + 1) % 6], 2.5f, ink.ToRgba(0.8f * a));
                }
                for (int i = 0; i < 48; i++)
                {
                    int band = i < 24 ? i : 47 - i;  // mirrored: the bass at the top and bottom
                    float v = Mathf.Max(0.06f, Mathf.Clamp01(BeatBand(band) * 2f)), ang = -MathX.Pi / 2f + i * MathX.Tau / 48f;
                    V2 d = V2.FromAngle(ang);
                    Line(c + d * 96f, c + d * (98f + 46f * v), 4f, ink.ToRgba((0.3f + 0.5f * v) * a));
                }
                EndUiGl();
            }
            // dimmed, so the lobby's boxes read over it
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.005f, 0.01f, 0.03f, 0.38f * a));
        }
    }
}
