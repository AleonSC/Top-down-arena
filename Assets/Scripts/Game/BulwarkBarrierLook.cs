using UnityEngine;

namespace Arena
{
    /// The Bulwark Barrier's look (Docs/BulwarkRework.md): a kite shield, blue enamel in a steel rim with a gold cross and boss. Drawing only, from the
    /// replicated aim, BbBrace, BbRam and BbStored and from four effects: FxKind.BulwarkStep (a chain step, or Repulse's wind-up), BulwarkThrow (one leg of
    /// the thrown shield), BulwarkRepulse (the blast) and BulwarkBlock (a shot stopped 0, held 1, a melee blow stopped 2, an enemy struck 3, kicked 4).
    /// In the 3D view the body, the shield in its hands and all of its light are Views/Models/BulwarkMoves.cs; here are what both views share (which leg
    /// a throw is on, the shield in flight, the Ram pips, the shots sent back) and Top-down's plain marks.
    public partial class ArenaApp
    {
        static readonly Rgba BbEnamel = new Rgba(0.11f, 0.23f, 0.43f), BbEnamelHi = new Rgba(0.2f, 0.37f, 0.66f), BbRim = new Rgba(0.9f, 0.94f, 0.98f), BbTrim = new Rgba(0.87f, 0.71f, 0.38f);
        static readonly Rgba BbBossCol = new Rgba(0.86f, 0.66f, 0.27f), BbBossDark = new Rgba(0.43f, 0.29f, 0.08f), BbBossHi = new Rgba(1f, 0.96f, 0.81f);

        /// The newest live effect of `kind` for player `id` (Radius / div is the id), or null.
        Effect BbLatest(FxKind kind, int id, int div)
        {
            Effect best = null;
            foreach (var fx in game.Effects)
                if (fx.Kind == kind && fx.T < fx.Dur && Mathf.FloorToInt(fx.Radius / div + 0.001f) == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Which step a FxKind.BulwarkStep is: 1-5 the chain, Game.BbBlastStep Repulse's wind-up.
        static int BbStepOf(Effect fx) => Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, Game.BbBlastStep);

        // One leg of a thrown shield (FxKind.BulwarkThrow): whether it's the way home, how long it takes, where it ends by now, how high it is
        static bool BbHomeLeg(Effect fx) => Mathf.RoundToInt(fx.Radius) % 10 == 1;
        static float BbLegTime(Effect fx) => Game.BbLegTime(fx.Pos, fx.Pos2, BbHomeLeg(fx));
        V2 BbLegEnd(Effect fx, out Player owner)
        {
            bool has = game.Players.TryGetValue(Mathf.FloorToInt(fx.Radius / 10f + 0.001f), out owner);
            return has && BbHomeLeg(fx) ? owner.Disp : fx.Pos2;
        }
        static float BbLegZ(Effect fx, float t) => 27f + 9f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(t / BbLegTime(fx)));

        /// The leg player `id`'s thrown shield is on, or null: it's in the hand (`caught`: just now, by this one's end).
        Effect BbThrown(int id, out Effect caught)
        {
            var fx = BbLatest(FxKind.BulwarkThrow, id, 10);
            caught = fx != null && BbHomeLeg(fx) && fx.T >= BbLegTime(fx) ? fx : null;
            return caught != null ? null : fx;
        }

        /// The kite shield seen flat from above, spinning (thrown): `spin` its turn.
        void DrawBbKite(V2 c, float spin, float scale, float z = 22f)
        {
            if (WpLoose("BulwarkKite", c, spin, z, 1f, scale))
                return;  // (the 3D view: Views/Models/WeaponBlender.cs)
            var pts = BbKitePts;
            int n = pts.Length;
            var w = new V2[n];
            for (int i = 0; i < n; i++)
                w[i] = c + pts[i].Rotated(spin) * scale;
            SetColor(new Rgba(0f, 0f, 0f, 0.3f));  // its shadow
            for (int i = 0; i < n; i++)
                Tri(c + new V2(3f, 5f), w[i] + new V2(3f, 5f), w[(i + 1) % n] + new V2(3f, 5f));
            SetColor(BbEnamel);
            for (int i = 0; i < n; i++)
                Tri(c, w[i], w[(i + 1) % n]);
            SetColor(BbEnamelHi);
            for (int i = 0; i < n; i++)
                Tri(c, c + (w[i] - c) * 0.66f, c + (w[(i + 1) % n] - c) * 0.66f);
            for (int i = 0; i < n; i++)
                Line(w[i], w[(i + 1) % n], 1.8f, BbRim);
            V2.Axes(spin - Mathf.PI / 2f, out V2 up, out V2 side);
            Line(c - up * 9f * scale, c + up * 10f * scale, 1.1f, BbTrim.WithAlpha(0.85f));  // the gold cross
            Line(c - side * 6f * scale, c + side * 6f * scale, 1.1f, BbTrim.WithAlpha(0.85f));
            Circle(c, 4.2f * scale, BbBossDark, 12);
            Circle(c, 3.4f * scale, BbBossCol, 12);
            Circle(c + new V2(-1f, -1f), 1.4f * scale, BbBossHi, 8);
        }

        static readonly V2[] BbKitePts = { new V2(0f, -13f), new V2(8f, -11f), new V2(11f, -4f), new V2(8f, 5f), new V2(0f, 15f), new V2(-8f, 5f), new V2(-11f, -4f), new V2(-8f, -11f) };

        /// FxKind.BulwarkThrow: the thrown shield spinning flat along this leg (its light in the 3D view: BkLeg).
        void DrawBulwarkThrowFx(Effect fx)
        {
            V2 to = BbLegEnd(fx, out var owner);
            float time = BbLegTime(fx);
            if (owner != null && BbThrown(owner.Id, out _) == fx)
            {
                V2 at = Game.BbThrowAt(fx.Pos, to, fx.T, time);
                DrawBbKite(at, Time.time * 28.8f, Ef3D ? BkSize : 1f, BbLegZ(fx, fx.T));
                if (!Ef3D)
                    Line(Game.BbThrowAt(fx.Pos, to, Mathf.Max(0f, fx.T - 0.08f), time), at, 3f, Game.BbGlow.WithAlpha(0.5f));
            }
        }

        /// Five Ram pips in an arc under the knight: blue as they fill, all gold at full Ram.
        void DrawBulwarkPips(Player p)
        {
            if (p.BbRam <= 0f && !p.BbBrace)
                return;
            bool full = p.BbRam >= Game.BbRamMax - 0.01f;
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI / 2f + Mathf.Lerp(0.55f, -0.55f, i / 4f);
                V2 at = p.Disp + V2.FromAngle(a) * (p.Def.BodyR + 15f);
                float f = Mathf.Clamp01(p.BbRam / 20f - i);
                if (Ef3D)  // (stones: Views/Models/Indicators.cs)
                {
                    IndGem(at, f > 0f ? 2.4f + 2.2f * f : 3.4f, f > 0f ? (full ? Game.BbGold : Game.BbGlow).WithAlpha(0.6f + 0.4f * f) : new Rgba(0.6f, 0.75f, 0.94f, 0.18f), 10f);
                    continue;
                }
                Circle(at, 3.6f, new Rgba(0.03f, 0.05f, 0.1f, 0.85f), 10);
                Arc(at, 3.6f, 1f, new Rgba(0.6f, 0.75f, 0.94f, 0.5f), 10);
                if (f > 0f)
                    Circle(at, 2.6f * f, full ? Game.BbGold : Game.BbGlow, 10);
            }
        }

        /// From the player loop: the shield held, and the Ram pips.
        void DrawBulwarkHeld(Player p, float t)
        {
            if (!BkHas(p))
                return;
            if (!BkHeld(p) && BbThrown(p.Id, out _) == null)  // (Top-down: before it, and the arc it guards)
            {
                float half = p.BbBrace ? Game.BbBraceHalf : Game.BbGuardHalf;
                Arc(p.Disp, Game.BulwarkRadius(p) + 4f, p.BbBrace ? 3f : 1.6f, Game.BbGlow.Mix(Game.BbGold, p.BbRam / Game.BbRamMax).WithAlpha(0.5f), 24, p.Aim - half, 2f * half);
                DrawBbKite(p.Disp + V2.FromAngle(p.Aim) * 20f, p.Aim - Mathf.PI / 2f, 1f);
            }
            DrawBulwarkPips(p);
        }

        /// FxKind.BulwarkStep from above: the lane a stab or the Spike hits, the Vault's kick.
        void DrawBulwarkStepFx(Effect fx)
        {
            int step = BbStepOf(fx);
            if (Ef3D || step > 4)
                return;
            float q = (fx.T - Game.BbHitAt[step - 1]) / 0.25f;
            if (q < 0f || q >= 1f)
                return;
            V2 d = (fx.Pos2 - fx.Pos).Normalized();
            float len = (fx.Pos2 - fx.Pos).Length;
            if (step == 4)
                Arc(fx.Pos, Mathf.Lerp(24f, len, 1f - (1f - q) * (1f - q)), 6f * (1f - q), Game.BbGlow.WithAlpha(1f - q), 18, d.Angle - 0.7f, 1.4f);
            else
                Line(fx.Pos + d * 20f, fx.Pos + d * len, (step == 3 ? 9f : 5f) * (1f - q), Game.BbGlow.WithAlpha(0.8f * (1f - q)));
        }

        /// FxKind.BulwarkRepulse from above: the cone going out.
        void DrawBulwarkRepulseFx(Effect fx)
        {
            float q = fx.T / 0.4f, half = Game.BbBlastArc * 0.5f * Mathf.Deg2Rad;
            if (Ef3D || q >= 1f)
                return;
            for (int i = 0; i < 3; i++)
                Arc(fx.Pos, (fx.Pos2 - fx.Pos).Length * (1f - (1f - q) * (1f - q)) * (1f - 0.12f * i) + 10f, 7f * (1f - q), (i == 0 ? Game.BbGold : Game.BbGlow).WithAlpha(0.8f * (1f - q)), 24, (fx.Pos2 - fx.Pos).Angle - half, 2f * half);
        }

        /// FxKind.BulwarkBlock from above: a ring where it was stopped or struck.
        void DrawBulwarkBlockFx(Effect fx)
        {
            float q = fx.T / fx.Dur;
            if (!Ef3D && q < 1f)
                Arc(fx.Pos, 4f + (fx.Pos2.Y > 2.5f ? 20f : 10f) * q, 2.4f * (1f - q), (fx.Pos2.Y > 0.5f && fx.Pos2.Y < 1.5f ? Game.BbGold : Game.BbSpark).WithAlpha(1f - q), 14);
        }

        /// A shot sent back (Defs.RepulsedShot): a gold ball with a streak behind it.
        void DrawRepulsedShot(Bullet b)
        {
            V2 tail = b.Vel * -0.032f;
            if (Ef3D)
            {
                BkBall(b.Pos, 24f, tail, 1f, false);
                return;
            }
            Line(b.Pos, b.Pos + tail, 3f, Game.BbGold.WithAlpha(0.5f));
            Circle(b.Pos, 5f, new Rgba(1f, 0.66f, 0.2f), 10);
            Circle(b.Pos, 2.4f, Rgba.White, 8);
        }
    }
}
