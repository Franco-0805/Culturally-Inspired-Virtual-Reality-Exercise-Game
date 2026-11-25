# Silat Coach — 写实改版

马来 Silat 男教练。黑色 Baju Melayu 立领上衣、宽松长裤、酒红金纹 samping、bengkung 腰带与原创折叠式 tanjak。服饰为传统元素的艺术化组合，不代表某一特定门派、皇家头巾式样或正式教学动作。

## 文件

- `SilatCoach_Realistic.fbx`：Unity 用角色，包含蒙皮、骨架和一段准备姿势呼吸循环；不含摄影棚、相机或灯光。
- `SilatCoach_Realistic.blend`：可编辑 Blender 源文件，打开后当前场景是写实版本；另保留最初场景及早期造型。
- `Textures/`：独立 PNG 贴图，FBX 也嵌入了材质引用的贴图。
- `SilatCoach_Preview.png` / `SilatCoach_Portrait.png`：模型实际渲染，全身和面部近景。
- `Unity/Editor/SilatCoachSetup.cs`：可选 Unity Editor 材质、Avatar 与 Prefab 配置辅助脚本。
- `Model_Info.json`：实际模型统计和验证记录。

## Unity 导入（推荐）

1. 在 Unity 项目的 `Assets` 下新建 `SilatCoach` 文件夹。
2. 复制 FBX、整个 `Textures` 文件夹，以及 `Unity` 文件夹进去。**不要把 `.blend` 一起放入 Assets**，以免 Unity 再自动生成一份模型。PNG 预览也不必导入。
3. 等待导入和脚本编译完成，在 Project 中选中 `SilatCoach_Realistic.fbx`。
4. 运行菜单 `Tools > Silat Coach > Create prefab from selected FBX`。
5. 辅助脚本为 Built-in 或 URP 创建材质，设置 Humanoid，验证 Avatar，并生成包含待机 Animator 的 Prefab。把生成的 Prefab 拖进场景。

辅助脚本尚未在实际 Unity Editor 中编译或执行；如项目版本/API 不兼容，可以完全不使用它，按下面的手工步骤导入。每次运行会新建 Generated 文件夹，不覆盖已有 Prefab。

## 手工导入

1. 将 FBX 与 Textures 放入 Assets。选中 FBX，在 **Rig** 设置 `Animation Type = Humanoid`，`Avatar Definition = Create From This Model`，点击 Apply。
2. 点击 Configure 检查绿色的人体映射。必要时使用 `Pose > Enforce T-Pose`；绑定的静止姿势本身为 T-pose。
3. 在 Animation 页启用 Import Animation，给准备姿势片段启用 Loop Time。动作长度约 3 秒，30 fps。FBX 初始片段名可能显示为场景名；可重命名为 Silat_Ready_Idle，辅助脚本会自动重命名。
4. 创建材质：Built-in 使用 Standard，URP 使用 Universal Render Pipeline/Lit。以下材质都可使用 **Opaque**，眼睛和眉毛已处理为不依赖透明贴片的网格。
5. 将 `*_Normal.png` 的 Texture Type 设置为 Normal map。颜色纹理使用 sRGB。
6. 将模型拖入场景，添加 Animator Controller，把导入的动画片段设为默认状态。

| 材质 | Base Color / Base Map | Normal | Metallic | Smoothness |
|---|---|---|---:|---:|
| Coach_Skin_Mat | Coach_Skin_BaseColor.png | Coach_Skin_Normal.png | 0 | 0.42 |
| Coach_Cloth_Mat | SilatCoach_BaseColor.png | Coach_Fabric_Normal.png | 0 | 0.27 |
| Coach_Songket_Mat | SilatCoach_BaseColor.png | Coach_Fabric_Normal.png | 0 | 0.54 |
| Coach_Metal_Mat | SilatCoach_BaseColor.png | — | 0.72 | 0.68 |
| Coach_Embroidery_Mat | SilatCoach_BaseColor.png | — | 0.15 | 0.35 |
| Coach_Eyes_Mat | brown_eye.png | — | 0 | 0.82 |
| Coach_Hair_Mat | 深棕黑纯色 | — | 0 | 0.32 |
| Coach_GreyHair_Mat | 灰色纯色 | — | 0 | 0.32 |

HDRP 请手动建立 HDRP/Lit 材质并使用相同纹理；本包没有提供 HDRP 专属皮肤、眼球着色器或扩散配置。Blender 渲染和 Unity 实时光照不保证完全一致。

## Humanoid 骨骼对应

| Unity Human Bone | FBX Bone |
|---|---|
| Hips | Hips |
| Spine / Chest / Upper Chest | Spine / Spine1 / Spine2 |
| Neck / Head | Neck / Head |
| Left Shoulder / Upper Arm / Lower Arm / Hand | LeftShoulder / LeftArm / LeftForeArm / LeftHand |
| Right Shoulder / Upper Arm / Lower Arm / Hand | RightShoulder / RightArm / RightForeArm / RightHand |
| Left Upper Leg / Lower Leg / Foot / Toes | LeftUpLeg / LeftLeg / LeftFoot / LeftToeBase |
| Right Upper Leg / Lower Leg / Foot / Toes | RightUpLeg / RightLeg / RightFoot / RightToeBase |
| Index / Middle / Ring / Little finger | 对应 Left/RightHandIndex、Middle、Ring、Pinky 的 1 / 2 / 3 |
| Thumb | Left/RightHandThumb1 / 2 / 3 |

## 规格与边界

- 身高约 1.78 米（不含头巾），米制，FBX 按 Y-up 导出。
- 64 根骨骼；身体、衣物、手指、眼睛和毛发已蒙皮。每顶点最多 4 个骨骼影响，权重已归一化。
- 约 14.5 万三角面，7 个网格对象、8 个材质，适合 PC 和近景展示。未制作移动端 LOD、碰撞体或布料模拟。
- 提供准备姿势的轻微呼吸循环；不包含完整 Silat 动作库、步行跑步、面部表情或口型动画。
- 围布使用基础蒙皮。大幅抬腿、劈叉或极端扭转需要进一步调整围布权重或增加布料系统。
- 已做 Blender 内模型、权重检查及 FBX 回导检查，详细结果在 Model_Info.json；**未在 Unity Editor 中实际运行验证**。

## 来源

人体基础网格、体型目标、权重、原始皮肤/眼睛素材来自 MakeHuman Community / MPFB 的 CC0 核心资源；服装、纹样、毛发处理、法线纹理、动作和场景为本次制作。见 `SOURCES.md` 和 `LICENSE_MakeHuman_CC0.txt`。

Unity 官方导入说明：https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing
