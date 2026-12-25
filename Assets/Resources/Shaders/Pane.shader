// A menu's 3D preview laid on the menu (Assets/Scripts/Game/Views/ThreeD/PreviewPane.cs): the picture's colours are times their opacity already
// (View.shader draws them so), and its light covers nothing. In Resources so a build keeps it.
Shader "Hidden/ArenaPane"
{
    Properties
    {
        _MainTex ("The picture", 2D) = "black" {}
        _Shape ("Only its shape, in this colour (0 alpha: the picture)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Shape;

            struct Corner { float4 place : POSITION; float4 color : COLOR; float2 at : TEXCOORD0; };
            struct Dot { float4 pos : SV_POSITION; float4 color : COLOR; float2 at : TEXCOORD0; };

            Dot Vert(Corner v)
            {
                Dot o;
                o.pos = UnityObjectToClipPos(v.place);
                o.color = v.color;
                o.at = v.at;
                return o;
            }

            float4 Frag(Dot i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.at);
                float shape = saturate((c.a - 0.12) / 0.1) * _Shape.a;  // (faint glows and shadows left out, as Gl.Silhouette does)
                c = lerp(c, float4(_Shape.rgb * shape, shape), step(0.001, _Shape.a));
                return c * i.color.a;
            }
            ENDCG
        }
    }
    Fallback Off
}
