using System;
using UnityEngine;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRunSample
{
    /// <summary>
    /// 挑战窗口里的一个设置按钮。和《附属模组指南》“地点”一页的例子是同一份。
    /// A settings button in the challenge window. Same code as the example on the guide's Sites page.
    /// </summary>
    public static class GuideChallengeButton
    {
        // 指南的挑战按钮从这里开始 | The guide's challenge button starts here
        private static bool _saved, _draft;   // 存好的设置、窗口里正在改的 | the saved setting and the one being edited

        public static void Register(Func<string, object> lookup)
        {
            var button = (Action<string, string, Row, Action<Row>>)lookup("register_challenge_button");
            if (button == null) return;   // 接口版本 14 起 | interface version 14 and later
            button("yourmod", "settings", new Row
            {
                { "name", "yourmod:settings" },
                { "desc", "yourmod:settings_desc" },
                { "sites", new[] { "nightrun.rat_storage", "yourmod.depot" } },   // 鼠患和自己的地点 | the rat site and your own
                { "closed", new Action<Row>(Closed) },
            }, Clicked);
        }

        private static void Clicked(Row ctx)
        {
            _draft = !_draft;   // 这里换成打开你自己的设置窗口 | open your own settings window here
            Debug.Log("[yourmod] " + ctx["site"] + " " + ctx["difficulty"] + " " + _draft);
        }

        private static void Closed(Row ctx)
        {
            // 点“确认”关的才留下，别的关法丢掉 | keep it only if the window was confirmed
            if ((bool)ctx["confirmed"]) _saved = _draft;
            else _draft = _saved;
        }
        // 指南的挑战按钮到这里 | The guide's challenge button ends here
    }
}
