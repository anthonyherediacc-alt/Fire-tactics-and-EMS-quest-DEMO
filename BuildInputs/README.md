# EMS AR Preview 0.5.1 build inputs

The new workflow compiles the exact Unity 6000.6.6f1 iOS export identified in `ems-ar-preview-0.5.1.json`. It verifies the release asset SHA256 and app version before building on macOS with Xcode 26.3. The manifest also identifies the corresponding complete Unity source ZIP.

These private release assets were produced from `EMS sim`, the new AR Mobile template project. The older Assets tree on this branch is historical and is not re-exported by this workflow. For the current Unity project, use the source archive identified by the manifest. It includes patient textures, facial target provenance, editable animation clips, and the source conversion script.

The output IPA has ad hoc signatures verified after ZIP round-trip. It must be provisioned and re-signed for the user's iPhone by Sideloadly or an Apple development workflow. No Apple account credentials are stored in this workflow. Mac compilation and signature verification do not establish physical-device AR correctness or clinical validity.
