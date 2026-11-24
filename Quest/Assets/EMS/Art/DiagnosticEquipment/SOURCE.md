# Free Blender diagnostic equipment

Original unbranded reference modeling for the EMS Quest project, 2026-11-16. No paid generation service, generated reference image or downloaded third-party mesh was used in these five models. Product photographs were inspected for structure, not embedded as textures or copied logos. Hidden surfaces, colors and dimensions are authored approximations, not exact device reconstructions.

- `Diagnostic-Tools-Editable.blend`: named source parts at neutral local origins plus separate preview copies.
- `BlenderPulseOximeter.glb`: upper/lower shell, rear hinge, concave silicone finger beds, sensor windows, lid screen and button. Runtime derivative groups lid parts around the actual rear pivot; the readout moves with the lid.
- `BlenderPenlight.glb`: turned body/lens collar, recessed lens/reflector, pocket clip, tail switch and grip grooves. Runtime keeps the existing non-contact illumination behavior.
- `BlenderBPMonitor.glb`: automatic monitor with display, handle, controls, hose socket, rear boot/vents and rubber feet. This does not replace the current automatic interaction with an unsupported manual aneroid procedure.
- `BlenderDressing.glb`: five absorbent layers, bound edges and subtle cloth creases. Generic virtual gauze pad, not a branded emergency dressing or measured wound-care device.
- `BlenderTransportRadio.glb`: housing/battery, screen, keypad, speaker grille, side PTT/ribs, antenna, channel/volume knobs, emergency button and belt clip. Only the existing transport request is functional; other modeled controls are visual.
- `ClothWeave.png`: original 256-pixel procedural weave tile, authored in Blender and used in the dressing/cuff materials. No manufacturer image content.

The GLBs are metre scale and animation-neutral. Unity derivatives combine static parts by material while retaining the clip hinge and key functional parts. Renderer counts, triangle counts and hashes are in the import/model reports. Inspect native Unity captures as well as the Blender preview: a source render alone cannot prove shader orientation, readable displays, patient attachment or headset performance.

The live importer explicitly refreshes reused mesh graphics buffers after copying serialized geometry. This avoids an observed mismatch where CPU geometry had the corrected liner but Unity still drew its old shape. The finger trough is above the lower shell and the optical windows remain visible. Runtime cuff tubing follows an outer sleeve edge, uses a visual clearance envelope after limb posing, and rests above the equipment tray while loose. Additional rigid collision proxies cover the mask strap/reservoir and tourniquet loop; these are approximate prop interactions, not flexible-material simulation.

## Reference sources

1. American Diagnostic Corporation, [Diagnostix 2100](https://www.adctoday.com/products/2100). Front and in-use photographs informed the clamshell, hinge, finger-bed and display arrangement. The prototype uses its own colors, authored geometry and simulated display.
2. American Diagnostic Corporation, [Adlite Pro 355](https://www.adctoday.com/products/355). Photograph informed the turned barrel, lens collar, clip and tail-control silhouette. No branding or product claims included.
3. American Diagnostic Corporation, [ADView 2](https://www.adctoday.com/products/adview2). Photograph informed the carried automatic-monitor form and separate hose connection. Prototype geometry/size/layout differ and do not simulate that product's full functions.
4. Motorola Solutions, [APX 6000 reference page](https://www.motorolasolutions.com/en_xu/products/project-25-systems/project-25-radios/discontinued/apx-6000.html). Photograph informed generic radio anatomy: antenna, knobs, PTT, display and keypad. No Motorola branding, firmware, communications or product replication is included.

`reference-manifest.json` records exact image URLs, access date and working-copy hashes. Reference photographs are not bundled because no redistribution license was asserted. An existing CC0 Innerscene manual BP asset was inspected and retained as a research candidate; its bulb/gauge does not match this automatic-monitor interaction, so no part of it was used here. Generic folded gauze follows the existing Obsidian dressing interaction research; a North American Rescue reference download failed certificate validation and was not used as a photograph source.

All clinical readings and treatment effects are authored demo values. Models, release-to-attach assists, cloth fit and shortening of acquisition time are not medical-device validation or proof of technique. Physical Quest comfort, performance and registration remain separate acceptance checks. This bundle is local next-build work, not a newly released APK.
