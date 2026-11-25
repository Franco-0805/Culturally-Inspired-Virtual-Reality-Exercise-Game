# Lantern Garden asset credits

Free resources used in the 2026-10-19 festival art revision. Preserve this document when sharing the project. Royalty Free resources are embedded in the game; do not redistribute them as a standalone asset pack or resell the models.

| Resource | Creator | License | Project changes |
| --- | --- | --- | --- |
| [Traditional Red Chinese Lantern](https://www.blendkit.com/asset-gallery-detail/77ddbb28-4f8b-4fd6-bf2e-e8baf61bccab/) | Scarit Editz | [BlenderKit / Blendkit Royalty Free](https://www.blendkit.com/docs/licenses/) | Downloaded the free 1K version; exported FBX; packed albedo with alpha, metallic with smoothness; generated a silk-only emission mask. Main lantern: 11,662 triangles; decorative version: 4,663. |
| [Chinese Building Wall](https://www.blendkit.com/asset-gallery-detail/a9096e48-c281-498a-ace7-d00ce49b9251/) | Free poly | CC0 | Used the bounded Chinese house mesh; excluded the unused oversized background fragment; reduced to 104,401 triangles, normalized height, exported FBX and packed 1K PBR maps. |
| [Chinese Pavilion](https://www.blenderkit.com/asset-gallery-detail/30a0078c-8465-43a5-82a2-66c327f30a71/) | Freepoly / River Yang | CC0 | Reused the Tai Chi scene's optimized 125,440-triangle model and materials. |
| [Potted Bamboo](https://www.blenderkit.com/asset-gallery-detail/b97a5477-2276-418f-97c0-4e25e8cfd429/) | Ken Xie | [BlenderKit Royalty Free](https://www.blendkit.com/docs/licenses/) | Reused the Tai Chi model with reduced foliage and relinked textures. |
| [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01) | Kless Gyzen | [CC0](https://polyhaven.com/license) | Reused selected Tai Chi garden rock meshes and 1K material. |
| [Slate Floor 02](https://polyhaven.com/a/slate_floor_02) | Dimitrios Savva | CC0 | Reused texture files with separate lantern-scene material settings. |
| [Brick Wall 08](https://polyhaven.com/a/brick_wall_08) | Amal Kumar | CC0 | 1K diffuse and normal maps on the modular courtyard enclosure. |
| [Wood Planks](https://polyhaven.com/a/wood_planks) | Amal Kumar | CC0 | 1K diffuse and normal maps on timber supports and entry gate. |
| [Kloppenheim 02 (Pure Sky)](https://polyhaven.com/a/kloppenheim_02_puresky) | Greg Zaal; Jarod Guest | CC0 | 2K HDR environment for the moonlit night sky and reflections. |

Lantern stands, curved tiled gate, modular walls and bevelled paving were modelled locally in Blender for this project. They are grouped by material to reduce renderer count. Their source-generation script is retained at `D:/Bussiness/unity/.lantern-work/ArtSources/build_festival_props.py`.

The lantern-specific rounded translucent UI is generated in Unity code, using the existing Noto Sans CJK font (SIL OFL; license in `Assets/FYP2/Shared/Fonts/LICENSE.txt`). XR hand/controller models and simulator are the project's existing Unity XR Interaction Toolkit Starter Assets.

New runtime art is under `Assets/FYP2/LanternGarden/Art`. Pavilion, bamboo, rocks and slate reference `Assets/FYP2/TaiChi/Art` to avoid duplicate copies. Model processing and original downloads are retained in `D:/Bussiness/unity/.lantern-work/ArtSources/LanternUpgrade`.

Lunar surface: NASA's Scientific Visualization Studio, CGI Moon Kit; Ernie Wright / LRO / LROC. https://svs.gsfc.nasa.gov/4720 . Texture: lroc_color_2k.jpg. Large moon and sparse-star stereo sky shader authored for this project.


## Festival host and torch — 2026-10-20

- Festival host: [Village head](https://sketchfab.com/3d-models/village-head-600e821c90e74cc8ae1bb078609327f0), Hipuff, CC Attribution. Reuses the user's downloaded and previously imported rig. Derived from the Tai Chi white-clothing / uncovered-scalp adaptation; linen recolored indigo, relaxed arms, gentle breathing and greeting gesture. Keep attribution for the original model and identify these changes.
- Torch, fire basket and support: authored in Unity for this project, with existing CC0 Poly Haven wood texture and project brass material. A small generated soft-alpha particle supports the flame. No separately downloaded torch model is claimed.
- Loop: briefing → meet host → take torch into left hand (UI or native XRI grab) → approach lantern → select answer with the other controller → three rounds / nine bilingual questions → results / review / replay / park. Torch remains carried between rounds and returns to its stand on replay. A dropped torch returns after eight seconds.
