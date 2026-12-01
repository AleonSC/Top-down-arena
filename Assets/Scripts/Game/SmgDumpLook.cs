using UnityEngine;

namespace Arena
{
    /// The Burst SMG's Mag Dump and overheat (Core/SoldierElementAlts.cs). Drawing only. Both effects carry the gunner's id in
    /// their Radius and follow them:
    ///   - FxKind.MagDump: a ring of rounds behind the gunner emptying as the dump runs (white-hot to orange, each round a tick),
    ///     a burst ring off the muzzle as it starts; the barrels are already white-hot (it's at full spin);
    ///   - FxKind.SmgOverheat: the same strip cherry red and cooling, heat wisps curling off the barrels and a pulsing red halo
    ///     at the muzzle; with Visual effects on the barrel tubes glow red (DrawBurstSmgFx) and steam puffs off them (SmgSteam).
    public partial class ArenaApp
    {
        static readonly Rgba SmgCherry = new Rgba(1f, 0.22f, 0.12f), SmgEmber = new Rgba(0.55f, 0.08f, 0.05f);
        const int MagDumpRounds = 14;  // the ticks on the strip
        const float SmgStripSweep = 2.1f;

        /// How far through the gunner's overheat is right now (0 none / cooled, 1 just overheated), from its effect.
        float SmgOverheatOf(int id)
        {
            foreach (var fx in FxOf(FxKind.SmgOverheat))
                if (Mathf.RoundToInt(fx.Radius) == id && fx.T < fx.Dur)
                    return 1f - fx.T / fx.Dur;
            return 0f;
        }

        /// WorldEffects.cs: FxKind.MagDump.
        void DrawMagDumpFx(Effect fx)
        {
            Player p;
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out p) || p.Downed)
                return;
            float T = fx.T, left = 1f - Mathf.Clamp01(T / fx.Dur);
            V2 c = p.Disp, dir = V2.FromAngle(p.Aim), side = dir.Orthogonal(), m = c + dir * 30f;
            // The rounds left: a strip of ticks behind the gunner, emptying from the top end.
            float r = p.Def.BodyR + 14f, start = p.Aim + MathX.Pi - SmgStripSweep / 2f, step = SmgStripSweep / MagDumpRounds;
            Arc(c, r, 8f, new Rgba(0f, 0f, 0f).WithAlpha(0.45f), 24, start - 0.04f, SmgStripSweep + 0.08f);
            int full = Mathf.CeilToInt(left * MagDumpRounds);
            for (int i = 0; i < MagDumpRounds; i++)
            {
                bool on = i < full;
                float k = i / (float)(MagDumpRounds - 1);
                Rgba col = on ? SmgWhite.Mix(Game.SmgHeat, k) : Game.SmgHeat.WithAlpha(0.2f);
                Arc(c, r, on ? 5.5f : 2f, col, 3, start + i * step + step * 0.15f, step * 0.7f);
            }
            if (!fxOn)
                return;
            // The muzzle: a heat glow and a flame tongue re-struck every round.
            int flick = Mathf.FloorToInt(T * 30f);
            float len = 16f + 12f * RodHash(flick + p.Id * 7), wide = 5f + 2f * RodHash(flick + 3);
            GlowDisc(m, 34f, Game.SmgHeat, 0.55f);
            VTri(m + side * wide, Game.SmgHeat.WithAlpha(0.9f), m + dir * len, Game.SmgHeat.WithAlpha(0f), m - side * wide, Game.SmgHeat.WithAlpha(0.9f));
            VTri(m + side * (wide * 0.5f), Rgba.White, m + dir * (len * 0.6f), SmgWhite.WithAlpha(0.2f), m - side * (wide * 0.5f), Rgba.White);
            for (int j = -1; j <= 1; j += 2)  // side-port jets
                Line(m - dir * 4f, m - dir * 4f + side * (j * (6f + 5f * RodHash(flick + 9 + j))) + dir * 3f, 2f, SmgWhite.WithAlpha(0.8f));
            // Brass pouring out of the port to the right.
            for (int i = 0; i < 7; i++)
            {
                float ph = Mathf.Repeat(T * 4f + i / 7f, 1f), a = RodHash(i * 13 + p.Id) * 0.8f;
                V2 at = c + dir * (6f - 10f * ph) - side * (12f + 34f * ph) + new V2(0f, -18f * Mathf.Sin(ph * MathX.Pi));
                V2 d = V2.FromAngle(ph * 14f + a * 6f) * 2.2f;
                Line(at - d, at + d, 2.4f, SmgBrass.WithAlpha(1f - ph));
            }
            if (T < 0.18f)  // the start: a ring kicked off the muzzle
            {
                float f = T / 0.18f;
                Arc(m, 8f + 30f * EaseOut3(f), 3.5f * (1f - f) + 0.5f, SmgWhite.WithAlpha(1f - f), 22);
                Circle(m, 10f * (1f - f), Rgba.White.WithAlpha(0.85f * (1f - f)), 12);
            }
        }

        static readonly Rgba SmgBrass = new Rgba(0.9f, 0.72f, 0.3f);

        /// WorldEffects.cs: FxKind.SmgOverheat.
        void DrawSmgOverheatFx(Effect fx)
        {
            Player p;
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out p) || p.Downed)
                return;
            float heat = 1f - Mathf.Clamp01(fx.T / fx.Dur), t = fx.T;
            V2 c = p.Disp, dir = V2.FromAngle(p.Aim), side = dir.Orthogonal();
            float r = p.Def.BodyR + 13f, start = p.Aim + MathX.Pi - SmgStripSweep / 2f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
            // The strip: cherry red, draining as it cools, flashing at first.
            Arc(c, r, 6f, new Rgba(0f, 0f, 0f).WithAlpha(0.35f), 24, start, SmgStripSweep);
            Arc(c, r, 4.5f, SmgEmber.Mix(SmgCherry, heat).WithAlpha(0.55f + 0.45f * pulse * heat), 24, start, SmgStripSweep * heat);
            Arc(c, r + 5f, 1.2f, SmgCherry.WithAlpha(0.5f * heat * pulse), 24, start, SmgStripSweep * heat);
            // The muzzle: a red halo pulsing, and heat wisps curling up off the barrels.
            V2 m = c + dir * 24f;
            if (fxOn)
                GlowDisc(m, 30f + 6f * pulse, SmgCherry, 0.5f * heat);
            Circle(m, 5f + 3f * pulse, SmgCherry.WithAlpha(0.35f * heat), 12);
            Arc(m, 9f + 3f * pulse, 1.4f, SmgCherry.WithAlpha(0.6f * heat), 16);
            for (int i = 0; i < 4; i++)
            {
                float ph = Mathf.Repeat(t * 1.6f + i * 0.25f, 1f);
                V2 at = c + dir * (16f + 3f * i) + side * ((i - 1.5f) * 2f);
                V2 prev = at;
                for (int k = 1; k <= 5; k++)
                {
                    float u = k / 5f * ph;
                    V2 pt = at + new V2(Mathf.Sin((u + i * 0.3f) * 9f) * 4f, -u * 34f);
                    Line(prev, pt, 3f * (1f - 0.6f * u), SmgHeatWisp.WithAlpha(0.65f * heat * (1f - ph)));
                    prev = pt;
                }
            }
        }

        static readonly Rgba SmgHeatWisp = new Rgba(0.92f, 0.9f, 0.88f);

        /// Juice, each frame for a Burst SMG (BurstSmgTick): steam puffing off the barrels while it's overheated.
        void SmgSteam(Player p, float heat, float dt)
        {
            if (heat <= 0f || Rnd(0f, 1f) > dt * 40f * heat)
                return;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            float sg = Rnd(0f, 1f) < 0.5f ? -1f : 1f;
            AddPart(new Part { Kind = PDust, Pos = p.Disp + dir * Rnd(14f, 26f) + side * (sg * 3f), Vel = side * (sg * Rnd(8f, 24f)) + new V2(0f, -Rnd(20f, 45f)), Life = Rnd(0.4f, 0.75f), Max = 0.75f, Size = 3.4f, Col = SteamCol });
            if (Rnd(0f, 1f) < 0.25f)
                AddPart(new Part { Kind = PSpark, Pos = p.Disp + dir * 25f, Vel = V2.FromAngle(Rnd(0f, MathX.Tau)) * Rnd(30f, 80f), Life = 0.2f, Max = 0.2f, Size = 1.4f, Col = SmgCherry });
        }
    }
}
