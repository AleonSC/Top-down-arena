using System;
using System.Collections.Generic;
using Arena;

// The auto camera's framing (Core/AutoCamera.cs): in when calm, out for a fight, a boss and you both on the screen, the wheel takes over.
static partial class Program
{
    /// One frame of it for these enemies (in the open unless `held`, in the hub's box then).
    static void AutoCamFrame(AutoCamera cam, float dt, V2 you, float turn, float squash, bool held, V2 lean, params (V2, float, bool)[] foes)
    {
        cam.Begin(you, turn, squash, held, V2.Zero, new V2(Game.Width, Game.Height), lean);
        foreach (var f in foes)
            cam.Add(f.Item1, f.Item2, f.Item3);
        cam.Step(dt);
    }

    /// Where `p` is on the screen as the game would draw it (screen units from the middle, x right, y down).
    static V2 AutoCamOnScreen(AutoCamera cam, V2 you, V2 p, float turn, float squash, bool held, V2 lean)
    {
        V2 focus = you + cam.Slide;
        if (held)
            focus = AutoCamera.Hold(focus, V2.Zero, new V2(Game.Width, Game.Height), turn, cam.Zoom);
        V2 d = (p - focus).Rotated(turn) * cam.Zoom - lean;
        return new V2(d.X, d.Y * squash);
    }

    static bool AutoCamSees(V2 s, float radius) => Math.Abs(s.X) <= Game.Width / 2f - radius && Math.Abs(s.Y) <= Game.Height / 2f - radius;

    static void AutoCamTest(float dt)
    {
        const float Tilted = 0.643f;  // (the 3D view at its 50 degrees)
        V2 you = new V2(5000f, 5000f);

        var cam = new AutoCamera();
        cam.Reset(1f);
        for (float t = 0f; t < 5f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero);
        Check(Math.Abs(cam.Zoom - AutoCamera.Calm) < 0.02f && cam.Slide.IsZero, "auto camera: nobody about, it zooms in on you (" + cam.Zoom.ToString("0.00") + ")");

        // A fight, the camera turned any way, from above and tilted: everyone near is on the screen, and it goes out for them at once.
        int off = 0, runs = 0;
        float widest = 9f, closest = 0f;
        var rng = new Random(7);
        foreach (float squash in new[] { 1f, Tilted })
            foreach (float turn in new[] { 0f, 0.8f, MathX.Pi / 2f, 2.9f, -1.7f })
                for (int k = 0; k < 12; k++)
                {
                    var foes = new (V2, float, bool)[1 + rng.Next(6)];
                    for (int i = 0; i < foes.Length; i++)  // (anywhere the normal view shows clear of the HUD)
                    {
                        V2 at = new V2((float)(rng.NextDouble() * 2 - 1) * 670f, (float)(rng.NextDouble() * 2 - 1) * 270f / squash);
                        foes[i] = (you + at.Rotated(-turn), 18f, false);
                    }
                    cam.Reset(AutoCamera.Calm);
                    for (float t = 0f; t < 1.2f; t += dt)
                        AutoCamFrame(cam, dt, you, turn, squash, false, V2.Zero, foes);
                    foreach (var f in foes)
                        if (!AutoCamSees(AutoCamOnScreen(cam, you, f.Item1, turn, squash, false, V2.Zero), 60f))
                            off++;
                    widest = Math.Min(widest, cam.Zoom);
                    closest = Math.Max(closest, cam.Zoom);
                    runs++;
                }
        Check(off == 0 && widest >= 1f && closest <= AutoCamera.Fight + 0.03f && closest > 1.15f, "auto camera: " + runs + " fights, 1.2 s in everyone near is on the screen (" + off + " off it), at " + widest.ToString("0.00") + " to " + closest.ToString("0.00"));

        // The 3D view's closer zoom: closer calm and with an enemy near, still out for one at the edge.
        var td = new AutoCamera { Closer = 1.35f };
        Func<float, float> at3d = far =>
        {
            td.Reset(1f);
            for (float t = 0f; t < 10f; t += dt)
                if (far > 0f) AutoCamFrame(td, dt, you, 0f, Tilted, false, V2.Zero, (you + new V2(far, 0f), 18f, false));
                else AutoCamFrame(td, dt, you, 0f, Tilted, false, V2.Zero);
            return td.Zoom;
        };
        float tdCalm = at3d(0f), tdNear = at3d(150f), tdFar = at3d(660f);
        Check(Math.Abs(tdCalm - AutoCamera.Calm * 1.35f) < 0.03f && Math.Abs(tdNear - AutoCamera.Fight * 1.35f) < 0.03f && tdFar < 1.2f && AutoCamSees(AutoCamOnScreen(td, you, you + new V2(660f, 0f), 0f, Tilted, false, V2.Zero), 18f),
            "auto camera: closer in the 3D view (calm " + tdCalm.ToString("0.00") + ", an enemy near " + tdNear.ToString("0.00") + "), still out for one at the edge (" + tdFar.ToString("0.00") + ")");

        // It holds still while enemies come and go, and goes back in a while after the last.
        cam.Reset(1f);
        float lo = 9f, hi = 0f;
        for (float t = 0f; t < 20f; t += dt)
        {
            V2 at = you + new V2(420f + 160f * (float)Math.Sin(t * 5f), 0f);
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, (at, 18f, false));
            if (t > 6f) { lo = Math.Min(lo, cam.Zoom); hi = Math.Max(hi, cam.Zoom); }
        }
        Check(hi - lo < 0.02f, "auto camera: an enemy darting in and out doesn't pump the zoom (" + (hi - lo).ToString("0.000") + ")");
        AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, (you + new V2(580f, 0f), 18f, false));  // (last seen at its furthest: the wait starts here)
        float was = cam.Zoom, soon = 0f;
        for (float t = 0f; t < 6f; t += dt)
        {
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero);
            if (t < AutoCamera.CalmWait - 0.1f) soon = cam.Zoom;
        }
        Check(Math.Abs(soon - was) < 0.02f && cam.Zoom > 1.45f, "auto camera: after the fight it waits a moment, then comes in (" + was.ToString("0.00") + ", " + soon.ToString("0.00") + ", " + cam.Zoom.ToString("0.00") + ")");

        // A boss: the view between you and it, both on the screen with the camera leaning at it, you never past the middle part.
        int lost = 0, strayed = 0, unmoved = 0;
        foreach (float squash in new[] { 1f, Tilted })
            foreach (float turn in new[] { 0f, 0.6f, -MathX.Pi / 2f })
                for (int k = 0; k < 16; k++)
                {
                    float a = k * MathX.Tau / 16f, far = k % 2 == 0 ? 1f : 0.5f;
                    V2 to = new V2((float)Math.Cos(a) * 800f, (float)Math.Sin(a) * 380f / squash) * far, lean = squash < 1f ? new V2((float)Math.Cos(a) * 200f, (float)Math.Sin(a) * 200f) : V2.Zero;
                    V2 boss = you + to.Rotated(-turn);
                    cam.Reset(1.5f);
                    for (float t = 0f; t < 4f; t += dt)
                        AutoCamFrame(cam, dt, you, turn, squash, false, lean, (boss, 50f, true));
                    V2 me = AutoCamOnScreen(cam, you, you, turn, squash, false, lean);
                    if (!AutoCamSees(AutoCamOnScreen(cam, you, boss, turn, squash, false, lean), 40f)) lost++;
                    if (Math.Abs(me.X) > Game.Width / 2f * AutoCamera.YouAcross + 1f || Math.Abs(me.Y) > Game.Height / 2f * AutoCamera.YouDown + 1f) strayed++;
                    if (cam.Slide.Dot(boss - you) <= 0f || cam.Zoom > AutoCamera.BossFight + 0.02f) unmoved++;
                }
        Check(lost == 0 && strayed == 0 && unmoved == 0, "auto camera: a boss up to a screen away and you, both on the screen (" + lost + " bosses off it, " + strayed + " times you near its edge, " + unmoved + " not framed)");
        cam.Reset(1f);
        for (float t = 0f; t < 4f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, (you + new V2(2600f, 300f), 50f, true));
        Check(cam.Slide.Length < 1f, "auto camera: a boss too far off to show isn't followed");

        // In the hub's box: never past its edge, and an enemy by its corner still leaves room to come in.
        cam.Reset(1f);
        V2 by = new V2(1450f, 780f);
        for (float t = 0f; t < 5f; t += dt)
            AutoCamFrame(cam, dt, by, 0f, 1f, true, V2.Zero, (new V2(1580f, 880f), 18f, false));
        V2 mid = AutoCamera.Hold(by + cam.Slide, V2.Zero, new V2(Game.Width, Game.Height), 0f, cam.Zoom);
        Check(cam.Zoom > 1.2f && mid.X + Game.Width / 2f / cam.Zoom <= Game.Width + 0.1f && mid.Y + Game.Height / 2f / cam.Zoom <= Game.Height + 0.1f
            && AutoCamSees(AutoCamOnScreen(cam, by, new V2(1580f, 880f), 0f, 1f, true, V2.Zero), 0f), "auto camera: in the hub's corner it still comes in, held inside the arena (" + cam.Zoom.ToString("0.00") + ")");

        // The wheel: yours for five seconds of a fight, and for as long as it's calm.
        var near = (you + new V2(600f, 0f), 18f, false);
        cam.Reset(1f);
        cam.Hand(2.2f);
        for (float t = 0f; t < AutoCamera.HandHold - 0.2f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, near);
        float held = cam.Zoom;
        for (float t = 0f; t < 2f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, near);
        Check(held == 2.2f && !cam.ByHand && cam.Zoom < 1.3f, "auto camera: the wheel's zoom holds for " + AutoCamera.HandHold + " s of a fight, then it takes over again (" + cam.Zoom.ToString("0.00") + ")");
        cam.Hand(1.1f);
        for (float t = 0f; t < 30f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero);
        Check(cam.ByHand && cam.Zoom == 1.1f, "auto camera: with nobody about the wheel's zoom stays");

        // A teleport cuts; the setting off glides home; the same at any frame rate.
        var beast = (you + new V2(500f, 0f), 50f, true);
        cam.Reset(1f);
        for (float t = 0f; t < 4f; t += dt)
            AutoCamFrame(cam, dt, you, 0f, Tilted, false, V2.Zero, beast);
        float before = cam.Slide.X;
        AutoCamFrame(cam, dt, you + new V2(1000f, 0f), 0f, Tilted, false, V2.Zero, beast);
        float after = cam.Slide.X;
        for (float t = 0f; t < 4f; t += dt)
            cam.Home(dt);
        Check(before > 150f && Math.Abs(after + before) < 5f && cam.Slide.IsZero, "auto camera: a teleport past the boss turns the view round with you, and off it comes home (" + before.ToString("0") + ", " + after.ToString("0") + ")");
        var ends = new List<V2>();
        foreach (float step in new[] { 1f / 30f, 1f / 144f })
        {
            cam.Reset(1.5f);
            for (int i = 0; i < Math.Round(0.6f / step); i++)
                AutoCamFrame(cam, step, you, 0f, Tilted, false, V2.Zero, beast);
            ends.Add(new V2(cam.Zoom * 100f, cam.Slide.X));
        }
        Check((ends[0] - ends[1]).Length < 6f, "auto camera: the same move at 30 and 144 frames a second");
    }
}
