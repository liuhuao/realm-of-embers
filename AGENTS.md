# 余烬之境 · 项目协作规则

## 工作约定

- 默认中文，先说明目标、影响范围和验收方法。多步工作写出计划与验证。先检查当前目录、子目录规则、Git 状态和差异，保留本地改动。
- 根目录是 Unity 项目。使用 ProjectSettings/ProjectVersion.txt 指定的编辑器。不要自动升级引擎、重新导入外部教程工程或改全局 Git、代理和凭据。
- 本项目以个人开发和 Windows 离线单机为首要目标。先完成能玩的最小改动。第一阶段聚焦战斗，正式 JSON 存档、装备成长与铁匠铺属于 MVP。
- 需求和里程碑以 Docs/GDD.md、Docs/Roadmap.md 为准。实测和计划分开记录，未验证的内容说明原因。

## 代码与资源

- 游戏逻辑在 Assets/Ember/Scripts，编辑器工具在 Assets/Ember/Editor，命名空间分别用 Ember 和 Ember.Editor。C# 类型与公开方法用 PascalCase，局部值用 camelCase。一个可挂载脚本与同名文件对应。
- 优先复用已有组件、URP、Input System、Cinemachine、Animator 和 UnityEngine.AI。攻击、生命和时序参数改 BattleRules 与场景引用的 Outpost.asset。禁止运行时写回共享配置。
- 玩家攻击、敌人预警、血量、当前区域进度分别只有一处结算。输入与状态更新分开。死亡、主动刷新、结束一局是三个不同操作。
- 模型在 Blender 独立制作。保留 ArtSource 的源文件，导入 FBX 时遵循 Docs/ArtPipeline.md。禁止让批处理覆盖未合并的手工改模和场景。场景生成入口会重建 Outpost.unity，常规改动无需重新生成。
- 移动资源保留 .meta，不提交 Library、Temp、Logs、Builds、Releases、UserSettings 及本机凭据。FBX、BLEND 和 PNG 按 .gitattributes 使用 Git LFS。
- 未经授权不增装依赖，不修改仓库外文件，不提交、不推送。禁止将系统字体和无授权素材打包为项目素材。

## 提交前验证

1. 先针对改动做最小检查。战斗修改运行 Outpost.Verify，检查连击、充能、握点与动作。场景改动追加编辑器实战回归。
2. 改模型时核对体型、法线、朝向、原点、导出比例、骨骼、材质、武器握点与碰撞。调整界面要检查目标分辨率和较窄窗口下的遮挡及可读性。
3. 交付时按 README 重新构建和解压试玩包。检查进程退出码、异常日志与关键断言，保留验证记录。不要用自动路径通过率代替真人手感结论。
4. 最后检查差异、意外文件、敏感信息和未使用代码，在 Docs/TestReport.md 更新真实结果。
