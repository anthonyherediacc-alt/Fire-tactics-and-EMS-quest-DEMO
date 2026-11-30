# Station 3 · Realism and performance

Quest Preview 0.16.0 is the gas station classroom build. Place the patient, open **Station 3**, and choose **Full-size gas station** for joystick movement or retain the compact approach in passthrough. The full-size choice takes effect when the mission begins and uses the Quest boundary. The former warehouse is archived in editor assets.

## Run the scenario

1. Choose both roles, Fire only or EMS only. In the full-size station the left stick walks and the right stick turns by default. Follow the storefront and delivery signs. Selecting the next landmark also works.
2. Aim at the burning zones and use the index trigger on the nozzle. Haptic feedback accompanies initial water contact when a Touch controller is active.
3. Give the Fire handoff and switch to EMS. Control simulated bleeding, reassess, request transport and give the final handoff.

## Adjust the session

The Station 3 briefing has an **Accessibility** button. It provides a larger world-space panel, optional authored dispatch and handoff captions, caption size and backing, and neutral role accents. The actions also have text labels. The same menu can swap movement and turning sticks, choose a movement vignette, and switch the nozzle between hold and toggle. These options apply to the Station 3 exercise. The caption system uses the authored scenario events.

## Author and profile

The rebuilt Blender forecourt is editable under `Tools/Authoring/Station 3 forecourt.blend`. Use the [procedural dressing reference](Station-3-dressing.md) to tune the occupant profile, protected route, mounting priority, surface wear and station lighting. Read the research and hardware rubric in [Modern Quest game standards](Modern-Quest-game-standards.md).

Adjust route landmarks and mission timing in **Tools → EMS → Scenario Studio**. Edit walk speed, stick thresholds, snap angle, vignette fade and nozzle contact pulse in `Assets/EMS/Resources/Station3Controls.json`. The report preserves the role, gate and handoff events on the case clock.

Use the same route, workload, display rate and graphics preset on Quest 3 and 3S when comparing builds. At 72 Hz the frame budget is 13.89 ms. Capture app CPU and GPU p95, presented FPS, stale frames and thermal behavior across the forecourt, aisle, burning vehicle and active bedside care. The Unity project includes profiler markers for room collider changes, locomotion, stream simulation and wound fluid. [Meta testing and performance analysis](https://developers.meta.com/vr/documentation/unity/unity-perf/) · [OVR Metrics documentation](https://developers.meta.com/vr/documentation/unity/ts-ovrstats/)

From the project root, run `./Tools/Verification/Run-StationChecks.ps1` with the Quest scene playing and the Unity CLI available. Receipts and scene captures are written to `Temp/EMSVerification/Station3`. See the team and third-party [Station 3 credits](../Assets/StreamingAssets/Station3Credits.txt).
