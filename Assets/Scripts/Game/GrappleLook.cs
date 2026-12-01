using UnityEngine;

namespace Arena
{
    /// The Grapple card's rope and hook (Core/Grapple.cs, FxKind.GrappleHook): the hook flies out from its owner with the rope
    /// snaking behind it, snaps taut as it catches (a gold claw biting in), then either holds while its owner is reeled in, comes
    /// back with a yanked enemy, or comes back empty.
    public partial class ArenaApp
    {
        void DrawGrappleFx(Effect fx)
        {
            int code = Mathf.RoundToInt(fx.Radius), id = code / 10, kind = code % 10;
            Player owner;
            game.Players.TryGetValue(id, out owner);
            V2 o = owner != null && !owner.Downed ? owner.Disp : fx.Pos;
            V2 span = fx.Pos2 - fx.Pos;
            float len = span.Length, flight = Mathf.Max(0.02f, len / Game.GrappleSpeed), c = fx.T;
            V2 dir = len > 0.5f ? span / len : V2.FromAngle(0f);
            V2 tip;
            float slack;  // 1: a loose rope while it flies, 0: taut
            if (c < flight)
            {
                tip = fx.Pos + span * (c / flight);
                slack = 1f - c / flight * 0.6f;
            }
            else
            {
                float k = Mathf.Clamp01((c - flight) / Game.GrappleBack);
                bool back = kind == Game.GrappleMiss || kind == Game.GrappleYank;
                tip = back ? fx.Pos2 + (o - fx.Pos2) * k : fx.Pos2;
                slack = kind == Game.GrappleMiss ? 0.5f * k : 0f;
                if (back && k >= 1f)
                    return;
                if (!back && o.DistanceTo(tip) < 26f)
                    return;  // reeled all the way in
            }
            var ink = Game.GrappleInk;
            var rope = new Rgba(0.62f, 0.48f, 0.3f);
            V2 rv = tip - o;
            float rl = rv.Length;
            V2 side = rl > 0.5f ? new V2(-rv.Y, rv.X) / rl : V2.Zero;
            const int Segs = 14;
            V2 prev = o;
            for (int i = 1; i <= Segs; i++)  // the rope: a sine snake that straightens as it pulls taut
            {
                float u = i / (float)Segs;
                float wave = Mathf.Sin(u * 9f - c * 40f) * 6f * slack * Mathf.Sin(u * Mathf.PI);
                V2 at = o + rv * u + side * wave;
                Line(prev, at, 2.6f, rope.WithAlpha(0.9f));
                Line(prev, at, 1f, ink.WithAlpha(0.55f));
                prev = at;
            }
            // The hook: a gold head and three claws, opening while it flies, biting shut as it catches.
            float open = c < flight ? 0.75f : 0.35f;
            float a = dir.Angle;
            Circle(tip, 4f, ink, 10);
            for (int s = -1; s <= 1; s++)
            {
                V2 claw = V2.FromAngle(a + s * open);
                Line(tip, tip + claw * 9f, 2.2f, ink.Mix(Rgba.White, 0.25f));
            }
            if (c >= flight && c < flight + 0.12f && kind != Game.GrappleMiss)  // the catch: a bright bite
                Arc(tip, 8f + 60f * (c - flight), 2f, Rgba.White.WithAlpha(1f - (c - flight) / 0.12f), 16);
        }
    }
}
