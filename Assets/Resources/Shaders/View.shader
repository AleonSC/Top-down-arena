// The camera views (3D) on the graphics card (Assets/Scripts/Game/Views/Projection/ProjectionGpu.cs): each corner goes through the camera
// here, and the rest is worked out for each pixel (View.cginc). What's laid over the picture and what adds light to it go in one draw: the
// colour comes out times its opacity, and light covers nothing. It is drawn far to near, over the solid models behind it: those are drawn first
// (Figures.shader), and hide it by the depth buffer where they are nearer. In Resources so a build keeps it.
// Tools/Preview/gpu.py draws with this same file.
Shader "Hidden/ArenaView"
{
    Properties { _PvTest ("Hidden by the models in front (4), or never (8)", Float) = 8 }
    CGINCLUDE
    #include "View.cginc"

    #ifdef PV_ART
    sampler2D _PvArt;  // the arena's own pictures (Views/Arena/ArenaKit.cs)
    float4 _PvArtCut;  // x: how far under a cut-out how much of it there is
    #endif

    struct Corner
    {
        float4 place : POSITION;   // unity_ObjectToWorld takes it to the camera's space: right, up, distance
        float4 color : COLOR;
        float4 look : TEXCOORD0;   // (Dot's; w: its level in the depth buffer, 2 more if it's light, 4 more if there's a picture on it)
        #ifdef PV_ART
        float2 art : TEXCOORD1;    // where in the sheet; left of 0: paint, how much of it there is; under 0: a cut-out
        #endif
    };

    Dot Vert(Corner v)
    {
        float w = v.look.w;
        #ifdef PV_ART
        float on = step(3.5, w);
        w -= 4 * on;
        #endif
        float light = step(1.5, w), level = w - 2 * light;
        Dot o = PvDot(mul(unity_ObjectToWorld, float4(v.place.xyz, 1)).xyz, v.color, float4(v.look.xyz, light));
        o.pos.z = PvDeep(level) * o.pos.w;
        #ifdef PV_ART
        o.art = float3(v.art * on, on);
        #endif
        return o;
    }

    float4 Frag(Dot i) : SV_Target
    {
        #ifdef PV_ART
        float2 at = abs(i.art.xy);
        float4 art = tex2D(_PvArt, at), much = tex2D(_PvArt, at - float2(0, _PvArtCut.x));
        float paint = step(i.art.x, 0), cut = step(i.art.y, 0);
        i.color.rgb *= lerp(1, art.rgb * 2, i.art.z * (1 - paint));  // (twice: its corners' light can be over what it was made in)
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
    }
    Fallback Off
}
