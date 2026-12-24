# 样板模组 / Sample mod

一把枪、一档射击模式、一个夜行地点，全部通过长夜的公开接口登记（接口版本 3）。每一栏能写什么，看《附属模组指南》第四节。

One gun, one fire mode and one night site, all registered through The Long Night's public interface (interface version 3). For every field you can set, see section 4 of the Add-on Guide.

## 编译和安装 / Build and install

需要 .NET SDK 和装好的游戏。

Requires the .NET SDK and an installed copy of the game.

```powershell
dotnet build -c Release
```

游戏不在默认位置：`dotnet build -c Release -p:Game="D:\SteamLibrary\steamapps\common\Probably Stolen"`。

If the game is installed elsewhere, pass its folder with `-p:Game="..."` as above.

把 `build` 文件夹里的东西拷进游戏的 `Mods\YourMod\`，在主菜单的模组列表里启用，重启游戏。

Copy the contents of `build` into the game's `Mods\YourMod\`, enable the mod in the main menu's mod list, and restart the game.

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
| `SampleMod.cs` | 入口，和地点的货里那件自己的物品 / Entry point, and the item used in the site's loot |
| `SampleGun.cs` | 枪、射击模式、敌人拿的那把 / The gun, its fire mode, and the version enemies carry |
| `GuideSite.cs` | 地点：一张路线图、两张房间布局、三个函数 / The site: one route map, two room layouts, three functions |
| `FireContext.cs` | 开火函数的帮手 / Helper for fire functions |

## 不对的时候 / If something is wrong

长夜不收的栏和原因都写在日志里：`%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModData\nightrun\probe_latest.txt`，搜“登记”。

Anything The Long Night rejects is written to its log with the reason: the same path as above, search for "登记" (the log is in Chinese).
