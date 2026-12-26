using System.Collections.Generic;

namespace Arena
{
    /// The room cards' pictures (Core/RoomCards.cs), one 12x12 icon a named room, in PixelArt.cs's text-grid format and palette: on its card, on the
    /// maps, on its floor and in the HUD. Keyed "room_" + the card's name (PixelArt.RoomKey).
    public static partial class PixelArt
    {
        /// The icon of a named room's card, or null if it has none (a vendor or a shape card).
        public static string RoomKey(PieceCard c)
        {
            if (!RoomCards.Is(c))
                return null;
            if (!roomKeys.TryGetValue(c, out var key))
                roomKeys[c] = key = "room_" + c.ToString().ToLowerInvariant();
            return key;
        }
        static readonly Dictionary<PieceCard, string> roomKeys = new Dictionary<PieceCard, string>();

        static readonly Dictionary<string, string[]> RoomIcons = new Dictionary<string, string[]>
        {
            ["room_foundry"] = new[]  // an anvil, a glowing ingot on it, sparks
            {
                ".y...o...y..",
                "...y.....o..",
                "..o.koyk....",
                "...koywyk.y.",
                ".kkkkkkkkkkk",
                "kgwwggggggGk",
                ".kGggggggGk.",
                "..kkGggGkk..",
                "....kggk....",
                "...kGggGk...",
                "..kGggggGk..",
                "..kkkkkkkk..",
            },
            ["room_serverroom"] = new[]  // a rack, its lights
            {
                ".kkkkkkkkkk.",
                ".kggggggggk.",
                ".kBBBBBBnyk.",
                ".kBcBcBBnnk.",
                ".kggggggggk.",
                ".kBBBBBBynk.",
                ".kBBcBcBnnk.",
                ".kggggggggk.",
                ".kBBBBBBnnk.",
                ".kBcBBcBnyk.",
                ".kGGGGGGGGk.",
                ".kkkkkkkkkk.",
            },
            ["room_bunker"] = new[]  // a dome with a lit slit, sandbags in front
            {
                "............",
                "...kkkkkk...",
                "..kggggggk..",
                ".kgwgggggGk.",
                ".kggggggGGk.",
                "kggkkkkkkgGk",
                "kggkyyyykgGk",
                "kggkkkkkkgGk",
                "kkkkkkkkkkkk",
                "kmmMkmmMkmmk",
                "kmMMkmMMkmMk",
                "kkkkkkkkkkkk",
            },
            ["room_infirmary"] = new[]  // a medic's case, its cross
            {
                "....kkkk....",
                "...kg..gk...",
                ".kkkkkkkkkk.",
                "kwwwwwwwwwgk",
                "kwwwwnnwwwgk",
                "kwwwwnnwwwgk",
                "kwwnnnnnnwgk",
                "kwwnnnnnnwgk",
                "kwwwwnnwwwgk",
                "kwwwwnnwwwgk",
                "kggggggggggk",
                ".kkkkkkkkkk.",
            },
            ["room_mint"] = new[]  // a coin struck with the vector arrow
            {
                "...kkkkkk...",
                "..kwccccbk..",
                ".kwccccccbk.",
                "kwccBBBBBcbk",
                "kwcccccBBcbk",
                "kwccccBcBcbk",
                "kwcccBccBcbk",
                "kwccBccccbbk",
                "kwccccccccbk",
                ".kcccccccbk.",
                "..kbbbbbbk..",
                "...kkkkkk...",
            },
            ["room_academy"] = new[]  // a mortarboard and its tassel
            {
                "............",
                ".....kk.....",
                "...kkvvkk...",
                ".kkvvwvvvkk.",
                "kvvvvvvvvvvk",
                ".kkvvvvvvkk.",
                "..kkkvvkkky.",
                "..kVVkkVVky.",
                "..kVVVVVVky.",
                "..kVVVVVVkYy",
                "...kkkkkk.yy",
                "............",
            },
            ["room_treasury"] = new[]  // a vault's door, its wheel
            {
                ".kkkkkkkkkk.",
                "kYYYYYYYYYYk",
                "kYykkkkkkyYk",
                "kYkgwwggGkYk",
                "kYkwgyyggkYk",
                "kYkgywwygkYk",
                "kYkgywwygkYk",
                "kYkggyygGkYk",
                "kYkGggggGkYk",
                "kYykkkkkkyYk",
                "kYYYYYYYYYYk",
                ".kkkkkkkkkk.",
            },
            ["room_lootroom"] = new[]  // a chest thrown open
            {
                "..p...w...p.",
                "....w...w...",
                ".kkkkkkkkkk.",
                "kMmmmmmmmmMk",
                "kMmmmmmmmmMk",
                "kkkkkkkkkkkk",
                "kpwppwwppwpk",
                "kyyyykkyyyyk",
                "kMmmmkkmmmMk",
                "kMmmmmmmmmMk",
                "kyyyyyyyyyyk",
                ".kkkkkkkkkk.",
            },
            ["room_minibossroom"] = new[]  // a horned skull
            {
                "k..........k",
                "rk........kr",
                "rrk.kkkk.krr",
                "krrkwwwwkrrk",
                ".kkwwwwwwkk.",
                "..kwkwwkwk..",
                "..kwrwwrwk..",
                "..kwwkkwgk..",
                "...kwwwgk...",
                "...kwkwkk...",
                "...kkkkkk...",
                "............",
            },
            ["room_relicroom"] = new[]  // a gem over its pedestal
            {
                ".....kk.....",
                "....kyyk....",
                "...kywyyk...",
                "..kywyyyYk..",
                "..kyyyyYYk..",
                "...kyyYYk...",
                "....kYYk....",
                ".....kk.....",
                "..kkkkkkkk..",
                "..kggggGGk..",
                ".kggggggGGk.",
                ".kkkkkkkkkk.",
            },
            ["room_shrineroom"] = new[]  // a cross over its plinth
            {
                "....kkkk....",
                "....knnk....",
                ".kkkknnkkkk.",
                ".knnnwwnnnk.",
                ".knnnwwnnNk.",
                ".kkkknnkkkk.",
                "....knNk....",
                "....kkkk....",
                "..kkkkkkkk..",
                "..kggggGGk..",
                ".kggggggGGk.",
                ".kkkkkkkkkk.",
            },
        };
    }
}
