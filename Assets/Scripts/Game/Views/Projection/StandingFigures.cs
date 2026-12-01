using UnityEngine;

namespace Arena
{
    /// First-person figures (FirstPerson.cs): enemies whose top-down drawing reads wrong stood up as a card get a body seen
    /// from the side instead, drawn as an upright sprite (feet on the floor, x across, y up the screen) from the same parts
    /// and colours as their flat look.
    ///   Rioter   (WardenLook.cs) the prisoner in the orange jumpsuit standing: legs running, cuffed fists throwing
    ///            haymakers toward you, the bottle (big, glowing green, drawn over the body) held out or cocked over the head on its wind-up; from behind, the
    ///            number band and the back of the head. The Ball and Chain stoops, its iron ball rolling on the floor
    ///            behind it on a chain from the ankle. The rally ring and the bottle's warning line stay on the floor.
    public partial class ArenaApp
    {
        /// DrawRioterBody in first person (the card PvStand began): the standing prisoner. Leaves the card as it was.
        void PvRioter(Enemy e, V2 pos, float r, Rgba col, float t, V2 f, V2 s, float p)
        {
            float k = r / 12f * 0.8f;  // (drawn for a radius of 12, the Rioter's: about 32 tall, a little above your eyes)
            // Its angle to you: 0 faces you, pi its back; `side` the turn across (+: its right toward your left).
            V2 toCam = new V2(pvCam.x - pos.X, pvCam.y - pos.Y);
            float rel = MathX.Fmod(e.Facing - toCam.Angle + MathX.Pi * 3f, MathX.Tau) - MathX.Pi;
            float front = Mathf.Cos(rel), side = Mathf.Sin(rel);
            float w = 0.6f + 0.4f * Mathf.Abs(front);  // its width: narrower side on
            bool facing = front >= 0f, chain = e.Variant == EnemyVariant.BallAndChain;
            bool bottle = Game.BottleRioter(e), winding = e.Phase == 1 && bottle;

            if (chain)  // the iron ball behind it, on the floor, and the chain to the ankle
            {
                float sway = Mathf.Sin(t * 4.5f + e.Id) * 0.5f;
                V2 ankle = pos - f * r * 0.3f + s * r * 0.25f, ball = pos - f * r * 2.5f + s * (r * 0.9f * sway);
                PvFloor();
                Line(ankle, ball, 2.2f, RioterInk);
                Line(ankle, ball, 1.3f, RioterChain);
                PvStandSprite(ball, r * 0.55f, r * 0.5f);
                Circle(ball, r * 0.5f + RioterInkW, RioterInk, 24);
                Circle(ball, r * 0.5f, RioterIron, 24);
                Circle(ball + new V2(-r * 0.16f, -r * 0.18f), r * 0.14f, new Rgba(0.75f, 0.77f, 0.82f, 0.8f), 12);  // its shine
            }
            if (winding)  // the bottle's landing spot and line, on the floor
            {
                V2 land = pos + f * (Game.BottleSpeed * Game.BottleLife);
                float on = 0.75f + 0.25f * Mathf.Sin(t * 26f + e.Id);
                PvFloor();
                DashedLine(pos + f * r, land, 2.5f, BottleTell.WithAlpha(0.95f * on));
                Arc(land, 13f, 2.5f, BottleTell.WithAlpha(0.9f * on), 24, 0f, MathX.Tau);
                Circle(land, 13f, BottleTell.WithAlpha(0.18f * on), 24);
            }
            if (game.Rallied(e))
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(t * 8f + e.Id);
                PvFloor();
                Arc(pos, r * 1.9f, 2f, new Rgba(1f, 0.75f, 0.25f, 0.55f * pulse), 24, 0f, MathX.Tau);
            }

            PvStandSprite(pos, 0f, 0f);  // (its shadow is PvStand's)
            // Points on the figure: x across (its own right is your left when it faces you), y up from the floor.
            System.Func<float, float, V2> P = (x, y) => new V2(pos.X + x * k, pos.Y - y * k);
            float stoop = chain ? 5f : 0f, lean = side * (chain ? 3f : 1.5f);
            float hipY = 14f, shoulderY = 27f - stoop, headY = 33f - stoop * 1.2f;

            // Legs: running, each foot lifting in turn.
            for (int j = -1; j <= 1; j += 2)
            {
                float lift = Mathf.Max(0f, p * j) * 5f, x = j * 3.6f * w;
                V2 hip = P(x * 0.9f, hipY), foot = P(x + side * lift * 0.6f, lift);
                Cap(hip, foot, 6.4f * k, RioterInk);
                Cap(hip, foot, 4.6f * k, col.Darkened(0.3f));
                Circle(foot, 2.8f * k, RioterInk, 12);  // the shoe
            }
            // The arms behind the body when it turns away, in front of it when it faces you (its fists come at you).
            if (!facing)
                for (int j = -1; j <= 1; j += 2)
                    PvRioterArm(P, j, w, shoulderY, lean, p, col, false, bottle && j == 1, winding && j == 1, k, chain);
            // The body: the jumpsuit, its belt line and (facing away) the number band across the back.
            V2 chest = P(lean * 0.5f, (hipY + shoulderY) * 0.5f + 1f);
            Oval(chest, 8.4f * w * k + RioterInkW, 9.6f * k + RioterInkW, MathX.Pi / 2f, RioterInk);
            Oval(chest, 8.4f * w * k, 9.6f * k, MathX.Pi / 2f, col);
            Cap(P(-6.5f * w + lean * 0.3f, hipY + 2f), P(6.5f * w + lean * 0.3f, hipY + 2f), 1.4f * k, col.Darkened(0.4f));
            if (!facing)
                Cap(P(-6f * w + lean * 0.5f, shoulderY - 3f), P(6f * w + lean * 0.5f, shoulderY - 3f), 2.6f * k, RioterNumber);
            else
            {
                FillRect(chest.X + (2.2f - 0.6f) * k * w, chest.Y - 4.6f * k, 3.4f * k * w, 2.4f * k, RioterNumber);  // the number patch
                Cap(P(-2.4f * w + lean, shoulderY - 0.5f), P(2.4f * w + lean, shoulderY - 0.5f), 1.6f * k, col.Darkened(0.35f));  // the collar
            }
            // The head: shaved for the Ball and Chain, dark hair for the Brawler; a face when it looks your way.
            V2 head = P(lean + side * 1.2f, headY + 3.6f);
            float hr = (chain ? 4.1f : 4.6f) * k;
            var hair = chain ? new Rgba(0.55f, 0.42f, 0.34f, 0.6f) : new Rgba(0.4f, 0.28f, 0.2f, 0.95f);
            Circle(head, hr + RioterInkW, RioterInk, 20);
            Circle(head, hr, RioterSkin, 20);
            if (!facing)
                Circle(head + new V2(0f, hr * 0.12f), hr * 0.92f, hair, 20);
            else
            {
                float fx = side * -hr * 0.45f;  // the face turns with it
                Ellipse(head + new V2(fx * 0.3f, -hr * 0.55f), hr * 0.95f, hr * 0.5f, 0f, hair, 16);  // the hair on top
                for (int j = -1; j <= 1; j += 2)
                {
                    V2 eye = head + new V2(fx + j * hr * 0.36f * front, -hr * 0.02f);
                    Line(eye + new V2(-hr * 0.22f, -hr * 0.3f - j * hr * 0.06f), eye + new V2(hr * 0.22f, -hr * 0.3f + j * hr * 0.06f), 1.1f * k, RioterInk);  // a scowl
                    Circle(eye, 0.8f * k, RioterInk, 6);
                }
                Line(head + new V2(fx - hr * 0.25f, hr * 0.45f), head + new V2(fx + hr * 0.25f, hr * 0.45f), 0.9f * k, RioterInk.WithAlpha(0.7f));  // the mouth
            }
            if (facing)
                for (int j = -1; j <= 1; j += 2)
                    PvRioterArm(P, j, w, shoulderY, lean, p, col, true, bottle && j == 1, winding && j == 1, k, chain);
            if (bottle)  // big, over everything, with a green glow behind it, so a bottle Rioter stands out in a pack (as WardenLook.cs)
            {
                Circle(pvBottleAt, 9f * k, BottleTell.WithAlpha(0.16f), 20);
                Circle(pvBottleAt, 6f * k, BottleTell.WithAlpha(0.22f), 20);
                DrawBottle(pvBottleAt, pvBottleAng, 12f * k);
            }
            PvCardAgain(pos, r);  // back to its card for what DrawEnemy adds after the body
        }

        /// One arm of the standing Rioter: side j (+1 its right), the fist punching toward you in turn, or holding the bottle.
        void PvRioterArm(System.Func<float, float, V2> P, int j, float w, float shoulderY, float lean, float p, Rgba col, bool facing,
            bool bottle, bool winding, float k, bool chain)
        {
            float sx = (facing ? -j : j) * 8f * w;  // its right arm is on your left when it faces you
            float punch = chain ? 0f : Mathf.Max(0f, p * j);
            V2 shoulder = P(sx + lean, shoulderY - 1f);
            float hx = sx * (1.15f - 0.75f * punch), hy = shoulderY - 12f + punch * 9f + (chain ? -4f : 0f);
            float fist = 2.9f * (1f + (facing ? 0.45f : -0.2f) * punch);  // nearer you, it grows
            if (bottle)
            {
                hx = sx * (winding ? 0.7f : 1.25f);
                hy = winding ? shoulderY + 12f : shoulderY - 8f;
                fist = 2.9f;
            }
            V2 hand = P(hx + lean * 0.5f, hy);
            RioterArm(shoulder, hand, 4.4f * k, col);
            Circle(hand, fist * k + RioterInkW, RioterInk, 16);
            Circle(hand, fist * k, RioterSkin, 16);
            Line(hand + new V2(-fist * k, fist * 0.6f * k), hand + new V2(fist * k, fist * 0.6f * k), 1.3f * k, RioterChain);  // the cuff
            if (bottle)  // drawn by PvRioter last, over the body (seen from behind the arm is behind it)
            {
                pvBottleAt = hand + new V2(0f, -6f * k);
                pvBottleAng = -MathX.Pi / 2f + (winding ? 0.4f * j : 0f);
            }
        }

        V2 pvBottleAt;
        float pvBottleAng;
    }
}
