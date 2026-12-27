#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static void AddBandageSteps()
        {
            ExpEnter("range-half", "绷带");
            _steps.Add(new Step
            {
                Slug = "bandage-wrap", Name = "房间里：血满着双击止血绷带",
                Look = "顶上生命条右端接一截浅色临时生命、数字'100 +30'；右边状态小块'止血绷带 30'；记录'你缠上止血绷带，获得 30 点临时生命。'；行动点少 1",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Put("hemostatic_bandage_item", ItemKind.HemoBandage) || !Put("topical_bandage_item", ItemKind.OintmentBandage)) return false;
                    b.Player.Items[(int)ItemKind.HemoBandage] = 3; b.Player.Items[(int)ItemKind.OintmentBandage] = 3;
                    b.Player.Dressing = null; b.Player.Pain = 0;
                    _evMark = b.Events.Count;
                    return UseVia(ItemKind.HemoBandage);
                },
                Check = () => BandageState(30, 100, 2)
            });
            _steps.Add(new Step
            {
                Slug = "bandage-hit", Name = "挨一下 30 点、穿甲 10%（切肉刀）",
                Look = "生命条回到'100/100'；小块'止血绷带 0'还在；没有流血小块；画面上没有流血",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    b.Player.Aimed = true;
                    b.DevStrike(b.Player, 30, 10);
                    b.DevSetPlayerBleed(true);
                    BattleView.DevReset();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string r = BandageState(0, 100, 2);
                    return BleedState.Now(b.Player.States) || !b.Player.Aimed ? "不对：流血 " + BleedState.Now(b.Player.States) + "，瞄准 " + b.Player.Aimed + "；" + r : r;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bandage-both", Name = "再缠一卷，生命调到 40，双击外用药膏绷带",
                Look = "生命条'40 +30'；右边两个小块'止血绷带 30''药膏绷带 4'；记录里有'使用了外用药膏绷带'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!Put("hemostatic_bandage_item", ItemKind.HemoBandage) || !UseVia(ItemKind.HemoBandage)) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Hp = 40; b.Player.Pain = 0;
                    BattleView.DevReset();
                    return Put("topical_bandage_item", ItemKind.OintmentBandage) && UseVia(ItemKind.OintmentBandage);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Player.Dressing == null) return "不对：没有绷带状态";
                    return (b.Player.Dressing.RegenLeft == 4 && b.Player.Hp == 40 && Battle.TempOf(b.Player) == 30 ? "对" : "不对")
                        + "：生命 " + b.Player.Hp + "，临时 " + Battle.TempOf(b.Player) + "，药膏剩 " + b.Player.Dressing.RegenLeft + " 回合";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bandage-regen", Name = "结束回合：药膏绷带回 10",
                Look = "记录'恢复 10 点生命。'；小块'药膏绷带 3'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.IsOver) return Fail("房间已结束");
                    BattleView.DevReset();
                    _evMark = b.Events.Count;
                    return BattleView.DevDo(BattleAction.EndTurn());
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Player.Dressing == null) return "不对：没有绷带状态";
                    int healed = b.Events.Skip(_evMark).Where(e => e.Type == EventType.Healed && e.UnitId == b.Player.Id).Sum(e => e.Amount);
                    return (healed == 10 && b.Player.Dressing.RegenLeft == 3 ? "对" : "不对") + "：回了 " + healed + "，剩 " + b.Player.Dressing.RegenLeft + " 回合";
                }
            });
            BandageTip("bandage-tip-hemo", "hemostatic_bandage_item", ItemKind.HemoBandage, () => Loc.T("nightrun.tip.bandage_temp", 30));
            BandageTip("bandage-tip-ointment", "topical_bandage_item", ItemKind.OintmentBandage, () => Loc.T("nightrun.tip.bandage_regen", 10));
            _steps.Add(new Step
            {
                Slug = "bandage-route", Name = "路线图：血满着双击止血绷带",
                Look = "右栏状态小块'止血绷带 30'；记录写缠上了",
                Stage = () =>
                {
                    if (!RunSession.DevStage("route_map", 10)) return Fail("摆不出营地第一张图");
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    if (!Put("hemostatic_bandage_item", ItemKind.HemoBandage)) return false;
                    s.Hp = -1; s.States.Drop<BleedState>(); s.Dressing = null;
                    return UseVia(ItemKind.HemoBandage);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    bool ok = s != null && s.Dressing != null && s.Dressing.Temp == 30 && s.Dressing.FromRoute;
                    return (ok ? "对" : "不对") + "：临时生命 " + (s != null && s.Dressing != null ? s.Dressing.Temp : -1) + "；右栏 '" + RunSession.DevRouteNote + "'";
                }
            });

            ExpEnter("range-half", "收房后的绷带");
            _steps.Add(new Step
            {
                Slug = "bandage-after-room", Name = "正常离开房间、收房走完回到路线图，双击止血绷带照常用上（不截图）", Shot = false,
                Stage = () =>
                {
                    string why = StLeaveRoom();
                    if (why != null) return Fail(why);
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    if (!Put("hemostatic_bandage_item", ItemKind.HemoBandage)) return false;
                    s.Hp = -1; s.States.Drop<BleedState>(); s.Dressing = null;
                    return UseVia(ItemKind.HemoBandage);
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    bool ok = !RunSession.RoomSettling && s != null && s.Dressing != null && s.Dressing.FromRoute;
                    return (ok ? "对" : "不对") + "：还当成在收房 " + RunSession.RoomSettling + "，临时生命 " + (s != null && s.Dressing != null ? s.Dressing.Temp : -1);
                }
            });
        }

        private static string BandageState(int temp, int hp, int left)
        {
            Battle b = Cur();
            if (b == null) return "不对：房间没了";
            Unit p = b.Player;
            bool ok = Battle.TempOf(p) == temp && p.Hp == hp && p.Items[(int)ItemKind.HemoBandage] == left;
            return (ok ? "对" : "不对") + "：临时 " + Battle.TempOf(p) + "（应为 " + temp + "），生命 " + p.Hp + "，止血绷带 " + p.Items[(int)ItemKind.HemoBandage];
        }

        private static void BandageTip(string slug, string id, ItemKind kind, System.Func<string> want)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "指着" + slug + "看提示框",
                Look = "提示框三四行夜行说明，不压边、不出界",
                Stage = () =>
                {
                    if (!Put(id, kind)) return false;
                    var it = RunSession.DevFirstItem(kind);
                    return it != null ? GnTipShow(it) : Fail("绷带没了");
                },
                Check = () => TipHas(RunSession.DevFirstItem(kind), want())
            });
        }
    }
}
#endif
