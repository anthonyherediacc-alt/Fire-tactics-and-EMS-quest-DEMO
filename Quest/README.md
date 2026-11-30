# EMS Quest training prototype

The [Engine 3 and Medic 3 dual-role guide](Docs/Station-3-dual-role.md) describes both starts, the rescue-sheet interaction, and case metrics.

Open this folder as a Unity project with **Unity 6000.6.6f1** and Android Build Support, SDK, NDK and OpenJDK installed. Clone with Git LFS and run `git lfs pull` before opening the project. Open `Assets/EMS/Scenes/EMS_Quest_Training.unity`. For the Quest 3 / 3S APK, select Android in Build Profiles, include that scene, and choose Build. The project contains the local AprilTag package referenced by the manifest.

For the combined Fire and EMS class demo, see the [Station 3 setup and accessibility guide](Docs/Release-0.16.0.md).

The virtual patient is the default practice mode. Place the patient on the floor and press Play on the floating panel. With Touch controllers, use the side grip at an arm, leg or tool. With hand tracking enabled on Quest, set the controllers down, let the headset see your open hands, then close a hand around a nearby object or point and pinch at a panel. Passthrough shows the learner’s real hands. The full-size gas station uses Unity’s articulated hand meshes.

The reservoir oxygen mask and the self-inflating bag-valve mask are separate props. Hold the bag-valve mask over the face and squeeze its bulb with the other hand. The case review distinguishes squeezes followed by simulated chest rise from those with little or no rise. Controller and hand pose are inputs to the fictional case. The prototype does not measure delivered volume, clinical effectiveness or proficiency.

Project assets and third-party notices are under `Assets/StreamingAssets`. Release 0.17.0 targets Android ARM64. Physical Quest hand tracking, occlusion and clinical acceptance remain to be evaluated in person.


The responsive fracture patient guards his injured left leg. About ten seconds into a fresh encounter he braces on his right hand, turns, retches, and lowers himself. Pause and reset follow the scenario clock. The timing and performance are authored for this specific case.


Open Team in the floating equipment menu to delegate a pulse check, respiration count or gauze handoff to the kneeling partner. Each task requires a trainee order. The partner reports findings and the trainee handles treatment. Speak order uses a local speech recognition provider when the headset offers one and asks you to confirm the interpretation. Menu orders are available on every headset. No API key is required.

For Play Mode regression checks, open the Quest training scene, enter Play, and run Tools/Verification/Run-PlayModeChecks.ps1 with the Unity CLI on PATH. Results are in Temp/EMSVerification.

The [Dock 3 instructor scenario](Docs/Dock-3-scenario.md) connects the warehouse fire exercise to the trauma handoff. The [0.14.0 release notes](Docs/Release-0.14.0.md) summarize the playable features and verification.
