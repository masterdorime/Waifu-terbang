Shader "Sora/VolumetricBeam"
{
    Properties
    {
        [MainTexture] _MainTex ("Noise", 2D) = "white" {}
        _Color ("Color", Color) = (1,0.8,0.55,1)
        _Intensity ("Intensity", Range(0,4)) = 0.7
        _Tiling ("Tiling", Vector) = (2,2,0,0)
        _Scroll ("Scroll", Vector) = (0.02,-0.06,0,0)
        _DepthFade ("Depth Fade", Range(0.1,12)) = 3
        _EdgePower ("Edge Power", Range(0.5,6)) = 2.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Beam"
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Intensity;
                float4 _Tiling;
                float4 _Scroll;
                float _DepthFade;
                float _EdgePower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions =
                    GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.screenPos = ComputeScreenPos(positions.positionCS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV),
                    _ZBufferParams);
                float fragEye = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                float depthFade = saturate((sceneEye - fragEye) / _DepthFade);

                float2 uv = input.uv;
                float edgeX = pow(saturate(1.0 - abs(uv.x * 2.0 - 1.0)), _EdgePower);
                float edgeY = pow(saturate(1.0 - abs(uv.y * 2.0 - 1.0)), _EdgePower * 0.6);
                float noise = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,
                    uv * _Tiling.xy + _Time.y * _Scroll.xy).r;
                float grain = lerp(0.55, 1.0, noise);

                half alpha = saturate(edgeX * edgeY * grain * _Intensity * depthFade);
                return half4(_Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
