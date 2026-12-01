using UnityEngine;

namespace Arena
{
    /// The Grapple card's rope and hook (Core/Grapple.cs, FxKind.GrappleHook): the hook flies out from its owner with the rope
    /// snaking behind it, snaps taut as it catches (a gold claw biting in), then either holds taut while its owner swings on it
    /// (following a heavy enemy or boss it bit), comes back with a yanked enemy, or comes back empty. When the owner lets go a
    /// GrappleLet effect follows: the rope goes slack and whips back to them, and the swing's rope stops drawing.
    public partial class ArenaApp
    {
        void DrawGrappleFx(Effect fx)
        {
            int id, kind, target;
            Game.GrappleDecode(fx.Radius, out id, out kind, out target);
            Player owner;
            game.Players.TryGetValue(id, out owner);
            V2 o = owner != null && !owner.Downed ? owner.Disp : fx.Pos;
            V2 span = fx.Pos2 - fx.Pos;
            float len = span.Length, flight = Mathf.Max(0.02f, len / Game.GrappleSpeed), c = fx.T;
            V2 dir = len > 0.5f ? span / len : V2.FromAngle(0f);
            V2 tip;
            float slack;  // 1: a loose rope while it flies, 0: taut
            if (kind == Game.GrappleLet)
            {
                float k = Mathf.Clamp01(c / Game.GrappleBack);  // let go: whipping back to its owner
                if (k >= 1f)
                    return;
                tip = fx.Pos2 + (o - fx.Pos2) * k;
                slack = 0.3f + 0.7f * k;
                flight = 0f;
            }
            else if ((kind == Game.GrappleWall || kind == Game.GrappleReel) && (owner == null || owner.Downed || GrappleLetAfter(fx, id)))
                return;  // its owner let go (the GrappleLet effect draws it coming back)
            else if (c < flight)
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
                Enemy held;
                if (!back && target >= 0 && game.Enemies.TryGetValue(target, out held))
                {
                    V2 toward = o - held.Disp;
                    tip = held.Disp + (toward.IsZero ? -dir : toward.Normalized()) * held.Radius;  // biting the heavy as it moves
                    dir = (tip - o).IsZero ? dir : (tip - o).Normalized();
                }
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
            float open = kind == Game.GrappleLet ? 0.75f : c < flight ? 0.75f : 0.35f;
            float a = dir.Angle;
            Circle(tip, 4f, ink, 10);
            for (int s = -1; s <= 1; s++)
            {
                V2 claw = V2.FromAngle(a + s * open);
                Line(tip, tip + claw * 9f, 2.2f, ink.Mix(Rgba.White, 0.25f));
            }
            if (kind != Game.GrappleLet && c >= flight && c < flight + 0.12f && kind != Game.GrappleMiss)  // the catch: a bright bite
                Arc(tip, 8f + 60f * (c - flight), 2f, Rgba.White.WithAlpha(1f - (c - flight) / 0.12f), 16);
        }

        /// Has `owner` let go of the rope since `fx` was fired (a younger GrappleLet effect of theirs)?
        bool GrappleLetAfter(Effect fx, int owner)
        {
            foreach (var e in game.Effects)
            {
                if (e.Kind != FxKind.GrappleHook || e.T >= fx.T)
                    continue;
                int id, kind, target;
                Game.GrappleDecode(e.Radius, out id, out kind, out target);
                if (id == owner && kind == Game.GrappleLet)
                    return true;
            }
            return false;
        }
    }
}
