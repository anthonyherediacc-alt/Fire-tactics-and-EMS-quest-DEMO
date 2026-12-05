# Quest Preview

[Project home](../README.md) · [Design and reference index](Docs/README.md) · [Contributing](../CONTRIBUTING.md)

## Install and play

1. Download [Quest Preview v0.17.0](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/download/quest-v0.17.0/EMS-Quest-Preview-v0.17.0.apk) for Meta Quest 3 or 3S.
2. With Developer Mode enabled, connect the headset by USB, unlock it, and accept its USB debugging prompt. If you have Android platform-tools installed, run the commands below from the download folder. Continue after `adb devices` shows the headset with status `device`.

   ```sh
   adb devices
   adb install -r EMS-Quest-Preview-v0.17.0.apk
   ```

3. Open **EMS Quest Preview** under **Unknown Sources** in the headset’s app library.
4. Place the virtual patient on the floor. Open **Station 3** and select both roles, Fire only, or EMS only. For the full-size scene, use the left stick to move and the right stick to turn with the default controls. Follow the [dual-role walkthrough](Docs/Station-3-dual-role.md) and find comfort options in the [Station 3 accessibility guide](Docs/Release-0.16.0.md).

In virtual patient practice, place the patient and press **Play** on the floating panel. Use the Touch side grip near a limb or tool. With hand tracking enabled, set the controllers down, let the headset see your open hands, then close a hand around a nearby object or point and pinch at a panel.

## Open the Unity project

1. Install Git LFS and Unity **6000.6.6f1** with Android Build Support, SDK, NDK, and OpenJDK. The exact editor version is recorded in [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. Clone the repository and pull LFS assets before opening Unity.

   ```sh
   git lfs install
   git clone https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO.git
   cd Fire-tactics-and-EMS-quest-DEMO
   git lfs pull
   ```

3. In Unity Hub, open the **`Quest/`** folder as the project. Keep the included [package manifest](Packages/manifest.json), lockfile, and [local AprilTag package](Packages/LocalArtifacts/).
4. Open [`Assets/EMS/Scenes/EMS_Quest_Training.unity`](Assets/EMS/Scenes/EMS_Quest_Training.unity). To build, select **Android** in **Build Profiles**, confirm this scene is included, and build an ARM64 APK.

If imported models or textures are missing, check that `git lfs pull` completed before importing. If a new APK has a different signing certificate, Android will reject an in-place update. Confirm your signing setup before replacing an existing installation.

## Run verification

With the Quest training scene in Play Mode and the Unity CLI available as `unity` on PATH, run the appropriate command from `Quest/` in PowerShell.

| Area | Command |
| --- | --- |
| Equipment, patient, hands, and treatment | [`./Tools/Verification/Run-PlayModeChecks.ps1`](Tools/Verification/Run-PlayModeChecks.ps1) |
| Fire and EMS role flow and victim handoff | [`./Tools/Verification/Run-RoleChecks.ps1`](Tools/Verification/Run-RoleChecks.ps1) |
| Station mission, controls, and environment | [`./Tools/Verification/Run-StationChecks.ps1`](Tools/Verification/Run-StationChecks.ps1) |

Reports are written under `Temp/EMSVerification/`. Keep separate notes for headset tests of tracking, hand interaction, occlusion, audio, and frame pacing.

## Practice details

- **Airway props.** The reservoir oxygen mask and bag-valve mask are separate. In practice, hold the bag-valve mask over the patient’s face and squeeze its bulb with the other hand. Reports record authored chest response. The app has no measurement of delivered volume or clinical effectiveness.
- **Patient motion.** The patient guards the injured left leg. The authored performance includes bracing, turning, retching, and lowering. Pause and reset follow the case clock.
- **Crew orders.** Use **Team** in the floating equipment menu to delegate a pulse check, respiration count, or gauze handoff. **Speak order** uses a local speech provider when available and asks the learner to confirm the interpretation. Menu orders are available without an API key.
- **Credits.** See [Station 3 credits](Assets/StreamingAssets/Station3Credits.txt), [patient sources](Assets/StreamingAssets/PatientCredits/), and [hand and airway sources](Assets/StreamingAssets/HandAndAirwayCredits/).
