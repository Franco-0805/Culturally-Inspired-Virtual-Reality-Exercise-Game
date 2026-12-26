# Culturally-Inspired Virtual Reality Exercise Game

Explore a forest park inspired by Malaysian heritage. Assemble a Wau kite, match a Silat coach’s hand movements, or join a dragon boat crew. This Unity final-year project uses physical movement to introduce players to cultural practices through six VR activities.

**Unity 2022.3.62f3** · **OpenXR** · [Quest 3S build guide](Tools/Quest3S/README.md) · [Start in Unity](#start-in-unity)

## Quest 3S interaction update

The December 2026 update focuses on what happens when you move, pause, or lose tracking. The loading screen shows your destination and progress. After a scene change, the left stick keeps its continuous movement binding. In Cultural Roaming, footsteps follow the distance you walk, so looking around on the spot stays quiet.

The [verification notes](#verification) cover the Unity Editor tests and the checks that still need a Quest 3S.

## Explore the park

Choose an activity from the park and return to the hub between sessions.

| Activity | What to try |
| --- | --- |
| [Cultural Roaming](Assets/Scenes_dst/Cultural%20Roaming.unity) | Take the Malay or Chinese track. Follow the hand guides at prayer stations and explore the landmarks along each route. |
| [Wau Flying](Assets/Scenes_dst/Wau%20Flying%20Scence.unity) | Match all ten parts to their dashed outlines. Release each part when you see **Aligned. Release to fit.** Then steer the kite through the targets. |
| [Silat Training](Assets/Scenes_dst/Silat%20scene.unity) | Mirror the coach’s movements. Follow the palm and fist cues and use the edge indicators to find targets outside your view. |
| [Dragon Boat Racing](Assets/Scenes_dst/DragonBoat.unity) | Paddle or drum in rhythm with the crew to move the boat and unlock race venues. |
| [Lantern Riddles](Assets/Scenes_dst/LanternRiddles.unity) | Carry a torch through the lantern garden and solve riddles across three rounds. |
| [Tai Chi Practice](Assets/Scenes_dst/TaiChiPractice.unity) | Follow a virtual instructor and match hand movements across six guided segments. |

### Two routes through Cultural Roaming

- **Malay Track** — Clean up the beach, try the Kapak challenge, and visit the mosque. During guided prayer, each hand gives separate feedback. Hold the pose until the bar fills to advance through the eight steps.
- **Chinese Track** — Step into the temple practice area with empty hands, then squeeze both triggers together. You can release them once the guides appear. Bring your palms together and follow the three bows, seated or standing. The game waits for your movements. In the arena, a light tap produces a silver spark. A scoring hit flashes gold.

### Flying the Wau

Take a part from the left tray and place it over the matching outline on the right. During flight, the line stays in place for up to 0.18 seconds if tracking briefly drops. When tracking returns, steering resumes from your current hand position. Deliberately releasing your grip lets go immediately.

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

To test in the editor or with Windows PCVR, follow these steps.

1. Add the project to Unity Hub. Open it and let Unity finish importing assets and resolving packages.
2. Open the [main menu scene](Assets/Scenes_dst/Main%20Menu%20Scence.unity) at `Assets/Scenes_dst/Main Menu Scence.unity`.
3. Under **Tools → FYP2 → Editor Input**, choose **Use XR Device Simulator** for keyboard and mouse testing. For a connected PICO headset on Windows, select **Use PCVR Headset** with an active OpenXR runtime.
4. Press **Play**, create or select a local player profile, and enter the park.

## Verification

The December update passed 73 flow checks in Unity 2022.3.62f3 using simulated input with Android selected as the build target. The route and gesture checks ran separately.

| Check | What it covers |
| --- | --- |
| Scene transitions | Enter Cultural Roaming, Wau Flying and Silat, then return to the hub. Check the loading screen, virtual hands and movement controls. |
| [Route checks](Assets/Editor/CulturalRoaming/QuestMapRegression.cs) | Walk 20 paths, including the mosque and arena entrances. Check 128 viewing angles for objects from the other route. |
| [Temple and arena checks](Assets/Editor/CulturalRoaming/VerifyBuddhistPrayerZone.cs) | Complete three bows seated and standing, check tracking loss, and distinguish a blade tap from a scoring strike. |

The [Quest mesh optimization step](Assets/Editor/CulturalRoaming/QuestTrackMeshes.cs) uses Blender’s macOS `libmeshoptimizer.dylib` to reduce distant scenery. The build skips this step if the library is unavailable. The full route audit requires it.

**Quest 3S checks still pending** include frame timing while facing the mosque and temple, comfort in both eyes during loading, and switching between Touch controllers and bare hands. The earlier Android build predates these changes.

## Project notes and credits

- [Scene list](ProjectSettings/EditorBuildSettings.asset) — The eight enabled scenes include the main menu, clothing selection, and six activities.
- [Local data](Assets/FYP2/LocalData/Runtime/LocalGameDatabase.cs) — Windows PCVR stores player profiles and activity results in SQLite. Android persistence still needs separate validation.
- [Cultural coach](Assets/FYP2/AI/Runtime/CulturalCoachAgent.cs) — Master Lin uses a local reasoning system with an optional language model adapter. Integration is in progress.
- [Bronze guardian](Tools/GuardianAuthoring/SOURCE-NOTICE.txt) — Model sources, animation credits, and Blender rebuild instructions.

Additional credits cover the [Cultural Park](Documentation/FYP2/CulturalHub/CREDITS.md), [Dragon Boat](Documentation/FYP2/DragonBoat/Implementation-Notes.md), [Lantern Garden](Documentation/FYP2/LanternGarden/CREDITS.md), [Tai Chi](Documentation/FYP2/TaiChi/CREDITS.md), and [pose tracking models](Assets/StreamingAssets/TaiChiPose/SOURCES.txt).
