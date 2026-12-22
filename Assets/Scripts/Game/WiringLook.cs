using UnityEngine;

namespace Arena
{
    /// The look of wiring in a run (Docs/Wiring.md): levers (a steel post on a base in the wire's colour, its handle thrown left off
    /// and right on, the lamp lit on; the key to flip it when you stand by one), pressure plates on the floor in their wire's colour (a dark steel plate in a lit
    /// frame, sunk and glowing while pressed, the wire's lamp lit while it is powered) and each wired door's hinge pin and coloured edge,
    /// with the arc it swings through while it moves. The door's slab itself is a shifting wall's (ShiftingWallLook.cs).
    public partial class ArenaApp
    {
        static Rgba WireRgba(int worldChannel, float a) => WireInk(worldChannel & 15).ToRgba(a);

        /// Floor pass (under everyone, with the room traps): the pressure plates and levers.
        void DrawWirePlates(float t)
        {
            var w = game.CurrentWorld;
            if (w == null || !game.ExpandingOn)
                return;
            DrawWireLevers(w, t);
            foreach (var p in w.Plates)
            {
                if (!WallSeenAt(p.Mid, (p.Max - p.Min).Length * 0.5f))
                    continue;
                bool on = game.WirePowered(p.Channel), pressed = game.PlatePressed(p);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f);
                var rim = p.Channel > 0 ? WireRgba(p.Channel, 1f) : new Rgba(0.6f, 0.65f, 0.7f, 1f);
                V2 size = p.Max - p.Min;
                FillRect(p.Min.X, p.Min.Y, size.X, size.Y, rim.WithAlpha(on ? 0.16f + 0.06f * pulse : 0.07f));
                float inset = pressed ? 12f : 9f;  // (pressed: the plate sinks into its frame)
                FillRect(p.Min.X + inset, p.Min.Y + inset, size.X - 2f * inset, size.Y - 2f * inset, new Rgba(0.09f, 0.11f, 0.14f, 0.95f));
                FillRect(p.Min.X + inset, p.Min.Y + inset, size.X - 2f * inset, 3f, new Rgba(1f, 1f, 1f, pressed ? 0.03f : 0.08f));  // (its top edge catching the light)
                for (float x = p.Min.X + inset + 14f; x < p.Max.X - inset - 6f; x += 14f)  // (the tread)
                    FillRect(x, p.Min.Y + inset + 6f, 2f, size.Y - 2f * inset - 12f, new Rgba(1f, 1f, 1f, 0.05f));
                V2 a = p.Min, b = new V2(p.Max.X, p.Min.Y), c = p.Max, d = new V2(p.Min.X, p.Max.Y);
                var edge = rim.WithAlpha(on ? 0.95f : 0.55f);
                Line(a, b, 3f, edge); Line(b, c, 3f, edge); Line(c, d, 3f, edge); Line(d, a, 3f, edge);
                V2 lamp = new V2(p.Max.X - 12f, p.Min.Y + 12f);  // (the wire's lamp in its corner)
                Circle(lamp, 5f, new Rgba(0.05f, 0.05f, 0.07f, 1f), 12);
                Circle(lamp, 3.5f, rim.WithAlpha(on ? 1f : 0.25f), 12);
                if (on)
                    Circle(lamp, 9f, rim.WithAlpha(0.18f * pulse), 14);
            }
        }

        void DrawWireLevers(World w, float t)
        {
            for (int i = 0; i < w.Levers.Length; i++)
            {
                var lv = w.Levers[i];
                if (!WallSeenAt(lv.Pos, 30f))
                    continue;
                bool on = game.LeverOn(i);
                var ink = lv.Channel > 0 ? WireRgba(lv.Channel, 1f) : new Rgba(0.6f, 0.65f, 0.7f, 1f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f);
                V2 p = lv.Pos;
                if (on)
                    Circle(p, 30f, ink.WithAlpha(0.1f + 0.05f * pulse), 24);
                PvThingUp(p + new V2(0f, 14f), 18f, 0f, 0.7f);  // (the 3D view: it stands up, Views/Models/ReliefThings.cs)
                FillRect(p.X - 20f, p.Y - 8f, 40f, 22f, new Rgba(0.05f, 0.06f, 0.08f, 1f));  // (the base)
                FillRect(p.X - 18f, p.Y - 6f, 36f, 18f, new Rgba(0.13f, 0.15f, 0.19f, 1f));
                FillRect(p.X - 18f, p.Y - 6f, 36f, 2f, new Rgba(1f, 1f, 1f, 0.08f));
                Line(new V2(p.X - 14f, p.Y + 9f), new V2(p.X + 14f, p.Y + 9f), 2f, ink.WithAlpha(on ? 0.95f : 0.45f));  // (the wire's colour along it)
                V2 dir = V2.FromAngle(-Mathf.PI / 2f + (on ? 0.6f : -0.6f));  // (the handle: thrown right on, left off)
                V2 knob = p + dir * 26f;
                Line(p, knob, 5f, new Rgba(0.05f, 0.06f, 0.08f, 1f));
                Line(p, knob, 3f, new Rgba(0.72f, 0.75f, 0.8f, 1f));
                Circle(knob, 6.5f, new Rgba(0.05f, 0.06f, 0.08f, 1f), 14);
                Circle(knob, 5f, on ? ink : new Rgba(0.85f, 0.3f, 0.3f, 1f), 14);
                Circle(p, 4f, new Rgba(0.05f, 0.06f, 0.08f, 1f), 10);
                V2 lamp = new V2(p.X + 13f, p.Y + 2f);
                Circle(lamp, 3f, ink.WithAlpha(on ? 1f : 0.2f), 10);
                PvFloor();
            }
        }

        /// HUD: by a lever, the key to flip it.
        void DrawLeverHint()
        {
            var me = game.Me;
            if (me == null || me.Downed || !game.ExpandingOn)
                return;
            int i = game.LeverNear(me.Pos);
            if (i < 0)
                return;
            bool on = game.LeverOn(i);
            V2 at = ToUi(game.CurrentWorld.Levers[i].Pos);
            string key = Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant();
            var r = new Rect(at.X - 70f, at.Y - 58f, 140f, 22f);
            Ui.Pill(r, new Color(0f, 0f, 0f, 0.65f));
            Ui.Label(r, key + "   " + (on ? "LEVER OFF" : "LEVER ON"), 11, on ? CrtStyle.Gold : CrtStyle.Head, TextAnchor.MiddleCenter, true);
        }

        /// Over the walls: each wired door's coloured edge, hinge pin, and while it moves the arc its tip runs along.
        void DrawDoorDetails(float t)
        {
            var w = game.CurrentWorld;
            if (w == null || !game.ExpandingOn)
                return;
            foreach (var s in w.Shifts)
            {
                if (!s.IsDoor || !WallSeenAt(s.Hinge, s.Reach))
                    continue;
                var ink = s.DoorChannel > 0 ? WireRgba(s.DoorChannel, 1f) : new Rgba(0.6f, 0.65f, 0.7f, 1f);
                var pose = s.DoorPose(s.DoorOpen);
                V2 dir = V2.FromAngle(pose.Rot), tip = s.Hinge + dir * s.DoorLen;
                PvOnWall((s.Hinge + tip) * 0.5f, (tip - s.Hinge) * 0.5f, 400f);  // (the 3D view: on top of the leaf, Views/Projection)
                Line(s.Hinge + dir * 10f, tip - dir * 4f, 3f, ink.WithAlpha(0.75f));  // (the wire's colour down the leaf)
                PvFloor();
                if (pose.Moving)
                {
                    float a0 = s.DoorAng, sweep = s.DoorSwing * Wiring.SwingAngle;
                    Arc(s.Hinge, s.DoorLen, 1.5f, ink.WithAlpha(0.3f), 20, sweep >= 0f ? a0 : a0 + sweep, Mathf.Abs(sweep));
                }
                PvTall(s.Hinge, 10f, PvWallH + 5f);
                Circle(s.Hinge, 10f, new Rgba(0.05f, 0.06f, 0.08f, 1f), 16);
                Circle(s.Hinge, 7f, ink.WithAlpha(0.9f), 16);
                Circle(s.Hinge, 3f, new Rgba(0.05f, 0.06f, 0.08f, 1f), 10);
                PvFloor();
            }
        }
    }
}
