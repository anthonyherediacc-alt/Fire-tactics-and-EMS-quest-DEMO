# Patient animation and interface update

October 22, 2026 · Unity app version 0.4.1

The patient now uses the teammate's existing skeleton, with a relaxed supine arm pose and restrained movement. The interface opens controls when needed and leaves the central patient view available when those controls are closed.

## Patient changes

The active export is `Assets/EMS/Models/TeamPatient/TeamPatient_AnimationReady.glb`. It contains eight skinned meshes and a 160-bone skeleton. Unity verification found 28,055 weighted vertices and 108 bones with vertex influences. Unweighted helper/control bones are allowed; every rendered skinned vertex has valid normalized influences.

The previous rigged export showed hidden Blender construction geometry and skin that should have been removed beneath the clothing. The new export bakes the body-proportion shapes and the `Hide helpers`, clothing and shoe masks with the armature temporarily disabled. It then reinstates the same armature. Mesh counts now match the known-good static export. Export uses the strongest four joint influences per vertex, normalized for mobile skinning. The original Blender file was not overwritten.

The saved pose places the arms alongside the body. Small head turns, forearm/wrist movements and finger flexion distinguish three instructor-selected states. Lower responsiveness reduces movement; improvement uses an intermediate strength. These are authored procedural cues, not physiological predictions. Chest breathing remains a separate localized mesh shape controlled by the scenario respiratory rate. Both systems pause with the encounter.

Motion always starts from cached joint rotations. It does not change the AR patient root, pelvis, spine or legs. Disabling the component restores the saved pose. Animator root motion is disabled. The fixed legs also limit the current wound implementation: patient-local wound coordinates are not ready for an animation that independently moves the injured thigh.

## Interface changes

Case details, care actions, instructor controls, vitals and alignment are available through drawers. Drawers begin closed, can be dismissed, and close when the encounter starts or resumes. A compact context strip keeps the current setup/start action available. Opening a drawer does not reposition the patient. The placement and instructor scene-clear gates still control when the encounter can begin.

Care actions remain subject to scenario prerequisites. During pause, care buttons are disabled. Vitals show the recorded observation and can be reopened on demand. These interface changes do not add treatment sensing.

## Checks completed in the Windows Unity Editor

| Check | Result |
|---|---|
| Patient skinning | Pass: eight skinned meshes, 28,055 weighted vertices, 108 weighted bones |
| Repeated animation sampling | Pass: identical samples do not accumulate rotation |
| Three instructor-selected motion states | Pass: distinct, bounded movement strengths |
| Pose and anchor integrity | Pass: fixed supporting bones and patient root; unchanged bone positions/scales; rest pose restored |
| Pause and invalid sample time | Pass: paused animation time stays fixed; invalid time does not corrupt joints |
| Interface callbacks and layout | Five check groups passed, including open/close, safety gates, care/vitals, pause/resume and an unobstructed center when collapsed |
| Placement state machine | Nine checks passed using controlled Editor providers |
| Existing encounter behavior | Ten scenario checks passed |
| Landmark registration | Known-transform and degenerate-input checks passed |

The tests exercise the running Unity scene through code. Simulated anchor failure and tracking loss are not ARKit hardware results. Editor captures document appearance only. The final Unity iOS Xcode export succeeded with zero errors and two warnings (8.7 seconds, incremental). GitHub Mac compilation and IPA packaging are the next stage. iPhone installation, frame rate, thermal behavior and physical drift remain untested.

## Artwork still needed

The source model references skin, clothing, eye and hair textures that were not supplied. Development materials remain in use. The current result does not meet final close-up realism: packed textures, convincing eye materials, validated blink/facial controls, refined hand/arm support, finished wound/clothing edges and approved voice recordings are still needed. Body-proportion shape keys are not eyelid controls, so they were not repurposed as blinking.

## Where to modify it

| File | Responsibility |
|---|---|
| `Assets/EMS/Editor/EMSRigSetup.cs` | Instantiates the cleaned rig, applies the supine pose, copies skinned meshes, adds breathing and binds the motion component |
| `Assets/EMS/Scripts/EMSPatientRigMotion.cs` | Caches joint rotations; samples restrained state-dependent movement; pauses and restores the pose |
| `Assets/EMS/Scripts/EMSPatientPresentation.cs` | Localized chest breathing, wound material values and patient voice slots |
| `Assets/EMS/Scripts/EMSTrainingController.cs` | Connects scenario state and pause state to presentation/motion |
| `Assets/EMS/Scripts/EMSInterface.cs` | Runtime drawers, context controls, labels and button callbacks |
| `Assets/EMS/Editor/EMSRigVerification.cs` | Skin-weight, animation, pause and stable-root checks |
| `Assets/EMS/Editor/EMSInterfaceVerification.cs` | Invokes real runtime button callbacks and checks UI gates/layout |
| `Tools/Patient/export_animation_ready.py` | Bakes shape/mask modifiers while preserving the source skeleton and vertex weights |
| `Tools/Patient/validate_animation_glb.py` | Checks all exported meshes have skin attributes, a shared 160-joint skin and no remaining proportion morphs |

Use `EMSGroundSetup.Apply()` for connected scene/prefab setup rather than wiring references manually. Run rig and interface verification in Play mode; the interface verification returns a Task and resets its demonstration case. See [patient export commands](../Tools/Patient/README.md).

## MotionBricks evaluation

NVIDIA's MotionBricks project demonstrates generated character movement and interaction. Its published preview describes a G1 humanoid demo and a synthetic training pipeline. These sources were reviewed as a possible future animation-authoring route. [Official project](https://nvlabs.github.io/motionbricks/) · [Official code and setup](https://github.com/NVlabs/GR00T-WholeBodyControl/tree/main/motionbricks)

No MotionBricks code, model checkpoint, CUDA dependency or remote inference service is integrated into this Unity project. Current patient movement is the local C# implementation described above. A future generated-animation workflow would need suitable supine-patient motion, retargeting to this skeleton, contact checks and iPhone validation before replacing these cues.

## Editor captures

![Compact encounter](Images/Rig-compact-UI.png)

![Care drawer](Images/Rig-care-drawer.png)

