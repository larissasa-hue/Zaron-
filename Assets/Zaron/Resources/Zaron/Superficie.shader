// Superfície dos modelos: cor, relevo, máscara (R = metal, A = brilho) e cor por vértice.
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

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 mask = tex2D(_MaskMap, IN.uv_MainTex);
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb * IN.color.rgb * IN.color.a;
            o.Metallic = mask.r;
            o.Smoothness = mask.a;

            half rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            half3 edge = _Flash.rgb * (0.05 + rim * rim) + _Rim.rgb * rim * rim * rim;
            o.Emission = IN.color.rgb * (1 - IN.color.a) * 2 + edge * IN.color.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
