using System;
using Arena;

// The feet of a walking figure (Core/WalkMotion.cs): a foot on the floor stays exactly where it landed, whichever way the body goes and turns and at any
// frame rate; the feet take turns; they end up under the body; and a step's sound and dust (Landed) come with every step and only then. Floating, there are none.
static partial class Program
{
    class WalkTry
    {
        public readonly WalkMotion W = new WalkMotion();
        public V2 Pos;
        public float Face, T, Slid, Reach, High, BothDown, Off;  // Slid: the most a foot on the floor moved over it, px; Off: s with both feet in the air
        public int Steps, Same, On, Flips;  // On: steps on the spot; Flips: a foot jumped
        int last = -1;
        const float Unit = 1.04f;
        readonly Random rng = new Random(7);
        readonly bool uneven;

        public WalkTry(float face, bool uneven = false) { Face = face; this.uneven = uneven; W.Reset(face, Unit); }

        public void Go(V2 vel, float turn, float s, bool flying = false)
        {
            for (float t = 0f; t < s - 1e-4f;)
            {
                float dt = uneven ? 0.004f + 0.03f * (float)rng.NextDouble() : 1f / 60f;
                bool d0 = W.Down[0], d1 = W.Down[1];
                V2 a0 = Pos + W.Foot[0], a1 = Pos + W.Foot[1];
                Pos += vel * dt; Face += turn * dt;
                W.Update(vel * dt, Face, Unit, dt, flying);
                t += dt; T += dt;
                for (int i = 0; i < 2; i++)
                {
                    V2 now = Pos + W.Foot[i], was = i == 0 ? a0 : a1;
                    if ((i == 0 ? d0 : d1) && W.Down[i])
                        Slid = Math.Max(Slid, now.DistanceTo(was));
                    if (now.DistanceTo(was) > 700f * dt + vel.Length * dt * 3f)
                        Flips++;
                    Reach = Math.Max(Reach, W.Foot[i].Length);
                    High = Math.Max(High, W.Up[i]);
                    if ((W.Landed & 1 << i) != 0)
                    {
                        Steps++;
                        if (last == i)
                            Same++;
                        last = i;
                    }
                    else if (!(i == 0 ? d0 : d1) && W.Down[i])
                        On++;
                }
                if (W.Down[0] && W.Down[1])
                    BothDown += dt;
                if (!W.Down[0] && !W.Down[1])
                    Off += dt;
            }
        }

        /// How far the feet are from where they stand under the body, px, and how far round from it, radians.
        public float Astray()
        {
            float most = 0f;
            for (int i = 0; i < 2; i++)
            {
                V2 f = V2.FromAngle(Face), at = (f * W.Stand[i].X + new V2(-f.Y, f.X) * W.Stand[i].Y) * Unit;
                most = Math.Max(most, W.Foot[i].DistanceTo(at));
            }
            return most;
        }
    }

    static void WalkMotionTest(float dt)
    {
        foreach (var how in new[] { "60 frames a second", "uneven frames" })
        {
            bool uneven = how != "60 frames a second";
            foreach (float speed in new[] { 60f, 185f, 240f, 330f })
                foreach (float way in new[] { 0f, 1.5708f, -1.5708f, MathX.Pi, 0.8f, 2.4f })
                {
                    var t = new WalkTry(0.4f, uneven);
                    t.Go(V2.Zero, 0f, 0.2f);
                    t.Go(V2.FromAngle(0.4f + way) * speed, 0f, 0.4f);
                    int before = t.Steps;
                    t.Go(V2.FromAngle(0.4f + way) * speed, 0f, 3f);
                    string who = string.Format("{0} px/s, {1:0.0} rad from ahead, {2}", speed, way, how);
                    float pace = speed / 1.04f, want = 3f * pace / WalkMotion.StepLength(pace);
                    Check(t.Slid < 0.01f, "walk: a foot on the floor doesn't slide (" + who + "): " + t.Slid);
                    Check(t.Same == 0 && t.Flips == 0, "walk: its feet take turns and don't jump (" + who + "): " + t.Same + ", " + t.Flips);
                    Check(Math.Abs(t.Steps - before - want) <= 1.6f, "walk: it steps by the ground covered (" + who + "): " + (t.Steps - before) + " steps, not " + want);
                    Check(t.Reach < 25f, "walk: its feet stay within its legs' reach (" + who + "): " + t.Reach);
                    Check(t.High > 1.2f && t.High < 10f, "walk: its feet are lifted (" + who + "): " + t.High);
                    int landed = t.Steps;
                    t.Go(V2.Zero, 0f, 1.2f);
                    Check(t.Steps <= landed && t.Slid < 0.01f, "walk: stopping isn't a step to hear (" + who + ")");
                    Check(t.Astray() < 4f && t.W.Down[0] && t.W.Down[1] && t.W.Up[0] == 0f, "walk: stopped, it stands on both feet, under it (" + who + "): " + t.Astray());
                }

            // Changing direction all the time, turning meanwhile
            var r = new System.Random(3);
            var z = new WalkTry(0f, uneven);
            for (int i = 0; i < 80; i++)
                z.Go(r.Next(5) == 0 ? V2.Zero : V2.FromAngle((float)r.NextDouble() * MathX.Tau) * (80f + 200f * (float)r.NextDouble()), (float)(r.NextDouble() - 0.5) * 12f, 0.05f + 0.4f * (float)r.NextDouble());
            Check(z.Slid < 0.01f && z.Flips == 0, "walk: nor does a foot slide or jump while it zigzags and turns (" + how + "): " + z.Slid + ", " + z.Flips);
            Check(z.Reach < 34f, "walk: zigzagging, its feet stay with it (" + how + "): " + z.Reach);

            // Shooting on the move (Glide): shorter, lower steps, more of them, and going into it and out of it mid-step no foot slides or jumps
            foreach (float way in new[] { 0f, 1.5708f, MathX.Pi })
            {
                var own = new WalkTry(0f, uneven); var gl = new WalkTry(0f, uneven);
                gl.W.Glide = 1f;
                foreach (var w in new[] { own, gl })
                {
                    w.Go(V2.FromAngle(way) * 240f, 0f, 0.5f);
                    w.High = 0f; w.Steps = 0;
                    w.Go(V2.FromAngle(way) * 240f, 0f, 3f);
                }
                Check(gl.Steps > own.Steps * 1.25f && gl.High < own.High * 0.75f && gl.High > 1f, "walk: gliding, its steps are short, low and quick (" + way + ", " + how + "): " + gl.Steps + " to " + own.Steps + ", " + gl.High + " to " + own.High);
                for (int i = 0; i < 60; i++)
                {
                    gl.W.Glide = MathX.Clamp01(gl.W.Glide + (i / 10 % 2 == 0 ? -0.11f : 0.11f));
                    gl.Go(V2.FromAngle(way) * 240f, 0f, 1f / 60f);
                }
                Check(gl.Slid < 0.01f && gl.Flips == 0 && gl.Same == 0 && gl.Reach < 25f, "walk: nor does a foot slide or jump going into a glide and out of it (" + way + ", " + how + "): " + gl.Slid + ", " + gl.Flips + ", " + gl.Same + ", " + gl.Reach);
            }

            // Turning where it stands: a small turn leaves the feet, a big one brings them round, one after the other
            var s = new WalkTry(0f, uneven);
            s.Go(V2.Zero, 1f, 0.3f);
            Check(s.On == 0, "walk: a small turn on the spot leaves its feet where they are (" + how + ")");
            s.Go(V2.Zero, 3f, 2f);
            Check(s.On >= 6 && s.Steps == 0 && s.Off < 0.01f, "walk: turning on, its feet step round after it, one at a time, and aren't heard (" + how + "): " + s.On + ", " + s.Off);
            s.Go(V2.Zero, 0f, 0.6f);
            Check(s.Slid < 0.01f && s.Astray() < 4f, "walk: and it ends up standing squarely (" + how + "): " + s.Astray());

            // A dash: both feet leave the floor, and come down after it
            var d = new WalkTry(0f, uneven);
            d.Go(new V2(240f, 0f), 0f, 0.5f);
            int heard = d.Steps;
            d.Go(new V2(900f, 0f), 0f, 0.2f, true);
            Check(!d.W.Down[0] && !d.W.Down[1] && d.Steps == heard, "walk: dashing, both feet are off the floor and make no step (" + how + ")");
            d.Go(new V2(240f, 0f), 0f, 0.5f);
            Check(d.Steps > heard && d.Slid < 0.01f && d.Flips == 0, "walk: after it, it runs on (" + how + "): " + d.Flips);
        }

        // Floating: no step is ever made; it picks up speed, turns back and stops softly; and walking again, the feet come down and take turns
        foreach (float fps in new[] { 60f, 144f })
        {
            var f = new WalkTry(0f);
            f.Go(new V2(240f, 0f), 0f, 0.5f);
            float step = 1f / fps, jolt = 0f, was = f.W.Pace, least = 999f, full = 0f, astray = 0f;
            int landed = 0;
            for (int i = 0; i < 3 * (int)fps; i++)
            {
                float t = i * step;
                V2 vel = t < 1f ? new V2(240f, 0f) : t < 2f ? new V2(-240f, 0f) : V2.Zero;
                f.Pos += vel * step;
                f.W.Float(vel * step, 0f, 1.04f, step);
                landed |= f.W.Landed;
                if (f.W.Down[0] || f.W.Down[1])
                    landed |= 4;
                jolt = Math.Max(jolt, Math.Abs(f.W.Pace - was) * fps);
                was = f.W.Pace;
                if (t > 1f && t < 2f)
                    least = Math.Min(least, was);
                if (t < 1f || t > 1.8f && t < 2f)
                    full = Math.Max(full, was);
                if (t > 1.8f && t < 2f)
                    astray = Math.Max(astray, Math.Abs(MathX.WrapPi(f.W.Heading - MathX.Pi)));
            }
            Check(landed == 0, "float: its feet never touch the floor (" + fps + "/s): " + landed);
            Check(Math.Abs(full - 240f / 1.04f) < 3f && was < 1f, "float: it goes as fast as its body, then comes to rest (" + fps + "/s): " + full + ", " + was);
            Check(least < 30f && jolt < 3400f && astray < 0.05f, "float: it slows through a turn back, without a jolt, and heads the other way (" + fps + "/s): " + least + ", " + jolt + ", " + astray);
            int before = f.Steps;
            f.Go(new V2(240f, 0f), 0f, 1f);
            Check(f.Steps > before + 2 && f.Same <= 1 && f.Flips == 0 && f.Slid < 0.01f, "float: walking again, its feet come down and take turns, either one first (" + fps + "/s): " + (f.Steps - before) + ", " + f.Same + ", " + f.Flips + ", " + f.Slid);
        }

        // A run has both feet off the floor for part of each step, a slow walk never
        var fast = new WalkTry(0f); fast.Go(new V2(240f, 0f), 0f, 3f);
        var slow = new WalkTry(0f); slow.Go(new V2(45f, 0f), 0f, 3f);
        Check(fast.Off > 0.8f && slow.Off < 0.01f && slow.BothDown > 0.2f, "walk: a run leaves the floor between steps, a slow walk doesn't: " + fast.Off + ", " + slow.Off + ", " + slow.BothDown);
        Check(WalkMotion.StepLength(230f) > 50f && 230f / WalkMotion.StepLength(230f) < 5f, "walk: a run is long steps, not quick ones");
    }
}
