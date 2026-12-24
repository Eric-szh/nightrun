# 深空当铺：长夜 - 回合制战术搜打撤 / Probably Stolen: The Long Night

《深空当铺：可能是偷的》（Probably Stolen）的玩法模组源码。这里的每个版本和创意工坊上同版本号的模组是同一份：用这里的源码编出的 `NightRun.dll` 和工坊上的逐字节相同。

Source code of a gameplay mod for Probably Stolen. Each version here is the same as the Workshop release with the same version number: building this source produces a `NightRun.dll` byte-identical to the one on the Workshop.

## 编译 / Build

需要 .NET SDK 和装好的游戏（只在编译时引用游戏的程序集，不拷贝任何游戏文件）。

Requires the .NET SDK and an installed copy of the game (its assemblies are referenced at compile time only; no game files are copied).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Game "C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen"
```

编好的模组在 `build\NightRun`，和上传到工坊的文件夹一样。

The built mod is in `build\NightRun`, laid out the same as the Workshop upload.

## 目录 / Layout

- `src/NightRun`：模组本体 / the mod
- `src/NightRun.Rules`：战斗规则，纯 C#，不依赖游戏和 Unity / combat rules, plain C# with no game or Unity dependency
- `assets`：贴图、字表、声音 / sprites, localization, sounds
- `sample_mod`：给模组作者的样板，登记一把枪、一档射击模式、一个地点 / a sample for mod authors that registers a gun, a fire mode and a site

## 许可 / License

源码和资源以 [Apache License 2.0](LICENSE) 发布。转发或在自己的模组里使用这些代码时，请按许可证第 4 条附上 [NOTICE](NOTICE) 文件。

另有一个请求（不是许可证的要求）：如果你的模组用到了这里的代码或资源，希望在模组的发布页（比如创意工坊页面）写明基于《深空当铺：长夜》，并附上本仓库或工坊页面的链接。

游戏本体、它的程序集和原版素材不属于本仓库，不在这个许可之内。

The source code and assets are released under the [Apache License 2.0](LICENSE). If you redistribute them or use them in your own mod, include the [NOTICE](NOTICE) file as required by section 4 of the license.

One request, not a license requirement: if your mod uses code or assets from here, please say on its release page (for example its Workshop page) that it is based on Probably Stolen: The Long Night, with a link to this repository or the Workshop page.

The game itself, its assemblies and its original assets are not part of this repository and are not covered by this license.
