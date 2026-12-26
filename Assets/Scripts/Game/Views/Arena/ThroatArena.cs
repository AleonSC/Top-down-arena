using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Devourer's arena in the 3D view: inside it (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup, `LOOK=throat`). Every wall is wet
    /// hide between ribs, torn open on muscle here and there, with gills, blisters and round mouths in it; it rolls over the wall's edge in a fat lip that
    /// spit hangs from. Sacs of glowing bile light it. A backbone runs down the tops, fangs stand round the rim and lean in, the floor is a stomach's lining,
    /// and back teeth stand for crates (heavy ones crowned in iron). Its bites and pulls are drawn red on the floor, its acid is green, its Jaws are rows of
    /// teeth and its morsels lie there as meat, so the floor is dark, with none of those on it.
    public partial class ArenaApp
    {
        sealed class ThroatTheme : ArTheme
        {
            const float LampEvery = 216f, LampRun = 100f, LampOut = 9f;
            const float LipLow = 48.4f, LipHigh = 67f, LipOut = 7.4f, LipMid = 0.56f;     // the lip's front; how much of its picture is that (throat.py: the rest is its top)
            const float FootOut = 12.4f, FootHigh = 18.6f;                                 // where it spreads over the floor
            const float BrimOut = 9f, BrimIn = 15f, BrimLow = 66f;                         // from above (throat.py)
            const float PostAt = 6.4f, PostHalf = 8.6f, PostCut = 5f, KnobHalf = 17f;
            const float MouthShare = 0.15f, GillShare = 0.19f, BlisterShare = 0.13f, RawShare = 0.21f;  // of whole panels
            const float DroolShare = 0.42f, SpineRun = 108f, SpineHalf = 16f, RimRun = 108f, FangStep = 24f;
            static readonly string[] Hides = { "hide0", "hide1", "hide2", "hide3", "hide4" }, Raws = { "raw0", "raw1", "raw2" }, Ribs = { "rib0", "rib1", "rib2" };
            static readonly string[] Lips = { "lip0", "lip1", "lip2" }, Brims = { "brim0", "brim1", "brim2" }, Feet = { "foot0", "foot1", "foot2" }, Drools = { "drool0", "drool1", "drool2" };
            static readonly string[] Posts = { "post0", "post1" }, Knobs = { "knob0", "knob1" }, Papillae = { "papillae0", "papillae1" }, Glands = { "gland0", "gland1" };
            static readonly string[] Molars = { "molartop0", "molartop1" }, MolarSides = { "molarside0", "molarside1" };
            static readonly float[] FangHigh = { 24f, 27f, 42f };                          // (throat.py, TALL)
            static readonly Color Shine = new Color(0.33f, 0.29f, 0.30f, 1f), Lamp = new Color(0.52f, 0.34f, 0.23f, 1f);  // (lit by itself; a half is as it was made)
            static readonly Color Bile = new Color(0.36f, 0.20f, 0.09f), Belly = new Color(0.40f, 0.19f, 0.09f), Enamel = new Color(0.98f, 1.27f, 1.26f), Bone = new Color(1.00f, 1.26f, 1.12f), Spit = new Color(1.1f, 1.1f, 1.1f, 0.6f), Bevel = new Color(0.96f, 1.27f, 1.28f), Chewed = new Color(0.97f, 1.37f, 1.34f);

            enum Dress { None, Raw, Blisters, Gills, Mouth }

            public ThroatTheme()
            {
                Kit = "Throat";
                Ground = "ground";
                GroundOver = 4;
                Crust = "crust";
                CrustOver = 2;
                Joined = true;
                South = new Color(1.04f, 0.76f, 0.70f);
                West = new Color(0.88f, 0.64f, 0.68f);
                East = new Color(0.70f, 0.52f, 0.58f);
                North = new Color(0.62f, 0.47f, 0.54f);
                Up = new Color(0.96f, 0.70f, 0.80f);
                Floor = new Color(1.06f, 1.10f, 1.05f);
                LampLight = new Color(0.72f, 0.46f, 0.27f);
                LampReach = 170f;
                FootStands = FootOut;  // (no Eave: the lip is a cut-out and throws its own lumpy shadow)
                LampZ = 48f;
                Beyond = new Color(0.045f, 0.016f, 0.024f);
                Shaft = Hides;
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            static float Start(ArRun r, float s) => Mathf.Floor((s - r.First) / ArPanel + 0.01f) * ArPanel + r.First;

            /// What's in the whole panel from `s`.
            static Dress In(ArRun r, float s)
            {
                if (r.Len <= 0f || s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return Dress.None;  // (a pillar, or what's left over at an end)
                var at = r.At(s + ArHalf, 0f);
                float d = ArDice(at.x, at.y, 3);
                return d < MouthShare ? Dress.Mouth : (d -= MouthShare) < GillShare ? Dress.Gills : (d -= GillShare) < BlisterShare ? Dress.Blisters : d - BlisterShare < RawShare ? Dress.Raw : Dress.None;
            }

            static string Named(Dress d) => d == Dress.Mouth ? "mouth" : d == Dress.Gills ? "gills" : "blisters";

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                float from = r.Len > 0f ? Start(r, s) : 0f;
                var at = r.At(from + ArHalf, 0f);
                var d = In(r, from);
                return d == Dress.None ? ArOneOf(Hides, at.x, at.y, 4) : d == Dress.Raw ? ArOneOf(Raws, at.x, at.y, 4) : Named(d);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                float at = Start(r, s0), mid = at + ArHalf, u0 = Mathf.Clamp01((s0 - at) / ArPanel), u1 = Mathf.Clamp01((s1 - at) / ArPanel);
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var d = In(r, at);
                if (d >= Dress.Gills)
                    p.Quads.Add(SelfLit(a.ArOf("lit" + Named(d), r.At(s0, 0f, 0.1f), r.At(s1, 0f, 0.1f), r.At(s1, PvWallH, 0.1f), r.At(s0, PvWallH, 0.1f), face, Color.white, u0, 0f, u1, 1f), Shine));
                if (d == Dress.Mouth)
                    p.Quads.Add(Hung(a, "lips", r, mid, 60f, 4.8f, 64.8f, 3.4f, s0, s1));
                if (Joint(r, s0))
                    Column(a, p, r, RibOf(r, s0), s0, 1f, 9f, 9f, 57f, 0f, 1f, 12f);
                if (Joint(r, s1))
                    Column(a, p, r, RibOf(r, s1), s1, -1f, 9f, 9f, 57f, 0f, 1f, 12f);
                // the lip
                Turns(a, r, s0, s1, out float e0, out float e1);
                var place = r.At(mid, 0f);
                Mould(a, p, r, ArOneOf(Lips, place.x, place.y, 32), s0, s1, Mathf.Min(e0, 0.3f), Mathf.Min(e1, 0.3f), 0.8f, LipLow, LipOut, LipHigh, 0f, LipMid, 0.8f);  // (blunt: the corner's own flesh is there)
                var here = r.At((s0 + s1) * 0.5f, 0f);
                if (s1 - s0 > 30f && ArDice(here.x, here.y, 12) < DroolShare)
                {
                    float s = Mathf.Lerp(s0 + 6f, s1 - 6f, ArDice(here.x, here.y, 13));
                    var q = Hung(a, ArOneOf(Drools, here.x, here.y, 14), r, s, 8f, 37.5f, 73.5f, 7.6f, s0, s1);
                    q.Own = Spit;
                    q.Bare = true;
                    p.Quads.Add(q);
                }
                if (s0 < 0.5f && Corner(a, r, 0f, 1f))
                    CornerPost(a, p, r, Posts[PostOf(r.At(0f, 0f))], 0f, 1f, PostAt, PostHalf, PostCut, 0.3f);
                if (s1 > r.Len - 0.5f && Corner(a, r, r.Len, -1f))
                    CornerPost(a, p, r, Posts[PostOf(r.At(r.Len, 0f))], r.Len, -1f, PostAt, PostHalf, PostCut, 0.3f);
                Mould(a, p, r, ArOneOf(Feet, place.x, place.y, 31), s0, s1, e0, e1, FootOut, 0f, 0.4f, FootHigh, 0.01f, 1f, 0.8f);
            }

            /// Which rib lies over a joint: the same for the panels on both sides of it.
            static string RibOf(ArRun r, float s) => ArOneOf(Ribs, Mathf.Round((s - r.First) / ArPanel), r.P.X + 3f * r.P.Y, 5);

            static int PostOf(Vector3 corner) => ArDice(corner.x, corner.y, 9) < 0.5f ? 0 : 1;

            /// The sacs; what light the gills and the mouths give.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                {
                    var d = In(r, s);
                    if (d == Dress.Gills || d == Dress.Mouth)
                        a.arLamps.Add(new ArLamp { At = r.At(s + ArHalf, 32f, 13f), Out = r.Out, Light = d == Dress.Gills ? Bile : Belly, Reach = 105f });
                }
                foreach (float s in LampJoints(r, LampEvery, LampRun))
                {
                    a.arLamps.Add(new ArLamp { At = r.At(s, LampZ, 15f), Out = r.Out });
                    var p = new ArPiece { Mid = r.At(s, LampZ, LampOut), R = 26f, Near = 4.5f, Out = r.Out, Solid = true, Glow = true };
                    Stand(a, p, "lamp", r.At(s, 34.6f, LampOut), 15f, 40f, Lamp, LampLight);
                    a.arPieces.Add(p);
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// The lip from above.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                if (!a.pvGpu)
                    return false;
                Cope(a, top, ArOneOf(Brims, Mathf.Floor((from - (alongX ? ArLatX : ArLatY)) / ArPanel + 0.001f), line, 33), alongX, line, from, to, way, BrimOut, BrimLow, BrimIn, 0f, 1f, 0f, true);
                return true;
            }

            /// The lip drawn together on every corner; fangs where there's no floor behind the wall, elsewhere the backbone, pores and soft little points.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    bool past = a.ArInWall(cx + sx * 2f, cy + sy * 2f), beside = a.ArInWall(cx + sx * 2f, cy - sy * 2f), over = a.ArInWall(cx - sx * 2f, cy + sy * 2f);
                    if (!past && beside == over)  // (it ends here both ways, or two others meet round this corner)
                        Flat(a, top, Knobs[PostOf(new Vector3(cx, cy, 0f))], cx - sx * (beside ? 6.5f : PostAt), cy - sy * (beside ? 6.5f : PostAt), beside ? KnobHalf * 0.86f : KnobHalf, PvWallH + 0.6f);
                }
                if (!a.pvGpu)
                    return;
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = alongX ? my : mx;
                var up = new List<ArWire>(3);
                if (length >= RimRun && Outer(a, mx, my, alongX))
                {
                    float into = alongX ? (a.ArOnFloor(mx, my + 44f) ? 1f : -1f) : a.ArOnFloor(mx + 44f, my) ? 1f : -1f, first = alongX ? ArLatX : ArLatY;
                    for (float k = Mathf.Ceil((s0 - first) / FangStep - 0.001f); k * FangStep + first < s1 - 0.1f; k++)
                    {
                        float s = k * FangStep + first, d = ArDice(s, line, 31);
                        int n = Mathf.Repeat(k, 3f) < 0.5f ? 2 : d < 0.5f ? 0 : 1;
                        float size = 0.86f + 0.26f * ArDice(s, line, 32), high = FangHigh[n] * size;
                        up.Add(Standing("fang" + n, Along(alongX, line - into * 3f, s, PvWallH - 3f), Along(alongX, into * high * 0.26f, 0f, high), 12f * size, (FangHigh[n] + 6f) / FangHigh[n], new Vector3(0f, 1f, 0f), Enamel));
                    }
                    top.R += 44f;
                }
                else if (length >= SpineRun && s1 - s0 > ArHalf - 1f && a.ArInWall(alongX ? x0 - 20f : mx, alongX ? my : y0 - 20f) && a.ArInWall(alongX ? x1 + 20f : mx, alongX ? my : y1 + 20f))
                {
                    float u = ArPart(s0 - (alongX ? ArLatX : ArLatY), s1 - s0, ArPanel, out float u1), z = PvWallH + 2.6f;
                    up.Add(new ArWire { A = Along(alongX, line, s0, z), B = Along(alongX, line, s1, z), Half = SpineHalf, Pic = "spine", Col = Bone, Facing = Sky, U0 = u, U1 = u1 });
                    top.R += 8f;
                }
                else
                {
                    float d = ArDice(mx, my, 21), x = mx + (length > 0f ? 0f : 14f) * (ArDice(mx, my, 23) - 0.5f), y = my + (length > 0f ? 0f : 14f) * (ArDice(mx, my, 24) - 0.5f);
                    if (length <= 0f && Mathf.Min(x1 - x0, y1 - y0) > 50f && d < 0.45f)
                        Flat(a, top, ArOneOf(Glands, mx, my, 22), x, y, 19f, PvWallH + 0.4f);
                    else if (d < 0.55f)
                        up.Add(Standing(ArOneOf(Papillae, mx, my, 22), new Vector3(x, y, PvWallH - 3.6f), new Vector3(0f, 0f, 18f), 17f, 1f, Sky, Color.white));
                    top.R += 12f;
                }
                top.Wires = up.Count > 0 ? up.ToArray() : null;
            }

            /// Something on `foot`, its top `way` from there (`more`: its picture goes on past that), turned to the camera round its foot.
            static ArWire Standing(string pic, Vector3 foot, Vector3 way, float half, float more, Vector3 facing, Color c) =>
                new ArWire { A = foot, B = foot + way * more, Half = half, Pic = pic, Col = c, Facing = facing, U1 = 1f, Stands = true };

            static void Flat(ArenaApp a, ArPiece p, string pic, float x, float y, float half, float z) =>
                p.Quads.Add(a.ArOf(pic, new Vector3(x - half, y + half, z), new Vector3(x + half, y + half, z), new Vector3(x + half, y - half, z), new Vector3(x - half, y - half, z), Sky, Color.white));

            /// The lip round a pillar.
            public override void DressPillar(ArenaApp a, ArPiece side, ArPiece lid, V2 c, float r, int i)
            {
                V2 da = (side.P - c) / r, db = (side.Q - c) / r;
                float wide = (side.Q - side.P).Length / ArPanel, u = Mathf.Repeat(i * wide, 1f - wide), inner = Mathf.Max(0f, r - BrimIn);
                System.Func<V2, float, float, Vector3> At = (d, far, z) => new Vector3(c.X + d.X * far, c.Y + d.Y * far, z);
                side.Quads.Add(a.ArOf(Lips[0], At(da, r + 0.8f, LipLow), At(db, r + 0.8f, LipLow), At(db, r + LipOut, LipHigh), At(da, r + LipOut, LipHigh), new Vector3(side.Out.X, side.Out.Y, 0f), Color.white, u, 0f, u + wide, LipMid));
                lid.Quads.Add(a.ArOf(Brims[0], At(da, r + BrimOut, BrimLow), At(db, r + BrimOut, BrimLow), At(db, inner, PvWallH + 0.3f), At(da, inner, PvWallH + 0.3f), Sky, Color.white, u, 0f, u + wide, 1f));
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            public override void DressFloor(ArenaApp a) { }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "crowntop" : ArOneOf(Molars, p.Id, 0f, 52);
                side = heavy ? "crownside" : ArOneOf(MolarSides, p.Id, 0f, 53);
                h = 31f;
            }

            /// A molar: four sides, narrower at the foot, its top's edges worn round and four points on it; the gum it stands in.
            public override void DressCrate(ArenaApp a, ArPiece k, Prop p, float z)
            {
                float hw = Game.HalfW(p), hh = Game.HalfH(p), low = z - 31f;
                bool crown = p.Kind == PropKind.HeavyCrate;
                float worn = crown ? 1.8f : 5f, down = crown ? 1.4f : 4.4f, foot = crown ? 1f : 0.6f, edge = crown ? 0f : 0.075f, uw = edge + (0.5f - edge) * worn / hw, vw = edge + (0.5f - edge) * worn / hh;
                Crate(p, out string top, out string sides, out _);
                k.Quads.Clear();
                for (int i = 0; i < 4; i++)
                {
                    float ox = i == 0 ? 0f : i == 1 ? 1f : i == 2 ? 0f : -1f, oy = i == 0 ? 1f : i == 1 ? 0f : i == 2 ? -1f : 0f, tx = oy, ty = -ox;  // (south, east, north, west; left to right as you look at it)
                    float w = i % 2 == 0 ? hw : hh, off = i % 2 == 0 ? hh : hw;
                    System.Func<float, float, float, Vector3> at = (t, d, up) => new Vector3(p.Pos.X + tx * t + ox * (off + d), p.Pos.Y + ty * t + oy * (off + d), low + up);
                    var face = new Vector3(ox, oy, 0f);
                    k.Quads.Add(a.ArOf(sides, at(-w + foot, -foot, 0f), at(w - foot, -foot, 0f), at(w, 0f, 31f - down), at(-w, 0f, 31f - down), face, Enamel, 0f, 0f, 1f, 1f - down / 31f));
                    k.Quads.Add(a.ArOf(top, at(-w, 0f, 31f - down), at(w, 0f, 31f - down), at(w - worn, -worn, 31f), at(-w + worn, -worn, 31f), new Vector3(ox * 0.87f, oy * 0.87f, 0.49f), crown ? Enamel : Bevel, edge, edge, 1f - edge, vw));
                    k.Quads.Add(a.ArOf("cuff", at(-w - 4.4f, 4.4f, 0f), at(w + 4.4f, 4.4f, 0f), at(w, 0f, 15f), at(-w, 0f, 15f), face, Color.white, 0.12f, 0.03f, 0.88f, 0.98f));
                }
                const int n = 4;  // (its top: a point in the middle of each quarter, a groove between them)
                System.Func<int, int, Vector3> up2 = (i, j) => new Vector3(p.Pos.X + (hw - worn) * (i / 2f - 1f), p.Pos.Y + (hh - worn) * (j / 2f - 1f), z + (crown ? 0f : i % 4 == 0 || j % 4 == 0 ? 0f : i == 2 || j == 2 ? -0.8f : 1.6f));
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                        k.Quads.Add(a.ArOf(top, up2(i, j + 1), up2(i + 1, j + 1), up2(i + 1, j), up2(i, j), Sky, crown ? Enamel : Chewed, Mathf.Lerp(uw, 1f - uw, i / 4f), Mathf.Lerp(1f - vw, vw, (j + 1) / 4f), Mathf.Lerp(uw, 1f - uw, (i + 1) / 4f), Mathf.Lerp(1f - vw, vw, j / 4f)));
            }
        }
    }
}
