using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Turning the menus' 3D previews (PreviewPane.cs). Each stands on a slow turntable (`PwSpinOn`: one switch for all of them, the round
    /// arrow key on the big ones, `PwSpinKey`, and Settings > Gameplay > Rotate previews), and the middle button held over one and dragged turns
    /// it by hand (Settings > Gameplay > Middle click to rotate, the run camera's own switch: CameraRotate.cs).
    /// It's the preview's camera that goes round (`PwShot.Turn`), so everything in the scene turns together and the light keeps to its side.
    ///   on    a new figure faces you for a moment first; one you turned waits `PwHandWait` seconds, then goes on from there
    ///   off   they come round to face you again; one you turn after that stays as you left it
    /// Not on a turntable: Practice (you play in it) and the small pictures to pick from (the Game Mode page's list, the Look page's cards).
    public partial class ArenaApp
    {
        const float PwSpinRate = 18f * Mathf.Deg2Rad;    // radians a second: once round in 20 s
        const float PwSpinEase = 1.2f;                   // seconds to get up to it
        const float PwFirstWait = 0.8f, PwHandWait = 1.5f;
        const float PwHandTurn = 0.012f;                 // radians a canvas unit of a drag: once round in about 520
        const float PwBackEase = 5f, PwStillEase = 0.6f;

        /// One preview's turntable.
        class PwTable
        {
            public float By;        // how far round it is, radians clockwise; 0: facing you
            public float Going;     // how much of PwSpinRate it turns at now
            public float Wait;      // seconds until it goes on by itself
            public float Still;     // 1: its figure keeps still on it, 0: it looks from side to side (PwLook)
            public bool Hand;       // turned by hand
            public int Figure, Seen = -1000, Order;
            public Rect Grip;       // where the middle button takes hold of it (UI canvas)
        }

        readonly Dictionary<string, PwTable> pwTables = new Dictionary<string, PwTable>();
        readonly Dictionary<string, int> pwTableTimes = new Dictionary<string, int>();  // how often a place was asked for this frame
        PwTable pwHand;          // the one the middle button holds
        PwTable pwLent;          // the next enemy's, when it isn't one of its own (the Game Mode page's scope)
        float pwHandX, pwStill;  // (pwStill: the preview being drawn's, as PwTable.Still)
#pragma warning disable 0649
        internal static float pwFirstTurn;  // how far round a new figure starts (only Tools/Preview sets it: PREVIEWTURN)
#pragma warning restore 0649
        bool pwSpinOn, pwSpinLoaded;

        /// The turntables are on (PlayerPrefs "preview_spin"; on until picked, but not with Reduced effects).
        bool PwSpinOn
        {
            get
            {
                if (!pwSpinLoaded)
                {
                    pwSpinLoaded = true;
                    pwSpinOn = PlayerPrefs.GetInt("preview_spin", fxReduced ? 0 : 1) == 1;
                }
                return pwSpinOn;
            }
        }

        void SetPwSpin(bool on)
        {
            pwSpinLoaded = true;
            pwSpinOn = on;
            foreach (var t in pwTables.Values)
            {
                t.Hand = false;  // (off: also those you turned face you again)
                t.Wait = 0f;
            }
            PlayerPrefs.SetInt("preview_spin", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// The turntable at `place` (the second time in a frame: another one's), a step further. A new `figure` on it starts facing you.
        /// `grip`: where the middle button takes hold of it, as much of it as shows. Between BeginUiGl and EndUiGl.
        PwTable PwTableOf(string place, int figure, Rect grip)
        {
            PwNewFrame();
            pwTableTimes.TryGetValue(place, out int times);
            pwTableTimes[place] = times + 1;
            if (times > 0)
                place += "#" + times;
            if (!pwTables.TryGetValue(place, out var t))
                pwTables[place] = t = new PwTable();
            int now = Time.frameCount;
            if (now - t.Seen > PwKeepFrames || t.Figure != figure)
            {
                t.By = pwFirstTurn;
                t.Going = 0f;
                t.Hand = false;
                t.Wait = PwFirstWait;
                t.Still = PwSpinOn ? 1f : 0f;
                t.Figure = figure;
            }
            if (t.Seen != now)
                PwTableStep(t, Mathf.Min(0.1f, Time.unscaledDeltaTime));
            t.Seen = now;
            t.Order = ++pwOrder;
            if (glClipOn)
                grip = Rect.MinMaxRect(Mathf.Max(grip.x, glClip.x), Mathf.Max(grip.y, glClip.y), Mathf.Min(grip.xMax, glClip.xMax), Mathf.Min(grip.yMax, glClip.yMax));
            t.Grip = new Rect(grip.x + uiShift.X, grip.y + uiShift.Y, grip.width, grip.height);
            return t;
        }

        void PwTableStep(PwTable t, float dt)
        {
            if (pwHand == t)
            {
                t.Wait = PwHandWait;
                if (!Input.GetMouseButton(2))
                    pwHand = null;  // (let go where the menu didn't hear of it)
            }
            t.Wait = Mathf.Max(0f, t.Wait - dt);
            t.Going = t.Wait > 0f || !PwSpinOn ? 0f : Mathf.MoveTowards(t.Going, 1f, dt / PwSpinEase);
            t.By = MathX.WrapPi(t.By + t.Going * PwSpinRate * dt);
            if (!PwSpinOn && !t.Hand)
                t.By *= Mathf.Exp(-PwBackEase * dt);
            t.Still = Mathf.MoveTowards(t.Still, PwSpinOn || t.Hand ? 1f : 0f, dt / PwStillEase);
        }

        /// Turned by hand, `by` radians clockwise.
        static void PwTurnBy(PwTable t, float by)
        {
            t.By += by;
            t.Hand = true;
            t.Going = 0f;
            t.Wait = PwHandWait;
        }

        /// The turntable last asked for at `place`, null if none is shown there.
        PwTable PwTableAt(string place) => pwTables.TryGetValue(place, out var t) && Time.frameCount - t.Seen <= 1 ? t : null;

        /// `shot` as its turntable has it now.
        PwShot PwOnTable(PwShot shot, string place, int figure, Rect grip) => PwOnTable(shot, PwTableOf(place, figure, grip));

        static PwShot PwOnTable(PwShot shot, PwTable t)
        {
            shot.Turn = t.By;
            shot.Still = t.Still;
            return shot;
        }

        /// `shot` looking at what shows at `x` across the canvas: it turns round that, not round its figure.
        static PwShot PwAbout(PwShot shot, float x)
        {
            shot.At.X += (x - shot.On.X) / shot.Zoom;
            shot.On.X = x;
            return shot;
        }

        /// The way a player in a preview looks: toward you, from side to side, or straight on while the turntable turns them.
        float PwLook(float t, float mid = 1.05f, float swing = 0.55f) => mid + swing * (1f - pwStill) * Mathf.Sin(t * 0.7f);

        /// At the start of OnGUI: the middle button takes hold of the preview under the pointer (the topmost) and turns it, its near side following your
        /// hand as in a run. `under`: a tool window lies over the menu and has its own use for the button.
        void PwTurnEvent(bool under)
        {
            var e = Event.current;
            if (e.button != 2 || e.type != EventType.MouseDown && e.type != EventType.MouseDrag && e.type != EventType.MouseUp)
                return;
            if (e.type == EventType.MouseDown)
            {
                pwHand = null;
                pwHandX = e.mousePosition.x;
                if (PwOn && CamDragOn && !camDragHeld)  // (camDragHeld: the run's camera has it)
                    foreach (var t in pwTables.Values)
                        if (Time.frameCount - t.Seen <= 1 && t.Grip.Contains(e.mousePosition) && (pwHand == null || t.Order > pwHand.Order))
                            pwHand = t;
            }
            if (pwHand == null)
                return;
            if (e.type == EventType.MouseUp)
                pwHand = null;
            else
            {
                PwTurnBy(pwHand, -(e.mousePosition.x - pwHandX) * PwHandTurn);
                pwHandX = e.mousePosition.x;
            }
            if (!under)
                e.Use();
        }

        /// Where the turntable key sits on a big preview.
        static Rect PwSpinSpot(Rect scope) => new Rect(scope.xMax - 30f, scope.y + 6f, 24f, 22f);

        /// The round arrow on a big preview: the turntables on or off. Hovered, it says so, and that the middle button turns them. (Top-down's flat ones have none.)
        void PwSpinKey(Rect r)
        {
            if (!PwOn)
                return;
            if (DkKey(r, "", PwSpinOn, 10))
                SetPwSpin(!PwSpinOn);
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            var o = r.center;
            var c = PwSpinOn ? CrtStyle.Gold : hover ? Color.white : CrtStyle.Ink;
            for (int i = 0; i < 9; i++)  // three quarters of a ring, open at the top right
            {
                float a = (i * 32f - 2f) * Mathf.Deg2Rad;
                Ui.Fill(new Rect(o.x + Mathf.Cos(a) * 6f - 1f, o.y + Mathf.Sin(a) * 6f - 1f, 2f, 2f), c);
            }
            for (int i = 0; i < 4; i++)  // its arrowhead, pointing on round
                Ui.Fill(new Rect(o.x + i * 1.5f, o.y - 10f + i, 1.5f, 8f - i * 2f), c);
            if (!hover)
                return;
            bool two = CamDragOn;
            var tip = new Rect(r.xMax - 176f, r.yMax + 4f, 176f, two ? 36f : 20f);
            Ui.Fill(tip, new Color(0.02f, 0.04f, 0.08f, 0.96f));
            Ui.RectEdge(tip, 1f, CrtStyle.Ink.WithAlpha(0.5f));
            Ui.Label(new Rect(tip.x + 8f, tip.y + 2f, tip.width - 16f, 16f), PwSpinOn ? "ROTATING: ON" : "ROTATING: OFF", 10, PwSpinOn ? CrtStyle.Gold : CrtStyle.Body, TextAnchor.MiddleLeft, true);
            if (two)
                Ui.Label(new Rect(tip.x + 8f, tip.y + 17f, tip.width - 16f, 16f), "Middle click and drag to turn it", 10, CrtStyle.Body, TextAnchor.MiddleLeft);
        }
    }
}
