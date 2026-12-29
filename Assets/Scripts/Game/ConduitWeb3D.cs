using UnityEngine;

namespace Arena
{
    /// Conduit Web in the 3D view (Core/ConduitWeb.cs has the rules, ConduitWebLook.cs the look from above, the heat and the sparks), built from Static
    /// Shock's lightning (StaticShock3D.cs: Shk3Bolt, Shk3Link, Shk3Wired).
    ///   burst    a wall of static runs out to the field's reach, and stays there as a low flickering curtain with arcs climbing off it
    ///   field    jagged ripples riding out over the floor, filaments from the crackle at every height, small arcs leaping off the floor
    ///   circuit  three thick conduits from between the caster's hands to a chest each, then chest to chest; the wired ringed in arcs. Gold ones to teammates
    /// In the glow pass (Visual effects on). Over CwCrowd wired: no forks, one hoop each. FxCalm: fewer pieces.
    /// Preview: `WEB=<s> VIEW=3d shot.sh x hud`.
    public partial class ArenaApp
    {
        const int CwCrowd = 22;

        /// Player p's two hands as last drawn (arena px; z up). False: not both seen.
        bool HandsOf(Player p, out Vector3 right, out Vector3 left)
        {
            right = left = Vector3.zero;
            if (!wpBodies.TryGetValue(p.Id, out var b) || DrawnFrame - b.Hands > 2)
                return false;
            V2.Axes(b.Aim, out V2 f, out V2 side);
            float u = p.Def.BodyR / 18f * MsHeroU;
            right = EfV(p.Disp + (f * b.HandR.x + side * b.HandR.y) * u, b.HandR.z * u);
            left = EfV(p.Disp + (f * b.HandL.x + side * b.HandL.y) * u, b.HandL.z * u);
            return true;
        }

        void DrawConduitWeb3D(Player p, float t, int fr)
        {
            V2 c = p.Disp;
            float full = p.CwR, R = Game.CwReach(p), fade = CwFade(p), grow = Mathf.Clamp01((p.CwLen - p.CwT) / Game.CwGrow), burst = Mathf.Clamp01(1f - (p.CwLen - p.CwT) / (Game.CwGrow * 1.7f));
            uint fs = ShkSeed(fr, p.Id, 7);
            float fl = 0.75f + 0.25f * Rand01(ref fs);
            bool hands = HandsOf(p, out Vector3 hr, out Vector3 hl);
            Vector3 o = hands ? (hr + hl) * 0.5f + EfV(V2.FromAngle(p.Aim) * 5f, 1f) : EfV(Game.StaticHand(p, c), PvShotLift);
            CwShownCircuit(p);
            bool lite = FxCalm || cwShown.Count > CwCrowd;
            Vector3 x = new Vector3(1f, 0f, 0f), y = new Vector3(0f, 1f, 0f);

            // Its light on the floor.
            GlowDisc(c, R, ShkFanMid, 0.16f * fl * fade);
            GlowDisc(c, R * 0.5f, ShkFanIn, 0.14f * fl * fade);

            EfBegin(c, o.z);
            // The wall bursting out, and the curtain it leaves at the field's reach.
            EfWave(c, R, 34f + 40f * burst, ShkLinkGlow.WithAlpha((0.42f * fl + 0.4f * burst) * fade), 56, 0f, MathX.Tau, 0.12f);
            Shk3Hoop(EfV(c, 3f), x, y, R, 5f + 3f * burst, 1.9f + 1.8f * burst, ShkLinkGlow, ShkCrackCore, ShkSeed(fr, p.Id, 61), (0.75f + 0.25f * burst) * fade, 80);
            if (burst > 0f && !FxCalm)
                Shk3Hoop(EfV(c, 26f + 20f * burst), x, y, R * 0.96f, 9f, 1.2f + 1.4f * burst, ShkLinkGlow, ShkCrackCore, ShkSeed(fr, p.Id, 63), 0.8f * burst * fade, 40);
            int posts = FxCalm ? 10 : 30;
            for (int i = 0; i < posts; i++)  // arcs climbing off it
            {
                uint s = ShkSeed(fr, p.Id * 32 + i, 65);
                float a = (i + Rand01(ref s)) / posts * MathX.Tau, h = (20f + 38f * Rand01(ref s)) * (1f + 0.6f * burst);
                V2 foot = c + V2.FromAngle(a) * R;
                Shk3Bolt(EfV(foot, 1.5f), EfV(c + V2.FromAngle(a + (Rand01(ref s) - 0.5f) * 0.12f) * (R + 6f), h), h * 0.22f, 0f, s, ShkCrackGlow, ShkCrackCore, 1.7f, 0.8f * fade, 0, 0.25f);
            }
            int ripples = FxCalm ? 1 : 3;
            for (int i = 0; i < ripples && grow >= 1f; i++)  // ripples riding out over the floor
            {
                float u = Mathf.Repeat((p.CwLen - p.CwT) * 0.8f + (float)i / ripples, 1f);
                Shk3Hoop(EfV(c, 3f + 7f * Mathf.Sin(u * MathX.Pi)), x, y, 24f + (full - 24f) * u, 4f + 6f * u, 1.7f, ShkLinkGlow, ShkCrackCore, ShkSeed(fr, p.Id * 8 + i, 67), 0.7f * Mathf.Min(1f, u * 5f) * (1f - u * u) * fade, 48);
            }

            // Filaments from the crackle at every height, every third one biting the floor; small arcs leaping off the floor.
            int threads = lite ? 6 : 12;
            for (int i = 0; i < threads; i++)
            {
                uint s = ShkSeed(fr, p.Id * 16 + i, 11);
                float a = (i + Rand01(ref s)) / threads * MathX.Tau, L = (0.25f + 0.55f * Rand01(ref s)) * R;
                bool down = i % 3 == 0;
                Vector3 end = EfV(c + V2.FromAngle(a) * L, down ? 1.5f : 4f + 48f * Rand01(ref s));
                Shk3Bolt(o, end, L * 0.1f, down ? 12f : 0f, s, ShkCrackGlow, ShkCrackCore, 1.6f, 0.55f * fade, lite ? 0 : i % 2, 0.35f);
                if (down)
                    Shk3Bite(end, 15f, ShkCrackGlow, 0.5f * fade);
            }
            int hops = FxCalm ? 4 : 16;
            for (int i = 0; i < hops; i++)
            {
                uint s = ShkSeed(fr / 2, p.Id * 16 + i, 69);
                float a = Rand01(ref s) * MathX.Tau, d = Mathf.Sqrt(Rand01(ref s)) * R * 0.92f, b = Rand01(ref s) * MathX.Tau, l = 26f + 34f * Rand01(ref s);
                V2 m = c + V2.FromAngle(a) * d;
                Shk3Bolt(EfV(m, 1.5f), EfV(m + V2.FromAngle(b) * l, 1.5f), 5f, l * 0.55f, s, ShkCrackGlow, ShkCrackCore, 1.7f, 0.8f * fade);
            }

            // The circuit: three conduits from the hands, branching chest to chest.
            for (int i = 0; i < cwShown.Count; i++)
            {
                var e = cwShown[i];
                bool root = cwShownFrom[i] < 0;
                float heat = CwHeatOf(e.Id);
                Shk3Link(root ? o : Shk3Chest(cwShown[cwShownFrom[i]]), Shk3Chest(e), heat, ShkSeed(fr, e.Id, 3), root ? 2.2f : 1.1f, fade, lite ? 0 : root ? 3 : 2);
                Shk3Wired(e.Disp, LiftOf(e), e.Radius, heat, ShkSeed(fr, e.Id, 5), fade, lite);
            }
            foreach (var q in game.Players.Values)  // gold bolts to the teammates in it
                if (q != p && !q.Downed && q.Disp.CloserThan(c, R + q.Def.BodyR))
                {
                    Vector3 g = Shk3Chest(q);
                    Shk3Bolt(o, g, 14f, 12f, ShkSeed(fr, q.Id, 9), OcLinkGlow, OcCore, 1.9f, fade, 1);
                    EfPuff(q.Disp, g.z, q.Def.BodyR * 1.9f, OcGlow.WithAlpha(0.35f * fade));
                }

            if (!FxCalm)  // a crown of arcs over the caster's head, throwing off the last of the burst
                for (int i = 0; i < 4; i++)
                {
                    uint s = ShkSeed(fr, p.Id * 8 + i, 75);
                    float a = (i + Rand01(ref s)) * MathX.Tau / 4f;
                    Shk3Bolt(o, EfV(c + V2.FromAngle(a) * (14f + 22f * Rand01(ref s)), o.z + 34f + 26f * Rand01(ref s) + 90f * burst), 8f, 0f, s, ShkLinkGlow, Rgba.White, 1.8f + 1.4f * burst, 0.85f * fade, 1, 0.25f);
                }

            // The crackle between the hands, fed from both.
            Shk3Crackle(o, fl, fr, p.Id, fade);
            if (hands)
            {
                Shk3Bolt(hr, o, 3f, 0f, ShkSeed(fr, p.Id, 71), ShkLinkGlow, Rgba.White, 1.3f, 0.9f * fade);
                Shk3Bolt(hl, o, 3f, 0f, ShkSeed(fr, p.Id, 73), ShkLinkGlow, Rgba.White, 1.3f, 0.9f * fade);
            }
            EfEnd();
        }
    }
}
