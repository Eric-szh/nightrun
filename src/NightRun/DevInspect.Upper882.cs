#pragma warning disable CS0618
#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static string UaLine(string s) { ProbeLog.Line("[upper882] " + s); return s; }

        private static readonly string[] UaThemes =
        {
            UpperStorage.ThemeLobby, UpperStorage.ThemeMedOut, UpperStorage.ThemeMed, UpperStorage.ThemeSecOut, UpperStorage.ThemeSec,
            UpperStorage.ThemeEngOut, UpperStorage.ThemeEng, UpperStorage.ThemeSerOut, UpperStorage.ThemeSer,
        };

        private static int UaNode(string theme)
        {
            if (_gtRoute == null) return -1;
            foreach (RouteNode n in _gtRoute.Nodes) if (n.Theme == theme && n.Layout != null && n.Kind != RoomKind.Rest) return n.Id;
            return -1;
        }

        private static string UaRoomCheck(string theme)
        {
            Battle b = RunSession.Current;
            if (b == null) return UaLine("不对：不在房间里");
            string want = BattleView.UpperZone(RoomThemes.Get(theme).Look);
            string info = BattleView.DevUpperInfo();
            bool crates = b.Containers.All(c => c.Remains || BattleView.CrateKey(c).StartsWith("nr_upbox_"));

            int cover = 0, marked = 0, wrong = 0;
            for (int y = 0; y < b.Grid.H; y++)
                for (int x = 0; x < b.Grid.W; x++)
                {
                    var p = new Pos(x, y);
                    bool should = b.Grid.Get(p) == Terrain.HalfCover && !b.Containers.Any(c => c.Pos == p && !c.Emptied);
                    bool has = BattleView.DevCoverMarks.ContainsKey(p);
                    if (should) { cover++; if (has) marked++; }
                    else if (has) wrong++;
                }
            bool marks = cover == marked && wrong == 0;
            bool ok = BattleView.InUpper && info.Contains("区 " + want + "，") && info.Contains("地板合成 是") && crates && marks && info.Contains("下面是墙的 0 件") && !info.Contains("摆设 0 件");
            return UaLine((ok ? "对" : "不对") + "：" + theme + "（该是 " + want + " 区）；" + info + "；箱子都按种类出图 " + crates + "；半掩体 " + cover + " 格、描青边 " + marked + "、描错 " + wrong);
        }





        private static void AddDownPoseSteps()
        {
            foreach (string slug in new[] { "scav-sneak-2", "den-clear-1", "cartel-sneak-1", "upper" })
            {
                string room = slug;
                Unit t = null;
                string before = null;
                bool acted = false;
                if (room != "upper") ExpEnter(room, "看板 954 致命一下");

                else _steps.Add(new Step
                {
                    Slug = "downpose-enter-upper", Name = "进上层区医疗区外间", Shot = false,
                    Stage = () =>
                    {
                        _room = "upper";
                        RunSession.DevAbandonRoom();
                        RunSession.DevCloseCapture();
                        if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                        RunSession.DevDenSeen = true;
                        RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                        if (!RunSession.DevGo(Sites.UpperId)) return Fail("出发不了（上层区没开？）");
                        Refill();
                        _gtRoute = RunSession.DevRoute;
                        int id = UaNode(UpperStorage.ThemeMedOut);
                        return id >= 0 && RunSession.DevEnterAny(id) || Fail("进不了医疗区外间");
                    }
                });
                _steps.Add(new Step { Slug = "downpose-draw-" + room, Name = room + "：等人画出来", Shot = false, Pause = 1.2f, Stage = () => { BattleView.DevReset(); BattleView.DevRedraw(); return true; } });
                _steps.Add(new Step
                {
                    Slug = "downpose-" + room, Name = room + "：压到 1 血打一下，慢放连拍",
                    Look = "挨打闪红、往下倒的那个人，从头到倒完都是挨打前那身衣服、那件武器，中间不换成别的人",
                    Frames = 30, IntervalMs = 130, LogTail = 6,
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || !Ready(b)) return false;
                        t = null; before = null; acted = false;
                        foreach (Unit u in b.Units)
                        {
                            if (u.IsAlly || u.Pest || u.Down || BattleView.DrawnPose(u.Id) == null) continue;
                            if (!GtPutNear(b, u.Pos)) continue;
                            t = u; break;
                        }
                        if (t == null) return Fail("没有画着姿势身子、旁边又有空格的人");
                        BattleView.DevReset();
                        BattleView.DevRedraw();
                        before = BattleView.DrawnPose(t.Id);
                        BattleView.DevDownDrawn.Clear();
                        _note = t.Kind + "#" + t.Id + " " + before;
                        return true;
                    },
                    Act = () =>
                    {
                        Battle b = Cur();
                        if (b == null || t == null) return false;
                        int lo = b.Cfg.HitMin, hi = b.Cfg.HitMax;
                        b.Cfg.HitMin = 100; b.Cfg.HitMax = 100;
                        t.Hp = 1;
                        foreach (BattleAction a in new[] { BattleAction.Melee(0, t.Id), BattleAction.Melee(1, t.Id), BattleAction.Melee(-1, t.Id), BattleAction.Shoot(0, t.Id), BattleAction.Shoot(1, t.Id) })
                        {
                            string w;
                            if (!b.CanApply(a, out w)) continue;
                            BattleView.DevSlow = 0.08f;
                            if (BattleView.DevDo(a)) { acted = true; break; }
                        }
                        b.Cfg.HitMin = lo; b.Cfg.HitMax = hi;
                        return acted;
                    },
                    Check = () =>
                    {
                        BattleView.DevSlow = 1f;
                        if (t == null || !acted) return "不对：没打出去";
                        if (!t.Down) return "不对：这一下没打倒 " + t.Kind + "#" + t.Id + "，血 " + t.Hp;
                        string drawn;
                        if (!BattleView.DevDownDrawn.TryGetValue(t.Id, out drawn)) return "不对：倒下前没有站着画过 " + t.Kind + "#" + t.Id;
                        return (drawn == before ? "对" : "不对") + "：" + room + " " + t.Kind + "#" + t.Id + " 挨打前画 " + before + "，挨打倒下那段画 " + drawn;
                    }
                });
            }

            ExpEnter("den-clear-1", "看板 1048 扔下东西在跑");
            _steps.Add(new Step
            {
                Slug = "downpose-flee", Name = "贼窝清场 1：一个拿枪的小偷、一个拿刀的小偷扔下东西在跑",
                Look = "上面那个原来拿枪：红围巾、长外套那身，手里空着；下面那个紫围巾那身，手里空着",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || !u.Def.IsThief) continue;
                        u.Panicked = true;
                        if (u.Def == EnemyDefs.Thief) u.Gun = HeldItem.Of(Enemies.CampBossWeapon(b.Cfg));
                    }
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => FleeCheck(false)
            });
            _steps.Add(new Step
            {
                Slug = "downpose-flee-down", Name = "这两个跑着的人倒地",
                Look = "上面那个红围巾、下面那个紫围巾，和刚才站着的同一身；两人身边都没有枪、没有刀、没有铅管",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && u.Def.IsThief) { u.Down = true; u.Body = BodyState.Unconscious; }
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => FleeCheck(true)
            });
            MCheck("downpose-den-back", "还原开关：去没去过贼窝照存档读", () => { RunSession.DevDenSeen = null; return RunSession.DevDenSeen == null ? "对" : "不对"; });
        }

        private static string FleeCheck(bool down)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不对：没有战斗";
            int n = 0, bad = 0;
            string seen = "";
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || !u.Def.IsThief) continue;
                n++;
                bool gun = u.Gun != null;
                string got = down ? BattleView.DevBodyKey(u) : BattleView.DrawnPose(u.Id) ?? "没走姿势";
                bool ok = down ? got == (gun ? "nr_thief_body_gun_bare" : "nr_thief_body_blade_bare")
                               : got.StartsWith(gun ? "thief_rifle_" : "thief_melee_") && got.EndsWith("|nightrun.bare");
                if (!ok) bad++;
                seen += (seen == "" ? "" : "、") + u.Kind + "=" + got;
            }
            return (n == 2 && bad == 0 ? "对" : "不对") + "：" + seen;
        }

        private static void AddUpper882Steps()
        {
            _room = "upper882";
            MCheck("ua-go", "进上层区路线图", () =>
            {
                _room = "route";
                _roomOk = false;
                AmResetSwitches();
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (RunSession.DevRoute != null && !RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                RunSession.DevDenSeen = true;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";

                for (int attempt = 0; attempt < 60 && RunSession.DevRoute != null && GateTrip.CaptainOf(RunSession.DevRoute) == 0; attempt++)
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.UpperId), new string[0]);
                    if (!RunSession.DevGo(Sites.UpperId)) return "不对：出发不了（上层区没开？）";
                }
                if (RunSession.DevRoute != null && GateTrip.CaptainOf(RunSession.DevRoute) == 0) return "不对：出了 60 张图队长都守着出口甲";
                Refill();
                _gtRoute = RunSession.DevRoute;
                if (_gtRoute == null || !_gtRoute.Net || !GateTrip.On(_gtRoute)) return "不对：不是上层区路网图";
                _gtMed = UaNode(UpperStorage.ThemeMed);
                string miss = string.Join("、", UaThemes.Where(t => UaNode(t) < 0).ToArray());
                return UaLine((miss == "" ? "对" : "不对") + "：九种房间都找得到" + (miss == "" ? "" : "，缺 " + miss) + "；医疗主题房 #" + _gtMed);
            });

            MCheck("ua-net-icon", "人脉面板：上层区储藏室的图标键指向自己的 36×36 图，和保险的不一样", () =>
            {
                NetworkUpgrade up = ModHelper.GetNetworkUpgrade(Aftermath.UpperUpgradeId);
                NetworkUpgrade ins = ModHelper.GetNetworkUpgrade(Aftermath.InsuranceUpgradeId);
                if (up == null) return UaLine("不对：人脉面板里没有上层区储藏室这一条");
                string key = up.iconKey ?? "";
                UnityEngine.Sprite sp = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetSprite(key, true) : null;
                bool differs = ins == null || key != (ins.iconKey ?? "");
                bool ok = key == NightRunMod.Id + ":nr_net_upper" && sp != null && sp.rect.width == 36f && sp.rect.height == 36f && differs;
                return UaLine((ok ? "对" : "不对") + "：图标键「" + key + "」，图 " + (sp == null ? "读不到" : sp.rect.width + "×" + sp.rect.height) + "，和保险的键不同 " + differs);
            });
            _steps.Add(new Step
            {
                Slug = "ua-route", Name = "上层区路线图：卡身按区填色，指着医疗主题房写区名", Pause = 1.2f,
                Look = "路线图上各站卡片的卡身颜色按区分：医疗偏青、治安偏金、工程偏橙、勤务偏红棕、前厅偏紫，都很暗、字看得清；四个区和前厅各垫一块同色的底、写区名，四间带刷卡门的卡片标题写冷库、军械库、精工库、酒窖；整张图都在框里，最下面一排没被截；医疗区冷库卡片旁弹提示框，第一行'医疗区冷库'",
                Stage = () => { RouteMap.DevHoverNode(_gtRoute, _gtMed); return true; },
                Check = () =>
                {
                    string tip = RunSession.CardTip(_gtRoute, _gtRoute.Nodes[_gtMed]) ?? "";
                    string want = Loc.T(RoomThemes.Get(UpperStorage.ThemeMed).NameKey);
                    bool ok = tip.StartsWith(want) && !want.StartsWith("nightrun.") && BattleView.UpperCardBody(UpperStorage.ThemeMed) != null;
                    string zones = string.Join("；", RouteMap.DevZones.ToArray());
                    ok = ok && RouteMap.DevZones.Count == 5 && !zones.Contains("nightrun.") && !RouteMap.Pannable;
                    return UaLine((ok ? "对" : "不对") + "：区 " + RouteMap.DevZones.Count + " 块 [" + zones + "]；" + RouteMap.DevLine + "；卡片悬停「" + tip.Replace("\n", " / ") + "」（第一行该是「" + want + "」）");
                }
            });
            foreach (string theme in UaThemes)
            {
                string th = theme;
                string slug = th.Replace("nightrun.theme.upper_", "");
                _steps.Add(new Step
                {
                    Slug = "ua-" + slug, Name = "进 " + slug + " 那一间", Pause = 1.2f,
                    Look = "上层区的房间：地板是深紫灰的大块石板、看不出格子接缝、几条金线；墙顶浅色、墙面照区（医疗冷色嵌板、治安黄黑警示条、工程橙灯、勤务木色、前厅金边深紫）；"
                        + "整间按区染一点色、墙下有一圈圈硬边光斑；箱子是这个区的柜子或箱子（隔间里的是好货）；靠墙几件摆设不压门、箱子、人；墙面上挂着几件这个区的东西（框在墙正面里、不冒到地上），地上铺着一两块两格宽的地毯（平的，人和箱子画在它上面）；落地灯的光斑正好在灯脚下；没有接缝、出界、压字",
                    Stage = () =>
                    {
                        RunSession.DevAbandonRoom();
                        _room = slug;
                        BattleView.DevCoverMarks.Clear();
                        int id = UaNode(th);
                        return id >= 0 && RunSession.DevEnterAny(id) || Fail("进不了 " + th);
                    },
                    Check = () => UaRoomCheck(th)
                });
            }

            MCheck("ua-foreign-icons", "别人 mod 的枪逐把缩敌人手里的图", () =>
            {
                var bad = new System.Collections.Generic.List<string>();
                GameBridge.EnsureForeignGuns(RunSession.Config, true);
                foreach (WeaponSpec w in GunPool.BareGuns)
                    if (!BattleView.DevPoseIcon(w.Id, w.TwoHanded ? "rifle" : "pistol")) bad.Add(w.Id);
                return UaLine((bad.Count == 0 ? "对" : "不对") + "：别人 mod 的枪 " + GunPool.BareGuns.Count + " 把，拿不到图 " + bad.Count + " 把" + (bad.Count == 0 ? "" : "：" + string.Join("、", bad.ToArray())));
            });

            _steps.Add(new Step
            {
                Slug = "ua-nogunicon", Name = "雇佣兵的枪当作拿不到图", Pause = 1.2f,
                Look = "房里的敌人还是雇佣兵的样子（黑帽、面罩、卡其或深灰背心），手里有一把枪；没有人变成紫围巾的小偷",
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    BattleView.DevNoIcon.Clear();
                    foreach (Unit u in b.Units)

                        if (!u.IsAlly && u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Id != "glock_receiver" && u.Gun.Weapon.Id != "smg") BattleView.DevNoIcon.Add(u.Gun.Weapon.Id);
                    if (BattleView.DevNoIcon.Count == 0) return Fail("房里没有拿枪的敌人");
                    BattleView.DevForgetPoses();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    var drawn = b.Units.Where(u => !u.IsAlly && !u.Down && !u.Pest).Select(u => BattleView.DrawnPose(u.Id) ?? "整张图").ToArray();
                    bool ok = drawn.Length > 0 && drawn.All(d => d.StartsWith("merc"));
                    string hidden = string.Join("、", BattleView.DevNoIcon.ToArray());
                    BattleView.DevNoIcon.Clear();
                    BattleView.DevForgetPoses();
                    return UaLine((ok ? "对" : "不对") + "：当作没图的 " + hidden + "；画的是 " + string.Join("；", drawn));
                }
            });

            _steps.Add(new Step
            {
                Slug = "ua-vault-open", Name = "医疗主题房：刷开隔间门", Pause = 1.2f,
                Look = "医疗主题房右上角的隔间门（竖墙里的侧视门）开着：奶白石框、门板收进两头、地上露出金线；里面的医疗箱看得见",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    _room = "med_vault";
                    string why;
                    if (RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why) == null) return Fail("医疗卡生成不了：" + why);
                    if (!RunSession.DevEnterAny(_gtMed)) return Fail("进不了医疗主题房");
                    Battle b = RunSession.Current;
                    Door door = b.Doors.FirstOrDefault(d => d.CardDept == 2);
                    if (door == null) return Fail("房里没有医疗部门的卡门");
                    if (b.Player.Keys[2] < 1) b.Player.Keys[2] = 1;
                    if (!GtPutNear(b, door.Pos)) return Fail("门旁边没有空格");
                    return GtDo(b, BattleAction.Swipe(door.Id, 2), out why) || Fail("刷不了：" + why);
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Door door = b != null ? b.Doors.FirstOrDefault(d => d.CardDept == 2) : null;
                    string info = BattleView.DevUpperInfo();
                    bool ok = door != null && door.Open && info.Contains("nr_door_vault_side_open");
                    return UaLine((ok ? "对" : "不对") + "：隔间门" + (door != null && door.Open ? "开了" : "没开") + "；" + info);
                }
            });
            MCheck("ua-leave", "医疗主题房记成做完、从入口退出", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                if (!_gtRoute.Nodes[_gtMed].Done || _gtRoute.Current != _gtMed) RunSession.DevSetHere(_gtMed);
                return UaLine("对：现在站在 #" + _gtRoute.Current);
            });
            _steps.Add(new Step
            {
                Slug = "ua-route-dropped", Name = "刷开医疗区隔间、出口甲落闸以后的路线图", Pause = 2f,
                Look = "路线图上什么都没指着、出口甲已经落闸：去出口甲的路中间断开一截、两个红端头、当中一把红锁，出口甲红圈写'落闸'，乙丙绿圈写'开着'；追兵是站边上的红点，没有字牌",
                Stage = () => { RunSession.DevCloseCapture(); return true; },
                Check = () => UaLine((RouteMap.DevGateBars == 1 ? "对" : "不对") + "：落闸后的路线图，画了 " + RouteMap.DevGateBars + " 道闸；追兵 " + string.Join("；", RouteMap.DevChasers.ToArray()))
            });
            _gtTookOnce = false;
            GtEnterSteps("ua", true);
            MCheck("ua-gate", "闸门过道：尽头的门画成闸门", () =>
            {
                string info = BattleView.DevUpperInfo();
                bool ok = RunSession.Current != null && info.Contains("区 lobby，") && info.Contains("nr_door_gate");
                return UaLine((ok ? "对" : "不对") + "：" + info);
            });
            MCheck("ua-den-back", "还原开关：去没去过贼窝照存档读", () => { RunSession.DevDenSeen = null; return RunSession.DevDenSeen == null ? "对" : "不对"; });
        }
    }
}
#endif
