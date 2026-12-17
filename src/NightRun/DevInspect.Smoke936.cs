#if !NR_RELEASE
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddSmoke936Steps()
        {
            PeekEnter(CardsCampRoom, "放烟推进的落点");
            _steps.Add(new Step
            {
                Slug = "smoke936-hover", Name = "拿枪的 (13,4) 亮放烟推进，你在 (8,4)；指着他", Pause = 1.2f,
                Look = "你和他中间一片 3×3 红格、一圈红边；正中那一格描红框、挂'烟雾落点'；一条红虚线从他连到那一格；他头顶是投掷图标",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _cdV = At(b, 13, 4);
                    if (_cdV == null) return Fail("(13,4) 上没有拿枪的，布局变了");
                    ForceCard(b, _cdV, CardKind.MercSmoke);
                    BattleView.DevReset();
                    BattleView.DevHover(_cdV.Pos.X, _cdV.Pos.Y);
                    _note = CdLine(b, _cdV, "smoke936-hover");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _cdV == null || _cdV.Intent.Card != CardKind.MercSmoke) return "不对：他没亮放烟推进";
                    Pos at = _cdV.Cards.WindUpAt;
                    List<Pos> cells = b.SmokeCells(at, Throwables.Of(ItemKind.Smoke).Radius);
                    List<Pos> shown = b.ZoneCells(_cdV);
                    string drawn;
                    BattleView.DevCardDrawn.TryGetValue(_cdV.Id, out drawn);
                    drawn = drawn ?? "";
                    bool ok = cells.Count > 0 && shown.Count == cells.Count && cells.All(shown.Contains)
                        && drawn.Contains("烟落点 " + at + " 盖 " + cells.Count + " 格") && BattleView.DevHeadIcon(_cdV).StartsWith("nr_icon_throw");
                    return (ok ? "对：" : "不对：") + CdLine(b, _cdV, "smoke936-hover 核对") + "；落点 " + at + " 真起烟 " + cells.Count + " 格、亮 " + shown.Count + " 格";
                }
            });
            _steps.Add(CdTipStep("smoke936-tip", "同一个人，鼠标指着他头顶的意图图标",
                "横的小卡：'放烟推进'，效果一句'向两人之间投掷烟雾弹，落点 3×3 起烟，遮挡视线 N 回合'", () => _cdV,
                "放烟推进", "向两人之间投掷烟雾弹，落点 3×3 起烟"));
        }
    }
}
#endif
