# Forest park asset sources — 2026-10-20 refinement

The reference is an approved concept image. The playable environment follows its composition and materials; it is not claimed to be a pixel-identical or photogrammetric reconstruction.

## Newly downloaded and used

All five Poly Haven sets below are CC0. Source glTF geometry and 1K texture files were downloaded from the official Poly Haven API/CDN, with every downloaded file checked against the API MD5. The raw download metadata and converted import manifest are archived in `ArtSources/ForestRefinement/`. This turn downloaded 37 source files; no paid or account-restricted asset was required.

| Source | Actual use and modifications |
|---|---|
| [Fern 02](https://polyhaven.com/a/fern_02) | Four scanned variants, alpha packed into albedo; 784–2384 triangles per variant; used along paths. |
| [Shrub Sorrel 01](https://polyhaven.com/a/shrub_sorrel_01) | Eleven small ground-cover variants, alpha packed into albedo. |
| [Pine Sapling Small](https://polyhaven.com/a/pine_sapling_small) | Three detailed young-tree variants, simplified from over 120k to approximately 11k triangles each before import. |
| [Wooden Lantern 01](https://polyhaven.com/a/wooden_lantern_01) | Wood/glass model, warm emissive glass; small lights without point-light shadows. |
| [Modular Wooden Pier](https://polyhaven.com/a/modular_wooden_pier) | Extracted one 118-triangle scanned plank and one 250-triangle timber pole. Repeated geometry is combined per curved route/deck, with separate smooth walking colliders. |

CC0 terms: [Poly Haven license](https://polyhaven.com/license). Original downloads are retained in the task's external staging directory, rather than importing full high-detail source scenes into Unity. Converted FBX and maps live under `Assets/FYP2/Hub/Art/PolyHaven/`. Metallic/smoothness maps are repacked from source ARM maps for the built-in Standard shader; normal maps are imported as normal maps.

## GitHub component actually used

[FastNoiseLite](https://github.com/Auburn/FastNoiseLite), C# source v1.1.1, MIT; copyright Jordan Peck and contributors. Source and full license are preserved under `Assets/Editor/FYP2/ThirdParty/FastNoiseLite/`. OpenSimplex2 fractal noise helps generate the static sculpted ground mesh in the Editor. It adds no runtime network or package dependency. Walkway grading and safety barriers are project code.

[ProceduralToolkit](https://github.com/Syomus/ProceduralToolkit) was reviewed but was not installed: the project only needed a small ground/path generator. It is a reference, not an implemented dependency.

## Existing project assets retained

Conifers [BOTD] BIRP prefabs supply the tall canopy, with mesh LOD retained and missing-material billboard layers disabled. The existing Malay house, Wau kite, Chinese pavilion, garden gate, festival lanterns, moss rocks and Poly Haven ground maps retain their previous licenses/credits. The moss-rock FBX contains six separate rocks; this revision selects individual rocks and limits their footprint instead of placing the entire six-rock sheet on paths.

The detailed dragon boat is the project's Blender-authored FestivalDragonBoat model. Dragon rowers retain the Village head CC Attribution credit in `../DragonBoat/Implementation-Notes.md`. No downloaded humanoid animation or mocap is claimed: this revision fixes procedural outboard shaft/grip targets on the existing rigid-hand skeleton.

## Performance and evidence limits

This is a denser PCVR environment, with 142 large conifers, 52 simplified saplings, 330 ferns and 220 sorrel plants, plus existing bushes. Counts describe art instances, not a measured frame rate. Static environment renderers and shared instanced materials are prepared for batching. Headset frame time, foliage overdraw, comfort and cold-loading behavior require PICO testing.

## Reference-layout revision: additional actual assets

- [Flower Empodium](https://polyhaven.com/a/flower_empodium), CC0, photography Jenelle van Heerden, modelling Rico Cilliers. Five source LOD0 variants, 244–933 triangles each, with packed alpha and 1K maps. Used as ornamental path flowers and in planters; no claim that this is a native Chinese or Malay plant species.
- [Planter Box 02](https://polyhaven.com/a/planter_box_02), CC0, James Ray Cock. Downloaded the official glTF/1K maps, simplified the box to 5,000 triangles for repeated use. Metadata, MD5s and import manifest are archived in ArtSources/ReferenceRevision.
- The complete timber gable roof is authored in Blender for this project, with individual overlapping cedar shingles, fascia, ridge and gable edging (18,612 triangles). Source `.blend` and generation script are retained in ArtSources/ReferenceRoof. It uses the project's existing CC0 wood maps. The earlier roof-only extraction from the old house is not the current roof source.
- The low open Wau pavilion and the small Silat/free-roaming plaque structures are assembled with the newly downloaded scanned timber pieces and the complete gable canopy. The old closed, high-polygon Malay house is no longer referenced by the main scene.

The revision adds 11 officially checksum-verified source files to the previous 37. All downloaded material is kept with its original terms; the generated roofs are project-created models. No new paid/login-only download was necessary for the final scene.
