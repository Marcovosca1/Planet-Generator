// Volumetric cloud shader for Unity URP 17 (Unity 6).
// Apply via a FullScreenPassRendererFeature set to run BEFORE the Atmosphere feature.
// All uniforms are pushed globally by CloudController each frame.
Shader "Custom/Clouds"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "CloudsPass"
            ZTest Always ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma vertex   Vert
            #pragma fragment Frag

            // Core.hlsl first — defines all platform macros before anything else uses them.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // ── Full-screen blit setup (mirrors Atmosphere.shader) ───────────
            TEXTURE2D(_BlitTexture);
            float4 _BlitTexture_TexelSize;
            float4 _BlitScaleBias;

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings
            {
                float4 positionCS : SV_Position;
                float2 texcoord   : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                float2 uv    = GetFullScreenTriangleTexCoord(input.vertexID);
                o.texcoord   = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                return o;
            }

            // ── 3D noise texture ──────────────────────────────────────────────
            TEXTURE3D(_CloudNoise);
            SAMPLER(sampler_CloudNoise);

            // ── Global uniforms (set by CloudController) ─────────────────────
            float3 _PlanetCentre;
            float  _PlanetRadius;
            float3 _DirToSun;

            float  _CloudInnerRadius;
            float  _CloudOuterRadius;
            float  _CloudDensityThreshold;
            float  _CloudDensityMultiplier;
            float  _CloudLightAbsorption;
            float  _CloudLightAbsorptionSun;
            float  _CloudDarknessThreshold;
            float4 _CloudTint;
            float  _CloudNoiseScale;
            float3 _CloudOffset;
            float  _CloudSpeed;
            int    _NumCloudMarchPoints;
            int    _NumCloudLightPoints;

            // ── Ray–sphere intersection ───────────────────────────────────────
            float2 RaySphere(float3 centre, float radius, float3 origin, float3 dir)
            {
                float3 oc  = origin - centre;
                float  b   = dot(oc, dir);
                float  c   = dot(oc, oc) - radius * radius;
                float  h   = b * b - c;
                if (h < 0) return float2(1e10, 0);
                float  s   = sqrt(h);
                float near = max(0, -b - s);
                float far  = -b + s;
                if (far < 0) return float2(1e10, 0);
                return float2(near, far - near);
            }

            // ── Cloud density at a world-space point ──────────────────────────
            // Returns 0 outside the shell, ramps up with height gradient inside.
            float SampleCloudDensity(float3 pos)
            {
                float dist = length(pos - _PlanetCentre);
                float h = saturate(
                    (dist - _CloudInnerRadius) / (_CloudOuterRadius - _CloudInnerRadius));

                // Bell-curve height gradient: dense in the middle, thin at top/base
                float heightGrad = 4.0 * h * (1.0 - h);
                if (heightGrad < 0.005) return 0;

                // Three-octave noise from one texture sampled at different scales.
                // Offsetting each octave's UVW prevents them looking identical.
                float3 uvw = pos * _CloudNoiseScale
                           + _CloudOffset
                           + float3(1.0, 0.3, 0.7) * _Time.y * _CloudSpeed;

                float noise =
                    SAMPLE_TEXTURE3D(_CloudNoise, sampler_CloudNoise, uvw         ).r * 0.50
                  + SAMPLE_TEXTURE3D(_CloudNoise, sampler_CloudNoise, uvw * 2.0 + float3(0.37, 0.11, 0.59)).r * 0.30
                  + SAMPLE_TEXTURE3D(_CloudNoise, sampler_CloudNoise, uvw * 4.0 + float3(0.71, 0.45, 0.23)).r * 0.20;

                noise *= heightGrad;

                return max(0, noise - _CloudDensityThreshold) * _CloudDensityMultiplier;
            }

            // ── Light march toward the sun ─────────────────────────────────────
            // Returns a brightness in [darknessThreshold, 1] — 1 means fully lit.
            float LightMarch(float3 pos)
            {
                float2 sunHit   = RaySphere(_PlanetCentre, _CloudOuterRadius, pos, _DirToSun);
                int    n        = max(2, _NumCloudLightPoints);
                float  stepSize = sunHit.y / n;

                float totalDensity = 0;
                [loop] for (int i = 0; i < n; i++)
                    totalDensity += SampleCloudDensity(pos + _DirToSun * (i + 0.5) * stepSize) * stepSize;

                float transmittance = exp(-totalDensity * _CloudLightAbsorptionSun);
                return _CloudDarknessThreshold + transmittance * (1.0 - _CloudDarknessThreshold);
            }

            // ── Fragment ──────────────────────────────────────────────────────
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv       = input.texcoord;
                half4  sceneCol = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv);

                // ── Reconstruct view ray ──────────────────────────────────────
                float4 ndcPos  = float4(uv * 2.0 - 1.0, 0.5, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                    ndcPos.y = -ndcPos.y;
                #endif
                float4 worldP4 = mul(UNITY_MATRIX_I_VP, ndcPos);
                float3 camPos  = _WorldSpaceCameraPos;
                float3 rayDir  = normalize(worldP4.xyz / worldP4.w - camPos);

                // ── Scene distance from depth ─────────────────────────────────
                float rawDepth = SampleSceneDepth(uv);
                float sceneDistance;
                #if defined(UNITY_REVERSED_Z)
                    sceneDistance = rawDepth < 1e-7 ? 1e10
                        : length(ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP) - camPos);
                #else
                    sceneDistance = rawDepth > 1.0 - 1e-7 ? 1e10
                        : length(ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP) - camPos);
                #endif

                // ── Cloud shell intersection ──────────────────────────────────
                float2 outerHit = RaySphere(_PlanetCentre, _CloudOuterRadius, camPos, rayDir);
                float2 innerHit = RaySphere(_PlanetCentre, _CloudInnerRadius, camPos, rayDir);

                // No outer sphere hit — nothing to render
                if (outerHit.x > 1e9) return sceneCol;

                // Entry into the cloud shell
                float dstToEntry = outerHit.x;
                // Exit: whichever comes first — inner sphere, outer sphere far side, or scene surface
                float dstToExit  = min(min(outerHit.x + outerHit.y, innerHit.x), sceneDistance);
                float dstThrough = dstToExit - dstToEntry;

                if (dstThrough <= 0.0) return sceneCol;

                // ── View-ray march ────────────────────────────────────────────
                int    n        = max(2, _NumCloudMarchPoints);
                float  stepSize = dstThrough / n;
                float3 startPos = camPos + rayDir * dstToEntry;

                float3 cloudColor    = 0;
                float  transmittance = 1.0;

                [loop] for (int i = 0; i < n; i++)
                {
                    float3 samplePos = startPos + rayDir * (i + 0.5) * stepSize;
                    float  density   = SampleCloudDensity(samplePos) * stepSize;

                    if (density > 0.0)
                    {
                        float lightT  = LightMarch(samplePos);
                        cloudColor   += density * transmittance * lightT * _CloudTint.rgb;
                        transmittance *= exp(-density * _CloudLightAbsorption);

                        // Early exit once cloud is nearly opaque
                        if (transmittance < 0.01) break;
                    }
                }

                // Blend: darken scene behind clouds, add cloud inscatter
                float3 finalColor = sceneCol.rgb * transmittance + cloudColor;
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
