# Quest open fracture patient

For Quest preview 0.11.0, the project added skin-fold and knuckle detail, separate nail surfaces, shirt folds, and a layered open left femoral fracture. The bone geometry, wound and wet surfaces are authored for this simulation. The floor spill has an independent world-space position. The Unity rig retains three patient clips. Source-model details for the preceding Blender study follow.

# Replacement patient source and adaptations

Character and original textures copyright 2024 Avatar SDK. Model 5 supplies the body, head, hair, shoes, T-shirt, expression shapes and skeleton. Model 3 supplies the jeans. Both came from the publisher's Unity rendering sample at revision `7c0e72b8ec285adc2ea579c40df030ef191f8fbc`. The included license notice is also embedded in the Blender file. [Model 5](https://github.com/avatarsdk/metaperson-unity-rendering-sample/tree/7c0e72b8ec285adc2ea579c40df030ef191f8fbc/metaperson_rendering_builtin/Assets/AvatarSDK/MetaPerson/RenderingSample/Models/model5) · [Model 3](https://github.com/avatarsdk/metaperson-unity-rendering-sample/tree/7c0e72b8ec285adc2ea579c40df030ef191f8fbc/metaperson_rendering_builtin/Assets/AvatarSDK/MetaPerson/RenderingSample/Models/model3) · [Publisher license](https://github.com/avatarsdk/metaperson-unity-rendering-sample/blob/7c0e72b8ec285adc2ea579c40df030ef191f8fbc/LICENSE)

The FBX characters were imported locally into Blender. The jeans were refitted from their original bind pose and skinned to the new patient's skeleton. The T-shirt texture was recolored using a neighboring area of the source knit to make a plain shirt. Materials were rebuilt from the source maps. The face, gaze, fingers, right knee and resting posture are posed for the scene. No new photographs or synthesized faces were used.

The thigh tissue, tear fibres, blood, stain masks, floor, standing camera and lights derive from the project's previous authored Blender study. The injury was fitted to the new leg and a recessed lining was added at the tear. The previous study used the team's patient garment as its authoring reference. References for the anatomical interpretation are credited in anatomy-reference-manifest.json.

These previews are static Blender renders. The paired standing views use the same camera transform, lens and studio lights. The kneeling camera looks at the face from the shoulder. The injury close-up uses a second kneeling camera. Both are 0.83 m above the floor. The floor pool represents one spill and stays at that position during rig checks.

The saved scene uses 86,846 patient triangles, 73 bones and 66 non-basis head shapes. Runtime animations, tool contact landmarks, and Quest frame time need testing on the new asset. Local validation results are in verification.json.

