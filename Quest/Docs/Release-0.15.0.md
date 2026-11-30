# Station 3 · Gas station crash

Release 0.15.0 (Android version code 13) combines Fire and EMS in one guided Quest 3 / 3S exercise. Fire spreads from a crashed car to nearby stock. The driver has an open left thigh fracture and mixed-depth burns to the left hand and face.

## Run the class demonstration

1. Launch **EMS Quest Preview**, place the patient on the floor using the index trigger, then open **Station 3** on the floating menu.
2. Select **Full-size gas station** for the immersive scene or keep passthrough for the tabletop approach. In the full-size scene, the left stick walks and the right stick snap-turns. The next-location control also works for a stationary demonstration.
3. Choose **New mission · play both roles**. Follow the forecourt, store entrance and service aisle to the crash. Aim the nozzle at each burning area and hold the index trigger. The water follows gravity, and the active fire zones respond where the stream lands.
4. Release the patient to EMS and use **Switch to EMS**. Control the simulated leg bleeding with a dressing or tourniquet, obtain a fresh pulse, breathing or vital-sign finding, then request transport on the radio. Give the final handoff to open the debrief.

**Fire only** and **EMS only** use a simulated counterpart. The combined route has one planned role change. The report records the incident, handoff and outcome on one scenario clock. The exercise uses an authored demo sequence and awaits instructor evaluation.

## Edit the exercise

Open **Tools → EMS → Scenario Studio** in Unity. Edit the route landmarks, prompts and timings, then save the mission revision. The headset loads the mission packaged into its APK.

Under **Creator tools**, preview an offline example or enter a session-only OpenAI or Anthropic key and request a preview. The editor accepts two kinds of proposed edits: local waypoint guidance and exercise timings. Review the proposed changes before applying them. A reviewed edit can be saved as a reusable tool. The provider’s own key permissions apply to any use of the credential outside the Studio.

## Verification for this classroom build

Unity checks passed for 36 mission cases, 19 stationary movement and tracking checks, 14 movement and stream physics checks, 22 offline creator checks, and 278 existing interaction checks. The movement tests drive the three approach legs with simulated stick input. The burn test rotates the rendered wrist and verifies the marked skin moves while retaining its original texture coordinates. These results cover Unity Play Mode and the editor. Headset comfort, device frame timing, speaker output and instructor review require in-person testing. Live provider calls were not exercised.

## Reproduce the checks

Open the training scene in Unity Play Mode. From the project directory run `./Tools/Verification/Run-StationChecks.ps1` in PowerShell with the Unity CLI available. The runner writes receipts and mission captures to `Temp/EMSVerification/Station3`. The creator checks use offline test responses. Existing hands, grabbing and treatment regression cases are available through `./Tools/Verification/Run-PlayModeChecks.ps1`.

The team-supplied scene, car and third-party artwork have credits in [Station 3 sources](../Assets/StreamingAssets/Station3Credits.txt). The private team assets require a rights review before public distribution.
