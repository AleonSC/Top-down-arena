// The models of the 3D view posed and lit on the graphics card (Assets/Scripts/Game/Views/Models/GpuModels.cs, Docs/ViewGpu.md step 2). A
// model's corners stay on the card as they were made; each frame sends only its pose: where every group or bone is and its colours now
// (_GmPose, four numbers a texel). Here a corner is posed, lit as MsShade (Sculpt.cs) lights it and sent through the camera (View.cginc).
// Each figure is drawn a few times, by the first row of its matrix: while it's a ghost its shape alone (so its far side doesn't show
// through), itself, its lit edge (the whole of it grown a little, behind it), then its see-through parts. Each figure has a slice of the
// depth buffer of its own, nearer than that of the one behind it, and so has all that's drawn between two of them (View.shader): the solid
// ones go first, all together, and hide what comes after them behind them. Within its slice a figure's parts hide one another.
Shader "Hidden/ArenaFigures"
{
    CGINCLUDE
    #include "View.cginc"
    Texture2D<float4> _GmPose;  // 512 texels a row
    float4 _GmRight, _GmUp, _GmAhead;  // the camera's axes in the arena
    float4 _GmLight;                   // toward the light; w: how bright figures are lit
    float4 _GmRim;                     // how strong the cold rim is; y: 1, light each pixel (0: each corner)

    struct Corner
    {
        float4 place : POSITION;
        float3 way : NORMAL;       // out of its surface
        float4 color : COLOR;
        float4 on : TEXCOORD0;     // what it's part of. A group: its number, -1 (-2: a light of its own), how much it bends, its bias. A rig: two
                                   // bones, how much it follows the first, its material. Built in code: -1, how far off it's ordered, 1: by its own place, its bias.
                                   // A solid of the kit made here (Solid): its number, -3, 0, 0 its grid's or its box's 1: side, 2: bevel
        float4 edge : TEXCOORD1;   // out from the outline (0: none there), and how hard it shines (-1: a light of its own; 16: a copy for the edge)
    };

    struct Lit
    {
        float4 pos : SV_POSITION;
        float4 color : TEXCOORD0;
        float4 look : TEXCOORD1;
        float3 at : TEXCOORD2;
        float4 way : TEXCOORD3;    // out of its surface; how hard it shines (-1: not lit any more)
        float4 eye : TEXCOORD4;    // toward the camera; 1: only its front shows (the solids built in code have no others)
        float4 rest : TEXCOORD6;   // bent some way of its own (w: 1): where it was before that, along the camera's axes
        float3 was : TEXCOORD7;    // and which way out of its surface was then
        float4 mid : TEXCOORD5;    // halfway between the light and the eye; 1: cut off at the floor (a boss climbing out of it), 2 and up: falling down a pit (Pit)
    };

    float4 Texel(int i) { return _GmPose.Load(int3(i & 511, i >> 9, 0)); }

    /// A cloth's corner p, w how loose it hangs there, as BmClothAt (BossBlender.cs) has it: its numbers stand at `from` (GmClothSet, GpuModels.cs).
    float3 Cloth(int from, float3 p, float w)
    {
        float4 x = Texel(from), y = Texel(from + 1), z = Texel(from + 2), pull = Texel(from + 6), how = Texel(from + 7);  // how: how wide, how torn, how far it ripples, how much it hangs
        w = max(0, w);
        float root = sqrt(w);
        p.y *= 1 + (how.x - 1) * w;
        p.z += how.y * w * w * w * w * abs(sin(p.y * 0.7 + p.x * 0.4) + 0.4 * sin(p.y * 1.9));
        float ripple = sin(pull.w - w * 4 + p.y * 0.28) * how.z * w;
        p.xy += ripple * float2(1, 0.35);
        float4 at = float4(p, 1);
        float3 on = float3(dot(x, at), dot(y, at), dot(z, at)), hung = float3(dot(Texel(from + 3), at), dot(Texel(from + 4), at), dot(Texel(from + 5), at));
        float3 o = lerp(on, hung, saturate(root * how.w)) + pull.xyz * (w * root);
        if (w > 0)
            o.z = max(0.5, o.z);  // (it lies on the floor, not under it)
        return o;
    }

    #define TAU 6.2831853

    /// A robe's skirt (RobeAt, RobeLegs.cs): that cloth, pushed out past the legs under it. After its 8 numbers, the net round it: how far each knot is
    /// pushed, and how far out it was modelled.
    float3 Robe(int from, float3 p, float w)
    {
        float3 o = Cloth(from, p, w);
        if (w <= 0)
            return o;
        const int rows = 9, cols = 24;
        float row = w * (rows - 1), col = atan2(p.y, p.x) * (cols / TAU);
        col += col < 0 ? cols : 0;
        int a = min(rows - 2, (int)row), b = (int)min(col, cols - 1), b1 = b + 1 == cols ? 0 : b + 1, net = from + 8 + a * cols;
        float i = row - a, j = saturate(col - b);
        float4 p0 = Texel(net + b), p1 = Texel(net + b1), q0 = Texel(net + cols + b), q1 = Texel(net + cols + b1);
        float inmost = i < 0.5 ? (j < 0.5 ? p0.w : p1.w) : (j < 0.5 ? q0.w : q1.w);
        return o + lerp(lerp(p0.xyz, p1.xyz, j), lerp(q0.xyz, q1.xyz, j), i) * (1 + 0.2 * clamp(length(p.xy) - inmost, 0, 1.5));
    }

    /// Where a corner under the floor shows (DvFloor, DevourMoves.cs).
    float3 OnFloor(float3 q, float3 c, float3 x, float r)
    {
        if (q.z >= 0.4)
            return q;
        float level = sqrt(max(0, 1 - x.z * x.z)), sunk = saturate((0.6 - c.z / max(0.1, r)) / 0.4);
        float3 top = level < 0.05 ? c : c + float3(-x.x * x.z, -x.y * x.z, 1 - x.z * x.z) * (r / level), to = top.z <= 0.4 ? c : lerp(q, top, saturate((0.4 - q.z) / (top.z - q.z)));
        return float3(lerp(q, to, sunk).xy, 0.4);
    }

    /// The Devourer's body (DvWormAt, DevourMoves.cs; its numbers: GmWormSet): laid along its spine, its skin between the rings of the simulated one.
    float3 Worm(int from, float3 p, inout float3 n, inout float3 out1)
    {
        float4 fat1 = Texel(from), fat2 = Texel(from + 1);  // how fat, where its breath is, a lump's place and size; another's, what's held in it, where it comes out of the floor
        float to1 = Texel(from + 2).x, far1 = -p.x;         // and where it goes in
        int k = 0;
        [loop]
        for (int i = 1; i < 9; i++)
            k += far1 > Texel(from + 3 + i).x ? 1 : 0;
        float4 ring = Texel(from + 3 + k), next = Texel(from + 4 + k);  // how far down it is, how thick, how drawn out
        float u = k + (far1 - ring.x) / (next.x - ring.x), v = saturate(u / 9), f = saturate(u - k);
        bool hid = u < fat2.w || u > to1;
        float at = clamp(hid ? (to1 < 0 ? 0 : clamp(u, fat2.w, to1)) : u, 0, 9) * 5;
        int s = min(44, (int)at);
        int line1 = from + 13 + 3 * s;
        float between = at - s;
        float4 x = lerp(Texel(line1), Texel(line1 + 3), between), y = lerp(Texel(line1 + 1), Texel(line1 + 4), between), z = lerp(Texel(line1 + 2), Texel(line1 + 5), between);
        float3 o = float3(x.w, y.w, z.w);
        if (hid)
        {
            n = 0; out1 = dot(out1, out1) > 0 ? float3(0, 0, 0.01) : 0;  // (its edge goes there too)
            return float3(o.xy, 0.4);
        }
        float3 lump = float3((v - fat1.z) / 0.075, (v - fat2.x) / 0.075, (v - 0.42) / 0.085);
        float fat = 1 + (fat1.x + 0.03 * sin(fat1.y - v * 7)) * sin(TAU * 0.5 * min(1, v * 1.15)) + dot(exp(-lump * lump), float3(fat1.w, fat2.yz));
        fat *= lerp(ring.z, next.z, f);
        float thick = lerp(ring.y, next.y, f), share = min(1.2, length(p.yz) / max(0.5, thick)), a = atan2(p.y, p.z) * (8 / TAU);
        a += a < 0 ? 8 : 0;
        int col = min(7, (int)a), col1 = col == 7 ? 0 : col + 1, skin = from + 151 + 8 * k;
        float3 loose = lerp(lerp(Texel(skin + col).xyz, Texel(skin + col1).xyz, a - col), lerp(Texel(skin + 8 + col).xyz, Texel(skin + 8 + col1).xyz, a - col), f) * share;
        float over = max(0, u - 9) + min(0, u);
        float3 q = float3(loose.x - over * (u > 9 ? 6.5 : 9.5), p.yz * fat + loose.yz);
        n = float3(dot(x.xyz, n), dot(y.xyz, n), dot(z.xyz, n));
        out1 = float3(dot(x.xyz, out1), dot(y.xyz, out1), dot(z.xyz, out1));
        return OnFloor(o + float3(dot(x.xyz, q), dot(y.xyz, q), dot(z.xyz, q)), o, float3(x.x, y.x, z.x), thick * fat);
    }

    /// And its maw (DvMawAt; its numbers: GmMawSet), w how far its lips go with how wide it is.
    float3 Maw(int from, float3 p, float w, inout float3 n, inout float3 out1)
    {
        float4 mx = Texel(from), my = Texel(from + 1), mz = Texel(from + 2), how = Texel(from + 3);  // how: how far round, how wide, how much wider still, its quiver
        float x = p.x - 2.7, a = atan2(p.y, p.z) + how.x, k = saturate((x + 9) / 9), r = length(p.yz);
        r *= lerp(1, lerp(0.66, 1.1, how.y) + how.z + 0.035 * sin(a * 3 + how.w), k * k * (3 - 2 * k));
        r = max(0.2, r + w * lerp(-5.2, 4.2, how.y));
        x += w * lerp(-2.4, 1.5, how.y) + k * lerp(1.8, -0.8, how.y);
        float s, c;
        sincos(how.x, s, c);
        n = float3(n.x, n.y * c + n.z * s, n.z * c - n.y * s);
        n = float3(dot(mx.xyz, n), dot(my.xyz, n), dot(mz.xyz, n));
        out1 = float3(out1.x, out1.y * c + out1.z * s, out1.z * c - out1.y * s);
        out1 = float3(dot(mx.xyz, out1), dot(my.xyz, out1), dot(mz.xyz, out1));
        float4 q = float4(x, sin(a) * r, cos(a) * r, 1), mid = float4(x, 0, 0, 1);
        return OnFloor(float3(dot(mx, q), dot(my, q), dot(mz, q)), float3(dot(mx, mid), dot(my, mid), dot(mz, mid)), float3(mx.x, my.x, mz.x), r);
    }

    /// The Hive Queen's egg sac (QnSacAt, QueenBlender.cs; its numbers: GmSacSet): between the rings of the simulated one.
    float3 Sac(int from, float3 p, inout float3 n, inout float3 out1)
    {
        if (p.x >= 6)  // her waist
        {
            float4 x = Texel(from), y = Texel(from + 1), z = Texel(from + 2), at = float4(p, 1);
            n = float3(dot(x.xyz, n), dot(y.xyz, n), dot(z.xyz, n));
            out1 = float3(dot(x.xyz, out1), dot(y.xyz, out1), dot(z.xyz, out1));
            return float3(dot(x, at), dot(y, at), dot(z, at));
        }
        float4 how = Texel(from + 3);  // how wide, how high, its first ring's x, how many rings a unit
        float along = (how.z - p.x) * how.w;
        int r = clamp((int)along, 0, 8), a = from + 4 + 12 * r, b = a + 12;  // (a ring: its middle's x and z, how wide and high it is; its axes, and how far it has come; its eight corners)
        float4 ra = Texel(a), rb = Texel(b);
        float f = along - r, g = min(f, 1), g1 = saturate(g), k = saturate(along * 0.55), mid = lerp(ra.y, rb.y, g);
        p.y *= lerp(1, how.x, k);
        p.z = mid + (p.z - mid) * lerp(1, how.y, k);
        float2 rim = float2(p.y / lerp(ra.z, rb.z, g1), (p.z - mid) / lerp(ra.w, rb.w, g1));
        float out2 = length(rim), turn = out2 > 1e-4 ? atan2(rim.x, rim.y) * (8 / TAU) : 0;
        turn += turn < 0 ? 8 : 0;
        int c = min(7, (int)turn), c1 = c == 7 ? 0 : c + 1;
        float h = turn - c;
        float4 ax = Texel(a + 1), ay = Texel(a + 2), az = Texel(a + 3), bx = Texel(b + 1), by = Texel(b + 2), bz = Texel(b + 3);
        float3 wx = lerp(ax.xyz, bx.xyz, g), wy = lerp(ay.xyz, by.xyz, g), wz = lerp(az.xyz, bz.xyz, g);
        float3 offA = lerp(float3(ax.w, ay.w, az.w), lerp(Texel(a + 4 + c).xyz, Texel(a + 4 + c1).xyz, h), out2), offB = lerp(float3(bx.w, by.w, bz.w), lerp(Texel(b + 4 + c).xyz, Texel(b + 4 + c1).xyz, h), out2);
        float3 off = lerp(offA, offB, g);
        if (f > 1)  // (her stinger, past the last ring)
        {
            float past = p.x - rb.x;
            off += wx * past;
            off.x -= past;
        }
        n = wx * n.x + wy * n.y + wz * n.z;
        out1 = wx * out1.x + wy * out1.y + wz * out1.z;
        p += off;
        p.z = max(0.4, p.z);
        return p;
    }

    /// How far a simulated cloth has gone between two spots next to each other.
    float3 Spots(int at, float k) { return lerp(Texel(at).xyz, Texel(at + 1).xyz, k); }

    /// A boss's robe, cape or shroud, and the Warden's coat (BmHungAt, BossMoves.cs, and WbCoat, WardenBlender.cs; its numbers: GmHungSet), w how far down it.
    float3 Hung(int from, float3 p, float w, inout float3 n, inout float3 out1)
    {
        float4 x = Texel(from), y = Texel(from + 1), z = Texel(from + 2), trail = Texel(from + 3), how = Texel(from + 4);  // trail: and 1, or -1 for a mirrored one; how: its gap in front, how much wider that is at its hem, its columns, its heights
        float3 off = 0;
        if (w > 0)
        {
            float gap = how.x + how.y * w, a = atan2(p.y * trail.w, p.x);
            a += a < 0 ? TAU : 0;
            int cols = (int)how.z, rows = (int)how.w - 1, r = 0;
            float u = saturate((a - gap) / (TAU - 2 * gap)) * (cols - 1);
            int c = min((int)u, cols - 2);
            [loop]
            for (int i = 1; i < rows; i++)
                r += w > Texel(from + 5 + i).x ? 1 : 0;
            float h0 = Texel(from + 5 + r).x, h1 = Texel(from + 6 + r).x;
            int under = from + 6 + rows + r * cols + c;
            float3 over = r > 0 ? Spots(under - cols, u - c) : 0;  // (0: where it's fastened)
            off = lerp(over, Spots(under, u - c), (w - h0) / (h1 - h0));
            off.y *= trail.w;
        }
        float4 at = float4(p + off, 1);
        float3 o = float3(dot(x, at), dot(y, at), dot(z, at));
        if (w > 0)
        {
            o += trail.xyz * (w * sqrt(w));
            o.z = max(Texel(from + 5).y, o.z);
        }
        n = float3(dot(x.xyz, n), dot(y.xyz, n), dot(z.xyz, n));
        out1 = float3(dot(x.xyz, out1), dot(y.xyz, out1), dot(z.xyz, out1));
        return o;
    }

    /// A flame or a loop of the Eclipse's (EcFireAt, EclipseMoves.cs; its numbers: GmFireSet).
    float3 Fire(int from, float3 p)
    {
        float4 how = Texel(from + 3);  // one over how tall it's modelled, how long it is now, its sway, its rows
        float u = saturate(p.y * how.x), y = u * how.w;
        int r = min((int)y, (int)how.w - 1), at = from + 4 + r;
        float3 over = r > 0 ? Texel(at - 1).xyz : 0, off = lerp(over, Texel(at).xyz, y - r);
        float4 q = float4(p.x + off.x, p.y * how.y + off.y, p.z + off.z + how.z * u * u, 1);
        return float3(dot(Texel(from), q), dot(Texel(from + 1), q), dot(Texel(from + 2), q));
    }

    /// The Eclipse's face (EcFaceAt; its numbers: GmFaceSet), w how far it goes with its chin.
    float3 Face(int from, float3 p, float w)
    {
        float4 how = Texel(from + 3);  // its brows, cheeks, chin
        float side = p.y < 0 ? -1 : 1, y = p.y * side;
        if (p.x > 4)
        {
            float z = (p.z - 7.4) / 3.6, k = exp(-z * z) * saturate((15 - y) / 4);
            p.z += how.x * k * (how.x < 0 ? 0.8 + 2.6 * saturate(1 - y / 12) : 2.2);
            p.x += abs(how.x) * k * 1.1;
        }
        float2 d = float2(y - 9.6, p.z + 5);
        float puff = how.y * exp(-dot(d, d) / 26) * saturate(p.x / 5);
        p += float3(puff * 4.6, side * puff * 2.4, -how.z * w);
        float4 q = float4(p, 1);
        return float3(dot(Texel(from), q), dot(Texel(from + 1), q), dot(Texel(from + 2), q));
    }

    /// A hero's ribbons, plume or scarf (BmStreamAt, HeroBlender.cs; its numbers: GmStreamSet), w how far along it.
    float3 Stream(int from, float3 p, float w)
    {
        float4 pull = Texel(from + 3), when = Texel(from + 4);
        float side = p.y > 0 ? 0 : 1.7;
        p.yz += float2(sin(when.x - w * 4.5 + side) * 2, sin(when.y - w * 4 + side * 2)) * (pull.w * w);
        float4 q = float4(p, 1);
        float3 o = float3(dot(Texel(from), q), dot(Texel(from + 1), q), dot(Texel(from + 2), q)) + pull.xyz * (w * w);
        return float3(o.xy, max(0.6, o.z));
    }

    /// The Singularity's disc (SgDiscAt, SingMoves.cs; its numbers: GmDiscSet).
    float3 Disc(int from, float3 p)
    {
        float4 how = Texel(from + 3);  // how far round, its columns, its rows
        float a = (atan2(p.y, p.x) + how.x) / TAU;
        int cols = (int)how.y, rows = (int)how.z;
        float x = (a - floor(a)) * cols, y = saturate((length(p.xy) - 20.6) / 20.4) * (rows - 1);
        int c = min((int)x, cols - 1), c1 = c + 1 == cols ? 0 : c + 1, r = min((int)y, rows - 2), at = from + 4 + r * cols;
        float4 q = float4(lerp(lerp(Texel(at + c).xyz, Texel(at + c1).xyz, x - c), lerp(Texel(at + cols + c).xyz, Texel(at + cols + c1).xyz, x - c), y - r), 1);
        return float3(dot(Texel(from), q), dot(Texel(from + 1), q), max(0.8, dot(Texel(from + 2), q)));
    }

    /// The Duelist's cape and his coat's tails (DlClothAt, DuelMoves.cs; its numbers: GmSheetSet): p, n and out1 as they stand on the sheet, `spot` where on it (GmOntoSheet).
    float3 Sheet(int from, float3 p, float spot, inout float3 n, inout float3 out1)
    {
        float4 mx = Texel(from), my = Texel(from + 1), mz = Texel(from + 2), trail = Texel(from + 3), how = Texel(from + 4);
        if (spot >= 0)
        {
            int rows = (int)how.x, cols = (int)how.y, all = (int)(spot + 0.5), line1 = cols * 128;
            float down = (all / line1 + 0.5) / 128, across = (all % line1 + 0.5) / 128, u = down / (rows - 1);
            if (trail.w > 0 && u > 0.5)  // (its hem in rags)
                down = max(0, down - (u - 0.5) * 2 * trail.w * (rows - 1) * abs(sin(across * 0.9) + 0.5 * sin(across * 2.3)));
            int r = min((int)down, rows - 2), c = min((int)across, cols - 2), i = from + 5 + 3 * (r * cols + c), j = i + 3 * cols;
            float kr = down - r, kc = across - c;
            float3 at = lerp(lerp(Texel(i).xyz, Texel(i + 3).xyz, kc), lerp(Texel(j).xyz, Texel(j + 3).xyz, kc), kr);
            float3 t = lerp(lerp(Texel(i + 1).xyz, Texel(i + 4).xyz, kc), lerp(Texel(j + 1).xyz, Texel(j + 4).xyz, kc), kr);
            float3 o = normalize(lerp(lerp(Texel(i + 2).xyz, Texel(i + 5).xyz, kc), lerp(Texel(j + 2).xyz, Texel(j + 5).xyz, kc), kr));
            t = normalize(t - o * dot(t, o));
            float3 b = cross(o, t);
            p = at + t * p.x + b * p.y + o * p.z;
            n = t * n.x + b * n.y + o * n.z;
            out1 = t * out1.x + b * out1.y + o * out1.z;
            trail.xyz *= u * sqrt(u);
        }
        float4 q = float4(p, 1);
        p = float3(dot(mx, q), dot(my, q), dot(mz, q));
        if (spot >= 0)
        {
            p += trail.xyz;
            p.z = max(0.4, p.z);
        }
        n = float3(dot(mx.xyz, n), dot(my.xyz, n), dot(mz.xyz, n));
        out1 = float3(dot(mx.xyz, out1), dot(my.xyz, out1), dot(mz.xyz, out1));
        return p;
    }

    /// The bends of a few numbers (`kind`: GmWarpKind, GpuBends.cs), w how much of it a corner has: a ribbon rippling (WpWaveAt), wings beating (WpFlapAt), a bow's
    /// limb drawn (GnBend), the Gutworm's body (BmGutAt), the Mourner's ribbons (CultRibbonAt), the maw in a robe (BmMawInRobe).
    float3 Bent(int from, float3 p, float w, float kind)
    {
        float4 by = Texel(from);
        if (kind < 13.5)
            return p + float3(0, sin(by.y - w * 4.4) * 3.2, sin(by.z - w * 3.4) * 1.6 - 3.5 * w) * (by.x * w);
        if (kind < 14.5)
        {
            float a = by.x * (0.7 + 0.3 * w);
            return w <= 0 ? p : float3(p.x, p.y * cos(a), p.z + abs(p.y) * sin(a));
        }
        if (kind < 15.5)
            return p - float3(3.4, 0, 1.8) * (by.x * w * w);
        if (kind < 16.5)
        {
            float k = max(0, -p.x / 10.2), k1 = k + 0.1, wide = (2 + k) * min(1, k), s, c;
            sincos(by.x - k * 0.75, s, c);
            float high = k < 1 ? lerp(21, 16, k) : max(14.5 - 1.75 * k, 19 - 3 * k), next = k1 < 1 ? lerp(21, 16, k1) : max(14.5 - 1.75 * k1, 19 - 3 * k1);
            float slope = (wide * -0.75 * c + (k < 1 ? 2 + 2 * k : 1) * s) / 10.2, rise = (next - high) * 10 / 10.2;
            float s1 = 1 / sqrt(1 + slope * slope), c1 = 1 / sqrt(1 + rise * rise);
            return float3(-4 + (p.x > 0 ? p.x : -k * 10.2), wide * s, high) + float3(slope * s1, s1, 0) * p.y + float3(rise * c1, 0, c1) * p.z;
        }
        if (kind < 17.5)
        {
            float4 more = Texel(from + 1);
            float u = p.x * 0.1, a = by.x + u * by.y, r = by.z + 0.7 * p.z + 1.2 * sin(u * 7 - by.w);
            return float3(cos(a) * r, sin(a) * r, more.x + 5 * (u - 0.5) + 1.6 * sin(a * 3 + more.z) + p.z * more.y);
        }
        p.y += (p.y < 0 ? -1 : 1) * w * Texel(from + 8).x;
        return Cloth(from, p, saturate((27 - p.z) / 26));
    }

    /// The Double Barrel broken open (SdHinge): all of it ahead of the hinge tipped down about it.
    float3 Hinge(int from, float3 p, inout float3 n, inout float3 out1)
    {
        float2 by = Texel(from).xy, o = float2(6.2, 0.4);
        by = p.x < o.x - 1.3 ? float2(1, 0) : by;
        float2x2 tip = float2x2(by.x, by.y, -by.y, by.x);
        p.xz = o + mul(tip, p.xz - o);
        n.xz = mul(tip, n.xz);
        out1.xz = mul(tip, out1.xz);
        return p;
    }

    /// A straight group laid along a curve (AbCurve, AbilityBlender.cs; its numbers: GmCurveSet).
    float3 Curve(int from, float3 p, inout float3 n, inout float3 out1)
    {
        float4 how = Texel(from);  // how long it is, how thick, how many steps
        float u = saturate(p.x / how.x) * how.z, past = p.x - clamp(p.x, 0, how.x);
        int i = min((int)u, (int)how.z - 1), at = from + 1 + 4 * i;
        u -= i;
        float3x3 f = float3x3(lerp(Texel(at + 1).xyz, Texel(at + 5).xyz, u), lerp(Texel(at + 2).xyz, Texel(at + 6).xyz, u), lerp(Texel(at + 3).xyz, Texel(at + 7).xyz, u));
        n = mul(n, f);
        out1 = mul(out1, f);
        return lerp(Texel(at).xyz, Texel(at + 4).xyz, u) + mul(float3(past, p.yz * how.y), f);
    }

    /// A length of the dragon's body (AbDragonCurve, AbilitySpirits.cs; its numbers: GmDragonSet).
    float3 Dragon(int from, float3 p, inout float3 n, inout float3 out1)
    {
        float4 how = Texel(from);  // where it starts along the spine, how long it is, the spine's nodes, how far back they stand
        float s = how.x + p.x / 36 * how.y, c = clamp(s, 0, how.z - 1.001), u = frac(c);
        int i = (int)c, at = from - (int)how.w, last = (int)how.z - 1;
        float4 a = Texel(at + i), b = Texel(at + i + 1);
        float3 x = normalize(lerp(b.xyz, Texel(at + min(i + 2, last)).xyz, u) - lerp(Texel(at + max(0, i - 1)).xyz, a.xyz, u)), y = normalize(float3(-x.y, x.x, 0) + float3(0, 1e-6, 0));
        float3x3 f = float3x3(x, y, cross(x, y));
        n = mul(n, f);
        out1 = mul(out1, f);
        return lerp(a.xyz, b.xyz, u) + mul(float3((s - c) * 9, p.yz * (lerp(a.w, b.w, u) * 0.1)), f);
    }

    /// Falling down a pit (GmDrawKept): how much of it, over 0 or not, is seen at a place `down` it (the camera's space): what's over the floor, and under
    /// it what the eye meets through the opening, whose boxes stand in _GmPose at `from`: how many, then each (x, y to x, y).
    float Pit(int from, float4 at)
    {
        float up = dot(_PvWorldZ, at);
        if (up >= 0)
            return 1;
        float over = _PvWorldZ.w / (_PvWorldZ.w - up);  // (how far along the way from the eye it goes through the floor)
        float2 eye = float2(_PvWorldX.w, _PvWorldY.w), here = eye + (float2(dot(_PvWorldX, at), dot(_PvWorldY, at)) - eye) * over;
        int n = min(24, (int)Texel(from).x);
        float seen = -1;
        [loop]
        for (int k = 1; k <= n; k++)
        {
            float4 box = Texel(from + k);
            if (here.x >= box.x && here.y >= box.y && here.x <= box.z && here.y <= box.w)
                seen = 1;
        }
        return seen;
    }

    /// As MsShade: soft light from the upper left, a cool shade, a shine, a cold rim where it turns from the camera.
    float3 Shade(float3 c, float3 n, float gloss, float3 eye, float3 mid)
    {
        float w = 0.5 + 0.5 * dot(n, _GmLight.xyz);
        float s = (0.34 + 0.82 * w * w + 0.06 * n.z) * _GmLight.w, cool = (1 - w) * 0.05;
        float turn = min(1, 1 - dot(n, eye)), rim = turn * turn * turn * _GmRim.x;
        float hi = dot(n, mid), shine = hi > 0.7 ? gloss * pow(hi, 16) * 0.75 : 0;
        return min(1, c * s + rim * float3(0.45, 0.55, 0.8) + shine + cool * float3(0, 0.4, 1));
    }

    /// The shots, blasts and beams near it (FigureLight.cs): what they add to a corner at p (from its feet) facing n: light on the side
    /// toward them, and a bright rim where it turns from the camera, so one behind it shows too.
    #define LAMPS 3
    float3 Lamps(int head, float3 p, float3 n, float3 eye, float3 c)
    {
        float3 sum = 0, edge = 0;
        float turn = saturate(1 - dot(n, eye));
        [loop]
        for (int i = 0; i < LAMPS; i++)
        {
            float4 lamp = Texel(head + 3 + 2 * i);
            if (lamp.w <= 0)
                break;
            float3 to = lamp.xyz - p;
            float far1 = max(1, length(to)), fall = saturate(1 - far1 * lamp.w), side = dot(n, to) / far1;
            float3 light = Texel(head + 4 + 2 * i).rgb * (fall * fall);
            sum += light * saturate((side + 0.25) * 0.8);
            edge += light * saturate(side * 0.7 + 0.3);
        }
        return sum * (c * 0.8 + 0.2) + edge * (turn * turn * 0.55);  // (dark armour catches a little too)
    }

    /// A solid of the kit (GpuSolids.cs; its shapes as Sculpt.cs has them): v a corner of a plain grid (round it and its ring; how far along the ring, how
    /// many rings) or of a plain box, `at` its six texels. False: none of it here.
    bool Solid(int at, Corner v, float3 eye, out float3 p, out float3 n, out float3 out1, out float4 color, out float gloss, out float order)
    {
        float4 x = Texel(at), y = Texel(at + 1), z = Texel(at + 2), size = Texel(at + 4), how = Texel(at + 5);
        float3x3 axes = float3x3(x.xyz, y.xyz, z.xyz);  // (rows: mul(a, axes) is a along them)
        float3 o = float3(x.w, y.w, z.w), a = float3(v.place.xy, 0);
        float ring = v.place.z, last = v.way.y - 1, t = ring / max(1, last);
        color = Texel(at + 3); order = how.y; gloss = how.z;
        p = o; n = float3(0, 0, 1); out1 = 0;
        bool box = how.x > 3.5 && how.x < 4.5;
        if (box != (v.on.w > 0.5))
            return false;
        if (box)
        {
            float3 long2 = max(1e-12, float3(dot(x.xyz, x.xyz), dot(y.xyz, y.xyz), dot(z.xyz, z.xyz)));
            p = mul(sign(v.place.xyz) * (abs(v.place.xyz) < 0.75 ? 1 - size.xyz : 1), axes);
            n = mul(v.way / sqrt(long2), axes);
            out1 = v.on.w < 1.5 ? p : 0;  // (its six sides, not the bevels)
        }
        else if (how.x < 1.5)  // an egg
        {
            float s, c;
            sincos((t - 0.5) * (TAU / 2), s, c);
            float3 u = float3(a.xy * c, s), long2 = max(1e-12, float3(dot(x.xyz, x.xyz), dot(y.xyz, y.xyz), dot(z.xyz, z.xyz)));
            p = mul(u, axes);
            n = mul(u / long2, axes);
        }
        else if (how.x < 2.5)  // a limb: half its rings round one end, half round the other
        {
            float s, c, apart = floor(last * 0.5), end = ring < apart ? 0 : 1;
            sincos((end < 0.5 ? ring / (apart - 1) - 1 : (ring - apart) / (last - apart)) * (TAU / 4), s, c);
            float r = end < 0.5 ? size.x : size.y;
            float cap = abs(s);
            if (size.w < 0.5)  // (a small one: two rings and two points, as the kit has it)
            {
                bool tip = cap > 0.99;
                c = tip ? 0 : 0.85; cap = tip ? 1 : 0.7; s = (end * 2 - 1) * (tip ? 1 : 0.4);
            }
            p = mul(float3(a.xy * (c * r), end * size.z + s * r), axes);
            n = mul(float3(a.xy * (1 - cap), (end * 2 - 1) * cap), axes);
        }
        else if (how.x < 3.5)  // a spike
        {
            float cap = t < 0.5 ? lerp(0.1, 0.15, t * 2) : lerp(0.15, 0.4, t * 2 - 1);
            p = mul(float3(a.xy * (size.x * (t < 0.5 ? lerp(1, 0.58, t * 2) : lerp(0.58, 0, t * 2 - 1))), t * size.z), axes);
            n = mul(float3(a.xy * (1 - cap), cap), axes);
        }
        else
        {
            bool arc = how.x < 5.5;  // some of a hoop, or of a flat ring
            float s, c;
            sincos(size.x + size.y * (arc ? t : v.way.x), s, c);
            float3 way = float3(c, s, 0);
            p = mul(arc ? way * (size.z + size.w * a.x) + float3(0, 0, size.w * a.y) : way * (ring < 0.5 ? size.z : size.w), axes);
            n = arc ? mul(way * a.x + float3(0, 0, a.y), axes) : z.xyz * (dot(z.xyz, eye) < 0 ? -1 : 1);
        }
        n = normalize(n + float3(0, 0, 1e-9));
        out1 = how.w < 0.5 ? 0 : box ? out1 * rsqrt(max(1e-12, dot(out1, out1))) : n;
        p += o;
        return true;
    }

    Lit Vert(Corner v)
    {
        float4 feet = unity_ObjectToWorld[0];   // in the camera's space; w: 0 itself, 1 its edge, 2 its shape alone; 3, 4, 5 its see-through parts, their shape alone, their edge
        float4 where = unity_ObjectToWorld[1];  // where its pose and this model's groups start in _GmPose; its slice of the depth: from, how much
        float4 deep = unity_ObjectToWorld[2];   // x: 1, only what's over the floor shows; 2 and up, it's falling down a pit whose opening stands in _GmPose at this less 2; y, z: the depths it spans (one over the far end's, one over the difference); w: 0 it's faint
        float mode = feet.w + (v.edge.w > 8 ? 1 : 0);  // (the edge's own copy of a corner, in the same draw after what it's the edge of: GmInk, GpuModels.cs)
        int head = (int)where.x;
        float4 look = Texel(head), ink = Texel(head + 1), shine = Texel(head + 2);  // toward the camera and its edge's width; its edge's colour; halfway to the light and how much it fades at the bottom
        float3 p = v.place.xyz, n = v.way, out1 = v.edge.xyz;
        float4 color = v.color;
        float gloss = v.edge.w, order = 0, own = 1, bias = v.on.w;  // (own: ordered by its own place)
        bool gone = false, across = false;
        float4 rest = 0;
        float3 was = 0;
        if (v.on.x < 0)
        {
            order = v.on.y;
            own = v.on.z;
            across = own > 0.5;
        }
        else if (v.on.y < -2.5)
        {
            own = 0;
            gone = !Solid((int)where.y + 6 * (int)v.on.x, v, look.xyz, p, n, out1, color, gloss, order);
        }
        else
        {
            int groups = (int)where.y, set;
            if (v.on.y < 0)
            {
                int g = groups + 5 * (int)v.on.x;
                float4 x = Texel(g), y = Texel(g + 1), z = Texel(g + 2), bend = Texel(g + 3), more = Texel(g + 4);
                float s, c;
                sincos(bend.x * v.on.z, s, c);
                float2 d = p.xz - bend.yz;
                p.xz = bend.yz + float2(d.x * c + d.y * s, d.y * c - d.x * s);
                n.xz = float2(n.x * c + n.z * s, n.z * c - n.x * s);
                out1.xz = float2(out1.x * c + out1.z * s, out1.z * c - out1.x * s);
                float3x3 turn = float3x3(x.xyz, y.xyz, z.xyz);
                if (bend.w > 0)  // (bent some way of its own: GmWarpKind, GpuModels.cs)
                {
                    int how1 = head + (int)bend.w;
                    rest = float4(mul(turn, p), 1);
                    was = mul(turn, n);
                    if (more.w < 2.5)
                        p = more.w < 1.5 ? Cloth(how1, p, v.on.z) : Robe(how1, p, v.on.z);
                    else if (more.w < 3.5)
                        p = Worm(how1, p, n, out1);
                    else if (more.w < 4.5)
                        p = Maw(how1, p, v.on.z, n, out1);
                    else if (more.w < 5.5)
                        p = Sac(how1, p, n, out1);
                    else if (more.w < 7.5)
                        p = Hung(how1, p, v.on.z, n, out1);
                    else if (more.w < 9.5)
                        p = more.w < 8.5 ? Fire(how1, p) : Face(how1, p, v.on.z);
                    else if (more.w < 11.5)
                        p = more.w < 10.5 ? Stream(how1, p, v.on.z) : Disc(how1, p);
                    else if (more.w > 12.5 && more.w < 18.5)
                        p = Bent(how1, p, v.on.z, more.w);
                    else
                    {
                        if (more.w < 12.5)
                            p = Sheet(how1, p, v.on.z, n, out1);
                        else if (more.w < 19.5)
                            p = Curve(how1, p, n, out1);
                        else if (more.w < 20.5)  // (no ?: between these: it would run both)
                            p = Dragon(how1, p, n, out1);
                        else
                            p = Hinge(how1, p, n, out1);
                        rest = 0;  // (its way out goes with it: as good as any other group's)
                    }
                }
                p = mul(turn, p) + float3(x.w, y.w, z.w);
                float3 size = 1 / max(1e-6, sqrt(x.xyz * x.xyz + y.xyz * y.xyz + z.xyz * z.xyz));  // (its axes' lengths: a stretch leaves the light alone)
                n = mul(turn, n * size);
                out1 = mul(turn, out1 * size);
                set = head + (int)more.x + (v.on.y < -1.5 ? 5 : 0);
                bias = (bias + more.y) * more.z;
                across = true;
            }
            else
            {
                int a = groups + 5 * (int)v.on.x, b = groups + 5 * (int)v.on.y;
                float4 x = lerp(Texel(b), Texel(a), v.on.z), y = lerp(Texel(b + 1), Texel(a + 1), v.on.z), z = lerp(Texel(b + 2), Texel(a + 2), v.on.z);
                p = float3(dot(x.xyz, p) + x.w, dot(y.xyz, p) + y.w, dot(z.xyz, p) + z.w);
                n = float3(dot(x.xyz, n), dot(y.xyz, n), dot(z.xyz, n));
                out1 = normalize(float3(dot(x.xyz, out1), dot(y.xyz, out1), dot(z.xyz, out1)) + float3(0, 0, 1e-6));
                set = head + (int)Texel(a + 4).x + 5 * (int)v.on.w;
                bias = 0;
            }
            // its colours now: a light of its own goes to a hot one first; then all of them turned as one (the hit flash, a tint, stone, ...)
            float4 r = Texel(set), g = Texel(set + 1), b = Texel(set + 2), how = Texel(set + 3), hot = Texel(set + 4);
            float3 c = color.rgb;
            if (hot.a > 0 && c.r + c.g + c.b > 0.3)
                c = lerp(c, hot.rgb, hot.a * saturate(1.75 - 1.6 * min(c.r, min(c.g, c.b))));
            color = float4(dot(r.xyz, c) + r.w, dot(g.xyz, c) + g.w, dot(b.xyz, c) + b.w, color.a * how.x);
            gloss = how.z == 0 || how.z == 2 || gloss < 0 ? -1 : gloss * how.y;
            bias += how.w;
            bool through = how.z >= 2 || v.color.a < 0.995;  // (see-through: in its own turn)
            gone = how.x <= 0 || (mode < 3 ? through : !through);
            n = normalize(n + float3(0, 0, 1e-6));
        }
        float3 eye = look.xyz;
        if (mode == 1 || mode == 5)
        {
            gone = gone || dot(out1, out1) < 1e-8;
            if (across)  // (out across the view: the same for all the faces that meet there)
            {
                out1 -= eye * dot(out1, eye);
                out1 = dot(out1, out1) > 0.01 ? normalize(out1) : n;
            }
            p += out1 * look.w;
        }
        if (gone)
            p = 0;
        float3 c1 = feet.xyz + float3(dot(_GmRight.xyz, p), dot(_GmUp.xyz, p), dot(_GmAhead.xyz, p));
        float far1 = own > 0.5 ? c1.z - bias : lerp(feet.z + order, c1.z, 0.02);
        Lit o;
        Dot d = PvDot(c1, color, float4(0, shine.w, 0, 0));
        o.pos = d.pos; o.color = d.color; o.look = d.look; o.at = d.at;
        o.way = float4(n, gloss); o.eye = float4(eye, v.on.x < 0 ? 0 : 1); o.mid = float4(shine.xyz, deep.x);
        o.rest = float4(dot(_GmRight.xyz, rest.xyz), dot(_GmUp.xyz, rest.xyz), dot(_GmAhead.xyz, rest.xyz), rest.w);
        o.was = float3(dot(_GmRight.xyz, was), dot(_GmUp.xyz, was), dot(_GmAhead.xyz, was));
        float level = where.z + where.w * (0.05 + 0.94 * saturate((1 / max(1, far1) - deep.y) * deep.z));  // 0 the far end of the depth buffer, 1 the near one
        if (mode == 1 || mode == 5)
        {
            o.color = ink;
            o.way.w = -1;
            o.eye.w = 0;
            level = where.z + where.w * 0.02;
            if (o.pos.w > 1)  // (flat: every pixel of it at just the same depth, so none is laid over another)
                o.pos = float4(o.pos.xy / o.pos.w, 0, 1);
        }
        else if (mode == 2 || mode == 4)
        {
            o.color = 0;
            o.way.w = -1;
        }
        else
        {
            if (deep.w < 1)
                level += where.w * 0.0004;  // (just over its shape alone)
            if (o.way.w >= 0 && _GmRim.y == 0)
            {
                o.color.rgb = min(1, Shade(o.color.rgb, n, gloss, eye, shine.xyz) + Lamps(head, p, n, eye, o.color.rgb));
                o.way.w = -1;
            }
        }
        o.pos.z = PvDeep(level) * o.pos.w;
        return o;
    }

    float4 Frag(Lit i) : SV_Target
    {
        if (i.mid.w > 0)
        {
            float4 there = float4((i.at.xy - _PvLens.xy * i.at.z) / _PvLens.z, i.at.z, 1);
            clip(i.mid.w < 1.5 ? dot(_PvWorldZ, there) : Pit((int)(i.mid.w - 1.5), there));
        }
        if (i.eye.w > 0)
        {
            // the face's own way, turned to the camera: against the way out of the surface, it's seen from behind (told so and not by the
            // corners' order, which mirrored parts and flipped pictures turn round)
            float3 at = float3((i.at.xy - _PvLens.xy * i.at.z) / _PvLens.z, i.at.z), face = cross(ddx(at), ddy(at));
            float3 before = cross(ddx(i.rest.xyz), ddy(i.rest.xyz)), way = float3(dot(_GmRight.xyz, i.way.xyz), dot(_GmUp.xyz, i.way.xyz), dot(_GmAhead.xyz, i.way.xyz));
            bool behind = dot(face, way) * dot(face, at) > 0;
            if (i.rest.w > 0.5)  // (bent: its way out now may be from before, or no longer square to it, but its face was turned the same way round then)
                behind = dot(before, i.was) * dot(face, at) > 0;
            clip(behind ? -1 : 1);
        }
        float4 c = i.color;
        if (i.way.w >= 0)
            c.rgb = Shade(c.rgb, normalize(i.way.xyz), i.way.w, i.eye.xyz, i.mid.xyz);
        return PvPixel(c, i.look, i.at);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZTest Less
        Blend One OneMinusSrcAlpha
        Pass
        {
            ZWrite On
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            ENDCG
        }
        Pass  // see-through parts: over what's behind them, hiding nothing
        {
            ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            ENDCG
        }
    }
    Fallback Off
}
