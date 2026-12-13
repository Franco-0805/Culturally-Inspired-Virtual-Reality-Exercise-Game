# Cultural Park：最终入口与本地数据实现

更新：2026-10-20。此文取代早期 Firebase REST 草案；是项目实现记录，不是最终 FYP2 Report。

## 已确认的部署方向

Windows PCVR，学院 PICO Neo3 作为显示和控制设备。游戏运行和数据保存在电脑，头显不承担数据库服务器功能。普通 Type-C 充电线不代表一定支持稳定的数据串流；具体 Neo3 型号、连接软件、线材和 SteamVR/OpenXR 输入映射仍需实机确认。

本次交付没有制作 Android/PICO 独立运行包，也没有验证设备端 ARM64 SQLite 绑定。以后移植独立运行版，需另做图形性能、输入和原生库测试；数据设计可以复用，但不能声称“复制文件就完成移植”。

## 主入口

- 主场景路径和 GUID 保留，内容换成约 24×30 米的森林文化园区，暖色日光、木栈道、欢迎亭、松林和地被植物。旧 800×700 米地形和 2,325 棵树不再被入口引用；旧场景及脚本备份保存在 `Documentation/FYP2/BeforeCulturalHub-20261019`，位于 Assets 外。
- 四个可用入口：灯谜、太极、龙舟、Wau。推荐灯谜→太极→龙舟，再体验 Wau，顺序不强制。未验收的 Silat、独立文化漫游不作为已完成游戏开放。
- 走近入口显示介绍和预计时长，玩家明确确认后才切换。取消后保持关闭，离开再靠近可重开。
- 共用异步加载、淡入淡出和加载提示；结束返回对应入口附近，保留所选玩家，无需再次登录。
- 保留原 XRI 手柄和 XR Device Simulator、原虚拟键盘与换装场景。半透明深色面板、暖金色边线、双语文字用于入口界面。
- 展项文字、Wau 的生成间隔/背景音乐/当前节日设置改成本地保存。EN/MY 内容手工编辑，不依赖联网翻译。
- 龙舟已扩展为划桨／击鼓双模式、六船和五站赛事。原登船／划桨物理接口仍保留，新规则和存档说明见 `Documentation/FYP2/DragonBoat/Implementation-Notes.md`。

素材复用已有项目的灯笼、亭子、竹子、石栏、马来房屋、风筝和小船；没有为此次园区追加付费素材。原素材的授权文件和来源说明仍需与最终分发包一同归档。

## 本地数据层

```
Native XR input → Gameplay (Lantern / TaiChi / DragonBoat / Wau)
                         ↓ result adapters
                 LocalGameDatabase repository
                         ↓ parameterized SQL
             Windows SQLite engine (winsqlite3.dll)
                         ↓
       persistentDataPath/CulturalPark/cultural-park.db
                         ↓
                SQLite backup / results CSV
```

`LocalGameDatabase` 是四个游戏共同的数据入口。Windows 版本使用操作系统的 SQLite 引擎，不需要额外服务进程、账号密码或 Firebase 登录。SQLite 使用外键、WAL、完整同步和参数绑定。session ID 是主键，同一局重复收到完成回调不会增加第二条记录，也不能把已有记录重新分配给另一个玩家。

| 表 | 主键及主要字段 | 作用 |
|---|---|---|
| profiles | id；name；created_at；language | 本地玩家档案；昵称不等于云端认证账号 |
| sessions | id；profile_id；game_id；score；duration；completion；completed_at；completed_stages；total_stages；app_version；details_json | 每局结果。profile_id 外键关联 profiles.id |
| app_state | key；value | 当前所选玩家 |
| configuration | id；json | 本地文化文字和 Wau 设置 |

```mermaid
erDiagram
    profiles ||--o{ sessions : owns
    profiles {
        string id PK
        string name
        string created_at
        string language
    }
    sessions {
        string id PK
        string profile_id FK
        string game_id
        int score
        float duration
        float completion
        string completed_at
        int completed_stages
        int total_stages
        string app_version
        string details_json
    }
    app_state {
        string key PK
        string value
    }
    configuration {
        string id PK
        string json
    }
```

存档在 Unity 的 `Application.persistentDataPath`，不在 Assets。当前项目尚使用 DefaultCompany / My project，Windows 通常为 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\My project\CulturalPark`。后续更改公司/产品名会改变路径，需要先迁移存档。退出后文件仍保留；更换电脑不会自动同步。

“设置→导出数据库备份”使用 SQLite backup API，包含 WAL 中已提交的数据；不要在游戏运行时仅手工复制主 `.db` 文件。“导出成绩 CSV”导出本机所有玩家成绩，供答辩统计使用。应自行备份并管理这些文件。测试在 Library/FYP2 下使用独立数据库，不污染正式成绩。

各游戏保留原始计分：Wau/龙舟不截断成 100 分；灯谜/太极沿用各自既有评分。completion 字段按完成阶段数/总阶段数表示完成度；灯谜正确率另存 details_json.answerAccuracy，不能把“全部关卡完成”与“全部答对”混为一谈。它们都不代表专业太极动作正确率。太极仅根据双手控制器判定，师傅的步伐是示范，不包含玩家脚部、腿部或全身追踪。界面语言沿用现有 PlayerPrefs 全局偏好；profiles.language 列目前预留，不作为每个玩家独立语言设置的已完成功能。

旧 Firebase 项目、云端账号和成绩没有删除。旧本地 JSON 也没有覆盖或自动归到某个新玩家。此版本不做云端迁移或自动补传。原 SDK 和未使用的旧登录代码仍留在项目中供追溯；新入口不实例化旧 AuthSystem，当前四个游戏保存链路不调用 Firestore。

## 错误处理和边界

- 存储失败时，灯谜、太极和龙舟仍显示本局成绩，提示本地保存不可用；Wau 显示本地保存状态。
- 不可写目录、无效数值、重复结果、玩家隔离、重开连接、Unicode 和备份读回有自动验证。
- 数据库 schema_version 使用 SQLite user_version=1；遇到更高版本拒绝覆盖。
- 本地档案为同一台电脑上的体验身份选择，不是密码验证、RBAC、加密存储或防作弊系统。
- 单机 SQLite 不提供 50 个云端并发玩家、远程管理员、多设备同步或云端成绩证明。

## FYP2 Report 应与实现对齐

FYP1 中的云端账号/RBAC、50 人并发、离线后自动同步等目标，需在 FYP2 的 scope refinement / design changes 中说明调整为单机离线 PCVR；不要沿用已不成立的承诺。SQLite 可论证为无网络课堂演示、结构化成绩、可重建进度和可导出测试数据的设计选择。是否接受范围调整应在最终报告前向导师说明。

可据此绘制：部署图（PICO↔Windows PC↔SQLite）、分层架构图、数据库 ERD、入口/游戏状态图、结算写入时序图。云端若作为 future work，必须明确尚未实现。

报告前仍必须取得真实证据：PICO 手柄映射和舒适度、Windows 包冷启动/小游戏返回时长、帧率和资源占用、真实参与者 UAT 与文化学习反馈。Editor 自动测试和截图不能代替头显测试或 UAT，不能补写虚构参与者和帧率。

自动验证结果、实际截图和测量记录放在本目录。资源文件体积是源依赖体积，不等同于显存、运行内存或构建包大小。旧大地图未重新加载，因此没有可比的旧场景冷启动秒数，不应声称已经测出加载速度提升百分比。

## Windows 构建兼容性

启用 OpenXR 后，首次 Windows 构建揭示 AQUAS-Lite 屏幕纹理声明宏在单眼/双眼模式展开不同，以及旧示例后处理沿用 sampler2D 深度纹理声明的兼容性错误。水面分别处理双眼数组纹理和普通纹理声明；旧后处理改用本版 Unity 的深度声明/采样宏。构建预处理器逐个审核所有启用场景的依赖：仅在没有任何场景依赖该旧后处理目录时，剔除它由 Resources 强制打入包的着色器变体。这不表示旧后处理已完成双眼效果验收；它不参与当前游戏。示例源文件仍保留，实际游戏的着色器不在剔除范围；若将来游戏使用该目录，预处理器不会继续剔除它。

`windows-build.txt` 记录构建实际结果、体积和警告；构建工具同时要求错误数为零。开发包可用 `-fyp2-storage-check -fyp2-smoke-output <absolute-path>` 执行独立程序的 SQLite 自检，测试会使用临时数据库并退出，不作为头显或帧率测试。

## 2026-10-20 森林入口与编辑器稳定性修订

- 原大型地形依然不被主入口引用；森林使用 142 个 Conifers [BOTD] BIRP 预制体，保留网格 LOD，停用缺少材质的 billboard 层；另加入 52 棵简化后的 Poly Haven 小松树，以及新下载的扫描蕨类、酢浆草地被、木灯和木栈道素材。完整来源见 CREDITS.md。
- 四个入口和返回落点保持原布局；木栈道通向各项目，边缘有围栏及物理阻挡。树木数量是场景对象数量，不是已测得的性能指标。
- 2026-10-20 编辑器原生崩溃栈落在 OpenXR 的 Internal_PumpMessageLoop / ProcessOpenXRMessageLoop；此前还有场景卸载时 XRInputModalityManager 对即将销毁的控制器发出事件。此证据不能单独证明根因。
- 编辑器默认使用模拟器；Tools → FYP2 → Editor Input 可切换 Use XR Device Simulator / Use PCVR Headset。模拟测试暂时关闭内存中的自动 XR 初始化；真实头显模式暂时阻止自动生成模拟器，两者回到 Edit 模式后恢复；Windows 构建前也恢复设置。不是禁用 PCVR 构建中的 OpenXR。
- SceneTravel 在卸载前停用离开场景的模拟器和输入模态管理器，装载后重新启用当前场景的 InputActionManager 动作，避免旧实例回调和共享动作被旧场景关闭。
- 真正的 PICO 串流、设备控制、长期稳定性和帧率尚须实机验证。未经设备测试，不应在报告中写“已修复所有 OpenXR 原生崩溃”。

## 2026-10-20 森林概念细化

活动区约 26×38 米，外围地面延伸到 96×96 米以避免可见虚空边界。主路约从 Y=0.08 缓升到 1.28 米，分支经弧线连接原四个项目；不添加台阶或强制跳跃。四个入口及其返回落点保留布局，但按实际平台高度抬升。主路、分支和平台拥有连续碰撞地面，分岔口留空；水边有实体保护。

地面是 FastNoiseLite 辅助生成的静态网格，不重新引入大型 Unity Terrain。木板、栏杆和真实扫描木灯形成统一路面语言；Wau 木屋、太极亭、灯谜门楼与池中龙舟形成地标。欢迎牌、玩家选择、虚拟键盘、双语、历史和设置的流程保留。场景可由 CulturalHubBuilder 重新生成；编辑器验证对 91 个道路采样位置检查地面支撑、人体胶囊净空与坡度，并对所有抬升返回点执行往返验证。

实际截图见 forest-01-entry.png / forest-02-attractions.png / forest-03-overview.png。概念图的布局与气氛是还原目标，不声称现有模型和实时光照已达到逐像素相同。
