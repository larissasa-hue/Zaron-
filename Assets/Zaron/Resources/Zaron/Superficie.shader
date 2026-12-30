// Superfície dos modelos: cor, relevo, máscara (R = metal, A = brilho) e cor por vértice.
// Junto do chão entram poças, umidade e sujeira, calculadas pela posição no mundo, para a textura não parecer repetida.
// Alfa do vértice em 0 faz a parte brilhar no escuro (olhos, brasas, runas).
Shader "Zaron/Superficie"
{
    Properties
    {
        _Color ("Cor", Color) = (1,1,1,1)
        _MainTex ("Cor (textura)", 2D) = "white" {}
        [Normal] _BumpMap ("Relevo", 2D) = "bump" {}
        _MaskMap ("Metal (R) e brilho (A)", 2D) = "black" {}
        _Flash ("Clarão", Color) = (0,0,0,1)
        _Rim ("Contorno", Color) = (0.2,0.23,0.3,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex, _BumpMap, _MaskMap;
        fixed4 _Color, _Flash, _Rim;
        float _ZaronWet; // 0 seco, 1 depois da chuva; vem do lugar

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        // Ruído suave, contínuo no mundo inteiro.
        float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1137)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        float Soft(float2 p)
        {
            float2 c = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + float2(1, 1)), f.x), f.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 mask = tex2D(_MaskMap, IN.uv_MainTex);
            float3 bump = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            // Relevo fino: a mesma textura, menor, dá grão de perto.
            float3 grain = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex * 4.7 + 0.37));
            bump.xy += grain.xy * 0.3;
            float3 color = tex2D(_MainTex, IN.uv_MainTex).rgb;
            float smooth_ = mask.a;

            float3 up = WorldNormalVector(IN, float3(0, 0, 1));
            float2 ground = IN.worldPos.xz;
            float large = Soft(ground * 0.16) * 0.65 + Soft(ground * 0.47) * 0.35;
            float flat_ = saturate((up.y - 0.80) * 6);
            float low = saturate(1 - IN.worldPos.y * 5);
            // Manchas grandes de claro e escuro no chão; paredes e pessoas ganham sujeira perto da base.
            color *= lerp(1, 0.70 + 0.62 * large, flat_ * low);
            color *= lerp(0.62, 1, saturate(IN.worldPos.y * 1.6 + 0.12 + flat_ * low));
            // Umidade escurece e dá brilho; nas partes baixas do ruído a água empoça e fica lisa.
            float damp = _ZaronWet * saturate(0.25 + up.y) * (1 - mask.r);
            // A cor da textura recorta a beirada da poça: a água entra nos vãos e contorna as pedras.
            float puddle = saturate((large - 0.64 + (0.16 - dot(color, 0.333)) * 0.35) * 16) * flat_ * low * saturate(_ZaronWet * 1.6);
            float calm = puddle * puddle * puddle * puddle; // só a água funda fica lisa como espelho
            color *= 1 - 0.28 * damp - 0.18 * puddle;
            // O chão úmido fica no máximo acetinado: grão com muito brilho vira faísca branca.
            smooth_ = lerp(min(smooth_ + 0.14 * damp, lerp(1, 0.36, flat_ * low)), 0.96, calm);
            bump = normalize(lerp(bump, float3(0, 0, 1), calm));

            o.Normal = bump;
            o.Albedo = color * _Color.rgb * IN.color.rgb * IN.color.a;
            o.Metallic = mask.r;
            o.Smoothness = smooth_;

            half rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            half3 edge = _Flash.rgb * (0.05 + rim * rim) + _Rim.rgb * rim * rim * rim;
            o.Emission = IN.color.rgb * (1 - IN.color.a) * 2 + edge * IN.color.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
