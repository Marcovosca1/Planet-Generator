// Atmosphere post-process shader for Unity URP 17 (Unity 6).
// Apply via a FullScreenPassRendererFeature on your URP renderer.
// All uniforms are set globally by AtmosphereController each frame.
Shader "Custom/Atmosphere"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "AtmospherePass"
            ZTest Always ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex   Vert
            #pragma fragment Frag

            // Core.hlsl must come first — it defines TEXTURE2D_X and all other
            // platform macros that DeclareDepthTexture.hlsl depends on.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Provides: SampleSceneDepth(uv)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // ── Full-screen blit setup (replaces Blit.hlsl to avoid TEXTURE2D_X ordering issues) ──
            // FullScreenPassRendererFeature passes the colour buffer as _BlitTexture.
            TEXTURE2D(_BlitTexture);
            float4 _BlitTexture_TexelSize;
            // _BlitScaleBias is set by the Blitter; xy = scale, zw = offset.
            float4 _BlitScaleBias;

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings
            {
                float4 positionCS : SV_Position;
                float2 texcoord   : TEXCOORD0;
            };

            // Draws a procedural full-screen triangle without a mesh.
            // GetFullScreenTriangleVertexPosition / TexCoord are in Core.hlsl / Common.hlsl.
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                float2 uv    = GetFullScreenTriangleTexCoord(input.vertexID);
                o.texcoord   = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                return o;
            }

            // ── Global uniforms (pushed by AtmosphereController) ─────────────
            float3 _PlanetCentre;
            float  _AtmosphereRadius;
            float  _PlanetRadius;
            float3 _DirToSun;
            float  _SunIntensity;
            float3 _ScatteringCoefficients;     // Rayleigh per-channel
            float3 _MieScatteringCoefficients;  // Mie (white / greyscale)
            float  _MieG;                       // Henyey-Greenstein anisotropy
            float  _DensityFalloff;
            int    _NumInScatterPoints;
            int    _NumOpticalDepthPoints;

            // ── Ray–sphere intersection ──────────────────────────────────────
            // Returns (distanceToSphere, distanceThroughSphere).
            // x = 1e10 means no hit.
            float2 RaySphere(float3 centre, float radius, float3 origin, float3 dir)
            {
                float3 oc  = origin - centre;
                float  b   = dot(oc, dir);
                float  c   = dot(oc, oc) - radius * radius;
                float  h   = b * b - c;
                if (h < 0) return float2(1e10, 0);
                float s    = sqrt(h);
                float near = max(0, -b - s);
                float far  = -b + s;
                if (far < 0) return float2(1e10, 0);
                return float2(near, far - near);
            }

            // ── Atmosphere density at a world-space point ────────────────────
            // Exponential falloff from surface → top of atmosphere.
            float DensityAtPoint(float3 p)
            {
                float h01 = saturate(
                    (length(p - _PlanetCentre) - _PlanetRadius)
                    / (_AtmosphereRadius - _PlanetRadius));
                return exp(-h01 * _DensityFalloff) * (1.0 - h01);
            }

            // ── Numerical optical depth integral along a ray ─────────────────
            float OpticalDepth(float3 origin, float3 dir, float len)
            {
                int   n    = max(2, _NumOpticalDepthPoints);
                float step = len / (n - 1);
                float od   = 0;
                [loop] for (int i = 0; i < n; i++)
                    od += DensityAtPoint(origin + dir * (i * step)) * step;
                return od;
            }

            // ── Phase functions ──────────────────────────────────────────────
            // Rayleigh: symmetric dipole lobe
            float RayleighPhase(float cosTheta)
            {
                return 0.75 * (1.0 + cosTheta * cosTheta);
            }

            // Mie: Henyey-Greenstein — g=0 isotropic, g→1 forward-scattering halo
            float MiePhase(float g, float cosTheta)
            {
                float g2 = g * g;
                float d  = 1.0 + g2 - 2.0 * g * cosTheta;
                return (1.0 - g2) / (FOUR_PI * pow(max(abs(d), 1e-5), 1.5));
            }

            // ── Fragment ─────────────────────────────────────────────────────
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv        = input.texcoord;
                half4  sceneCol  = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv);

                // ── Reconstruct view ray direction ───────────────────────────
                // We need a consistent world-space ray direction that is
                // independent of the scene depth, so we unproject from NDC.
                float4 ndcPos = float4(uv * 2.0 - 1.0, 0.5, 1.0);
                // DX/Metal have UV origin at the top; flip Y for correct NDC.
                #if UNITY_UV_STARTS_AT_TOP
                    ndcPos.y = -ndcPos.y;
                #endif
                float4 worldP4 = mul(UNITY_MATRIX_I_VP, ndcPos);
                float3 camPos  = _WorldSpaceCameraPos;
                float3 rayDir  = normalize(worldP4.xyz / worldP4.w - camPos);

                // ── Reconstruct scene distance from depth texture ─────────────
                float rawDepth     = SampleSceneDepth(uv);
                float sceneDistance;
                #if defined(UNITY_REVERSED_Z)
                    // Reversed-Z: depth=0 is the far plane (skybox)
                    if (rawDepth < 1e-7)
                        sceneDistance = 1e10;
                    else
                        sceneDistance = length(
                            ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP) - camPos);
                #else
                    // Standard Z: depth=1 is the far plane (skybox)
                    if (rawDepth > 1.0 - 1e-7)
                        sceneDistance = 1e10;
                    else
                        sceneDistance = length(
                            ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP) - camPos);
                #endif

                // ── Atmosphere intersection ──────────────────────────────────
                float2 atmoHit      = RaySphere(_PlanetCentre, _AtmosphereRadius, camPos, rayDir);
                float  dstToAtmo    = atmoHit.x;
                float  dstThrough   = min(atmoHit.y, sceneDistance - dstToAtmo);

                if (dstThrough <= 0.0)
                    return sceneCol;

                // ── In-scatter integration ───────────────────────────────────
                int    n        = max(2, _NumInScatterPoints);
                float  stepSize = dstThrough / (n - 1);
                float3 startP   = camPos + rayDir * dstToAtmo;

                float cosTheta  = dot(rayDir, _DirToSun);
                float rPhase    = RayleighPhase(cosTheta);
                float mPhase    = MiePhase(_MieG, cosTheta);

                float3 betaRM   = _ScatteringCoefficients + _MieScatteringCoefficients;
                float3 inScatter     = 0;
                float  viewOptDepth  = 0;  // accumulated incrementally for efficiency

                [loop] for (int i = 0; i < n; i++)
                {
                    float3 samplePt = startP + rayDir * (i * stepSize);
                    float  density  = DensityAtPoint(samplePt);

                    // Shadow-ray optical depth toward the sun
                    float2 sunHit  = RaySphere(_PlanetCentre, _AtmosphereRadius, samplePt, _DirToSun);
                    float  sunOD   = OpticalDepth(samplePt, _DirToSun, sunHit.y);

                    // Transmittance = how much light reaches + exits this point
                    float3 transmit = exp(-(sunOD + viewOptDepth) * betaRM);

                    inScatter += density * transmit
                        * (_ScatteringCoefficients * rPhase + _MieScatteringCoefficients * mPhase)
                        * stepSize;

                    // Accumulate view-ray optical depth for the next sample
                    viewOptDepth += density * stepSize;
                }

                // Transmittance of the original scene colour through the atmosphere
                float3 sceneTrans  = exp(-viewOptDepth * betaRM);
                float3 finalColor  = sceneCol.rgb * sceneTrans + inScatter * _SunIntensity;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
