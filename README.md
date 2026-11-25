# Culturally-Inspired Virtual Reality Exercise Game

A Unity final-year project that encourages physical activity through virtual reality. Players explore a forest cultural park and take part in activities inspired by Malaysian heritage and cultural traditions, including Wau kite flying and Silat.

## Current Progress

- **Agent integration — In progress.** An agent is being integrated into the game.
- **Hardware testing — In progress.** Testing focuses on the Windows PCVR setup with a PICO headset, including headset and controller tracking and in-game interactions.

## Gameplay

From the cultural park, players can choose an activity and return to the park when they finish. The Windows PCVR build uses local SQLite storage for player profiles and activity results.

| Activity | What players do |
| --- | --- |
| Wau Flying | Steer a traditional Malaysian kite and fly through targets. |
| Dragon Boat Racing | Paddle or drum in rhythm to propel the boat and unlock new race venues. |
| Lantern Riddles | Carry a torch through the lantern garden and solve riddles across three rounds. |
| Tai Chi Practice | Follow a virtual instructor and match hand movements across six guided segments. |
| Silat Practice | Try guided movements in the Silat training prototype. |

## Getting Started

**Requirements:** Unity **2022.3.62f3**, Git, and Git LFS. For headset testing, use a Windows PC with an active OpenXR runtime and a connected PICO headset and controllers.

1. Clone the repository using a GitHub account with access, then download the Git LFS assets.

   ```bash
   git lfs install
   git clone https://github.com/Franco-0805/Culturally-Inspired-Virtual-Reality-Exercise-Game.git
   cd Culturally-Inspired-Virtual-Reality-Exercise-Game
   git lfs pull
   ```

2. Add the cloned folder to Unity Hub and open it with Unity **2022.3.62f3**. Let Unity finish importing assets and resolving packages.
3. Open the [main scene](Assets/Scenes_dst/Main%20Menu%20Scence.unity) at `Assets/Scenes_dst/Main Menu Scence.unity`.
4. In **Tools → FYP2 → Editor Input**, select **Use XR Device Simulator** for keyboard and mouse testing, or **Use PCVR Headset** once the headset and controllers are connected to the Windows PC.
5. Press **Play** and create or select a local player profile to enter the park.

## Asset Credits

See the project credits for the [Cultural Park](Documentation/FYP2/CulturalHub/CREDITS.md), [Dragon Boat](Documentation/FYP2/DragonBoat/Implementation-Notes.md), [Lantern Garden](Documentation/FYP2/LanternGarden/CREDITS.md), and [Tai Chi](Documentation/FYP2/TaiChi/CREDITS.md).
