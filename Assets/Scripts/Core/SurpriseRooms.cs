using System;
using System.Collections.Generic;

namespace Arena
{
    /// The well-shaped rooms the game gives the Expanding arena for free (Docs/SurpriseRooms.md, step 1).
    public enum SurpriseShape : byte { Ring, Cross, LHall, THall, Chamfer, Stash, Tiny, Duel, Box, Hall, SmallRect, Medium, LongHall }  // (Tiny, SmallRect, Medium, Box, LongHall: mystery door rooms, MysteryDoors.cs; Duel, Box and Hall: room cards, Pieces.cs)

    /// A spot for a surprise room: its boxes (Price 0), how many loops it closes and its score.
    public struct SurpriseOption
    {
        public List<ExpansionRoom> Rooms;
        public SurpriseShape Shape;
        public int Loops;      // existing rooms it joins besides its parent
        public int Score;
        public int Price;      // what drawing it would cost (Expansion.Cost of its outline; a mystery door charges a share, MysteryDoors.cs)
        public int X, Y;       // the mask's top-left corner in world px, and its turn and mirror: enough to build it again (a room card, Pieces.cs)
        public byte Turn;
        public bool Mirror;
    }

    public static partial class Expansion
    {
        public const int SurpriseTop = 3;  // the pick is seeded among this many best spots

        public static string SurpriseName(SurpriseShape s)
        {
            switch (s)
            {
                case SurpriseShape.Ring: return "Ring";
                case SurpriseShape.Cross: return "Cross";
                case SurpriseShape.LHall: return "L hall";
                case SurpriseShape.THall: return "T hall";
                case SurpriseShape.Stash: return "Stash";
                case SurpriseShape.Tiny: return "Small room";
                case SurpriseShape.SmallRect: return "Small room";
                case SurpriseShape.Medium: return "Medium room";
                case SurpriseShape.LongHall: return "Long hallway";
                case SurpriseShape.Duel: return "Duel room";
                case SurpriseShape.Box: return "Box";
                case SurpriseShape.Hall: return "Hall";
                default: return "Chamfer";
            }
        }

        static ExpansionRoom Free(ExpansionRoom r, SurpriseShape shape)
        {
            r.Price = 0;
            r.Surprise = (byte)(1 + (int)shape);
            return r;
        }

    }
}
