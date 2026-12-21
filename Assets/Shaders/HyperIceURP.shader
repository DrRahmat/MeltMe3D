Shader "MeltMe/HyperIceURP"
{
    Properties
    {
        [MainColor] _IceTint ("Ice Tint", Color) = (0.78, 0.94, 1.0, 0.58)
        _DeepColor ("Deep Absorption Color", Color) = (0.18, 0.56, 0.82, 1.0)
        _RimColor ("Fresnel Rim Color", Color) = (0.92, 0.98, 1.0, 1.0)
        _HeatGlowColor ("Heat Melt Glow Color", Color) = (1.0, 0.45, 0.15, 1.0)
        _FrostAmount ("Frost Coverage", Range(0, 1)) = 0.25
        _HeatIntensity ("Heat Intensity", Range(0, 1)) = 0.0
        _Smoothness ("Surface Smoothness", Range(0, 1)) = 0.95
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 2.8
        _RefractionStrength ("Refraction Distortion", Range(0, 0.15)) = 0.035
        _BubbleScale ("Internal Bubble Scale", Range(1, 25)) = 9.0
        _BubbleDensity ("Internal Bubble Density", Range(0, 1)) = 0.42
        _BumpStrength ("Condensation Ripple Strength", Range(0, 1)) = 0.18
        _CrackAmount ("Impact Crack Amount", Range(0, 1)) = 0.0
        _MeltProgress ("Melt Progress", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                float2 uv         : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _IceTint;
                half4 _DeepColor;
                half4 _RimColor;
                half4 _HeatGlowColor;
                half _FrostAmount;
                half _HeatIntensity;
                half _Smoothness;
                half _FresnelPower;
                half _RefractionStrength;
                half _BubbleScale;
                half _BubbleDensity;
                half _BumpStrength;
                half _CrackAmount;
                half _MeltProgress;
            CBUFFER_END

            // Lightweight procedural hash for internal air bubbles & condensation micro-ripples
            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float bubbleField(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float h = hash31(i);
                float3 center = float3(
                    frac(h * 13.7),
                    frac(h * 29.3),
                    frac(h * 47.1)
                ) * 0.6 + 0.2;
                float d = length(f - center);
                float radius = lerp(0.06, 0.22, frac(h * 71.9));
                float activeMask = step(1.0 - _BubbleDensity, h);
                return smoothstep(radius, radius * 0.25, d) * activeMask;
            }

            float condensationRipple(float3 posWS, float time)
            {
                float wave1 = sin(posWS.y * 28.0 - time * 1.4 + sin(posWS.x * 19.0) * 1.2);
                float wave2 = cos(posWS.z * 24.0 + time * 0.9 + posWS.y * 11.0);
                return (wave1 * 0.5 + wave2 * 0.5) * _BumpStrength * (0.4 + _MeltProgress * 0.6);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posOS = input.positionOS.xyz;

                // Subtle organic rounding & downward slump as the cube melts
                float topWeight = saturate(posOS.y + 0.5);
                float meltRound = _MeltProgress * 0.14;
                float3 dir = normalize(posOS + 0.0001);
                posOS = lerp(posOS, dir * 0.54, meltRound * (0.45 + 0.55 * topWeight));

                VertexPositionInputs vpi = GetVertexPositionInputs(posOS);
                VertexNormalInputs vni = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.normalWS = normalize(vni.normalWS);
                output.positionOS = posOS;
                output.screenPos = ComputeScreenPos(vpi.positionCS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Perturb normal slightly with condensation/melt ripples
                float ripple = condensationRipple(input.positionWS, _Time.y);
                N = normalize(N + float3(ripple * 0.12, ripple * 0.06, -ripple * 0.12));

                float NdotV = saturate(dot(N, V));
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // Screen-space refraction using URP opaque texture (enable Opaque Texture in URP Asset!)
                float2 screenUV = input.screenPos.xy / max(input.screenPos.w, 0.0001);
                float2 refrOffset = N.xy * _RefractionStrength * (0.35 + (1.0 - NdotV) * 0.65);
                half3 sceneColor = SampleSceneColor(saturate(screenUV + refrOffset));

                // Internal trapped air bubbles (two depth layers along view ray for parallax)
                float3 rayDir = -V;
                float b1 = bubbleField((input.positionOS + rayDir * 0.08) * _BubbleScale);
                float b2 = bubbleField((input.positionOS + rayDir * 0.22) * (_BubbleScale * 0.65) + 4.3);
                half bubbles = saturate(b1 * 0.75 + b2 * 0.55);

                // Thickness-based Beer-Lambert absorption
                half thickness = saturate(1.0 - NdotV * 0.65);
                half3 absorbed = lerp(_IceTint.rgb, _DeepColor.rgb, thickness * 0.55);
                half3 refracted = sceneColor * lerp(half3(1, 1, 1), absorbed, 0.55);

                // Main directional light + Blinn-Phong specular highlight + subsurface glow
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float NdotL = saturate(dot(N, L));
                float specPower = lerp(24.0, 220.0, _Smoothness);
                float spec = pow(saturate(dot(N, H)), specPower) * mainLight.shadowAttenuation;

                // Subtle back-lit subsurface scattering
                float backLight = pow(saturate(dot(-L, V)), 3.0) * 0.45;
                half3 sss = _DeepColor.rgb * backLight * mainLight.color;

                // Subtle internal crack glints during heavy melting or impacts
                float crackPattern = abs(sin(input.positionOS.x * 26.0 + input.positionOS.y * 19.0) * cos(input.positionOS.z * 23.0 - input.positionOS.x * 14.0));
                half crackLine = smoothstep(0.92, 0.99, crackPattern) * saturate(_CrackAmount + _MeltProgress * 0.35);

                // Frosty edge tint & heat warning glow
                half frostEdge = smoothstep(0.35, 0.85, fresnel) * _FrostAmount;
                half3 col = refracted;
                col = lerp(col, _IceTint.rgb, 0.28 + thickness * 0.22);
                col += bubbles * half3(0.92, 0.98, 1.0) * 0.55;
                col += crackLine * half3(0.95, 0.99, 1.0) * 0.85;
                col += sss;
                col += mainLight.color * spec * (0.9 + _Smoothness * 0.7);
                col = lerp(col, _RimColor.rgb, saturate(fresnel * 0.85 + frostEdge * 0.5));
                col += _HeatGlowColor.rgb * (_HeatIntensity * fresnel * 0.95);

                // Alpha stays crisp on edges and translucent in the center
                half alpha = saturate(_IceTint.a + fresnel * 0.38 + bubbles * 0.2 + frostEdge * 0.22);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
