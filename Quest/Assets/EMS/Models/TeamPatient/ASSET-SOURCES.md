# Patient visual asset provenance — 0.5.1

The supplied patient mesh, skeleton, weights and fitted clothing are retained. Original skin, eye, hair, eyebrow, clothing, shoe, teeth and tongue texture filenames were recovered from the official MakeHuman system asset pack. Thirteen images are retained; ten are used by the eight visible patient meshes. Per-file hashes and archive paths are in texture-provenance.json.

Sources, checked 2026-11-02:
- System asset pack (CC0): https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html
- Download: https://files2.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip
- Core asset license: https://static.makehumancommunity.org/about/license.html
- Eyelid target pack: https://static.makehumancommunity.org/assets/assetpacks/faceunits01.html
- Download: https://files2.makehumancommunity.org/functional/faceunits01.zip
- Target records name Mika Suominen as author and CC0 as license; see faceunit-provenance.json.
- Target format reference: https://static.makehumancommunity.org/mpfb/docs/assets/concept_targets.html

The runtime uses eyeBlinkLeft and eyeBlinkRight. The reference GLB also retains browDownLeft/Right for future review, but they are not driven by the prototype. Target deltas were converted from MakeHuman coordinates (x,y,z) to Blender (x,-z,y), scaled by 0.1 to match this source patient's meter units, evaluated through its original mesh modifiers, and transferred only after all 8,456 exported body vertices matched the existing mesh exactly. The maximum eyelid delta is 0.012614 m before the patient's small scene normalization. Setup rejects an eyelid delta above 0.02 m.

The original Blender file was opened read-only and never saved. See Tools/Patient/RebuildFacialReference.py and the accompanying target files for the reproducible conversion. The original source .blend is separately supplied by the project owner and is not duplicated here. The target-format reference informed the implementation; MPFB application code was not bundled in this project.

EMS/PatientSurface samples original UV textures, clothing normal and ambient-occlusion maps, preserves the registered injury overlay, and respects eye/hair/eyebrow alpha. Eye alpha removes the transparent outer shell; the visible iris uses the same lit surface shader. This is a simplified mobile eye material, not a refractive eye simulation. Material textures use compressed mipmaps, capped at 2,048 pixels.

Five short blinks are authored per 24-second clip. These are visual animation events, not a physiological or clinical measurement. The underlying body movements are restrained authored Unity clips, not recorded motion capture. Facial speech, voice performance, self-contact and clinical cue validity remain review work. The desktop visual check does not prove iPhone AR tracking or device performance.
