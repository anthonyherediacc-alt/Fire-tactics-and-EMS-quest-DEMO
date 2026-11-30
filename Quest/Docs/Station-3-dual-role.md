# Station 3 dual-role incident

The existing gas station and the driver remain the shared incident. One learner starts as Engine 3 or Medic 3. The combined exercise supports leading Fire, handing over and changing to EMS in the same run. In each solo exercise the other crew follows scripted actions on the case clock.

## Play

- **Fire only** starts by the engine in the forecourt. Use **Tactics** to make a size-up decision and move through the station toward the vehicle. Aim and use the trigger on the hose. The tactile pulse marks initial contact with a burning zone. When the fire is clear, use the amber rescue-sheet handles or request crew assistance. Release over the triage mat. In the Fire-only run the scripted EMS crew continues to transport.
- **EMS only** starts near the ambulance in the warm zone. Read the shared transfer-route sign and choose a staging action from **Tactics**. The scripted Fire crew suppresses the burning zones on the same clock. Receive the driver on the mat, then assess, treat, reassess and hand off for transport.
- **Combined** starts at the Fire stage. After the mat confirms receipt, switch to EMS. The wreck, station, and blood already deposited on the floor stay tied to the original incident. The patient, treatment targets and injury graphics move with the rescue sheet.

The full-size scene uses the physical Quest boundary and the thumbsticks. In compact passthrough, the assist action records the virtual transfer while preserving the registered body position.

## Extend the scenario

`Assets/EMS/Resources/Station3RoleFlow.json` defines the role staging markers, arrival and intervention times, and the available choices in each pocket. The mission clock remains authoritative in `EMSCase`. `Dock3Incident` keeps shared heat, casualty access and handoff state.

| Unity type | Owns |
| --- | --- |
| `ScenarioRoleManager` | Starting role, current lead, counterpart, and role visibility |
| `MissionFlowController` | ArrivalSizeUp, PrimaryObjective, VictimHandoff and IncidentStabilized phases, choice outcomes and snapshots |
| `StationRoleCue` | FireInteractable, EMSInteractable or SharedClue marker on a world object |
| `VictimHandoffZone` | Grip tracking, constrained sheet travel, trigger-volume receipt and controlled lowering |
| `StationRolePresentation` | Staging vehicles, role placards and spatial phase signals |
| `CaseReport.stationMetrics` | Response seconds, recorded safety choices, and simulated patient score |

The same accepted handoff method receives the manual sheet transfer and assisted transfer. Choosing an alternate tactic can shift fire exposure, support timing, or which safety checks are recorded. Progress remains recoverable. The authored patient score describes case state for this exercise. Clinical competency and real-world survival need separate validation.

The role flow uses guidance from spatial VR game design and the user's dual-role brief. The station, characters, UI, engine kit and choices are original to this project. The engine's general proportions are informed by manufacturer specifications. [Pierce pumper specification](https://www.piercemfg.com/hubfs/FDIC%202025/Spec%20Sheets/Pumpers/40659/EnforcerTM%20Pumper.pdf) · [Rockstar launch gallery](https://www.rockstargames.com/VI/launch-gallery)
