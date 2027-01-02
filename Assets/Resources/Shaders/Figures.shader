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
                                   // bones, how much it follows the first, its material. Built in code: -1, how far off it's ordered, 1: by its own place, its bias
        float4 edge : TEXCOORD1;   // out from the outline (0: none there), and how hard it shines (-1: a light of its own)
    };

    struct Lit
    {
        float4 pos : SV_POSITION;
        float4 color : TEXCOORD0;
        float4 look : TEXCOORD1;
        float3 at : TEXCOORD2;
        float4 way : TEXCOORD3;    // out of its surface; how hard it shines (-1: not lit any more)
        float4 eye : TEXCOORD4;    // toward the camera; 1: only its front shows (the solids built in code have no others)
        float4 rest : TEXCOORD6;   // a cloth (w: 1): where it is before it's bent, along the camera's axes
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

    Lit Vert(Corner v)
    {
        float4 feet = unity_ObjectToWorld[0];   // in the camera's space; w: 0 itself, 1 its edge, 2 its shape alone; 3, 4, 5 its see-through parts, their shape alone, their edge
        float4 where = unity_ObjectToWorld[1];  // where its pose and this model's groups start in _GmPose; its slice of the depth: from, how much
        float4 deep = unity_ObjectToWorld[2];   // x: 1, only what's over the floor shows; 2 and up, it's falling down a pit whose opening stands in _GmPose at this less 2; y, z: the depths it spans (one over the far end's, one over the difference); w: 0 it's faint
        float mode = feet.w;
        int head = (int)where.x;
        float4 look = Texel(head), ink = Texel(head + 1), shine = Texel(head + 2);  // toward the camera and its edge's width; its edge's colour; halfway to the light and how much it fades at the bottom
        float3 p = v.place.xyz, n = v.way, out1 = v.edge.xyz;
        float4 color = v.color;
        float gloss = v.edge.w, order = 0, own = 1, bias = v.on.w;  // (own: ordered by its own place)
        bool gone = false, across = false;
        float4 rest = 0;
        if (v.on.x < 0)
        {
            order = v.on.y;
            own = v.on.z;
            across = own > 0.5;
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
                if (bend.w > 0)
                {
                    rest = float4(mul(turn, p), 1);
                    p = Cloth(head + (int)bend.w, p, v.on.z);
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
            float3 was = cross(ddx(i.rest.xyz), ddy(i.rest.xyz)), way = float3(dot(_GmRight.xyz, i.way.xyz), dot(_GmUp.xyz, i.way.xyz), dot(_GmAhead.xyz, i.way.xyz));
            bool behind = dot(face, way) * dot(face, at) > 0;
            if (i.rest.w > 0.5)  // (a cloth's way out is from before it was bent: its face was turned the same way round then)
                behind = dot(was, way) * dot(face, at) > 0;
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
