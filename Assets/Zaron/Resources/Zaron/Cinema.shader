// Acabamento da imagem: sombra de contato nos cantos, neblina com a distância, nitidez, brilho em volta das luzes (bloom), contraste de filme, cor e granulado.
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
    sampler2D _ShadeTex;
    sampler2D_float _CameraDepthTexture;
    float4 _CameraDepthTexture_TexelSize, _HazeColor;
    float4 _View; // tangente de meio ângulo em X e Y, força da sombra, neblina

    // Média de quatro amostras nas diagonais.
    float3 Box(float2 uv, float size)
    {
        float4 d = _MainTex_TexelSize.xyxy * float4(-size, -size, size, size);
        return (tex2D(_MainTex, uv + d.xy).rgb + tex2D(_MainTex, uv + d.zy).rgb
              + tex2D(_MainTex, uv + d.xw).rgb + tex2D(_MainTex, uv + d.zw).rgb) * 0.25;
    }

    // Em alguns aparelhos a imagem chega de cabeça para baixo em relação à profundidade.
    float2 DepthUv(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
        #endif
        return uv;
    }

    float Distance(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
    // Sempre no centro de um ponto da profundidade: na divisa entre dois, o resultado sai listrado.
    float2 Snap(float2 uv) { return (floor(uv * _CameraDepthTexture_TexelSize.zw + 0.25) + 0.5) * _CameraDepthTexture_TexelSize.xy; }
    float3 Point(float2 uv) { uv = Snap(uv); float z = Distance(uv); return float3((uv * 2 - 1) * _View.xy * z, z); }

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
                float3 c = tex2D(_MainTex, i.uv).rgb;
                // Nitidez leve, sem criar contorno em volta do fogo.
                c = max(0, c + clamp((c - Box(i.uv, 0.75)) * 0.35, -0.10, 0.10));
                if (_View.z > 0)
                {
                    c *= tex2D(_ShadeTex, i.uv).r;
                    float haze = 1 - exp(-max(0, Distance(DepthUv(i.uv)) - 14) * _View.w);
                    c = lerp(c, _HazeColor.rgb, haze);
                }
                c += tex2D(_BloomTex, i.uv).rgb * _Bloom;
                c = Film(c * _Exposure);
                float light = dot(c, float3(0.2126, 0.7152, 0.0722));
                c *= lerp(_Shadows.rgb, _Lights.rgb, saturate(light * 2));
                float noise = frac(sin(dot(i.uv + frac(_Time.y), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                c += noise * _Grain * (1 - light);
                return float4(saturate(c), 1);
            }
            ENDCG
        }

        Pass // 4: sombra de contato, medida pela profundidade em volta de cada ponto
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            float4 frag (v2f_img i) : SV_Target
            {
                float2 uv = DepthUv(i.uv);
                float2 texel = _CameraDepthTexture_TexelSize.xy;
                uv = Snap(uv);
                float3 p = Point(uv);
                if (p.z > 60) return 1;
                // Do vizinho mais próximo de cada lado, para não errar a face nas bordas.
                float3 r = Point(uv + float2(texel.x, 0)) - p, l = p - Point(uv - float2(texel.x, 0));
                float3 t = Point(uv + float2(0, texel.y)) - p, b = p - Point(uv - float2(0, texel.y));
                float3 dx = abs(r.z) < abs(l.z) ? r : l, dy = abs(t.z) < abs(b.z) ? t : b;
                float3 n = normalize(cross(dy, dx));
                // Dezesseis giros em um quadro de 4 x 4; o próximo passo tira a média exata do quadro.
                float2 cell = floor(fmod(i.uv / texel * 0.5, 4));
                float turn = frac((cell.x * 5 + cell.y * 7 + cell.x * cell.y * 2) / 16) * 6.2832;
                float2 size = 0.75 / (p.z * _View.xy * 2); // raio de 0,75 m
                float dark = 0;
                for (int k = 0; k < 14; k++)
                {
                    float a = turn + k * 2.39996, d = (k + 0.5) / 14;
                    float3 v = Point(uv + float2(cos(a), sin(a)) * size * d) - p;
                    float q = dot(v, v);
                    dark += max(0, dot(v, n) - 0.02) / (q + 0.02) * saturate(1 - q / 0.9);
                }
                return saturate(1 - dark / 14 * _View.z);
            }
            ENDCG
        }

        Pass // 5: suaviza a sombra
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target 
            {
                float2 t = _MainTex_TexelSize.xy;
                return (tex2D(_MainTex, i.uv + t * float2(-0.5, -0.5)) + tex2D(_MainTex, i.uv + t * float2(1.5, -0.5))
                      + tex2D(_MainTex, i.uv + t * float2(-0.5, 1.5)) + tex2D(_MainTex, i.uv + t * float2(1.5, 1.5))) * 0.25;
            }
            ENDCG
        }
    }
    Fallback Off
}
