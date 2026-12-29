---
name: emberrealm-playtest-build
description: 构建 EmberRealm 的 Windows 试玩包并验证 Outpost 战斗。用于此 Unity 仓库的 -emberCheck、试玩回归、编译和打包问题，以及检查交付前的日志与退出码。
---

# EmberRealm 试玩与构建

- `ProjectSettings/ProjectVersion.txt` 指定编辑器版本。使用对应的 `Unity.exe`。可以从同版本的运行中进程或 `Library/EditorInstance.json` 找到安装路径。
- `Assets/Ember/Editor/Outpost.cs` 的 `Ember.Editor.Outpost.Verify` 检查场景、骨骼、武器握点和战斗状态机。只需要这层检查时，用 `-batchmode -nographics -quit -projectPath <项目根目录> -executeMethod Ember.Editor.Outpost.Verify -logFile <日志文件>`。
- `Outpost.Package` 先运行 `Verify`，再生成 `Builds/EmberRealm/EmberRealm.exe`。`Outpost.Assemble` 会重建 `Outpost.unity`，只在任务需要重新生成场景时调用。

在项目根目录执行完整构建与试玩，`-UnityEditor` 传入实际编辑器的完整路径。

```powershell
& ./.agents/skills/emberrealm-playtest-build/scripts/Invoke-EmberRealmCheck.ps1 -UnityEditor $unityEditorPath
```

如果有编辑器或构建占用同一工程，把 `Assets`、`Packages`、`ProjectSettings` 复制到 `Builds/` 下独立的项目目录，用 `-ProjectPath` 指向副本。这样可以保留当前编辑器状态并独立生成验证包。交付时保留完整的 `Builds/EmberRealm/` 目录，包括同级 DLL 和 `EmberRealm_Data`。

脚本构建后会启动刚生成的 Player 并传入 `-batchmode -emberCheck`。`PlayCheck.cs` 通过 `Encounter.Step` 执行篝火出发、镜头转动、攻击扣血、败退复活、主动刷新、绕路、闪避和击败哨兵。批处理会跳过截图。已有包可单独用相同参数运行，并加 `-logFile <新的日志路径>`。

检查本次 `Logs/embercheck-*/` 中的 `build.log` 和 `player.log`。成功需要两个进程均返回 0，构建日志有 `OUTPOST VERIFIED` 和 `WINDOWS BUILD PASSED`，试玩日志有关键断言和 `TRIAL EXIT 0 errors=0`。失败时从首个异常或失败断言定位原因，保留两份日志，并在 `Docs/TestReport.md` 记录实际结果。需要验证画面、键鼠操作或手感时，另外打开正常的 Windows 试玩包实际检查。
