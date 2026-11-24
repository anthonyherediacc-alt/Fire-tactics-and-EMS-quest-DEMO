# Current Unity demo: ground placement, version 0.4.0

See [the current run guide, code map and validation record](../../Documentation/Ground-Placement.md). The notes below describe earlier versions; the warehouse UI, old mannequin-dependent calibration instructions and automatic default timers are superseded. Original source/license records are retained.

---

---
updated: 2026-10-19
tags: [ems, unity, scenario]
---
# GSW-01 — Warehouse response

An adult has a gunshot wound to the thigh. The team must establish that the scene is safe, assess immediate threats, manage major bleeding, recognize shock, reassess and communicate a transport handoff. A bystander interrupts while the patient can deteriorate.

The instructor can start a second encounter **four days later**. The same patient now has fever, wound drainage, confusion and low blood pressure. This encounter concerns suspected infection with shock. A fresh gunshot wound does not become septic shock within the first response.

This is a local Unity scenario prototype, separate from the Swift iPhone sensing app. It supports the broader EMS simulation work described in the VR Fire Tactics design document. The physical mannequin and the instructor remain central to practice; the controls record actions the instructor observes.

## Open and run

1. In Unity Hub, open `C:\Users\Antho\My project` with Unity 6000.6.6f1.
2. In the Project panel, open `Assets > EMS > Scenes > EMS_GSW_Training`.
3. Press Play.
4. Choose **Place at center reticle**, then **Lock calibration**. The computer uses a preview patient; it does not access an iPhone camera.
5. Choose **Start encounter**. Record scene safety first, then observed actions in **Actions**.
6. Open **Instructor** to change event times, trigger deterioration, reset the acute encounter, or begin the separate encounter four days later.
7. **Transport / handoff** ends the encounter and saves the report. **Review** shows omitted actions and exports the log again.

**Pause / resume** freezes and resumes the scenario clock. Recalibration pauses the exercise. The scenario cannot start without a locked reference and ready tracking.

## What happens during the case

| Event | Default time | Response represented |
|---|---:|---|
| Bystander interruption and short dispatch tone | 30 seconds | Delegate communication and continue assessment |
| Clinical deterioration | 90 seconds | Reassess findings, recognize shock and escalate care/transport |
| Reassessment cue | 150 seconds | Repeat observations and compare findings |

These are configurable exercise timings, **not clinical deadlines**. Effective early bleeding control prevents the automatic acute bleeding deterioration. It does not instantly reverse existing shock. The instructor can still trigger deterioration manually. The infection encounter has its own deterioration and does not accept a major-bleeding-control action when no major bleeding is present.

Vital signs are scripted observations. The monitor updates only when vital signs are measured or the patient is reassessed. Changing the underlying state does not silently update the last measurement.

The buttons do not measure CPR, tourniquet pressure, airway technique or real clinical performance. Debrief omissions are discussion prompts, not a competency score. Medication selection, doses and invasive procedures are left to locally approved protocols and instructor direction.

## Calibration on the phone

The scene is configured for iOS, AR Foundation and ARKit. Move the phone slowly to detect a floor surface, aim the center reticle beside the stationary dummy and place the reference. Adjust heading and height, then lock. A session anchor holds the reference in the AR coordinate system. Check the head, shoulders and feet against the dummy before starting.

This is **manual alignment of a reference model**, not an automatic LiDAR surface scan. Recalibrate if the dummy moves or the reference drifts. Calibration is not restored after restarting the app. Tracking loss pauses the case; check alignment before resuming. Depth occlusion is requested where supported, but physical occlusion and device tracking have not yet been verified.

The wound control shifts the marker across the thigh while paused. It is not unrestricted wound placement across a scanned body. The patient is a sourced Quaternius / UMRAM mesh, scaled to 1.75 metres. It is stylized, not an anatomical asset.

## Where to change things

Paths below are inside the Unity project.

| Change you want | File and function |
|---|---|
| Patient story or findings | `Assets/EMS/Scripts/EMSCase.cs` — `Brief`, `Pulse`, `Systolic`, `Diastolic`, `Respirations`, `Temperature` |
| When interruptions or worsening occur | `EMSCase.cs` — `ScenarioSettings`, `Tick` |
| What an action records and what follows it | `EMSCase.cs` — `Act` |
| What the debrief flags | `EMSCase.cs` — `Debrief` |
| Buttons, labels and instructor controls | `Assets/EMS/Scripts/EMSTrainingController.cs` — `BuildUI` |
| Position and lock the dummy reference | `EMSTrainingController.cs` — `Place`, `LockCalibration`, `Recalibrate` |
| Wound location | `EMSTrainingController.cs` — `MoveWound`; `BuildEMSScene.cs` — initial wound marker |
| Save event settings or session records | `EMSTrainingController.cs` — `SaveSettings`, `ExportReport` |
| Initial scene, camera, reference model and ARKit setup | `Assets/EMS/Editor/BuildEMSScene.cs` — `Build` |
| Repeat the automated checks | `Assets/EMS/Editor/EMSVerification.cs` — `Run`, `PlayChecks` |

The **EMS > Create Training Scene** menu rebuilds the generated scene. Save custom scene edits under a different name before using it again. The initial empty scene was saved as `OriginalTemplate.unity`.

## Saved records

Settings are written to `EMS-scenario-settings.json` in Unity's persistent-data folder. Reports are timestamped `EMS-YYYYMMDD-HHMMSS-fff.json` files in the same folder. Each entry records the encounter, exercise time, entry type and description. The log preserves previous encounters within the current run, and starts fresh on a new Play/app session. Export before closing the app if you have not reached transport.

On this Windows computer the folder is `C:\Users\Antho\AppData\LocalLow\DefaultCompany\EMS Scenario Lab`. On iOS it is inside the application's container. There is no share-sheet or USB reporting interface in this scene yet.

## Verification and remaining work

Ten scenario checks passed in Unity: pause behavior; safety gate/early bleeding control; shock persistence; one-shot deterioration; delayed-infection separation; one-shot timeline events; invalid timing; handoff/omissions; complete acute sequence; JSON report roundtrip.

Play-mode checks passed for scene references, calibration gating, start/actions, report file creation and recalibration. The game frame counter was observed advancing. The preview was captured and reviewed; runtime console errors were checked.

Still required: iPhone build and physical tracking/occlusion tests, alignment with the actual mannequin, instructor review of clinical cues, user testing of the controls, and evaluation against local EMS protocols. Windows editor testing does not validate ARKit on hardware. Building the iOS app requires macOS/Xcode and signing; no IPA was produced for this Unity scenario.

Future integration: Meta XR trainee experience, the Swift phone sensor/controller link, arbitrary body wound placement, full surface reconstruction and external instructor event streaming. None is represented as completed by this scene.

## Sources and reuse

- **Project requirements:** `Design_Doc_VR_Fire_Tactics_Trainning.docx`, plus the team's requested configurable wounds/events and gunshot/infection case. Scottsdale Fire Department is the intended partner; this implementation has not been approved by the partner.
- **Arizona Department of Health Services, Triage, Treatment and Transport Guidelines**, cover updated January 22, 2026: [official PDF](https://www.azdhs.gov/documents/preparedness/emergency-medical-services-trauma-system/t3g-approved-mdc-vad-tah-update.pdf). Used for the assessment, bleeding/shock recognition, reassessment, notification and transport themes. This is a model guideline; the responsible service's medical direction determines local practice. Scenario vitals and event times are authored training values, not quoted treatment thresholds.
- **AEMS regional guidelines:** [Red Book](https://www.aems.org/red-book). Consulted for local-protocol context. No claim that Scottsdale uses a particular edition without partner confirmation.
- **NHTSA Office of EMS:** [Evidence-Based Guidelines and Performance Management](https://www.ems.gov/issues/evidence-based-guidelines-and-performance-management/). Background on model guidelines and local protocol development.
- **Unity Technologies, AR Foundation Samples:** [repository](https://github.com/Unity-Technologies/arfoundation-samples); [ARPlaceObject.cs at source commit](https://github.com/Unity-Technologies/arfoundation-samples/blob/74065d54bca967c79ab38102b56838435bfaeaa1/Assets/Scripts/Runtime/ARPlaceObject.cs). The raycast-pose-to-single-object placement pattern was adapted in `EMSTrainingController.Place`; calibration, anchoring, scenario logic and UI were authored for this project. The original class is not imported as a second component.
- **License:** [Unity Companion License](https://github.com/Unity-Technologies/arfoundation-samples/blob/main/LICENSE.md), copyright Unity Technologies ApS. The license is retained at `Assets/EMS/ThirdParty/Unity-Samples-LICENSE.md`. This reuse is for a Unity-dependent project; do not describe it as MIT licensed.
- **Unity AR Foundation Demos:** [repository](https://github.com/Unity-Technologies/arfoundation-demos). Examined as another reference; archived and not imported. Using the current AR Foundation package avoids pulling an older demo project's dependency setup into this project.

Packages installed: AR Foundation 6.6.2, ARKit XR Plugin 6.6.2, uGUI 2.6.0 and Unity Pipeline 0.8.0-exp.1. The patient model is downloaded and attributed below. The fallback primitives and dispatch tone were generated locally.

## Context for future changes

Start with the Unity scripts and the saved scene, then run **EMS > Run Scenario Checks**. `EMSVerification.PlayChecks()` must run in Play mode and resets the demonstration case after exercising it. Keep this Unity prototype separate from claims about the Swift iPhone application's mesh/USB features. Update this note after testing real hardware or changing clinical content.

## Patient models added

# Patient model sources

Downloaded 2026-10-19 from https://github.com/UMRAM-Bilkent/supine-human-model
Pinned commit: 728f23ab5eb9d6cb2c8fb39acb3440bd81db0d3e

Original character: Quaternius. Prepared/posed version: UMRAM, Bilkent University.
License: CC0 1.0 Universal; full text retained in LICENSE.txt.

- human_posed.glb: static mesh used in the scene, 1,578 triangles observed after Unity import.
- human.glb: original rigged source retained for future animation; not used in the active scene.

Source files are unmodified. The Unity scene scales the posed mesh to 1.75 metres, rotates it supine, applies a generated skin-colour material and places a wound marker using a mesh-surface raycast. The model is stylized and not an anatomical reference. No animation from the source is represented as an assessment response.

SHA256:
human_posed.glb E0098C68B09FC10EC3E5BB29DA8986DE073C6915DF29F14A99C3C22F99823B78
human.glb CE4D543E82E455D5A1253798C9759F12B9EEC74929DDBCA464447EEAA3A42C5D

Other sources reviewed:
- https://opengameart.org/content/animated-human-low-poly — original Quaternius posting, CC0; rigged and animated. Not downloaded separately.
- https://quaternius.com/packs/universalbasecharacters.html — newer humanoid base characters, FBX/glTF and average 13k triangles advertised. Useful candidate for a later animated patient; not included, purchased or imported.

Importer: Unity glTFast (com.unity.cloud.gltfast 6.20.0), installed through Unity Package Manager. Package license retained by the package.
https://github.com/Unity-Technologies/com.unity.cloud.gltfast


## Graphics for iPhone testing
Open Graphics at the bottom of the calibration panel. Performance targets 30 FPS with shadows and antialiasing off and quarter-resolution mipmapped textures. Balanced (default) targets 30 FPS with hard shadows, 2x antialiasing and half-resolution mipmapped textures. High targets 60 FPS with soft shadows, 4x antialiasing and full-resolution textures. Actual FPS depends on the device and scene; targets are not guarantees. Texture reductions apply to textures with mipmaps, and shadow differences require lights/objects configured to cast shadows. Screen resolution and AR sensor settings are unchanged.

The choice saves on the device. A measured FPS display helps compare settings. Editor measurements are not iPhone benchmarks. Changing quality does not reset calibration, alter the case clock or disable depth occlusion. Settings restore when exiting Editor Play mode. Implementation: Assets/EMS/Scripts/EMSGraphicsSettings.cs; menu: EMSTrainingController.BuildUI. Verified all three presets apply and persist, case state is unchanged, the live menu renders, and no runtime errors were reported. Hardware and realistic-asset performance testing remain outstanding.

## Interface refresh
The interface now uses rounded navy panels, teal action accents, larger navigation and Atkinson Hyperlegible typography. Overview, Care actions, Instructor and Debrief replace the old tabs. Graphics and Alignment are available on the top toolbar. Begin encounter hides alignment controls; reopen Alignment to adjust the reference. Recorded care actions turn teal, and care buttons disable while paused. The debrief includes a paged event timeline. Backgrounding an active session pauses it and exports the log; resumption is manual.

UI layout and interaction helpers now live in Assets/EMS/Scripts/EMSInterface.cs (a partial class sharing EMSTrainingController). Clinical state remains in EMSCase.cs. The realistic patient replacement remains outstanding; this UI update does not change model fidelity. Tested in Editor: scenario checks, calibration gate, action button callbacks, live rendering, timeline navigation, background-pause handler and export; no runtime errors reported. Actual phone touch ergonomics and iOS lifecycle behavior still need hardware tests.

Font source: https://github.com/google/fonts/tree/main/ofl/atkinsonhyperlegible . Atkinson Hyperlegible is supplied under the SIL Open Font License; OFL.txt is retained beside the font at Assets/EMS/Resources/Fonts. Rounded UI shapes are generated locally at startup without downloaded artwork.

## Team patient model — October 19, 2026
The scenario now uses the teammate-supplied `VR Fire Tactics (Caucasion Male) (1).blend`, converted into `Assets/EMS/Models/TeamPatient/TeamPatient.glb`. It is face-up, scaled to 1.75 m, with a combined surface collider for thigh wound placement. The former Quaternius patient is inactive.

The source contains a skeleton; `TeamPatient_Rigged.glb` preserves it separately. The current scenario uses a static evaluated mesh, not animated breathing. Original Blender source is unchanged.

The Blender file refers to external MPFB skin, clothing, eyes, hair and mouth textures that were not included. Current colors are temporary flat materials. For the intended appearance, the teammate must pack resources in Blender and resend the saved file. Model authorship is credited to the teammate; upstream asset licensing still needs confirmation before redistribution outside the team.

Editor checks: scenario logic and Play mode verification passed. Patient orientation was visually checked, with the wound placed on the front thigh. iPhone appearance and performance require device testing.

## Building the iPhone demo
Repository: https://github.com/anthonyherediacc-alt/My-project
Review: https://github.com/anthonyherediacc-alt/My-project/pull/1
Build: https://github.com/anthonyherediacc-alt/My-project/actions/runs/39358687306

Unity exports the selected EMS scene locally to `Builds/iOS-Demo`. The Mac workflow downloads a checksum-verified copy from the private repository's `ems-ios-export-v0.3.0-1` prerelease, compiles it with Xcode, and packages an unsigned IPA. The workflow retains read-only repository permissions.

This is a fixed demo export. Changes to Unity assets or runtime scripts require a new local export and a new uploaded archive/checksum before they appear in the IPA. Re-running the current workflow builds the same export. The IPA's filename includes the version, workflow run number, and retry number.

Install the resulting IPA through Sideloadly on the connected iPhone. Actual placement, camera permissions, AR tracking, and frame rate must be tested on the device. GitHub's Mac job only compiles and packages the app.
