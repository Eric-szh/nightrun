#if !NR_RELEASE
#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private static void AddGruntSteps()
        {

            _steps.Add(new Step { Slug = "grunt-site", Name = "莽夫：开发直进的路线设上地点", Shot = false, Stage = () => { RunSession.DevKeepSite = true; return true; } });
            foreach (string slug in new[] { "scav-sneak-2", "den-clear-1", "cartel-sneak-1", "upper-med-out-1" })
            {
                string room = slug;
                ExpEnter(room, "看板 895 莽夫");
                _steps.Add(new Step
                {
                    Slug = "grunt-" + room, Name = "莽夫：" + room + " 里数莽夫、看血和牌", Pause = 1f,
                    Look = "房里除了布局的人，另有几个莽夫成堆站着（营地 20 血上下、贼窝和卡特尔 25 或 40 上下、上层区 30 或 45 上下），血条比别人短；没人巡逻",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || !Ready(b)) return false;
                        BattleView.DevReset();
                        BattleView.DevRedraw();
                        return true;
                    },
                    Check = () =>
                    {
                        Battle b = Cur();
                        if (b == null) return "不对：房间没了";
                        var grunts = b.Units.Where(Battle.IsGrunt).ToList();
                        var rest = b.Units.Where(u => !u.IsAlly && !u.Pest && !Battle.IsGrunt(u)).ToList();
                        string line = room + "：莽夫 " + grunts.Count + " 个（血 " + string.Join("、", grunts.Select(g => g.MaxHp.ToString()).ToArray()) + "），别的人 " + rest.Count + " 个，摆下 " + b.GruntsPlaced;
                        if (!new RulesConfig().EnemyTiers)
                            return grunts.Count == 0 && b.GruntsPlaced == 0 && rest.Count > 0 && rest.All(u => u.Tier == 0 && u.LootPct == 100)
                                ? "对：" + line + "；两档关着，一个莽夫、老手都没有，掉落不折"
                                : "不对：" + line + "；两档关着，却有莽夫、老手或掉落折了";
                        if (grunts.Count == 0) return "不对：" + line + "（没有莽夫）";
                        foreach (Unit g in grunts)
                        {
                            bool butt;
                            DeckKind k = b.DeckFor(g, out butt);
                            if (k != DeckKind.GruntMelee && k != DeckKind.GruntGun) return "不对：" + line + "；" + g.Kind + g.Id + " 用的是 " + k;
                            if (g.Patrol != null) return "不对：" + line + "；莽夫在巡逻";
                            if (g.LootPct >= 100) return "不对：" + line + "；莽夫的掉落没折（" + g.LootPct + "）";
                        }
                        return "对：" + line + "；掉落折算 " + grunts[0].LootPct + "%";
                    }
                });
            }

            _steps.Add(new Step
            {
                Slug = "grunt-upper-crowded", Name = "上层区今晚人满为患：进多了人的那间", Pause = 1.5f,
                Look = "上层区储藏室的一间房，里面的人全是雇佣兵，没有红兜帽背麻袋的拾荒客",
                Stage = () =>
                {
                    RunSession.DevKeepSite = false;
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevDenSeen = true;
                    TargetBoard.DevTonight[Sites.UpperId] = TonightKind.Crowded;
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                    bool went = RunSession.DevGo(Sites.UpperId);
                    TargetBoard.DevTonight.Remove(Sites.UpperId);
                    if (!went) return Fail("出发不了（上层区没开？）");
                    Refill();
                    foreach (RouteNode n in RunSession.DevRoute.Nodes)
                        if (n.TonightExtra > 0 && n.Layout != null) return RunSession.DevEnterAny(n.Id) || Fail("进不了 #" + n.Id);
                    return Fail("没有一间摊到今晚多的人");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    var foes = b.Units.Where(u => !u.IsAlly).ToList();
                    string line = "多摆 " + b.AlarmExtraPlaced + " 个，房里 " + string.Join("、", foes.Select(u => u.Kind).ToArray());
                    return (b.AlarmExtraPlaced > 0 && foes.All(u => Merc.Is(u.Kind)) ? "对：" : "不对：") + line;
                }
            });

            _steps.Add(new Step { Slug = "grunt-site-off", Name = "莽夫：开发直进的路线还原成不设地点、去没去过贼窝照存档读", Shot = false, Stage = () => { RunSession.DevKeepSite = false; RunSession.DevDenSeen = null; return true; } });
        }
    }
}
#endif
