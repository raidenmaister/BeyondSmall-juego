// Modo trailer: rayos de luz volumetricos en pantalla ("god rays").
// Desenfoque radial hacia el sol/luna de una mascara del cielo: la luz se cuela
// entre hojas, mesas y bordes, como en los juegos grandes. Lo usa ModoTrailer a traves
// de un FullScreenPassRendererFeature (antes del post-proceso, asi el bloom y el
// tonemapping tambien afectan a los rayos).
Shader "Hidden/BeyondSmall/TrailerRayosSol"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "RayosSol"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            #define MUESTRAS 56

            // xy = posicion del sol en pantalla (uv), z = intensidad (0 = apagado), w = radio del halo
            float4 _TrailerSol;
            // rgb = color de los rayos
            float4 _TrailerSolColor;
            // x = largo de los rayos (0..1), y = decaimiento por muestra, z = umbral de brillo del cielo
            float4 _TrailerRayos;

            float Ruido(float2 p)
            {
                return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715))));
            }

            // 1 donde se ve el cielo (lejos), 0 donde hay geometria delante
            float Cielo(float2 uv)
            {
                float raw = SampleSceneDepth(uv);
                float lin = Linear01Depth(raw, _ZBufferParams);
                return smoothstep(0.985, 0.999, lin);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;

                float intensidad = _TrailerSol.z;
                if (intensidad <= 0.0001) return half4(col, 1);

                float2 sol = _TrailerSol.xy;
                float aspecto = _ScreenParams.x / _ScreenParams.y;
                float2 delta = (sol - uv) * (_TrailerRayos.x / MUESTRAS);
                float2 p = uv + delta * Ruido(input.positionCS.xy);

                float caida = 1.0;
                half3 acum = 0;
                [loop]
                for (int i = 0; i < MUESTRAS; i++)
                {
                    p += delta;
                    // halo alrededor del sol: los rayos nacen ahi
                    float2 d = (p - sol) * float2(aspecto, 1.0);
                    float halo = saturate(1.0 - length(d) / _TrailerSol.w);
                    halo *= halo;
                    half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, p).rgb;
                    half brillo = max(0.0, Luminance(c) - _TrailerRayos.z);
                    acum += Cielo(p) * (halo + brillo * 0.35) * caida;
                    caida *= _TrailerRayos.y;
                }
                acum /= MUESTRAS;

                col += acum * _TrailerSolColor.rgb * intensidad;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
