#ifndef EMS_DEPTH_OCCLUSION_INCLUDED
#define EMS_DEPTH_OCCLUSION_INCLUDED
#include "../ThirdParty/UnityAROcclusion/OcclusionComputation.hlsl"

int _EMSDepthReady;
int _EMSDepthSamples;
float4x4 _EMSWorldToDepthTracking;

float EMSDepthVisibility(float3 positionWS, uint eye)
{
#if defined(XR_HARD_OCCLUSION) || defined(XR_SOFT_OCCLUSION)
    if (_EMSDepthReady == 0 || _IsOcclusionOn == 0 || eye > 1) return 1;
    float4 tracking = mul(_EMSWorldToDepthTracking, float4(positionWS, 1));
    float4 projected = mul(_EnvironmentDepthProjectionMatrices[eye], tracking);
    if (!all(isfinite(projected)) || projected.w <= 0.0001) return 1;
    float2 uv = projected.xy / projected.w * 0.5 + 0.5;
    if (any(uv < 0) || any(uv > 1)) return 1;
    float sceneDepth = LinearizeDepth(projected.z / projected.w);
    float raw = SAMPLE_TEXTURE2D_ARRAY(_EnvironmentDepthTexture, sampler_EnvironmentDepthTexture, uv, eye).r;
    if (!isfinite(raw) || raw <= 0 || !isfinite(sceneDepth) || sceneDepth <= 0) return 1;
#ifndef XR_LINEAR_DEPTH
    // The far sentinel and holes must not erase the virtual patient.
    if (raw >= 1) return 1;
    float environmentDepth = LinearizeDepth(ConvertDepthToSymmetricRange(raw));
#else
    float environmentDepth = raw;
#endif
    if (!isfinite(environmentDepth) || environmentDepth <= 0) return 1;
#ifdef XR_SOFT_OCCLUSION
    float4 sample = SamplePreprocessedEnvironmentDepth(uv, eye);
    if (!all(isfinite(sample))) return GetHardPixelVisibility(environmentDepth, sceneDepth);
    // Unity's flat-neighborhood encoding intentionally has z=w=0.
    // Stabilize the interpolation denominator without changing min/max depths.
    sample.w = max(sample.w, 0.000001);
    float visibility = GetSoftPixelVisibility(sample, sceneDepth);
    return isfinite(visibility) ? saturate(visibility) : GetHardPixelVisibility(environmentDepth, sceneDepth);
#else
    return GetHardPixelVisibility(environmentDepth, sceneDepth);
#endif
#else
    return 1;
#endif
}

// Coverage rather than translucent depth-writing surfaces: hidden samples write
// neither color nor Z. Covered samples retain alpha=1 for passthrough compositing.
// Without MSAA this deliberately falls back to a hard silhouette.
uint EMSDepthCoverage(float visibility)
{
    if (visibility >= 0.9999) return 0xffffffffu;
    uint samples = _EMSDepthSamples == 8 ? 8 : (_EMSDepthSamples == 4 ? 4 : (_EMSDepthSamples == 2 ? 2 : 1));
    if (samples == 1) return visibility >= 0.5 ? 0xffffffffu : 0u;
    uint count = (uint)floor(saturate(visibility) * samples + 0.5);
    if (samples == 4 && count == 2) return 5;
    if (samples == 4 && count == 3) return 7;
    return (1u << count) - 1u;
}
#endif
