using UnityEngine;

namespace Arena
{
    /// How My Domain looks (the Tank Arcanist's second ultimate, Core/MyDomain.cs). Everything comes from the replicated zone
    /// (`ZoneKind.MyDomain`: Pos the middle, Radius, T, Duration) and the enemies' replicated `DomainStored`:
    ///   - on the floor (DrawMyDomain, from DrawZone): an ink pool, three dashed rings frozen in place, a clock face of 60 ticks
    ///     (gold hour marks with a rune each), a gold rim ringed by runes, the hour hand sweeping once over the cast with the time
    ///     left as a thick gold arc behind it, a pale second hand stuck at the cast's moment and trembling, and the cast's shockwave;
    ///   - over the enemies (DrawDomainOver, before the players): a muted veil over the whole circle, held enemies washed in grey
    ///     stone with a frozen clock ring, gold pulsing round any with stored hits, frozen shots with three afterimages behind them;
    ///   - on the HUD (DrawDomainHud): the seconds left under the hub, each held enemy's stored hits in gold over it, and each
    ///     released hit's number popping up;
    ///   - as it ends: the clock folds into its hub and bursts (FxKind.DomainEnd), stored hits land in a gold crack
    ///     (FxKind.DomainHit), frozen shots crumble to sand (FxKind.DomainSand).
    public partial class ArenaApp
    {
        static readonly Rgba MdInk = new Rgba(0.07f, 0.06f, 0.16f), MdMute = new Rgba(0.42f, 0.42f, 0.55f), MdStone = new Rgba(0.58f, 0.58f, 0.68f);
        static readonly Rgba MdSand = new Rgba(0.86f, 0.76f, 0.56f);

        static float MdEase(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

        void DrawMyDomain(Zone z, float t)
        {
            float age = Game.MdAge(z), reach = Game.MdReach(z), R = z.Radius;
            float fin = Mathf.Clamp01(z.T / 0.2f), left = Mathf.Clamp01(z.T / z.Duration);
            float face = Mathf.Clamp01((age - 0.1f) / 0.5f) * fin;  // the clock face draws in just after the circle opens
            float hand = -MathX.Pi * 0.5f + MathX.Tau * (1f - left);
            bool warn = z.T < 1.2f;
            float blink = warn ? 0.55f + 0.45f * Mathf.Cos(t * 18f) : 1f;
            V2 c = z.Pos;
            if (!fxOn)
            {
                Circle(c, reach, MdInk.WithAlpha(0.35f * fin), 48);
                Arc(c, reach, 3f, ArcGold.WithAlpha(0.9f * fin), 64);
                Arc(c, reach - 6f, 4f, ArcGold.WithAlpha(0.8f * fin), 64, hand, MathX.Tau * left);
                Line(c, c + V2.FromAngle(hand) * (reach - 24f), 3f, ArcGold.WithAlpha(fin));
                return;
            }
            Circle(c, reach, MdInk.WithAlpha(0.42f * fin), 72);  // the stopped floor: an ink pool...
            Arc(c, reach * 0.86f, reach * 0.28f, ArcViolet.WithAlpha(0.06f * fin), 72);  // ...lit violet towards its rim
            Arc(c, reach * 0.96f, reach * 0.08f, ArcViolet.WithAlpha(0.07f * fin), 72);
            for (int i = 0; i < 3; i++)  // three dashed rings, frozen: they only creep
            {
                float rr = reach * (0.3f + 0.22f * i), rot = (i % 2 == 0 ? 1f : -1f) * t * 0.03f + i;
                for (int k = 0; k < 24; k++)
                    Arc(c, rr, 1.2f, ArcGold.WithAlpha(0.13f * face), 3, rot + k * MathX.Tau / 24f, MathX.Tau / 72f);
            }
            for (int i = 0; i < 60; i++)  // the clock face
            {
                bool big = i % 5 == 0;
                V2 d = V2.FromAngle(-MathX.Pi * 0.5f + i * MathX.Tau / 60f);
                float l = big ? 18f : 7f;
                float lit = big ? (warn ? blink : 1f) : 0.6f;
                Line(c + d * (reach - 10f - l), c + d * (reach - 10f), big ? 3f : 1.2f, (big ? ArcGold : ArcViolet).WithAlpha(0.85f * lit * face));
                if (big)
                    DrawRune(c + d * (reach - 44f), 5f, -MathX.Pi * 0.5f + i * MathX.Tau / 60f, ArcGold.WithAlpha(0.55f * face));
            }
            Arc(c, reach, 7f, ArcGold.WithAlpha(0.12f * fin * blink), 80);  // the rim and its glow
            Arc(c, reach, 2.6f, ArcGold.WithAlpha(0.95f * fin * blink), 80);
            Arc(c, reach - 11f, 1.2f, ArcViolet.WithAlpha(0.55f * fin), 72);
            Arc(c, reach + 6f, 1f, ArcGold.WithAlpha(0.35f * fin), 72);
            for (int k = 0; k < 24; k++)  // runes ringing it outside
            {
                float a = t * 0.04f + (k + 0.5f) * MathX.Tau / 24f;
                DrawRune(c + V2.FromAngle(a) * (reach + 18f), 3.6f, a, ArcViolet.WithAlpha(0.7f * face));
            }
            Arc(c, reach - 5.5f, 5f, ArcGold.WithAlpha(0.85f * face), 80, hand, MathX.Tau * left);  // the time left, behind the hand
            V2 hd = V2.FromAngle(hand), hn = new V2(-hd.Y, hd.X);
            float hl = (reach - 28f) * face;
            Line(c - hd * 22f, c + hd * hl, 10f, ArcGold.WithAlpha(0.12f * face));  // the hour hand and its glow
            Line(c - hd * 22f, c + hd * hl, 3.4f, ArcGold.WithAlpha(0.95f * face));
            SetColor(ArcGold.WithAlpha(0.95f * face));
            Tri(c + hd * (hl + 12f), c + hd * (hl - 4f) + hn * 6f, c + hd * (hl - 4f) - hn * 6f);
            float stuck = (z.Id * 2.39996f) % MathX.Tau + Mathf.Sin(t * 47f) * 0.012f + Mathf.Sin(t * 31f) * 0.008f;  // the second hand, stuck at the cast and trembling
            Line(c, c + V2.FromAngle(stuck) * (reach - 18f) * face, 1.4f, ArcPale.WithAlpha(0.6f * face));
            Circle(c + V2.FromAngle(stuck) * (reach - 18f) * face, 2.6f, ArcPale.WithAlpha(0.8f * face), 8);
            Arc(c, 13f, 1.4f, ArcViolet.WithAlpha(0.8f * face), 20, t * 0.6f, MathX.Tau * 0.75f);  // the hub
            Circle(c, 7.5f, ArcGold.WithAlpha(fin), 16);
            Circle(c, 3f, MdInk.WithAlpha(fin), 10);
            if (age < 0.6f)  // the cast's shockwave
            {
                float f = age / 0.6f;
                Arc(c, R * (0.1f + 0.95f * MdEase(f)), 1f + 8f * (1f - f), ArcPale.WithAlpha(0.8f * (1f - f)), 72);
                SoftGlow(c, 40f + 80f * f, ArcGold.WithAlpha(0.5f * (1f - f)));
            }
        }

        /// Over the enemies, before the players (your team keeps its colour): the veil, held enemies and frozen shots.
        void DrawDomainOver(float t)
        {
            if (!fxOn)
                return;
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.MyDomain || z.T <= 0f)
                    continue;
                float reach = Game.MdReach(z), fin = Mathf.Clamp01(z.T / 0.2f);
                Circle(z.Pos, reach, MdMute.WithAlpha(0.14f * fin), 72);  // everything in it looks stopped
                EfAir(EfHand);  // (3D: on the shots and the enemies themselves)
                foreach (var b in game.Bullets.Values)
                {
                    if (!Defs.IsEnemyShot(b.Kind) || !Game.InDomain(z, b.Pos))
                        continue;
                    V2 back = b.Vel.Length > 1f ? -b.Vel.Normalized() : new V2(0f, 1f);
                    Rgba bc = Defs.BulletColor(b.Kind);
                    for (int k = 3; k >= 1; k--)  // afterimages where it was
                        Circle(b.Pos + back * (k * 7f), 4f - k * 0.6f, bc.WithAlpha(0.16f * fin / k), 10);
                    Circle(b.Pos, 5f, MdStone.WithAlpha(0.35f * fin), 10);
                    Arc(b.Pos, 8f, 1f, ArcPale.WithAlpha(0.5f * fin), 12);
                }
                foreach (var e in game.Enemies.Values)
                {
                    if (!Game.InDomain(z, e.Disp))
                        continue;
                    float r = e.Radius;
                    if (e.Def.IsBoss)  // a boss only slows: a dashed violet ring
                    {
                        for (int k = 0; k < 10; k++)
                            EfHoop(e.Disp, r, r + 10f, 2f, ArcViolet.WithAlpha(0.7f * fin), 3, k * MathX.Tau / 10f + t * 0.2f, MathX.Tau / 20f);
                        continue;
                    }
                    bool card = EfCard(e.Disp, r * 1.25f);
                    Circle(e.Disp, r + 1.5f, MdStone.WithAlpha(0.58f * fin), 20);  // washed to grey stone
                    for (int k = 0; k < 4; k++)  // a small clock ring, stopped
                        Arc(e.Disp, r + 6f, 1.4f, ArcGold.WithAlpha(0.55f * fin), 4, -MathX.Pi * 0.5f + k * MathX.Pi * 0.5f - 0.2f, 0.4f);
                    if (e.DomainStored >= 1f)  // stored hits: a gold pulse that grows with them
                    {
                        float full = Mathf.Clamp01(e.DomainStored / 200f), pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f + e.Id);
                        SoftGlow(e.Disp, r + 10f + 14f * full, ArcGold.WithAlpha((0.12f + 0.18f * full) * fin));
                        Arc(e.Disp, r + 6f + 2f * pulse, 1.6f + 1.4f * full, ArcGold.WithAlpha((0.45f + 0.35f * pulse) * fin), 20);
                    }
                    EfCardEnd(card);
                }
                EfEnd();
            }
        }

        /// HUD: the seconds left, each held enemy's stored hits, and the hits landing.
        void DrawDomainHud()
        {
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.MyDomain || z.T <= 0f)
                    continue;
                float face = Mathf.Clamp01((Game.MdAge(z) - 0.1f) / 0.5f) * Mathf.Clamp01(z.T / 0.2f);
                DomainText(ToUi(z.Pos + new V2(0f, -(Game.MdReach(z) - 62f))), z.T.ToString("0.0"), 15, ArcGold.WithAlpha(0.85f * face));  // under the 12
                foreach (var e in game.Enemies.Values)
                    if (e.DomainStored >= 1f && Game.InDomain(z, e.Disp))
                        DomainText(ToUi(e.Disp) + new V2(0f, -e.Radius * WorldToUi - 18f), Mathf.RoundToInt(e.DomainStored).ToString(), 13 + Mathf.RoundToInt(5f * Mathf.Clamp01(e.DomainStored / 200f)), ArcGold.WithAlpha(face));
            }
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.DomainHit)
                    continue;
                float f = fx.T / fx.Dur, pop = f < 0.12f ? 1f + 0.6f * (1f - f / 0.12f) : 1f;
                V2 at = ToUi(fx.Pos) + new V2(0f, -30f - 34f * MdEase(f));
                DomainText(at, Mathf.RoundToInt(fx.Radius).ToString(), Mathf.RoundToInt((20f + Mathf.Min(10f, fx.Radius / 40f)) * pop), ArcGold.WithAlpha(1f - Mathf.Clamp01(f / 0.65f) * Mathf.Clamp01(f / 0.65f)));  // (gone before the game's own damage number)
            }
        }

        void DomainText(V2 at, string text, int size, Rgba c)
        {
            if (c.A <= 0f)
                return;
            var r = new Rect(at.X - 100f, at.Y - 16f, 200f, 32f);
            Ui.Label(new Rect(r.x + 1.5f, r.y + 2f, r.width, r.height), text, size, new Color(0.05f, 0.03f, 0.12f, 0.85f * c.A), TextAnchor.MiddleCenter, true);
            Ui.Label(r, text, size, c.ToColor(), TextAnchor.MiddleCenter, true);
        }

        /// FxKind.DomainEnd: the clock folds into its hub, flashes, and a pale wave and gold splinters race back out.
        void DrawDomainEnd(Effect fx, float f)
        {
            V2 c = fx.Pos;
            float R = fx.Radius;
            if (f < 0.35f)
            {
                float k = MdEase(f / 0.35f), r = R * (1f - k);
                Circle(c, r, MdInk.WithAlpha(0.4f * (1f - k)), 64);
                Arc(c, r, 3f + 5f * k, ArcGold.WithAlpha(0.95f), 64);
                for (int i = 0; i < 12; i++)
                {
                    V2 d = V2.FromAngle(-MathX.Pi * 0.5f + i * MathX.Tau / 12f + k * 0.8f);
                    Line(c + d * Mathf.Max(0f, r - 26f), c + d * Mathf.Max(0f, r - 8f), 3f, ArcGold.WithAlpha(0.9f));
                }
            }
            float flash = 1f - Mathf.Clamp01(Mathf.Abs(f - 0.35f) / 0.2f);
            if (flash > 0f)
                SoftGlow(c, 50f + 70f * flash, ArcWhite.WithAlpha(0.8f * flash));
            if (f > 0.3f)
            {
                float k2 = (f - 0.3f) / 0.7f, e = MdEase(k2), a = 1f - k2;
                SoftGlow(c, 60f + R * 0.5f * e, ArcGold.WithAlpha(0.4f * a));
                Arc(c, R * (0.15f + 0.95f * e), 1f + 7f * a, ArcPale.WithAlpha(0.85f * a), 80);
                Arc(c, R * (0.1f + 0.7f * e), 1.2f, ArcViolet.WithAlpha(0.7f * a), 64);
                for (int i = 0; i < 24; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 24f + 0.13f * (i % 3));
                    float rr = R * (0.2f + (0.7f + 0.25f * (i % 4) / 3f) * e);
                    Line(c + d * rr, c + d * (rr + 12f * a + 3f), 2f, ArcGold.WithAlpha(a));
                }
            }
        }

        /// FxKind.DomainHit: an enemy's stored hits landing: a white flash, a gold ring and the cracks of broken time.
        void DrawDomainHit(Effect fx, float f)
        {
            V2 c = fx.Pos;
            float big = Mathf.Clamp01(fx.Radius / 200f), e = MdEase(Mathf.Clamp01(f / 0.5f)), a = 1f - f;
            if (f < 0.15f)
                SoftGlow(c, 18f + 16f * big, ArcWhite.WithAlpha(0.9f * (1f - f / 0.15f)));
            SoftGlow(c, (24f + 24f * big) * (0.6f + 0.4f * e), ArcGold.WithAlpha(0.45f * a));
            Arc(c, 10f + (26f + 20f * big) * e, 1f + 4f * a, ArcGold.WithAlpha(a), 28);
            for (int i = 0; i < 6; i++)  // cracks, kinked once
            {
                float ang = i * MathX.Tau / 6f + fx.Pos.X * 0.37f;
                V2 d = V2.FromAngle(ang), d2 = V2.FromAngle(ang + (i % 2 == 0 ? 0.5f : -0.5f));
                float l = (14f + 12f * big) * e;
                V2 m = c + d * (8f + l * 0.55f);
                Line(c + d * 8f, m, 1.6f, ArcPale.WithAlpha(0.9f * a));
                Line(m, m + d2 * l * 0.45f, 1.2f, ArcPale.WithAlpha(0.7f * a));
            }
        }

        /// FxKind.DomainSand: a frozen shot crumbling: a puff, then grains spilling down and drifting.
        void DrawDomainSand(Effect fx, float f)
        {
            Rgba sand = MdSand.Mix(fx.Color, 0.25f);
            float a = 1f - f;
            if (f < 0.25f)
                Arc(fx.Pos, 4f + 10f * (f / 0.25f), 1.2f, sand.WithAlpha(0.7f * (1f - f / 0.25f)), 12);
            float seed = fx.Pos.X * 12.9898f + fx.Pos.Y * 78.233f;
            for (int i = 0; i < 8; i++)
            {
                float h = Mathf.Abs(Mathf.Sin(seed + i * 4.1f)), h2 = Mathf.Sin(seed * 1.7f + i * 2.3f);
                V2 p = fx.Pos + new V2(h2 * 5f + h2 * 10f * f, -2f + (6f + 18f * h) * f * f + h * 3f);
                Circle(p, 1.3f + 0.6f * h, sand.WithAlpha(0.9f * a), 6);
            }
        }
    }
}
