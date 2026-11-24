# Unity AR occlusion sample

`OcclusionComputation.hlsl` is copied unchanged from Unity Technologies' AR Foundation samples at commit `16489599d11baf15548b1d8b632bc455c65e07ca` (retrieved 2026-11-09).

Source: https://github.com/Unity-Technologies/arfoundation-samples/blob/16489599d11baf15548b1d8b632bc455c65e07ca/Assets/Shaders/Occlusion/OcclusionComputation.hlsl

License: included `LICENSE.md`, Unity Companion License, copyright Unity Technologies ApS. Used in this Unity project.

EMSDepthOcclusion.hlsl wraps the sample's visibility functions with tracking-space conversion, bounds/validity guards and flat-region division protection. It does not use the sample's unguarded SetOcclusion_float function. AR Foundation 6.6.2 supplies stereo projection, depth textures and soft preprocessing. Meta OpenXR 2.7 supplies runtime depth; hand removal is disabled. Depth is a visual estimate, not contact recognition or clinical evidence.
