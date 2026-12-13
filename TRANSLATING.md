# 给长夜做翻译 mod / Translating The Long Night

下面中英两段内容相同。The English version is below.

## 中文

长夜自带简体中文和英文。别的语言可以由任何人做成一个单独的翻译 mod，玩家把它和长夜一起启用、把游戏设成那种语言就行。支持游戏自带的语言：`ja de ru es pl fr ptBR ko it`。

**翻译 mod 里有什么**

```
NightRunTranslation_ru/
  manifest.xml                     改 ID、名字、作者、说明
  NightRunTranslation_ru.dll       空壳，不用改（游戏要求每个 mod 带一个 DLL）
  Localization/ru.csv              翻好的字表
```

向长夜作者要你那种语言的模板包，解压后放进游戏的 `Mods` 文件夹，在主菜单模组界面启用。也可以照此传到创意工坊。

**怎么翻**

- 一行一句：`键,"字"`。只改引号里的字。
- `{0}`、`{1}` 是运行时填进去的数字或名字，`<b>` 这类是样式标签，都要原样留着。`""` 是一个引号，`\n` 是换行。
- 没翻的行删掉或留着英文都行，游戏里显示英文。占位写错的那一句也会显示英文。
- 键以 `_one` 结尾的是数量为 1 时的写法。你的语言用不着就删掉，只翻不带 `_one` 的那一行。
- 文件存成 UTF-8。游戏启动时读字表，改完要重开游戏。

**确认接上了**：读档后，`ModData/nightrun/probe_latest.txt` 里有一行 `[翻译] 语言 ru：mod <你的 ID> 给了 N 句长夜的字`。

**长夜更新以后**：公开仓库 <https://github.com/Eric-szh/nightrun> 的 `translations/changes-<版本>.txt` 列出这一版新增、改动、删掉的句子，完整英文表是 `assets/Localization/en.csv`。没来得及翻的新句子显示英文。

## English

The Long Night ships with Simplified Chinese and English. Anyone can add another language as a separate translation mod: the player enables it together with The Long Night and sets the game to that language. Supported languages are the game's own: `ja de ru es pl fr ptBR ko it`.

**What is in a translation mod**

```
NightRunTranslation_ru/
  manifest.xml                     change the ID, name, author and description
  NightRunTranslation_ru.dll       an empty stub, leave it as is (the game requires every mod to ship a DLL)
  Localization/ru.csv              your translated strings
```

Ask the author of The Long Night for the template of your language, unzip it into the game's `Mods` folder and enable it in the Modding menu. You can upload it to the Steam Workshop the same way.

**How to translate**

- One string per line: `key,"text"`. Change only the text inside the quotes.
- Keep `{0}`, `{1}` (numbers and names filled in by the game) and tags such as `<b>`. `""` is one quote mark, `\n` is a new line.
- Delete the lines you have not translated, or leave them in English: they show in English. A line with a broken placeholder also shows in English.
- Keys ending in `_one` are the wording for a count of exactly 1. If your language does not need it, delete it and translate only the line without `_one`.
- Save the file as UTF-8. The game reads it at startup, so restart after editing.

**Checking that it works**: after loading a save, `ModData/nightrun/probe_latest.txt` has a line `[翻译] 语言 ru：mod <your ID> 给了 N 句长夜的字` (N is the number of strings picked up).

**When The Long Night updates**: `translations/changes-<version>.txt` in <https://github.com/Eric-szh/nightrun> lists the strings added, changed and removed in that version; the full English table is `assets/Localization/en.csv`. New strings you have not translated yet show in English.
