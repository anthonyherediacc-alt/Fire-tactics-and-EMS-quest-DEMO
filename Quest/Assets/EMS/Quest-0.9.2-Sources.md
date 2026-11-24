# Quest 0.9.2 — patient contact reactions

Original authored, deliberately exaggerated gestures for the owner's playful interaction demo: 1.3-second head/neck/forearm/wrist startle, smaller wrong-site recoil, 1.8-second repeat cooldown. No downloaded animation added. Supplied patient provenance remains in Models/TeamPatient/ASSET-SOURCES.md. Recorded human radio sources are credited separately in Resources/Audio/Incident/README.md and SOURCES.json; no text-to-speech is included.

Implementation references consulted 2026-11-09:

- Unity manual graph evaluation: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Playables.PlayableGraph.Evaluate.html
- Unity event execution order: https://docs.unity3d.com/6000.0/Documentation/Manual/ExecutionOrder.html
- Animation layering alternative considered: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/animations/animationlayermixerplayable
- Live Obsidian: `15 - Interaction Mechanics and MR Realism/Patient Reactions and Animation.md`; owner instruction overrides earlier subdued-presentation proposals for this demo.

The existing manual clip mixer evaluates the base pose, followed by bounded joint offsets. Previous offsets are restored before the next evaluation, including for unkeyed joints. Pause freezes the timeline; new practice resets it. Pelvis, supported torso/legs, patient anchor and UI are unchanged. This is visual feedback, not a clinical pain response, outcome or score.

Inputs: Inspect + index trigger at wound; cuff/oximeter wrong-site ray activation; deliberate held stethoscope/penlight trigger within the authored 5.5 cm wound contact volume. Empty rays, occluded rays, distant held tools, paused/input-blocked cases do not react. Untracked bare-hand touch is not implemented. Quest real-hand depth occlusion remains separate pending work.

The wound tap volume is 6 cm for usability, larger than the rendered lesion. Its selection marker uses the visible wound surface instead of the top of the tap sphere. Clothing surface measured at local Y 0.2589 m near the wound; stored surface target is Y 0.26 m. Neither is a measurement of a real patient.

## Stethoscope comfort

Owner device feedback supersedes the previous short physical-length preview. Earpieces stay at the headset-relative ear pose; tube length extends with the demo reach and has a small hanging curve. The default Reach assist uses an explicit chest-target ray and aligns the disc automatically, within 2.5 m of the learner. Its eight-second observation records `assisted-ray`, never direct-contact technique. Reach assist can be disabled in the floating panel for the existing near-contact path.

Headset/ear geometry reference: https://multimedia.3m.com/mws/media/1391345O/3m-littmann-stethoscopes-product-manual.pdf . The extended demo tube and assistance are interaction accommodations, not manufacturer dimensions. Original procedural geometry, no commercial model copied.

## Listening, radio and virtual lights

Heart/breath listening is original illustrative synthesis with clearer level/harmonics, not an approved diagnostic recording. It does not fabricate findings or infer a diagnosis. The separate recorded-radio/siren layer ducks during listening. Scene intensity High/Low/Off is controlled from the floating palette and suspends on Pause. Human recording source words are unrelated to this patient's authored case; no TTS, voice cloning, live radio reception or transmission.

Red/blue beacons and warm-white headlights are original virtual light rigs anchored relative to the placed patient. They illuminate virtual geometry only, not real-world surfaces in passthrough. No vehicle mesh or external lighting asset copied.

## Patient voice and controller help

Recorded-human patient takes and the owner's MyLeg.mp3 are documented in Resources/Audio/Patient/README.md and SOURCES.json. The original MyLeg.mp3 bytes are unchanged; every ten running-simulation seconds, paused with the simulation and reset on new practice. One positional source follows the actual head bone; no cloned or generated voice. The supplied comedic line has user-provided provenance, not a CC0 claim.

Official Meta Touch Plus meshes, textures and authored Animator controllers from Meta XR Core SDK 207.0.1 are credited in ThirdParty/MetaTouchPlus/SOURCES.md and LICENSE.md. Meta XR Interaction SDK Essentials 207.0.1 supplies UI Set tooltip prefabs and ActiveStateTracker. The existing OpenXR rig remains. The EMS adapter supplies action labels, Unity Input System parameters and near-body/head-direction/idle visibility rules; it does not recreate controller geometry or Meta tooltip visuals. This is not a private Horizon OS system overlay. Readability/proximity comfort still requires headset acceptance.
