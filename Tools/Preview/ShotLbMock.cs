using System; using System.Collections.Generic; using System.Linq; using Arena; using UnityEngine;
// The Lightbringer's third rework acted out (Docs/LightbringerRework.md): more moves for its chain, and Alts that heal allies and hurt foes at once. Run by lightmock.sh like ShotLightMock.cs's
// moves (the same stage, allies and hooks): a list in LbMocks.Shows played move into move, a move cut out of one (Cuts), or a move by itself (Moves). A mockup: nothing is played by the game's rules.
namespace Arena
{
    public static class LbMocks
    {
        /// A move: its body's keys from its own start (KnightMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), s until the next may take over, and what it does.
        sealed class Move { public string Name, Body; public float Len; public Action<float> Do = t => { }; }

        // The guard: one hand, the point level ahead.
        const string Rest = "h 11 9 24|b 24 26|g 0|y 0|c 2|n 6|w 12|s 0|u 0|p 0|r 0|R -6 8 0|L 7 -6 0|e 0";
        static readonly Vector2[] Stage = { new Vector2(80f, -16f), new Vector2(78f, 18f), new Vector2(108f, -3f), new Vector2(128f, -31f), new Vector2(127f, 31f), new Vector2(150f, 3f), new Vector2(160f, -24f) };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: light falls where the blade points, on foes and allies alike (Dawn, Mercy and Noon are the game's) ----
            { "dawn", new Move { Name = "Dawn Cut", Len = 0.42f, Do = t => { Step(t + 0.12f, 0.12f, 6f); Cut(t + 0.14f, t + 0.24f, 104f, 6f, 2f); Shaft(t + 0.25f, -0.39f, false); },
                Body = "h .06 4 14 40,.12 2 14 44,.2 22 -4 18,.28 22 -6 16,.42 12 -12 26|b .06 130 48,.12 140 52,.2 -30 -22,.28 -36 -18,.42 -84 12|y .12 40,.2 -20,.28 -30,.42 -36|w .12 32,.28 -28,.42 -30|c .12 7,.28 8,.42 7|n .12 -4,.2 30,.28 24,.42 6"
                     + "|R .12 -6 8 0,.2 10 8 0|L .12 7 -6 0,.2 -5 -8 0|e .14 0,.16 1,.26 1,.32 0" } },
            { "mercy", new Move { Name = "Mercy Cut", Len = 0.44f, Do = t => { Step(t + 0.14f, 0.12f, 6f); Cut(t + 0.16f, t + 0.26f, 104f, 6f, 2f); Shaft(t + 0.27f, 0.39f, true); },
                Body = "h .08 8 -14 30,.14 6 -15 34,.22 22 8 18,.3 20 10 16,.44 12 13 24|b .08 -110 30,.14 -130 44,.22 30 -22,.3 36 -18,.44 70 6|y .14 -40,.22 18,.3 26,.44 32|w .14 -30,.3 26|c .14 6,.3 8|n .14 0,.22 28,.3 22,.44 8"
                     + "|R .14 10 8 0,.22 -5 9 0|L .14 -6 -8 0,.22 13 -8 0|e .16 0,.18 1,.28 1,.34 0" } },
            { "halo", new Move { Name = "Halo Turn", Len = 0.62f, Do = t => { Step(t + 0.16f, 0.3f, 6f); Cut(t + 0.14f, t + 0.5f, 104f, 16f, 6f); Ring(t + 0.24f, 130f); },
                Body = "y .1 62,.2 0,.32 -160,.44 -300,.52 -350,.62 -360|b .1 84 14,.2 66 3,.44 66 3,.52 46 10,.62 30 22|h .1 6 16 28,.2 15 14 29,.44 15 14 29,.62 11 9 25|c .1 10,.24 0,.44 2,.62 4|u .18 0,.3 13,.44 0|n .1 8,.2 2,.62 6|w .1 26,.2 0,.5 0,.62 10"
                     + "|R .1 -8 10 0,.3 -5 8 4,.46 6 9 0|L .1 8 -7 0,.3 5 -7 4,.46 -5 -8 0|e .14 0,.16 1,.48 1,.56 0" } },
            { "noon", new Move { Name = "Noon Sunburst", Len = 1.1f, Do = t => { Step(t + 0.63f, 0.09f, 8f); Column(t + 0.7f, 112f, 84f, 0.26f); },
                Body = "h .18 12 4 28,.38 2 2 54,.54 0 1 58,.62 -2 0 59,.7 26 0 18,.92 25 0 17,1.1 16 6 22|b .18 20 40,.38 0 88,.54 0 104,.62 0 120,.7 0 -18,.92 0 -16,1.1 16 10|y .18 0,1.1 0|w .18 0,.92 0,1.1 8|c .18 8,.38 0,.62 -2,.7 12,.92 10,1.1 3"
                     + "|n .26 -6,.62 -26,.7 34,.92 28,1.1 8|g .06 0,.24 1,.95 1,1.08 0|u .26 0,.56 14,.62 14,.7 0|R .2 -4 9 0,.56 -6 8 0,.7 16 9 0,.95 12 9 0,1.1 0 8 0|L .38 7 -7 0,.7 -13 -9 0,.95 -10 -8 0,1.1 0 -7 0|e .63 0,.65 1,.76 1,.84 0" } },
            { "sunfan", new Move { Name = "Sunfan", Len = 0.5f, Do = t => { Step(t + 0.12f, 0.12f, 6f); Fan(t + 0.15f); },
                Body = "h .1 4 -16 31,.18 21 0 29,.26 17 13 28,.5 12 11 25|b .1 -96 8,.18 0 3,.26 62 2,.36 72 4,.5 46 16|y .1 -46,.18 0,.26 30,.36 34,.5 14|w .1 -34,.18 0,.26 28,.5 16|c .1 9,.18 6,.3 8,.5 4|n .1 8,.18 18,.3 12,.5 6|R .1 8 8 0,.2 -6 9 0|L .1 -5 -8 0,.2 13 -8 0|e .1 0,.12 1,.27 1,.34 0" } },
            { "sunray", new Move { Name = "Sunray", Len = 0.56f, Do = t => { Step(t + 0.13f, 0.07f, 26f); Ray(t + 0.19f, 0f, 262f, 34f); },
                Body = "h .12 -10 13 29,.19 28 2 30,.34 27 2 30,.56 11 9 24|b .12 -42 3,.19 22 -2,.34 20 -2,.56 24 26|y .12 42,.19 -22,.34 -20,.56 0|w .12 32,.19 -22,.34 -20,.56 12|n .12 -2,.19 34,.34 30,.56 6|c .12 9,.19 14,.34 13,.56 2|R .12 -12 8 0,.19 -20 8 0,.36 -20 8 0,.56 -6 8 0|L .12 11 -5 0,.16 20 -4 4,.2 26 -3 0,.36 26 -3 0,.56 7 -6 0|g .06 0,.14 1,.36 1,.56 0|e .14 0,.16 .8,.21 .8,.28 0" } },
            { "sunset", new Move { Name = "Sunset", Len = 1.05f, Do = t => { Step(t + 0.14f, 0.38f, 18f); Setting(t + 0.28f, t + 0.52f); Column(t + 0.52f, 84f, 84f, 0.24f, 1); },
                Body = "g .1 0,.24 1,.84 1,1.05 0|h .12 6 10 44,.26 -4 2 54,.38 -3 0 58,.46 16 0 46,.52 26 0 16,.74 25 0 16,1.05 11 9 24|b .12 40 50,.26 0 104,.38 0 128,.46 0 60,.52 0 -20,.74 0 -18,.88 16 8,1.05 24 26|y .12 16,.26 0,.74 0,1.05 0|w .12 12,.26 0,.74 0,1.05 12|n .12 8,.26 -14,.38 -28,.52 42,.74 34,1.05 6"
                     + "|c .12 14,.26 0,.52 16,.74 14,1.05 2|u .14 0,.26 21,.38 28,.46 15,.52 0|p .14 0,.38 -12,.52 8,.74 0|R .14 -8 9 0,.26 -4 8 8,.38 -8 8 10,.52 16 9 0,.8 12 9 0,1.05 -6 8 0|L .14 9 -7 0,.26 4 -7 6,.38 2 -7 8,.52 -13 -9 0,.8 -10 -8 0,1.05 7 -6 0|e .4 0,.42 1,.54 1,.62 0" } },

            // ---- Alts: each hurts foes and heals allies ----
            { "blades", new Move { Name = "Sunblades", Len = 1.45f, Do = t => Blades(t + 0.16f, t + 0.56f),
                Body = "h .14 6 8 40,.24 2 3 56,.5 2 2 58,.58 22 2 32,.64 24 2 30,1.15 22 3 29,1.45 11 9 24|b .14 20 60,.24 0 92,.5 0 96,.58 0 6,.64 0 0,1.15 0 2,1.45 24 26|y .14 10,.24 0,.5 14,.58 -16,1.15 -12,1.45 0|w .24 0,.5 14,.58 -18,1.15 -14,1.45 12|c .14 6,.24 -1,.5 2,.6 9,1.15 8,1.45 2"
                     + "|n .24 -10,.5 -16,.6 24,1.15 18,1.45 6|u .16 0,.28 7,.5 7,.58 0|R .24 -4 8 2,.5 -8 9 4,.6 13 9 0,1.15 13 9 0,1.45 -6 8 0|L .24 5 -7 2,.5 4 -7 3,.6 -11 -8 0,1.15 -11 -8 0,1.45 7 -6 0|e .5 0,.52 1,.6 1,.68 0" } },
            { "blacksun", new Move { Name = "Black Sun", Len = 1.15f, Do = t => { Dark(t + 0.34f, t + 0.8f, 205f); },
                Body = "h .12 10 4 18,.2 9 3 17,.3 7 0 40,.38 2 0 58,.46 2 0 60,.76 2 0 60,.88 6 4 44,1.15 11 9 24|b .12 10 -30,.2 6 -36,.3 0 70,.38 0 90,.76 0 90,.88 10 56,1.15 24 26|g .05 0,.14 1,.8 1,1.15 0|c .2 13,.38 -2,.76 0,.86 4,1.15 2|n .2 24,.38 -20,.76 -14,.86 6,1.15 6"
                     + "|u .28 0,.42 13,.7 11,.82 0|w .2 4,.38 0,.8 0,1.15 12|y .2 0,.8 0,1.15 0|R .2 -8 10 0,.38 -4 9 4,.8 -8 8 0,1.15 -6 8 0|L .2 8 -9 0,.38 5 -8 6,.8 7 -7 0,1.15 7 -6 0|e .26 0,.28 .7,.4 .7,.48 0" } },
            { "sunfall", new Move { Name = "Sunfall", Len = 1.1f, Do = t => { Step(t + 0.14f, 0.46f, 56f); Wings(t + 0.12f, t + 0.5f); Column(t + 0.62f, 50f, 98f, 0.24f, 1); },
                Body = "h .1 2 12 20,.2 6 8 44,.32 0 2 58,.48 -2 0 58,.56 14 0 46,.62 26 0 16,.82 25 0 16,1.1 11 9 24|b .1 130 10,.2 20 100,.32 0 120,.48 0 128,.56 0 50,.62 0 -20,.82 0 -18,.96 16 8,1.1 24 26|g .1 0,.24 1,.9 1,1.1 0|y .1 26,.24 0,.82 0,1.1 0|w .1 26,.24 0,.82 0,1.1 12"
                     + "|n .1 24,.2 -8,.48 -24,.62 42,.82 34,1.1 6|c .1 15,.2 0,.48 2,.62 17,.82 15,1.1 2|u .12 0,.24 42,.36 60,.48 52,.56 25,.62 0|p .2 0,.48 -10,.62 8,.82 0|R .1 -9 9 0,.26 -6 9 12,.48 8 9 12,.62 16 9 0,.86 14 9 0,1.1 -6 8 0|L .1 8 -7 0,.26 -12 -8 12,.48 -6 -8 12,.62 -13 -9 0,.86 -11 -8 0,1.1 7 -6 0|e .5 0,.52 1,.64 1,.72 0" } },
            { "streak", new Move { Name = "Sunstreak", Len = 1.05f, Do = t => { Step(t + 0.14f, 0.13f, 190f); Step(t + 0.5f, 0.14f, -176f); Streak(t + 0.14f, t + 0.27f); Streak(t + 0.5f, t + 0.64f); Pass(t + 0.14f, t + 0.27f, 1f); Pass(t + 0.5f, t + 0.64f, -1f); },
                Body = "y .1 30,.16 4,.28 -6,.36 -60,.46 -180,.64 -186,.76 -260,.9 -345,1.05 -360|b .1 110 2,.15 84 0,.26 60 2,.36 90 14,.48 96 2,.62 64 0,.76 70 10,1.05 24 26|h .1 -3 14 24,.16 13 14 24,.28 14 13 25,.38 4 13 30,.5 12 14 24,.64 14 12 24,.8 2 13 22,1.05 11 9 24|g .05 0,1.05 0"
                     + "|w .1 24,.18 4,.28 -6,.44 20,.5 4,.66 0,1.05 12|n .1 22,.16 38,.28 22,.4 16,.5 38,.64 24,1.05 6|c .1 15,.28 15,.4 10,.5 15,.66 16,1.05 2|R .1 -13 8 0,.18 -18 8 3,.28 12 9 0,.4 10 9 0,.5 -18 8 3,.64 14 9 0,.8 -6 9 0,1.05 -6 8 0|L .1 12 -6 0,.18 16 -6 4,.28 -12 -8 0,.4 -8 -8 0,.5 16 -6 4,.64 -14 -8 0,.8 6 -8 0,1.05 7 -6 0|e .12 0,.14 1,.28 1,.34 0,.48 0,.5 1,.65 1,.72 0" } },
            { "sundial", new Move { Name = "Sundial", Len = 1.15f, Do = t => { Pool(t + 0.44f, 118f, 2.6f); },
                Body = "h .2 10 3 44,.34 14 1 62,.44 18 0 46,.9 18 0 46,1.15 11 9 24|b .2 10 70,.34 0 92,.44 0 92,.9 0 60,1.02 10 30,1.15 24 26|y .2 0,1.15 0|w .2 0,.9 0,1.15 10|g .1 0,.2 1,.92 1,1.06 0|c .2 2,.34 -2,.44 5,.9 4,1.15 2|n .2 4,.34 -12,.44 18,.9 12,1.15 6|u .2 0,.34 12,.44 0"
                     + "|R .3 -6 8 0,.44 -15 8 0,.92 -14 8 0,1.15 -6 8 0|L .3 7 -7 0,.44 11 -7 0,1.15 7 -6 0|e .12 0,.16 .8,.3 .8,.34 0" } },
            { "flare", new Move { Name = "Searing Dawn", Len = 1.15f, Do = t => { Flash(t + 0.5f); },
                Body = "h .12 10 6 19,.3 9 3 15,.4 7 0 40,.48 2 0 58,.56 2 0 60,.88 3 0 57,1.15 11 9 24|b .12 30 -24,.3 6 -40,.4 0 70,.48 0 90,.88 0 90,1 14 60,1.15 24 26|g .08 0,.2 1,.84 1,1 0|y .14 6,.4 0,1.15 0|c .3 14,.48 -2,.88 0,1.15 2|n .3 26,.48 -20,.88 -14,1.15 6|u .38 0,.52 13,.76 10,.92 0|w .3 4,.48 0,.9 0,1.15 12"
                     + "|R .3 -9 10 0,.48 -4 9 4,.92 -6 8 0|L .3 9 -9 0,.48 5 -8 6,.92 7 -6 0|e .36 0,.38 .7,.5 .7,.58 0" } },
            { "rise", new Move { Name = "Second Sunrise", Len = 0.9f, Do = t => { Step(t + 0.12f, 0.12f, 10f); Roll(t + 0.22f, 200f); },
                Body = "h .1 -4 13 15,.18 17 8 13,.24 22 2 32,.32 9 4 58,.6 7 5 60,.9 11 9 24|b .1 128 -24,.18 34 -24,.24 2 10,.32 -4 84,.6 2 88,.74 14 56,.9 24 26|y .1 46,.18 6,.24 -12,.32 -18,.6 -10,.9 0|g .06 1,.26 1,.36 0|w .1 26,.24 -8,.34 -16,.6 -10,.9 12|c .1 17,.18 15,.32 -2,.6 0,.9 2|n .1 22,.18 30,.32 -14,.6 -10,.9 6|u .2 0,.32 20,.5 8,.6 0"
                     + "|R .1 -13 9 0,.2 10 9 4,.32 6 8 6,.6 8 8 0,.76 0 8 3,.9 -6 8 0|L .1 11 -7 0,.24 -8 -8 0,.32 -6 -7 8,.6 -5 -7 0,.9 7 -6 0|e .12 0,.14 1,.34 1,.42 0" } },
        };

        static readonly string[] Alts = { "blades", "blacksun", "sunfall", "rise", "streak", "sundial", "flare" };

        /// The lists, played into each other, with words on them.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "take", "dawn mercy halo noon blades" }, { "chain", "dawn mercy noon" }, { "halo4", "dawn mercy halo noon" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain plays without a seam); a spare one, with the moves that come before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-dawn", "chain:0" }, { "c-mercy", "chain:1" }, { "c-noon", "halo4:3" }, { "c-halo", "halo4:2" }, { "c-sunfan", "dawn sunfan halo:1" }, { "c-sunray", "dawn mercy sunray noon:2" }, { "c-sunset", "dawn mercy halo sunset:3" },
        };

        static LightMock m; static ArenaApp.KtClip body; static List<Vector3> home, ends;  // where each enemy walks back to, from the knight; where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector4> moved = new List<Vector4>(); static int motes;
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();

        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static Vector3 Flat(Vector3 v) { v.z = 0f; return v; }

        public static bool Has(string id) => Shows.ContainsKey(id) || Cuts.ContainsKey(id) || Moves.ContainsKey(id);

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = only < 0; var ids = (listed ? line : id).Split(' ');
            m = new LightMock { Look = new V2(64f, -24f), Zoom = 3.7f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); motes = 0;
            foreach (var p in Stage) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to (HalMocks.Lay)
            float lead = show ? 0.3f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in HalMocks.Parse(Rest, true)) keys[g.Key] = new List<float[]> { g.Value[0], HalMocks.Copy(g.Value[0], lead) };
            foreach (var one in ids)
            {
                var mv = Moves[one]; starts.Add(at); HalMocks.Lay(keys, HalMocks.Parse(mv.Body, false), at, mv.Len, HalMocks.Parse(Rest, true));
                if (listed && only < 0) said.Add(new KeyValuePair<float, string>(at, Alts.Contains(one) ? "ALT: " + mv.Name : mv.Name));
                at += mv.Len;
            }
            float back = show ? 0.25f : 0.14f, hold = !show ? 0f : id == "sundial" ? 1.6f : 0.45f; var rest = HalMocks.Parse(Rest, true); foreach (var g in rest) g.Value[0] = HalMocks.Copy(g.Value[0], back);
            HalMocks.Lay(keys, rest, at, back + hold, rest); m.Len = at + back + hold;
            m.From = only < 0 ? 0f : starts[only]; m.To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : m.Len - 0.14f;
            foreach (var k in keys.Values) k.Add(HalMocks.Copy(k[k.Count - 1], m.Len + 9f));
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            m.Body = string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray());
            body = new ArenaApp.KtClip(m.Body);
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            Func<float, float, Vector3> slow = (t, w) => { Vector3 p = Vector3.zero; for (int i = 0; i < 9; i++) p += m.Base(t + w * (i / 8f - 0.75f)); return p / 9f; };
            m.Eye = t => slow(t, 0.5f) * 0.9f;
            foreach (var p in new[] { V(94f, -86f), V(80f, 84f) }) { var a = new LightMock.Ally { Stand = p, Hp = m.Allies.Count == 0 ? 0.25f : 0.35f }; a.Moves = t => p + slow(t, 0.9f) * 0.8f; m.Allies.Add(a); }
            for (int i = 0; i < ids.Length; i++) { Moves[ids[i]].Do(starts[i]); Close(starts[i] + 0.25f); }
            var drawn = fx.ToList(); var under = floor.ToList();
            m.Floor = app => { foreach (var f in under) f(app); }; m.Fx = (app, glow) => { foreach (var f in drawn) f(app, glow); };
            m.Glow = t => 0.5f; var words = said.ToList(); m.Say = t => { string s = ""; foreach (var k in words) if (t >= k.Key) s = k.Value; return s; };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        // ---- What a move does ----
        static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        static float Went => moved.Sum(s => s.z);
        static float Bearing(float t) => body.At(9, t, 0f) + body.At(3, t, 0f);  // (the way the sword points, from the aim: deg)
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 4f, p.y, p.z + 24f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Mend(int ally, float t, float amount, bool big = false) => m.Allies[ally].Heals.Add(new LightMock.Heal { T = t, Amount = amount, Big = big });
        /// A mote of light knocked off a foe: it flies to an ally (one, then the other) and heals them.
        static void Mote(int k, float t)
        {
            Vector3 p = m.Foes[k].At(t); int to = motes++ % 2; float go = t + 0.03f; Vector3 end = m.Allies[to].At(go + 0.5f); bool mark = motes <= 6; fx.Add((app, glow) => app.LkSpark(V(p.x, p.y, 28f), end, go, 0.5f, 1.2f, glow)); m.Allies[to].Heals.Add(new LightMock.Heal { T = go + 0.5f, Amount = 0.045f, Mark = mark });
        }
        static IEnumerable<int> Ordered(float t, Vector3 c) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => Flat(m.Foes[k].At(t) - c).magnitude).ToList();

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to its place ahead of the knight.
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w)) { var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); ends[k] -= b.Go * (1f - o); b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k); }
            go.z = 0f; f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) f.Stuns.Add(new Vector2(t + dur * 0.8f, t + dur + stunned));
            Walk(k, t + dur + stunned * 0.6f + 0.05f);
        }
        static void Walk(int k, float t) { Vector3 d = home[k] + V(Went, 0f) - ends[k]; if (d.magnitude < 1f) return; m.Foes[k].Blows.Add(new LightMock.Blow { T = t, Dur = 0.4f + d.magnitude / 90f, Go = d }); walks[k] = m.Foes[k].Blows.Count - 1; ends[k] += d; }
        static void Close(float t) { for (int k = 0; k < m.Foes.Count; k++) if (!walks.ContainsKey(k)) Walk(k, t); }

        /// The edge swept round: everyone it crosses within `r` is cut as it gets to them.
        static void Cut(float a, float b, float r, float push, float up)
        {
            var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0; float last = Bearing(a);
            for (float t = a; t <= b; t += 0.002f)
            {
                float now = Bearing(t), turn = now - last; if (Mathf.Abs(turn) < 0.01f) { last = now; continue; }
                foreach (int k in left.ToList())
                {
                    Vector3 d = Flat(m.Foes[k].At(t) - m.Base(t)); if (d.magnitude > r + 8f) continue; float off = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - last + 180f, 360f) - 180f;
                    if (Mathf.Abs(turn) > 90f || off * turn < 0f || Mathf.Abs(off) > Mathf.Abs(turn)) continue;
                    left.Remove(k); Vector3 o = d.normalized, side = V(-o.y, o.x) * Mathf.Sign(turn);
                    Hit(k, t, Mathf.Atan2(side.y, side.x), 0.95f, n == 0 ? 0.04f : 0.008f, n == 0 ? 4f : 1f); n++; Blow(k, t, o * push + side * (push * 0.3f), up, 0.26f, 0f);
                }
                last = now;
            }
        }
        /// Everyone within `r` of `c` thrown out from it.
        static int Throw(float t, Vector3 c, float r, float push, float up, float stunned, float stop, float shake, bool mote = false, float ahead = 12f)
        {
            int n = 0; foreach (int k in Ordered(t, c)) { Vector3 d = Flat(m.Foes[k].At(t) - c); if (d.magnitude > r + 10f) continue; float at = t + 0.0005f * d.magnitude, near = 1f - 0.4f * d.magnitude / (r + 10f); Hit(k, at, Mathf.Atan2(d.y, d.x), 1f, n == 0 ? stop : 0.005f, n == 0 ? shake : 0.5f); Blow(k, at, (d + V(ahead, 0f)).normalized * (push * near), up * near, 0.5f, stunned); if (mote) Mote(k, at); n++; }
            return n;
        }
        static void Shaft(float t, float way, bool ward)
        {
            Vector3 c = m.Base(t) + V(Mathf.Cos(way) * 105f, Mathf.Sin(way) * 105f); fx.Add((app, glow) => app.LkShaft(c, 40f, t, 0.55f, glow)); m.Slams.Add(new LightMock.Slam { T = t, At = c, R = 40f, Shake = 3f, Stop = 0.02f });
            Throw(t + 0.01f, c, 40f, 8f, 6f, 0f, 0.01f, 1f); int a = ward ? 1 : 0; Mend(a, t + 0.04f, 0.07f); if (ward) m.Allies[a].Wards.Add(t + 0.06f);
        }
        /// Noon's column; Sunset's and Sunfall's blow (`fire`).
        static void Column(float t, float ahead, float r, float heal, int fire = 0)
        {
            Vector3 c = m.Base(t) + V(ahead, 0f); if (fire == 0) { fx.Add((app, glow) => app.LkTelegraph(c, r, t - 0.42f, t, glow)); fx.Add((app, glow) => app.LkShaft(c, r, t, 0.95f, glow)); fx.Add((app, glow) => app.LkGlint(x => m.Base(x) + V(0f, 0f, 112f), t - 0.34f, t - 0.06f, glow)); }
            else fx.Add((app, glow) => app.LbBlast(c, r, t, glow));
            m.Slams.Add(new LightMock.Slam { T = t, At = c, R = r, Shake = 12f, Stop = 0.12f }); Throw(t + 0.004f, c, r, 34f, 24f, 0.5f, 0.01f, 1f, false, fire > 0 ? 70f : 12f);
            if (heal > 0f) for (int i = 0; i < 2; i++) Mend(i, t + 0.06f, heal, true);
        }
        static void Ring(float t, float r)
        {
            Func<float, Vector3> c = x => m.Base(x); fx.Add((app, glow) => app.LbHaloMock(c(t), r, t, 30f, glow)); for (int i = 0; i < 2; i++) Mend(i, t + 0.12f, 0.06f);
            foreach (var s in new[] { new Vector3(232f, -30f, 0f), new Vector3(246f, 22f, 0.04f), new Vector3(222f, 58f, 0.02f) }) { Vector3 a = c(t) + V(s.x, s.y, 26f), d = V(s.x, s.y).normalized; Pop(t - 0.2f, t + 0.1f + s.z, a, c(t) + d * (r * 0.92f) + V(0f, 0f, 26f)); }
        }
        static void Pop(float from, float to, Vector3 a, Vector3 b) => m.Shots.Add(new LightMock.Shot_ { From = Mathf.Max(0f, from), To = to, A = a, B = b });
        static void Fan(float t)
        {
            var done = new HashSet<int>(); Vector3 c0 = m.Base(t + 0.05f);
            for (int i = 0; i < 5; i++)
            {
                float at = t + 0.022f * i, g = (-50f + 25f * i) * Mathf.Deg2Rad; Vector3 o = V(Mathf.Cos(g), Mathf.Sin(g)), from = c0 + o * 46f + V(0f, 0f, 30f), to = c0 + o * 215f + V(0f, 0f, 22f); fx.Add((app, glow) => app.LbRay(from, to, at, 0.75f, glow));
                foreach (int k in Ordered(at, c0)) { Vector3 d = Flat(m.Foes[k].At(at) - c0); if (done.Contains(k) || d.magnitude > 220f || Mathf.Abs(d.x * o.y - d.y * o.x) > 19f) continue; done.Add(k); Hit(k, at + 0.0003f * d.magnitude, g, 0.9f, 0.012f, 2f); Blow(k, at + 0.0003f * d.magnitude, o * 14f, 5f, 0.3f, 0f); }
            }
            Mend(0, t + 0.08f, 0.07f); Mend(1, t + 0.16f, 0.07f);
        }
        static void Ray(float t, float y, float far, float push)
        {
            Vector3 c = m.Base(t); fx.Add((app, glow) => app.LbRay(c + V(58f, y, 30f), c + V(far, y, 27f), t, 1.7f, glow)); int n = 0;
            foreach (int k in Ordered(t, c)) { Vector3 d = Flat(m.Foes[k].At(t) - c); if (d.x < 20f || d.x > far || Mathf.Abs(d.y) > 30f) continue; float at = t + 0.006f * n; Hit(k, at, 0f, 1.15f, n == 0 ? 0.07f : 0.006f, n == 0 ? 6f : 1f); Blow(k, at, V(push * 0.6f, d.y * 0.3f), 8f, 0.32f, 0.2f); Mote(k, at); n++; }
        }
        static void Setting(float a, float b) => fx.Add((app, glow) => app.LbSetting(t => m.Base(t) + Tip(t), a, b, glow));
        static Vector3 Tip(float t) { float g = Bearing(t) * Mathf.Deg2Rad, e = body.At(4, t, 0f) * Mathf.Deg2Rad; return V(body.At(0, t, 0f) + 46f * Mathf.Cos(e) * Mathf.Cos(g), 46f * Mathf.Cos(e) * Mathf.Sin(g), Mathf.Max(8f, body.At(2, t, 0f) + body.At(12, t, 0f) + 46f * Mathf.Sin(e))); }

        static void Pool(float t, float r, float life)
        {
            Vector3 c = m.Base(t); m.Slams.Add(new LightMock.Slam { T = t, At = c, R = r, Shake = 9f, Stop = 0.08f }); Throw(t + 0.004f, c, r, 30f, 14f, 0.3f, 0.01f, 1f);
            // the sword turned over and driven in: it stands by itself (the game keeps a held blade off the floor)
            m.Bare = x => x > t - 0.08f && x < t + 0.5f; fx.Add((app, glow) => app.LbPlanted(c + V(22f, 0f, 47f), t, 0.5f, glow));
            floor.Add(app => app.LbPoolFloor(c, r, t, life)); fx.Add((app, glow) => app.LbPool(c, r, t, life, glow)); for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) Mend(k, t + 0.1f + 0.3f * i, 0.06f);
            for (int i = 1; i <= 5; i++) { float at = t + 0.42f * i; for (int k = 0; k < m.Foes.Count; k++) { Vector3 p = m.Foes[k].At(at); if (Flat(p - c).magnitude < r + 8f) { Hit(k, at, 1.57f, 0.55f, 0f, 0f); m.Foes[k].Struck.Add(at); } } }
        }
        /// The Black Sun: a black sun over the blade drags everyone in, then the light breaks out of it, and a mote flies to an ally off each.
        static void Dark(float a, float b, float r)
        {
            Vector3 c = m.Base(a); fx.Add((app, glow) => app.LbBlackSun(c + V(2f, 0f, 124f), a, b, r, glow)); int n = 0;
            foreach (int k in Ordered(a, c)) { Vector3 p = m.Foes[k].At(a + 0.08f), d = Flat(p - c); if (d.magnitude > r) continue; float g = (-58f + 116f * (n % 4) / 3f) * Mathf.Deg2Rad, rr = n < 4 ? 46f : 68f; Vector3 to = c + V(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr * 0.9f); Blow(k, a + 0.08f, to - p, 9f, b - a - 0.1f, 0.3f); n++; }
            m.Slams.Add(new LightMock.Slam { T = b, At = c, R = 118f, Shake = 10f, Stop = 0.1f }); fx.Add((app, glow) => app.LbBlast(c + V(30f, 0f), 96f, b, glow)); Throw(b + 0.004f, c, 110f, 34f, 20f, 0.3f, 0.01f, 1f, true, 40f);
        }
        static void Wings(float a, float b) => fx.Add((app, glow) => app.LkWings(t => m.Base(t), a, b, glow, body.At(12, ArenaApp.LkT, 0f)));
        static void Streak(float a, float b) => fx.Add((app, glow) => app.LkStreak(t => m.Base(t), a, b, glow));
        /// Sunstreak: cut by the knight going through them.
        static void Pass(float a, float b, float way)
        {
            int n = 0; var left = Enumerable.Range(0, m.Foes.Count).ToList();
            for (float t = a; t <= b; t += 0.002f) foreach (int k in left.ToList()) { var d = m.Foes[k].At(t) - m.Base(t); if (d.x * way > 14f || Mathf.Abs(d.y) > 44f) continue; left.Remove(k); if (d.x * way < -60f) continue; Hit(k, t, way > 0f ? 0.3f : 2.8f, 1.1f, n == 0 ? 0.05f : 0.01f, n == 0 ? 5f : 1.5f); n++; Blow(k, t, V(way > 0f ? 4f : 0f, d.y >= 0f ? 8f : -8f), way > 0f ? 3f : 14f, 0.3f, way > 0f ? 0.5f : 0.3f); if ((k % 2 == 0) == way > 0f) Mote(k, t); }
        }
        static void Flash(float t)
        {
            Vector3 c = m.Base(t); fx.Add((app, glow) => app.LkSun(c + V(2f, 0f, 118f), t, 200f, glow)); m.Slams.Add(new LightMock.Slam { T = t, At = c, R = 200f, Shake = 10f, Stop = 0.12f });
            foreach (int k in Ordered(t, c)) { Vector3 p = m.Foes[k].At(t), d = Flat(p - c); if (d.magnitude > 200f) continue; Vector3 o = d.normalized; Hit(k, t + 0.02f + 0.0003f * d.magnitude, 0f, 1f, 0.004f, 1f); Blow(k, t + 0.02f + 0.0003f * d.magnitude, o * 14f, 5f, 0.3f, 1f); if (k % 2 == 0) Pop(t - 0.45f, t + 0.02f + 0.01f * k, p + V(-10f, 0f, 24f), c + o * (d.magnitude * 0.45f) + V(0f, 0f, 24f)); }
            for (int i = 0; i < 2; i++) Mend(i, t + 0.1f, 0.15f, true);
        }
        static void Roll(float t, float far)
        {
            Vector3 c = m.Base(t); fx.Add((app, glow) => app.LbSunrise(c, far, t, glow)); m.Slams.Add(new LightMock.Slam { T = t, At = c + V(46f, 0f), R = 40f, Shake = 7f, Stop = 0.06f }); int n = 0;
            foreach (int k in Ordered(t, c)) { Vector3 d = Flat(m.Foes[k].At(t) - c); if (d.magnitude > far || d.x < 0f) continue; float at = t + 0.28f * Mathf.Pow(d.magnitude / far, 1.6f); Hit(k, at, 0f, 1.05f, n == 0 ? 0.04f : 0.008f, n == 0 ? 5f : 1f); Blow(k, at, d.normalized * 18f, 48f, 0.62f, 0.4f); n++; }
            Mend(0, t + 0.14f, 0.12f, true); Mend(1, t + 0.14f, 0.12f, true);
        }
        /// Sunblades: six swords of light open in a fan behind the knight, then go one after another: four through foes, one to each ally, standing by them in a shaft of light.
        static void Blades(float open, float go)
        {
            Vector3 c = m.Base(open); var near = Ordered(go, c).ToList(); int n = 0;
            for (int i = 0; i < 6; i++)
            {
                float side = (i - 2.5f) / 2.5f, a = open + 0.035f * i, at = go + 0.07f * i, land = at + 0.11f; float g = (168f - 31.2f * i) * Mathf.Deg2Rad; Vector3 rest = c + V(-2f + 36f * Mathf.Cos(g), side * 8f, 54f + 34f * Mathf.Sin(g)), fan = V(Mathf.Cos(g), 0f, Mathf.Sin(g)); bool mend = i == 2 || i == 5;
                if (mend)
                {
                    int w = i == 2 ? 0 : 1; Vector3 p = m.Allies[w].At(land), to = V(p.x - 20f, p.y, 0f); fx.Add((app, glow) => { app.LbBlade(rest, to, fan, a, at, land, 0.75f, true, glow); app.LkShaft(p, 30f, land, 0.7f, glow); }); m.Slams.Add(new LightMock.Slam { T = land, At = p, R = 34f, Shake = 2f, Stop = 0f }); Mend(w, land + 0.03f, 0.24f, true);
                }
                else
                {
                    int k = near[new[] { 0, 2, 4, 5 }[n++]]; Vector3 p = m.Foes[k].At(land), d = Flat(p - rest).normalized; fx.Add((app, glow) => app.LbBlade(rest, p + d * 26f, fan, a, at, land, 0.4f, false, glow)); Hit(k, land, Mathf.Atan2(d.y, d.x), 1.2f, 0.03f, 4f); Blow(k, land, d * 30f, 10f, 0.35f, 0.5f);
                    foreach (int o in near) if (o != k && Flat(m.Foes[o].At(land) - p).magnitude < 30f) Blow(o, land + 0.01f, d * 12f, 5f, 0.3f, 0f);
                }
            }
        }
    }

    public partial class ArenaApp
    {
        static readonly Rgba[] lbFire = { new Rgba(1f, 0.5f, 0.16f), new Rgba(1f, 0.7f, 0.34f), new Rgba(1f, 0.92f, 0.74f) };  // the low sun
        static readonly Rgba LbNight = new Rgba(0.07f, 0.02f, 0.08f), LbPlum = new Rgba(0.55f, 0.2f, 0.55f);

        /// One of the Sunblades: it opens at `rest`, points where it will go, flies, and stands in the floor there a while, upright by an ally.
        public void LbBlade(Vector3 rest, Vector3 to, Vector3 fan, float open, float go, float land, float stay, bool upright, bool glow)
        {
            if (LkT < open) return; float a = LkAge(land); if (a > stay) return; Vector3 aim = (to - rest).normalized, at, dir; float show = 1f;
            if (LkT < go) { float u = KnUp((LkT - open) / 0.14f), turn = Mathf.Clamp01((LkT - go + 0.16f) / 0.14f); dir = Vector3.Lerp(fan, aim, turn * turn * (3f - 2f * turn)).normalized; at = rest - fan * (24f * (1f - u)) + new Vector3(0f, 0f, 2f * Mathf.Sin(LkReal * 8f + rest.y)) - aim * (9f * turn); show = u; }
            else if (a < 0f) { float u = (LkT - go) / (land - go); dir = aim; at = Vector3.Lerp(rest, to - aim * 40f, u * u); }
            else { dir = upright ? new Vector3(0.12f, 0f, -1f).normalized : aim; at = upright ? to - dir * 46f : to - aim * 40f; if (at.z < 4f) at.z = 4f; show = 1f - Mathf.Clamp01((a - stay + 0.22f) / 0.22f); }
            if (!glow) { LkSword(at, dir, 0.95f * show, true); if (LkT < go) return; }
            Vector3 mid = at + dir * 24f; V2 c = Lk2(LkAt(mid)); EfBegin(c, mid.z); if (glow) EfPuff(c, mid.z, 20f * show, LkGold.WithAlpha(0.35f * show));
            if (a < 0.16f && LkT >= go) { float fade = a < 0f ? 1f : 1f - a / 0.16f; Vector3 q = LkAt(at + dir * 44f), b = LkAt(Vector3.Lerp(rest, at, a < 0f ? 0.25f : 0.5f)); EfBar(b, q, 1f, (glow ? 16f : 7f) * fade, LkGold.WithAlpha(0f), (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.4f : 0.85f) * fade)); }
            EfEnd();
        }

        /// A level ring of light running out at the height of the blade.
        public void LbHaloMock(Vector3 px, float r, float t, float z, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; float v = a / 0.5f, rr = r * (0.3f + 0.7f * KnUp(v * 1.5f)), fade = 1f - v * v; V2 c = Lk2(LkAt(px)); EfBegin(c, z);
            if (glow) EfWave(c, rr, 20f * fade + 2f, LkGold.WithAlpha(0.5f * fade), 56, 0f, MathX.Tau, 0.1f, z - 6f);
            else
            {
                EfWave(c, rr, 11f * fade + 1f, LkGold.WithAlpha(0.9f * fade), 56, 0f, MathX.Tau, 0.1f, z); EfWave(c, rr * 0.97f, 4f * fade + 1f, LkWhite.WithAlpha(0.95f * fade), 56, 0f, MathX.Tau, 0.1f, z + 3f); EfWave(c, rr * 0.82f, 4f * fade, LkWarm.WithAlpha(0.5f * fade), 56, 0f, MathX.Tau, 0.1f, z);
                for (int i = 0; i < 20; i++) { float g = i * MathX.Tau / 20f + a * 3f; EfBall(c + V2.FromAngle(g) * (rr * (0.92f + 0.08f * EfNoise(i))), z + 6f + 16f * v * Mathf.Abs(EfNoise(i * 3)), 2f * (1f - v), LkWarm.WithAlpha(fade), 6); }
            }
            EfEnd();
        }

        /// A ray off the blade: out in no time, thinning away.
        public void LbRay(Vector3 from, Vector3 to, float t, float k, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.34f) return; float u = KnUp(a / 0.07f), fade = 1f - Mathf.Clamp01((a - 0.08f) / 0.26f); Vector3 p = LkAt(from), q = LkAt(Vector3.Lerp(from, to, u)), d = (q - p).normalized; V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
            if (glow) { EfBar(p, q, 12f * k * fade, 24f * k * fade, LkGold.WithAlpha(0.2f * fade), LkGold.WithAlpha(0.5f * fade)); EfPuff(c, q.z, 15f * k * fade, LkGold.WithAlpha(0.6f * fade)); }
            else
            {
                EfBar(p, q, 5f * k * fade, 13f * k * fade, LkDeep.WithAlpha(0.5f * fade), LkGold.WithAlpha(0.85f * fade)); EfBar(p, q, 2f * k * fade, 6f * k * fade, LkWarm.WithAlpha(0.8f * fade), LkWhite.WithAlpha(fade)); EfBar(q, q + d * (22f * k), 13f * k * fade, 0.3f, LkWhite.WithAlpha(fade), LkGold.WithAlpha(0f));
                for (int i = 0; i < 9; i++) { float f = (i + 0.5f) / 9f; if (f > u) break; Vector3 w = Vector3.Lerp(p, q, f); EfBall(new V2(w.x, w.y + 9f * EfNoise(i * 5)), w.z + 26f * a * (1f + EfNoise(i)), 1.9f * fade, LkWarm.WithAlpha(fade), 6); }
            }
            EfEnd();
        }

        /// A burst of fire off the floor: tongues of it thrown up and out.
        public void LbBlast(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.7f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 619f); float v = a / 0.7f, fade = 1f - v; EfBegin(c, 12f); int n = r > 50f ? 18 : 8;
            if (glow) { EfPuff(c, 12f, r * (0.5f + 0.4f * KnUp(v)), LkGold.WithAlpha(0.6f * fade * fade)); EfEnd(); return; }
            if (a < 0.12f) EfPuff(c, 14f, r * 0.5f * (1f - a / 0.14f), LkWhite.WithAlpha(0.9f));
            for (int i = 0; i < n; i++)
            {
                float g = i * MathX.Tau / n + 0.3f * EfNoise(seed + i), far = r * (0.35f + 0.55f * KnUp(v)) * (1f + 0.15f * EfNoise(seed + i * 3)), up = (r * 0.5f + 16f) * (0.7f + 0.3f * EfNoise(seed + i * 7)) * 4f * v * (1f - v) + 2f; V2 q = c + V2.FromAngle(g) * far, o = c + V2.FromAngle(g) * (far * 0.7f);
                EfBar(new Vector3(o.X, o.Y, 2f), new Vector3(q.X, q.Y, 2f + up), 9f * fade, 0.5f, LkGold.WithAlpha(0.85f * fade), LkDeep.WithAlpha(0.1f * fade)); EfBall(q, 4f + up, 2.2f * fade, LkWarm.WithAlpha(fade), 6);
            }
            EfEnd();
        }

        /// Sunset: the sun itself comes down on the end of the blade.
        public void LbSetting(Func<float, Vector3> at, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to) return; float u = (LkT - from) / (to - from), k = KnUp(u * 2.2f); Vector3 w = LkAt(at(LkT)); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, 46f * k, lbFire[0].WithAlpha(0.7f));
            else
            {
                for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + LkReal * 2f, len = (i % 2 == 0 ? 40f : 30f) * k; EfBar(w, w + new Vector3(Mathf.Cos(g) * len, 0f, Mathf.Sin(g) * len), 7f * k, 0.3f, lbFire[1], lbFire[0].WithAlpha(0f)); }
                EfBall(c, w.z, 19f * k, lbFire[0], 20); EfBall(c, w.z + 1f, 14f * k, lbFire[1], 18); EfBall(c, w.z + 2f, 7f * k, lbFire[2], 14);
                for (int i = 1; i <= 7; i++) { float t = LkT - 0.013f * i; if (t < from) break; Vector3 q = LkAt(at(t)); EfBall(new V2(q.x, q.y), q.z, 15f * k * (1f - i / 8f), lbFire[0].WithAlpha(0.35f * (1f - i / 8f)), 12); }
            }
            EfEnd();
        }

        /// The Black Sun: a black disc in a ring of fire over the blade, and everything drawn in under it.
        public void LbBlackSun(Vector3 px, float a, float b, float r, bool glow)
        {
            if (LkT < a - 0.02f || LkT > b + 0.1f) return; float u = Mathf.Clamp01((LkT - a) / (b - a)), k = KnUp(u * 4f) * (1f - Mathf.Clamp01((LkT - b) / 0.1f)) * (u > 0.86f ? 1f + 0.35f * (u - 0.86f) / 0.14f : 1f); Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f - LkReal * 1.5f; Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)); EfBar(w + d * (23f * k), w + d * (44f * k), 13f * k, 6f * k, lbFire[0].WithAlpha(0.45f), lbFire[0].WithAlpha(0f)); }
            else
            {
                for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f - LkReal * 1.5f, len = (30f + 12f * Mathf.Abs(EfNoise(i * 3 + (int)(LkReal * 14f)))) * k; Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)); EfBar(w + d * (17f * k), w + d * len, 8f * k, 0.3f, lbFire[1], lbFire[0].WithAlpha(0f)); }
                EfBall(c, w.z, 23f * k, lbFire[1], 24); EfBall(c, w.z + 1f, 20.5f * k, LbNight, 24);
            }
            EfEnd(); V2 f = Lk2(LkAt(new Vector3(px.x, px.y, 0f))); EfBegin(f, 4f); if (glow) { EfEnd(); return; }
            for (int i = 0; i < 3; i++) { float v = Mathf.Repeat((LkReal - LkNow.Real(a)) * 2.4f + i / 3f, 1f), rr = r * (1f - KnUp(v) * 0.85f); EfWave(f, rr, 5f + 6f * v, (i % 2 == 0 ? lbFire[0] : LbPlum).WithAlpha(0.65f * Mathf.Sin(MathX.Pi * v) * k), 56); }
            for (int i = 0; i < 22; i++) { float v = Mathf.Repeat((LkReal - LkNow.Real(a)) * 2f + i * 0.383f, 1f), g = i * 2.4f + v * 0.7f, r0 = r * (1f - v * v), r1 = Mathf.Min(r, r0 + 26f); V2 p = f + V2.FromAngle(g) * r0, q = f + V2.FromAngle(g - 0.1f) * r1; EfBar(new Vector3(p.X, p.Y, 8f + 40f * v * v), new Vector3(q.X, q.Y, 8f + 36f * v * v), 2.6f, 0.3f, lbFire[1].WithAlpha(0.8f * k * Mathf.Sin(MathX.Pi * v)), lbFire[0].WithAlpha(0f)); }
            EfEnd();
        }

        /// Second Sunrise: a wall of light rolling out ahead, rays standing up off it.
        public void LbSunrise(Vector3 px, float far, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.6f) return; float v = a / 0.45f, rr = 34f + (far - 34f) * Mathf.Pow(Mathf.Clamp01(v), 0.63f), fade = 1f - Mathf.Clamp01((a - 0.3f) / 0.3f); V2 c = Lk2(LkAt(px)); const float half = 0.95f; EfBegin(c, 12f);
            if (glow) EfWave(c, rr, 44f * fade, LkGold.WithAlpha(0.45f * fade), 30, -half, half * 2f, 0.2f);
            else
            {
                EfWave(c, rr, 30f * fade, LkGold.WithAlpha(0.7f * fade), 30, -half, half * 2f, 0.3f); EfWave(c, rr * 0.97f, 13f * fade, LkWhite.WithAlpha(0.95f * fade), 30, -half, half * 2f, 0.3f); EfWave(c, rr * 0.8f, 9f * fade, LkWarm.WithAlpha(0.5f * fade), 30, -half, half * 2f, 0.3f);
                for (int i = 0; i < 11; i++) { float g = -half + half * 2f * (i + 0.5f) / 11f, h = (i % 2 == 0 ? 92f : 60f) * fade; V2 q = c + V2.FromAngle(g) * rr, o = c + V2.FromAngle(g) * (rr + 16f); EfBar(new Vector3(q.X, q.Y, 3f), new Vector3(o.X, o.Y, h), 13f * fade, 2f, LkWarm.WithAlpha(0.75f * fade), LkGold.WithAlpha(0f)); }
            }
            EfEnd();
        }

        /// The sword point down in the floor, its grip at `grip`: down to it in the last moment before `t`, there for `stay`.
        public void LbPlanted(Vector3 grip, float t, float stay, bool glow)
        {
            if (LkT <= t - 0.08f || LkT >= t + stay) return; float u = Mathf.Clamp01((LkT - t + 0.08f) / 0.08f), high = 18f * (1f - u * u); if (!glow) { LkSword(grip + new Vector3(0f, 0f, high), new Vector3(0.02f, 0f, -1f), 1f, false); return; }
            V2 c = Lk2(LkAt(grip)); EfBegin(c, 20f); EfPuff(c, 8f, 24f, LkWarm.WithAlpha(0.5f * u)); EfEnd();
        }

        /// Sundial's pool of sunlight.
        public void LbPoolFloor(Vector3 px, float r, float t, float life)
        {
            float a = LkAge(t); if (a < 0f || a > life) return; float grow = KnUp(a / 0.25f), fade = 1f - Mathf.Clamp01((a - life + 0.35f) / 0.35f); V2 c = Lk2(LkAt(px)); const int N = 40;
            for (int k = 0; k < 2; k++) for (int i = 0; i < N; i++) { float rr = r * grow * (k == 0 ? 1f : 0.62f); V2 p = c + V2.FromAngle(i * MathX.Tau / N) * rr, q = c + V2.FromAngle((i + 1) * MathX.Tau / N) * rr; Line(p, q, k == 0 ? 9f : 5f, LkGold.WithAlpha(0.3f * fade)); Line(p, q, k == 0 ? 3f : 1.6f, LkWarm.WithAlpha(0.9f * fade)); }
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + a * 0.35f; Line(c + V2.FromAngle(g) * (r * 0.66f * grow), c + V2.FromAngle(g) * (r * (i % 2 == 0 ? 0.94f : 0.82f) * grow), 3.4f, LkWarm.WithAlpha(0.7f * fade)); }
        }
        public void LbPool(Vector3 px, float r, float t, float life, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > life) return; float fade = Mathf.Clamp01(a / 0.15f) * (1f - Mathf.Clamp01((a - life + 0.35f) / 0.35f)); V2 c = Lk2(LkAt(px)); EfBegin(c, 8f);
            for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + a * 0.35f, h = (34f + 16f * Mathf.Sin(a * 3f + i * 1.9f)) * (1f + 1.6f * Mathf.Clamp01(1f - a / 0.4f)); V2 q = c + V2.FromAngle(g) * (r * 0.98f * KnUp(a / 0.25f)); EfBar(new Vector3(q.X, q.Y, 1f), new Vector3(q.X, q.Y, h), glow ? 22f : 13f, glow ? 16f : 9f, (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.18f : 0.34f) * fade), LkGold.WithAlpha(0f)); }
            if (glow) { EfPuff(c, 4f, r * 1.1f, LkGold.WithAlpha(0.5f * fade)); EfPuff(c, 4f, r * 0.6f, LkWarm.WithAlpha(0.35f * fade)); }
            else for (int i = 0; i < 34; i++) { float f = Mathf.Repeat(a * 0.9f + i * 0.383f, 1f); EfBall(c + V2.FromAngle(i * 2.4f) * (r * Mathf.Sqrt(Mathf.Repeat(i * 0.618f, 1f))), 3f + 58f * f, 2.1f * (1f - f), LkWarm.WithAlpha(fade * Mathf.Sin(MathX.Pi * f)), 6); }
            EfEnd();
        }
    }
}
