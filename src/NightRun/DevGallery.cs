#if !NR_RELEASE
using UnityEngine;

namespace NightRun
{








    internal static class DevGallery
    {
        private static readonly string[] Ids = { "nightrun_gal_game", "nightrun_gal_meta", "nightrun_gal_mach" };

        public static void Open()
        {
            Close();
            StyleWindow(Ids[0], "样式 A：默认", -640f, false, false);
            StyleWindow(Ids[1], "样式 B：Meta", -210f, true, false);
            StyleWindow(Ids[2], "样式 C：Machinery", 220f, false, true);
            ProbeLog.Flush();
        }

        public static void Close()
        {
            foreach (string id in Ids)
                if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(id)) CustomUIManager.Instance.CloseWindow(id);
        }

        private static void StyleWindow(string id, string title, float x, bool meta, bool machinery)
        {
            ProbeLog.Try("样式窗口 " + title, () =>
            {
                CustomUIBuilder ui = CustomUIManager.Window(id, title, "overlay");
                if (meta) ui.UseMetaPrefabs(true);
                if (machinery) ui.UseMachineryStyle(true);
                ui.SetSize(400f, 560f);
                ui.AddHeader("标题 AddHeader", "h");
                ui.AddLabel("普通文字 AddLabel：血 8/10　行动点 3", "l");
                ui.AddWarning("警告文字 AddWarning：你在流血", "w");
                ui.AddSeparator("s");
                ui.AddButton("按钮 AddButton", () => { }, "b1");
                ui.BeginRow();
                ui.AddButton("瞄准", () => { }, "b2");
                ui.AddButton("换弹", () => { }, "b3");
                ui.AddButton("结束回合", () => { }, "b4");
                ui.End();
                ui.AddProgressBar(0.7f, "p");
                ui.AddToggle("开关 AddToggle", true, null, "t");
                ui.BeginPanel(-1f, 90f, TextAnchor.MiddleCenter, 8f, 4f, "panel");
                ui.AddLabel("面板 BeginPanel 里的文字", "pl");
                ui.End();
                ui.SetPosition(new Vector2(x, 140f));
                ui.SetDraggable(true);
                CustomUIWindow w = ui.Show();
                CustomUIElement bar = w != null ? w.Get("p") : null;
                if (bar != null) bar.SetProgress(0.7f, "进度条 7/10");
                ProbeLog.Line("[样式] 开了窗口 " + title);
            });
        }
    }
}
#endif
