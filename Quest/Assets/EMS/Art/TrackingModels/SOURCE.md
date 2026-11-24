# Experimental external-person image pose models

Google Research MediaPipe BlazePose models, converted and published by Unity: https://huggingface.co/unity/inference-engine-blaze-pose

Pinned model revision: `d96e13766db93eaaac6ad398d7b01f1c94c7ff6e`. The publisher model card declares Apache License 2.0; see `MODEL-CARD.md` and `LICENSE.txt`. These files have not been modified except renaming anchors.csv to PoseAnchors.csv. Source URLs and SHA-256 values are in `SOURCES.json`.

The authored EMSPoseDetector / EMSPoseRGB integration reads images only. It does not establish metric, capture-time room registration or teammate tracking. Models are not referenced by the default scene or Resources. No camera capture, network transmission or image recording is enabled by adding these assets.

The Unity sample was inspected for model input/output conventions: https://github.com/Unity-Technologies/sentis-samples/tree/17b7d83073a594578a4420bddbcb08cfe4060b06/BlazeDetectionSample/Pose . That sample is governed by Unity's Experimental/Evaluation Terms, independently of these Apache-licensed model weights. Sample scripts and its test photograph are not copied into the player project. The internal reference photo is Chevanon Photography / Pexels 317157, obtained from Unity's pinned sample solely for local validation.

Model output uses 39 five-component landmarks including auxiliaries. Only the first 33 anatomical points are exposed, with sigmoid visibility/presence gates. Google documentation calls learned 3D coordinates hip-relative: they are not a room-space tracking solution. References: https://ai.google.dev/edge/mediapipe/solutions/vision/pose_landmarker and https://github.com/google-ai-edge/mediapipe/blob/master/mediapipe/modules/pose_landmark/tensors_to_pose_landmarks_and_segmentation.pbtxt .
