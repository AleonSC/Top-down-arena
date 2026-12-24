// The cream 3D desk's little lights (Assets/Scripts/Game/DeskCream.cs): the servers' blinking ones, the drive's two, the rack's rim. Each is a
// flat patch round a lit bar with a soft glow (the light bar's: the glow alone); a corner holds its place from the light's middle, the light's half size, how fast it
// blinks and from when. In Resources so a build keeps it.
Shader "Hidden/ArenaDeskLights"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Blend One One
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _DeskLed;
            float4 _Gain;   // x its brightness, y the clock
            float4 _Glow;   // x how fast its glow falls off (gone at 4 / x), y how much of the lit bar itself

            struct VertIn { float4 at : POSITION; float4 color : COLOR; float2 off : TEXCOORD0; float2 bar : TEXCOORD1; float2 beat : TEXCOORD2; };
            struct VertOut { float4 pos : SV_POSITION; float3 color : COLOR; float2 off : TEXCOORD0; float2 bar : TEXCOORD1; };

            VertOut Vert(VertIn v)
            {
                VertOut o;
                float lit = sin(_Gain.y * v.beat.x + v.beat.y) > -0.2 ? _Gain.x : 0.0;
                float3 led = pow(max(_DeskLed.rgb, 0.0), 1.0 / 2.2);
                o.color = lerp(led, v.color.rgb, v.color.a) * lit;   // (alpha 0: the LEDs' colour)
                o.pos = UnityObjectToClipPos(v.at);
                o.off = v.off;
                o.bar = v.bar;
                return o;
            }

            float4 Frag(VertOut i) : SV_Target
            {
                float r = min(i.bar.x, i.bar.y) * 0.6;
                float d = length(max(abs(i.off) - i.bar + r, 0.0)) - r;                  // how far outside the bar
                float core = 1.0 - smoothstep(-0.004, 0.006, d);
                float out_ = max(d, 0.0) * _Glow.x;
                float halo = exp(-out_) * saturate(1.0 - out_ * 0.25) * 0.42;
                float3 c = i.color * (halo + core * 0.75 * _Glow.y) + core * dot(i.color, float3(0.3, 0.5, 0.2)) * 0.45 * _Glow.y;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(saturate(c));
                #endif
                return float4(c, 0.0);
            }
            ENDCG
        }
    }
}
