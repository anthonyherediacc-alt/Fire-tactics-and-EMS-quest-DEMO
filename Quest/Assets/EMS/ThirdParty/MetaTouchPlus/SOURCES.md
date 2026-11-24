# Meta Quest Touch Plus controller assets

Author: Meta Platforms, Inc. and affiliates. Source: Meta XR Core SDK 207.0.1, public Unity registry package `com.meta.xr.sdk.core`, retrieved 2026-11-09.

- Registry: https://packages.unity.com/com.meta.xr.sdk.core
- Archive: https://download.packages.unity.com/com.meta.xr.sdk.core/-/com.meta.xr.sdk.core-207.0.1.tgz
- Upstream archive SHA-1: d4cd875f54ee95c30df66cf9716914e219f77272
- License: accompanying LICENSE.md and https://developers.meta.com/horizon/licenses/oculussdk/

Subset copied unchanged: left/right FBX files and their importer metadata, authored Animator controllers, left/right base-color textures. Source paths are `Meshes/MetaQuestTouchPlus` and `Textures/MetaQuestTouchPlus`. These are Meta's assets, not original EMS models. No native OVR runtime or second XR rig was imported.

EMS prefab variants reuse these meshes/animations with a charcoal translucent URP material. Imported texture alpha is ignored because the source alpha encodes roughness. The small EMS adapter reads the existing Unity Input System and supplies parameters to Meta's authored Animator controllers.

Tooltips are prefab variants of the installed Meta XR Interaction SDK Essentials 207.0.1 UI Set `Runtime/Sample/Objects/UISet/Prefabs/Tooltip/Tooltip.prefab`. Meta's `ActiveStateTracker` handles visibility. App-specific code supplies action text and near-body/idle/head-direction gating. This is not a claim to invoke Horizon OS's private system controller-help overlay.
