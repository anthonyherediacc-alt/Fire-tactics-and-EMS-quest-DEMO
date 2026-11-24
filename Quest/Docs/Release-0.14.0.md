# Quest 0.14.0

The trainee leads bedside care. Open **Team** on the floating equipment panel to assign a pulse check, respiration count or gauze handoff. The partner acknowledges the assignment in text, performs it, and reports back. The trainee can keep treating the patient throughout. Orders, cancellations and reports are timestamped in the encounter log.

**Speak order** uses the headset's local Android speech recognizer when available. Review the proposed task and press **Confirm order** to send it. Menu orders work with controller pointers and tracked hands. The app requires no API key for crew orders.

The default fracture patient generates movement procedurally from his supine pose, responsiveness, contact and limb constraints. Wound contact can produce a sharp head turn, upper-body recoil and free-arm withdrawal. He guards the injured side and braces on his right hand to retch. The injured leg stays supported while the learner can still move it. The scene includes a passive reservoir oxygen mask and a separate squeezable bag-valve mask. An aligned mask can produce visible chest rise.

Blood leaves the wound in pulses and slower flow between them. Its source follows the thigh, while blood that already landed stays on the floor. Holding pressure attenuates the flow. Accepted hemorrhage control stops further emission, and the existing stains remain. The visual does not estimate a volume of blood loss.

## Verification

Unity Play Mode passed 278 checks across 13 suites, including clip-free recoil, pulse-dependent blood flow, contact-driven limb selection, skin deformation, floor support, wound registration, gauze and windlass use, ventilation feedback, floating UI and delegated orders. The shoulder turn moved the head about 16 cm sideways and 16 cm upward in the tested pose. The supporting hand remained on its floor target throughout the heaves. In a zero-clip contact test, both the head and the free forearm changed orientation by more than 20 degrees while the injured ankle remained still.

The ARM64 Android package uses version code 12. Detailed local build checks are in [the verification record](release-verification-0.14.0.json). Headset comfort, optical input under occlusion, local speech availability, and instructor assessment of the case remain open for in-person testing.

## Credits

The partner uses the team's existing rigged human with an authored kneeling pose. [Character asset provenance](../Assets/EMS/Models/TeamPatient/ASSET-SOURCES.md)

The patient asset's license and sources accompany the project. Unity XR Hands supplies the articulated hand assets. The bag-valve mask, patient motion, crew logic and speech bridge were authored for the prototype. [Patient sources](../Assets/StreamingAssets/PatientCredits/SOURCE.md) · [Hands and airway sources](../Assets/StreamingAssets/HandAndAirwayCredits/SOURCE.md)

