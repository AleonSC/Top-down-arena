using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Menu previews through the 3D view's camera (Docs/Views.md): with the 3D view chosen (`PwOn`), a menu's live figure (the party
    /// cards, a boss in the Game Mode list, the loadout's stage...) stands up as it does in a run. `UiScene` draws a small scene round
    /// (0, 0) on the UI canvas either way: Top-down flat, 3D through a camera of its own (`PwShot`).
    ///   the game   the scene is drawn into a picture of its own (`PwPane`) by the graphics card, before the next frame's world
    ///              (`PwDrawPanes`, OnPostRender: meshes drawn inside OnGUI don't show), and OnGUI lays that picture on the menu.
    ///   otherwise  (no shaders: the preview tools; an error) straight into the menu, triangle by triangle, cut to its box.
    /// The run's own camera is put back after each (`PwOpen` .. `PwClose`), so aiming and labels in a paused run don't notice.
    public partial class ArenaApp
    {
        /// A preview's camera: what it looks at, from where, and where that lands on the UI canvas.
        struct PwShot
        {
            public V2 At, On;                // the arena point in the middle; the canvas point it lands on
            public float Up, Tilt, Turn;     // how high over the floor it looks; degrees from straight down; turned round clockwise, radians
            public float Zoom;               // canvas units a unit of the arena takes
            public float Still;              // its figure keeps still (1), or looks from side to side (0) (PreviewTurn.cs, which turns it)
        }

        /// One preview's picture, kept while its menu shows it.
        class PwPane
        {
            public RenderTexture Tex;
            public System.Action Draw;
            public PwShot Shot;
            public Rect Box;            // on the canvas
            public int Asked = -1, Drawn = -1, Salt, Bad;  // (Bad: how often in a row its scene failed to draw)
            public bool Wanted;
        }

        const float PwTiltFigure = 66f, PwTiltStage = 54f;  // a lone figure from lower down than the stage
        const int PwFirstsAFrame = 4;    // new pictures a frame: a menu's worth of them comes in over a few
        const float PwSmall = 60f;       // a box this high or less (a list's portraits) is only drawn again every PwSmallEvery frames, in turns
        const int PwSmallEvery = 4;
        const int PwBadMost = 3;         // a scene that failed this often in a row is drawn straight into its menu, which knows what to do about it
        const int PwKeepFrames = 90;     // a picture not shown for this long is let go
        const int PwMeasureSalt = -1;    // a figure being measured (PwMeasure): not the one in a run with the same id
        const int PwSalt = 16777259;      // between two previews' figure keys (MsAgain: the same figure twice on a screen isn't the same picture)

        readonly Dictionary<string, PwPane> pwPanes = new Dictionary<string, PwPane>();
        readonly Dictionary<string, int> pwTimes = new Dictionary<string, int>();  // how often a key was asked for this frame
        readonly List<string> pwGone = new List<string>();
        int pwFrame = -1, pwSalts, pwOrder;  // (pwOrder: how many turntables this frame so far, PreviewTurn.cs)
        bool pwBroken;                   // no shader for pictures here: straight into the menu
        Material pwMat;

        // The preview being drawn (PwOpen .. PwClose):
        bool pwCuts;                     // cut to pwCut and faded by pwFade (straight into the menu; a picture ends at its edges by itself)
        Rect pwCut;                      // in screen pixels, y up
        float pwFade = 1f;
        int pwSalt;                      // added to its figures' keys
        int juiceSalt;                   // the preview whose game the effects run with (UpdateJuice); 0: the run
        bool PwLone => pwSalt != 0 && pwSalt != juiceSalt;  // a figure by itself in a menu, not a game being played (the loadout's stage, Practice), where everyone moves as in a run
        float? pwHeld;                   // the way its enemy is held facing, whatever it would face by itself (PwDrawEnemy)
        float pwRim;                     // over 0: only its shape, in pwRimIn with a rim this wide in pwRimLit (a boss you haven't met: ModeTabKit.cs)
        Color pwRimLit, pwRimIn;
        bool pwMeasures;                 // only collected, to see how big it is (PwMeasure, PreviewFigures.cs): not for the graphics card

        struct PwKept
        {
            public Vector3 Cam, Fwd, Right, Up;
            public float Cx, Cy, Focal, CamAng, Alpha, ShakeX, ShakeY, Zoom, Scale;
            public bool Ready, Eye, Clip, CamZoom, Level, Xray;
            public V2 Shift;
            public ViewMode View;
        }
        PwKept pwWas;

        /// Menu previews stand up: the 3D view is the player's choice.
        bool PwOn
        {
            get
            {
                ViewLoad();
                return viewWant == ViewMode.ThreeD;
            }
        }

        /// A small scene with a figure in it, drawn round (0, 0): that point lands on `on` (UI canvas), `zoom` canvas units to one of the
        /// arena's; in 3D inside `box`, a figure's middle there. `key`: which scene it is (one picture for it from frame to frame).
        /// `turns`: on a turntable, round the middle of its box (PreviewTurn.cs). Between BeginUiGl and EndUiGl.
        void UiScene(string key, V2 on, float zoom, Rect box, System.Action draw, bool turns = false)
        {
            if (PwOn)
            {
                var shot = new PwShot { On = on, Zoom = zoom, Up = PwHeroUp, Tilt = PwTiltFigure };
                PwShow(key, turns ? PwOnTable(PwAbout(shot, box.center.x), key, 0, box) : shot, box, draw);
                return;
            }
            UiModelAt(on, zoom);
            draw();
        }

        /// A scene through a camera of its own, inside `box` on the UI canvas. Between BeginUiGl and EndUiGl.
        void PwShow(string key, PwShot shot, Rect box, System.Action draw)
        {
            var p = PwPaneOf(key);
            bool picture = PwPictures() && p.Bad < PwBadMost;
            if (picture)
            {
                p.Draw = draw;
                p.Shot = shot;
                p.Box = box;
                p.Wanted = true;
                if (p.Tex == null || p.Drawn < 0)
                    return;  // (its first picture comes before the next frame)
            }
            if (pwRim > 0f)
            {
                Gl.Silhouette = pwRimLit;
                foreach (var d in RimSides)
                    PwPut(p, picture, shot, box, draw, d * pwRim);
                Gl.Silhouette = pwRimIn;
            }
            PwPut(p, picture, shot, box, draw, V2.Zero);
            if (pwRim > 0f)
                Gl.Silhouette = null;
        }

        /// Onto the menu, `off` from its place: its picture, or the scene itself.
        void PwPut(PwPane p, bool picture, PwShot shot, Rect box, System.Action draw, V2 off)
        {
            box.x += off.X; box.y += off.Y;
            shot.On += off;
            if (picture)
                PwLay(p.Tex, box);
            else
                PwStraight(p.Salt, shot, box, draw);
        }

        /// The preview `key` is asked for: its picture's place (the second time in a frame: another one's).
        PwPane PwPaneOf(string key)
        {
            PwNewFrame();
            pwTimes.TryGetValue(key, out int times);
            pwTimes[key] = times + 1;
            if (times > 0)
                key += "#" + times;
            if (!pwPanes.TryGetValue(key, out var p))
                pwPanes[key] = p = new PwPane { Salt = ++pwSalts };
            p.Asked = Time.frameCount;
            return p;
        }

        /// The first preview asked for in a frame: forget how often each was asked for, and let the pictures nobody asks for go.
        void PwNewFrame()
        {
            int now = Time.frameCount;
            if (now == pwFrame)
                return;
            pwFrame = now;
            pwTimes.Clear();
            pwTableTimes.Clear();
            pwOrder = 0;
            pwGone.Clear();
            foreach (var q in pwPanes)
                if (now - q.Value.Asked > PwKeepFrames)
                    pwGone.Add(q.Key);
            foreach (var g in pwGone)
                PwDrop(g);
        }

        void PwDrop(string key)
        {
            var p = pwPanes[key];
            pwPanes.Remove(key);
            if (p.Tex != null)
                Destroy(p.Tex);
        }

        /// Whether previews can be drawn as pictures.
        bool PwPictures()
        {
            if (pwBroken || !Gl.Batched)
                return false;
            if (pwMat != null)
                return true;
            var shader = Resources.Load<Shader>("Shaders/Pane");
            if (shader == null || !shader.isSupported)
            {
                pwBroken = true;
                return false;
            }
            pwMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        /// The pictures the menus asked for last frame, drawn (OnPostRender, before anything else).
        void PwDrawPanes()
        {
            if (pwPanes.Count == 0)
                return;
            int firsts = 0;
            var screen = RenderTexture.active;
            foreach (var q in pwPanes)
            {
                var p = q.Value;
                if (!p.Wanted || p.Drawn < 0 && ++firsts > PwFirstsAFrame)
                    continue;
                if (p.Drawn >= 0 && p.Box.height <= PwSmall && (Time.frameCount + p.Salt) % PwSmallEvery != 0)
                    continue;
                p.Wanted = false;
                try
                {
                    PwDrawPane(p);
                }
                catch (System.Exception e)
                {
                    if (p.Bad++ == 0)  // (once may be a run that just ended under its menu)
                        Debug.LogException(e);
                }
                finally
                {
                    RenderTexture.active = screen;
                }
            }
        }

        void PwDrawPane(PwPane p)
        {
            // The box in screen pixels (y up): the picture is that part of the screen.
            float x0 = Mathf.Floor(offX + p.Box.x * scale), x1 = Mathf.Ceil(offX + p.Box.xMax * scale);
            float y1 = Mathf.Ceil(UnityEngine.Screen.height - (offY + p.Box.y * scale)), y0 = Mathf.Floor(UnityEngine.Screen.height - (offY + p.Box.yMax * scale));
            int w = Mathf.Clamp((int)(x1 - x0), 2, 4096), h = Mathf.Clamp((int)(y1 - y0), 2, 4096);
            if (p.Tex != null && (p.Tex.width != w || p.Tex.height != h))
            {
                Destroy(p.Tex);
                p.Tex = null;
            }
            if (p.Tex == null)
                p.Tex = new RenderTexture(w, h, 24)
                {
                    antiAliasing = Mathf.Max(4, QualitySettings.antiAliasing), filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
                };
            RenderTexture.active = p.Tex;
            GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
            Gl.Use(glMaterial);
            GL.PushMatrix();
            GL.LoadPixelMatrix(x0, x0 + w, y0, y0 + h);
            Gl.Begin();
            try
            {
                drawScale = scale;
                var on = new Vector2(offX + p.Shot.On.X * scale, UnityEngine.Screen.height - (offY + p.Shot.On.Y * scale));
                PwOpen(p.Shot, on, p.Salt);
                try
                {
                    p.Draw();
                    p.Drawn = Time.frameCount;
                    p.Bad = 0;
                }
                finally
                {
                    PwClose();
                }
            }
            finally
            {
                Gl.End();
                GL.PopMatrix();
            }
        }

        /// A picture onto the menu, at its box: cut and faded as the menu's other models are, or its shape alone (Gl.Silhouette).
        void PwLay(RenderTexture tex, Rect box)
        {
            Rect r = box;
            if (glClipOn)
            {
                float cx = Mathf.Max(r.x, glClip.x), cy = Mathf.Max(r.y, glClip.y);
                r = new Rect(cx, cy, Mathf.Min(r.xMax, glClip.xMax) - cx, Mathf.Min(r.yMax, glClip.yMax) - cy);
                if (r.width <= 0f || r.height <= 0f)
                    return;
            }
            float u0 = (r.x - box.x) / box.width, u1 = (r.xMax - box.x) / box.width, v1 = 1f - (r.y - box.y) / box.height, v0 = 1f - (r.yMax - box.y) / box.height;
            Vector3 a = CanvasPx(new V2(r.x, r.y)), b = CanvasPx(new V2(r.xMax, r.y)), c = CanvasPx(new V2(r.xMax, r.yMax)), d = CanvasPx(new V2(r.x, r.yMax));
            Gl.End();
            pwMat.SetTexture("_MainTex", tex);
            pwMat.SetVector("_Shape", Gl.Silhouette is Color s ? new Vector4(s.r, s.g, s.b, s.a) : default(Vector4));
            Gl.Use(pwMat);
            GL.Begin(GL.TRIANGLES);
            GL.Color(new Color(1f, 1f, 1f, glAlpha));
            GL.TexCoord2(u0, v1); GL.Vertex(a);
            GL.TexCoord2(u1, v1); GL.Vertex(b);
            GL.TexCoord2(u1, v0); GL.Vertex(c);
            GL.TexCoord2(u0, v1); GL.Vertex(a);
            GL.TexCoord2(u1, v0); GL.Vertex(c);
            GL.TexCoord2(u0, v0); GL.Vertex(d);
            GL.End();
            Gl.Use(glMaterial);
            Gl.Begin();
        }

        /// A scene drawn into the menu itself, cut to its box.
        void PwStraight(int salt, PwShot shot, Rect box, System.Action draw)
        {
            Rect cut = box;
            if (glClipOn)
            {
                float cx = Mathf.Max(cut.x, glClip.x), cy = Mathf.Max(cut.y, glClip.y);
                cut = new Rect(cx, cy, Mathf.Min(cut.xMax, glClip.xMax) - cx, Mathf.Min(cut.yMax, glClip.yMax) - cy);
                if (cut.width <= 0f || cut.height <= 0f)
                    return;
            }
            Vector3 on = CanvasPx(shot.On), lo = CanvasPx(new V2(cut.x, cut.yMax)), hi = CanvasPx(new V2(cut.xMax, cut.y));
            pwCut = new Rect(lo.x, lo.y, hi.x - lo.x, hi.y - lo.y);
            pwCuts = true;
            pwFade = glAlpha;
            PwOpen(shot, new Vector2(on.x, on.y), salt);
            try
            {
                draw();
            }
            finally
            {
                PwClose();
                pwCuts = false;
                pwFade = 1f;
            }
        }

        /// From here the arena's drawing goes through a preview's camera, `on` its middle in screen pixels (y up).
        void PwOpen(PwShot s, Vector2 on, int salt)
        {
            pwWas = new PwKept
            {
                Cam = pvCam, Fwd = pvFwd, Right = pvRight, Up = pvUp, Cx = pvCx, Cy = pvCy, Focal = pvFocal, Ready = pvCamReady, Eye = pvEye, Xray = pvXray,
                CamAng = camAng, Alpha = glAlpha, ShakeX = shakeX, ShakeY = shakeY, Zoom = glZoom, Shift = glShift, Clip = glClipOn, CamZoom = camZoomOn, Level = levelOn,
                View = viewNow, Scale = drawScale,
            };
            pwSalt = unchecked(salt * PwSalt);
            camAng = s.Turn;
            pwStill = s.Still;
            glAlpha = 1f;
            glClipOn = camZoomOn = levelOn = false;
            shakeX = shakeY = 0f;
            viewNow = ViewMode.ThreeD;
            PwAim(s, on);
        }

        /// The camera for a shot: as the 3D view's (TdBeginWorld), from as far back as makes its middle the size asked for (`focal`: of the
        /// lens, and `zoom` a unit of the arena, in the same pixels).
        static void PwCam(PwShot s, float focal, float zoom, out Vector3 cam, out Vector3 fwd, out Vector3 right, out Vector3 up)
        {
            float pitch = -(90f - s.Tilt) * Mathf.Deg2Rad, cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch), c = Mathf.Cos(s.Turn), n = Mathf.Sin(s.Turn);
            V2 f = new V2(-n, -c), r = new V2(c, -n);  // up and right on the screen (UnrotateView)
            fwd = new Vector3(f.X * cp, f.Y * cp, sp);
            right = new Vector3(r.X, r.Y, 0f);
            up = new Vector3(-f.X * sp, -f.Y * sp, cp);
            cam = new Vector3(s.At.X, s.At.Y, s.Up) - fwd * (focal / Mathf.Max(0.01f, zoom));
        }

        static float PwLens(float high) => high / 2f / Mathf.Tan(TdFov * 0.5f * Mathf.Deg2Rad);

        void PwAim(PwShot s, Vector2 on)
        {
            float focal = PwLens(UnityEngine.Screen.height), zoom = s.Zoom * drawScale, d = focal / Mathf.Max(0.01f, zoom);
            PwCam(s, focal, zoom, out var cam, out var fwd, out var right, out var up);
            PvBegin(cam, fwd, right, up, TdFov, false, d * 3f, d * 3f);
            pvCx = on.x;
            pvCy = on.y;
            if (pwMeasures)
                pvGpu = gmPose = false;
        }

        /// Where a point of a preview's scene (`z` over its floor) shows on the UI canvas.
        static V2 PwToUi(PwShot s, V2 p, float z)
        {
            float focal = PwLens(H);
            PwCam(s, focal, s.Zoom, out var cam, out var fwd, out var right, out var up);
            var v = new Vector3(p.X, p.Y, z) - cam;
            float k = focal / Mathf.Max(1f, Vector3.Dot(v, fwd));
            return s.On + new V2(Vector3.Dot(v, right) * k, -Vector3.Dot(v, up) * k);
        }

        /// The point of its scene, `z` over the floor, that shows at `ui` on the canvas.
        static V2 PwToFloor(PwShot s, V2 ui, float z)
        {
            float focal = PwLens(H);
            PwCam(s, focal, s.Zoom, out var cam, out var fwd, out var right, out var up);
            var ray = right * (ui.X - s.On.X) - up * (ui.Y - s.On.Y) + fwd * focal;
            float k = (z - cam.z) / Mathf.Min(-1e-3f, ray.z);
            return new V2(cam.x + ray.x * k, cam.y + ray.y * k);
        }

        /// What was collected, drawn; then the run's camera again.
        void PwClose()
        {
            try
            {
                PvReliefEnd();
                pvFigure = false;
                pvMode = 0;
                pvProject = false;
                PvFlush();
            }
            finally
            {
                pvProject = pvGlowNow = false;  // (its scene may have failed half way)
                glGlowK = 1f;
                pvCam = pwWas.Cam; pvFwd = pwWas.Fwd; pvRight = pwWas.Right; pvUp = pwWas.Up;
                pvCx = pwWas.Cx; pvCy = pwWas.Cy; pvFocal = pwWas.Focal;
                pvCamReady = pwWas.Ready; pvEye = pwWas.Eye; pvXray = pwWas.Xray;
                pvBoxesGot = false;
                camAng = pwWas.CamAng; glAlpha = pwWas.Alpha; shakeX = pwWas.ShakeX; shakeY = pwWas.ShakeY;
                glZoom = pwWas.Zoom; glShift = pwWas.Shift; glClipOn = pwWas.Clip; camZoomOn = pwWas.CamZoom; levelOn = pwWas.Level;
                viewNow = pwWas.View; drawScale = pwWas.Scale;
                pwSalt = 0;
                pwStill = 0f;
            }
        }

        /// A stage's floor lines, fading out from its middle.
        void PwFloorGrid(V2 mid, float hw, float hh, Rgba col)
        {
            const float step = 48f;
            for (float x = Mathf.Ceil((mid.X - hw) / step) * step; x < mid.X + hw; x += step)
                PwFloorLine(new V2(x, mid.Y), new V2(0f, hh), col.WithAlpha(0.16f * Mathf.Clamp01(1.15f - Mathf.Abs(x - mid.X) / hw)));
            for (float y = Mathf.Ceil((mid.Y - hh) / step) * step; y < mid.Y + hh; y += step)
                PwFloorLine(new V2(mid.X, y), new V2(hw, 0f), col.WithAlpha(0.16f * Mathf.Clamp01(1.15f - Mathf.Abs(y - mid.Y) / hh)));
        }

        /// A line through `at`, `half` long each way, gone at its ends.
        void PwFloorLine(V2 at, V2 half, Rgba col)
        {
            V2 w = half.Normalized().Orthogonal() * 0.8f;
            Rgba gone = col.WithAlpha(0f);
            for (int s = -1; s <= 1; s += 2)
            {
                V2 end = at + half * s;
                VTri(at - w, col, at + w, col, end + w, gone);
                VTri(at - w, col, end + w, gone, end - w, gone);
            }
        }

        /// The triangle PvEmit put on the screen (pvPolyV, `n` corners) cut to the preview's box; how many corners are left.
        int PwCutTo(int n)
        {
            for (int side = 0; side < 4 && n >= 3; side++)
            {
                bool x = side < 2, most = (side & 1) == 1;
                float at = x ? most ? pwCut.xMax : pwCut.x : most ? pwCut.yMax : pwCut.y;
                int m = 0;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 p = pvPolyV[i], q = pvPolyV[j];
                    float pv = x ? p.x : p.y, qv = x ? q.x : q.y;
                    bool pin = most ? pv <= at : pv >= at, qin = most ? qv <= at : qv >= at;
                    if (pin)
                    {
                        pvClipV[m] = p; pvClipC[m++] = pvPolyC[i];
                    }
                    if (pin != qin)
                    {
                        float k = (at - pv) / (qv - pv);
                        pvClipV[m] = Vector3.Lerp(p, q, k); pvClipC[m++] = Color.Lerp(pvPolyC[i], pvPolyC[j], k);
                    }
                }
                n = m;
                for (int i = 0; i < n; i++)
                {
                    pvPolyV[i] = pvClipV[i];
                    pvPolyC[i] = pvClipC[i];
                }
            }
            return n;
        }
    }
}
