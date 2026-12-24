// The camera views (3D) on the graphics card (Assets/Scripts/Game/Views/Projection/ProjectionGpu.cs): each corner goes through the camera
// here, and the haze, the fade over the HUD and the hole in a wall in front of you are worked out for each pixel, as PvOut (Projection.cs)
// does for each corner without it. What's laid over the picture and what adds light to it go in one draw: the colour comes out times its
// opacity, and light covers nothing. In Resources so a build keeps it. Tools/Preview/gpu.py draws with this same file.
Shader "Hidden/ArenaView"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _PvLens;   // the picture's middle (x, y) and the focal length, in pixels
    float4 _PvShake;  // the screen shake (x, y), in pixels
    float4 _PvHaze;   // the haze's colour
    float4 _PvFar;    // where the haze starts, one over how far it goes on, how thick it gets
    float4 _PvLow;    // the fade toward the bottom: one over its height, how far up it is still at its least
    float4 _PvBody;   // you on the screen: your middle line's x, its foot and its top, the hole's clear radius
    float4 _PvHole;   // one over how wide its soft edge is, how much of a wall is left in it
    float4 _PvRun;    // on top of each corner's own look
    float4 _PvTint;   // a hidden enemy over the wall: toward this colour, w: how far
    float4 _PvGhost;  // and at this opacity (x)

    #ifdef PV_ART
    sampler2D _PvArt;  // the arena's own pictures (Views/Arena/ArenaKit.cs)
    #endif

    struct Corner
    {
        float4 place : POSITION;   // unity_ObjectToWorld takes it to the camera's space: right, up, distance
        float4 color : COLOR;
        float4 look : TEXCOORD0;   // how much is gone: of all of it, toward the bottom of the screen; how far the hole opens; 1: light, 2: a picture on it
        #ifdef PV_ART
        float2 art : TEXCOORD1;    // where in the sheet; left of 0: paint, how much of it there is
        #endif
    };

    struct Dot
    {
        float4 pos : SV_POSITION;
        float4 color : TEXCOORD0;
        float4 look : TEXCOORD1;
        float3 at : TEXCOORD2;  // on the screen in pixels, times the distance; the distance
        #ifdef PV_ART
        float3 art : TEXCOORD3;  // where in the sheet; 1: there is one
        #endif
    };

    Dot Vert(Corner v)
    {
        Dot o;
        float3 c = mul(unity_ObjectToWorld, float4(v.place.xyz, 1)).xyz;
        o.at = float3(_PvLens.xy * c.z + c.xy * _PvLens.z, c.z);
        o.pos = mul(UNITY_MATRIX_VP, float4(o.at.xy + _PvShake.xy * c.z, 0, c.z));  // (the pixel matrix; the card divides by the distance)
        o.color = v.color;
        o.look = v.look + _PvRun;
        #ifdef PV_ART
        float on = step(1.5, v.look.w);
        o.art = float3(v.art * on, on);
        o.look.w -= 2 * on;
        #endif
        return o;
    }

    float4 Frag(Dot i) : SV_Target
    {
        float2 p = i.at.xy / i.at.z;
        float3 c = i.color.rgb;
        float a = i.color.a * (1 - i.look.x) * (1 - i.look.y * saturate((1 - p.y * _PvLow.x) / (1 - _PvLow.y)));
        #ifdef PV_ART
        float4 art = tex2D(_PvArt, abs(i.art.xy));
        float paint = step(i.art.x, 0);
        c *= lerp(1, art.rgb * 2, i.art.z * (1 - paint));  // (twice: its corners' light can be over what it was made in)
        a *= lerp(1, art.g, i.art.z * paint);
        #endif
        float2 off = float2(p.x - _PvBody.x, max(0, max(_PvBody.y - p.y, p.y - _PvBody.z)));  // (from your middle line)
        a *= 1 - i.look.z * (1 - _PvHole.y) * (1 - smoothstep(0, 1, saturate((length(off) - _PvBody.w) * _PvHole.x)));
        float haze = saturate((i.at.z - _PvFar.x) * _PvFar.y) * _PvFar.z;
        c = lerp(c, _PvHaze.rgb, haze * (1 - i.look.w));
        a *= 1 - haze * i.look.w;
        c = lerp(c, _PvTint.rgb, _PvTint.w);
        a = saturate(a * _PvGhost.x);
        return float4(saturate(c) * a, a * (1 - i.look.w));
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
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
    }
    Fallback Off
}
