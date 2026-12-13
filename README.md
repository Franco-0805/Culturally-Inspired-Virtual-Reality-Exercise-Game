# Culturally-Inspired Virtual Reality Exercise Game

Explore a forest park inspired by Malaysian heritage. Assemble a Wau kite, match a Silat coach’s hand movements, or join a dragon boat crew. This Unity final-year project uses physical movement to introduce players to cultural practices through six VR activities.

**Unity 2022.3.62f3** · **OpenXR** · [Quest 3S build guide](Tools/Quest3S/README.md) · [Start in Unity](#start-in-unity)

## Quest 3S Gameplay & Immersion Update

The December 2026 update brings Cultural Roaming into the main scene list and adds guidance for kite assembly, Silat training, and prayer gestures. The standalone Quest 3S build runs on the headset without a PC connection.

**Testing status:** The Android development build completed with all eight enabled scenes. Headset testing is ongoing. The latest bronze guardian footwork and kick animations have been confirmed in the APK and still need a playthrough on Quest 3S.

## Explore the park

Choose an activity from the park and return to the hub between sessions.

| Activity | What to try |
| --- | --- |
| [Cultural Roaming](Assets/Scenes_dst/Cultural%20Roaming.unity) | Take the Malay or Chinese track. Follow the hand guides at prayer stations and explore the landmarks along each route. |
| [Wau Flying](Assets/Scenes_dst/Wau%20Flying%20Scence.unity) | Match each kite part to its dashed outline, release it into place, then steer the kite through targets. |
| [Silat Training](Assets/Scenes_dst/Silat%20scene.unity) | Mirror the coach’s movements. Follow the palm and fist cues and use the edge indicators to find targets outside your view. |
| [Dragon Boat Racing](Assets/Scenes_dst/DragonBoat.unity) | Paddle or drum in rhythm with the crew to move the boat and unlock race venues. |
| [Lantern Riddles](Assets/Scenes_dst/LanternRiddles.unity) | Carry a torch through the lantern garden and solve riddles across three rounds. |
| [Tai Chi Practice](Assets/Scenes_dst/TaiChiPractice.unity) | Follow a virtual instructor and match hand movements across six guided segments. |

### Two routes through Cultural Roaming

- **Malay Track** — Clean up the beach, visit the mosque for guided prayer, and try the Kapak challenge. Keep an eye on stamina and time remaining.
- **Chinese Track** — Explore the temple, follow the guided gestures for Buddhist devotion, and meet the bronze guardian in a three-stage arena encounter. Watch for changes in the guardian’s stance, footwork, and timing.

### Choosing an input mode for Silat

Use **bare-hand tracking** to practice open palms and fists. The game checks hand shape and position when it can see your fingers. Keep both hands in view. With **Touch controllers**, the game estimates performance from controller positions. The [training session code](Assets/c%23%20script/Silat/SilatTrainingSession.cs) shows how the results distinguish these modes.

## Start in Unity

Install Git and Git LFS. In Unity Hub, install Unity **2022.3.62f3**. Clone the repository and download the large assets before opening the project.

```sh
git lfs install
git clone https://github.com/Franco-0805/Culturally-Inspired-Virtual-Reality-Exercise-Game.git
cd Culturally-Inspired-Virtual-Reality-Exercise-Game
git lfs pull
```

For a **standalone Quest 3S build**, use a separate clean checkout and follow the [Android build instructions](Tools/Quest3S/README.md) before opening Unity. The guide includes the ARM64 and OpenXR settings, the build command, and the expected APK location. APKs and signing credentials stay outside Git.

For **editor or Windows PCVR testing**:

1. Add the project to Unity Hub. Open it and let Unity finish importing assets and resolving packages.
2. Open the [main menu scene](Assets/Scenes_dst/Main%20Menu%20Scence.unity) at `Assets/Scenes_dst/Main Menu Scence.unity`.
3. Under **Tools → FYP2 → Editor Input**, choose **Use XR Device Simulator** for keyboard and mouse testing. For a connected PICO headset on Windows, select **Use PCVR Headset** with an active OpenXR runtime.
4. Press **Play**, create or select a local player profile, and enter the park.

## Project notes and credits

- [Scene list](ProjectSettings/EditorBuildSettings.asset) — The eight enabled scenes include the main menu, clothing selection, and six activities.
- [Local data](Assets/FYP2/LocalData/Runtime/LocalGameDatabase.cs) — Windows PCVR stores player profiles and activity results in SQLite. Android persistence still needs separate validation.
- [Cultural coach](Assets/FYP2/AI/Runtime/CulturalCoachAgent.cs) — Master Lin uses a local reasoning system with an optional language model adapter. Integration is in progress.
- [Bronze guardian](Tools/GuardianAuthoring/SOURCE-NOTICE.txt) — Model sources, animation credits, and Blender rebuild instructions.

Additional credits cover the [Cultural Park](Documentation/FYP2/CulturalHub/CREDITS.md), [Dragon Boat](Documentation/FYP2/DragonBoat/Implementation-Notes.md), [Lantern Garden](Documentation/FYP2/LanternGarden/CREDITS.md), [Tai Chi](Documentation/FYP2/TaiChi/CREDITS.md), and [pose tracking models](Assets/StreamingAssets/TaiChiPose/SOURCES.txt).
