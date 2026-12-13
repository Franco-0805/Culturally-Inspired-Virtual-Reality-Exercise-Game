# Tai Chi footwork in Windows PCVR

The Quest tracks the player's head and hands. Before the first drill, both entry routes open **Camera check**. Selecting **Use Camera** starts a live, mirrored view of the laptop webcam. Choosing **Controllers only** enters the existing lesson directly. The small skeleton shows the visible joints. The teaching mirror uses measured ankle offsets to pose the avatar. The hand-following exercise still controls progression through the six drills.

## Run a trial

1. Start Quest Link or Air Link and launch the Windows webcam build. Face the laptop while facing the virtual coach. Frame your body from head to feet.
2. On **Camera check**, select **Use Camera**. Adjust the laptop or step back until both legs and feet fit in the live picture. Stand facing the camera until both leg indicators read **In view** and **Continue** lights up.
3. Select **Continue** to start the lesson. The video preview closes. The knee angles and skeleton now appear on the practice card. Follow the opening drill with a left side step. For a repeat, choose **Recenter**. A step in the wrong direction prompts a correction. Moving one foot out of view clears the knee readings. Finish the lesson to see the observation summary under the current player profile.

## What the software measures

Unity reads the webcam on its main thread. One CPU worker runs MediaPipe Pose Landmarker Lite on up to 15 frames per second. Each result carries its capture time. The worker drops frames when busy. Frames and landmarks stay in memory on the PC. Session history contains aggregate measurements and one observation per drill. Setup time and setup samples do not count towards the session duration, score or coverage.

- **Visibility.** The six hip, knee and ankle landmarks must be inside the image with confidence of at least 0.60. A frame expires after 0.45 seconds. Calibration uses at least seven stable samples spanning 0.7 seconds while facing the camera.
- **Camera check.** Each leg must also have a visible heel or toe at least 2.5% from the image edge. A cropped foot, a stale observation, or a missing live video feed disables **Continue**. Stepping out and back restarts the standing check. Confirming keeps the calibrated device running. Pausing releases it and resuming webcam practice runs the check again.
- **Knee bend.** For hip (H), knee (K) and ankle (A), bend in degrees is `180° − angle(H − K, A − K)`. A straight leg gives approximately zero. The live display shows separate left and right estimates.
- **Side steps.** Convert horizontal image displacement into units of the player's calibrated image-plane leg length. The moving foot must travel at least 0.11 leg lengths in the intended direction, and its displacement relative to the other ankle must exceed 0.13. The support foot must move less than 78% as far as the stepping foot. This prevents a sideways shift of the whole body earning a step.
- **Forward steps.** Compare the change in ankle separation along the player's calibrated forward axis. A forward separation above 0.13 leg lengths needs additional evidence of foot lift or differential knee bend. A single frontal camera estimates depth, so these thresholds need a headset-wearer trial.
- **Timing.** Compare the named foot with the current drill phase. A match or correction must persist for at least 0.16 seconds. An occlusion interrupts the dwell timer. A short gap can resume if the feet reappear in the same position. After an unobserved step, the player can recenter and repeat.
- **Persistence.** The existing SQLite session stores `details.motionCapture`. Tracking coverage is visible practice time divided by camera-enabled matching time. Mean bend angles are weighted by visible time. Per-drill states distinguish a match, wrong foot, wrong direction, incomplete observation, interrupted observation and an unobserved drill. The results screen reports matches over evaluated drills.

## Evidence

- `verification.json` contains the native-model, six-drill geometry, loss-handling and SQLite checks. The bundled test runner accepts the official reference photo at `Library/FYP2/PoseResearch/pose.jpg`. Its SHA-256 is `c8a830ed683c0276d713dd5aeda28f415f10cd6291972084a40d0d8b934ed62b`. [Google test image](https://storage.googleapis.com/mediapipe-assets/pose.jpg)
- `playmode-replay.json` records an automated Play Mode run of the camera button, avatar, guidance and lifecycle. `camera-check-reference-zh.png` shows the fitting screen with a reference photo played into the preview. `reference-replay-unity.png` shows the same reference in the exercise interface.
- `release-smoke.txt` records the standing, cropped-foot and stale-frame checks from the shipped Windows assembly. The bundled model found 33 landmarks in the reference photo and estimated knee bends of 25.59° and 78.11°.
- `standalone-start.txt` records the packaged executable starting with Direct3D 11 while the headset was unavailable. The next field test pairs the headset and webcam with a moving player.
- `controller-regression.txt` records the complete 180-second lesson with the webcam off, including all six drills, profile persistence, review and replay.
- `TaiChi-Footwork-Evidence.png` summarises the reference-image replay, step checks and physical camera test on one shareable page.
- `device-check.json` records the separate physical webcam smoke test. Recording a matched step with a person wearing the Quest remains a field test.

The model and native library ship with the player. Their source URLs and SHA-256 hashes are in `StreamingAssets/TaiChiPose/SOURCES.txt`. [Pose Landmarker documentation](https://ai.google.dev/edge/mediapipe/solutions/vision/pose_landmarker)
