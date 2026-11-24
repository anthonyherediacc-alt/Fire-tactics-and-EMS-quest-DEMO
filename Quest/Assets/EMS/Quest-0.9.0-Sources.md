# Quest 0.9.0 equipment provenance

Original application code and generic equipment geometry, 2026-11-09. No branded equipment meshes, manufacturer artwork or new diagnostic recordings were downloaded or redistributed.

- [Littmann Classic III product reference](https://www.littmann.com/en-us/home/f/b00037556/): chestpiece, flexible tubing and binaural construction; listed models have a 69 cm overall length. Our generic prototype uses a 50 cm flexible tube plus an approximately 19 cm binaural section. It is not a dimensionally exact product replica.
- [OMRON HEM-RML30 manufacturer manual](https://www.omron-healthcare.com/storage/5334224-2e_web_im-hem-rml30-e-en-05-09-2024.pdf): cuff, hose and attachment construction reference. Our fitted 11 cm cloth overlay follows the supplied clothed character; it is not clinically validated cuff sizing or a demonstration of correct cuff placement over clothing.
- [Müller et al., Position Based Dynamics (2006)](https://matthias-research.github.io/pages/publications/posBasedDyn.pdf): position projection informs the original bounded visual cable. No third-party simulation code is copied. Gravity, bending and the torso envelope are visual approximations, not calibrated forces or contact measurements.
- [Unity Mesh.SetVertices](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/mesh/setvertices): dynamic mesh updates. Installed Unity 6000.6.6f1 APIs are authoritative for compilation. Arrays are bounded; meshes are explicitly released.
- Installed Unity XR Interaction Toolkit 3.6.1 / Input System 1.20.0 supply controller poses and rays. Penlight validation uses a direct held pose, pinned eye identity, range, cone, front-side and obstruction gates. These engineering tolerances and the shortened timer do not establish clinical technique.

The fitted cuff clips an original fabric surface from the supplied patient sleeve and preserves its bone skinning. It inherits the supplied model's rights status; see `Models/TeamPatient/ASSET-SOURCES.md`. Existing patient textures/morphs and fonts/audio retain their existing credits. No rights to all teammate geometry are inferred from the CC0 status of the texture pack.

The display values are immutable authored scenario snapshots, not physiological measurements. Pupil response is not authored. UI tones remain opt-in; stethoscope audio remains a synthetic rate cue. On-headset comfort, stereo/performance, room alignment and clinical review remain pending.
