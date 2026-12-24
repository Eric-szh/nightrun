# For AI coding assistants / 给 AI 编程助手

This is a sample add-on for The Long Night, a mod for the game Probably Stolen. The documentation is plain Markdown. Read it directly; there is no need to scrape the website.

这是《深空当铺：长夜》附属模组的样板。文档是 Markdown 原文，直接读，不用爬网页。

- Whole guide in one file / 全本: https://nightrun-wiki.pages.dev/en/Add-on_Guide.md （中文 https://nightrun-wiki.pages.dev/附属模组指南.md）
- Page index / 各页索引: https://nightrun-wiki.pages.dev/llms.txt
- Build / 编译: `dotnet build -c Release` (add `-p:Game="<game folder>"` if the game is not in the default location)
- Runtime log / 运行日志: `%USERPROFILE%\AppData\LocalLow\Questing Goose Studio\Probably Stolen\ModData\nightrun\probe_latest.txt`, search for `登记`
- Do not reference `NightRun.dll` or patch its methods. Use `ModHelper.Lookup` as in the examples. / 不引用 `NightRun.dll`，不给它的方法打补丁，照例子用 `ModHelper.Lookup`。
