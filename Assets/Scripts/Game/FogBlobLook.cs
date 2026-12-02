using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Enemies in the room fog (RoomFog.cs): an unseen room shows no bodies, only a soft blob of light per enemy type in it, at that
    /// type's middle, in the type's own fog colour (FogColorOf: one fixed colour each, only used here), growing with how many of
    /// that type are there (owner, Dec 2 2026). Drawn in the world, over the fog veil (WorldRenderer.cs, with Visual effects on or off);
    /// their presence glow (EnemyPresenceLook.cs, OfficerGlowLook.cs) is left out while they're in the fog.
    public partial class ArenaApp
    {
        const float FogBlobBase = 22f, FogBlobPer = 26f, FogBlobMax = 200f, FogBlobA = 0.42f;

        /// The fog colours: vivid and far apart, so two types side by side read as two.
        static readonly Rgba[] FogPalette =
        {
            new Rgba(1f, 0.25f, 0.25f),   // red
            new Rgba(1f, 0.6f, 0.15f),    // orange
            new Rgba(1f, 0.92f, 0.2f),    // yellow
            new Rgba(0.55f, 1f, 0.2f),    // lime
            new Rgba(0.15f, 1f, 0.55f),   // green
            new Rgba(0.15f, 0.95f, 1f),   // cyan
            new Rgba(0.3f, 0.55f, 1f),    // blue
            new Rgba(0.6f, 0.35f, 1f),    // violet
            new Rgba(1f, 0.3f, 0.95f),    // magenta
            new Rgba(1f, 0.45f, 0.65f),   // pink
            new Rgba(1f, 1f, 1f),         // white
            new Rgba(0.75f, 0.55f, 0.35f) // tan
        };

        /// One enemy type's fog colour: picked from its name, so it stays the same from build to build whatever ids are added.
        static Rgba FogColorOf(EnemyType t)
        {
            string name = t.ToString();
            uint h = 2166136261u;
            foreach (char ch in name)
                h = (h ^ ch) * 16777619u;
            return FogPalette[h % (uint)FogPalette.Length];
        }

        /// Is this enemy's body hidden by the room fog (as the enemy loop in WorldRenderer.cs decides)?
        bool InRoomFog(Enemy e) => e.Dormant ? game.FogHidesStill(e.Pos) : game.FogHides(e.Pos);

        struct FogBlob { public int Area; public EnemyType Type; public V2 Sum; public int Count; }
        readonly List<FogBlob> fogBlobs = new List<FogBlob>();

        /// WorldRenderer.cs, after the enemies: one blob per enemy type per unseen room.
        void DrawFogBlobs(float t)
        {
            if (!game.ExpandingOn || !game.RoomsOn)
                return;
            fogBlobs.Clear();
            var w = game.CurrentWorld;
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || e.Def.IsBoss || game.IsSpawning(e) || !InRoomFog(e))
                    continue;
                int area = w.AreaAt(e.Pos), i = fogBlobs.Count - 1;
                while (i >= 0 && (fogBlobs[i].Area != area || fogBlobs[i].Type != e.Type))  // (a loop, not FindIndex: its lambda was garbage every enemy, every frame)
                    i--;
                if (i < 0)
                    fogBlobs.Add(new FogBlob { Area = area, Type = e.Type, Sum = e.Pos, Count = 1 });
                else
                {
                    var b = fogBlobs[i];
                    b.Sum += e.Pos;
                    b.Count++;
                    fogBlobs[i] = b;
                }
            }
            foreach (var b in fogBlobs)
            {
                V2 c = b.Sum * (1f / b.Count);
                float r = Mathf.Min(FogBlobMax, FogBlobBase + FogBlobPer * Mathf.Sqrt(b.Count));
                float breathe = 1f + 0.06f * Mathf.Sin(t * 1.7f + (int)b.Type * 0.9f);
                var col = FogColorOf(b.Type);
                FanGradient(c, r * breathe, col.WithAlpha(FogBlobA * 0.55f), col.WithAlpha(0f), 32);
                FanGradient(c, r * 0.45f * breathe, col.WithAlpha(FogBlobA), col.WithAlpha(0f), 24);  // a brighter heart
            }
        }
    }
}
