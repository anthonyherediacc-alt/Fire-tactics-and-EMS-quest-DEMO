# Patient model sources

Downloaded 2026-10-19 from https://github.com/UMRAM-Bilkent/supine-human-model
Pinned commit: 728f23ab5eb9d6cb2c8fb39acb3440bd81db0d3e

Original character: Quaternius. Prepared/posed version: UMRAM, Bilkent University.
License: CC0 1.0 Universal; full text retained in LICENSE.txt.

- human_posed.glb: static mesh used in the scene, 1,578 triangles observed after Unity import.
- human.glb: original rigged source retained for future animation; not used in the active scene.

Source files are unmodified. The Unity scene scales the posed mesh to 1.75 metres, rotates it supine, applies a generated skin-colour material and places a wound marker using a mesh-surface raycast. The model is stylized and not an anatomical reference. No animation from the source is represented as an assessment response.

SHA256:
human_posed.glb E0098C68B09FC10EC3E5BB29DA8986DE073C6915DF29F14A99C3C22F99823B78
human.glb CE4D543E82E455D5A1253798C9759F12B9EEC74929DDBCA464447EEAA3A42C5D

Other sources reviewed:
- https://opengameart.org/content/animated-human-low-poly — original Quaternius posting, CC0; rigged and animated. Not downloaded separately.
- https://quaternius.com/packs/universalbasecharacters.html — newer humanoid base characters, FBX/glTF and average 13k triangles advertised. Useful candidate for a later animated patient; not included, purchased or imported.

Importer: Unity glTFast (com.unity.cloud.gltfast 6.20.0), installed through Unity Package Manager. Package license retained by the package.
https://github.com/Unity-Technologies/com.unity.cloud.gltfast
