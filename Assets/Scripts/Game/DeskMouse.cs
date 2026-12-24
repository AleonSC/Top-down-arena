using UnityEngine;

namespace Arena
{
    /// The cream 3D desk's mouse (owner, Dec 24: "an actual mouse on the right instead of that trackpad thing"): a boxy two-button one on
    /// the mat right of the keyboard, its lead running round to the back of the drive. It slides as your own mouse moves, its shadow with it and
    /// its lead bending, and its left button dips as you click. Its shape and look are Blender's (Tools/Blender/Desk/desk.py `mouse`); the old
    /// desk keeps its trackpad (DeskTrackpad.cs).
    public partial class ArenaApp
    {
        const float DeskMouseX = 0.11f, DeskMouseZ = 0.09f;  // how far it slides from its place: clear of the keyboard, on the mat
        const float DeskMouseDip = 0.014f;
        Vector2 deskMouseAt;
        float deskMousePress;
        static readonly string[] DeskMouseParts = { "mouse", "button", "lead", "shade" };

        void TickDeskMouse(float dt)
        {
            float u = Mathf.Clamp(Input.mousePosition.x / Mathf.Max(1, UnityEngine.Screen.width) * 2f - 1f, -1f, 1f);
            float v = Mathf.Clamp(Input.mousePosition.y / Mathf.Max(1, UnityEngine.Screen.height) * 2f - 1f, -1f, 1f);
            float k = 1f - Mathf.Exp(-dt * 18f);  // a hair behind the hand
            deskMouseAt += (new Vector2(u * DeskMouseX, v * DeskMouseZ) - deskMouseAt) * k;
            deskMousePress = Mathf.MoveTowards(deskMousePress, Input.GetMouseButton(0) ? 1f : 0f, dt * 14f);
            foreach (var name in DeskMouseParts)
                if (creamParts.TryGetValue(name, out var m))
                    m.SetVector("_Move", new Vector4(deskMouseAt.x, name == "button" ? -DeskMouseDip * deskMousePress : 0f, deskMouseAt.y, 0f));
        }
    }
}
