#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class BattleView
    {

        internal static string DevTipsBad(out int dark)
        {
            var bad = new List<string>();
            int n = 0;
            Action<string, UiButton, string, bool> one = (name, b, tip, costs) =>
            {
                if (b == null || !b.gameObject.activeInHierarchy) return;
                ProbeLog.Line("[按钮提示] " + (b.Usable ? "亮 " : "暗 ") + name + "：" + tip.Replace("\n", " ⏎ "));
                if (b.Usable) return;
                n++;
                string[] rows = tip.Split('\n');
                string why = rows.Length < 2 ? "只有一行" : !rows[0].Contains(name) ? "没写名字" : costs && !rows[0].Any(char.IsDigit) ? "没写花费"
                    : rows[0].Length < name.Length + 8 ? "没写说明" : !rows[rows.Length - 1].StartsWith("<color=#", StringComparison.Ordinal) ? "原因不是提示色" : null;
                if (why != null) bad.Add(name + " " + why + "“" + tip + "”");
            };
            foreach (string icon in new[] { "nr_icon_move", "nr_icon_fire", "nr_icon_aim", "nr_icon_breathe", "nr_icon_act_charge", "nr_icon_undo", "nr_icon_leave", "nr_icon_shed" })
            {
                UiButton b = DevBarButton(icon);
                Func<string> tip;
                if (b != null && _devBarTips.TryGetValue(icon, out tip)) one(b.DevName, b, tip(), icon != "nr_icon_undo" && icon != "nr_icon_leave" && icon != "nr_icon_shed");
            }
            foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns) one(SkillName(kv.Key), kv.Value, SkillTip(kv.Key), true);
            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns) one(ActName(kv.Key), kv.Value, ActTip(kv.Key), true);
            dark = n;
            return string.Join("；", bad.ToArray());
        }


        internal static string DevActTip(string id)
        {
            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns) if (kv.Key.Id == id && kv.Value != null && kv.Value.gameObject.activeInHierarchy) return ActTip(kv.Key);
            return "";
        }


        internal static string DevHoverAct(string id)
        {
            _btnTip = id == null ? (Func<string>)null : () => DevActTip(id);
            foreach (KeyValuePair<ActDef, UiButton> kv in _actBtns) if (kv.Key.Id == id && kv.Value != null && kv.Value.gameObject.activeInHierarchy) _btnTipAt = kv.Value;
            PaintNow(false);
            return DevHintLine;
        }
    }
}
#endif
