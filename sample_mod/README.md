# 样板模组 / Sample mod

一把枪、一档射击模式、一个夜行地点、一种敌人、一个友方，全部通过长夜的公开接口登记（友方要接口版本 6，别的要 4）。从头做起看《附属模组指南》的[做出第一把枪](https://nightrun-wiki.pages.dev/附属模组指南/做出第一把枪)，每一栏能写什么看[指南](https://nightrun-wiki.pages.dev/枪械模组兼容指南)各页。

One gun, one fire mode, one night site, one enemy and one ally, all registered through The Long Night's public interface (the ally needs interface version 6, the rest 4). To start from zero, follow [Your First Gun](https://nightrun-wiki.pages.dev/en/Add-on_Guide/Your_First_Gun) in the Add-on Guide. For every field you can set, see the other pages of the [guide](https://nightrun-wiki.pages.dev/en/Gun_Mod_Compatibility_Guide).

## 编译和安装 / Build and install

需要 .NET SDK 和装好的游戏。

Requires the .NET SDK and an installed copy of the game.

```powershell
dotnet build -c Release
```

游戏不在默认位置：`dotnet build -c Release -p:Game="D:\SteamLibrary\steamapps\common\Probably Stolen"`。

If the game is installed elsewhere, pass its folder with `-p:Game="..."` as above.

把 `build` 文件夹里的东西拷进游戏的 `Mods\YourMod\`，在主菜单的“改装件”里激活，重启游戏。

Copy the contents of `build` into the game's `Mods\YourMod\`, activate the mod under "Mods" in the main menu, and restart the game.

## 改成你自己的 / Make it yours

- 把所有文件里的 `yourmod` 换成你的模组 ID：代码、`manifest.xml`、两份字表都有。
- `YourMod` 是程序集名和命名空间，要改就在 `SampleMod.csproj`、`manifest.xml`、`.cs` 里一起改。
- `FireContext.cs` 原样留着：它是开火函数的帮手，长夜自己的射击模式用的是同一份。

In English:

- Replace `yourmod` with your mod ID in every file: the code, `manifest.xml` and both localization tables.
- `YourMod` is the assembly name and namespace. If you change it, change it in `SampleMod.csproj`, `manifest.xml` and the `.cs` files together.
- Keep `FireContext.cs` as it is. It is the helper for fire functions, and The Long Night's own fire modes use the same file.

## 文件 / Files

| 文件 / File | 内容 / Contents |
|---|---|
| `SampleMod.cs` | 入口，和地点的货里那件自己的物品。试枪的那一行在 `Init` 里 / Entry point, and the item used in the site's loot. The line for testing the gun is in `Init` |
| `SampleGun.cs` | 枪、射击模式、敌人拿的那把 / The gun, its fire mode, and the version enemies carry |
| `GuideSite.cs` | 地点：一张路线图、两张房间布局、三个函数 / The site: one route map, two room layouts, three functions |
| `GuideFoe.cs` | 敌人：一只会吐酸的僵尸，和它的意图卡 / The enemy: a zombie that spits acid, and its intent card |
| `GuideFigure.cs` | 会动的人和自己的动作：僵尸的四张底图和拖步，主角的按钮“挥手” / An animated figure and your own motions: the zombie's four base pictures and its shamble, and the hero's "wave" button |
| `GuideAlly.cs` | 友方：一只自己冲过去咬人的机器狗，和放它、咬人的两个按钮 / The ally: a robot dog that runs at enemies and bites, with the release and bite buttons |
| `GuideSupport.cs` | 按钮“呼叫支援”：扫射、轰炸、空投 / The "call support" button: strafe, bombing and air drop |
| `GuideRats.cs` | 两种老鼠特性，和鼠群的按钮“尖叫” / Two rat traits, and the "screech" button of the rat pack |
| `GuideNight.cs` | 一条今晚情况、一条挑战、一条精锐词条、一件辅助格物品 / One of tonight's events, a challenge, an elite affix and a utility slot item |
| `FireContext.cs` | 开火函数的帮手 / Helper for fire functions |
| `Examples` | 指南里的例子，编得过，没有登记，只供抄；不要可以整个删掉 / The examples from the guide. They compile but are not registered; delete the folder if you do not need it |

## 不对的时候 / If something is wrong

长夜不收的栏和原因都写在日志里：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModData\nightrun\probe_latest.txt`，搜“登记”。

Anything The Long Night rejects is written to its log with the reason: the same path as above, search for "登记" (the log is in Chinese).
