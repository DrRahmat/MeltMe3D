Shader "MeltMe/WetTrailURP"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.72, 0.9, 1.0, 0.42)
        _HighlightColor ("Specular Highlight", Color) = (1.0, 1.0, 1.0, 0.85)
        _Fade ("Fade Alpha", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-10"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WetTrail"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HighlightColor;
                half _Fade;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = vpi.positionCS;
                o.positionWS = vpi.positionWS;
                o.uv = input.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 centered = i.uv * 2.0 - 1.0;
                float dist = length(centered);
                float puddle = smoothstep(1.0, 0.55, dist);
                float meniscus = smoothstep(0.95, 0.72, dist) - smoothstep(0.72, 0.45, dist);

                Light mainLight = GetMainLight();
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 N = float3(0, 1, 0);
                float3 H = normalize(normalize(mainLight.direction) + V);
                float spec = pow(saturate(dot(N, H)), 96.0);

                half3 col = _BaseColor.rgb + meniscus * 0.25 + _HighlightColor.rgb * spec * _HighlightColor.a;
                half alpha = puddle * _BaseColor.a * _Fade;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
