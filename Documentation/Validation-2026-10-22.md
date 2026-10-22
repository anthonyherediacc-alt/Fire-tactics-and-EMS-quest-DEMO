# Ground demo validation — October 22, 2026

Runtime source: `f4d24a0`. Unity 6000.6.6f1, AR Foundation/ARKit 6.6.2, URP 17.6.0. The Mac workflow compiles the frozen Xcode export whose SHA-256 is `e540053235268bb471b1b0786e49848bf925e53aaeb58fbd577fda855c8a3b9d`.

| Check | Result and limit |
|---|---|
| Unity C# compilation | Passed. |
| Scenario checks | 10 passed. |
| Placement checks | 9 passed with Editor test providers; not a device tracking result. |
| Registration math | Known rigid transform/scale recovered; invalid, collinear and reflected-data cases checked. |
| Setup repeatability | Two consecutive runs kept the patient child count and prefab GUID. |
| Transparent preview | Saved material has the required transparent keyword and render queue; included by scene reference. |
| Patient shader | No Unity shader errors reported. |
| Final iOS export | Succeeded, 0 errors, 3 warnings, 12.23 seconds for the incremental export. |
| Native Mac compilation / IPA | See the linked GitHub build result; this record does not substitute for the workflow status. |
| Visual realism | Not accepted. Missing textures, flat skin/eye/hair treatment, stiff arms/hands and development wound edges remain visible in close-ups. |
| Ground drift / relocalization | Not tested on iPhone. |
| Hand/object contact occlusion | Not tested on iPhone. |
| Ten-minute thermal/performance session | Not performed. No achieved mobile FPS claim. |
| Dummy registration | Math tested; real acquisition/fit/pose not validated. Digital reference points still require review. |
| Selective dummy replacement occlusion | Not implemented. |
| Placement after a full restart | Not implemented; current-session anchors only. |

The final export warnings concern future collision pre-baking on two legacy meshes, unavailable Windows `xcrun` for reference-image-library baking, and the Editor automation package being disabled in the player. This demo does not use reference-image tracking or a runtime automation connection. They did not fail export.

Active patient rendering in Editor: 10 renderers, 36,923 submitted mesh vertices and 65,388 triangles, including the duplicated development wound surface and contact shading. These counts are not a device-performance measurement. The transparent placement preview is a separate temporary cost before locking.

## Captured Editor views

These are programmatic renders from the Windows Editor. They show the supplied character with development materials; no image has been retouched or presented as an iPhone camera capture.

![Overview and controls](Images/Ground-final-ui.png)

![Patient assessment angle](Images/Ground-patient-side.png)

![Face close-up](Images/Ground-face.png)

![Wound close-up](Images/Ground-wound.png)

## Next physical test

Install the versioned IPA with your provisioning identity. Run Ground Placement without a dummy, keep the real camera view visible, and compare the head/wound/heels against taped room reference marks during a walk-around, look-away/return and ten-minute session. Record device, iOS, quality preset, room lighting, duration, observed drift, frame-time behavior and heat. Reset must retain placement; cancel and failed reposition must preserve the original; tracking loss must pause/hide rather than recenter.

For realistic artwork, obtain the teammate's packed Blender file and all mapped skin/clothing/eye/hair textures, plus a relaxed supine pose, exposed thigh/wound art, facial controls and approved recordings. Do not mark the realistic-patient milestone complete based on these development renders.
