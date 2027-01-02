using UnityEngine;

namespace Arena
{
    /// How the Lich's legendaries look (LichLoot.cs): your Wailing Spirits are its own (DrawWailingSpirit), circling
    /// you and stretching out as they dive; Bone Prison is its ring of rib bones (DrawBonePrison) with the gold
    /// chevron in the gap facing you, a soul pulse running inward each time the bones fire; Grave Hands' graves are
    /// little cousins of its graves (DrawGrave): a mound of earth, a leaning headstone and its glowing rune, with bony
    /// fingers creeping up as the grave waits.
    public partial class ArenaApp
    {
        readonly LichSpirit lootSpirit = new LichSpirit();
        readonly BonePrison lootPrison = new BonePrison();

        void DrawWailSpirit(Minion m, float t)
        {
            Player owner;
            V2 mid = game.Players.TryGetValue(m.Owner, out owner) ? owner.Disp : m.Disp;
            lootSpirit.Pos = m.Disp;
            lootSpirit.Diving = m.Wind > 0.5f;
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedMinions.cs)
                return;
            DrawWailingSpirit(lootSpirit, (int)((uint)m.Id % 12), mid, t);
        }

        void DrawBonePrisonZone(Zone z, float t)
        {
            if (CfLook && AbMade("PrisonRib"))
            {
                CfRibcage(z);  // (Views/Models/CardBossMoves.cs)
                return;
            }
            float age = z.Duration - z.T;
            float up = Mathf.Clamp01(age / Game.BoneRise), sink = Mathf.Clamp01(z.T / 0.35f);
            lootPrison.Center = z.Pos;
            lootPrison.Gap = z.Aim;
            lootPrison.T = Game.PrisonRise * Mathf.Min(up, sink) * 0.999f;  // (below PrisonRise: rising, never the Lich's spent grey)
            Circle(z.Pos, z.Radius - 4f, SpiritCol.WithAlpha(0.05f * up * sink), 40);
            if (up >= 1f)  // the bones firing: a soul ring rushing inward every BoneEvery s
            {
                float k = MathX.Fmod(age - Game.BoneRise, Game.BoneEvery) / Game.BoneEvery;
                Arc(z.Pos, (z.Radius - 10f) * (1f - k), 3f * (1f - k) + 1f, SpiritCol.WithAlpha(0.55f * (1f - k) * sink), 40);
            }
            DrawBonePrison(lootPrison, t);
        }

        void DrawGraveZone(Zone z, float t)
        {
            float age = z.Duration - z.T, rise = Mathf.Clamp01(age / 0.3f), fade = Mathf.Clamp01(z.T / 0.6f), a = rise * fade;
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * 3f + z.Id);
            V2 g = z.Pos;
            GlowDisc(g, 30f, SoulCol, 0.12f * a * pulse);
            Ellipse(g + new V2(0f, 4f), 17f, 11f, 0f, new Rgba(0f, 0f, 0f, 0.35f * a), 16);
            if (MsThings)  // (the 3D view: its models, Views/Models/SculptedDeployables.cs)
            {
                MsHeadstone(z.Id * 2 + 1, g - new V2(0f, 8f), 0.46f, z.Aim, SoulCol, pulse, a, rise);
                MsGraveHands(z, a, pulse, Mathf.Clamp01(age / 3f), t);
                return;
            }
            Ellipse(g + new V2(0f, 2f), 15f, 9f, 0f, LSoil.WithAlpha(a), 16);
            Ellipse(g + new V2(-2f, 0f), 10f, 6f, 0f, LSoilHi.WithAlpha(a), 12);
            Line(g + new V2(-7f, -1f), g + new V2(0f, 4f), 1.4f, SoulCol.WithAlpha(0.6f * a * pulse));
            Line(g + new V2(0f, 4f), g + new V2(7f, 1f), 1.4f, SoulCol.WithAlpha(0.6f * a * pulse));
            // the headstone behind the mound, leaning, with its rune
            V2 up = V2.FromAngle(-MathX.Pi / 2f + z.Aim), side = up.Orthogonal();
            V2 foot = g - new V2(0f, 6f) * rise;
            SetColor(LStone.WithAlpha(a));
            Quad(foot - side * 7f, foot + side * 7f, foot + side * 7f + up * 14f * rise, foot - side * 7f + up * 14f * rise);
            Arc(foot + up * 14f * rise, 7f, 7f, LStone.WithAlpha(a), 12, up.Angle - MathX.Pi / 2f, MathX.Pi);
            V2 rune = foot + up * 12f * rise;
            Arc(rune, 3f, 1.3f, SoulCol.WithAlpha(a * pulse), 10);
            Line(rune - up * 5f, rune + up * 5f, 1.4f, SoulCol.WithAlpha(a * pulse));
            // bony fingers creeping up out of the earth, a little more the longer it waits
            float reach = Mathf.Clamp01(age / 3f);
            for (int k = -1; k <= 1; k++)
                Line(g + new V2(k * 5f, 6f), g + new V2(k * 6f, 6f - (3f + 4f * reach) * (2 - Mathf.Abs(k))), 2.2f, BoneCol.WithAlpha(0.7f * a));
        }
    }
}
