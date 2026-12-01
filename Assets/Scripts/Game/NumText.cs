using System.Collections.Generic;

namespace Arena
{
    /// Numbers as text for UI drawn every frame (the HUD's health, wave, gold...): each string is made once and reused, not
    /// rebuilt 60 times a second. `Of(n)` alone, or with fixed text round it (`Of("/ ", max)`, `Of("", pct, "%")`); the
    /// fixed text must be a literal or otherwise long-lived string (it keys the cache). Numbers 0-4095 are kept; others are built.
    public static class NumText
    {
        const int Kept = 4096;
        static readonly string[] plain = new string[Kept];
        static readonly Dictionary<string, Dictionary<string, string[]>> framed = new Dictionary<string, Dictionary<string, string[]>>();

        public static string Of(int n)
        {
            if (n < 0 || n >= Kept)
                return n.ToString();
            return plain[n] ?? (plain[n] = n.ToString());
        }

        public static string Of(string before, int n, string after = "")
        {
            if (n < 0 || n >= Kept)
                return before + n + after;
            if (!framed.TryGetValue(before, out var byAfter))
                framed[before] = byAfter = new Dictionary<string, string[]>();
            if (!byAfter.TryGetValue(after, out var cache))
                byAfter[after] = cache = new string[Kept];
            return cache[n] ?? (cache[n] = before + n + after);
        }
    }
}
