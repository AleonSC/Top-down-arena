// The bloom's steps (Assets/Scripts/Game/BloomLook.cs): what's bright in the world's picture, halved again and again, then added
// back up as one soft glow. In Resources so a build keeps it.
Shader "Hidden/ArenaBloom"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _BloomTex ("Glow", 2D) = "black" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _BloomTex;
    float4 _MainTex_TexelSize, _BloomTex_TexelSize;
    float _From;    // how bright a pixel is before it glows (0..1)
    float _Weight;  // the up step: this size's share
    float _Amount;  // the last step: the whole glow's strength

    half3 Bright(float2 uv)
    {
        half3 c = tex2D(_MainTex, uv).rgb;
        half top = max(c.r, max(c.g, c.b));
        return c * saturate((top - _From) / (1 - _From));
    }

    // 0: what's bright, at half the size
    half4 FragBright(v2f_img i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy;
        half3 c = Bright(i.uv + float2(-t.x, -t.y)) + Bright(i.uv + float2(t.x, -t.y)) + Bright(i.uv + float2(-t.x, t.y)) + Bright(i.uv + t);
        return half4(c * 0.25, 1);
    }

    // 1: halved again
    half4 FragDown(v2f_img i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy;
        half3 c = tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb + tex2D(_MainTex, i.uv + float2(t.x, -t.y)).rgb
            + tex2D(_MainTex, i.uv + float2(-t.x, t.y)).rgb + tex2D(_MainTex, i.uv + t).rgb;
        return half4(c * 0.25, 1);
    }

    // 2: this size's share, and the glow gathered so far (_BloomTex, half as big) smoothed over it
    half4 FragUp(v2f_img i) : SV_Target
    {
        float2 t = _BloomTex_TexelSize.xy;
        half3 c = tex2D(_BloomTex, i.uv).rgb * 4;
        c += (tex2D(_BloomTex, i.uv + float2(-t.x, 0)).rgb + tex2D(_BloomTex, i.uv + float2(t.x, 0)).rgb
            + tex2D(_BloomTex, i.uv + float2(0, -t.y)).rgb + tex2D(_BloomTex, i.uv + float2(0, t.y)).rgb) * 2;
        c += tex2D(_BloomTex, i.uv + float2(-t.x, -t.y)).rgb + tex2D(_BloomTex, i.uv + float2(t.x, -t.y)).rgb
            + tex2D(_BloomTex, i.uv + float2(-t.x, t.y)).rgb + tex2D(_BloomTex, i.uv + t).rgb;
        return half4(c / 16 + tex2D(_MainTex, i.uv).rgb * _Weight, 1);
    }

    // 3: the picture with its glow. Screened, not added: what's bright already keeps its shape
    half4 FragJoin(v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb, glow = saturate(tex2D(_BloomTex, i.uv).rgb * _Amount);
        return half4(1 - (1 - c) * (1 - glow), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBright
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragDown
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragUp
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragJoin
            ENDCG
        }
    }
    Fallback Off
}
