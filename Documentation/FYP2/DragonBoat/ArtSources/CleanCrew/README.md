# Dragon Boat clean crew

Dragon-only derivative of Hipuff's Village head (CC BY 4.0), keeping its body, uniform and 19-bone rig.
The clean lower-face anatomy is fitted from MakeHuman hm08 base.obj (CC0); original upper-face texture detail is reprojected after the facial seams are welded.

- Final editable packed source: `DragonCrewFinal.blend`.
- Game export: `Assets/FYP2/DragonBoat/Art/BaldCrew/DragonBaldCrew.fbx`.
- Input bald source: the preceding `../BaldCrew/DragonBaldCrew.blend` archive (copy as `DragonBaldCrew.blend1` in the working directory).
- Generation order: `anatomical_clean_face.py` → `finish_clean_face.py` → `restore_face_detail.py`. Set each script's `out` path to the working folder; put the supplied reference in `MakeHuman/`.
- Blender 5.2.2 LTS; 19 bones; no unweighted vertices. Materials and rig names remain compatible with the scene's team uniforms and existing seated poses.
- Shared Tai Chi / Lantern meshes and source textures are untouched.

## References

- MakeHuman base mesh: https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj
- License: https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.md (base mesh assets CC0; application source has a separate license).
- Original character attribution remains in the project's Village head asset documentation.
