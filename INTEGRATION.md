# 长夜指挥原生接入说明

本分支以长夜 `4470fad` 为基础，接入长夜指挥 `0.8.6.1`。候选主包沿用 `nightrun` 和 `0.3.6`，便于本地测试旧接口与存档。它与工坊原版内容不同。请以构建报告的 SHA-256 识别测试对象。发布前由主仓库确定新版本号，同时复核界面及兼容规则。

## 两个产物

| 目录 | 模组 ID | 权限 | 作用 |
| --- | --- | --- | --- |
| `build/NightRun` | `nightrun` | 无 | 主模组，包含完整据点、战斗、拆解、芯片、奖励校验与回放 |
| `build/NightRun.DirectorOnline` | `nightrun.director_online` | `network` | 依赖本分支主包，负责 DeepSeek 请求与会话认证 |

离线玩家只需第一份。请先结束当前夜行，退出游戏，再换用相应本地目录。旧版「长夜 · 流窜AI指挥」需要停用。保留工坊订阅时，同 ID 本地副本会优先加载。来源变化可能需要在改装件界面重新审阅。未实际加载前不要打开存档。

可选扩展不能搭配未接入本接口的工坊原版。仅用户主动验证或开启指挥后才需要连接 DeepSeek。验证及指挥可能产生费用，会发送战局、候选行动及战斗摘要。无需为离线主包授予任何网络权限。卸载扩展时清空凭据、取消请求，保留主包的合法性检查、原生回退、结算和离线重放。历史录像建议使用录制时的版本组合。

## 接入位置

- `src/NightRun.Rules/HiveDistrict.cs` 保存双路网、七房间、入口、撤离点和独立地图抽取。地点不参与原有五个地点的三槽抽签。沿用了第一阶段 `727b2b0` 的地点标识、独立抽图、目标板对照和入口覆盖思路。地图和机制采用 0.8.6.1 版本。旧阶段的普通守卫、无锁门和无途中截击假设不再适用。
- `NightRunMod.cs` 是主包唯一入口。目标板、房间准备和撤离发放分别由 `TargetBoard.cs`、`RunSession.Room.cs` 和 `RunSession.Finish.cs` 直接接入。分类出口不会改写房间物资表。入口转成的出口不发分类物资。
- `src/NightRun/Director` 中的战斗、回放和界面逻辑与主程序一同编译。仍有 242 个 Harmony 补丁类，含对游戏本体和长夜内部方法的补丁。检测到旧插件启用时，内置入口和这些补丁让位，避免双方同时处理同一行动。旧插件加载失败时，应停用旧插件再重启。
- `Director/Online.cs` 定义指挥请求接口。扩展接收已序列化的候选，返回响应。主包负责回合、对象、候选、行动有效性和奖励资格校验。离线模拟不会算作有效联网奖励。
- `assets/DirectorTextures` 共 120 个 PNG，含 12 张芯片阶段像素图。构建时分别复制到 `Textures` 和 `Textures/Items`。物资计划 `HiveLootPlan.json` 嵌入主 DLL。
- 兼容 `local.rat_director.hive09`、`district09`、`district09b`、原有芯片物品 ID 及成长标签。读进度时优先查当前存档的 `nightrun`，仅当键不存在时才查 `local.nightrun_rat_director`。空值有效。新数据只写入长夜。旧记录保留，回退后旧插件无法读取此后仅写入长夜的增量。

## 构建与回归

在仓库根目录使用 PowerShell 7.4 或更高版本。实测使用 .NET SDK 10.0.405 和 .NET 8 运行时。游戏与 Unity 测试模板均由本机提供。构建目录仅放自动产物，主包构建会重建 `build/NightRun`。

```powershell
$game = 'D:\game\steamapps\common\Probably Stolen'
& .\build.ps1 -Game $game
& .\build-online.ps1 -Game $game
& .\tests\Invoke-IntegrationTests.ps1 -Game $game -Profile Quick
& .\tests\Invoke-IntegrationTests.ps1 -Game $game -Profile Full -Seeds 10 -Template 'D:\workspace\NightRunTestLab\Build'
& .\tests\Invoke-IntegrationTests.ps1 -Game $game -Profile Stress
```

每次调用统一入口都会重建和扫描两个包。使用独立的工作树运行，不要同时向同一个构建目录写入。结果写入 `build/checks/validation-*/report.json` 和同目录日志，失败时查看 `FailedStage`。历史检查点摘要保存在 `tests/reports`。报告 11、12 对应首次可运行版本，实机发现离线提示截断、背包收起后敌方血条暂时移位。修复后请使用报告 13 起的构建指纹。

| 选项 | 检查范围 |
| --- | --- |
| Build | 主包、独立规则库、可选扩展、扫描、贴图和输入 |
| Quick / Replay / OnlineMock | 两套回放、模拟回复、接入和卸载扩展，不向真实服务发送请求 |
| Combat | 快速回归和两区战斗，每种子 24 场 |
| Hive / Migration | 旧插件互斥、接口变动、地图可达性、戒备、熟路、新闻、芯片、旧记录、回放和撤离 |
| Extended | 工具栏、悬停、物资压缩、标记、拆解 |
| Unity | 使用本地 2021.3.45 测试模板，常规及大师场景，独立进程运行，含据点镜头偏移和普通房间头顶栏对照 |
| Full | 以上全部常规用例，仍不启动玩家的 Steam 游戏 |
| Stress | 每难度两图三入口各 10 个种子，共 180 路线、1,260 房间 |

离线 CLR 用例在临时目录加载待测主包，仅对指挥相关补丁运行隔离测试。测试使用替身隔离 Unity 本机函数、店铺和持久化。战斗程序分别测试守卫行为回放及清空敌人后的搜索和路线验证。途中撤离用例在 `FinishRun` 边界截获，结算发货另测。以上不能代替完整游戏中的实机验收。

## 游戏实测与恢复

安装主包后确认旧插件和联网扩展均已停用，游戏进程已关闭。以下脚本管理启动、私有备份和审计，不改动信任设置，不选择存档。

```powershell
$session = & .\tests\Live-Native.ps1 -Action Launch -Offline .\tests\reports\14-full.json
& .\tests\Live-Native.ps1 -Action Watch -Session $session.Session
# 退出游戏后
& .\tests\Live-Native.ps1 -Action Verify -Session $session.Session
```

更换构建后改用对应的 Full 报告。加载条件是 `LoadMatches`、`TargetUnchanged` 同时为真。用载入界面的复制按钮创建新槽，并将界面上的「副本」、天数、时间与 `NewSlots` 相互核对。禁止按最近槽号直接进入。核对目标板、开局、战斗、开箱、撤离、结算、返店和二次读档。退出后核实 `OriginalSlotsIntact`、`InstallUnchanged` 和 `ChangedGlobals`，异常按堆栈逐条检查。

恢复原安装时先退出游戏，将本轮新增的本地主包和可选扩展目录分别移到 Mods 之外留存。确认原工坊长夜和本地旧插件实际启用情况。若游戏要求重新核对来源，由玩家本人审阅。不要用测试副本覆盖旧档，也不要将私有备份、截图、日志、游戏程序集或密钥放进分发包。
