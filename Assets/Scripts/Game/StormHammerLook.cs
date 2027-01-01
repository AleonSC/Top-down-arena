using UnityEngine;

namespace Arena
{
    /// The Storm Hammer's looks (Core/StormHammer.cs, Docs/StormHammerRework.md) outside its 3D moves (Views/Models/StormMoves.cs) and effects (StormFxLook.cs): the hammer
    /// held and in the air in the flat view, or held with Visual effects off, its landings there, and the crater in both.
    public partial class ArenaApp
    {
        static readonly Rgba HammerBlue = new Rgba(0.49f, 0.75f, 1f), HammerHot = new Rgba(0.91f, 0.96f, 1f);

        struct HammerHold { public Vector3 X, Y; }  // the haft's way; the way the face that strikes looks

        static float HammerUnit(Player p) => p.Def.BodyR / 18f * MsHeroU;

        /// How far it's turned about its haft (WpItem.Roll).
        static float HammerRoll(HammerHold h)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, h.X).normalized, z = Vector3.Cross(h.X, y);
            return Mathf.Atan2(Vector3.Dot(h.Y, z), Vector3.Dot(h.Y, y));
        }

        /// Its runes' light, `bright` in the middle of their flicker.
        Rgba HammerRunes(float bright) => HammerBlue.Mix(Rgba.White, bright + 0.25f * Mathf.Sin(game.AnimT * 40f)).WithAlpha(1f);

        // A point of the hammer's own frame (the haft runs -20..16, the head sits at +16, 24 across), rotated and scaled.
        static void HamPt(float ang, float k, float x, float y, out float ox, out float oy)
        {
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            ox = (x * c - y * s) * k; oy = (x * s + y * c) * k;
        }

        void HamRect(Rgba col, float ang, float k, float x0, float y0, float x1, float y1)
        {
            float ax, ay, bx, by, cx, cy, dx, dy;
            HamPt(ang, k, x0, y0, out ax, out ay); HamPt(ang, k, x1, y0, out bx, out by);
            HamPt(ang, k, x1, y1, out cx, out cy); HamPt(ang, k, x0, y1, out dx, out dy);
            MPoly(col, ax, ay, bx, by, cx, cy, dx, dy);
        }

        void HamLine(Rgba col, float ang, float k, float x0, float y0, float x1, float y1, float w)
        {
            float ax, ay, bx, by;
            HamPt(ang, k, x0, y0, out ax, out ay); HamPt(ang, k, x1, y1, out bx, out by);
            MLine(ax, ay, bx, by, w * k, col);
        }

        /// The Storm Hammer in the hand (grip at the frame's origin), swung back as a throw begins; gone while it's in the air.
        void DrawStormHammerHeld(Player p, float t)
        {
            if (ShBare(p))
                return;
            if (!fxOn)
            {
                MLine(-6f, 0f, 22f, 0f, 3f, MWood); MRect(20f, -8f, 12f, 16f, Hx(0x7d8796)); MRect(26f, -8f, 3f, 16f, Hx(0xffe04a));
                return;
            }
            float ang = 0.25f, k = 1.35f, up = 0f;
            var fx = ShPlaying(p, out var m);
            if (fx != null)
            {
                float s = ShShown(fx, m), blow = m.Id == HammerMove.Slam ? StormHammerMotion.SlamLand : m.Leave, rest = m.Id == HammerMove.Slam ? 1.24f : m.Catch;
                up = s < blow ? EaseOut3(Mathf.Clamp01(s / (blow * 0.7f))) : 0f;
                float down = ShSoft(s, blow * 0.75f, blow);
                ang = s < blow ? Mathf.Lerp(Mathf.Lerp(0.25f, 2.7f, up), 0f, down) : Mathf.Lerp(0f, 0.25f, ShSoft(s, rest, m.Len));
                k = s < blow ? Mathf.Lerp(1.35f, 2f, up) : Mathf.Lerp(2f, 1.35f, ShSoft(s, rest, m.Len));
            }
            DrawHammerFlat(ang, k, 0.12f + 0.8f * up, t);
        }

        /// The hammer from above, in the model's frame.
        void DrawHammerFlat(float ang, float k, float ch, float t)
        {
            float hx, hy;
            HamPt(ang, k, 16f, 0f, out hx, out hy);
            if (ch > 0.15f)
                MCirc(hx, hy, 17f * k * 0.7f, HammerBlue.WithAlpha(0.16f * ch), 14);
            HamLine(Hx(0x4b3524), ang, k, -20f, 0f, 16f, 0f, 4.4f);                      // the haft
            HamLine(Hx(0x7a5a3c), ang, k, -20f, -0.4f, 16f, -0.4f, 2.4f);
            for (int i = 0; i < 4; i++) HamLine(Hx(0x2c2118), ang, k, -18f + i * 3f, -2.2f, -16.5f + i * 3f, 2.2f, 1f);  // grip wrap
            HamRect(Hx(0x3a4352), ang, k, 9f, -12f, 23f, 12f);                            // the head
            HamRect(Hx(0x707b90), ang, k, 9f, -12f, 23f, -4f);
            HamRect(Hx(0xa6b2c6), ang, k, 9f, -12f, 23f, -9.8f);
            HamRect(Hx(0x2a313d), ang, k, 7.5f, -13f, 10.5f, 13f);
            HamRect(Hx(0x2a313d), ang, k, 21.5f, -13f, 24.5f, 13f);
            HamRect(HammerBlue.WithAlpha(0.55f + 0.4f * ch), ang, k, 14f, -12f, 18f, 12f);  // the rune band
            HamRect(HammerHot.WithAlpha(0.55f + 0.4f * ch), ang, k, 15.4f, -12f, 16.6f, 12f);
            int n = 1 + Mathf.RoundToInt(ch * 3f), ft = Mathf.FloorToInt(t * 22f);        // sparks crawling over the head
            for (int i = 0; i < n; i++)
            {
                float sd = ft * 1.7f + i * 5.3f, side = Rand(sd) < 0.5f ? -1f : 1f;
                float sx, sy;
                HamPt(ang, k, 16f + (Rand(sd + 1f) - 0.5f) * 10f, side * 12f, out sx, out sy);
                float a2 = Rand(sd + 2f) * MathX.Tau, r2 = (8f + Rand(sd + 3f) * 12f) * k * 0.6f;
                MLine(sx, sy, sx + Mathf.Cos(a2) * r2, sy + Mathf.Sin(a2) * r2, 1.2f, HammerHot.WithAlpha(0.5f + 0.5f * ch));
            }
        }

        static float Rand(float s)
        {
            float v = Mathf.Sin(s * 127.1f + 311.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        /// FxKind.HammerFly in the flat view: the hammer on its way, tumbling.
        void DrawHammerFlyFx(Effect fx)
        {
            float time = Mathf.Max(0.02f, fx.Dur - Game.HammerFlyTail), u = fx.T / time;
            if (In3D || u >= 1f)
                return;
            game.Players.TryGetValue(ShOwnerOf(fx), out var p);
            var f = new ShAir { Fx = fx, P = p, Seen = ShSee(fx, p), Leg = (HammerLeg)ShMoveOf(fx), Home = p != null ? ShHand(p) : EfV(fx.Pos2, 34f) };
            Vector3 at = ShAt(f, u);
            if (at.z > 220f)
                return;
            V2 c = new V2(at.x, at.y);
            for (int i = 1; i <= 7 && fxOn; i++)  // the storm it drags
            {
                Vector3 was = ShAt(f, Mathf.Max(0f, u - 0.016f * i / time));
                Circle(new V2(was.x, was.y), 20f - 1.6f * i, HammerBlue.WithAlpha(0.2f * (1f - i / 8f)), 14);
            }
            mO = c; mDir = V2.FromAngle(0f); mSide = mDir.Orthogonal(); mAim = 0f; mU = 1f; mAlpha = 1f; mWhite = 0f;
            MFrame(0f, 0f, game.AnimT * 24f, 1f, false);
            DrawHammerFlat(0f, 1.9f, 0.8f, game.AnimT);
        }

        /// FxKind.HammerSlam's floor marks (the crater), drawn in the floor pass (WorldRenderer.DrawArenaContents) so players, enemies and props stand on them.
        void DrawStormSlamFloor()
        {
            foreach (var fx in FxOf(FxKind.HammerSlam))
                if (fx.Kind == FxKind.HammerSlam)
                    ShCrater(fx);
        }

        /// FxKind.HammerSlam over the world in the flat view: the chips thrown up.
        void DrawHammerSlamFx(Effect fx)
        {
            if (!fxOn || In3D)
                return;
            float a = fx.T;
            V2 c = fx.Pos;
            for (int d = 0; d < 14 && a < 0.9f; d++)                                      // chips thrown up
            {
                float da = Rand(d) * MathX.Tau, sp = 70f + Rand(d + 3f) * 150f;
                V2 at = c + new V2(Mathf.Cos(da) * sp * a, Mathf.Sin(da) * sp * a * 0.6f - (190f * a - 250f * a * a) * 0.6f);
                Square(at, 4f, (Rand(d + 9f) < 0.5f ? HammerHot : HammerBlue).WithAlpha(1f - a / 0.9f));
            }
        }

        /// The flat view's light: a landing's flash, ring and forks, and a crack of it on each enemy struck.
        void DrawHammerGlow()
        {
            if (In3D)
                return;
            foreach (var fx in FxOf(FxKind.HammerHit))
                if (fx.Kind == FxKind.HammerHit && fx.T < 0.25f)
                    GlowDisc(fx.Pos, 34f + 40f * fx.T, HammerBlue, 0.5f * (1f - fx.T / 0.25f));
            foreach (var fx in FxOf(FxKind.HammerSlam))
            {
                if (fx.Kind != FxKind.HammerSlam)
                    continue;
                float a = fx.T, R = fx.Radius;
                V2 c = fx.Pos;
                float f = Mathf.Max(0f, 1f - a / 0.22f);
                GlowDisc(c, 150f * f + 26f, HammerBlue, 0.55f * f);  // (toned down: the flash whited out the screen)
                GlowDisc(c, 40f * f + 12f, HammerHot, 0.7f * f);
                float wr = R * EaseOut3(Mathf.Clamp01(a / 0.5f)), wa = Mathf.Max(0f, 1f - a / 0.62f);
                if (wa <= 0f || wr < 2f)
                    continue;
                GlowDisc(c, wr * 0.9f, HammerBlue, 0.1f * wa);
                Arc(c, wr, 10f * wa + 2f, HammerBlue.WithAlpha(0.3f * wa), 72);
                Arc(c, wr, 6f * wa + 1.5f, HammerBlue.WithAlpha(0.95f * wa), 72);
                Arc(c, wr * 0.97f, 2.4f, HammerHot.WithAlpha(wa), 72);
                Arc(c, wr * 0.6f, 3f * wa, HammerBlue.WithAlpha(0.5f * wa), 56);
                if (a < 0.7f && fxOn)  // forks crawling along the edge, in and out
                {
                    int fn = Mathf.FloorToInt(a * 26f), cnt = 26;
                    for (int m = 0; m < cnt; m++)
                    {
                        float sd = fn * 31f + m, an = m * MathX.Tau / cnt + Rand(sd) * 0.2f, dir = Rand(sd + 3f) < 0.6f ? 1f : -1f, len = 12f + Rand(sd + 2f) * 22f;
                        V2 p0 = c + V2.FromAngle(an) * (wr + (Rand(sd + 1f) - 0.5f) * 10f);
                        DrawBolt(p0, p0 + V2.FromAngle(an + 0.05f * dir) * (dir * len), 1.2f, HammerBlue.WithAlpha(wa), (int)sd, 2);
                    }
                }
            }
        }
    }
}
