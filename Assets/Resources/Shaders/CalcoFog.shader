// Niebla de guerra a pantalla completa. Reconstruye con la profundidad el punto del mundo que hay en cada pixel y
// lo oscurece segun la textura de visibilidad (una celda de la cueva = un texel). Lo que tiene un sortingOrder
// mayor que el de la niebla (Tika, criaturas a la vista, avisos y haces) queda por encima.
Shader "Hidden/CalcoFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_FogTex);
            SAMPLER(sampler_FogTex);
            float4 _FogArea; // xy = esquina (x, z) del area cubierta; zw = 1 / tamano en metros

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                // El cuadrado cubre toda la pantalla, sin importar donde este el objeto.
                Varyings output;
                output.positionCS = float4(input.uv * 2.0 - 1.0, 0.5, 1.0);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = input.positionCS.xy / _ScaledScreenParams.xy;

            #if UNITY_REVERSED_Z
                float depth = SampleSceneDepth(screenUV);
            #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(screenUV));
            #endif

                float3 world = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float2 uv = (world.xz - _FogArea.xy) * _FogArea.zw;
                float fog = SAMPLE_TEXTURE2D(_FogTex, sampler_FogTex, uv).a;

                // Fuera del area (fondo) es oscuridad total.
                if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) fog = 1;

                // Escalones, a juego con el resto del arte pixelado.
                fog = floor(fog * 8.0 + 0.5) / 8.0;
                return float4(0.006, 0.004, 0.016, fog);
            }
            ENDHLSL
        }
    }
}
