Shader "Ember/Lit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = 0.3
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _RimColor ("Rim Color", Color) = (0,0,0,1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _Flash ("Hit Flash (RGB + amount in A)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        fixed4 _EmissionColor;
        fixed4 _RimColor;
        half _RimPower;
        fixed4 _Flash;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Normal = half3(0, 0, 1);
            half rim = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Emission = _EmissionColor.rgb
                       + _RimColor.rgb * pow(rim, max(_RimPower, 0.01))
                       + _Flash.rgb * _Flash.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
