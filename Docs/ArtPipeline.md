# 余烬之境 · Blender 与 Unity 资源规范

## 美术与尺寸

独立建模使用 Blender 5.3.1。低多边形硬边造型配暖金与青绿的互补色。角色约 3～4 头身，先保证俯视轮廓和攻击方向清晰。源文件使用米制，1 个场景单位对应 1 米。在 Blender 里 Z 向上，正面朝 -Y，导出采用 -Z Forward、Y Up。在 Unity 里以角色正面朝 +Z、右手位于 +X 为准。

| 资产 | 源文件 | 输出及原点 |
|---|---|---|
| 玩家 | Warden.blend | Warden.fbx，双脚中点在地面 |
| 普通怪与精英 | Hollow.blend、Sentinel.blend | 各自同名 FBX，共用同一套骨骼命名，精英在场景放大 |
| 可拆卸武器 | Armory.blend | Starblade、Maul，握柄中心为局部原点，刃尖沿长轴 |
| 第二阶段装备 | Equipment.blend | Models/Resources 下的弓杖、头盔、胸甲、护胫、饰品和掉落标记，按掌心或各自骨骼原点挂接 |
| 场景套件 | Outpost.blend | 树、岩石、野花、石墙、石柱、木箱、篝火、路面和岛体，地面接触点为基准 |
| 灰烬王 | CinderKing.blend | CinderKing.fbx，独立王冠和肩甲剪影，复用九段动作，握持双刃斧 |
| 村庄与地牢 | ColdEmber.blend | Lodge、ColdForge、Envoy、Smith、RuneGate、Vault、TowerShield、SunAxe。前六件以地面为基准，后两件按左右掌心挂接 |
| 铁匠铺修复件 | Forgework.blend | Models/Resources/Forgework.fbx。以 ColdForge 地面原点定位，叠加火焰、铜箍、炉徽、锤钳和炽热锻坯，沿用工位碰撞 |
| 村西训练靶 | TrainingPost.blend | Models/Resources/TrainingPost.fbx。地面原点，木支架、金属箍与红白靶面。保留模型导入轴，外层节点负责朝向和碰撞 |
| 哨所西侧断桥 | BrokenBridge.blend | BridgeGully、BridgeWreckage、BridgeDeck。三件共享沟心地面原点，沿南北通行 |

源文件按用途分组，工程中每件可替换模型单独导出。新名称使用英文 PascalCase。场景套件和武器在源文件中为便于查看而铺开，逐件导出时将物体放回局部原点，不把陈列坐标写进 FBX。注意保留 Unity 现有 .meta。

## 动画和换装

骨架用 Base、Hips、Spine、Head、Cloak 和左右侧 Arm、Elbow、Palm、Leg、Shin。以刚性分组蒙皮保留铠甲的切面。右手握持点 PalmR，SwordAim 与 SwordUp 提供朝向。武器是独立模型，在 LateUpdate 中跟随动画。后续头盔和护甲应使用统一的骨架和绑定姿势，验证极限姿势下的穿插。

| 片段 | 帧区间，30 fps | 用途 |
|---|---|---|
| Idle / Run | 0～30 / 31～47 | 循环待机和跑动 |
| Slash / Return / Cleave | 48～66 / 67～85 / 86～110 | 三段近战 |
| Evade / Stagger | 111～122 / 123～134 | 闪避与受击 |
| Smash / Fall | 135～171 / 172～189 | 蓄力重砸和倒地 |

动作由 Blender 中的时间线标记切分。导出关闭 Add Leaf Bones，选中网格与骨架，烘焙当前时间线。Unity 使用 RigImport 的剪辑区间和 Generic Avatar，不启用根运动。变更帧段时要同时核对导入器和战斗时刻。

## 材质与更新

- 原型使用几何分色和逐面平面投影 UV，模型没有外部贴图依赖。当前 UV 可重叠。需要手绘或烘焙的正式资产另做无重叠展开，并留出贴图间距。
- 色板见 Assets/Ember/Models/Palette.csv。统一复用同名 URP 材质。护甲与石头靠明暗切面分区，发光仅用于符文、火焰和预警等重点。
- Tools/build_art.py 是当前程序化建模源。运行前检查工作区差异，并在独立副本中生成。脚本会写出同名 .blend 和 .fbx，手工改过的源文件不可直接覆盖。手工维护的资产可从 Blender 单独导出，保留原点、材质槽名和骨架层级。
- 第三阶段单独使用 `--python Tools/build_art.py -- --phase3`，由 Tools/journey_art.py 生成静态套件，保留旧色板、模型和场景。Unity 的 `Outpost.BuildJourney` 读取色板材质并装配独立预制体。更新源模型前先保留手工修改。
- 第四阶段在独立副本中使用 `--python Tools/build_art.py -- --phase4`，仅生成 Forgework 源文件和 FBX。运行时挂接在 Hearthvale/ColdForge 下，复用共享材质。无需重新生成场景或村庄预制体。
- 第六阶段在建有 ArtSource 和 Assets/Ember/Models/Resources 的独立副本中用 `--python Tools/build_art.py -- --phase6` 单独导出训练靶。由 Encounter 在栖火村挂接。静态件不绑定角色骨骼，命中按角色现有普攻释放帧判断。
- 第十二阶段使用 `--python Tools/build_art.py -- --phase12` 单独导出断桥三件套。在同版本编辑器可用 `Outpost.BuildBridge` 为尚未加入桥的哨所装配西侧桥槽，已有装配可继续替换同名 FBX。
- 逐件验收包括正反面法线、比例、离地高度、轮廓、材质、边界、握点、动画和遮挡。用修改剑身后的 FBX 替换测试副本，复核武器挂接和挥击，再决定是否合入。
