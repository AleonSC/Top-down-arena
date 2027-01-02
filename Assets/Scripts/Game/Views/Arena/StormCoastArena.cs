using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Storm Herald's arena in the 3D view: a harbour the sea is breaking over (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup,
    /// `LOOK=stormcoast`). Wet blocks under a coping, weed at their feet, tarred piles on the joints, caged lamps, foghorns, drains pouring, water running
    /// off the tops into foam; bollards along the rim, a heavy sea past it and a lighthouse in that; wet quay slabs, lobster pots for crates (heavy ones:
    /// bound in iron). What moves by itself (rain, waves, lightning) is StormCoastWeather.cs. His strikes are amber and pale blue rings on the floor, so
    /// there's nothing round or lit on it here, and lightning keeps to the wall tops.
    public partial class ArenaApp
    {
        sealed partial class StormCoastTheme : ArTheme
        {
            const float FootOut = 8f, FootIn = 1.2f, FootHigh = 7f, LedgeOut = 4.8f, LedgeLow = 60f, LedgeHigh = 69.6f, CopeIn = 1f, TopZ = PvWallH + 0.4f;
            const float RingShare = 0.24f, DrainShareOf = 0.42f, LadderShare = 0.62f, HornShare = 0.80f;  // of whole panels without a lamp, one after the other
            const float RimRun = 108f, PostEvery = 144f, WaveEvery = 72f;
            const float Run = 504f, RunLong = 580f, Spill = 252f, SpillLong = 296f;  // foam and sea, falling water: how much before it begins again, and how much there is (stormcoast.py: RUN, LAP, SPILL, SLIP)
            const float SeaZ = -46f, SeaCell = 108f, SeaBig = 11f * SeaCell / Run, SeaFar = 760f;
            static readonly string[] Stones = { "stone0", "stone1", "stone2", "stone3", "stone4" }, Feet = { "foot0", "foot1" }, Cornices = { "cornice0", "cornice1", "cornice2" }, Copes = { "cope0", "cope1", "cope2" };
            static readonly string[] Lids = { "lid0", "lid1", "lid2", "lid3", "lid4", "lid5" }, Weeds = { "weed0", "weed1", "weed2" }, Falls = { "fall0", "fall1", "fall2" }, Laces = { "lace0", "lace1", "lace2" }, Floats = { "floats0", "floats1", "floats2", "floats3" };
            static readonly Color Water = new Color(0.44f, 0.50f, 0.54f, 1f), Mist = new Color(0.72f, 0.81f, 0.86f, 1f);  // (lit by itself: a half is as it was made; the mist is only a colour)

            enum On { Nothing, Ring, Drain, Ladder, Horn, Lamp }

            /// Where the waves break: the middle of the rim's top there, the way in, how big they are.
            struct Rim { public Vector3 At; public V2 In; public float Big, Share; }
            readonly List<Rim> rims = new List<Rim>();
            readonly List<Vector3> tops = new List<Vector3>();  // where lightning can strike
            Vector3 beacon;  // the lighthouse's lamp

            public StormCoastTheme()
            {
                Kit = "StormCoast";
                Deep = Gain = 1f;  // (its pictures and its water were fitted to the mockup as they are)
                Slabs = new[] { "quay0", "quay1", "quay2", "quay3", "quay4", "quay5", "quay6", "quay7", "quay8", "quay9" };
                Tops = Lids;
                FaceHigh = 61f;
                EaveLow = LedgeLow; EaveOut = LedgeOut; FootStands = FootOut;
                South = new Color(0.47f, 0.58f, 0.61f);
                West = new Color(0.46f, 0.57f, 0.62f);
                East = new Color(0.28f, 0.36f, 0.41f);
                North = new Color(0.25f, 0.32f, 0.37f);
                Up = new Color(1.27f, 1.43f, 1.52f);
                Floor = new Color(0.94f, 1.18f, 1.27f);
                LampLight = new Color(1.10f, 0.84f, 0.52f);
                LampReach = 124f;
                LampZ = 40f;
                Beyond = new Color(0.030f, 0.055f, 0.070f);
                Shaft = Stones; ShaftTint = new Color(1.8f, 1.95f, 2.0f);
            }

            // --- Standing things ----------------------------------------------------------------------------------------------------------------

            /// A picture taken looking down as the game's camera does, `high` in all round `mid`, turned to the camera.
            static ArWire Standing(string pic, Vector3 mid, float wide, float high, Vector3 facing, Color c) =>
                new ArWire { A = mid - new Vector3(0f, 0f, high * 0.5f), B = mid + new Vector3(0f, 0f, high * 0.5f), Half = wide * 0.5f, Pic = pic, Facing = facing, Col = c, U1 = 1f };

            /// The same flat on a wall, `d` off it: what of it lies in s0..s1.
            static ArQuad OnWall(ArenaApp a, string pic, ArRun r, float mid, float wide, float z, float high, float d, float s0, float s1) => Hung(a, pic, r, mid, wide, z - high * 0.5f, z + high * 0.5f, d, s0, s1);

            static ArQuad Tinted(ArQuad q, float r, float g, float b)
            {
                q.Own = new Color(q.Own.r * r, q.Own.g * g, q.Own.b * b, q.Own.a);
                return q;
            }

            // --- Water that runs ----------------------------------------------------------------------------------------------------------------

            /// Falling water between two lines across it, `t0` and `t1` down its picture: `k0` and `k1` how much of it there is at each. A, B: its left side,
            /// from the upper line to the lower; D, C: its right.
            static ArQuad Falling(ArenaApp a, string pic, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 pd, float from, float t0, float t1, float k0, float k1, float speed)
            {
                float u = Mathf.Repeat(from + t0, Spill);
                var q = a.ArOf(pic, pa, pb, pc, pd, Vector3.zero, Water, u / SpillLong, 1f, (u + t1 - t0) / SpillLong, 0f);
                Flowing(a, ref q, pic, Spill, SpillLong, -speed);
                q.La = q.Ld = (a.pvGpu ? Water : q.Own).WithAlpha(k0 * (a.pvGpu ? 1f : 0.3f));
                q.Lb = q.Lc = (a.pvGpu ? Water : q.Own).WithAlpha(k1 * (a.pvGpu ? 1f : 0.3f));
                return q;
            }

            static void Flowing(ArenaApp a, ref ArQuad q, string pic, float loop, float long_, float speed)
            {
                if (!a.pvGpu || !a.arPics.TryGetValue(pic, out var p))
                    return;
                float w = p.U1 - p.U0, s = p.Paint ? -1f : 1f;
                q.Base = s * p.U0; q.Loop = w * loop / long_; q.Flow = s * w * speed / long_;
                if (s < 0f)
                    q.Base -= q.Loop;  // (paint counts down)
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// What the whole panel from `s` bears: a lamp on every third, something else on most of the others.
            static On Bears(ArRun r, float s)
            {
                if (s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return On.Nothing;  // (what's left over at an end)
                int i = Mathf.RoundToInt((s - r.First) / ArPanel), n = (int)((r.Len - r.First + 0.1f) / ArPanel);
                if (n < 3 ? i == n / 2 : i % 3 == 1)
                    return On.Lamp;
                var at = r.At(s + ArHalf, 0f);
                float d = ArDice(at.x, at.y, 3);
                return d < RingShare ? On.Ring : d < DrainShareOf ? On.Drain : d < LadderShare ? On.Ladder : d < HornShare ? On.Horn : On.Nothing;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var at = r.At(s + w * 0.5f, 0f);
                return ArOneOf(Stones, at.x, at.y, 4);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                float at = Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First, mid = at + ArHalf;
                var place = r.At(mid, 0f);
                var on = Bears(r, at);
                Turns(a, r, s0, s1, out float e0, out float e1);
                Mould(a, p, r, ArOneOf(Feet, place.x, place.y, 31), s0, s1, e0, e1, FootOut, 0f, FootIn, FootHigh, 0f, 1f);
                if (on == On.Drain) p.Quads.Add(OnWall(a, "drain", r, mid, 34f, 37f, 38f, 1f, s0, s1));
                if (on == On.Ring) p.Quads.Add(OnWall(a, "ring", r, mid, 76f, 24f, 52f, 5f, s0, s1));
                if (on == On.Horn) p.Quads.Add(Tinted(OnWall(a, "horn", r, mid, 32f, 37f, 44f, 3f, s0, s1), 1.7f, 1.4f, 1.3f));
                Mould(a, p, r, ArOneOf(Cornices, place.x, place.y, 32), s0, s1, e0, e1, LedgeOut, LedgeLow, LedgeOut, LedgeHigh, 0f, 1f);
                if (on == On.Ladder) p.Quads.Add(OnWall(a, "ladder", r, mid, 18f, 38f, 80f, 5.4f, s0, s1));
                p.Quads.Add(Tinted(OnWall(a, ArOneOf(Weeds, place.x, place.y, 6), r, mid, ArPanel, 13.5f, 38f, 5f, s0, s1), 1.15f, 1.4f, 0.9f));
            }

            /// The piles on the joints, the lamps, the drains' water, what runs off the tops, and the foam along the foot.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var ahead = r.At(r.Len * 0.5f, 0f, 30f);
                bool gpu = a.pvGpu, inside = a.ArOnFloor(ahead.x, ahead.y);
                for (float s = r.First; gpu && s < r.Len - 3f; s += ArPanel)
                    if (s > 3f)
                        a.arPieces.Add(new ArPiece { Mid = r.At(s, 38f, 4.6f), R = 50f, Near = 5f, Solid = true, Wires = new[] { Standing("pile", r.At(s, 38.5f, 4.6f), 14f, 88f, face, new Color(1.18f, 1.02f, 0.92f, 1f)) } });
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                {
                    float mid = s + ArHalf;
                    var on = Bears(r, s);
                    if (on == On.Lamp)
                    {
                        if (inside)
                        {
                            a.arLamps.Add(new ArLamp { At = r.At(mid, LampZ, 20f), Out = r.Out, Light = LampLight, Down = 1.7f });
                            a.arPaint.Add(Pool(a, r, mid));
                        }
                        var p = new ArPiece { Mid = r.At(mid, 36f, 11f), R = 28f, Near = 4f, Out = r.Out, Solid = true, Glow = true, Halo = new Color(1f, 0.82f, 0.48f, 0.42f), HaloR = 11f };
                        if (gpu) p.Wires = new[] { Standing("lamp", r.At(mid, 45f, 10f), 19f, 26f, Vector3.zero, new Color(0.46f, 0.36f, 0.36f, 1f)) };
                        else a.ArBoxQuads(p.Quads, p.Mid.x - 4f, p.Mid.y - 4f, 32f, p.Mid.x + 4f, p.Mid.y + 4f, 44f, LampLight);
                        a.arPieces.Add(p);
                    }
                    else if (on == On.Drain)
                        a.arPieces.Add(Pouring(a, r, mid));
                }
                var start = r.At(0f, 0f);
                float at = 40f * ArDice(start.x, start.y, 21);
                for (int i = 0; at < r.Len - 14f; i++)
                {
                    float wide = Mathf.Min(r.Len - 2f - at, 14f + 32f * ArDice(start.x + i, start.y, 22));
                    Sheet(a, r, at + 1f, at + wide, i);
                    at += wide + 26f + 70f * ArDice(start.x, start.y + i, 23);
                }
                Foam(a, r);
            }

            /// A lamp's light lying on the wet floor before it.
            static ArPiece Pool(ArenaApp a, ArRun r, float mid)
            {
                var p = new ArPiece { Mid = r.At(mid, 0f, 42f), R = 64f, Out = r.Out };
                var q = a.ArOf("pool", r.At(mid - 40f, 0f, 84f), r.At(mid + 40f, 0f, 84f), r.At(mid + 40f, 0f, 4f), r.At(mid - 40f, 0f, 4f), Vector3.zero, Color.white);
                q.La = q.Lb = q.Lc = q.Ld = new Color(1f, 0.84f, 0.60f, 0.46f);
                q.Glow = true;
                p.Quads.Add(q);
                return p;
            }

            /// Out of a drain, over its lip and down.
            static readonly Vector3[] Arc = { new Vector3(1.6f, 37f, 8.6f), new Vector3(3.4f, 31f, 8.6f), new Vector3(9f, 28f, 8.2f), new Vector3(14.6f, 21f, 7.4f), new Vector3(18f, 10f, 7f), new Vector3(19.6f, 0f, 10f) };  // (off the wall, up, half as wide)

            static ArPiece Pouring(ArenaApp a, ArRun r, float mid)
            {
                var p = new ArPiece { Mid = r.At(mid, 18f, 10f), R = 40f, Near = 6f, Out = r.Out, Solid = true };
                float t = 0f, from = ArDice(p.Mid.x, p.Mid.y, 24) * Spill;
                for (int i = 0; i + 1 < Arc.Length; i++)
                {
                    Vector3 u = Arc[i], v = Arc[i + 1];
                    float next = t + new Vector2(v.x - u.x, v.y - u.y).magnitude;
                    p.Quads.Add(Falling(a, "jet", r.At(mid - u.z, u.y, u.x), r.At(mid - v.z, v.y, v.x), r.At(mid + v.z, v.y, v.x), r.At(mid + u.z, u.y, u.x), from, t, next, i == 0 ? 0f : 1f, i == Arc.Length - 2 ? 0.5f : 1f, 150f));
                    t = next;
                }
                if (a.pvGpu)
                    p.Wires = new[] { Standing("puff0", r.At(mid, 8f, 22f), 62f, 34f, Vector3.zero, Mist.WithAlpha(0.5f)), Standing("puff2", r.At(mid - 4f, 4f, 23f), 36f, 24f, Vector3.zero, Mist.WithAlpha(0.6f)) };
                return p;
            }

            /// The last wave running off a top: over the coping, down the face, thinner as it goes.
            static readonly Vector3[] Over = { new Vector3(-9f, TopZ + 0.4f, 0f), new Vector3(-1f, TopZ + 0.4f, 0.9f), new Vector3(5f, TopZ - 0.6f, 0.95f), new Vector3(6.4f, 67f, 0.9f), new Vector3(7.8f, 38f, 0.55f), new Vector3(9f, 0f, 0.14f) };  // (off the wall, up, how much of it there is)

            static void Sheet(ArenaApp a, ArRun r, float s0, float s1, int i)
            {
                float mid = (s0 + s1) * 0.5f, t = 0f;
                var at = r.At(mid, 0f);
                string pic = ArOneOf(Falls, at.x, at.y, 25);
                float from = ArDice(at.x, at.y, 26) * Spill;
                ArPiece top = new ArPiece { Mid = r.At(mid, PvWallH, -2f), R = 30f, Near = 20f, Solid = true }, face = new ArPiece { Mid = r.At(mid, 36f, 7f), R = 48f, Near = 5.5f, Out = r.Out, Solid = true };
                for (int k = 0; k + 1 < Over.Length; k++)
                {
                    Vector3 u = Over[k], v = Over[k + 1];
                    float next = t + new Vector2(v.x - u.x, v.y - u.y).magnitude;
                    (k < 2 ? top : face).Quads.Add(Falling(a, pic, r.At(s0, u.y, u.x), r.At(s0, v.y, v.x), r.At(s1, v.y, v.x), r.At(s1, u.y, u.x), from, t, next, u.z, v.z, k < 2 ? 60f : 190f));
                    if (k == 1)
                        from += 31f * (i + 1);
                    t = next;
                }
                if (a.pvGpu)  // (broken white where it leaves the top)
                {
                    float half = (s1 - s0) * 0.62f + 2f, z = TopZ + 0.5f;
                    var q = a.ArOf(ArOneOf(Laces, at.x, at.y, 28), r.At(mid - half, z, 1f), r.At(mid + half, z, 1f), r.At(mid + half, z, -14f), r.At(mid - half, z, -14f), Vector3.zero, Color.white);
                    q.La = q.Lb = q.Lc = q.Ld = new Color(0.80f, 0.89f, 0.94f, 0.85f);
                    top.Quads.Add(q);
                }
                a.arPieces.Add(top);
                a.arPieces.Add(face);
                if (a.pvGpu)
                    a.arPieces.Add(new ArPiece { Mid = r.At(mid, 6f, 12f), R = 50f, Near = 8f, Out = r.Out, Solid = true,
                        Wires = new[] { Standing(i % 2 == 0 ? "puff1" : "puff3", r.At(mid, 7f, 14f), (s1 - s0) * 1.7f + 22f, 36f, Vector3.zero, Mist.WithAlpha(0.58f)) } });
            }

            /// Spray along the foot of a wall, blown along it.
            static void Foam(ArenaApp a, ArRun r)
            {
                float way = r.Along.X + 0.4f * r.Along.Y, from = ArDice(r.P.X, r.P.Y, 27) * Run;
                for (float s = 0f; s < r.Len - 1f; s += ArPanel)
                {
                    float s1 = Mathf.Min(r.Len, s + ArPanel), u = Mathf.Repeat(from + s, Run);
                    var p = new ArPiece { Mid = r.At((s + s1) * 0.5f, 8f, 12f), R = 44f, Near = 7f, Out = r.Out, Solid = true };
                    var q = a.ArOf("foam", r.At(s, 0f, 27f), r.At(s1, 0f, 27f), r.At(s1, 29f, 10f), r.At(s, 29f, 10f), Vector3.zero, Color.white, u / RunLong, 0f, (u + s1 - s) / RunLong, 1f);
                    Flowing(a, ref q, "foam", Run, RunLong, way > 0f ? -14f : 14f);
                    q.La = q.Lb = q.Lc = q.Ld = Mist.WithAlpha(0.92f);
                    p.Quads.Add(q);
                    a.arPieces.Add(p);
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                Cope(a, top, ArOneOf(Copes, Mathf.Floor((from - (alongX ? ArLatX : ArLatY)) / ArPanel + 0.001f), line, 33), alongX, line, from, to, way, LedgeOut, LedgeHigh, CopeIn, 0f, 1f);
                return true;
            }

            /// Slabs; on an outer wall bollards, and the places the sea breaks over it.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                Slabbed(a, top, Lids, Color.white, x0, y0, x1, y1, alongX, length > 0f);
                CopeCorners(a, top, Copes[0], x0, y0, x1, y1, CopeIn, 0f, 1f);
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                if (length < RimRun || !Outer(a, mx, my, alongX))
                    return;
                float first = alongX ? ArLatX : ArLatY;
                if (a.pvGpu && Post(x0, y0, x1, y1, alongX, first + ArHalf * 0.5f, PostEvery, 4f, out var c))
                {
                    top.R += 20f;
                    top.Wires = new[] { Standing("bollard", new Vector3(c.x, c.y, PvWallH + 7f), 15f, 26f, Sky, Color.white) };
                }
                if (Post(x0, y0, x1, y1, alongX, first + ArHalf, WaveEvery, -0.1f, out c))
                {
                    top.SurfAt = new V2(c.x, c.y);
                    top.SurfIn = alongX ? new V2(0f, a.ArOnFloor(mx, my + 44f) ? 1f : -1f) : new V2(a.ArOnFloor(mx + 44f, my) ? 1f : -1f, 0f);
                }
            }

            // --- The floor, and past the walls --------------------------------------------------------------------------------------------------

            /// Nothing on the floor. All round, the sea, and off the far side the lighthouse.
            public override void DressFloor(ArenaApp a)
            {
                rims.Clear(); tops.Clear();
                foreach (var top in a.arPieces)  // (not as they're laid: some are kept, ArenaKeep.cs)
                {
                    if (!top.Top || top.Round > 0f)
                        continue;
                    tops.Add(new Vector3(top.Mid.x, top.Mid.y, TopZ));
                    V2 into = top.SurfIn;
                    if (into.X != 0f || into.Y != 0f)
                        rims.Add(new Rim { At = new Vector3(top.SurfAt.X, top.SurfAt.Y, PvWallH), In = into, Big = into.Y > 0f ? 1.5f : into.Y < 0f ? 1.05f : 1.1f, Share = into.Y > 0f ? 0.86f : into.Y < 0f ? 0.80f : 0.62f });
                }
                float x0 = float.MaxValue, y0 = x0, x1 = -x0, y1 = -x0;
                foreach (var of in new[] { a.arFloors, a.arBoxes })
                    foreach (var r in of)
                    {
                        x0 = Mathf.Min(x0, r.X0); y0 = Mathf.Min(y0, r.Y0); x1 = Mathf.Max(x1, r.X1); y1 = Mathf.Max(y1, r.Y1);
                    }
                for (float y = Mathf.Floor((y0 - SeaFar) / SeaCell) * SeaCell; y < y1 + SeaFar; y += SeaCell)
                    for (float x = Mathf.Floor((x0 - SeaFar) / SeaCell) * SeaCell; x < x1 + SeaFar; x += SeaCell)
                        if (x < x0 + 40f || x + SeaCell > x1 - 40f || y < y0 + 40f || y + SeaCell > y1 - 40f)
                            Sea(a, x, y, x0, y0, x1, y1);
                beacon = new Vector3(Mathf.Lerp(x0, x1, 0.79f), y0 - 70f, 102f);
                if (a.pvGpu)
                    a.arPieces.Add(new ArPiece { Mid = new Vector3(beacon.x, beacon.y, 50f), R = 150f, Solid = true, Wires = new[] { Standing("beacon", new Vector3(beacon.x, beacon.y, 50f), 150f, 250f, Vector3.zero, new Color(0.42f, 0.47f, 0.50f, 1f)) } });
            }

            static void Sea(ArenaApp a, float x, float y, float x0, float y0, float x1, float y1)
            {
                const float over = Run * SeaBig;
                float u = Mathf.Repeat(x, over), v = Mathf.Repeat(y, over);
                if (v + SeaCell > over + 0.5f) v = over - SeaCell;
                float r = x + SeaCell, b = y + SeaCell;
                var q = a.ArOf("sea", new Vector3(x, b, SeaZ), new Vector3(r, b, SeaZ), new Vector3(r, y, SeaZ), new Vector3(x, y, SeaZ), Vector3.zero, Color.white, u / (RunLong * SeaBig), 1f - (v + SeaCell) / over, (u + SeaCell) / (RunLong * SeaBig), 1f - v / over);
                Flowing(a, ref q, "sea", Run, RunLong, -16f / SeaBig);
                float k = a.pvGpu ? 0.5f : 1f;
                var c = new Color(q.Own.r * k, q.Own.g * k, q.Own.b * k);
                q.La = c.WithAlpha(Left(x, b, x0, y0, x1, y1)); q.Lb = c.WithAlpha(Left(r, b, x0, y0, x1, y1)); q.Lc = c.WithAlpha(Left(r, y, x0, y0, x1, y1)); q.Ld = c.WithAlpha(Left(x, y, x0, y0, x1, y1));
                var p = new ArPiece { Mid = new Vector3(x + SeaCell * 0.5f, y + SeaCell * 0.5f, SeaZ), R = SeaCell * 0.75f };
                p.Quads.Add(q);
                a.arOutside.Add(p);
            }

            /// How much of the sea is left at a place: it goes into the dark, far from the arena.
            static float Left(float x, float y, float x0, float y0, float x1, float y1)
            {
                float dx = Mathf.Max(Mathf.Max(x0 - x, x - x1), 0f), dy = Mathf.Max(Mathf.Max(y0 - y, y - y1), 0f);
                return Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / SeaFar);
            }

            // --- Crates -----------------------------------------------------------------------------------------------------------------------

            /// Lobster pots.
            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "heavytop" : p.Id % 2 == 0 ? "pottop0" : "pottop1";
                side = heavy ? "heavyside" : p.Id % 2 == 0 ? "potside0" : "potside1";
                h = 34f;
            }

            /// Their floats.
            public override void DressCrate(ArenaApp a, ArPiece k, Prop p, float z)
            {
                if (a.pvGpu && p.Kind != PropKind.HeavyCrate)
                    k.Wires = new[] { Standing(ArOneOf(Floats, p.Id, 0f, 52), new Vector3(p.Pos.X, p.Pos.Y, z + 3f), 30f, 24f, Vector3.zero, new Color(0.50f, 0.54f, 0.56f, k.Near)) };
            }
        }
    }
}
