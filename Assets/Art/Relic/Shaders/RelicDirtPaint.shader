// RelicDirtMask 用的遮罩绘制，不直接给材质用。
// Pass 0 Init：按 UV 读取初始贴图，写 R 泥垢、G 浮尘、B 模型表面。
// Pass 1 Paint：按 UV 展开模型，离刷子轨迹（_BrushStart → _BrushEnd 的胶囊）越近减去越多污垢，背对刷子的面不减。
// Pass 2 Dilate：全屏，把表面像素的值向外扩 2 像素到空白处，避免 UV 接缝处采样到空白值出现细线。
Shader "Hidden/Relic/DirtPaint"
{
    Properties
    {
        [NoScaleOffset] _InitialDirt("Initial Dirt", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float4 _BrushStart;
        float4 _BrushEnd;
        float4 _BrushDir;
        float4 _BrushParams; // x = 半径，y = 满力占比，z = 泥垢去除量，w = 浮尘去除量
        TEXTURE2D(_InitialDirt); SAMPLER(sampler_InitialDirt);
        TEXTURE2D(_MaskTex);

        struct UvAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct UvVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
        };

        // 把顶点放到它在 UV 里的位置上，画进遮罩的对应像素
        UvVaryings UvVert(UvAttributes input)
        {
            UvVaryings output;
            float2 position = input.uv * 2.0 - 1.0;
        #if UNITY_UV_STARTS_AT_TOP
            position.y = -position.y;
        #endif
            output.positionCS = float4(position, 0.5, 1.0);
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.uv = input.uv;
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Init"
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex UvVert
            #pragma fragment InitFrag

            float4 InitFrag(UvVaryings input) : SV_Target
            {
                float2 dirt = SAMPLE_TEXTURE2D(_InitialDirt, sampler_InitialDirt, input.uv).rg;
                return float4(dirt, 1, 0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Paint"
            ColorMask RG
            Blend One One
            BlendOp RevSub

            HLSLPROGRAM
            #pragma vertex UvVert
            #pragma fragment PaintFrag

            float4 PaintFrag(UvVaryings input) : SV_Target
            {
                float3 a = _BrushStart.xyz;
                float3 ab = _BrushEnd.xyz - a;
                float t = saturate(dot(input.positionWS - a, ab) / max(dot(ab, ab), 1e-8));
                float distanceToStroke = distance(input.positionWS, a + ab * t);

                float radius = _BrushParams.x;
                float falloff = 1.0 - smoothstep(radius * _BrushParams.y, radius, distanceToStroke);
                float facing = saturate(dot(normalize(input.normalWS), -_BrushDir.xyz) * 4.0);
                return float4(saturate(_BrushParams.zw * falloff * facing), 0, 0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Dilate"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FullscreenVert
            #pragma fragment DilateFrag

            float4 FullscreenVert(uint id : SV_VertexID) : SV_POSITION
            {
                float2 uv = float2((id << 1) & 2, id & 2);
                return float4(uv * 2.0 - 1.0, 0.5, 1.0);
            }

            float4 DilateFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                int2 pixel = int2(positionCS.xy);
                float4 center = LOAD_TEXTURE2D(_MaskTex, pixel);
                if (center.b > 0.5) return center;

                uint width, height;
                _MaskTex.GetDimensions(width, height);
                float2 sum = 0;
                float count = 0;
                for (int y = -2; y <= 2; y++)
                {
                    for (int x = -2; x <= 2; x++)
                    {
                        int2 adjacent = pixel + int2(x, y);
                        if (any(adjacent < 0) || any(adjacent >= int2(width, height))) continue;

                        float4 neighbor = LOAD_TEXTURE2D(_MaskTex, adjacent);
                        if (neighbor.b > 0.5)
                        {
                            sum += neighbor.rg;
                            count += 1;
                        }
                    }
                }
                return count > 0 ? float4(sum / count, 0, 0) : center;
            }
            ENDHLSL
        }
    }
}
