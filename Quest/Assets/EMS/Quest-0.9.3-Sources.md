# Quest 0.9.3 — audio recovery and depth integration

The audio assets and credits are unchanged from Quest-0.9.2-Sources.md and the Resources audio provenance. No TTS was added. MyLeg.mp3 remains the owner's supplied file.

EMSQuestAudio restores Unity's listener/output at Play, focus/resume and audio-device changes. All 61 Resources clips preload. Sources remain spatial for patient/incident sound; illustrative stethoscope synthesis retains its existing unreviewed-demo status. Scenario Pause still stops sound and freezes the repeating patient cue.

- https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiosettings/mobile/startaudiooutput
- https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiosettings/mobile/stopaudiooutputonmute
- https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiorenderer

Environment-depth integration uses AR Foundation / Meta OpenXR and the credited Unity sample math under ThirdParty/UnityAROcclusion. Hands are retained in depth. Runtime readiness/freshness guards make the virtual content remain visible if usable depth is absent. Soft/Hard/Off are in the floating Room setup drawer. Desktop synthetic-depth checks are not evidence of headset alignment or sustained performance.

Physical-patient groundwork is experimental and disabled. Unity Inference Engine 2.6.1 and Keijiro AprilTag 1.0.3 dependencies are included in the source project; their package licenses apply. The npm AprilTag archive SHA1 is 42f34692ce242bb4a1d9c40963a4349c08667a44. The historical OpenXR pose adapter is original app interop. RGB camera capture is disabled. No external-patient tracking or either physical-body display mode is delivered in this version.

- https://github.com/keijiro/jp.keijiro.apriltag (BSD-2-Clause)
- https://registry.khronos.org/OpenXR/specs/1.0/man/html/xrLocateSpace.html
- https://registry.khronos.org/OpenXR/specs/1.0/man/html/xrConvertTimespecTimeToTimeKHR.html

See the live Obsidian Active Build Decision Log and Quest physical patient tracking report for implementation status and unresolved capture-time camera alignment. No raw camera images were captured for the research.
