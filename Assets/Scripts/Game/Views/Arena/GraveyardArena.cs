using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Lich's arena in the 3D view: an old churchyard by moonlight (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup,
    /// `LOOK=graveyard`). Rough mossy stone between piers, tombs with his green fire behind their gates, headstones leaning on the walls, ivy, iron
    /// lanterns; turf on the tops, the outer walls in railings between stone posts and dead trees behind the far one; old paving with a ring of setts in
    /// the middle, chest tombs for crates (heavy ones: strapped with iron). Green is only ever light here, as his zombies are green.
    public partial class ArenaApp
    {
        sealed class GraveyardTheme : ArTheme
        {
            const float TombShare = 0.34f, GraveShare = 0.36f, IvyShare = 0.62f, HungShare = 0.26f;  // of every other whole panel, of the rest; of half panels with nothing on, and with graves
            const float FootOut = 2.6f, FootIn = 1.7f, FootHigh = 6.6f, LedgeOut = 3.8f, LedgeLow = 60f, LedgeHigh = 65.4f, CopeIn = 4f;
            const float PierHalf = 4.8f, PierOut = 3.2f, LampEvery = 216f, LampRun = 100f, ArmOut = 11f, LampLow = 30.8f;
            const float RimRun = 108f, FenceHigh = 25f, PostEvery = 144f, PostHalf = 7f, PostHigh = 21f, TuftShare = 0.7f;
            const float TreeEvery = 324f, TreeHigh = 112f, TreeRoom = 160f;
            const float SettsR = 118f;
            static readonly string[] Stones = { "stone0", "stone1", "stone2", "stone3", "stone4" }, Graves = { "graves0", "graves1", "graves2", "graves3", "graves4", "graves5" }, Tombs = { "tomb0", "tomb1" };
            static readonly string[] Feet = { "foot0", "foot1" }, Cornices = { "cornice0", "cornice1", "cornice2" }, Copes = { "cope0", "cope1", "cope2" };
            static readonly string[] Climbing = { "ivy0", "ivy1" }, Hanging = { "ivy2", "ivy3" }, Verges = { "verge0", "verge1", "verge2" }, Clumps = { "clump0", "clump1", "clump2", "clump3" }, Trees = { "tree0", "tree1", "tree2" };
            static readonly string[] Shut = { "lid0", "lid2" }, Ajar = { "lid1", "lid3" }, Sides = { "side0", "side1" };
            static readonly Color Iron = new Color(0.085f, 0.085f, 0.095f), Marble = new Color(0.31f, 0.33f, 0.345f), Behind = new Color(0.45f, 0.45f, 0.47f), Bark = new Color(0.62f, 0.64f, 0.70f, 1f);
            static readonly Color Shine = new Color(0.62f, 0.62f, 0.62f, 1f), Soul = new Color(0.15f, 0.45f, 0.31f);  // (lit by itself; a half is as it was made)

            enum Dress { None, Tomb, Graves }

            public GraveyardTheme()
            {
                Kit = "Graveyard";
                Slabs = new[] { "flags0", "flags1", "flags2", "flags3", "flags4", "flags5", "flags6", "flags7", "flags8", "flags9" };
                Crust = "turf";
                CrustOver = 2;
                FaceHigh = 58.5f;
                EaveLow = LedgeLow; EaveOut = LedgeOut; FootStands = FootOut;
                South = new Color(0.61f, 0.73f, 0.70f);
                West = new Color(0.54f, 0.66f, 0.64f);
                East = new Color(0.15f, 0.26f, 0.24f);
                North = new Color(0.14f, 0.23f, 0.22f);
                Up = new Color(1.10f, 1.20f, 1.30f);
                Floor = new Color(0.91f, 1.04f, 1.10f);
                LampLight = new Color(0.24f, 0.52f, 0.39f);
                LampReach = 170f;
                LampZ = 40f;
                Beyond = new Color(0.045f, 0.055f, 0.066f);
                Shaft = Stones; ShaftTint = new Color(1.35f, 1.42f, 1.42f);
                Tints["lid"] = Tints["boundlid"] = new Color(0.86f, 0.87f, 0.85f);
                Tints["tomb"] = Tints["pier"] = new Color(1.06f, 1.02f, 1.02f);
                Tints["graves"] = new Color(1.04f, 1f, 1.06f);
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// What a whole panel from `s` bears.
            static Dress On(ArRun r, float s)
            {
                if (s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return Dress.None;  // (what's left over at an end)
                var at = r.At(s + ArHalf, 0f);
                float d = ArDice(at.x, at.y, 3);
                bool next = Mathf.RoundToInt((s - r.First) / ArPanel) % 2 == 1;  // (no two tombs side by side)
                return d < TombShare ? next ? Dress.None : Dress.Tomb : d < TombShare + GraveShare ? Dress.Graves : Dress.None;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var at = r.At(s + w * 0.5f, 0f);
                return whole && On(r, s) == Dress.Tomb ? "tombwall" : ArOneOf(Stones, at.x, at.y, 4);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                float at = Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First, mid = at + ArHalf;
                Vector3 place = r.At(mid, 0f), here = r.At((s0 + s1) * 0.5f, 0f);
                var on = On(r, at);
                float dice = ArDice(here.x, here.y, 5);
                if (on == Dress.Tomb)
                    p.Quads.Add(SelfLit(Hung(a, "gate", r, mid, 27f, 3.4f, 49.8f, 0.8f, s0, s1), Shine));
                bool climbs = on == Dress.None && dice < IvyShare * 0.5f, hangs = !climbs && dice < (on == Dress.None ? IvyShare : on == Dress.Graves ? HungShare : 0f);
                if (climbs && s1 - s0 > 30f)
                    p.Quads.Add(Ivy(a, r, Climbing, here, s0, s1, 3f, 2f));
                Turns(a, r, s0, s1, out float e0, out float e1);
                Mould(a, p, r, ArOneOf(Feet, place.x, place.y, 31), s0, s1, e0, e1, FootOut, 0f, FootIn, FootHigh, 0f, 1f);
                Mould(a, p, r, ArOneOf(Cornices, place.x, place.y, 32), s0, s1, e0, e1, LedgeOut, LedgeLow, LedgeOut, LedgeHigh, (LedgeLow - 59.7f) / 6.6f, (LedgeHigh - 59.7f) / 6.6f);
                if (hangs && s1 - s0 > 30f)
                    p.Quads.Add(Ivy(a, r, Hanging, here, s0, s1, 1.2f, -3f));
                // the piers on the joints, each side of one with its own panel, so neither is drawn over
                if (Joint(r, s0))
                    Pier(a, p, r, s0, 1f);
                if (Joint(r, s1))
                    Pier(a, p, r, s1, -1f);
                if (on == Dress.Tomb)
                {
                    Tomb(a, p, r, ArOneOf(Tombs, place.x, place.y, 6), mid, s0, s1);
                    return;
                }
                if (on == Dress.Graves)  // (their backs first: how thick they are)
                    for (int i = 2; i >= 0; i--)
                    {
                        var q = Hung(a, ArOneOf(Graves, place.x, place.y, 6), r, mid, 62f, 0f, 42f, 8.2f - i * 1.3f, s0, s1, false, 5.4f);
                        if (i > 0)
                            q.Own *= Behind;
                        q.Bare = i < 2;
                        p.Quads.Add(q);
                    }
                else
                    p.Quads.Add(a.ArOf(ArOneOf(Verges, place.x, place.y, 8), r.At(s0, 0f, 4.6f), r.At(s1, 0f, 4.6f), r.At(s1, 7.2f, 4f), r.At(s0, 7.2f, 4f), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white,
                        Mathf.Clamp01((s0 - at) / ArPanel), 0f, Mathf.Clamp01((s1 - at) / ArPanel), 1f));
            }

            /// Ivy over half a panel, turned round now and then so no two hang alike.
            static ArQuad Ivy(ArenaApp a, ArRun r, string[] of, Vector3 here, float s0, float s1, float off, float back) =>
                Hung(a, ArOneOf(of, here.x, here.y, 7), r, (s0 + s1) * 0.5f, 36f, 2f, 70f, off, s0, s1, ArDice(here.x, here.y, 9) < 0.5f, back);

            static void Pier(ArenaApp a, ArPiece p, ArRun r, float s, float way)
            {
                const float past = 1.8f, u = 0.5f * past / PierHalf;  // (a little past the joint: the wall beside it is further back, and drawn over the other half)
                float end = s + way * PierHalf, from = s - way * past;
                Vector3 m0 = r.At(from, 0.3f, PierOut), m1 = r.At(from, 60.3f, PierOut), e0 = r.At(end, 0.3f, PierOut), e1 = r.At(end, 60.3f, PierOut), b0 = r.At(end, 0.3f), b1 = r.At(end, 60.3f);
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var side = new Vector3(r.Along.X * way, r.Along.Y * way, 0f);
                var q = way < 0f ? a.ArOf("pier", b0, e0, e1, b1, side, Color.white, 0f, 0f, 0.3f, 1f) : a.ArOf("pier", e0, b0, b1, e1, side, Color.white, 0.7f, 0f, 1f, 1f);
                q.Side = true;
                if (way > 0f)
                    ArBeside(p, r, end, 5f, 6f, 60f);
                p.Quads.Add(q);
                p.Quads.Add(way < 0f ? a.ArOf("pier", e0, m0, m1, e1, face, Color.white, 0f, 0f, 0.5f + u, 1f) : a.ArOf("pier", m0, e0, e1, m1, face, Color.white, 0.5f - u, 0f, 1f, 1f));
            }

            /// A tomb's front: its step and its roof from above, its columns and gable.
            static void Tomb(ArenaApp a, ArPiece p, ArRun r, string front, float mid, float s0, float s1)
            {
                const float step = 31f, low = 3.4f, eaves = 50.4f, ridge = 65f, off = 5.6f;
                float a0 = Mathf.Max(s0, mid - step), a1 = Mathf.Min(s1, mid + step), z0 = eaves + (ridge - eaves) * (1f - Mathf.Abs(a0 - mid) / step), z1 = eaves + (ridge - eaves) * (1f - Mathf.Abs(a1 - mid) / step);
                float slope = a0 < mid - 1f ? -1f : 1f;
                p.Quads.Add(new ArQuad { A = r.At(a0, low, 6.4f), B = r.At(a1, low, 6.4f), C = r.At(a1, low, 0f), D = r.At(a0, low, 0f), Out = Sky, Own = Marble });
                p.Quads.Add(Hung(a, front, r, mid, 63f, 0f, 66f, off, s0, s1));
                p.Quads.Add(new ArQuad { A = r.At(a0, z0, off), B = r.At(a1, z1, off), C = r.At(a1, z1, 0f), D = r.At(a0, z0, 0f), Out = new Vector3(r.Along.X * slope * 0.42f, r.Along.Y * slope * 0.42f, 0.9f), Own = Marble });
            }

            /// The tombs' light; an iron lantern over the joints.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                    if (On(r, s) == Dress.Tomb)
                    {
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, 20f, 14f), Out = r.Out, Light = Soul, Reach = 130f, Down = 1.6f });
                        a.arPieces.Add(new ArPiece { Mid = r.At(s + ArHalf, 22f, 1f), R = 40f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true, Halo = Soul.WithAlpha(0.20f), HaloR = 42f });
                    }
                foreach (float s in LampJoints(r, LampEvery, LampRun))
                {
                    a.arLamps.Add(new ArLamp { At = r.At(s, LampZ, 15f), Out = r.Out });
                    var p = new ArPiece { Mid = r.At(s, LampZ, ArmOut), R = 24f, Near = 4.5f, Out = r.Out, Solid = true, Glow = true, Halo = new Color(0.42f, 1f, 0.70f, 0.5f), HaloR = 21f };
                    Bar(p, r, s - 0.9f, s + 0.9f, PierOut, PierOut + 1f, 47f, 7f, Iron);
                    Bar(p, r, s - 0.9f, s + 0.9f, PierOut, ArmOut + 0.8f, 53.4f, 0.8f, Iron);
                    Stand(a, p, "lantern", r.At(s, LampLow, ArmOut), 7.5f, 21f, Shine, LampLight);
                    a.arPieces.Add(p);
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// The coping from above, a stone of it each half panel.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                Cope(a, top, ArOneOf(Copes, Mathf.Floor((from - (alongX ? ArLatX : ArLatY)) / ArPanel + 0.001f), line, 33), alongX, line, from, to, way, LedgeOut, LedgeHigh, CopeIn, 0f, 1f, 1.2f);
                return true;
            }

            /// Grass on the turf; where there's no floor behind the wall railings between posts, and dead trees at your far side.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                CopeCorners(a, top, Copes[0], x0, y0, x1, y1, CopeIn, 0.45f, 1f);
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                var up = new List<ArWire>(3);
                bool outer = length >= RimRun && Outer(a, mx, my, alongX);
                if (!outer)
                {
                    int n = length > 0f ? 1 : 3;
                    for (int i = 0; i < n; i++)
                        if (ArDice(mx, my + i, 21) < TuftShare)
                            up.Add(Standing(ArOneOf(Clumps, mx, my + i, 22), new Vector3(Mathf.Lerp(x0, x1, 0.25f + 0.5f * ArDice(mx + i, my, 24)), Mathf.Lerp(y0, y1, 0.3f + 0.5f * ArDice(mx, my + i, 25)), PvWallH - 0.4f), 18f, 10.5f, Sky));
                }
                else
                {
                    float first = alongX ? ArLatX : ArLatY;
                    Fence(a, top, "railing", FenceHigh, FenceHigh * 0.6f, 0.8f, Iron, x0, y0, x1, y1, alongX, first);
                    if (Post(x0, y0, x1, y1, alongX, first + ArHalf * 0.5f, PostEvery, 9f, out var c))
                    {
                        float z = PvWallH + PostHigh;
                        ArTopShadow(top, c.x, c.y, PostHalf, PostHalf, PostHigh * 1.5f);
                        for (int i = top.Quads.Count, k = 0; k < 5; k++)
                        {
                            if (k == 0)
                                a.ArBoxQuads(top.Quads, c.x - PostHalf, c.y - PostHalf, PvWallH, c.x + PostHalf, c.y + PostHalf, z, Color.white);
                            var q = top.Quads[i + k];
                            top.Quads[i + k] = k < 4 ? a.ArOf("post", q.A, q.B, q.C, q.D, q.Out, q.Own) : q;
                        }
                        a.ArBoxQuads(top.Quads, c.x - 8.6f, c.y - 8.6f, z, c.x + 8.6f, c.y + 8.6f, z + 3.4f, Marble);
                        bool cross = Mathf.Repeat((alongX ? c.x : c.y) - first, PostEvery * 2f) < PostEvery;
                        up.Add(Standing(cross ? "cross" : "urn", new Vector3(c.x, c.y, z + 3f), cross ? 9.5f : 7f, 24f, new Vector3(0f, 1f, 0f)));
                    }
                    Tree(a, x0, y0, x1, y1, alongX);
                }
                if (a.pvGpu && up.Count > 0)
                {
                    top.R += 20f;
                    top.Wires = up.ToArray();
                }
            }

            static ArWire Standing(string pic, Vector3 foot, float half, float high, Vector3 facing) => new ArWire { A = foot, B = foot + new Vector3(0f, 0f, high), Half = half, Pic = pic, Col = Color.white, Facing = facing, U1 = 1f };

            /// A dead tree behind the wall now and then, only where it can't stand over any floor; it's left out at your near side, where it'd be in the way.
            static void Tree(ArenaApp a, float x0, float y0, float x1, float y1, bool alongX)
            {
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, s = alongX ? mx : my, k = Mathf.Floor(s / TreeEvery), line = alongX ? my : mx;
                if (!a.pvGpu || Mathf.Floor(s / ArHalf) != Mathf.Floor((k + 0.15f + 0.7f * ArDice(k, line, 41)) * TreeEvery / ArHalf))
                    return;
                float way = alongX ? (a.ArOnFloor(mx, my + 44f) ? 1f : -1f) : a.ArOnFloor(mx + 44f, my) ? 1f : -1f;  // (into the arena)
                for (float d = 44f; d <= TreeRoom; d += 29f)
                    if (alongX ? a.ArOnFloor(mx, my - way * d) : a.ArOnFloor(mx - way * d, my))
                        return;
                var foot = Along(alongX, line - way * 10f, s, PvWallH - 6f);
                a.arPieces.Add(new ArPiece { Mid = foot + new Vector3(0f, 0f, TreeHigh * 0.5f), R = 86f, Near = -14f, Out = alongX ? new V2(0f, way) : new V2(way, 0f), Solid = true,
                    Wires = new[] { new ArWire { A = foot, B = foot + new Vector3(0f, 0f, TreeHigh), Half = 62f, Pic = ArOneOf(Trees, k, line, 42), Col = Bark, U1 = 1f } } });
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            /// A ring of setts, as near the middle as there's room.
            public override void DressFloor(ArenaApp a)
            {
                if (Hub(a, SettsR, out float x, out float y))
                    a.arPaint.Add(Round(a, "setts", x, y, SettsR, Color.white));
            }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "boundlid" : ArOneOf(ArDice(p.Id, 0f, 51) < 0.68f ? Shut : Ajar, p.Id, 0f, 52);
                side = heavy ? "boundside" : ArOneOf(Sides, p.Id, 0f, 53);
                h = 34f;
            }
        }
    }
}
