// 修复玩法的器物与场景材质（URP 前向 PBR）。
// - 贴图沿用模型导出的 glTF 约定：ORM 贴图 G = 粗糙度，B = 金属度；法线为 OpenGL 方向（与 Unity 一致）。
// - 污垢：_DirtMask 的 R、G 通道记录剩余泥垢和浮尘（由 RelicDirtMask 每帧写入），按物体空间噪声做出不规则的边缘和色斑。
// - _EmissionColor 用来做碎片高亮（RelicShard 通过 MaterialPropertyBlock 设置）。
Shader "Relic/RelicLit"
{
    Properties
    {
        _BaseMap("Base Map", 2D) = "white" {}
        _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _ORMMap("ORM Map (G Roughness, B Metallic)", 2D) = "white" {}
        _Roughness("Roughness Multiplier", Range(0, 1)) = 1
        _Metallic("Metallic Multiplier", Range(0, 1)) = 1
        [Normal][NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1
        [HDR] _EmissionColor("Emission (Highlight)", Color) = (0, 0, 0, 1)

        [Header(Dirt)]
        [Toggle(_RELIC_DIRT)] _RelicDirt("Enable Dirt and Brush Ring", Float) = 0
        [NoScaleOffset] _DirtMask("Dirt Mask (RG)", 2D) = "black" {}
        _DirtVisibility("Dirt Visibility", Range(0, 1)) = 1
        [NoScaleOffset] _MudAlbedo("Mud Albedo", 2D) = "white" {}
        [Normal][NoScaleOffset] _MudNormal("Mud Normal", 2D) = "bump" {}
        [NoScaleOffset] _MudHeight("Mud Height", 2D) = "gray" {}
        [NoScaleOffset] _DustGrain("Dust Grain", 2D) = "gray" {}
        _MudTint("Mud Tint", Color) = (1, 1, 1, 1)
        _DustColor("Dust Color", Color) = (0.7882353, 0.7686275, 0.7215686, 1)
        _MudTiling("Mud Repeats Per Meter", Float) = 10
        _DustTiling("Dust Repeats Per Meter", Float) = 12.5
        _MudVisibleMin("Mud Visibility Minimum", Range(0, 1)) = 0.25
        _DustVisibleMin("Dust Visibility Minimum", Range(0, 1)) = 0.1
        [HideInInspector] _CompletionShine("Shine Axis and Height", Vector) = (0, 1, 0, 0)
        [HideInInspector] _CompletionShineStrength("Shine Strength", Float) = 0
        [HideInInspector] _BrushRing("Brush Ring Center & Radius", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BrushRingOpacity("Brush Ring Opacity", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Roughness;
            half _Metallic;
            half _BumpScale;
            half4 _EmissionColor;
            half _DirtVisibility;
            half4 _MudTint;
            half4 _DustColor;
            float _MudTiling;
            float _DustTiling;
            half _MudVisibleMin;
            half _DustVisibleMin;
            float4 _CompletionShine;
            half _CompletionShineStrength;
            float4 _BrushRing;
            half _BrushRingOpacity;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _RELIC_DIRT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_ORMMap);     SAMPLER(sampler_ORMMap);
            TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
            #if defined(_RELIC_DIRT)
            TEXTURE2D(_DirtMask);   SAMPLER(sampler_DirtMask);
            TEXTURE2D(_MudAlbedo);  SAMPLER(sampler_MudAlbedo);
            TEXTURE2D(_MudNormal);  SAMPLER(sampler_MudNormal);
            TEXTURE2D(_MudHeight);  SAMPLER(sampler_MudHeight);
            TEXTURE2D(_DustGrain);  SAMPLER(sampler_DustGrain);
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float4 tangentWS : TEXCOORD4;
                float fogFactor : TEXCOORD5;
            };

            #if defined(_RELIC_DIRT)
            half3 TriplanarWeights(float3 normalOS)
            {
                half3 weight = pow(abs(normalOS), 4.0);
                return weight / (weight.x + weight.y + weight.z);
            }

            half4 SampleTriplanar(TEXTURE2D_PARAM(tex, texSampler), float3 p, half3 weight)
            {
                return SAMPLE_TEXTURE2D(tex, texSampler, p.zy) * weight.x
                    + SAMPLE_TEXTURE2D(tex, texSampler, p.xz) * weight.y
                    + SAMPLE_TEXTURE2D(tex, texSampler, p.xy) * weight.z;
            }

            half3 SampleMudNormal(float3 p, half3 weight, float3 normalOS)
            {
                half3 nx = UnpackNormal(SAMPLE_TEXTURE2D(_MudNormal, sampler_MudNormal, p.zy));
                half3 ny = UnpackNormal(SAMPLE_TEXTURE2D(_MudNormal, sampler_MudNormal, p.xz));
                half3 nz = UnpackNormal(SAMPLE_TEXTURE2D(_MudNormal, sampler_MudNormal, p.xy));
                // Each color channel perturbs along its projection plane in object space.
                half3 slope = half3(0, nx.y, nx.x) * weight.x
                    + half3(ny.x, 0, ny.y) * weight.y
                    + half3(nz.x, nz.y, 0) * weight.z;
                slope -= normalOS * dot(normalOS, slope);
                return TransformObjectToWorldNormal(normalOS + slope * 0.5);
            }
            #endif

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = normals.normalWS;
                output.tangentWS = float4(normals.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap)) * _BaseColor;
                half4 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, uv);
                half roughness = orm.g * _Roughness;
                half metallic = orm.b * _Metallic;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);

                half3 geometricNormal = normalize(input.normalWS);
                float3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent, input.normalWS);
                half3 normalWS = normalize(TransformTangentToWorld(normalTS, tangentToWorld));
                half3 albedo = baseColor.rgb;

                #if defined(_RELIC_DIRT)
                half2 dirt = SAMPLE_TEXTURE2D(_DirtMask, sampler_DirtMask, uv).rg;
                float3 normalOS = TransformWorldToObjectNormal(geometricNormal);
                half3 weights = TriplanarWeights(normalOS);
                float3 mudPosition = input.positionOS * _MudTiling;
                half height = SampleTriplanar(TEXTURE2D_ARGS(_MudHeight, sampler_MudHeight), mudPosition, weights).r;
                half threshold = _MudVisibleMin + lerp(0.07, 0.0, height);
                half mudCover = smoothstep(threshold, threshold + 0.012, dirt.r) * _DirtVisibility;
                half edge = 1.0 - smoothstep(threshold + 0.012, threshold + 0.065, dirt.r);
                half3 earth = SampleTriplanar(TEXTURE2D_ARGS(_MudAlbedo, sampler_MudAlbedo), mudPosition, weights).rgb;
                earth = lerp(dot(earth, half3(0.2126, 0.7152, 0.0722)).xxx, earth, 0.60);
                earth *= _MudTint.rgb * (1.25 - 0.20 * edge);
                half grain = SampleTriplanar(TEXTURE2D_ARGS(_DustGrain, sampler_DustGrain),
                    input.positionOS * _DustTiling, weights).r;
                half dustFade = smoothstep(_DustVisibleMin, max(0.25, _DustVisibleMin + 0.001), dirt.g);
                half dust = saturate(dirt.g * lerp(0.35, 0.85, grain)) * dustFade
                    * _DirtVisibility * (1.0 - mudCover);
                albedo = lerp(lerp(albedo, earth, mudCover), _DustColor.rgb, dust);
                metallic *= 1.0 - saturate(mudCover + dust);
                roughness = lerp(roughness, 0.95, saturate(mudCover + dust));
                normalWS = lerp(normalWS, SampleMudNormal(mudPosition, weights, normalOS), mudCover);
                normalWS = normalize(lerp(normalWS, geometricNormal, 0.30 * dust));
                #endif

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metallic;
                surface.smoothness = 1.0 - roughness;
                surface.normalTS = normalTS;
                surface.emission = _EmissionColor.rgb;
                #if defined(_RELIC_DIRT)
                float bandDistance = abs(dot(input.positionOS, _CompletionShine.xyz) - _CompletionShine.w);
                half shine = (1.0 - smoothstep(0.006, 0.04, bandDistance)) * _CompletionShineStrength;
                surface.emission += shine * half3(0.31, 0.205, 0.10);
                #endif
                surface.occlusion = 1.0;
                surface.alpha = 1.0;

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                #if defined(_RELIC_DIRT)
                float distanceToHit = distance(input.positionWS, _BrushRing.xyz);
                float pixel = max(fwidth(distanceToHit), 1e-6);
                half ring = 1.0 - smoothstep(pixel * 0.5, pixel * 1.5, abs(distanceToHit - _BrushRing.w));
                color.rgb = lerp(color.rgb, half3(1.0, 0.871, 0.631), ring * _BrushRingOpacity);
                #endif
                color.a = 1.0;
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                return ApplyShadowClamping(positionCS);
            }

            half4 ShadowFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
