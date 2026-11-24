# Quest 0.8.0 implementation references

Checked 2026-11-09. These references informed original application code and UI geometry; no new human mesh, commercial artwork, Apple fonts/icons or diagnostic audio was downloaded for this version.

- [Unity XR Ray Interactor 3.6](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.6/manual/xr-ray-interactor.html): tracked rays and UI input. Panel pose manipulation is the application's explicit grip interaction, not an XR Grab Interactable implementation.
- [Unity Meta OpenXR 2.7 Session](https://docs.unity3d.com/Packages/com.unity.xr.meta-openxr@2.7/manual/features/session.html): saved Space Setup model and scene-capture lifecycle.
- [Meta OpenXR meshing](https://docs.unity3d.com/Packages/com.unity.xr.meta-openxr@2.7/manual/features/meshing.html) and [bounding boxes](https://docs.unity3d.com/Packages/com.unity.xr.meta-openxr@2.7/manual/features/bounding-boxes.html): mesh/furniture context. Saved geometry does not guarantee current room clearance.
- [Unity custom stereo shaders](https://docs.unity.com/en-us/engine/6000.0/manual/xr/graphics/stereo-rendering/single-pass-instancing): custom shader stereo setup. Installed URP 17.6 Lit.shader informed additional-light variants.
- [Apple spatial layout](https://developer.apple.com/design/human-interface-guidelines/spatial-layout) and [materials](https://developer.apple.com/design/human-interface-guidelines/materials): aesthetic and legibility references. The interface is original uGUI, without native Apple glass behavior.

Existing patient provenance is in `Models/TeamPatient/ASSET-SOURCES.md`. Existing audio provenance is in `Resources/Audio/Provenance.json`; font licenses accompany the font resources. CC0 texture/morph sources do not establish the rights to all teammate-supplied model geometry.

The revised penlight is a rendered visual cue. Its brightness, eye-target tolerance and shortened interaction are prototype parameters, not calibrated optics, pupil physiology or validated technique. Clinical review remains pending.
