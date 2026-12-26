using UnityEngine;

namespace Arena
{
    /// The Hive Queen's arena in the 3D view: a wild nest (the owner's pick, Dec 24; the mockup: Tools/Blender/ArenaMockup, `LOOK=comb`). Every wall
    /// is comb, in patches of open, capped and honey-filled cells under a lumpy wax lip, honey run over it, queen cells and lit drops of honey
    /// hanging from it; pools and burr comb on the tops, the branch the nest hangs from along the outer walls, a dark floor of old comb, and
    /// blocks of comb for crates (heavy ones sealed). No honey lies on the floor: a puddle of it slows you.
    public partial class ArenaApp
    {
        sealed class CombTheme : ArTheme
        {
            const float LampEvery = 216f, LampRun = 100f, LampTop = 69f, LampHalf = 7f, LampHigh = 28f, LampOut = 7.5f;
            const float QueenShare = 0.15f, QueenRun = 100f, QueenOut = 5f;    // queen cells on this many half panels, on walls at least this long
            const float LipLow = 57f, LipHigh = 73f, LipOut = 2.9f;
            const float DripOut = 4f, DripTop = 74f;
            const float BurrShare = 0.2f, PoolShare = 0.17f;                   // of the tops' squares
            const float BranchLong = 144f, BranchZ = 79f, BranchHalf = 26f, BranchRun = 108f;
            static readonly string[,] Comb = { { "comb_cc", "comb_co", "comb_ch" }, { "comb_oc", "comb_oo", "comb_oh" }, { "comb_hc", "comb_ho", "comb_hh" } };
            static readonly string[] Drips = { "drip0", "drip1", "drip2", "drip3" }, DripTops = { "driptop0", "driptop1", "driptop2", "driptop3" };
            static readonly float[] DripHigh = { 20f, 28f, 36f, 46f };         // (comb.py, DRIPS)
            static readonly string[] Queens = { "queen0", "queen1" }, Burrs = { "burr0", "burr1", "burr2" }, Pools = { "pool0", "pool1", "pool2" };
            static readonly string[] Branches = { "branch0", "branch1" }, BlockTops = { "blocktop0", "blocktop1" }, BlockSides = { "blockside0", "blockside1" };
            static readonly float[] PostFlare = { 0.6f, 0.1f, 0f, 1f };         // how much wider the wax on a corner is at 0, 24, 48 and 72
            static readonly float[] QueenTop = { 67.7f, 63.8f };               // the top of each one's picture, its cup up under the lip
            static readonly Color Honey = new Color(1.22f, 1.2f, 1.14f), Lit = new Color(1.15f, 1.15f, 1.15f);  // (wet: it catches more light than wax does)

            public CombTheme()
            {
                Kit = "Comb";
                EaveLow = LipLow; EaveOut = LipOut;
                Ground = "ground";
                GroundOver = 4;
                Crust = "crust";
                CrustOver = 2;
                Joined = true;
                South = new Color(0.68f, 0.66f, 0.42f);
                West = new Color(0.60f, 0.58f, 0.40f);
                East = new Color(0.34f, 0.35f, 0.36f);
                North = new Color(0.31f, 0.32f, 0.34f);
                Up = new Color(1.02f, 0.95f, 0.88f);
                Floor = new Color(0.83f, 0.74f, 0.72f);
                LampLight = new Color(0.84f, 0.50f, 0.36f);
                LampReach = 185f;
                LampZ = 50f;
                Beyond = new Color(0.075f, 0.060f, 0.055f);
                Shaft = new[] { "comb_oo", "comb_oc", "comb_co" }; ShaftLow = 0.14f; ShaftHigh = 0.80f; ShaftTint = new Color(1.0f, 0.86f, 0.78f);
                Tints["driptop"] = Tints["pool"] = new Color(0.68f, 0.70f, 0.9f);
                Tints["drip"] = new Color(0.68f, 0.70f, 0.5f);
                Tints["burr"] = new Color(0.72f, 0.72f, 0.8f);
                Tints["knob"] = Tints["liptop"] = new Color(0.68f, 0.74f, 0.78f);
                Tints["lip"] = new Color(0.80f, 0.78f, 0.5f);
                Tints["queen"] = new Color(0.9f, 0.9f, 0.6f);
                Tints["branch"] = new Color(0.62f, 0.60f, 0.72f);
                Tints["crust"] = new Color(1.10f, 1.14f, 1.04f);
                Tints["post"] = new Color(1f, 0.92f, 0.6f);
                Tints["blocktop"] = Tints["sealedtop"] = new Color(0.70f, 0.78f, 0.75f);
                Tints["blockside"] = Tints["sealedside"] = new Color(1.3f, 1.3f, 0.8f);
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// Which cells are kept at a place on a wall: 0 capped, 1 open, 2 full of honey. Two panels that meet there both begin or end with it.
            static int Store(Vector3 at)
            {
                float d = ArDice(at.x, at.y, 3);
                return d < 0.2f ? 0 : d < 0.52f ? 1 : 2;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                if (s < 0.5f)
                    s = w - ArPanel;  // (what's left over at the start: the end of a panel)
                int from = Store(r.At(s, 0f));
                return Comb[from, r.Len > 0f ? Store(r.At(s + ArPanel, 0f)) : from];
            }

            /// How far along its line a place on an edge is, left to right as you look at it from outside, on the walls' lattice.
            static float Along(bool alongX, float way, float at) => alongX ? (at - ArLatX) * way : (ArLatY - at) * way;

            /// The nth run of honey over a stretch of edge ArHalf wide (`cell`, on that line): which drip and where, or -1.
            static int Drip(int cell, bool alongX, float line, float way, int nth, out float at)
            {
                int side = (alongX ? 0 : 2) + (way > 0f ? 0 : 1);
                at = cell * ArHalf + (nth == 0 ? 5f : 20f) + 11f * ArDice(cell * ArHalf, line, 40 + side + nth * 4);
                return ArDice(cell * ArHalf, line, 20 + side) > (nth == 0 ? 0.72f : 0.36f) ? -1 : Mathf.Min(3, (int)(ArDice(cell * ArHalf, line, 50 + side + nth * 4) * 4f));
            }

            static int Lamps(ArRun r) => r.Len < LampRun ? 0 : Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery));

            /// Where a run's nth lamp hangs: the middle of a half panel, so nothing drawn beside it cuts it.
            static float LampAt(ArRun r, int i) => r.First + ArHalf * 0.5f + Mathf.Round(((i + 0.5f) * r.Len / Lamps(r) - r.First - ArHalf * 0.5f) / ArHalf) * ArHalf;

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                bool alongX = r.Along.Y == 0f;
                float way = alongX ? r.Out.Y : r.Out.X, line = alongX ? r.P.Y : r.P.X, t0 = Along(alongX, way, alongX ? r.P.X : r.P.Y) + s0, t1 = t0 + s1 - s0, mid = (s0 + s1) * 0.5f;
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                // the lip, standing out from the face
                for (float t = t0; t < t1 - 0.05f;)
                {
                    float next = Mathf.Min(t1, (Mathf.Floor(t / ArPanel + 0.001f) + 1f) * ArPanel), u = ArPart(t, next - t, ArPanel, out float u1), a0 = s0 + t - t0, a1 = s0 + next - t0;
                    p.Quads.Add(a.ArOf("lip", r.At(a0, LipLow, LipOut), r.At(a1, LipLow, LipOut), r.At(a1, LipHigh, LipOut - 1.3f), r.At(a0, LipHigh, LipOut - 1.3f), face, Lit, u, 0f, u1, 1f));
                    t = next;
                }
                // honey down it
                for (int cell = Mathf.FloorToInt(t0 / ArHalf); cell * ArHalf < t1; cell++)
                    for (int n = 0; n < 2; n++)
                    {
                        int k = Drip(cell, alongX, line, way, n, out float t);
                        if (k < 0 || t < t0 || t >= t1)
                            continue;
                        float s = s0 + t - t0, low = DripTop - DripHigh[k];
                        p.Quads.Add(a.ArOf(Drips[k], r.At(s - 6f, low, DripOut), r.At(s + 6f, low, DripOut), r.At(s + 6f, DripTop, DripOut), r.At(s - 6f, DripTop, DripOut), face, Honey));
                    }
                // queen cells
                if (r.Len >= QueenRun && s1 - s0 > ArHalf - 1f && !Lamped(r, mid))
                {
                    var at = r.At(mid, 0f);
                    float d = ArDice(at.x, at.y, 5);
                    if (d < QueenShare)
                    {
                        int n = d < QueenShare * 0.6f ? 2 : 1;
                        p.Wires = new ArWire[n];
                        for (int i = 0; i < n; i++)
                        {
                            int k = ArDice(at.x, at.y, 6 + i) < 0.5f ? 0 : 1;
                            float s = mid + (n == 1 ? 0f : i == 0 ? -8f : 8f);
                            p.Wires[i] = new ArWire { A = r.At(s, QueenTop[k] - 38f, QueenOut), B = r.At(s, QueenTop[k], QueenOut), Half = 8f, Pic = Queens[k], Col = Color.white, Facing = face, U1 = 1f };
                        }
                    }
                }
                if (s0 < 0.5f)
                    Post(a, p, r, 0f, 1f);
                if (s1 > r.Len - 0.5f)
                    Post(a, p, r, r.Len, -1f);
            }

            static bool Lamped(ArRun r, float s)
            {
                for (int i = Lamps(r) - 1; i >= 0; i--)
                    if (Mathf.Abs(LampAt(r, i) - s) < 1f)
                        return true;
                return false;
            }

            /// This face's side of the wax on an outer corner (end: where along the run, `into` it which way): the bevel it shares, its front, and back to the wall.
            static void Post(ArenaApp a, ArPiece p, ArRun r, float end, float into)
            {
                Vector3 past = r.At(end - into * 3f, 0f, 3f), under = r.At(end - into * 3f, 0f, -3f);
                if (a.ArInWall(past.x, past.y) || a.ArInWall(under.x, under.y))
                    return;  // (the wall goes on, or another meets it)
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                for (int i = 0; i < 3; i++)
                {
                    float s0 = i == 0 ? -3.4f : i == 1 ? -1f : 4.6f, d0 = i == 0 ? 1f : i == 1 ? 3.6f : 3.2f, s1 = i == 0 ? -1f : i == 1 ? 4.6f : 6f, d1 = i == 0 ? 3.6f : i == 1 ? 3.2f : 0f;
                    float u0 = i == 0 ? 0f : i == 1 ? 0.3f : 0.78f, u1 = i == 0 ? 0.3f : i == 1 ? 0.78f : 1f, own = i == 0 ? 1.02f : i == 1 ? 1.15f : 0.8f;
                    if (into < 0f) { (s0, s1) = (s1, s0); (d0, d1) = (d1, d0); (u0, u1) = (1f - u1, 1f - u0); }
                    s0 = end + into * s0; s1 = end + into * s1;
                    for (int j = 0; j < 3; j++)
                    {
                        float z0 = j * 24f, z1 = z0 + 24f, f0 = PostFlare[j], f1 = PostFlare[j + 1];
                        float o0 = d0 > 0f ? 1f : 0f, o1 = d1 > 0f ? 1f : 0f, b0 = s0 * into < end * into ? -into : 0f, b1 = s1 * into < end * into ? -into : 0f;  // (out from the wall, and past its end)
                        var q = a.ArOf("post", r.At(s0 + b0 * f0, z0, d0 + o0 * f0), r.At(s1 + b1 * f0, z0, d1 + o1 * f0), r.At(s1 + b1 * f1, z1, d1 + o1 * f1), r.At(s0 + b0 * f1, z1, d0 + o0 * f1), face, new Color(own, own, own, 1f), u0, z0 / PvWallH, u1, z1 / PvWallH);
                        q.Side = true;
                        p.Quads.Add(q);
                    }
                }
            }

            /// Lit drops of honey.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (int i = Lamps(r) - 1; i >= 0; i--)
                {
                    float s = LampAt(r, i);
                    if (s < 8f || s > r.Len - 8f)
                        continue;
                    a.arLamps.Add(new ArLamp { At = r.At(s, LampZ, 13f), Out = r.Out });
                    var p = new ArPiece { Mid = r.At(s, LampZ, LampOut), R = 24f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true };
                    if (a.pvGpu)
                        p.Wires = new[] { new ArWire { A = r.At(s, LampTop - LampHigh, LampOut), B = r.At(s, LampTop, LampOut), Half = LampHalf, Pic = "lamp", Col = new Color(0.56f, 0.54f, 0.5f, 1f), U1 = 1f } };  // (lit by itself)
                    else
                    {
                        Vector3 lo = r.At(s - 3.5f, 0f, LampOut - 3.5f), hi = r.At(s + 3.5f, 0f, LampOut + 3.5f);
                        a.ArBoxQuads(p.Quads, Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), LampZ - 4f, Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y), LampZ + 8f, new Color(1f, 0.85f, 0.5f));
                    }
                    a.arPieces.Add(p);
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// A place on a top's edge, `t` along it and `off` out of it.
            static Vector3 On(bool alongX, float line, float way, float t, float off, float z) =>
                alongX ? new Vector3(ArLatX + t * way, line + off * way, z) : new Vector3(line + off * way, ArLatY - t * way, z);

            /// The lip from above, standing out over the drop, and the honey coming over it.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                float t0 = Along(alongX, way, from), t1 = Along(alongX, way, to);
                if (t0 > t1)
                    (t0, t1) = (t1, t0);
                const float z = PvWallH + 0.2f, zd = PvWallH + 0.8f;
                for (float t = t0; t < t1 - 0.05f;)
                {
                    float next = Mathf.Min(t1, (Mathf.Floor(t / ArPanel + 0.001f) + 1f) * ArPanel), u = ArPart(t, next - t, ArPanel, out float u1);
                    top.Quads.Add(a.ArOf("liptop", On(alongX, line, way, t, 4f, z), On(alongX, line, way, next, 4f, z), On(alongX, line, way, next, -8f, z), On(alongX, line, way, t, -8f, z), Sky, Lit, u, 0f, u1, 1f));
                    t = next;
                }
                for (int cell = Mathf.FloorToInt(t0 / ArHalf); cell * ArHalf < t1; cell++)
                    for (int n = 0; n < 2; n++)
                    {
                        int k = Drip(cell, alongX, line, way, n, out float t);
                        if (k >= 0 && t >= t0 && t < t1)
                            top.Quads.Add(a.ArOf(DripTops[k], On(alongX, line, way, t - 6f, 6f, zd), On(alongX, line, way, t + 6f, 6f, zd), On(alongX, line, way, t + 6f, -10f, zd), On(alongX, line, way, t - 6f, -10f, zd), Sky, Honey));
                    }
                return true;
            }

            static void Flat(ArenaApp a, ArPiece top, string pic, float x, float y, float half, float z) =>
                top.Quads.Add(a.ArOf(pic, new Vector3(x - half, y + half, z), new Vector3(x + half, y + half, z), new Vector3(x + half, y - half, z), new Vector3(x - half, y - half, z), Sky, Honey));

            /// The corners' wax, honey pooled where it runs over, comb the bees put wherever there's room; the branch where there's no floor behind the wall.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    if (!a.ArInWall(cx + sx * 2f, cy + sy * 2f) && !a.ArInWall(cx + sx * 2f, cy - sy * 2f) && !a.ArInWall(cx - sx * 2f, cy + sy * 2f))
                        Flat(a, top, "knob", cx - sx * 1.2f, cy - sy * 1.2f, 7f, PvWallH + 0.6f);
                }
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, off = 44f;
                if (length >= BranchRun && (alongX ? !a.ArOnFloor(mx, my - off) || !a.ArOnFloor(mx, my + off) : !a.ArOnFloor(mx - off, my) || !a.ArOnFloor(mx + off, my)))
                {
                    float s0 = (alongX ? x0 : y0) - (alongX ? ArLatX : ArLatY), u = ArPart(s0, alongX ? x1 - x0 : y1 - y0, BranchLong, out float u1);
                    top.R += 30f;
                    top.Wires = new[] { new ArWire { A = alongX ? new Vector3(x0, my, BranchZ) : new Vector3(mx, y0, BranchZ), B = alongX ? new Vector3(x1, my, BranchZ) : new Vector3(mx, y1, BranchZ),
                        Half = BranchHalf, Pic = ArOneOf(Branches, Mathf.Floor(s0 / BranchLong + 0.001f), alongX ? my : mx, 8), Col = new Color(1.25f, 1.25f, 1.25f, 1f), Facing = Sky, U0 = u, U1 = u1 } };
                    return;
                }
                if (Mathf.Min(x1 - x0, y1 - y0) < 34f)
                    return;
                float d = ArDice(mx, my, 21), slack = (Mathf.Min(x1 - x0, y1 - y0) - ArHalf) * 0.4f;
                mx += (ArDice(mx, my, 23) - 0.5f) * slack;
                my += (ArDice(mx, my, 24) - 0.5f) * slack;
                if (d < BurrShare)
                    Flat(a, top, ArOneOf(Burrs, x0, y0, 22), mx, my, 20f, PvWallH + 1.2f);
                else if (d > 1f - PoolShare)
                    Flat(a, top, ArOneOf(Pools, x0, y0, 22), mx, my, 17f, PvWallH + 0.4f);
            }

            public override void DressFloor(ArenaApp a) { }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "sealedtop" : BlockTops[(p.Seed & 0xffff) % BlockTops.Length];
                side = heavy ? "sealedside" : BlockSides[(p.Seed >> 4 & 0xffff) % BlockSides.Length];
                h = 34f;
            }
        }
    }
}
