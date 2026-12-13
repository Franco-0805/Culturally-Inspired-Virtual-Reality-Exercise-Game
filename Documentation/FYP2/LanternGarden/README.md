# 灯谜庭院：三轮版

实际项目：`D:/UM/y4s1/WIA3003 ACADEMIC PROJECT II/Academic_Project`。

直接打开 `Assets/Scenes_dst/LanternRiddles.unity` 并按 Play。开发和验证都不需要打开 Main Menu。

## 流程与题目

介绍 → 教学或跳过 → 走近灯笼 → 手柄射线选择三个答案之一 → 答错重试，答对点亮并阅读知识 → 完成三盏灯 → 本轮结算 → 下一轮。

| 轮次 | 内容 | 目的 |
| --- | --- | --- |
| 1 入门 | 时钟、蜡烛、月亮 | 熟悉线索和操作 |
| 2 文化探索 | 月饼、灯笼、中秋日期 | 认识节日文化 |
| 3 综合挑战 | 活动组合、月亮与月饼、多条线索纠错 | 应用前面学到的内容 |

第一、二轮完成后点击 NEXT ROUND：短暂淡出，玩家回到出生点，三盏灯熄灭并换题，再淡入开始。语言选择保留，不重复教学。第三轮后显示总成绩、各轮分数和知识回顾；PLAY ALL AGAIN 重置全部三轮。

没有倒计时。各轮分数为 `3 / 本轮作答次数 × 100`，总分为 `9 / 全部作答次数 × 100`，四舍五入。例如三轮分别 75、100、100 分（总共答十次）时，总分是 90。计时排除暂停、本轮结算和换轮过渡。只在全部完成后保存一次成绩，附各轮分数、次数和用时。

## 操作

- 默认使用已有 XRI Starter Assets、左右手柄模型和 XR Device Simulator；简化 WASD 脚本默认关闭。
- VR 中走近灯笼，用手柄射线指向答案并按扳机；MENU 暂停。
- 编辑器先点击 Game 视图。按住空格操纵右手、左 Shift 操纵左手，鼠标调整当前手柄，左键模拟扳机。R 切换平移/旋转，Tab 切换设备；其余操作以 Simulator 面板为准。
- 初次运行默认英文，右上角切换中文；本机会记住选择。中英文字体均为 Noto Sans CJK，已增大字号。
- 移动时的 Tunneling Vignette 已关闭。

## 常用编辑位置

- 题库：`Assets/FYP2/LanternGarden/Riddles/Lantern 1.asset` 至 `Lantern 9.asset`。正确答案索引为 0、1、2。
- 轮次顺序：`Assets/FYP2/LanternGarden/Rounds/Round 1.asset` 至 `Round 3.asset`，每轮关联三道题。
- 场景中的 `Lantern session / LanternGardenGame`：轮次数组、出生点、接近范围（默认 2.8 米）。
- `Riddle lantern 01 / 02 / 03`：整体移动灯笼根对象可保留内部布局。
- `Assets/FYP2/Shared/Runtime`：灯谜和太极复用的教学、暂停、结算、保存与返回流程。龙舟暂未接入。

保留三盏答题灯的根对象、位置、接近范围和三轮流程。阶段二备份位于 `Documentation/FYP2/BeforeStageTwo-20261018`，本次美术升级前的场景、脚本和画面在 `Documentation/FYP2/BeforeLanternArt-20261019`。`Tools/FYP2/Build Lantern Garden` 会重建场景，手工调整后不要随意执行。

## 写实灯会与提示框

本次升级使用免费红灯笼模型（布纹、金属箍和流苏），配合扫描古建筑、与太极共用的木亭、盆竹、苔石、石板贴图，以及新的灰砖、木纹和真实夜空。灯架、院门和瓦墙在 Blender 中补充了倒角、支撑和瓦缝细节。近处答题灯使用完整网格；悬挂装饰灯使用较轻版本，并有轻微摆动。仅灯笼布面随答对发光，保留金属和流苏材质。

提示框采用约 87% 不透明度的深墨色底、圆角、细金边和朱红主按钮；文字保持实色和现有大字号。答题、介绍、教学、暂停、结算和紧凑进度条统一样式，射线与扳机点击沿用原流程。样式由 `LanternFestivalPresentation` 仅在灯谜场景应用，不更改太极的共用界面。

### 可见目标与照明修订

庭院提高了环境光、月光和暖色补光；三盏答题灯在未解答时就提供明显暖光，灯光强度为 2.7、范围 6 米，答对后进一步增强到 3.6、范围 6.5 米。装饰灯笼的自发光较弱，以区分可交互目标。

两侧房屋向庭院靠拢，正面替代了原本遮住它们的中段围墙；两端瓦墙按房屋实际边界衔接。房屋继续作为庭院边界和环境背景。

原本固定在灯柱后方的牌子已替换为木牌。`LanternStationMarker` 将牌子放在玩家一侧，保持正面朝向玩家，左侧用大号数字显示 01、02、03，右侧显示“RIDDLE / WALK CLOSER”或“灯谜 / 走近猜灯谜”。靠近打开答题面板时隐藏木牌，完成并离开后显示“COMPLETED / 已完成”；下一轮恢复未完成提示。

`LanternTextureImportRules` 自动将灯谜美术目录中的 `_Normal` 与 `_nor_gl_` 贴图按 Normal Map、线性色彩空间导入；菜单 `Tools/FYP2/Fix Lantern Normal Map Imports` 可检查已导入的资源。`normal-map-imports.txt` 记录检查结果。首次添加此类导入规则会让 Unity 重建贴图导入缓存。

本轮修订前备份在 `Documentation/FYP2/BeforeLanternGuidance-20261019`。`17-entrance-guidance-en.png` 是从玩家出生点观察三处目标的实际渲染。

`Lantern Garden - festival art` 是新庭院分组；原 `Lantern Garden - authored environment` 停用保留。各答题灯中的 `Festival station art` 是新灯架和灯笼，原几何也停用保留。灯笼点亮材质引用仍在 `LanternStation`，不能删除这些游戏组件或整体换掉根对象。

`Tools/FYP2/Apply Lantern Festival Art` 会重新创建本次生成的美术分组，保留题库和游戏根对象；手工调整新美术布局后不要随意重跑。素材作者、链接、授权和转换说明见本目录 `CREDITS.md`。

## 验证与资源

`Tools/FYP2/Verify Lantern Garden In Play Mode` 检查三轮流程、换轮复位、总分、语言、重玩、本地保存和真实模拟手柄射线/扳机点击，输出本目录的 `verification.txt` 和 PNG；测试恢复原有本地成绩和语言。返回测试拦截场景跳转，避免实际加载 Main Menu。

成绩保存在 `Application.persistentDataPath/fyp2-session-results.json`，最多 30 条。直接运行是本地访客模式；经已登录菜单进入后可使用既有 Firebase 用户历史。真实账号云端同步、头显移动与触觉仍需人工验收。

庭院主要模型和贴图已使用免费网络素材，新增灯架、瓦墙等细节在本机 Blender 制作；提示音沿用原实现，控制器复用已有 Starter Assets。没有付费模型。字体为 Noto Sans CJK，OFL 许可随文件保存在 `Assets/FYP2/Shared/Fonts/LICENSE.txt`。

每道题的 `sourceUrl` 保留知识来源。新增题目依据 [Tourism Malaysia: Tanglung Tourism Fest](https://www.tourism.gov.my/media/view/tanglung-tourism-fest) 和 [NASA: Moonlight](https://science.nasa.gov/moon/moonlight/)。

## 明月夜空

天空改为带 NASA 月面纹理的大月亮和稀疏星点，月亮视直径约 11 度，在庭院前方偏右、仰角 32 度处。天空按视线方向渲染，不随玩家平移产生近景视差；庭院原有灯光、引导灯和雾保持。

19-moonlit-entry.png 与 20-moon-and-stars.png 是当前 Unity 渲染。月面来自 NASA SVS CGI Moon Kit（https://svs.gsfc.nasa.gov/4720），详见 CREDITS。

