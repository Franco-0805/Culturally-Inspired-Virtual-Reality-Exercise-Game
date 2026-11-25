# Dragon Boat Championship implementation

Updated 2026-10-20. This records the implemented project, not a finished FYP2 Report.

## Player loop

Choose a local player in the Cultural Park → confirm Dragon Boat entry → choose rowing / drumming and an unlocked river → instructions → optional practice → three-second countdown → six-boat race → rank, rhythm accuracy, score and trophy → retry / next river / choose role / park.

Rowing equips a paddle to the right controller. Dip the blade into the river and pull backward to propel the original BoatDriving rigidbody. A new stroke event scores timing once per pull; combo adds a limited force multiplier. Recovery above water or a forward movement arms the next stroke. The boat has a capped speed and fixed race direction. No keyboard shortcut awards a stroke.

Drumming equips two drumsticks. Each stick must first rise above the drum and then move downward through the hide within its radius. Expected LEFT / RIGHT alternates with the beat. Valid timing restores crew stamina; missed beats and time reduce it. Crew stamina controls boat speed. Sound, beat display and short haptic pulses provide feedback. Moving only a ray pointer toward the drum does not strike it.

Practice does not save a result. Pause freezes clock, player boat and rivals. A race has a 240-second limit and can be retried. Five AI rivals move independently along fixed lanes; rank uses their distances during the race and their recorded finish times at completion.

## Five-stage progression

| Stage | River | Length | Tempo |
|---|---|---:|---:|
| 1 | Sarawak River, Malaysia | 180 m | 68 BPM |
| 2 | Pearl River, China | 210 m | 74 BPM |
| 3 | Yarra River, Australia | 240 m | 80 BPM |
| 4 | Mekong River, Vietnam | 270 m | 86 BPM |
| 5 | River Thames, London | 300 m | 92 BPM |

Top three finishers unlock the next river; ranks 1/2/3 receive gold/silver/bronze dragon miniatures. Each local player's progress is reconstructed from saved qualified results. Roles share unlocks, while each race retains its role. The presets share one bounded river scene and switch small cultural shoreline groups; these are inspired settings, not surveyed reconstructions of the real rivers.

## Components and persistence

- `DragonBoatFestival`: race state, mode, equipment, rhythm, AI opponents, stamina, HUD, results and result delivery.
- `DragonRaceRules`: stage presets, timing windows, rank and unlock query.
- `DragonCrewRowing`: seated, synchronized arm and torso demonstration, with two-bone hand targets and visible paddles.
- Existing `BoatDriving`, `BoatBuoyancy`, `PaddlePropulsion`: preserved integration, with guarded physics when paused/kinematic. The old short-race manager delegates to the new festival controller when present and retains its fallback for older scenes.
- `LocalGameDatabase`: shared SQLite repository. `sessions.game_id=dragonboat`, `session_id` is new per race; result delivery is idempotent. `details_json` includes stageIndex, river, mode, rank, trophy, qualified, rhythmAccuracy, perfects, goods, misses, maxCombo, championshipStages and timedOut. Practice does not unlock anything.
- Tests use a separate Library/FYP2 database and restore production database settings. No cloud login or Firebase write is needed.

## Asset provenance

The detailed dragon canoe is authored in Blender for this project, not downloaded from a marketplace. Its five material groups combine hull, benches, floorboards, wave carving, horned dragon head, whiskers and tail. Source is retained under `Documentation/FYP2/DragonBoat/ArtSources/FestivalDragonBoat.blend`; runtime FBX is `Assets/FYP2/DragonBoat/Art/FestivalDragonBoat.fbx`.

Paddlers reuse Hipuff's [Village head](https://sketchfab.com/3d-models/village-head-600e821c90e74cc8ae1bb078609327f0), CC Attribution, from the user-provided download. Clothing, scalp and seated poses are modified. They are game NPCs, not motion-captured athletes.

Wood Planks / Forest Ground maps are reused from the project's Poly Haven CC0 downloads. Trees are the project's existing Conifers [BOTD] BIRP prefabs. Chinese pavilion and Malay house reuse existing licensed project resources; their original source credits must remain with the distribution. Existing AQUAS Lite river water is preserved.

## Acceptance boundary

See `verification.txt` for the current actual test result. Editor controller trajectories and UI checks do not establish PICO tracking quality, comfort, device frame rate, real-user timing windows or cold standalone load times. These require the school's actual headset and connection setup. No participants or performance measurements may be invented for the report.

## Final review notes

The seated rig follows boat displacement without cancelling the headset's physical translation. Replay explicitly recenters the seat before placing equipment. Championship pages and the HUD sit ahead of the nearest crew member so they remain visible.

When SQLite cannot open, the first course, practice and race remain playable. Results display saving failure; unsaved progression does not enable the next river. Pause/resume retains practice beat time.

Verification evidence: two full 180-m races (one per role), a separate native tracked-ray/trigger test with mouse input disabled, independent SQLite readback, controlled progression seed records, and a database-failure injection. Later river presets have structural/progression checks but no claim of complete human playtesting. Latest Windows build result is in `../CulturalHub/windows-build.txt`.

## 2026-10-20 Outboard crew correction

Seat side +1 is local +Z (left when facing the +X bow), and -1 is local -Z. The previous motion multiplied Vector3.back by the seat side and therefore reached inward. Each side now reaches toward its own outside water. Both arm chains solve to top/lower grips on the actual visible paddle shaft, with the blade immersed on the power stroke and lifted during recovery. The physically outside shoulder determines the lower grip, avoiding mirrored source bone labels.

All six boats use the same fix. `crew-verification.txt` samples all 28 rowers over twelve stroke phases and checks wrist-to-grip distance and blade position outside the hull; actual player/side screenshots are 08-outboard-rowing-player.png and 09-outboard-rowing-side.png. The source hands have no finger joints; palms are oriented to the shaft but this is not finger gripping or mocap. Race rules, score, player input physics and championship progression are unchanged by this correction.
