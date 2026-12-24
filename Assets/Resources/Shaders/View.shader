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

    struct Corner
    {
        float4 place : POSITION;   // unity_ObjectToWorld takes it to the camera's space: right, up, distance
        float4 color : COLOR;
        float4 look : TEXCOORD0;   // (Dot's; w: its level in the depth buffer, and 2 more if it's light)
    };

    Dot Vert(Corner v)
    {
        float light = step(1.5, v.look.w), level = v.look.w - 2 * light;
        Dot o = PvDot(mul(unity_ObjectToWorld, float4(v.place.xyz, 1)).xyz, v.color, float4(v.look.xyz, light));
        o.pos.z = PvDeep(level) * o.pos.w;
        return o;
    }
    float4 Frag(Dot i) : SV_Target { return PvPixel(i.color, i.look, i.at); }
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
            ENDCG
        }
    }
    Fallback Off
}
