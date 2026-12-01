// Kahraman siluet (X-ışını): URP "HeroXRay" Render Objects özelliğinin üzerine yazdığı materyal.
// Derinlik testi özellikte "Greater" ayarlanır: sadece bir şeyin ARKASINDA kalan parçalar çizilir.
// Köşe noktaları görüş uzayında kameraya doğru _Push metre kaydırılır: kahramanın hemen önündeki
// ince şeyler (zemin kabartması, çimen, yatarken toprak) siluet çıkarmaz, sadece gerçek engeller (ağaç, duvar, ejder).
Shader "KediSovalye/HeroXRay"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 0.78, 0.32, 0.8)
        _Push ("Kameraya kaydırma (m)", Float) = 0.6
        _Rim ("Kenar parlaklığı", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        // Geçiş 0 (HeroMask): kahramanın GÖRÜNEN pikselleri şablon (stencil) bit 64 ile işaretlenir, renk yazılmaz.
        Pass
        {
            Name "HeroMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Cull Back
            Stencil { Ref 64 WriteMask 64 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vertM
            #pragma fragment fragM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct AttributesM { float4 positionOS : POSITION; };
            float4 vertM(AttributesM v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 fragM() : SV_Target { return 0; }
            ENDHLSL
        }

        // Geçiş 1 (HeroXRay): siluet sadece işaretli OLMAYAN yerde → kahraman kendi kolunun/kılıcının arkasında sarı leke çıkarmaz.
        Pass
        {
            Name "HeroXRay"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            Stencil { Ref 64 ReadMask 64 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Push;
                float _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalVS : TEXCOORD0; float3 viewDirVS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 posVS = TransformWorldToView(posWS);
                posVS.z += _Push;   // görüş uzayında kamera -Z'ye bakar: +z kameraya yaklaştırır
                o.positionCS = TransformWViewToHClip(posVS);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normalOS));
                o.viewDirVS = normalize(-posVS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Kenarlar daha parlak (siluet okunaklı), içi yarı saydam
                float ndv = saturate(dot(normalize(i.normalVS), normalize(i.viewDirVS)));
                float rim = pow(1.0 - ndv, 2.0) * _Rim;
                half4 c = _BaseColor;
                c.rgb *= 0.75 + rim;
                c.a = saturate(_BaseColor.a * (0.45 + rim));
                return c;
            }
            ENDHLSL
        }
    }
}
