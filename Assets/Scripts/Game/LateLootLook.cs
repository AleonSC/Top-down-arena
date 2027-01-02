using UnityEngine;

namespace Arena
{
    /// Where the last six bosses' legendaries (Core/LateLoot.cs) are drawn from: one line in WorldEnemies.cs for their
    /// minions and one for their zones; each boss's looks are in its own file (ColossusLootLook.cs, ...).
    public partial class ArenaApp
    {
        /// FxKind.LootStreak: a cut of light from Pos to Pos2 (Salute's dash, Hanging Blades' shots, ...): a wide soft
        /// band, a hot white core, and a glint running along it, all thinning and fading as it goes (f: 0 to 1).
        void DrawLootStreak(Effect fx, float f, float t)
        {
            if (fx.Radius < 0f)
            {
                DrawLootTeeth(fx, f);
                return;
            }
            if (CfRodBolt(fx) || CfSaluteStreak(fx))
                return;  // (drawn their own way: Views/Models/CardBossMoves.cs)
            float k = 1f - f, w = fx.Radius * (0.4f + 0.6f * k);
            V2 a = fx.Pos, b = fx.Pos2;
            Line(a, b, w * 2.6f, fx.Color.WithAlpha(0.18f * k));
            Line(a, b, w, fx.Color.WithAlpha(0.85f * k));
            Line(a, b, w * 0.35f, new Rgba(1f, 1f, 1f, 0.95f * k));
            V2 glint = V2.Lerp(a, b, Mathf.Clamp01(f * 2.2f));
            Circle(glint, w * 1.3f, new Rgba(1f, 1f, 1f, 0.7f * k), 10);
        }

        /// A negative-width LootStreak: a row of the Devourer's teeth from Pos to Pos2, pointing to the row's left
        /// (Orthogonal), snapping in that way over the first third and fading after (Jaws, DevourerLoot.cs).
        void DrawLootTeeth(Effect fx, float f)
        {
            V2 a = fx.Pos, b = fx.Pos2, dir = (b - a).Normalized(), n = dir.Orthogonal();
            float snap = Mathf.Clamp01(f / 0.3f), fade = 1f - Mathf.Clamp01((f - 0.5f) / 0.5f), size = -fx.Radius;
            V2 shift = -n * (size * 1.6f * (1f - snap));
            int teeth = Mathf.Max(3, Mathf.RoundToInt(a.DistanceTo(b) / (size * 1.1f)));
            SetColor(new Rgba(0.45f, 0.06f, 0.12f, 0.8f * fade));
            Quad(a + shift - n * size * 0.5f, b + shift - n * size * 0.5f, b + shift - n * size * 0.1f, a + shift - n * size * 0.1f);  // the gum
            for (int i = 0; i < teeth; i++)
                Tooth(V2.Lerp(a, b, (i + 0.5f) / teeth) + shift - n * size * 0.2f, n.Angle, size, fade);
        }

        /// A minion of these cards: drawn, true; anything else, false.
        bool DrawLateMinion(Minion m, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.StoneSentinel:
                    DrawStoneSentinel(m, t);  // ColossusLootLook.cs
                    return true;
                case MinionKind.MaskedDouble:
                    DrawMaskDouble(m, t);  // DuelistLootLook.cs
                    return true;
                case MinionKind.WailingSpirit:
                    DrawWailSpirit(m, t);  // LichLootLook.cs
                    return true;
                case MinionKind.StormOrb:
                    DrawStormOrb(m, t);  // HeraldLootLook.cs
                    return true;
                case MinionKind.TunnelWorm:
                    DrawTunnelWorm(m, t);  // DevourerLootLook.cs
                    return true;
                case MinionKind.BileBall:
                    DrawBileBall(m, t);
                    return true;
                case MinionKind.Echo:
                    DrawEclipseEcho(m, t);  // EclipseLootLook.cs
                    return true;
            }
            return false;
        }

        /// A zone of these cards (no timer ring: each shows its own time): drawn, true; anything else, false.
        bool DrawLateZone(Zone z, float t)
        {
            switch (z.Kind)
            {
                case ZoneKind.MeteorCall:
                    DrawMeteorCall(z, t);  // ColossusLootLook.cs
                    return true;
                case ZoneKind.CaveInPillar:
                    DrawCaveIn(z, t);
                    return true;
                case ZoneKind.FaultLine:
                    DrawFaultLine(z);
                    return true;
                case ZoneKind.HangingBlade:
                    DrawHangingBlade(z, t);  // DuelistLootLook.cs
                    return true;
                case ZoneKind.BonePrison:
                    DrawBonePrisonZone(z, t);  // LichLootLook.cs
                    return true;
                case ZoneKind.Grave:
                    DrawGraveZone(z, t);
                    return true;
                case ZoneKind.LightningRod:
                    DrawStormRod(z, t);  // HeraldLootLook.cs
                    return true;
                case ZoneKind.CalmEye:
                    DrawCalmEye(z, t);
                    return true;
                case ZoneKind.Swallow:
                    DrawSwallowCone(z, t);  // DevourerLootLook.cs
                    return true;
                case ZoneKind.Totality:
                    DrawTotalityZone(z, t);  // EclipseLootLook.cs
                    return true;
            }
            return false;
        }
    }
}
