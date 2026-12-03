using UnityEngine;

namespace Arena
{
    /// The Wiki key's eyedropper on the text side (WikiPick.cs is the rest): every Ui.Label goes through Shown, which notes the
    /// smallest text under the pointer while picking and outlines the one picked last frame.
    public static partial class Ui
    {
        // Every label and button goes through Shown: while picking it notes the smallest text under the mouse
        // and outlines the one picked last frame.

        public static bool PickText;   // picking is on
        public static string Hovered;  // the text under the mouse, as the code draws it (before any edit)
        static Rect hoveredRect, pickRect;
        static string pickText;
        static float pickArea;
        static bool outlined;

        /// Call at the start of each OnGUI pass.
        public static void BeginPick()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            pickText = null;
            pickArea = float.MaxValue;
            outlined = false;
        }

        /// Call once everything pickable is drawn.
        public static void EndPick()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Hovered = PickText ? pickText : null;
            hoveredRect = pickRect;
        }

        public static string Shown(Rect r, string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            if (PickText && Event.current.type == EventType.Repaint)
            {
                if (text == Hovered && !outlined && r.x == hoveredRect.x && r.y == hoveredRect.y && r.width == hoveredRect.width && r.height == hoveredRect.height)
                {
                    outlined = true;
                    var old = Alpha;
                    Alpha = 1f;
                    Fill(new Rect(r.x - 2f, r.y - 1f, r.width + 4f, r.height + 2f), CrtStyle.Gold.WithAlpha(0.16f));
                    Fill(new Rect(r.x - 2f, r.y - 1f, r.width + 4f, 1.5f), CrtStyle.Gold);
                    Fill(new Rect(r.x - 2f, r.yMax - 0.5f, r.width + 4f, 1.5f), CrtStyle.Gold);
                    Fill(new Rect(r.x - 2f, r.y - 1f, 1.5f, r.height + 2f), CrtStyle.Gold);
                    Fill(new Rect(r.xMax + 0.5f, r.y - 1f, 1.5f, r.height + 2f), CrtStyle.Gold);
                    Alpha = old;
                }
                float a = r.width * r.height;
                if (a < pickArea && r.Contains(Event.current.mousePosition) && HasLetter(text))
                {
                    pickArea = a;
                    pickText = text;
                    pickRect = r;
                }
            }
            return text;
        }

        static bool HasLetter(string s)
        {
            foreach (char c in s)
                if (char.IsLetter(c))
                    return true;
            return false;
        }
    }
}
