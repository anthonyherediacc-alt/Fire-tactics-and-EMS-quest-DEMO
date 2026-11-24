
## Team patient model — October 19, 2026
The scenario now uses the teammate-supplied `VR Fire Tactics (Caucasion Male) (1).blend`, converted into `Assets/EMS/Models/TeamPatient/TeamPatient.glb`. It is face-up, scaled to 1.75 m, with a combined surface collider for thigh wound placement. The former Quaternius patient is inactive.

The source contains a skeleton; `TeamPatient_Rigged.glb` preserves it separately. The current scenario uses a static evaluated mesh, not animated breathing. Original Blender source is unchanged.

The Blender file refers to external MPFB skin, clothing, eyes, hair and mouth textures that were not included. Current colors are temporary flat materials. For the intended appearance, the teammate must pack resources in Blender and resend the saved file. Model authorship is credited to the teammate; upstream asset licensing still needs confirmation before redistribution outside the team.

Editor checks: scenario logic and Play mode verification passed. Patient orientation was visually checked, with the wound placed on the front thigh. iPhone appearance and performance require device testing.
