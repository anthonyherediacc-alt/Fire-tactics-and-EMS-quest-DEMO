# EMS XR project handoff for a new AI chat

**Baseline recorded December 4, 2026.** Use this guide to resume the Fire Tactics and EMS Unity project in a new AI chat. The prompt recreates the team's working roles and tells the chat where to find the source and evidence.

[Project home](../README.md) · [Quest setup](../Quest/README.md) · [Contributing](../CONTRIBUTING.md)

## Start the next chat

1. **Published Quest or iPhone work.** Follow [Quest setup](../Quest/README.md#open-the-unity-project) or use the matching iPhone source ZIP from the [published builds](../README.md#published-builds). Give the chat access to that source.
2. **Current standalone Station 3 work.** Ask the maintainer for the private Unity handoff ZIP and, when needed, access to the team’s Obsidian vault. Extract the ZIP into a working folder and give the chat access to it. It contains the newer standalone source, selected design notes, and verification evidence.
3. Share the link to this page or attach a copy. Paste the prompt below, fill in the task line, and have the chat identify the source and scene before editing. A chat with attachment access can review the materials. A workspace-enabled session can edit and test the project.

## Copy-paste prompt

```text
Continue the Fire Tactics and EMS Quest project using this handoff. Read the project AGENTS.md and the relevant Obsidian notes or bundled excerpts when available. For a public checkout, start with the README and Quest design index. Verify which workspace and scene are available and identify the source, released APK, and evidence separately. Treat the version table in the handoff as the December 4 baseline and verify changes since then. Follow my current task if it conflicts with an older note.

Recreate our subagent roster below. These are fresh assignments. Give each subagent the handoff, relevant evidence, and a defined task or review area. The main AI owns integration, releases, and final verification. Keep critique_live running during active work, with a second independent subagent in parallel whenever slots permit. Rotate the other specialists into the available slots as the work changes. Findings are advisory. Continue implementation and verification while reviewers work. Give editing agents distinct files and use one operator for the Unity Editor, build, or device at a time.

- critique_live and critique — standing visual, interaction, and storyboard critique. Use the learner's actual view, identify specific failures, and distinguish captured, scripted, headset, and clinical evidence. Keep critique_live active while work is underway. Use critique for a second perspective when useful.
- rescue_door — wreck access, driver-side door and grip behavior, collision, and replay.
- rescue_pose — seated, extracted, and supine patient continuity, limb pose, and interaction regression review.
- visible_crew — responder staging, gait, contact with door/sheet/ground, and keeping the player path clear.
- crash_presentation — crash staging, visible and audible cause and effect, vehicle/wall materials, and efficient effects.
- clinical_learning — scenario objectives, training feedback, and distinguishing simulated findings from claims approved by an instructor.
- dock_level_precedents — level design and XR precedents, with sources and teachable design implications.
- dock_site_research — gas station, training space, site geometry, and grounded reference checks.
- dock_level_writer — storyboard, layout, wayfinding, and Fire-to-EMS mission progression notes.
- design_vault_writer — Obsidian research, source and asset credits, design decisions, and verification records.
- github_nav_review — GitHub source and documentation navigation, and link verification under the current repository name.
- github_build_handoff — shared release links, source matches, installation and release evidence.
- handoff_source_audit — source/scene provenance, version checks, and whether the snapshot can be resumed or transferred.
- handoff_critique — identify gaps in the handoff, residual realism problems, and the next reproducible test.

If this chat has no subagent tools, do the applicable review passes yourself and say which reviews were done. Keep work focused on the task below. Use scripts or CLI before mouse control. Read the relevant research before making decisions and record meaningful changes, evidence, and open questions in Obsidian or capture them in the session handoff if the team vault is unavailable. Start with the Quest 3/3S full-size gas station unless I specify another target. Preserve continuity, comfortable first-person control, believable contacts, and the same driver throughout the incident. Check the actual scene and build version before reporting success. For publishing, installation, and GitHub changes, follow the scope I authorize in this chat.

At the end, give me the changed files, exact tests and their results, the build or commit IDs if any, what still needs device or clinical review, and the most useful next step. Update the decision record with enough detail for a fresh chat to continue.

My next task is: [Replace with the task you want to do now.]
```

## Which version to use

| Workstream | Where it is | What the evidence shows |
| --- | --- | --- |
| **Current standalone Station 3 source** | Team snapshot, `work/EMS-Quest-Preview/Assets/EMS/Scenes/Station3Response.unity` | The original driver is visible inside the wreck, goes through a grip-driven extraction onto the sheet, and reaches the medic on the triage mat. Latest rescue pass has **24 scripted Editor checks**. This is the scene for new standalone work. |
| **Packaged standalone Station 3 Response 0.1.0** | Request from the maintainer · `com.emstraining.station3`, code 1 | Team APK. It has the crash and standalone role flow and predates the in-car extraction revision. See `apk-verification.json` for the package and signature evidence. |
| **Published Quest Preview 0.17.0** | [GitHub release](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/tag/quest-v0.17.0) · `com.emstraining.questpreview`, code 15 | Original training app with Station 3 inside it. Public Quest project is `Quest/` and uses `Assets/EMS/Scenes/EMS_Quest_Training.unity`. The [release-source commit](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/tree/725b3263182396aa090f8412123ab7e02f8288ad/Quest) pins the APK's source snapshot. |
| **Published iPhone AR 0.6.3, build 8** | [IPA, Xcode export, and matching Unity source](https://github.com/anthonyherediacc-alt/Fire-tactics-and-EMS-quest-DEMO/releases/tag/ems-ar-preview-0.6.3-inputs-20261103) | Separate project. Open the Unity source ZIP for editing. The IPA requires provisioning. The handheld pose correction passed Editor regression, and physical iPhone anchoring retest remains open. |

The [repository README](../README.md) is the starting point for released builds, project layout, and setup. Use the team snapshot for the later standalone work. Check Git status and remotes before syncing an extracted Unity project.

## Open, inspect, and verify the standalone scene

- Open `work/EMS-Quest-Preview` in Unity **6000.6.6f1** with Android Build Support, SDK/NDK, and OpenJDK. For public Quest work, follow the [project setup](../Quest/README.md#open-the-unity-project) and pull Git LFS assets before opening `Quest/`. Keep the supplied package lock, `.meta` files, and local AprilTag package.
- Select Android and open `Assets/EMS/Scenes/Station3Response.unity`. The serialized default build list still points at the legacy Quest scene, so select the standalone scene explicitly when building that app.
- Start with `Assets/EMS/Scripts/StationVehicleCrash.cs`, `StationRescueDoor.cs`, `StationDriverRescue.cs`, `StationRescuePatientPose.cs`, `VictimHandoffZone.cs`, and `StationRescueCrew.cs`. `Dock3Approach.cs` stages the scene. `Dock3Incident.cs` and `MissionFlowController.cs` own mission progression, with data under `Assets/EMS/Resources/Station3RoleFlow.json` and `Station3Mission.json`. Use `StationStoryboardOnly` where the standalone behavior must differ from the legacy app.
- For an Editor rescue baseline, start Play Mode in the standalone scene. Run `unity command script eval_file --project-path <Unity-project-path> --caller plugin --skill unity-cli --format json -- --file <driver-path>` using `work/station-rescue-playcheck.cs`. The team snapshot includes a portable copy that writes to the Unity project's `Temp/EMSVerification/Station3Rescue`. The command starts the asynchronous test. Wait for a fresh `Rescue-PlayMode-checks.txt` before interpreting the result. It stages the approach and fire suppression, then uses the ordinary grab receiver. It covers the door, pull, pause, regrip, carry, mat receipt, role switch and the EMS-only counterpart.
- The team snapshot’s `evidence/` directory retains the rescue and APK logs, captures, and package records. Inspect actual views from standing and lower angles. Use separate headset tests for input feel, audio, and frame pacing, and instructor review for clinical validity.
- If a new standalone APK is requested, use `work/station-storyboard-build.cs` as a historical recipe. Make a copy with a fresh output path, version and version code. Its current values target the old `0.1.0` build. Preserve `com.emstraining.station3`, verify the new package, ABI, signature, hash and exact source, and keep the packaged result distinguishable from the older APK. The Unity summary's total size and the on-disk APK size are separate measurements.

## Priorities and open work

- **Story continuity.** The first demonstration is a guided-linear, believable sequence at the gas station. The car strikes the service wall. Fire and EMS arrive in their vehicles. Fire assesses the incident and rescues the driver. The fire is put out and EMS prepares that same patient for transport. The learner controls looking, movement, and role actions. The standalone scene begins in the environment without manually placing the patient. Keep warehouse and free-practice mechanics separate from this demonstration.
- **Plausible interaction.** Use reachable handles, credible tool behavior, world-space controls, and feedback that makes sense from the learner's position. Respect preferences for direct hand/controller actions, accessibility, spatial audio, real-world scale, scene anchoring, and scripting over mouse automation. Preserve the virtual patient as the default. Motion tracking of a separate teammate as patient is a later experimental mode that requires its own sensor and device verification.
- **Next best standalone task.** Make the scripted solo transfer visibly supported at the sheet handles. Match crew hand position and steps to the sheet's motion, plant boots and the medic's receiving knee, and preserve the open extraction route. The combined player transfer passes scripted input. The solo sequence reaches triage, with hand contact still visibly incomplete. Clean crash finishes and floating mission UI are additional visual gaps. Keep treatment in the trainee's hands and avoid breaking the legacy practice scene.
- **Acceptance.** Compare against the 24-check rescue baseline and capture the changed part from the learner's view. Exercise Fire, EMS, and combined starts plus pause, release/regrip, role switch, and replay. On Quest 3/3S check the actual grips, movement, route visibility, spatial audio, and frame pacing when a new build and headset are available. Track those results separately from Editor checks. Training content and clinical outcomes still need instructor review.
- **Longer-term design.** The owner wants an instructor-facing scenario authoring tool for the facility's configurable training layouts and eventual Fire/EMS multiplayer. Keep the one-player cases usable with a simulated counterpart. Any future AI integration is for scenario authoring and creator-tool automation, with its scope set by the team.

## Research and continuity record

For public research and design notes, use the [Quest reference index](../Quest/Docs/README.md). Ask the maintainer for the team’s Obsidian vault. The team snapshot includes these starting notes in `research/`.

- `13 - Synthesis and Decisions/Station 3 - Stand-alone Quest showcase.md` — read **Rescue continuity revision** below the historical 0.1.0 storyboard.
- `13 - Synthesis and Decisions/Station 3 - Classroom mission and creator scope.md` and `Station 3 - Realism performance and role flow.md` — earlier scenario planning and public prototype context.
- `15 - Interaction Mechanics and MR Realism/Hand Tracking and Contact Detection.md` — sensing and contact constraints.

Use `00 - Start Here/Home.md` and `13 - Synthesis and Decisions/Active Build Decision Log.md` for the broader vault. Preserve source attribution and distinguish authored assets, team-supplied assets, external references and test evidence. After a meaningful session, append the date, exact scene or commit, what changed, verified results, remaining uncertainties and the next scoped task. A fresh chat can start from that record without reconstructing the old conversation.
