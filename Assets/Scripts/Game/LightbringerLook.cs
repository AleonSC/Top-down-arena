using UnityEngine;

namespace Arena
{
    /// The Lightbringer, held and swung (the motion is Core/LightbringerMotion.cs, which the host also times the hits from). The
    /// Knight's model leaves its arms and sword out with the Lightbringer; this draws both arms, the longsword in the sword hand
    /// (white steel, gold guard, a sun-disc pommel; its fuller glows as the light gauge fills, and the whole blade burns when it is
    /// full) and its shadow:
    ///   - held at the ready, breathing (DrawLightIdle, from the player loop);
    ///   - each chain step (FxKind.LightStep, Radius = the knight's id * 10 + the step, Game.LightRadiantNoon a Radiant Noon), played from its age with
    ///     a gold trail off the blade (DrawLightStepFx);
    ///   - Searing Dawn (FxKind.SearingDawn): the sword held to the sky (DrawSearingDawnFx).
    /// The shafts, the column of sun and the sunburst are in LightbringerFxLook.cs.
    /// Three diamonds over the knight's head show the chain (DrawLightPips), a ring under your own feet fills as Searing Dawn comes
    /// back, and a gold hexagon turns round anyone a Mercy ward is on (DrawMercyWard).
    public partial class ArenaApp
    {
        static readonly Rgba LbSteelHi = new Rgba(0.95f, 0.96f, 0.98f), LbSteelLo = new Rgba(0.7f, 0.74f, 0.82f), LbGold = new Rgba(0.88f, 0.71f, 0.28f),
            LbGoldDark = new Rgba(0.29f, 0.2f, 0.04f), LbGrip = new Rgba(0.95f, 0.93f, 0.87f), LbLight = new Rgba(1f, 0.84f, 0.47f), LbHot = new Rgba(1f, 0.97f, 0.87f),
            LbHeal = new Rgba(0.47f, 0.93f, 0.59f), LbArmDark = new Rgba(0.16f, 0.14f, 0.06f);
        const int LbTrailN = 40;
        const float LbTrailDt = 0.003f;

        /// The step or Searing Dawn effect of this player whose pose is playing now (the newest), or null.
        Effect LightFxOf(int id)
        {
            Effect best = null;
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                int code = Mathf.RoundToInt(fx.Radius);
                bool mine;
                if (fx.Kind == FxKind.LightStep)
                {
                    int kind = code % 10;
                    mine = code / 10 == id && kind >= 1 && kind <= Game.LightRadiantNoon && fx.T < LightbringerMotion.Steps[Mathf.Min(kind, Game.LightNoon) - 1].Dur + LightbringerMotion.Recover;
                }
                else
                    mine = fx.Kind == FxKind.SearingDawn && code == id && fx.T < LightbringerMotion.Sear.Dur + LightbringerMotion.Recover;
                if (mine && (best == null || fx.T < best.T))
                    best = fx;
            }
            return best;
        }

        static float LightGlow(Player p) => p == null ? 0.2f : Mathf.Clamp01((float)p.Light / Game.LightMax);

        /// The sword held at the ready, when neither a step nor a lance is playing.
        void DrawLightIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.Lightbringer || p.Downed)
                return;
            if (LightFxOf(p.Id) != null)
                return;
            var m = LightbringerMotion.Ready;
            float b = Mathf.Sin(t * 2.6f);
            m.Rr += 0.5f * b; m.Lr += 0.5f * b; m.Rb += 0.03f * b;
            DrawLightPose(p.Disp, p.Aim, m, p.Def.Color, LightGlow(p), t, 1f);
            DrawLightPips(p, t);
        }

        /// One chain step, from its effect's age.
        void DrawLightStepFx(Effect fx)
        {
            int code = Mathf.RoundToInt(fx.Radius), id = code / 10, kind = code % 10;
            if (kind < 1 || kind > Game.LightRadiantNoon)
                return;
            int step = Mathf.Min(kind, Game.LightNoon);
            bool radiant = kind == Game.LightRadiantNoon;
            Player owner;
            game.Players.TryGetValue(id, out owner);
            var s = LightbringerMotion.Steps[step - 1];
            float aim = (fx.Pos2 - fx.Pos).Angle, c = fx.T, t = Time.time;
            if (owner != null && c > s.Dur)  // settling back to the guard: turn to where they aim now
            {
                float diff = Mathf.Repeat(owner.Aim - aim + MathX.Pi, MathX.Tau) - MathX.Pi, u = Mathf.Clamp01((c - s.Dur) / LightbringerMotion.Recover);
                aim += diff * u * u * (3f - 2f * u);
            }
            bool current = owner == null || LightFxOf(id) == fx;
            if (!current)
                return;  // a newer step (or Searing Dawn) by the same player has taken over
            V2 o = owner != null ? owner.Disp : fx.Pos;
            float ring = c - LbHaloAt;
            if (!Ef3D && step == Game.LightHalo && ring >= 0f && ring < 0.4f)  // without the 3D view: a flat ring running out
                Arc(o, (fx.Pos2 - fx.Pos).Length * LbEo(ring / 0.4f), 5f, LbLight.WithAlpha(1f - ring / 0.4f), 56);
            float glow = radiant ? 1f : LightGlow(owner);
            if (step == Game.LightNoon)  // the blade burns as it is raised
                glow = Mathf.Max(glow, LbRamp(c, 0.17f, 0.52f) * (1f - LbRamp(c, 0.82f, 1.1f)));
            if (!KmWakes(owner))  // (its real path instead: Views/Models/KnightMoves.cs)
                DrawLightTrail(o, aim, s, c, glow);
            DrawLightPose(o, aim, LightbringerMotion.At(s, c), owner != null ? owner.Def.Color : new Rgba(0.85f, 0.76f, 0.48f), glow, t, 1f);
            if (owner != null)
                DrawLightPips(owner, t);
        }

        /// The gold trail off the blade while it cuts.
        void DrawLightTrail(V2 o, float aim, TwinBladesMotion.Step s, float c, float glow)
        {
            float wide = 1f + 0.35f * (glow >= 1f ? 1f : 0f);
            V2 pTip = default(V2), pBase = default(V2);
            bool have = false;
            for (int i = 0; i <= LbTrailN; i++)
            {
                float ci = c - i * LbTrailDt, k = ci / s.Dur;
                bool hot = ci >= 0f && k >= s.HotR0 - 0.04f && k <= s.HotR1 + 0.02f;
                if (!hot) { have = false; continue; }
                V2 hand, dir;
                TwinHand(o, aim, LightbringerMotion.At(s, ci), true, out hand, out dir);
                V2 tip = hand + dir * (5f + LightbringerMotion.BladeLen), bse = hand + dir * (5f + LightbringerMotion.BladeLen * 0.3f);
                if (have)
                {
                    float a0 = 1f - (i - 1f) / LbTrailN, a1 = 1f - (float)i / LbTrailN;
                    a0 *= a0; a1 *= a1;
                    VTri(pTip, LbLight.WithAlpha(0.36f * a0 * wide), tip, LbLight.WithAlpha(0.36f * a1 * wide), bse, LbLight.WithAlpha(0f));
                    VTri(pTip, LbLight.WithAlpha(0.36f * a0 * wide), bse, LbLight.WithAlpha(0f), pBase, LbLight.WithAlpha(0f));
                    Line(pTip, tip, (2.4f * a0 + 0.4f) * wide, LbHot.WithAlpha(0.9f * a0));
                }
                pTip = tip; pBase = bse; have = true;
            }
        }

        /// Searing Dawn's pose, from its effect's age (the sun over it is LbSunBurst, LightbringerFxLook.cs).
        void DrawSearingDawnFx(Effect fx)
        {
            int id = Mathf.RoundToInt(fx.Radius);
            Player owner;
            game.Players.TryGetValue(id, out owner);
            V2 o = owner != null ? owner.Disp : fx.Pos;
            float c = fx.T, t = Time.time;
            if (!Ef3D && c >= Game.SearAt && c < Game.SearAt + 0.4f)  // without the 3D view: a flat ring rolling out
                Arc(o, Game.SearRadius * LbEo(Lb01((c - Game.SearAt) / 0.4f)), 6f, LbLight.WithAlpha(1f - (c - Game.SearAt) / 0.4f), 56);
            if (owner != null && LightFxOf(id) != fx)
                return;
            float glow = Mathf.Max(LightGlow(owner), LbRamp(c, 0.33f, 0.48f) * (1f - LbRamp(c, 0.95f, 1.35f)));
            DrawLightPose(o, (fx.Pos2 - fx.Pos).Angle, LightbringerMotion.At(LightbringerMotion.Sear, c), owner != null ? owner.Def.Color : new Rgba(0.85f, 0.76f, 0.48f), glow, t, 1f);
            if (owner != null)
                DrawLightPips(owner, t);
        }

        /// Mercy's ward on a player: the Hex plates (LightbringerFxLook.cs), here when Visual effects are off (the glow pass draws
        /// them otherwise).
        void DrawMercyWard(Player p, float t)
        {
            if (!Juicy)
                DrawMercyPlates(p, t);
        }

        // --- pieces ---------------------------------------------------------------------------------------------

        /// Both arms, pauldrons, the sword (and its shadow) and gloves.
        void DrawLightPose(V2 o, float aim, TwinBladesMotion.Pose m, Rgba armCol, float glow, float t, float alpha)
        {
            V2 hR, dR, hL, dL;
            TwinHand(o, aim, m, true, out hR, out dR);
            TwinHand(o, aim, m, false, out hL, out dL);
            if (WpPose(o, alpha, "Lightbringer"))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                wpHot = LbHot.WithAlpha(glow);
                WpAdd("Lightbringer", hR, dR);
                WpArm(1, hR, dR); WpArm(-1, hL, dL);
                WpDone();
                return;
            }
            DrawLongsword(hR + new V2(3f, 5f), dR.Angle, alpha, true, 0f, t);
            float body = aim + m.Sp + m.Tw;
            for (int k = 0; k < 2; k++)
            {
                V2 s = o + V2.FromAngle(body + (k == 0 ? 1.48f : -1.48f)) * 11.5f, hand = k == 0 ? hR : hL;
                V2 d = hand - s, n = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
                if (n.X * (s.X - o.X) + n.Y * (s.Y - o.Y) < 0f)
                    n = n * -1f;
                V2 elbow = (s + hand) * 0.5f + n * Mathf.Max(0f, 7f - d.Length * 0.2f);
                Line(s, elbow, 8f, LbArmDark.WithAlpha(alpha));
                Line(elbow, hand, 8f, LbArmDark.WithAlpha(alpha));
                Line(s, elbow, 5.4f, armCol.WithAlpha(alpha));
                Line(elbow, hand, 5.4f, armCol.WithAlpha(alpha));
                Circle(s, 6.8f, LbArmDark.WithAlpha(alpha), 12);
                Circle(s, 5.6f, new Rgba(0.93f, 0.88f, 0.72f, alpha), 12);
                Circle(s - new V2(0.8f, 1.2f), 2.3f, new Rgba(1f, 0.97f, 0.88f, alpha), 8);
            }
            DrawLongsword(hR, dR.Angle, alpha, false, glow, t);
            foreach (var h in new[] { hR, hL })
            {
                Circle(h, 5.6f, LbArmDark.WithAlpha(alpha), 12);
                Circle(h, 4.4f, new Rgba(0.91f, 0.87f, 0.77f, alpha), 12);
                Circle(h - new V2(1.2f, 1.5f), 1.4f, new Rgba(1f, 1f, 1f, 0.5f * alpha), 6);
            }
        }

        /// The Lightbringer with its origin at the glove, pointing along `ang`: a sun-disc pommel, a wrapped white grip, a swept
        /// gold guard with a gem, and a straight white blade whose fuller glows with the gauge (`glow` 0..1; at 1 it burns).
        void DrawLongsword(V2 hand, float ang, float alpha, bool shadow, float glow, float t)
        {
            V2.Axes(ang, out V2 dir, out V2 side);
            float L = LightbringerMotion.BladeLen;
            if (shadow)
            {
                Rgba sh = new Rgba(0f, 0f, 0f, 0.26f * alpha);
                SetColor(sh);
                Quad(hand + dir * 5f - side * 2.8f, hand + dir * (5f + L - 9f) - side * 2.5f, hand + dir * (5f + L - 9f) + side * 2.5f, hand + dir * 5f + side * 2.8f);
                Line(hand - dir * 10f, hand + dir * 4f, 3.6f, sh);
                return;
            }
            if (glow > 0f)  // the blade's light
            {
                float pulse = glow >= 1f ? 0.85f + 0.15f * Mathf.Sin(t * 12f) : 1f;
                Line(hand + dir * 8f, hand + dir * (5f + L), (6f + 6f * glow) * pulse, LbLight.WithAlpha(0.18f * glow * alpha));
                Line(hand + dir * 10f, hand + dir * (5f + L - 2f), (3f + 3f * glow) * pulse, LbHot.WithAlpha(0.22f * glow * alpha));
            }
            V2 b0 = hand + dir * 5f, b1 = hand + dir * (5f + L - 9f), tip = hand + dir * (5f + L);
            SetColor(new Rgba(0.06f, 0.08f, 0.12f, 0.85f * alpha));  // the outline
            Quad(b0 - side * 3.6f, b1 - side * 3.3f, b1 + side * 3.3f, b0 + side * 3.6f);
            var ol = new Rgba(0.06f, 0.08f, 0.12f, 0.85f * alpha);
            VTri(b1 - side * 3.3f, ol, tip + dir * 1.2f, ol, b1 + side * 3.3f, ol);
            SetColor(LbSteelHi.Mix(LbSteelLo, 0.25f).WithAlpha(alpha));
            Quad(b0 - side * 2.8f, b1 - side * 2.5f, b1 + side * 2.5f, b0 + side * 2.8f);
            VTri(b1 - side * 2.5f, LbSteelHi.WithAlpha(alpha), tip, LbSteelHi.WithAlpha(alpha), b1 + side * 2.5f, LbSteelLo.WithAlpha(alpha));
            Line(hand + dir * 8f, hand + dir * (5f + L - 12f), 1.6f, LbLight.WithAlpha((0.45f + 0.55f * glow) * alpha));  // the fuller
            Line(hand + dir * 7f - side * 1.8f, hand + dir * (5f + L - 6f) - side * 1.4f, 0.7f, new Rgba(1f, 1f, 1f, 0.9f * alpha));  // the edge's shine
            // the guard: swept forward at the tips, a gem in the middle
            V2 g = hand + dir * 3.5f;
            Line(g - side * 9f - dir * 2.5f, g - side * 4f, 3f, LbGold.WithAlpha(alpha));
            Line(g - side * 4f, g + side * 4f, 3.2f, LbGold.WithAlpha(alpha));
            Line(g + side * 4f, g + side * 9f - dir * 2.5f, 3f, LbGold.WithAlpha(alpha));
            Circle(g, 1.7f, LbHot.WithAlpha(alpha), 8);
            // the grip and the sun-disc pommel
            Line(hand - dir * 7f, hand + dir * 2f, 3.6f, LbGrip.WithAlpha(alpha));
            for (int i = 0; i < 3; i++)
            {
                V2 w0 = hand - dir * (5.5f - i * 2.5f);
                Line(w0 - side * 1.8f, w0 + dir * 1f + side * 1.8f, 0.8f, new Rgba(0.72f, 0.65f, 0.49f, alpha));
            }
            V2 pm = hand - dir * 9.5f;
            for (int i = 0; i < 8; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 8f + t * 0.6f);
                Line(pm + d * 4f, pm + d * 6f, 1f, LbGold.WithAlpha(0.9f * alpha));
            }
            Circle(pm, 3.9f, LbGoldDark.WithAlpha(alpha), 12);
            Circle(pm, 3.2f, LbGold.WithAlpha(alpha), 12);
        }

        /// Four diamonds over the knight's head: lit for each step thrown in this chain; the last glows when Noon is next.
        void DrawLightPips(Player p, float t)
        {
            if (p.Id == game.MyId && game.SearingDawnCd > 0f)  // Searing Dawn coming back: a ring filling under your feet
            {
                float k = 1f - game.SearingDawnCd / Game.SearCooldown;
                IndRing(p.Disp, p.Def.BodyR + 7f, 2f, new Rgba(1f, 1f, 1f, 0.1f), 2f, LbLight.WithAlpha(0.6f), k, 28);
            }
            int step = TwinBladesMotion.StepOf(p.Combo);
            if (step == 0 || step > Game.LightNoon)
                return;
            V2 c = p.Disp + new V2(0f, -p.Def.BodyR - 16f);
            for (int i = 0; i < Game.LightNoon; i++)
            {
                V2 at = c + new V2((i - 1.5f) * 10f, 0f);
                bool last = i == Game.LightNoon - 1, lit = i < step, next = last && step == i;
                float r = last ? 3.8f : 3f;
                Rgba col = lit ? LbLight : next ? LbHot.WithAlpha(0.6f + 0.4f * Mathf.Sin(t * 14f)) : new Rgba(1f, 1f, 1f, 0.15f);
                IndOver(p, at, r, new Rgba(0f, 0f, 0f, 0.55f), r + 1f, col);
            }
        }
    }
}
