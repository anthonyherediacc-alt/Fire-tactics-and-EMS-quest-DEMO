# EMS ground-placement encounter

Updated October 22, 2026. Unity app version **0.4.1**. This project is separate from the native Swift application in `IOS-AR-APP`.

## What you can run

The encounter is a reported road-rage shooting. A supine adult patient is placed on detected ground. The instructor declares the scene clear, selects the patient's response, records observed actions, and finishes with a transport handoff and event timeline.

**The integration is a development demo. The requested realistic character is not finished.** The supplied Blender file references texture files that were not included. Current skin, clothing, eyes and wound use development materials. Desktop renders are evidence of integration, not evidence of iPhone tracking, medical accuracy or finished realism.

Open `Assets/EMS/Scenes/EMS_GSW_Training.unity` in **Unity 6000.6.6f1**. The shared character prefab is `Assets/EMS/GroundDemo/Patient.prefab`.

1. Leave **Ground Placement** selected. Move the phone slowly over a clear floor.
2. Aim at the floor, then drag outside the controls to move the transparent preview. Change **Heading** to turn it. The footprint reports whether the detected patch covers the body; the patient is never shrunk to fit.
3. Choose **Place Patient**. The app reports locked placement only after anchor creation succeeds. A small plane can still be selected deliberately; the footprint warning remains a warning, not a scale adjustment.
4. Open **Instructor**, choose **Scene clear**, and then **Begin encounter**. Actions are instructor confirmations; the app does not measure treatment technique.
5. Select responsive/distressed, less responsive or instructor improvement. Automatic timed cues are off by default. The monitor shows the last recorded observation; reassess to take a new snapshot.
6. **Transport / handoff** ends the encounter. **Debrief → View event timeline** shows the sequence. Export writes JSON inside the application container.

### Placement controls

| Control | Result |
|---|---|
| Reset Scenario | Resets the encounter and scene-clear gate; keeps the patient in place. |
| Reposition | Pauses the encounter and shows a replacement preview. The original remains until a new anchor succeeds. |
| Cancel | Returns to the original placement. |
| Clear placement | Removes placement and returns to scanning. |
| New AR session, inside Graphics | Separate confirmation clears placement and resets AR tracking. |
| Ground Placement / Dummy Alignment | Pauses and clears the current placement before entering the other setup mode. |

The patient stays under one anchor. Preview raycasts never update the locked patient. Breathing, the wound, audio and contact shading remain under the same root. Provider removal retains the patient object but makes placement untrusted; the user must recover or reposition explicitly. Tracking recovery never silently restarts the encounter.

**Placement lasts only within the current AR session.** Saving/restoring an ARWorldMap after closing the app is not implemented. Relaunch requires fresh placement; raw coordinates are not presented as persistent registration.

## Ground rendering and graphics

- URP 17.6.0, with the AR camera-background renderer feature. Unity, AR Foundation and ARKit versions were not upgraded.
- Supported environment depth is requested first. Where unavailable, supported human depth/stencil is requested as a fallback. The depth-status label reports actual frames or degraded support. Neither is required for plane placement.
- Smoothed ambient brightness/color estimates drive the patient light, with fallback lighting when estimates are absent.
- Ground contact shading is a restrained transparent approximation under the body, not an opaque virtual floor or a physically accurate shadow. It is disabled in Dummy Alignment.
- Balanced targets 60 FPS at 85% render scale and 2× MSAA. Performance targets 30 FPS at 70% scale without MSAA. High targets 60 FPS at full scale and 4× MSAA. These are settings, **not measured iPhone performance**. A runtime copy of the URP asset prevents quality changes from overwriting saved assets.

## Patient artwork

Original teammate file: `C:\Users\Antho\Downloads\VR Fire Tactics (Caucasion Male) (1).blend`. It was not overwritten. Imported sources are in `Assets/EMS/Models/TeamPatient/`; the older Quaternius model remains available separately.

The active character now uses the teammate's existing skeleton. `TeamPatient_AnimationReady.glb` contains eight skinned meshes, 28,055 exported vertices and a 160-bone skeleton; 108 bones carry vertex weights in the Unity verification. The old static model is retained inactive. Setup arranges the arms alongside the body in a relaxed supine pose and disables Animator root motion.

The original rigged export included hidden construction surfaces and skin that the Blender clothing masks were supposed to remove. The cleaned export applies those masks and the body-proportion shapes before export, while preserving the armature and skin weights. Its mesh vertex and triangle counts match the previously working static export. The source Blender file remains unchanged.

`EMSPatientRigMotion` adds small head turns, forearm/wrist movement and finger flexion. Responsive/distressed, less-responsive and instructor-improvement states use different motion strengths. Every sample starts from the saved pose, so rotations do not accumulate. The patient root, pelvis, legs and spine remain fixed. These are authored simulation cues; they are not motion capture, MotionBricks output or predictions of a real patient's response.

A generated `EMS_Breath` shape deforms the chest by a few millimetres at the scenario's respiratory observation rate. Breathing and skeletal motion pause with the encounter. The thigh wound still uses patient-local material coordinates and development artwork. The current animation keeps the legs fixed; a future animation that moves the injured leg needs a wound attachment that follows that limb's skin.

Still needed from the character artist:

- Pack and resend the Blender file with its referenced skin, clothing, eye and hair textures. Include base color, normal and relevant roughness/specular maps, plus usage permission.
- Refine the current relaxed supine pose and supply a correctly exposed thigh region with convincing fabric edges and suitable wound artwork. Hands, arm support and wound edges still need an artist review.
- Supply and validate eyelid/blink and facial-expression controls. None are fabricated here.
- Supply approved patient/dispatch voice clips. Audio slots exist; the current dispatch fallback is a short generated tone.

There is no claim of finished skin shading, realistic eye response, blinking, facial tension, treatment animation or validated close-up wound realism.

## Dummy Alignment later

Manual height, heading, lateral/longitudinal offsets and uniform-scale adjustment remain separate from Ground Placement. Use measured fit; a root transform cannot fix different limb lengths or pose. **Dummy moved** clears alignment. The app does not detect physical dummy movement.

`Assets/EMS/GroundDemo/DummyProfile.asset` stores model-space landmark definitions, labels and fit tolerances. It names LF03890IP but contains **no invented trainer measurements**. Its provisional model points must be reviewed against the digital mesh before enabling `modelLandmarksReviewed`.

The assisted path uses AR mesh colliders from actual scanned surfaces, never a ground-plane tap substituted for a shoulder. In Dummy Alignment, **Capture 3D landmark** captures the surface under the reticle in this order: left shoulder, right shoulder, left hip, right hip, then a separate sternum check. The operator must confirm the named surface is actually under the reticle. A missing scan does not fall back to the floor.

The first four points fit a proper rotation and translation; measured uniform scale is optional. The fifth is excluded from fitting and used as an independent check. The app displays RMS, maximum and independent errors, rejects degenerate data, poor fits, implausible scale and upside-down registration, and shows a preview before anchoring. A prototype 30 mm tolerance is configurable and is **not a clinical acceptance criterion**.

Surface capture needs a meshing-capable device; it is unavailable in desktop preview. Manual fit remains available without it. No known-size marker was supplied, so marker tracking and marker-to-trainer profiles are not implemented. Reusable profile data are separate from transient AR coordinates.

**Selective dummy occlusion is not implemented.** Ordinary environment depth can hide coincident virtual skin behind the real trainer. The app does not disable depth across a body silhouette and claim hands/tools are preserved. Dummy replacement compositing, anatomical fit and physical registration remain pending hardware work.

## Where to change a feature

| Change | Location |
|---|---|
| Patient findings and state breathing rates | `GroundDemo/Scenario.asset`, `Scripts/EMSScenarioProfile.cs` |
| Dispatch story, action rules and debrief | `Scripts/EMSCase.cs` |
| State timing | `Scenario.asset → timing`; device settings can override saved timing |
| UI panels, buttons and labels | `Scripts/EMSInterface.cs` |
| Placement, anchors, recovery and mode changes | `Scripts/EMSPlacement.cs` |
| Depth capability status | `Scripts/EMSCapabilities.cs` |
| Dummy points, fitting and surface capture | `EMSDummyProfile.cs`, `EMSLandmarkFit.cs`, `EMSDummyCalibration.cs` |
| Wound location/radius/blood/staining/wetness and audio clips | `GroundDemo/Patient.asset`, `EMSPatientPresentation.cs`, `Shaders/PatientSurface.shader` |
| Lighting and graphics presets | `EMSRoomLighting.cs`, `EMSGraphicsSettings.cs` |
| Connected scene/prefab setup | `Editor/EMSGroundSetup.cs → Apply()` |
| Existing skeleton, supine arm pose and skin copies | `Editor/EMSRigSetup.cs → Install()` |
| Small patient movements and pause behavior | `Scripts/EMSPatientRigMotion.cs` |
| Clean Blender export, masks and preserved weights | `Tools/Patient/export_animation_ready.py` and its README, from repository root |
| Xcode export | `Editor/EMSGroundSetup.cs → ExportIOS()` |

Script paths above are under `Assets/EMS/` unless stated otherwise. `PatientRoot` is the stable placement interface. A replacement character must keep a ground-contact origin, metre units, forward/head direction consistent with the current prefab, disabled root motion, and local visual effects under that root. Update the wound and model landmarks when replacing the body.

## Repeating setup and checks

Use the connected Editor through Unity CLI; do not start another Editor against the same open project. `EMSGroundSetup.Apply()` uses Editor APIs, preserves existing asset GUIDs, refuses dirty scenes and Play mode, and creates missing materials/components/references. The legacy `BuildEMSScene.Build()` now updates an existing EMS scene rather than replacing it. Save user scene edits first. Generated development materials may be refreshed by setup; keep finished art in a separately authored variant when replacing them.

Verified in this Windows Editor:

- Compilation succeeds. Current runtime console had no errors; AR-provider-unavailable warnings are expected in Windows preview.
- Ten existing scenario checks pass, including safety gating, clock pause, handoff, event uniqueness and JSON roundtrip.
- Nine placement checks pass: start gates; reset keeps transform; reposition/cancel; failed anchor keeps old placement; duplicate pending taps; tracking loss/recovery; stale result after clear; mode switching; instructor-only default state changes. Provider failure/tracking are simulated in Editor, **not ARKit hardware tests**.
- Registration tests recover known rotation/translation/scale, accept noncollinear planar points, reject collinear/non-finite points, and expose mirrored noncoplanar data through residuals while producing only proper rotations.
- Rig checks pass: eight skinned meshes, 28,055 weighted vertices, 108 weighted bones, deterministic sampling, no rotation drift, three state strengths, pause, pose restoration and an unchanged anchored root.
- Five UI check groups pass: drawers start closed; Case/Alignment/Vitals open and close without moving the patient; scene-clear/start gates remain enforced; care actions and recorded vitals work; pause/resume disables actions and dismisses drawers appropriately. The collapsed interface does not intercept the patient-view center.
- Setup run twice preserves patient child count and prefab GUID.
- Background frames were verified advancing. Overview and side views were captured programmatically. The final UI render temporarily used camera-space Canvas rendering to avoid a stale hidden Game-view buffer; this capture-only change was discarded on leaving Play mode.

Run `EMSVerification.Run()` and `EMSRegistrationVerification.Run()` in Edit mode. Run `EMSRigVerification.Run()` in Play mode for the patient. Run `EMSInterfaceVerification.Run()` in Play mode for actual UI callbacks. Run `EMSGroundVerification.Run()` in Play mode; it returns a Task and uses controlled test providers only in Editor. Tests reset the demonstration case. For a fresh UI render use camera capture; the screen capture command may return the hidden Game view's previous buffer.

## iPhone validation record

No physical iPhone or trainer was available to this agent. Device, iOS version, frame time, memory, thermal behavior and measured drift are therefore **not recorded**. No ten-minute device test has been performed. Editor FPS is not an iPhone benchmark.

On the phone, record device/OS/build/graphics mode and room lighting. Tape reference marks around the placed patient. Measure displacement at head, wound and heel immediately, after walking around/crouching, after looking away and returning, and after ten minutes. Record displacement in centimetres with a ruler and video from consistent viewpoints. Test floor refinement, reset, cancel, failed/repeated placement, camera obstruction, background/resume, hand/object occlusion, and mode switching. Repeat at 30 and 60 FPS targets. Verify no opaque preview floor appears over the camera feed.

Dummy tests additionally require measured model/trainer landmarks, an independent fit check, moved-dummy invalidation, hand contact, gauze/tool crossing and selective replacement occlusion. Those results must remain separate from ground-mode tests.

## Build path

`EMSGroundSetup.ExportIOS()` exports `Builds/iOS-GroundDemo/Unity-iPhone.xcodeproj`. Version 0.4.1; camera permission: “View the room and place an EMS training patient on detected ground.” iOS uses ARKit through AR Foundation as the sole AR-session owner. No bridge to the Swift app is added.

On a Mac, open the exported Xcode project, choose the Unity-iPhone target and your signing team, connect a trusted iPhone, and build/run. No team credentials are stored in this repository. GitHub's Mac workflow compiles an unsigned/device export and packages ad-hoc-signed nested bundles for re-signing by Sideloadly. Ad-hoc verification does not prove successful iPhone installation; Sideloadly must sign with the user's provisioning identity.

## Sources

The implementation consulted the **installed** AR Foundation 6.6.2 / URP 17.6.0 package source and documentation before choosing APIs. Online counterparts:

- [AR anchors and changing world geometry](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.6/manual/features/anchors/introduction.html)
- [Anchor creation and attachment](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.6/manual/features/anchors/aranchormanager.html)
- [AR mesh prefab and collider configuration](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.6/manual/features/meshing/mesh-prefab.html)
- [AR Foundation occlusion manager](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.6/manual/features/occlusion/occlusion-manager.html)
- [URP documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.6/manual/index.html)

The existing project README retains the original Unity-sample attribution and licenses and the superseded Quaternius/UMRAM asset attribution. No new third-party character was purchased or imported for this update. Clinical findings remain authored demonstration data awaiting partner/medical-direction review; they are not sourced treatment thresholds.

See [the placement validation record](Validation-2026-10-22.md) and [the animation/UI update](Animation-and-UI-2026-10-22.md) for the separate verification records. The earlier 0.4.0 record does not establish an iOS build or device pass for 0.4.1.
