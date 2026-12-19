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
- `src/NightRun/Director` 中的战斗、回放和界面逻辑与主程序一同编译。长夜内部方法直接调用指挥逻辑，Harmony 只用于游戏本体。检测到旧插件启用时，内置入口和指挥相关处理让位，避免双方同时处理同一行动。旧插件加载失败时，应停用旧插件再重启。
- `Director/Online.cs` 定义指挥请求接口。扩展接收已序列化的候选，返回响应。主包负责回合、对象、候选、行动有效性和奖励资格校验。离线模拟不会算作有效联网奖励。
- `assets/DirectorTextures` 共 120 个 PNG，含 12 张芯片阶段像素图。构建时分别复制到 `Textures` 和 `Textures/Items`。物资计划 `HiveLootPlan.json` 嵌入主 DLL。
- 兼容 `local.rat_director.hive09`、`district09`、`district09b`、原有芯片物品 ID 及成长标签。读进度时优先查当前存档的 `nightrun`，仅当键不存在时才查 `local.nightrun_rat_director`。空值有效。新数据只写入长夜。旧记录保留，回退后旧插件无法读取此后仅写入长夜的增量。

## 内部调用与游戏本体补丁

以 `94a311c` 为迁移前基线。[清单](tests/reports/22-targets.tsv)按类与目标方法的对应关系记录原始签名和处理阶段。一个类可以处理多个方法，同一方法也可能由多个类处理。

| 原指挥补丁类 | 数量 | 当前处理方式 |
| --- | ---: | --- |
| 规则、回合、路线与回放 | 113 | 由规则源码直接调用。主模组定义 `NIGHTRUN_HOST`，规则库可单独构建 |
| 会话、目标板和挑战 | 51 | 由会话及面板代码直接处理 |
| 战斗视图 | 59 | 绘制、资源复用、回放和清理在对应视图方法中执行 |
| 已停用的旧悬停实现 | 2 | 移除 `CellHoverPatch` 和 `HoverInvalidation`，由长夜 `FlushHover` 统一刷新 |
| 与原长夜重复的游戏入口 | 2 | 拆叠沿用 `SplitItemPatch`，试战收集器沿用 `ReturnStoreAddPatch` |
| 仍需监听的游戏入口 | 15 | 只处理 `Assembly-CSharp` 中的 18 个方法 |

共迁移 223 个类在 214 个内部方法上的 245 条关系。对应的开始检查、完成回调和清理分别在调用处执行，发生异常时通过 `finally` 恢复临时状态。保留的 15 个类与长夜已有 29 个类合计 44 个，解析出 48 个互不重复的游戏方法。发布构建排除了开发用命令行语言补丁。部分内部方法仍保留历史类名及既有反射工具，判断补丁以编译后属性、注册调用和实际目标为准。

| 保留的指挥补丁 | 类数 / 游戏方法数 | 需要游戏入口的原因 |
| --- | ---: | --- |
| `StoreItemInput`、`StoreShortcutInput`、`StoreDoubleClickInput` | 3 / 3 | 店铺的三个独立输入循环会绕过 UI 射线检测，需在试战及弹窗期间拦截误操作 |
| `SingleTransfer`、`GroupTransfer`、`TransferAccepted` | 3 / 3 | 单拖、组拖和槽位接收在游戏背包完成，必须核实实际转移结果 |
| `HiveChipArt`、`HiveChipLearning`、`HiveChipTip`、`HiveChipEffects` | 4 / 7 | 游戏生成图标、结算机器操作、生成说明及应用四个模块效果，需区分据点芯片与普通芯片 |
| `HiveCrateContents`、`HiveCacheScope`、`HiveCacheLoot` | 3 / 3 | 游戏创建容器和生成缓存掉落时按据点规则过滤物品 |
| `TrialTamper`、`TrialUnpack` | 2 / 2 | 游戏判定防拆触发并执行材料解压，需同步拆解结果及隔离试战物资 |

`tests/NativeCalls` 每次构建测试时读取发布 DLL 和基线清单，按完整签名核对原生调用和清理路径，解析包括两个多目标枚举器在内的全部游戏补丁。遇到失配、重复目标、非游戏目标或运行时直接注册时失败。`report.json` 中的 `NativeCalls.GameTargets` 列出本次解析的每个游戏方法及负责的类。检查器只读取程序集并枚举目标，不安装补丁。离线测试对引擎边界使用的 Harmony 探针独立编译，不随主包分发。

此外，发布版 0.8.6.1 在这份清单之前已有 8 个补丁迁入源码。每次构建测试都核对这 8 个入口，详见报告的 EarlierMappings。两部分合计覆盖原版 250 个补丁类。使用 PowerShell 参数 -LegacyFolder 指定原版包内含 NightRunRatDirector.dll 的模组目录，即可额外验证原版哈希、补丁类集合、类型及方法差异清单、120 张贴图和内嵌掉落表。对照工具仅读取旧 DLL 元数据和资源。方法签名核对不覆盖方法体行为，仍需执行回归。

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

每次调用统一入口都会重建和扫描两个包。使用独立的工作树运行，不要同时向同一个构建目录写入。结果写入 `build/checks/validation-*/report.json` 和同目录日志，失败时查看 `FailedStage`。历史检查点摘要保存在 `tests/reports`。报告 11、12 对应首次可运行版本，实机发现离线提示截断、背包收起后敌方血条暂时移位。报告 13 至 16 验证了这两处修复，又在实机发现关闭 AI 设置时的点击会误选下层挑战。报告 17 至 20 对应原生调用迁移前的版本，含 Unity、独立重建后的压力测试、全量回归与实机复测。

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
$session = & .\tests\Live-Native.ps1 -Action Launch -Offline .\tests\reports\27-full.json
& .\tests\Live-Native.ps1 -Action Watch -Session $session.Session
# 退出游戏后
& .\tests\Live-Native.ps1 -Action Verify -Session $session.Session
```

更换构建后改用对应的 Full 报告。加载条件是 `LoadMatches`、`TargetUnchanged` 同时为真。用载入界面的复制按钮创建新槽，并将界面上的「副本」、天数、时间与 `NewSlots` 相互核对。睡觉后游戏可能去掉「副本」后缀。此时还需将天数、余额和秒级时间与本次唯一新槽的 `CopyWriteTimes` 核对。不能唯一确定时不要载入。读档后检查 `LoadedCopies` 的槽号和天数，确认 `OtherLoads` 为 0。核对目标板、开局、战斗、开箱、撤离、结算、返店和二次读档。退出后核实 `OriginalSlotsIntact`、`InstallUnchanged` 和 `ChangedGlobals`，异常按堆栈逐条检查。

恢复原安装时先退出游戏，将本轮新增的本地主包和可选扩展目录分别移到 Mods 之外留存。确认原工坊长夜和本地旧插件实际启用情况。若游戏要求重新核对来源，由玩家本人审阅。不要用测试副本覆盖旧档，也不要将私有备份、截图、日志、游戏程序集或密钥放进分发包。

## 原生调用迁移的验收范围

报告 22 建立基线，23 验证规则和战斗回放，24 验证会话，25 验证常规和大师 Unity 场景，26 核对游戏补丁和物品交互。报告 27、28 分别记录全量回归与独立源码构建的压力测试。Unity 缩放用例加载候选包实际贴图，逐格检查 391 个地块、染色与点击坐标，并检查中枢插槽和浮签。此轮保留现有游戏安装，未启动 Steam 游戏，未读写玩家存档。可选扩展使用模拟响应。

## 迁移前的实机记录

- 上游主仓库 0.3.6 的本机重建与订阅版 DLL 指纹不同。方法体比对的八处差异限于编译器生成的迭代器清理代码，详见报告 01。候选版以主仓库源码为准。
- 在游戏 101-REV5 的三个新副本分别验证了未投保倒地、医材带回与跨日重读、弹窗隔离。报告 12 的正常撤离及显示问题由报告 16 复核，报告 16 的误点由报告 20 复核。关窗后普通挑战保持 0/3，主动点击同一位置可切换。临时调整的每箱件数倍率也能保留。每轮既有存档槽内容均未变，游戏更新了全局文件和存档索引。
- 双图全路线、过道截击和七房间连续回放主要由自动化覆盖。实机走到环形分拣区的卸货月台、冷凝管廊和医材冷库，未自然触发过道截击，也未实机打通中枢。扩展仅用替身测试请求与响应，未调用真实服务。
- 主仓库允许玩家拖动并保留装备栏位置。沿用了该布局逻辑。如果展开背包时挡住目标板或结算图，可收起背包或挪动装备栏。

## 导出与核验

在独立源码目录以相同工具链构建两包。将独立目录下的 `build` 路径传给 `-CleanBuild`，指定尚不存在的输出目录。脚本核对 Full 报告、清单、两次构建的全部文件和 ZIP 内每个条目的 SHA-256。报告 29 记录原生调用迁移后的两个安装包摘要，报告 21 对应迁移前版本。

```powershell
& .\tests\Export-Candidate.ps1 -Report .\tests\reports\27-full.json -CleanBuild $independentBuild -Output .\build\verified-export
```

安装时仅将所选 ZIP 中的模组子目录放进游戏的 `Mods`。请保留随包的许可和说明。源码 ZIP 可单独查看或重建。增量 Git bundle 需要主仓库已有 `4470fad`，包含本地接入分支和各阶段检查点。校验值见交付目录的 `SHA256SUMS.txt`。
