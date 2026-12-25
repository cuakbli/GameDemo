Shader "Hidden/Ember/NightGrade"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            float _BloomThreshold;
            float _BloomIntensity;
            float _Vignette;
            float _Saturation;
            float _Contrast;
            float _Grain;
            float _TintR;
            float _TintG;
            float _TintB;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 src = tex2D(_MainTex, i.uv);
                float3 bloom = float3(0, 0, 0);

                // 两圈采样组成的廉价泛光：只让高亮部分溢出光晕。
                for (int k = 0; k < 12; k++)
                {
                    float ang = k * 2.39996323;
                    float radius = (k < 6) ? 10.0 : 24.0;
                    float2 offset = float2(cos(ang), sin(ang)) * _MainTex_TexelSize.xy * radius;
                    float3 s = tex2D(_MainTex, i.uv + offset).rgb;
                    float brightness = max(s.r, max(s.g, s.b));
                    float contribution = smoothstep(_BloomThreshold, _BloomThreshold + 0.35, brightness);
                    bloom += s * contribution;
                }
                bloom /= 12.0;

                float3 color = src.rgb + bloom * _BloomIntensity;

                // 轻微调色：提高对比和饱和度，再叠一层暖色月光。
                float luma = dot(color, float3(0.299, 0.587, 0.114));
                color = lerp(luma.xxx, color, _Saturation);
                color = (color - 0.5) * _Contrast + 0.5;
                color *= float3(_TintR, _TintG, _TintB);

                // 暗角
                float2 center = i.uv - 0.5;
                float vig = saturate(1.0 - dot(center, center) * _Vignette * 2.2);
                color *= vig;

                // 细颗粒
                float2 pixel = i.uv * _ScreenParams.xy;
                float n = frac(sin(dot(pixel + _Time.y * 31.0, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                color += n * _Grain;

                return fixed4(saturate(color), 1.0);
            }
            ENDCG
        }
    }
}
