// The camera views (3D) on the graphics card (Assets/Scripts/Game/Views/Projection/ProjectionGpu.cs): each corner goes through the camera
// here, and the rest is worked out for each pixel (View.cginc). What's laid over the picture and what adds light to it go in one draw: the
// colour comes out times its opacity, and light covers nothing. It is drawn far to near, over the solid models behind it: those are drawn first
// (Figures.shader), and hide it by the depth buffer where they are nearer. In Resources so a build keeps it.
// Tools/Preview/gpu.py draws with this same file.
Shader "Hidden/ArenaView"
{
    Properties { _PvTest ("Hidden by the models in front (4), or never (8)", Float) = 8 }
    CGINCLUDE
    #define PV_DISC
    #include "View.cginc"

    #ifdef PV_ART
    sampler2D _PvArt;  // the arena's own pictures (Views/Arena/ArenaKit.cs)
    sampler2D _PvArtBumps;  // their relief: which way each place faces (red right, green up), and how bright a hard moon leaves it (blue; a half: as it is)
    float4 _PvArtCut;  // x: how far under a cut-out how much of it there is; y, z: its contrast (ArenaKit.cs, ArTheme.Deep, Gain)

    /// Three numbers 0..1 packed in one (ArenaKit.cs, ArPack).
    float3 PvThree(float v)
    {
        float r = floor(v / 65536), g = floor((v - r * 65536) / 256);
        return float3(r, g, v - r * 65536 - g * 256) / 255;
    }
    #endif

    struct Corner
    {
        float4 place : POSITION;   // unity_ObjectToWorld takes it to the camera's space: right, up, distance
        float4 color : COLOR;
        float4 look : TEXCOORD0;   // (Dot's; w: its level in the depth buffer, 2 more if it's light, 4 more if there's a picture on it, 8 if it's a disc)
        float4 art : TEXCOORD2;    // a disc's (Round), or where in the sheet; left of 0: paint, how much of it there is; under 0: a cut-out. The lamps' light on it; where it comes from (0: no relief)
    };

    Dot Vert(Corner v)
    {
        float w = v.look.w, disc = step(7.5, w);
        w -= 8 * disc;
        #ifdef PV_ART
        float on = step(3.5, w);
        w -= 4 * on;
        #endif
        float light = step(1.5, w), level = w - 2 * light;
        Dot o = PvDot(mul(unity_ObjectToWorld, float4(v.place.xyz, 1)).xyz, v.color, float4(v.look.xyz, light));
        o.pos.z = PvDeep(level) * o.pos.w;
        o.disc = v.art * disc;
        #ifdef PV_ART
        o.art = float3(v.art.xy * on, on);
        float bumps = on * step(0.5, v.art.w);
        o.lamp = float4(PvThree(v.art.z), 1) * bumps;
        o.lamp.rgb *= o.lamp.rgb;  // (packed as their roots: finer where it's dark)
        o.way = (PvThree(max(0, v.art.w - 1)) * 2 - 1) * bumps;
        #endif
        return o;
    }

    Texture2D<float4> _GmPose;  // 512 texels a row: the frame's poses, then each wall piece's twelve numbers (Views/Arena/ArenaStill.cs)
    float4 _PvStill;  // where those start, how far the arena's lights are up, -1: the camera's space is the arena's mirror image, the time (-1: Reduced effects, pictures stand still)
    float4 _PvStillX, _PvStillY, _PvStillRight;  // across a strip along x, along y, and a standing one

    struct StillCorner
    {
        float4 place : POSITION;  // in the arena (unity_ObjectToWorld takes it to the camera's space)
        float3 flow : NORMAL;     // a picture that runs along: how far into its stretch of the sheet it starts, how long that is (0: it's still), how much a second
        float4 color : COLOR;
        float4 look : TEXCOORD0;  // its piece; 0 as it is, 1 light, 2 lit, 3 a halo, 4 a strip, 5 this frame's light; 1: there's a picture on it
        float4 turn : TEXCOORD1;  // which way it faces and how far out that is (0: seen from both sides); a strip's way across (standing, x, y) and how far; a halo's place round its middle; which of its piece's four strengths a light has, and how much of it
        float4 art : TEXCOORD2;   // (Corner's)
    };

    /// The walls kept on the card (ArenaStill.cs), as ArPutPiece, ArPutWire, ArPut and ArHalo have them, and the light on them (PvWallLight, PvLidLight).
    Dot VertStill(StillCorner v)
    {
        int at = (int)(_PvStill.x + 3 * v.look.x + 0.5);
        float4 look = _GmPose.Load(int3(at & 511, at >> 9, 0));
        float kind = v.look.y, up = _PvStill.y;
        bool halo = kind > 2.5 && kind < 3.5, shone = kind > 4.5, light = halo || shone || kind > 0.5 && kind < 1.5;
        float3 p = v.place.xyz;
        if (kind > 3.5 && !shone)
            p += (v.turn.x < 0.5 ? _PvStillRight.xyz : v.turn.x < 1.5 ? _PvStillX.xyz : _PvStillY.xyz) * v.turn.y;
        float3 c = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
        if (halo)
            c.xy += v.turn.xy;
        float k = halo || shone || kind < 0.5 ? 1 : light ? up : 0.2 + 0.8 * up;
        float4 color = float4(v.color.rgb * k, v.color.a * (halo ? up : 1));
        if (shone)
        {
            int l = at + 1;
            float4 strong = _GmPose.Load(int3((l + 1) & 511, (l + 1) >> 9, 0));
            color = float4(_GmPose.Load(int3(l & 511, l >> 9, 0)).rgb, dot(strong, float4(v.turn.x == float4(0, 1, 2, 3))) * v.turn.y);
        }
        Dot o = PvDot(c, color, float4(look.xyz, light ? 1 : 0));
        o.pos.z = PvDeep(look.w) * o.pos.w;
        if (kind < 2.5 && dot(v.turn.xyz, v.turn.xyz) > 0 && (v.turn.w - dot(v.turn.xyz, float3(_PvWorldX.w, _PvWorldY.w, _PvWorldZ.w))) * _PvStill.z <= 0)
            o.pos = float4(0, 0, 0, 1);  // (its back: all its corners in one place)
        #ifdef PV_ART
        float on = v.look.z, bumps = on * step(0.5, v.art.w);
        if (v.flow.y > 0 && _PvStill.w >= 0)
        {
            float along = v.flow.x + _PvStill.w * v.flow.z;
            v.art.x += along - floor(along / v.flow.y) * v.flow.y - v.flow.x;
        }
        o.art = float3(v.art.xy * on, on);
        o.lamp = float4(PvThree(v.art.z), 1) * bumps;
        o.lamp.rgb *= o.lamp.rgb * k;
        o.way = (PvThree(max(0, v.art.w - 1)) * 2 - 1) * bumps;
        #endif
        return o;
    }

    /// A disc (CardDiscs.cs), p from its middle with its rim at 1. how.x under 1: it fades to how.y of itself that far out, then to nothing at its
    /// rim; 1: to how.y at its rim; 2: a shot's ball, light at its upper left and dark at its far rim (RlOrbShade, ReliefShots.cs);
    /// 3: a light on the floor, as strong as LightFall has it at FloorRings (LightingLook.cs).
    float4 Round(float4 c, float2 p, float2 how)
    {
        float d = length(p), edge = saturate((1 - d) / max(1e-5, fwidth(d)) + 0.5);
        if (how.x > 2.5)
            c.a *= d < 0.16 ? lerp(1, 0.7056, d / 0.16) : d < 0.42 ? lerp(0.7056, 0.3364, (d - 0.16) / 0.26) : 0.3364 * saturate((1 - d) / 0.58);
        else if (how.x > 1.5)
        {
            const float2 lit = float2(-0.32, -0.38);
            float2 to = p - lit;
            float a = max(1e-6, dot(to, to)), b = dot(lit, to), far1 = (sqrt(max(0, b * b - a * (dot(lit, lit) - 1))) - b) / a;  // (how many times as far the rim is)
            float2 rim = lit + to * far1;
            c.rgb = lerp(lerp(c.rgb, 1, 0.35), min(1, c.rgb * (0.86 - 0.26 * dot(rim, float2(0.64, 0.77)))), saturate(1 / max(1e-3, far1)));
            c.a *= edge;
        }
        else if (how.x > 0.99)
            c.a *= lerp(1, how.y, min(1, d)) * edge;
        else
            c.a *= d < how.x ? lerp(1, how.y, d / how.x) : how.y * saturate((1 - d) / (1 - how.x));
        return c;
    }

    float4 Frag(Dot i) : SV_Target
    {
        if (i.disc.z > 0)
            i.color = Round(i.color, i.disc.xy, i.disc.zw);
        #ifdef PV_ART
        float2 at = abs(i.art.xy);
        float4 art = tex2D(_PvArt, at), much = tex2D(_PvArt, at - float2(0, _PvArtCut.x));
        float paint = step(i.art.x, 0), cut = step(i.art.y, 0);
        float3 bumps = tex2D(_PvArtBumps, at).rgb * (255.0 / 128), face = float3(bumps.xy - 1, 0);
        face.z = sqrt(saturate(1 - dot(face, face)));
        i.color.rgb = i.color.rgb * lerp(1, bumps.z * bumps.z, i.lamp.w) + i.lamp.rgb * (0.12 + 0.88 * max(0, dot(face, i.way)));  // (the moon twice over: its shadows deep, as in the mockups; the lamps as ArLightNow has them, ArenaLay.cs)
        i.color.rgb *= lerp(1, art.rgb * 2, i.art.z * (1 - paint));  // (twice: its corners' light can be over what it was made in)
        i.color.rgb = lerp(i.color.rgb, pow(max(0.0001, i.color.rgb), _PvArtCut.y) * _PvArtCut.z, i.art.z);  // (the mockups' film look: dark places deeper, colours fuller)
        i.color.a *= lerp(1, art.g, i.art.z * paint) * lerp(1, much.g, i.art.z * cut);
        #endif
        return PvPixel(i.color, i.look, i.at);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest [_PvTest]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ PV_ART
            ENDCG
        }
        Pass  // the walls kept on the card
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex VertStill
            #pragma fragment Frag
            #pragma multi_compile_local _ PV_ART
            ENDCG
        }
    }
    Fallback Off
}
