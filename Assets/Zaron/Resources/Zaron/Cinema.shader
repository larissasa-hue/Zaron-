// Acabamento da imagem: brilho em volta das luzes (bloom), contraste de filme, cor e granulado.
Shader "Hidden/Zaron/Cinema"
{
    Properties
    {
        _MainTex ("Imagem", 2D) = "white" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _BloomTex;
    float4 _MainTex_TexelSize;
    float _Threshold, _Bloom, _Exposure, _Grain;
    float4 _Shadows, _Lights;

    // Média de quatro amostras nas diagonais.
    float3 Box(float2 uv, float size)
    {
        float4 d = _MainTex_TexelSize.xyxy * float4(-size, -size, size, size);
        return (tex2D(_MainTex, uv + d.xy).rgb + tex2D(_MainTex, uv + d.zy).rgb
              + tex2D(_MainTex, uv + d.xw).rgb + tex2D(_MainTex, uv + d.zw).rgb) * 0.25;
    }

    // Curva de filme ACES, na aproximação de Krzysztof Narkowicz.
    float3 Film(float3 x)
    {
        return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: separa só o que é claro
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float3 c = min(Box(i.uv, 1), 12);
                float peak = max(c.r, max(c.g, c.b));
                return float4(c * max(0, peak - _Threshold) / max(peak, 0.0001), 1);
            }
            ENDCG
        }

        Pass // 1: reduz
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target { return float4(Box(i.uv, 1), 1); }
            ENDCG
        }

        Pass // 2: amplia somando
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target { return float4(Box(i.uv, 0.5), 1); }
            ENDCG
        }

        Pass // 3: junta tudo
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_BloomTex, i.uv).rgb * _Bloom;
                c = Film(c * _Exposure);
                float light = dot(c, float3(0.2126, 0.7152, 0.0722));
                c *= lerp(_Shadows.rgb, _Lights.rgb, saturate(light * 2));
                float noise = frac(sin(dot(i.uv + frac(_Time.y), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                c += noise * _Grain * (1 - light);
                return float4(saturate(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
