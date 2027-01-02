using UnityEngine;

namespace Arena
{
    /// How the Colossus's legendaries look (ColossusLoot.cs): the Stone Sentinel is the Colossus's own body
    /// (ColossusBodyLook.cs) a third of its size, with a ring under it that fills as it winds up a stomp; Meteor Call's
    /// meteors fall toward growing shadows like the Colossus's, and leave its pillars; Fault Line is its fissure
    /// (DrawCrack), rippling out along your dodge and heaving just before it erupts.
    public partial class ArenaApp
    {
        const float SentinelDrawR = 30f;  // the body's drawn radius (its hit radius is smaller)
        readonly Enemy sentinelBody = new Enemy();  // a stand-in to draw the Colossus's body from (no fight state: its plain look)
        readonly ColCrack faultCrack = new ColCrack();

        /// A Stone Sentinel: a little Colossus, the owner's colour under its feet, its stomp's reach filling in as it
        /// winds up (lifting a little before it lands), dazed and dimmed while staggered.
        void DrawStoneSentinel(Minion m, float t)
        {
            Player owner;
            var mark = game.Players.TryGetValue(m.Owner, out owner) ? owner.Def.Color : Rgba.White;
            int stacks = owner != null ? Mathf.Max(1, owner.Stats.Sentinel) : 1;
            float reach = Game.SentinelReach(stacks), wind = m.Wind;
            Circle(m.Disp, SentinelDrawR + 8f, mark.WithAlpha(0.14f), 22);
            Arc(m.Disp, SentinelDrawR + 7f, 2f, mark.WithAlpha(0.7f), 26);
            if (wind > 0f)  // the stomp coming: a sandstone ring closing out to its reach, with its edge sharpening
            {
                Circle(m.Disp, reach * wind, Stone.WithAlpha(0.1f * wind), 40);
                for (int i = 0; i < 24; i++)
                    Arc(m.Disp, reach, 2.5f, Stone.WithAlpha(0.25f + 0.6f * wind), 3, MathX.Tau * i / 24f + t * 0.8f, MathX.Tau / 48f);
            }
            sentinelBody.Disp = m.Disp;
            sentinelBody.Facing = m.Aim;
            V2 at = m.Disp - new V2(0f, Mathf.Sin(Mathf.Clamp01(wind) * Mathf.PI * 0.5f) * 6f);  // it rises up onto its toes
            if (!MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedSummons.cs)
                DrawColossusBody(sentinelBody, at, SentinelDrawR, t);
            if (m.GuardFrac <= 0f)  // staggered: dimmed, with dizzy stars
            {
                Circle(m.Disp, SentinelDrawR, new Rgba(0.1f, 0.1f, 0.12f, 0.4f), 18);
                PvOverMinion(m, 62f);
                for (int k = 0; k < 3; k++)
                    Polygon(m.Disp + new V2(Mathf.Cos(t * 5f + k * 2.1f) * 14f, Mathf.Sin(t * 5f + k * 2.1f) * 5f - 22f), 3.5f, 5, t * 4f, new Rgba(1f, 0.85f, 0.35f));
            }
            else if (m.GuardFrac < 0.999f)  // worn: how much more it can block
            {
                V2 bar = m.Disp + new V2(-14f, SentinelDrawR + 8f);
                Line(bar, bar + new V2(28f, 0f), 4f, new Rgba(0f, 0f, 0f, 0.6f));
                Line(bar, bar + new V2(28f * m.GuardFrac, 0f), 2.5f, Stone);
            }
        }

        /// A Meteor Call meteor: its shadow darkening and its rim blinking as it comes, and the burning rock falling
        /// toward it from the sky with a smoke trail (the Colossus's meteors: DrawColossusAir).
        void DrawMeteorCall(Zone z, float t)
        {
            if (CfLook)
                return;  // (a stone fist's mark: CfFistMark, Views/Models/CardBossMoves.cs)
            float k = Mathf.Clamp01(1f - z.T / Mathf.Max(0.01f, z.Duration)), blink = k > 0.7f ? 0.6f + 0.4f * Mathf.Sin(t * 30f) : 1f;
            Circle(z.Pos, z.Radius * (0.3f + 0.7f * k), new Rgba(0f, 0f, 0f, 0.22f + 0.33f * k), 28);
            Arc(z.Pos, z.Radius, 2.5f, Magma.WithAlpha(0.85f * blink), 32);
            V2 from = V2.FromAngle(z.Aim) * 340f;
            float fall = 1f - k * k;  // slow high up, fast at the end
            if (Ef3D)  // (down out of the sky, a little from the side)
            {
                float high = 14f + 420f * fall;
                V2 lean = from * (0.3f / 420f);
                for (int q = 1; q <= 7; q++)
                    EfPuff(z.Pos + lean * (high + q * 17f) + new V2(TH(q * 3.1f + z.Id) - 0.5f, TH(q * 5.3f) - 0.5f) * 12f, high + 10f + q * 17f, 21f - q * 1.6f, q < 3 ? Magma.WithAlpha(0.5f - q * 0.12f) : new Rgba(0.35f, 0.3f, 0.28f, 0.55f - q * 0.06f));
                V2 at = z.Pos + lean * high;
                EfUp(high + 10f);
                EfPuff(at, high + 10f, 40f, Magma.WithAlpha(0.3f));
                if (AbMade("Meteor"))
                    AbMeteor(z.Id, at, high + 10f, lean, 21f, t);  // (AbilityStones.cs)
                else
                    EfRock(at, 21f, t * 0.6f + z.Id, new Rgba(0.2f, 0.09f, 0.06f), new Rgba(0.38f, 0.17f, 0.1f), new Rgba(0.62f, 0.27f, 0.12f), new Rgba(1f, 0.67f, 0.27f, 0.8f + 0.2f * Mathf.Sin(t * 20f)), 1f);
                EfUp(EfHand);
                return;
            }
            V2 rock = z.Pos + from * fall;
            for (int q = 1; q <= 5; q++)  // smoke and embers behind it
            {
                V2 back = rock + from.Normalized() * (q * 14f);
                Circle(back + new V2(TH(q * 3.1f + z.Id) - 0.5f, 0f) * 10f, 9f - q, new Rgba(0.35f, 0.3f, 0.28f, 0.45f - q * 0.07f), 8);
            }
            float r = 20f;
            Circle(rock, r * 1.8f, Magma.WithAlpha(0.18f), 16);
            Polygon(rock, r, 6, t * 3f + z.Id, new Rgba(0.35f, 0.16f, 0.1f));
            Arc(rock, r, 3f, Magma, 16);
            Circle(rock, r * 0.45f, new Rgba(1f, 0.67f, 0.27f, 0.7f + 0.3f * Mathf.Sin(t * 20f)), 12);
        }

        /// A cave-in pillar: the Colossus's pillar, dropping in as the meteor lands, cracking as enemy bullets wear it
        /// and flickering just before it crumbles.
        void DrawCaveIn(Zone z, float t)
        {
            float age = z.Duration - z.T, drop = Mathf.Clamp01(age / 0.18f);
            V2 at = z.Pos - new V2(0f, (1f - drop) * 40f);
            Circle(z.Pos + new V2(0f, 6f), z.Radius + 4f, new Rgba(0f, 0f, 0f, 0.4f * drop), 20);
            if (MsThings)  // (the 3D view: its model, Views/Models/SculptedDeployables.cs)
            {
                if (!CfFist(z))  // (Views/Models/CardBossMoves.cs)
                    MsCaveIn(z, drop);
                return;
            }
            Polygon(at, z.Radius, 7, z.Aim, new Rgba(0.43f, 0.35f, 0.27f));
            Polygon(at - new V2(2f, 3f), z.Radius * 0.62f, 7, z.Aim + 0.3f, new Rgba(0.56f, 0.46f, 0.35f));
            if (z.GuardFrac < 0.6f)  // cracks spreading as it wears
                for (int i = 0; i < 3; i++)
                {
                    float a = z.Aim + i * 2.1f;
                    Line(at + V2.FromAngle(a) * 3f, at + V2.FromAngle(a + 0.3f) * z.Radius * (1.1f - z.GuardFrac), 2f, new Rgba(0.15f, 0.1f, 0.07f, 0.9f));
                }
            Arc(at, z.Radius, 3f, z.T < 0.6f ? new Rgba(1f, 0.86f, 0.7f, 0.5f + 0.5f * Mathf.Sin(t * 30f)) : Stone, 20);
        }

        /// A Fault Line: the Colossus's fissure rippling out along your dodge, then heaving until it
        /// erupts (the eruption is its effect).
        void DrawFaultLine(Zone z)
        {
            float age = z.Duration - z.T;
            faultCrack.From = z.Pos;
            faultCrack.Ang = z.Aim;
            faultCrack.Max = z.Radius;
            faultCrack.Len = z.Radius * Mathf.Clamp01(age / 0.12f);
            DrawCrack(faultCrack, Game.FaultHalfW);
        }
    }
}
