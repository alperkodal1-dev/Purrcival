// Gizlilik (WoW haydut "stealth"): düz mavi hayalet yerine karakter KENDİ dokusuyla, koyu ve yarı saydam çizilir;
// gövde boyunca yavaş akan dalgalı parıltı + mavi-mor kenar ışığı. Önce yalnız derinlik yazılır (ColorMask 0):
// yarı saydam gövdede arka kol/bacak/pelerin içi görünüp karman çorman olmaz.
Shader "KediSovalye/Stealth"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _BaseColor ("Renk (a = saydamlık)", Color) = (0.45, 0.58, 1, 0.5)
        _Rim ("Kenar ışığı", Float) = 0.75
        _Dark ("Koyulaştırma", Float) = 0.55
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "StealthDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma vertex vertD
            #pragma fragment fragD
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct AD { float4 positionOS : POSITION; };
            float4 vertD(AD v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 fragD() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "StealthColor"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Rim;
                float _Dark;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posWS : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half lum = dot(tex, half3(0.3, 0.59, 0.11));
                half3 col = lerp(tex, lum.xxx, 0.4) * _Dark + _BaseColor.rgb * 0.12;
                float3 V = normalize(GetCameraPositionWS() - i.posWS);
                float ndv = saturate(dot(normalize(i.normalWS), V));
                float rim = pow(1.0 - ndv, 2.6) * _Rim;
                // Gövdede aşağıdan yukarı akan dalgalı parıltı bantları (sıcak hava titremesi gibi)
                float t = _Time.y;
                float wave = sin(i.posWS.y * 11.0 - t * 2.6 + sin(i.posWS.x * 7.0 + t) * 1.3 + i.posWS.z * 5.0) * 0.5 + 0.5;
                float band = smoothstep(0.82, 1.0, wave);
                col += _BaseColor.rgb * (rim * 0.7 + band * 0.18);
                float a = _BaseColor.a * (0.62 + 0.25 * wave) + rim * _BaseColor.a * 0.9;
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}
