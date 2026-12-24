// The cream 3D desk (Assets/Scripts/Game/DeskCream.cs): Blender's light, laid back onto each part's shape from where the camera stood when it
// was rendered (Tools/Blender/Desk/bake.py). Two pictures: the lamps' light, and the LEDs' in white, coloured here from the phone's
// picker; added up as light, then given the film look Blender's picture had (layers.py's `film`). In Resources so a build keeps it.
Shader "Hidden/ArenaDesk"
{
    Properties
    {
        _LampTex ("The lamps' light", 2D) = "black" {}
        _LedTex ("The LEDs' light", 2D) = "black" {}
        _Src ("Blend: its own", Float) = 1
        _Dst ("Blend: what's behind", Float) = 0
        _Write ("Writes depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off
        Blend [_Src] [_Dst]
        ZWrite [_Write]
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _LampTex, _LedTex;
            float4 _DeskEye, _DeskRight, _DeskUp, _DeskFwd;  // the camera the pictures were taken from (global)
            float4 _DeskLed;   // the LEDs' colour, as light (global)
            float4 _Window;    // the picture's bottom left corner on the plane one unit from that camera, and 1 / its size
            float4 _Move;      // where the part has moved to (a key pressed, the mouse)
            float4 _Gain;      // x the lamps' light, y the LEDs', z how much of it all shows, w 1: the picture as it is, multiplied on

            struct VertIn { float4 at : POSITION; float2 uv : TEXCOORD0; };
            struct VertOut { float4 pos : SV_POSITION; float3 seen : TEXCOORD0; };

            VertOut Vert(VertIn v)
            {
                VertOut o;
                float3 d = v.at.xyz - _DeskEye.xyz;  // (from its place at rest: the picture moves with it)
                o.seen = float3(dot(d, _DeskRight.xyz), dot(d, _DeskUp.xyz), dot(d, _DeskFwd.xyz));
                o.pos = UnityObjectToClipPos(float4(v.at.xyz + _Move.xyz * v.uv.x, 1.0));
                return o;
            }

            float3 Light(float3 kept)
            {
                float3 y = pow(max(kept, 0.0), 2.2);
                return y / max(1.0 - y, 0.02);
            }

            float3 Film(float3 c)
            {
                float3 a = float3(dot(c, float3(0.5973, 0.3005, 0.1022)), dot(c, float3(0.1166, 0.7655, 0.1179)), dot(c, float3(0.1002, 0.1822, 0.7176)));
                a = pow(max(a, 1e-6), 0.85205);
                a = saturate(1.03214 * pow(a / (a + 0.19105), 1.35046));
                a = pow(max(a, 1e-6), 2.2);
                c = float3(dot(a, float3(1.7221, -0.5595, -0.1627)), dot(a, float3(-0.2066, 1.2236, -0.0170)), dot(a, float3(-0.2005, -0.2518, 1.4523)));
                return saturate(pow(max(c, 1e-6), 1.0 / 2.2));
            }

            float4 Frag(VertOut i) : SV_Target
            {
                float2 uv = (i.seen.xy / i.seen.z - _Window.xy) * _Window.zw;
                float4 lamp = tex2D(_LampTex, uv);
                float3 led = tex2D(_LedTex, uv).rgb;
                float3 c;
                if (_Gain.w > 0.5)
                    c = lerp(float3(1.0, 1.0, 1.0), lamp.rgb, _Gain.z);
                else
                {
                    c = Film(Light(lamp.rgb) * _Gain.x + Light(led) * _DeskLed.rgb * _Gain.y);
                    c += (frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))) - 0.5) / 255.0;  // (a grain's worth: no bands in the dark)
                    c = max(c, 0.0) * _Gain.z;
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, lamp.a * _Gain.z);
            }
            ENDCG
        }
    }
}
