# 余烬之境 · 林间哨所

原创 3D 单机动作 RPG 的第二阶段角色与构筑试玩版，版本 0.2.0。目标是从篝火穿过石门，击败持锤的余烬卫士。走中央石道能体验群战，沿起点右手边的林缘可以绕行。倒下会回篝火，关掉游戏则结束本局。

## 试玩

解压 Windows x64 试玩包，保持文件结构不变，双击 `EmberRealm.exe`。键鼠操作和关卡说明见 [试玩说明](Docs/试玩说明.txt)。中文显示使用 Windows 上的微软雅黑或黑体。

| 移动 | 战斗 | 镜头与交互 |
|---|---|---|
| WASD 移动，左 Shift 冲刺 | 左键攻击，剑可三连，空格双闪避 | Q/E 或中键拖动旋转，滚轮缩放 |
| 受击后可走出预警圈 | 收刀时可闪避，之后手动接下一刀 | 篝火旁 R 主动刷新，Esc 暂停，暂停时 Q 退出 |

篝火旁按两次 F 拾取弓和杖。B 开关背包，W/S 或上下键选择，Enter 换装或卸下防具。右键和 C 使用武器技能，同一按键的冷却跨武器保留。单局内每件物品只拾取一次。

## 工程

用 Unity Hub 将本目录作为本地项目打开。编辑器版本为 6000.7.1f1，打开 `Assets/Ember/Scenes/Outpost.unity` 后点 Play。检查器可调整 `Assets/Ember/Generated/Outpost.asset`。源代码包已含制作好的 FBX 与动画，无需重新运行建模或装配脚本。若通过 Git 获取，先确认 Git LFS 文件已取回。

Blender 5.3.1 可直接打开 ArtSource 中的六个 .blend。模型均为本项目独立制作，使用程序化网格、逐面投影 UV 与共享材质。Unity 的 URP 基础设置、TextMeshPro 运行资源和 Liberation Sans 来自本机安装的 Unity 包，随附字体许可见 Assets/TextMesh Pro/Fonts。

## 命令行复验

以下 PowerShell 示例从项目根目录运行，请先关闭这个项目的 Unity 窗口。按本机安装位置设置 Unity 路径。普通打开、验证和构建均无需重建场景。

```powershell
$editor = 'E:\Apps\UnityEditors\6000.7.1f1\Editor\Unity.exe'
[IO.Directory]::CreateDirectory((Join-Path $PWD 'Logs')) | Out-Null
$root = '"' + $PWD.Path + '"'
$job = Start-Process -FilePath $editor -WindowStyle Hidden -Wait -PassThru -ArgumentList @('-batchmode','-nographics','-projectPath',$root,'-executeMethod','Ember.Editor.Outpost.Package','-logFile','Logs/package.log','-quit')
if ($job.ExitCode -ne 0) { throw '检查 Logs/package.log' }
$game = Start-Process -FilePath 'Builds\EmberRealm\EmberRealm.exe' -WindowStyle Hidden -Wait -PassThru -ArgumentList @('-batchmode','-emberCheck','-logFile','Logs/trial.log')
if ($game.ExitCode -ne 0) { throw '检查 Logs/trial.log' }
```

- 只检查场景与战斗规则时，将入口换为 `Ember.Editor.Outpost.Verify`。编辑器实战入口为 `Ember.Editor.Outpost.PlayTest`，使用 `-emberCheck` 替换 `-quit`，协程会在完成时退出。追加 `-clearRoad` 做清场路线验证，默认用剑，可再加 `-bow` 或 `-staff`。
- 独立包的 `-emberCheck` 不加 `-batchmode` 时还会将相机帧保存到运行目录的 PlayChecks。正常试玩无需参数。
- `Tools/build_art.py` 和 `Ember.Editor.Outpost.Assemble` 仅用于完整再生成。前者写入同名 Blender 和 FBX 资产，后者会重建场景。先保留手工修改，建议只在测试副本中使用。
- 如需在测试副本重新生成模型，可执行 `& 'E:\blender-5.3.1-windows-x64\blender.exe' -b --factory-startup --python-exit-code 1 --python Tools/build_art.py`。

## 设计与验证

[游戏设计](Docs/GDD.md) · [技术架构](Docs/TDD.md) · [资源制作](Docs/ArtPipeline.md) · [可行性与路线](Docs/Roadmap.md) · [测试报告](Docs/TestReport.md) · [项目规则](AGENTS.md)

本次交付以战斗为主，尚未加入音效和音乐。完整 JSON 存档、随机词条、委托、村庄、地牢及火种重建属于后续 MVP。
