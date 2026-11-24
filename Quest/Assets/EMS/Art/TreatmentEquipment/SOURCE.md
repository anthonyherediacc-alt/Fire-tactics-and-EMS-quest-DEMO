# Original free Blender treatment tools

Created locally for the EMS Quest prototype with scripted Blender modeling. No paid generation, no copied third-party mesh and no product photograph texture. Dimensions and unseen geometry are authored approximations, not manufacturer measurements. These are unbranded visual props; they are not validated clinical devices or an assessment of real technique.

- `Treatment-Tools-Editable.blend`: editable parts at their local neutral origins, plus a preview studio with arranged copies. Select the relevant collection when exporting; the studio copies are for rendering only.
- `BlenderOxygenMask.glb`: open-backed shell, seal, valves, reservoir, inlet, separate loose/worn straps. Runtime selects one strap state. The supplied patient's facial proportions determine the Unity fit.
- `BlenderTourniquet.glb`: loop, buckle, stabilization plate, windlass with its pivot, retention clips, pull tab and writeable strap. Unity replaces the loose loop with a skinned band fitted to the thigh.
- `BlenderFoldedBlanket.glb`: separate rounded cloth layers, hems and a storage band. Unity generates the deployed drape from the current patient's garment; that drape is not included in this static GLB.
- `Treatment-Tools-Preview.png`: Blender geometry preview, not a headset screenshot.
- `model-report.json`: triangle counts, sizes and SHA-256 hashes.

Generation script: `work/quest-natural-interaction/create-treatment-models.py`. Runtime code: `EMSTreatmentFit`, `EMSCuffSurface`, `EMSBlanketSurface` and `EMSPhysicalStation`. Transparent polymer has a dedicated URP shader using the existing environment-depth occlusion path. Device transparency/occlusion still requires headset verification.

## Visual references and rights

The following are visual references only. Their photographs, logos and manufacturer claims are not embedded in the models, and no permission to redistribute those images is asserted.

- [Intersurgical high concentration oxygen masks](https://www.intersurgical.com/products/oxygen-and-aerosol-therapy/high-concentration-oxygen-masks): primary product structure reference, including a clear facepiece, seal and reservoir.
- [Henry Schein product photograph](https://www.henryschein.co.uk/p/intersurgical-adult-high-concentration-oxygen-mask-with-tubing-singles/res552): inspected the public photograph for shell, valve, elastic strap and connector arrangement. Local research copy: `work/quest-natural-interaction/model-research/oxygen-mask-reference.png`. Not packaged with the exported models.
- [North American Rescue C-A-T product page](https://www.narescue.com/all-products/combat-application-tourniquet-c-a-t-tb.html): primary structural reference for webbing, buckle, windlass, retention clip and time strap.
- [One Shear product photograph](https://www.oneshear.com/products/nar-combat-application-tourniquet-c-a-t-gen7-tactical-black): inspected public photograph for component relationships. Local research copy: `work/quest-natural-interaction/model-research/tourniquet-reference.jpg`. No branding copied; not packaged with the models.
- Blanket is an original generic folded-cloth interpretation. It is not a reconstruction of a named commercial thermal product.

The oxygen source/flow controls, full two-hand strap threading and real cloth mechanics are not represented by these geometry files. The current simulation remains an authored, ungraded prototype. Exact Scottsdale protocol adoption and instructor review remain pending.

## Verification

The three GLBs passed 20 export/reimport checks. `Unity-treatment-fit-test.txt` records the current Editor checks for native grip/release, fitted face placement, skinned wrapping, blanket deployment/removal, wrong-site rejection and anchor preservation. The accompanying `mask-fitted-*.png`, `tourniquet-fitted.png` and `treatments-applied.png` are Editor captures. The reservoir curve is adapted for a supine patient, and runtime face/blanket fitting is specific to the supplied virtual rig. Headset acceptance and a released APK are still pending.

The owner has requested that the 3D virtual patient remain the default mode. Teammate body tracking is a later separate mode, after default-mode patient/tool work is finished; it is not supplied by this model bundle.
