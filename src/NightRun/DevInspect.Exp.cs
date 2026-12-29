#if !NR_RELEASE

using System.Collections.Generic;
using System.Text.RegularExpressions;
using System;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static bool _roomOk;
        private static Unit _expA, _expB;
        private static Container _expBox;

        private static void AddExpSteps()
        {

            ExpEnter("range-outer", "进靶场");
            _steps.Add(new Step
            {
                Slug = "point", Name = "外墙角：指着 (2,1) 的木人",
                Look = "说明框贴着他、不压人；你打他 59%，他打你 34% 并写'墙角掩体 -25'（实验清单'距离改成像素圆'第 2 条）",
                Stage = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevReset(); BattleView.DevHover(2, 1); return true; }
            });
            _steps.Add(new Step
            {
                Slug = "pick", Name = "外墙角：选 (12,3) 的木人为目标",
                Look = "命中牌子出在他旁边，不压他头顶图标和别的木人；说明框避开牌子",
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b)) return false; BattleView.DevReset(); BattleView.DevClick(12, 3, false); return true; }
            });


            ExpEnter("den-core-1", "隔墙听");
            _steps.Add(new Step
            {
                Slug = "wall-hear", Name = "核心·取货 1：你在 (12,4) 拿没装消音器的巢火打 (11,6) 的小偷；墙 (12,3) 后面 (12,2) 是拿铁铸10 的小偷",
                Look = "火光和黄色声波圈同时出；声波圈在墙 (12,3) 后面的 (12,2) 那一格不亮；(12,2) 的小偷头上不弹'!'",
                Frames = 30, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    _expA = At(b, 12, 2); _expB = At(b, 11, 6);
                    if (_expA == null || _expB == null) { _why = "(12,2) 或 (11,6) 上没有人，布局变了"; return false; }
                    if (!Free(b, new Pos(12, 4))) { _why = "(12,4) 不空"; return false; }
                    Teleport(b, new Pos(12, 4));
                    BattleView.DevReset();
                    return true;
                },
                Act = () => { Battle b = Cur(); return b != null && Shoot(b, _expB); },
                Check = () => _expA.Mood == Mood.Unaware && !BattleView.DevLogHas(Nm(_expA) + "听到了")
                    ? "对：" + Nm(_expA) + "仍没发现你，记录里没有他听到枪声"
                    : "不对：" + Nm(_expA) + "现在是 " + _expA.Mood + (BattleView.DevLogHas(Nm(_expA) + "听到了") ? "，记录里有他听到了" : "")
            });


            ExpEnter("den-core-1", "10mm 隔墙听");
            _steps.Add(new Step
            {
                Slug = "wall-hear-10", Name = "核心·取货 1：你拿铁铸10 开一枪；墙后正对 3 格、4 格各站一个没发现你的小偷",
                Look = "黄色声波圈越过墙只亮到墙后 3 格；3 格那个头上弹'!'，4 格那个不弹；记录里只有 3 格那个'听到了枪声'",
                Frames = 30, IntervalMs = 50, LogTail = 8,
                Stage = () => WallHear10Stage(),
                Act = () => { Battle b = Cur(); return b != null && Shoot(b, _expV); },
                Check = () => WallPairCheck("听到了枪声")
            });


            ExpEnter("den-core-1", "呼救隔墙");
            _steps.Add(new Step
            {
                Slug = "shout-wall", Name = "核心·取货 1：打中一个小偷让他呼救；他墙后正对 3 格、4 格各站一个没发现你的同伙",
                Look = "子弹到、'-N'出来之后才有橙色呼救圈；呼救圈越过墙只亮到墙后 3 格；记录'…负伤呼救。'之后只有 3 格那个'听到了呼救声''转为敌对'、头上弹'!'，4 格那个没有",
                Frames = 60, IntervalMs = 60, LogTail = 8,
                Stage = () => ShoutWallStage(),
                Act = () => ShootSure(_expV),
                Check = () => (_expV.Hurt ? "" : "不对：这一枪没打中" + Nm(_expV) + "，没有呼救；") + WallPairCheck("听到了呼救声")
            });





            ExpEnter("range-half", "火光·面朝着");
            _steps.Add(FlashSixStep(0));
            ExpEnter("range-half", "火光·背对着");
            _steps.Add(FlashSixStep(1));
            ExpEnter("range-half", "消音·面朝着");
            _steps.Add(new Step
            {
                Slug = "hold-silenced", Name = "半掩体后：右手换成消音巢火（放进左边装备窗口的右手格，原版格子收东西的同一条路）",
                Look = "左边装备窗口的右手格里是那把巢火，枪图上带消音器；战斗界面左下右手写的也是它；左下角进度字括号里写'右手：消音巢火（装备窗口右手格）'；行动点是满的",
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b) || !Gun22(b, true)) return false; BattleView.DevReset(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    HeldItem r = b != null ? b.Player.Hands[1] : null;
                    GameItem slot = GearWindow.ItemIn(1);
                    string inSlot = slot != null ? "装备窗口右手格里是 " + slot.identifier : "装备窗口右手格是空的";
                    if (r == null || r.Weapon == null || r.Weapon.Suppressed <= 0) return "不对：规则里右手不是消音的枪；" + inSlot;
                    return slot != null && RunSession.DevHoldNote.Contains("装备窗口右手格）")
                        ? "对：规则里右手是消音的 .22（Suppressed=" + r.Weapon.Suppressed + "），" + inSlot
                        : "不对（换手那半对）：规则里右手是消音的 .22，但" + inSlot + "；" + RunSession.DevHoldNote;
                }
            });
            _steps.Add(FlashSixStep(2));






            ExpEnter("range-outer", "敌人开枪的火光");
            _steps.Add(EnemyFlashStep(false));
            ExpEnter("range-outer", "敌人拿消音枪");
            _steps.Add(EnemyFlashStep(true));


            ExpEnter("range-door", "落点预览框");
            _steps.Add(new Step
            {
                Slug = "preview-wide", Name = "门边：选 (10,3) 为落点",
                Look = "'可射击：…等 N 个''将受到射击：…等 N 个'整行在框里，框跟着字变宽（最宽 480）；放不下的那行折到下一行、框加高；框不碰旁边的木人",
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b)) return false; BattleView.DevReset(); BattleView.DevClick(10, 3, true); return true; }
            });
            ExpEnter("range-wallend", "落点预览框、探头、敌人开枪");
            _steps.Add(new Step
            {
                Slug = "preview-wide", Name = "墙尽头：选 (6,5) 为落点",
                Look = "同上一张：整行在框里，框跟着字变宽或折行，不碰旁边的木人",
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b)) return false; BattleView.DevReset(); BattleView.DevClick(6, 5, true); return true; }
            });


            _steps.Add(new Step
            {
                Slug = "peek-fire", Name = "墙尽头：你在 (6,4) 打 (13,3) 的木人（要探头）",
                Look = "你的人往上那格滑出约半格，火光和子弹从探头那格出发，子弹到了再滑回原位；头上的血格跟着人动",
                Frames = 30, IntervalMs = 40, LogTail = 4,
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b) || !Gun22(b, false)) return false; _expB = At(b, 13, 3); BattleView.DevReset(); return _expB != null || Fail("(13,3) 上没有木人"); },
                Act = () => { Battle b = Cur(); return b != null && Shoot(b, _expB); }
            });
            _steps.Add(new Step
            {
                Slug = "enemy-turn", Name = "墙尽头：结束回合，看木人开枪",
                Look = "看得见你的木人一个个开枪：火光、子弹飞到、扣血或'未命中'；(7,3) 那种要探头的先滑出半格再缩回；你不会倒下",
                Frames = 60, IntervalMs = 60, LogTail = 10,
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b)) return false; BattleView.DevReset(); return true; },
                Act = () => { Battle b = Cur(); if (b == null || b.IsOver) return Fail("房间已结束"); BattleView.DevDo(BattleAction.EndTurn()); return true; }
            });


            ExpEnter("range-half", "移动");
            _steps.Add(new Step
            {
                Slug = "move", Name = "半掩体后：从 (4,4) 走到 (4,6)",
                Look = "人一格一格走过去，不是一下跳到；走完移动范围的圈跟着变",
                Frames = 20, IntervalMs = 50,
                Stage = () => { Battle b = Cur(); if (b == null || !Ready(b)) return false; BattleView.DevReset(); return true; },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleAction a = BattleAction.Move(new Pos(4, 6));
                    string why;
                    if (!b.CanApply(a, out why)) return Fail("走不到 (4,6)：" + why);
                    BattleView.DevDo(a);
                    return true;
                }
            });



            ExpEnter("range-wallend", "贴脸绕墙角（正右边）");
            _steps.Add(new Step
            {
                Slug = "corner-right", Name = "墙尽头：拿枪的木人在墙格 (12,4) 正上方 (12,3)，你在墙格正右边 (13,4)，指着他",
                Look = "说明框里他打你的命中没有'墙角掩体'扣分；地图上你打他、他打你两条线的数都没有掩体那 25",
                NoPic = true,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    _expB = At(b, 7, 3);
                    if (_expB == null || _expB.Gun == null) return Fail("(7,3) 上没有拿枪的木人，布局变了");
                    if (!Free(b, new Pos(12, 3)) || !Free(b, new Pos(13, 4))) return Fail("(12,3) 或 (13,4) 不空");
                    _expB.Pos = new Pos(12, 3);
                    Teleport(b, new Pos(13, 4));
                    BattleView.DevReset();
                    BattleView.DevHover(12, 3);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int h = GunHand(b);
                    ShotPreview mine = b.PreviewShot(h, _expB), his = b.PreviewEnemyShot(_expB);
                    string got = "你打他 " + mine.Chance + "%（看得见 " + mine.Visible + "，掩体 -" + mine.CoverPenalty + "）；他打你 " + his.Chance + "%（看得见 " + his.Visible + "，掩体 -" + his.CoverPenalty + "）";
                    return (mine.Visible && his.Visible && mine.CoverPenalty == 0 && his.CoverPenalty == 0 ? "对：" : "不对：") + got;
                }
            });


            ExpEnter("den-core-1", "搜箱子、退出再进、开门");
            _steps.Add(new Step
            {
                Slug = "search", Name = "核心·取货 1：站到 (2,5) 的箱子旁边翻它",
                Look = "战斗记录写'搜索箱子。'；箱子的容器窗口开着（东西自己从窗口里拿，不会自动放到地面）；箱子变成搜过的样子",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _expBox = null;
                    foreach (Container c in b.Containers) if (c.Pos == new Pos(2, 5)) _expBox = c;
                    if (_expBox == null) return Fail("(2,5) 上没有箱子，布局变了");
                    Pos stand;
                    if (!Beside(b, _expBox.Pos, out stand)) return Fail("箱子旁边没有空格");
                    Teleport(b, stand);
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.Search(_expBox.Id));
                    BattleView.DevSettle();
                    return true;
                },
                Check = () => _expBox.Searched ? "对：箱子标成搜过了" : "不对：箱子还是没搜过"
            });
            _steps.Add(new Step
            {
                Slug = "leave", Name = "走回入口，离开这间房（任务没做完）",
                Look = "回到路线图；这间房没写'完成'，还能再进",
                NoPic = true,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Teleport(b, _entry);
                    BattleView.DevReset();
                    BattleAction a = BattleAction.Leave();
                    string why;
                    if (!b.CanApply(a, out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(a);
                    BattleView.DevSettle();
                    _roomOk = false;
                    return true;
                },
                Check = () => RunSession.Current == null ? "对：回到了路线图" : "不对：还在房间里"
            });
            _steps.Add(new Step
            {
                Slug = "reenter", Name = "在路线图上再进这间房，指着刚才翻过的箱子",
                Look = "箱子还是搜过的（说明写已搜索）；人在原处",
                LogTail = 3,
                Stage = () =>
                {
                    if (!RunSession.DevReenter()) return Fail("路线图上没有能再进的房");
                    _roomOk = true;
                    Battle b = Cur();
                    if (b == null) return false;
                    _expBox = null;
                    foreach (Container c in b.Containers) if (c.Pos == new Pos(2, 5)) _expBox = c;
                    if (_expBox == null) return Fail("再进之后 (2,5) 上没有箱子");
                    BattleView.DevReset();
                    BattleView.DevHover(_expBox.Pos.X, _expBox.Pos.Y);
                    return true;
                },
                Check = () => _expBox.Searched ? "对：再进之后箱子还是搜过的" : "不对：再进之后箱子又成了没搜过"
            });
            _steps.Add(new Step
            {
                Slug = "open-door", Name = "站到 (5,1)，推开 (6,1) 的门",
                Look = "门变成开着的样子；记录里有开门；门后看得见你的人照规则反应（翻脸的话头上弹'!'）",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Door door = null;
                    foreach (Door d in b.Doors) if (d.Pos == new Pos(6, 1)) door = d;
                    if (door == null) return Fail("(6,1) 上没有门，布局变了");
                    if (!Free(b, new Pos(5, 1))) return Fail("(5,1) 不空");
                    Teleport(b, new Pos(5, 1));
                    BattleView.DevReset();
                    BattleAction a = BattleAction.OpenDoor(door.Id);
                    string why;
                    if (!b.CanApply(a, out why)) return Fail("开不了门：" + why);
                    BattleView.DevDo(a);
                    BattleView.DevSettle();
                    _expDoor = door;
                    return true;
                },
                Check = () => _expDoor.Open ? "对：门开了" : "不对：门还关着"
            });

            AddMapVariationSteps();
            AddCoreZoomSteps();
            AddCareSteps();
            AddAlarmSteps();
            AddFeedbackSteps();
            AddBridgeSteps();
            AddBadgeSteps();
            AddReloadUiSteps();
            AddWhySteps();
        }



        private static void AddMapVariationSteps()
        {

            for (int si = 0; si < Sites.All.Length; si++)
            for (int mi = 0; mi < Sites.All[si].Maps.Length; mi++)
            {
                int arg = si * 10 + mi;
                SiteDef site = Sites.All[si];
                RouteMapDef m = site.Maps[mi];
                _steps.Add(new Step
                {
                    Slug = "route-" + site.Id.Replace("nightrun.", "") + "-" + m.Id, Name = "路线图：" + site.Name + " 图 " + m.Id + "「" + m.Name + "」",
                    Look = "和 Sites.cs 里这张图的字符示意图一样：入口点、撤离点、站和线的位置；塌方、检修通道标得出来；线不从站身上穿过、不叠在一起、牌子不压站",
                    Stage = () => { _room = "route"; _roomOk = false; return RunSession.DevStage("route_map", arg); }
                });
            }


            string[] fresh = { "rat-clear1-3", "rat-clear2-4", "rat-fetch-3", "rat-core-4", "scav-tent-3", "scav-square-1", "scav-stash-3", "den-clear-3", "den-fetch-3", "den-core-3" };
            foreach (string slug in fresh)
            {
                ExpEnter(slug, "新布局");
                _steps.Add(new Step
                {
                    Slug = "overview", Name = "全景，什么都没选",
                    Look = "整张图放得下、不用平移；墙、掩体、门、箱子、入口、出口、人画得出来；不挤；有枪的人蹲在半掩体后面",
                    Stage = () => { if (Cur() == null) return false; BattleView.DevReset(); _note = BattleView.DevPanNote(); return true; },
                    Check = () => BattleView.Pannable ? "不对：这张不是大房间，却要平移（" + BattleView.DevPanNote() + "）" : "对：" + BattleView.DevPanNote()
                });
            }


            foreach (string slug in new[] { "rat-clear2-5", "scav-yard-1", "den-clear-4" })
            {
                ExpEnter(slug, "大房间");
                _steps.Add(new Step
                {
                    Slug = "pan-start", Name = "游戏里最大的房（22×10）：刚进门，整间放得下",
                    Look = "整间房都在地图区域里，格子不比别的房间小（60 以上）；你在画面里、靠左；地图区域四周没有漏出顶栏、底栏下面的东西",
                    Stage = () => { if (Cur() == null) return false; _note = BattleView.DevPanNote(); return true; },
                    Check = () =>
                    {
                        string note = BattleView.DevPanNote();
                        if (BattleView.Pannable) return "对（平移了：屏幕比平时窄）：" + note;
                        int cell = (int)BattleView.DevCell;
                        return cell >= 60 ? "对：整间房放得下，不平移（" + note + "）" : "不对：不平移但格子只有 " + cell + "，小于 60（" + note + "）";
                    }
                });
            }
            AddPanSteps();
        }





        private static void AddPanSteps()
        {
            ExpEnter(BigRoomSlug, "大房间");
            _steps.Add(new Step
            {
                Slug = "pan-start", Name = "大房间：刚进门，镜头对准你",
                Look = "格子 60（默认大小）；你在画面里、靠左；地图区域四周没有漏出顶栏、底栏下面的东西；提示行写'按住鼠标中键拖动，或按方向键，即可移动视野。滚动鼠标滚轮，即可缩放视野。'",
                Stage = () => { if (Cur() == null) return false; _note = BattleView.DevPanNote(); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    UnityEngine.Vector2 me = BattleView.DevCellView(b.Player.Pos);
                    bool seen = me.x >= 0f && me.y >= 0f && me.y <= BattleView.DevAreaH;
                    bool ok = BattleView.Pannable && BattleView.Zoomable && BattleView.DevCell == 60f && seen;
                    return (ok ? "对：" : "不对：") + "能平移 " + BattleView.Pannable + "、能缩放 " + BattleView.Zoomable + "、格子 " + BattleView.DevCell + "（要 60）、你在画面里 " + seen
                        + "（(" + UnityEngine.Mathf.Round(me.x) + "," + UnityEngine.Mathf.Round(me.y) + ")）；" + BattleView.DevPanNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "pan-far", Name = "大房间：平移到右下角",
                Look = "画面换到房间右下：右边、下边能看到房间外的暗地板一小条；墙、人、箱子跟着一起挪，没有哪一层留在原地；顶栏、底栏没被盖住",
                Stage = () => { if (Cur() == null) return false; BattleView.DevReset(); _note = BattleView.DevPanTo(1f, 1f); return true; },
                Check = () =>
                {

                    UnityEngine.Vector2 shown = BattleView.DevPanShown, want = BattleView.DevPanWant;
                    bool ok = BattleView.Pannable && shown == want && want.x > 0f;
                    return (ok ? "对：" : "不对：") + "记账 (" + want.x + "," + want.y + ")，画面上 (" + UnityEngine.Mathf.Round(shown.x) + "," + UnityEngine.Mathf.Round(shown.y) + ")；" + BattleView.DevPanNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "pan-hover", Name = "大房间：镜头对准最右边的人，指着他",
                Look = "说明框在地图区域里、贴着他，不跑到看不见的地方；他的视野黄底跟着画面挪",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    Unit far = null;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && (far == null || u.Pos.X > far.Pos.X)) far = u;
                    if (far == null) return Fail("场上没有别的人");
                    _panFar = far.Pos;
                    BattleView.DevReset();
                    _note = BattleView.DevPanOn(far.Pos) + "；指着 " + far.Pos;
                    BattleView.DevHover(far.Pos.X, far.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    UnityEngine.Vector2 v = BattleView.DevCellView(_panFar);
                    bool seen = v.x >= 0f && v.y >= 0f && v.y <= BattleView.DevAreaH && BattleView.DevCellAt(v) == _panFar;
                    bool ok = BattleView.Pannable && BattleView.DevPanWant.x > 0f && seen;
                    return (ok ? "对：" : "不对：") + "最右边的人 " + _panFar + " 在画面上 (" + UnityEngine.Mathf.Round(v.x) + "," + UnityEngine.Mathf.Round(v.y) + ")，看得见 " + seen + "；" + BattleView.DevPanNote();
                }
            });
        }

        private static Pos _panFar;

        private static Door _expDoor;


        private static Unit _expV, _expNear, _expFar;






        private static bool WallHear10Stage()
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return false;
            List<Unit> people = Others(b);
            if (people.Count < 3) return Fail("房里不到三个人（要一个挨打的、两个听的）");
            int radius = b.Cfg.NoiseFar;
            Pos s, v, near, far;
            if (!FindWallPair(b, people, radius, true, out s, out v, out near, out far)) return Fail(_why);
            WeaponSpec iron = Enemies.Ironcraft(b.Cfg);
            iron.JamPermille = 0;
            b.Player.Hands[1] = HeldItem.Of(iron);
            _note = "右手：铁铸10（只放进规则里的手，装备窗口格子仍是巢火）";
            PlacePair(b, people, s, v, near, far);
            _expV.Armor = 99;
            _expV.Mood = Mood.Hostile;
            ProbeLog.Line("[巡检] 10mm 隔墙：你 " + s + "，挨打的" + Nm(_expV) + " " + v + "，墙后 " + Nm(_expNear) + " " + near + "、" + Nm(_expFar) + " " + far
                + "；枪声半径 " + radius + "，隔墙 " + b.ThroughWallRadius(radius));
            BattleView.DevReset();
            return true;
        }





        private static bool ShoutWallStage()
        {
            Battle b = Cur();
            if (b == null || !Ready(b) || !Gun22(b, false)) return false;
            List<Unit> people = Others(b);
            if (people.Count < 3) return Fail("房里不到三个人（要一个呼救的、两个听的）");
            Pos s, v, near, far;
            if (!FindWallPair(b, people, b.Cfg.ShoutRadius, false, out s, out v, out near, out far)) return Fail(_why);
            PlacePair(b, people, s, v, near, far);
            _expV.Armor = 0;
            _expV.Hp = _expV.MaxHp;
            ProbeLog.Line("[巡检] 呼救隔墙：你 " + s + "，呼救的" + Nm(_expV) + " " + v + "，墙后 " + Nm(_expNear) + " " + near + "、" + Nm(_expFar) + " " + far
                + "；呼救半径 " + b.Cfg.ShoutRadius + "，隔墙 " + b.ThroughWallRadius(b.Cfg.ShoutRadius));
            BattleView.DevReset();
            return true;
        }





        private static bool ShootSure(Unit t)
        {
            Battle b = Cur();
            if (b == null) return false;
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            WeaponSpec w = b.Player.Hands[h].Weapon;
            int oldHit = w.HitPct, oldMax = b.Cfg.HitMax;
            GunClassDef[] oldClasses = b.Cfg.GunClasses;
            b.Cfg.GunClasses = b.Cfg.Clone().GunClasses;

            w.HitPct = 1000; b.Cfg.HitMax = 100; foreach (GunClassDef gd in b.Cfg.GunClasses) gd.Dodge = new int[0];
            b.DevForceFate = ShotOutcome.Hit;
            try { return Shoot(b, t); }
            finally
            {
                w.HitPct = oldHit; b.Cfg.HitMax = oldMax; b.Cfg.GunClasses = oldClasses;
                b.DevForceFate = ShotOutcome.None;
            }
        }


        private static string WallPairCheck(string what)
        {
            bool nearHeard = BattleView.DevLogHas(Nm(_expNear) + what);
            bool farHeard = BattleView.DevLogHas(Nm(_expFar) + what);
            string got = Nm(_expNear) + "（3 格）" + _expNear.Mood + (nearHeard ? "、记录有" + what : "、记录没有" + what)
                + "；" + Nm(_expFar) + "（4 格）" + _expFar.Mood + (farHeard ? "、记录有" + what : "、记录没有" + what);
            bool ok = nearHeard && _expNear.Mood == Mood.Hostile && !farHeard && _expFar.Mood == Mood.Unaware;
            return (ok ? "对：" : "不对：") + got;
        }


        private static List<Unit> Others(Battle b)
        {
            var list = new List<Unit>();
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down && !u.Pest) list.Add(u);
            return list;
        }


        private static void PlacePair(Battle b, List<Unit> people, Pos s, Pos v, Pos near, Pos far)
        {
            _expV = people[0]; _expNear = people[1]; _expFar = people[2];

            foreach (Unit u in people) if (u == _expV || u == _expNear || u == _expFar) u.Pos = new Pos(-1, -1);
            _expV.Pos = v; _expNear.Pos = near; _expFar.Pos = far;
            foreach (Unit u in new[] { _expV, _expNear, _expFar })
            {
                u.Mood = Mood.Unaware;
                u.Hurt = false;
            }
            Pos src = b.Grid.Distance(near, s) < b.Grid.Distance(near, v) ? s : v;
            _expNear.Facing = DirUtil.Toward(near, src, _expNear.Facing);
            _expFar.Facing = DirUtil.Toward(far, src, _expFar.Facing);
            Teleport(b, s);
        }







        private static bool FindWallPair(Battle b, List<Unit> movable, int radius, bool gun, out Pos s, out Pos v, out Pos near, out Pos far)
        {
            s = v = near = far = default(Pos);
            int k = b.ThroughWallRadius(radius);
            if (k < 1) { _why = "隔墙半径是 0"; return false; }
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            int gunNoise = b.Cfg.NoiseNear;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos src = b.Grid.At(i);
                if (!FreeFor(b, src, movable)) continue;
                foreach (Pos d in dirs)
                {
                    Pos n = new Pos(src.X + d.X * k, src.Y + d.Y * k);
                    Pos f = new Pos(src.X + d.X * (k + 1), src.Y + d.Y * (k + 1));
                    if (!FreeFor(b, n, movable) || !FreeFor(b, f, movable)) continue;
                    if (b.CanSee(src, n) || b.CanSee(src, f)) continue;

                    bool wall = false;
                    for (int w = 1; w < k; w++)
                    {
                        Pos c = new Pos(src.X + d.X * w, src.Y + d.Y * w);
                        if (b.Grid.InBounds(c) && b.Grid.Get(c) == Terrain.FullCover) wall = true;
                    }
                    if (!wall) continue;
                    if (!b.Hears(src, radius, n) || b.Hears(src, radius, f) || !b.Grid.Within(src, f, radius)) continue;

                    for (int j = 0; j < b.Grid.Count; j++)
                    {
                        Pos o = b.Grid.At(j);
                        if (o == src || o == n || o == f || !FreeFor(b, o, movable)) continue;
                        int dist = b.Grid.RangeCells(src, o);
                        if (gun ? (dist < 2 || dist > 4) : (dist < 1 || dist > 3)) continue;
                        if (!b.CanSee(src, o) || b.CanSee(o, n) || b.CanSee(o, f)) continue;
                        if (!gun && (b.Hears(o, gunNoise, n) || b.Hears(o, gunNoise, f))) continue;
                        if (gun) { s = src; v = o; } else { s = o; v = src; }
                        near = n; far = f;
                        return true;
                    }
                }
            }
            _why = "这间房里找不到墙后正对 " + k + " 格、" + (k + 1) + " 格都空着、又各自看不见声源的站位";
            return false;
        }


        private static bool FreeFor(Battle b, Pos p, List<Unit> movable)
        {
            if (!b.Grid.Walkable(p) || b.BodyAt(p) != null) return false;
            Unit u = b.UnitAt(p);
            if (u != null && (u.IsAlly ? false : !movable.Contains(u))) return false;
            foreach (Door d in b.Doors) if (d.Pos == p) return false;
            foreach (Hole h in b.Holes) if (h.Pos == p) return false;
            return true;
        }

        private static Pos _expS;







        private static Step FlashSixStep(int mode)
        {
            bool silenced = mode == 2, facing = mode != 1;
            return new Step
            {
                Slug = mode == 0 ? "flash6-facing" : mode == 1 ? "flash6-back" : "flash6-silenced",
                Name = "半掩体后：你拿" + (silenced ? "消音" : "没装消音器的") + "巢火开一枪；正对 6 格外一个没发现你的木人" + (facing ? "面朝你" : "背对你"),
                Look = mode == 0 ? "火光出来之后停一会儿，6 格外那个木人头上才弹'!'；记录'…看到了枪口火光。''…转为敌对。'，没有他'听到了''目击了'"
                     : mode == 1 ? "有火光；6 格外背对你的那个木人不弹'!'、头上的黄色视野还在；记录里没有他'看到了枪口火光'"
                     : "没有枪口火光、没有黄色声波圈；6 格外面朝你的那个木人不弹'!'；记录里没有他'看到了枪口火光'",
                Frames = 40, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, silenced)) return false;
                    if (!FindFlashSix(b)) return false;
                    Teleport(b, _expS);
                    _expA.Pos = _expWatch;
                    _expA.Mood = Mood.Unaware;
                    _expA.Hurt = false;
                    _expA.Facing = facing ? DirUtil.Toward(_expWatch, _expS, _expA.Facing) : DirUtil.Toward(_expS, _expWatch, _expA.Facing);
                    _expB.Armor = 99;
                    _expB.Mood = Mood.Hostile;
                    if (b.Sees(_expA, _expS, false, b.Cfg.FlashSightCells) != facing) return Fail("摆好后" + Nm(_expA) + (facing ? "面朝着却看不见" : "背对着却看得见") + "你那一格，朝向没摆对");
                    if (b.Sees(_expA, _expS, true)) return Fail("摆好后" + Nm(_expA) + "看得见你本人");
                    _note = (silenced ? "消音巢火" : "巢火（无消音器）") + "；看的" + Nm(_expA) + " " + _expWatch + (facing ? "面朝你" : "背对你");
                    ProbeLog.Line("[巡检] 火光 6 格：你 " + _expS + "，打" + Nm(_expB) + " " + _expB.Pos + "，看的" + Nm(_expA) + " " + _expWatch + " 朝 " + _expA.Facing
                        + "，距离 " + b.Grid.RangeCells(_expS, _expWatch) + " 格，火光看得见 " + b.Cfg.FlashSightCells + " 格，" + (silenced ? "消音" : "没消音"));
                    BattleView.DevReset();
                    return true;
                },
                Act = () => { Battle b = Cur(); return b != null && Shoot(b, _expB); },
                Check = () =>
                {
                    bool saw = BattleView.DevLogHas(Nm(_expA) + "看到了枪口火光");
                    bool heard = BattleView.DevLogHas(Nm(_expA) + "听到了");
                    bool wit = BattleView.DevLogHas(Nm(_expA) + "目击了");
                    string got = Nm(_expA) + "现在是 " + _expA.Mood + (saw ? "，记录有他看到了枪口火光" : "，记录没有他看到了枪口火光")
                        + (heard ? "，记录有他听到了" : "") + (wit ? "，记录有他目击了" : "");
                    bool ok = mode == 0 ? _expA.Mood != Mood.Unaware && saw && !heard && !wit
                                        : _expA.Mood == Mood.Unaware && !saw && !heard && !wit;
                    return (ok ? "对：" : "不对：") + got;
                }
            };
        }





        private static bool FindFlashSix(Battle b)
        {
            List<Unit> people = Others(b);
            Pos orig = b.Player.Pos;
            int hear = b.Cfg.NoiseRadius(1);
            Pos[] dirs = { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) };
            try
            {
                for (int i = 0; i < b.Grid.Count; i++)
                {
                    Pos s = b.Grid.At(i);
                    if (s != orig && !Free(b, s)) continue;
                    b.Player.Pos = s;
                    foreach (Pos d in dirs)
                    {
                        Pos w = new Pos(s.X + d.X * 6, s.Y + d.Y * 6);
                        if (!b.Grid.InBounds(w)) continue;
                        foreach (Unit a in people)
                        {
                            if (w != a.Pos && !FreeFor(b, w, new List<Unit> { a })) continue;
                            Pos ao = a.Pos; Dir af = a.Facing;
                            a.Pos = w;
                            a.Facing = DirUtil.Toward(w, s, a.Facing);
                            Unit v = null;
                            if (b.Sees(a, s, false, b.Cfg.FlashSightCells) && !b.Sees(a, s, true) && !b.Hears(s, hear, w))
                                foreach (Unit c in people)
                                {
                                    if (c == a || !b.CanShoot(b.Player, s, c.Pos) || b.Sees(a, c.Pos, true)) continue;
                                    v = c;
                                    break;
                                }
                            a.Pos = ao; a.Facing = af;
                            if (v == null) continue;
                            _expA = a; _expB = v; _expWatch = w; _expS = s;
                            return true;
                        }
                    }
                }
            }
            finally { b.Player.Pos = orig; }
            return Fail("这间房里找不到正对 6 格、看得见火光、看不见你本人和挨打的人的站位");
        }

        private static Pos _expWatch;
        private static int _expAttacks;









        private static bool ClearEnemyLine(Battle b, Unit e)
        {
            int[] ch;
            int blocker;
            List<StrayOdds> risk = b.BulletOdds(new[] { b.EnemyShotLine(e, b.Player.Pos) }, out ch, out blocker);
            int hear = b.Cfg.NoiseRadius(1);
            foreach (StrayOdds o in risk)
            {
                Unit u = b.Find(o.UnitId);
                if (u == null || u.IsAlly || u == e) continue;

                if (u == _expA) { if (!MoveWatcherOffLine(b, e)) return Fail("看火光的" + Nm(u) + "站在" + Nm(e) + "这一枪的线上，挪不开"); continue; }
                Pos orig = u.Pos;
                bool moved = false;
                var only = new List<Unit> { u };
                for (int i = 0; i < b.Grid.Count && !moved; i++)
                {
                    Pos c = b.Grid.At(i);
                    if (c == orig || !FreeFor(b, c, only) || b.Hears(e.Pos, hear, c)) continue;
                    u.Pos = c;
                    bool clear = !b.Sees(u, b.Player.Pos, true);
                    if (clear)
                        foreach (StrayOdds r in b.BulletOdds(new[] { b.EnemyShotLine(e, b.Player.Pos) }, out ch, out blocker)) if (r.UnitId == u.Id) clear = false;
                    if (clear) { moved = true; _note += "；" + Nm(u) + " 从 " + orig + " 挪到 " + c + "（不在这一枪的线上）"; }
                    else u.Pos = orig;
                }
                if (!moved) return Fail(Nm(u) + " 站在" + Nm(e) + "这一枪的线上，挪不开");
            }
            List<StrayOdds> left = b.BulletOdds(new[] { b.EnemyShotLine(e, b.Player.Pos) }, out ch, out blocker);
            return left.Count == 0 || Fail("挪完还有 " + left.Count + " 人在" + Nm(e) + "这一枪的线上");
        }

        private static Step EnemyFlashStep(bool silenced)
        {
            return new Step
            {
                Slug = silenced ? "enemy-flash-silenced" : "enemy-flash",
                Name = "外墙角：拿" + (silenced ? "消音" : "没装消音器的") + "巢火的木人打你；另一个没发现你的木人看得见他、看不见你、在枪声 3 格外",
                Look = silenced
                    ? "开枪的木人那里没有枪口火光、没有黄色声波圈；看得见他的那个木人头上不弹'!'；记录里只有他射击，没有'看到了枪口火光'"
                    : "开枪的木人那里有火光；停一下之后，看得见他的那个木人头上弹'!'；记录'…看到了枪口火光。''…转为敌对。'；没有他'听到了枪声'",
                Frames = 40, IntervalMs = 50, LogTail = 8,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!FindFlashWatcher(b)) return false;
                    WeaponSpec g = silenced ? Weapons.Gun("handmade_pistol", 22, 20, 30, 65, 30, 50, b.Cfg, 0, 1, 2) : Enemies.Nestfire(b.Cfg);
                    g.JamPermille = 0;
                    _expB.Gun = HeldItem.Of(g);
                    _expB.Mood = Mood.Hostile;
                    foreach (Unit u in b.Units)
                    {
                        if (u.IsAlly || u.Down) continue;
                        u.Intent = u == _expB
                            ? new Intent { Kind = IntentKind.Fire, Dest = u.Pos, TargetId = b.Player.Id }
                            : new Intent { Kind = IntentKind.None, Dest = u.Pos, TargetId = b.Player.Id };
                    }
                    _expA.Pos = _expWatch;
                    _expA.Mood = Mood.Unaware;
                    _expA.Hurt = false;
                    _expA.Facing = DirUtil.Toward(_expA.Pos, _expB.Pos, _expA.Facing);
                    _expAttacks = b.Stats.EnemyAttacks;


                    if (!ClearEnemyLine(b, _expB)) return false;
                    _note = "开枪的" + Nm(_expB) + "：" + (silenced ? "消音巢火" : "巢火（无消音器）") + "；看他的" + Nm(_expA);
                    ProbeLog.Line("[巡检] 敌人开枪的火光：你 " + b.Player.Pos + "，开枪的" + Nm(_expB) + " " + _expB.Pos + "（" + (silenced ? "消音巢火" : "巢火") + "，噪音 " + g.Noise + "）"
                        + "，看他的" + Nm(_expA) + " " + _expA.Pos);
                    BattleView.DevReset();
                    return true;
                },
                Act = () => { Battle b = Cur(); if (b == null || b.IsOver) return Fail("房间已结束"); BattleView.DevDo(BattleAction.EndTurn()); return true; },
                Check = () =>
                {
                    Battle b = Cur();
                    bool fired = b != null && b.Stats.EnemyAttacks > _expAttacks;
                    bool saw = BattleView.DevLogHas(Nm(_expA) + "看到了枪口火光");
                    bool heard = BattleView.DevLogHas(Nm(_expA) + "听到了");
                    string got = Nm(_expA) + "现在是 " + _expA.Mood + (saw ? "，记录有他看到了枪口火光" : "，记录没有他看到了枪口火光") + (heard ? "，记录有他听到了" : "");
                    if (!fired) return "不对：" + Nm(_expB) + "这一回合没开枪；" + got;
                    if (silenced) return _expA.Mood == Mood.Unaware && !saw && !heard ? "对：" + got : "不对：" + got;
                    return _expA.Mood != Mood.Unaware && saw && !heard ? "对：" + got : "不对：" + got;
                }
            };
        }


        private static bool MoveWatcherOffLine(Battle b, Unit e)
        {
            Unit a = _expA;
            Pos you = b.Player.Pos, orig = a.Pos;
            int hear = b.Cfg.NoiseRadius(1);
            var only = new List<Unit> { a };
            int[] ch;
            int blocker;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos c = b.Grid.At(i);
                if (c == orig || !FreeFor(b, c, only)) continue;
                a.Pos = c;
                bool ok = b.Sees(a, e.Pos, true) && !b.Sees(a, you, true) && !b.CanShoot(a, c, you) && !b.Hears(e.Pos, hear, c);
                if (ok)
                    foreach (StrayOdds r in b.BulletOdds(new[] { b.EnemyShotLine(e, you) }, out ch, out blocker)) if (r.UnitId == a.Id) ok = false;
                if (!ok) continue;
                _expWatch = c;
                a.Facing = DirUtil.Toward(c, e.Pos, a.Facing);
                _note += "；看火光的" + Nm(a) + " 从 " + orig + " 挪到 " + c + "（不在这一枪的线上）";
                return true;
            }
            a.Pos = orig;
            return false;
        }


        private static bool FindFlashWatcher(Battle b)
        {
            Pos you = b.Player.Pos;
            int hear = b.Cfg.NoiseRadius(1);
            List<Unit> people = Others(b);
            foreach (Unit e in people)
            {
                if (e.Gun == null || !b.CanShoot(e, e.Pos, you)) continue;
                foreach (Unit a in people)
                {
                    if (a == e) continue;
                    Pos orig = a.Pos;
                    var only = new List<Unit> { a };
                    for (int i = 0; i < b.Grid.Count; i++)
                    {
                        Pos c = b.Grid.At(i);
                        if (c != orig && !FreeFor(b, c, only)) continue;
                        a.Pos = c;
                        bool ok = b.Sees(a, e.Pos, true) && !b.Sees(a, you, true) && !b.CanShoot(a, c, you) && !b.Hears(e.Pos, hear, c);
                        a.Pos = orig;
                        if (!ok) continue;
                        _expA = a; _expB = e; _expWatch = c;
                        return true;
                    }
                }
            }
            return Fail("这间房里找不到看得见开枪的木人、看不见你、又在 .22 枪声外的格子");
        }



        private static void ExpEnter(string slug, string why, ulong? seed = null)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "进房间：" + slug + "（" + why + "）", Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    LayoutEntry e = FindLayout(slug);
                    if (e == null) return Fail("找不到布局 " + slug);
                    BattleView.DevReset();
                    if (!(seed.HasValue ? RunSession.DevJump(e, true, seed, null, null) : RunSession.DevJump(e, true))) return Fail("进不去 " + slug);
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了 " + slug + " 却没有战斗");
                    _room = e.Slug;
                    _usedPicks.Clear();
                    _entryOf = b;
                    _entry = b.Player.Pos;
                    _roomOk = true;
                    _index.AppendLine("—— " + e.Name + "（" + why + "）——");
                    return true;
                }
            });
        }






        internal const string BigRoomSlug = "dev-big";
        private static readonly string[] BigRoomMap =
        {
            "..................................",
            "..h......#.........t.........h....",
            ".........#........................",
            ".........#.....h..........#.......",
            "P.........................#...k...",
            "..........................#.......",
            "...h.........#....................",
            ".............#.........h..........",
            "......k......#..................t.",
            "..................................",
            "..C.....................#.........",
            "........................#....C....",
            "..................................",
        };

        private static LayoutEntry FindLayout(string slug)
        {
            if (slug == BigRoomSlug)
                return new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "测试大房间（34×13，只在无人测试里）", Slug = BigRoomSlug, Kind = RoomKind.Clear, Danger = 1, Layout = new RoomLayout(0, BigRoomMap) };
            if (slug.StartsWith("dev-gp-")) return GruntPlayLayout(slug);
            foreach (LayoutEntry e in LayoutCatalog.All()) if (e.Slug == slug) return e;
            foreach (LayoutEntry e in LayoutCatalog.Dev()) if (e.Slug == slug) return e;
            foreach (TargetRange.Entry r in TargetRange.All)
                if (r.Slug == slug)
                    return new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "墙角靶场 · " + r.Name, Slug = r.Slug, Kind = RoomKind.Clear, Danger = 1, Layout = r.Layout };
            return null;
        }

        private static bool Fail(string why) { _why = why; return false; }


        private static Battle Cur()
        {
            Battle b = _roomOk ? RunSession.Current : null;
            if (b == null && _why == "") _why = "房间没进成或已关掉";
            return b;
        }

        private static Unit At(Battle b, int x, int y)
        {
            Unit u = b.UnitAt(new Pos(x, y));
            return u != null && !u.IsAlly && !u.Down ? u : null;
        }

        private static string Nm(Unit u) { return u == null ? "？" : Who(u) + u.Id; }


        private static bool Ready(Battle b)
        {
            if (b.IsOver) return Fail("房间已结束");
            b.Player.AP = b.Cfg.ActionPoints;
            b.Player.Hp = b.Player.MaxHp;
            b.Player.States.Drop<BleedState>();
            return true;
        }


        private static bool Gun22(Battle b, bool suppressed)
        {
            string why;
            if (!RunSession.DevHoldGun(suppressed, out why)) return Fail(why);
            b.Player.AP = b.Cfg.ActionPoints;
            _note = RunSession.DevHoldNote;
            return true;
        }


        private static int GunHand(Battle b)
        {
            for (int h = 1; h >= 0; h--)
            {
                HeldItem x = b.Player.Hands[h];
                if (x == null || x.Weapon == null || !x.Weapon.IsGun) continue;
                if (x.Loaded <= 0) x.Loaded = x.Weapon.Magazine;
                NoJam(x);
                return h;
            }
            return -1;
        }





        private static void NoJam(HeldItem x)
        {
            x.Jammed = false;
            x.Weapon.JamPermille = 0;
            x.Weapon.Care = 1000;
        }


        private static bool Shoot(Battle b, Unit t)
        {
            if (t == null) return Fail("目标格上没有人");
            int h = GunHand(b);
            if (h < 0) return Fail("手上没有枪");
            BattleAction a = BattleAction.Shoot(h, t.Id);
            string why;
            if (!b.CanApply(a, out why)) return Fail("打不了" + Nm(t) + "：" + why);
            BattleView.DevDo(a);
            return true;
        }


        private static bool Beside(Battle b, Pos target, out Pos found)
        {
            found = default(Pos);
            int best = int.MaxValue;
            foreach (Pos step in b.Grid.Steps)
            {
                Pos p = target + step;
                if (!Free(b, p) || !b.Grid.Adjacent(p, target)) continue;
                int score = step.X != 0 && step.Y != 0 ? 1 : 0;
                if (score < best) { best = score; found = p; }
            }
            return best != int.MaxValue;
        }
    }
}

namespace NightRun
{














    internal static partial class DevInspect
    {
        private const ulong AlarmSeed = 3;
        private const string AlarmRoom = "den-clear-1";
        private const string AlarmNext = "den-clear-2";
        private static Unit _alarmRunner;
        private static string _alarmWhat = "";
        private static string _cutterNote = "";

        private static void AddAlarmSteps()
        {
            _steps.Add(new Step
            {
                Slug = "alarm-nocutter", Name = "警报：先当作没带剪线钳（存档里身上的不算）", Shot = false,
                Stage = () => { RunSession.DevCutterOverride = false; ProbeLog.Line("[巡检] 警报：DevCutterOverride = false"); return true; }
            });


            _steps.Add(new Step
            {
                Slug = "alarm-route", Name = "路线图（贼窝图 a）：装了警报的房间标出来，没带剪线钳",
                Look = "装了警报的房间骷髅右边一个红字'警报'，没装的没有；右栏记录最上面一行红字'红色“警报”：被发现后会有人触发。'；牌子不压线、不压别的站",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    string note;
                    if (!RunSession.DevAlarmRoute(out note)) return Fail(note);
                    _note = note;
                    return true;
                },
                Check = () => RouteAlarmCheck(false)
            });


            AlarmEnter(AlarmRoom, AlarmNext, "报警器");
            _steps.Add(new Step
            {
                Slug = "alarm-device", Name = AlarmRoom + "：报警器画出来，指着它",
                Look = "报警器那一格立着一个钢灰色矮柜、顶上一盏暗红的灯、下沿一道警示条，一根深色的线连到挨着的那面墙；脚下有影子；"
                     + "说明框'报警器'，写有人发现你后会有人冲向这里、未携带剪线钳；它不压墙、没人站在上面",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Alarm == null) return Fail("这间房没装报警器");
                    BattleView.DevReset();
                    BattleView.DevHover(b.Alarm.Cell.X, b.Alarm.Cell.Y);
                    _note = "报警器在 " + b.Alarm.Cell;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || b.Alarm == null) return "不对：房间或报警器没了";
                    Pos a = b.Alarm.Cell;
                    bool floor = b.Grid.Walkable(a), wall = Alarms.WallBeside(b.Grid, a), free = b.UnitAt(a) == null;
                    string info = BattleView.DevHoverInfo;
                    bool says = info.Contains("报警器") && info.Contains("未携带剪线钳");
                    string got = "报警器 " + a + (floor ? " 是空地" : " 不是空地") + (wall ? "、贴墙" : "、不贴墙") + (free ? "、没人站" : "、有人站") + "；说明框" + (says ? "写了报警器和未携带剪线钳" : "是：" + info);
                    return floor && wall && free && says ? "对：" + got : "不对：" + got;
                }
            });


            _steps.Add(new Step
            {
                Slug = "alarm-runner", Name = AlarmRoom + "：房里的人都发现你（开发：直接改成敌对），过一回合",
                Look = "一个人头上是红色的靴子加铃铛（鼠标指在他身上：地上才有预告）；从他到报警器一条红色虚线（到标 1 的框是亮红粗线，之后淡红细线，最后一支淡红箭头指进报警器），他这回合停下的那格框出来标 1，报警器描一圈红框；记录有'小偷N冲向报警器。'；别的人头上是追击",
                LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    AllSpotYou(b);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    _alarmRunner = b.AlarmRunner;
                    if (_alarmRunner != null) BattleView.DevHover(_alarmRunner.Pos.X, _alarmRunner.Pos.Y);
                    _note = _alarmRunner != null ? "报警的人：" + Nm(_alarmRunner) + " " + _alarmRunner.Pos : "没有报警的人";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Unit want = ExpectedRunner(b);
                    Unit got = b.AlarmRunner;
                    bool intent = got != null && got.Intent.Kind == IntentKind.AlarmRun;
                    bool log = got != null && BattleView.DevLogHas(Nm(got) + "冲向报警器");
                    string s = "规则挑的 " + Nm(got) + "，照'敌对、不贴着你、离报警器最近'算该是 " + Nm(want) + "；意图 " + (got != null ? got.Intent.Kind.ToString() : "-")
                        + (log ? "；记录有冲向报警器" : "；记录没有冲向报警器") + "；" + RunnerTable(b);
                    return want != null && got == want && intent && log ? "对：" + s : "不对：" + s;
                }
            });


            _steps.Add(new Step
            {
                Slug = "alarm-stop", Name = AlarmRoom + "：在他拉响之前开枪放倒报警的人（开发：先把他的血调到 1），过一回合",
                Look = "报警的人倒在地上；报警器的灯还是暗红（没拉响）；另一个不贴着你的人头上换成靴子加铃铛、有新的红色虚线，或者剩下的人都贴着你、没人去按；记录里没有'触发了警报'",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Unit r = b.AlarmRunner;
                    if (r == null) return Fail("上一步没有报警的人");
                    _alarmRunner = r;
                    BattleView.DevReset();


                    {
                        Pos spot;
                        if (!ShootSpot(b, r, out spot)) return Fail("找不到打得到他、又不挨着别人的格子");
                        Teleport(b, spot);
                    }
                    for (int i = 0; i < 8 && !r.Down; i++)
                    {
                        Ready(b);
                        r.Hp = 10;
                        int h = GunHand(b);
                        if (h < 0) return Fail("手上没有枪");
                        if (!b.CanApply(BattleAction.Shoot(h, r.Id), out _alarmWhat))
                        {
                            Pos spot;
                            if (!ShootSpot(b, r, out spot)) return Fail("找不到打得到他、又不挨着别人的格子");
                            Teleport(b, spot);
                        }
                        BattleView.DevDo(BattleAction.Shoot(h, r.Id));
                        BattleView.DevSettle();
                    }
                    if (!r.Down) return Fail("八枪都没打倒他");
                    Ready(b);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    _note = Nm(r) + "倒下；现在报警的人：" + (b.AlarmRunner != null ? Nm(b.AlarmRunner) : "没有");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _alarmRunner == null) return "不对：房间没了";
                    Unit want = ExpectedRunner(b), got = b.AlarmRunner;
                    bool armed = b.Alarm != null && b.Alarm.State == AlarmState.Armed && !b.AlarmRungHere && !BattleView.DevLogHas("触发了警报");
                    string s = Nm(_alarmRunner) + (_alarmRunner.Down ? "倒下了" : "没倒") + "；报警器" + (armed ? "没拉响" : "拉响了")
                        + "；接着跑的：规则挑的 " + Nm(got) + "，该是 " + (want != null ? Nm(want) : "没人（剩下的都贴着你或走不到）") + "；" + RunnerTable(b);

                    bool nextOk = got == null || got.Intent.Kind == IntentKind.AlarmRun;
                    return _alarmRunner.Down && armed && got == want && nextOk ? "对：" + s : "不对：" + s;
                }
            });


            AlarmEnter(AlarmRoom, AlarmNext, "拉响");
            _steps.Add(new Step
            {
                Slug = "alarm-ring", Name = AlarmRoom + "：房里的人都发现你，不拦他，一回合一回合过到拉响",
                Look = "报警器的灯变成亮橙、上面两道光；两个增援站在离你远的贴墙空地上，不压墙、不叠在人上、不站在报警器上；所有人都是敌对；"
                     + "记录有'小偷N触发了警报。所有人已知道你的位置。'和两行'增援到达：小偷N。'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    AllSpotYou(b);
                    int rounds = 0;
                    for (; rounds < 12 && !b.AlarmRungHere && !b.IsOver; rounds++)
                    {
                        Ready(b);
                        BattleView.DevDo(BattleAction.EndTurn());
                        BattleView.DevSettle();
                    }
                    if (!b.AlarmRungHere) return Fail("12 回合都没拉响");
                    Ready(b);
                    BattleView.DevReset();
                    var where = new List<string>();
                    foreach (BattleEvent e in b.Events) if (e.Type == EventType.Reinforced) where.Add(Nm(b.Find(e.UnitId)) + " " + e.To);
                    _note = "过了 " + rounds + " 回合拉响；增援：" + string.Join("、", where.ToArray());
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    var came = new List<Unit>();
                    foreach (BattleEvent e in b.Events) if (e.Type == EventType.Reinforced) came.Add(b.Find(e.UnitId));
                    bool allHostile = true;
                    foreach (Unit u in Others(b)) if (u.Mood != Mood.Hostile) allHostile = false;
                    var bad = new List<string>();
                    foreach (Unit u in came) { string why = SpawnProblem(b, u); if (why != null) bad.Add(Nm(u) + " " + why); }
                    bool log = BattleView.DevLogHas("触发了警报") && BattleView.DevLogHas("增援到达");
                    string s = "报警器 " + (b.Alarm != null ? b.Alarm.State.ToString() : "-") + "；增援 " + came.Count + " 个（要 " + b.ReinforcementsHere + "）"
                        + (bad.Count == 0 ? "，站的格子都合法" : "：" + string.Join("、", bad.ToArray())) + (allHostile ? "；所有人敌对" : "；有人不是敌对") + (log ? "；记录对" : "；记录缺句");
                    return b.AlarmRungHere && came.Count == b.ReinforcementsHere && bad.Count == 0 && allHostile && log ? "对：" + s : "不对：" + s;
                }
            });


            _steps.Add(new Step
            {
                Slug = "alarm-after", Name = "拉响后走回入口离开，回路线图",
                Look = "第一间骷髅右边红字'已触发'；右栏记录最上面那行红字'警报已触发：之后的房间人数增加。'；入口的字不被走过的橙线穿过；窗口没被撑出屏幕、没压住装备窗口",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Pos != _entry)
                    {
                        if (b.UnitAt(_entry) != null) return Fail("入口上站着人");
                        Teleport(b, _entry);
                    }
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    _room = "route";
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    string line = RunSession.DevAlarmLine() ?? "";
                    bool tag = r != null && r.Nodes.Count > 0 && RouteMap.AlarmTag(r.Nodes[0]) == "已触发" && RouteMap.DevAlarmDrawn.Contains(0);
                    string s = (RunSession.Current == null ? "回到了路线图" : "还在房间里") + "；这一趟 AlarmRaised=" + (r != null && r.AlarmRaised) + "；第一间牌子 "
                        + (r != null && r.Nodes.Count > 0 ? RouteMap.AlarmTag(r.Nodes[0]) : "-") + "；说明那行'" + line + "'";
                    return RunSession.Current == null && r != null && r.AlarmRaised && tag && line == "警报已触发：之后的房间人数增加。" ? "对：" + s : "不对：" + s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "alarm-next", Name = "拉响后进下一间（" + AlarmNext + "）：人多一个、一开局就知道你来了",
                Look = "比平常多一个拿棍子的小偷，站在离入口远的空地上、和别人不挨着；所有人一开局就是敌对（头上是追击，不是没发现你的黄尖角）；记录有'警报已触发过：此处的人已有防备。'",
                LogTail = 4,
                Stage = () =>
                {
                    if (!RunSession.DevEnterNode(1)) return Fail("进不了路线图上第二间");
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了却没有战斗");
                    _roomOk = true;
                    _room = AlarmNext;
                    _entry = b.Player.Pos;
                    _entryOf = b;
                    _usedPicks.Clear();
                    BattleView.DevReset();
                    _note = "开局多摆 " + b.AlarmExtraPlaced + " 人";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没进成";
                    LayoutEntry e = FindLayout(AlarmNext);
                    int people = 0;
                    foreach (string row in e.Layout.Map) foreach (char ch in row) if ("stkgGw".IndexOf(ch) >= 0) people++;
                    List<Unit> ppl = Others(b);
                    int grunts = 0;
                    foreach (Unit u in ppl) if (Battle.IsGrunt(u)) grunts++;
                    bool allHostile = true;
                    foreach (Unit u in ppl) if (u.Mood != Mood.Hostile) allHostile = false;
                    Unit extra = null;
                    foreach (Unit u in ppl) if (extra == null || u.Id > extra.Id) extra = u;
                    bool apart = extra != null;
                    if (extra != null)
                        foreach (Unit u in b.Units)
                            if (u != extra && System.Math.Max(System.Math.Abs(u.Pos.X - extra.Pos.X), System.Math.Abs(u.Pos.Y - extra.Pos.Y)) <= 1) apart = false;
                    bool log = BattleView.DevLogHas("警报已触发过");
                    string s = "布局里 " + people + " 人，场上 " + (ppl.Count - grunts) + " 人（另有莽夫 " + grunts + "；多摆 " + b.AlarmExtraPlaced + "，要 " + b.Cfg.AlarmExtraPerRoom + "）；多摆的 " + Nm(extra) + " "
                        + (extra != null ? extra.Pos.ToString() : "-") + (apart ? " 不挨着别人" : " 挨着别人") + (allHostile ? "；一开局全敌对" : "；有人不是敌对") + (log ? "；记录对" : "；记录没有那句");
                    return b.SiteAlerted && ppl.Count - grunts == people +b.Cfg.AlarmExtraPerRoom && b.AlarmExtraPlaced == b.Cfg.AlarmExtraPerRoom && apart && allHostile && log ? "对：" + s : "不对：" + s;
                }
            });


            _steps.Add(new Step
            {


                Slug = "cutter-give", Name = "剪线钳：身上有就照身上算，没有就当作带着（开发开关）", Shot = false,
                Stage = () =>
                {
                    RunSession.DevCutterOverride = null;
                    _cutterNote = "";
                    if (!RunSession.DevCarriesCutter())
                    {
                        RunSession.DevCutterOverride = true;
                        _cutterNote = "（身上没有剪线钳，开发开关当作带着）";
                        ProbeLog.Line("[巡检] 警报：身上没有剪线钳，DevCutterOverride = true");
                    }
                    else ProbeLog.Line("[巡检] 警报：身上有剪线钳");
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "alarm-route-cutter", Name = "路线图（贼窝图 a）：带着剪线钳",
                Look = "和不带的那张一样标'警报'；右栏记录顶上没有那行红字（2026-11-19 删了带剪线钳时的那句）（进度那行字括号里写了是不是开发开关当作带着）",
                Stage = () =>
                {
                    _room = "route";
                    _roomOk = false;
                    string note;
                    if (!RunSession.DevAlarmRoute(out note)) return Fail(note);
                    _note = note + _cutterNote;
                    return true;
                },
                Check = () => RouteAlarmCheck(true)
            });
            AlarmEnter(AlarmRoom, null, "剪线钳");
            _steps.Add(new Step
            {
                Slug = "cut-menu", Name = AlarmRoom + "：带着剪线钳走到报警器旁边，点报警器",
                Look = "你站在报警器旁边；小菜单标题'报警器'，按钮'剪断''取消'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || b.Alarm == null) return Fail("房间或报警器没了");
                    Pos spot;
                    if (!BesideAlarm(b, out spot)) return Fail("报警器旁边没有空格");
                    Teleport(b, spot);
                    BattleView.DevReset();
                    BattleView.DevClick(b.Alarm.Cell.X, b.Alarm.Cell.Y, false);
                    _note = "你在 " + spot + "，报警器在 " + b.Alarm.Cell + _cutterNote;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string why;
                    bool can = b.CanCutAlarm(out why);
                    return b.HasWireCutter && can && BattleView.DevMenuOpen ? "对：带着剪线钳、挨着报警器，剪得了，小菜单开着"
                        : "不对：带着剪线钳=" + b.HasWireCutter + "，剪得了=" + can + "（" + why + "），小菜单开着=" + BattleView.DevMenuOpen;
                }
            });
            _steps.Add(new Step
            {
                Slug = "cut-done", Name = AlarmRoom + "：剪断，再让房里的人都发现你，过一回合",
                Look = "报警器的灯灭成灰、连墙的线断开一截露出铜色；记录有'你剪断了报警器的线路。'；没人头上画铃铛、没有红色虚线去报警器；指着报警器写线路已剪断",
                LogTail = 5,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    string why;
                    if (!b.CanCutAlarm(out why)) return Fail("剪不了：" + why);
                    BattleView.DevDo(BattleAction.CutAlarm());
                    BattleView.DevSettle();
                    Ready(b);
                    AllSpotYou(b);
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    if (b.Alarm != null) BattleView.DevHover(b.Alarm.Cell.X, b.Alarm.Cell.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool cut = b.Alarm != null && b.Alarm.State == AlarmState.Cut;
                    bool log = BattleView.DevLogHas("你剪断了报警器的线路");
                    bool none = b.AlarmRunner == null && !BattleView.DevLogHas("冲向报警器");
                    foreach (Unit u in Others(b)) if (u.Intent.Kind == IntentKind.AlarmRun || u.Intent.Kind == IntentKind.AlarmPull) none = false;
                    string s = "报警器 " + (b.Alarm != null ? b.Alarm.State.ToString() : "-") + (log ? "；记录有那句" : "；记录没有那句") + (none ? "；没人去按" : "；有人去按");
                    return cut && log && none ? "对：" + s : "不对：" + s;
                }
            });
            _steps.Add(new Step
            {
                Slug = "alarm-reset", Name = "警报：清掉剪线钳的开发开关", Shot = false,
                Stage = () => { RunSession.DevCutterOverride = null; return true; }
            });
        }


        private static void AlarmEnter(string slug, string next, string why)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "进房间：" + slug + "（装报警器，" + why + "）", Shot = false,
                Stage = () =>
                {
                    _roomOk = false;
                    LayoutEntry e = FindLayout(slug);
                    LayoutEntry n = next != null ? FindLayout(next) : null;
                    if (e == null) return Fail("找不到布局 " + slug);
                    BattleView.DevReset();
                    string fail;
                    if (!RunSession.DevAlarmJump(e, n, AlarmSeed, out fail)) return Fail(fail);
                    Battle b = RunSession.Current;
                    _room = e.Slug;
                    _usedPicks.Clear();
                    _entryOf = b;
                    _entry = b.Player.Pos;
                    _roomOk = true;
                    _index.AppendLine("—— " + e.Name + "（装报警器，" + why + "）——");
                    return true;
                }
            });
        }


        private static string RouteAlarmCheck(bool cutter)
        {
            Route r = RunSession.DevRoute;
            if (r == null) return "不对：没有路线图";
            var want = new List<int>();
            foreach (RouteNode n in r.Nodes) if (n.Alarm != null && !n.Done && n.Kind != RoomKind.Rest) want.Add(n.Id);
            var got = new List<int>(RouteMap.DevAlarmDrawn);
            got.Sort();
            bool same = want.Count == got.Count;
            for (int i = 0; same && i < want.Count; i++) same = want[i] == got[i];
            string line = RunSession.DevAlarmLine() ?? "";
            string wantLine = cutter ? "" : "红色“警报”：被发现后会有人触发。";
            string s = "规则层装了报警器的房间 #" + string.Join(",#", want.ConvertAll(x => x.ToString()).ToArray()) + "，图上标的 #" + string.Join(",#", got.ConvertAll(x => x.ToString()).ToArray())
                + "；带着剪线钳=" + RunSession.DevHasCutter() + "；说明那行'" + line + "'";
            return same && want.Count > 0 && line == wantLine && RunSession.DevHasCutter() == cutter ? "对：" + s : "不对：" + s;
        }






        private static void AllSpotYou(Battle b, bool ignoreDanger = true)
        {
            b.DevAlarmIgnoreDanger = ignoreDanger;
            foreach (Unit u in Others(b))
            {
                u.Mood = Mood.Hostile;
                u.Facing = DirUtil.Toward(u.Pos, b.Player.Pos, u.Facing);
            }
            BattleView.DevRedraw();
        }


        private static Unit ExpectedRunner(Battle b)
        {
            if (b.Alarm == null || b.Alarm.State != AlarmState.Armed || b.SiteAlerted) return null;
            int[] field = b.AlarmField();
            Unit best = null;
            int bestF = int.MaxValue;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Hostile || b.Grid.Adjacent(u.Pos, b.Player.Pos)) continue;
                int f = field[b.Grid.Index(u.Pos)];
                if (f < 0) continue;
                if (f < bestF || (f == bestF && best != null && u.Id < best.Id)) { best = u; bestF = f; }
            }
            return best;
        }


        private static string RunnerTable(Battle b)
        {
            int[] field = b.AlarmField();
            var parts = new List<string>();
            foreach (Unit u in Others(b))
                parts.Add(Nm(u) + " " + u.Pos + " 离报警器 " + field[b.Grid.Index(u.Pos)] + " 步" + (b.Grid.Adjacent(u.Pos, b.Player.Pos) ? "、贴着你" : ""));
            return string.Join("；", parts.ToArray());
        }


        private static bool StandOk(Battle b, Pos p)
        {
            return b.Grid.Walkable(p) && !b.IsOccupied(p) && b.BodyAt(p) == null && Free(b, p);
        }


        private static bool ShootSpot(Battle b, Unit r, out Pos spot)
        {
            spot = default(Pos);
            int best = int.MaxValue;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!StandOk(b, p) || !b.CanShoot(b.Player, p, r.Pos, b.Player)) continue;
                bool near = false;
                foreach (Unit u in Others(b)) if (b.Grid.Adjacent(p, u.Pos)) near = true;
                if (near) continue;
                int d = b.Grid.Distance(p, r.Pos);
                if (d < best) { best = d; spot = p; }
            }
            return best != int.MaxValue;
        }


        private static bool BesideAlarm(Battle b, out Pos spot)
        {
            spot = default(Pos);
            int best = int.MaxValue;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Pos p = new Pos(b.Alarm.Cell.X + dx, b.Alarm.Cell.Y + dy);
                    if ((dx == 0 && dy == 0) || !b.Grid.InBounds(p) || !StandOk(b, p) || !b.Grid.Adjacent(p, b.Alarm.Cell)) continue;
                    int score = dx != 0 && dy != 0 ? 1 : 0;
                    if (score < best) { best = score; spot = p; }
                }
            return best != int.MaxValue;
        }


        private static string SpawnProblem(Battle b, Unit u)
        {
            if (u == null) return "没有这个人";
            Pos p = u.Pos;
            if (!b.Grid.Walkable(p)) return "站在墙或掩体上";
            if (b.AlarmBlocks(p)) return "站在报警器上";
            foreach (Unit o in b.Units) if (o != u && !o.Down && o.Pos == p) return "和" + Nm(o) + "叠在一起";
            if (b.BodyAt(p) != null) return "站在倒地的人身上";
            if (b.Grid.Distance(p, b.Player.Pos) < 2) return "挨着你";
            if (b.HasExit) return null;
            foreach (Pos s in new[] { new Pos(1, 0), new Pos(-1, 0), new Pos(0, 1), new Pos(0, -1) })
            {
                Pos q = p + s;
                if (!b.Grid.InBounds(q) || b.Grid.Get(q) == Terrain.FullCover || b.Grid.Get(q) == Terrain.Void) return null;
            }
            return "不贴墙也不在边上";
        }
    }
}

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static void AddBadgeSteps()
        {
            ExpEnter("range-wallend", "命中牌子：探头射击");
            _steps.Add(new Step
            {
                Slug = "badge-peek", Name = "墙尽头：你在 (6,4) 拿 .22，选定 (13,3) 的木人（要探头），指着他",
                Look = "黑色命中牌子：大字'命中 N%'，白字'伤害 M'，下面灰色小字一行'枪 …，距离 … 格 -…'、一行'自方框处探头'、一行'卡壳率 x%'；"
                    + "牌子随行数加高、按最长一行加宽，字不叠、不出地图、不压人；说明框里没有'你的射击'，也不盖住牌子",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    if (At(b, 13, 3) == null) return Fail("(13,3) 上没有木人，布局变了");
                    BattleView.DevReset();
                    BattleView.DevClick(13, 3, false);
                    BattleView.DevHover(13, 3);
                    return true;
                },
                Check = () => BadgeCheck(new[] { "命中 ", "　枪 ", "自方框处探头", "卡壳率 " })
            });

            ExpEnter("range-half", "命中牌子：目标有掩体");
            _steps.Add(new Step
            {
                Slug = "badge-cover", Name = "半掩体后：你在 (4,4) 拿 .22，选定半掩体后 (9,6) 的木人，指着他",
                Look = "展开的黑色命中牌子（看板 146）：大字'命中 N%'，下面一项一行、数靠右（'枪'、'距离 … 格'红色、'目标掩体'或'墙角掩体'红色），分隔线，白字'伤害 M'（后面不写'目标有掩体'），分隔线，'卡壳率 x%'；字不叠、不出地图、不压人；说明框里没有'你的射击'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    if (At(b, 9, 6) == null) return Fail("(9,6) 上没有木人，布局变了");
                    BattleView.DevReset();
                    BattleView.DevClick(9, 6, false);
                    BattleView.DevHover(9, 6);
                    return true;
                },
                Check = () =>
                {
                    string r = BadgeCheck(new[] { "命中 ", "伤害 ", "　枪 ", "卡壳率 " });
                    string t = (BattleView.DevBadgeText ?? "").Replace("<nobr>", "");
                    bool item = t.Contains("目标掩体 -") || t.Contains("墙角掩体 -");
                    return item || !r.StartsWith("对") ? r : "不对：拆解里没有掩体那一项；" + r.Substring(2);
                }
            });


            _steps.Add(new Step
            {
                Slug = "badge-fold", Name = "同一发，没按明细键：收起的命中牌子",
                Look = "黑色命中牌子矮了：大字'命中 N%'、白字'伤害 M'、一条分隔线、'卡壳率 x%'数靠右、最后一行暗字'按住 左Shift：明细'（键名照原版）；没有'枪 …''距离''掩体'那些行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || At(b, 9, 6) == null) return Fail("(9,6) 上没有木人，布局变了");
                    BattleView.DevFold = true;
                    BattleView.DevReset();
                    BattleView.DevClick(9, 6, false);
                    BattleView.DevHover(9, 6);
                    return true;
                },
                Check = () =>
                {
                    string r = BadgeCheck(new[] { "命中 ", "伤害 ", "卡壳率 ", "：明细" });
                    string t = BattleView.DevBadgeText ?? "";
                    BattleView.DevFold = false;
                    bool extra = t.Contains("　枪 ") || t.Contains("掩体");
                    return !extra || !r.StartsWith("对") ? r : "不对：收起的牌子里还有命中明细；" + r.Substring(2);
                }
            });


            bool[] pinWas = null;
            _steps.Add(new Step
            {
                Slug = "badge-pin", Name = "同一发，常开明细开着、没按明细键：展开的命中牌子",
                Look = "命中牌子是高的那种：有'枪 …''距离'那些行，没有'按住 左Shift：明细'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || At(b, 9, 6) == null) return Fail("(9,6) 上没有木人，布局变了");
                    pinWas = ModSettings.DevSetPinDetail(true, false);
                    if (pinWas == null) return Fail("模组设置没登记上");
                    BattleView.DevFold = true;
                    BattleView.DevReset();
                    BattleView.DevClick(9, 6, false);
                    BattleView.DevHover(9, 6);
                    return true;
                },
                Check = () =>
                {
                    string r = BadgeCheck(new[] { "命中 ", "伤害 ", "　枪 " });
                    string t = BattleView.DevBadgeText ?? "";
                    BattleView.DevFold = false;
                    if (pinWas != null) ModSettings.DevSetPinDetail(pinWas[0], pinWas[1]);
                    return !t.Contains("：明细") || !r.StartsWith("对") ? r : "不对：常开明细开着还写着按住键那一行；" + r.Substring(2);
                }
            });
        }


        private static string BadgeCheck(string[] want)
        {
            string t = BattleView.DevBadgeText ?? "";
            string info = BattleView.DevHoverInfo;
            var miss = new System.Collections.Generic.List<string>();
            foreach (string w in want) if (!t.Contains(w)) miss.Add("'" + w.Trim('　') + "'");
            bool old = info.Contains("你的射击") || info.Contains("你的枪：");
            string got = "牌子写'" + t + "'" + (miss.Count > 0 ? "，缺 " + string.Join("、", miss.ToArray()) : "") + (old ? "；说明框里还有'你的射击'" : "；说明框里没有'你的射击'");
            return (miss.Count == 0 && !old ? "对：" : "不对：") + got;
        }
    }
}

namespace NightRun
{












    internal static partial class DevInspect
    {
        private static GameItem _brFound;
        private static int _brItemsBefore, _brStartBefore, _brAmmoState, _brAmmoLeft, _brAmmoReg;
        private static HeldItem _brHeld;
        private static readonly Dictionary<WeaponSpec, int> _brCare = new Dictionary<WeaponSpec, int>();

        private static void AddBridgeSteps()
        {
            ExpEnter("range-half", "搜到的物品");


            _steps.Add(new Step
            {
                Slug = "found-caffeine", Name = "半掩体后：右手拿巢火；照搜箱子的路往地面放一件咖啡因药片，双击它",
                Look = "行动点从 3 变成 4（底栏行动点）；你头上飘'咖啡因药片'；记录'服用咖啡因药片：本回合 +1 行动点。动用后每次攻击命中累减 10。'；地面上刚放的那件咖啡因药片没了",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    int items = b.Player.Items[(int)ItemKind.Caffeine];
                    int start = RunSession.DevStartCount(ItemKind.Caffeine);
                    string made;
                    _brFound = FoundWithRoom("caffeine_pill", out made);
                    if (_brFound == null) return false;

                    if (b.Player.Items[(int)ItemKind.Caffeine] != items + 1 || RunSession.DevStartCount(ItemKind.Caffeine) != start + 1)
                        return Fail("搜到的咖啡因药片没登记进来：房间里 " + items + " → " + b.Player.Items[(int)ItemKind.Caffeine] + "，出发时的数量 " + start + " → " + RunSession.DevStartCount(ItemKind.Caffeine));
                    _brItemsBefore = items;
                    _brStartBefore = start;
                    if (_brFound.onActivateSlotItemFunc == null) return Fail("搜到的咖啡因药片身上没有使用回调");
                    ProbeLog.Line("[开发] 双击搜到的咖啡因药片（走原版物品的使用回调）");
                    _brFound.onActivateSlotItemFunc(_brFound, null, null);
                    BattleView.DevSettle();
                    _note = "搜到的咖啡因药片（地面）" + (made != "" ? "；为放它销毁了搜来的 " + made : "");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int want = b.Cfg.ActionPoints + b.Cfg.CaffeineAp - b.Cfg.CaffeineCost;
                    List<GameItem> now = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
                    bool gone = now == null || !now.Contains(_brFound);
                    int items = b.Player.Items[(int)ItemKind.Caffeine], start = RunSession.DevStartCount(ItemKind.Caffeine);
                    string got = "行动点 " + b.Player.AP + "（应为 " + want + "）；房间里咖啡因 " + items + "（登记前 " + _brItemsBefore + "）；出发时的数量 " + start
                        + "（登记前 " + _brStartBefore + "，用掉当场减）；地面那件" + (gone ? "已扣掉" : "还在");
                    return b.Player.AP == want && items == _brItemsBefore && start == _brStartBefore && gone ? "对：" + got : "不对：" + got;
                }
            });

            AddRouteReloadStep();
            AddBridgeRest();
        }


        private static void AddRouteReloadStep()
        {

            int std22 = AmmoKeys.Key(22, AmmoKind.Standard);
            _steps.Add(new Step
            {
                Slug = "route-reload", Name = "房间之间：丢下房间；右手巢火弹匣改成 1 发普通弹，照搜箱子的路放一叠 .22 普通弹，双击右手的枪",
                Look = "路线图界面；状态栏右手下面一行'弹匣 6/6　普通弹　备弹 N　伤害 20'（N 是放之前加上一件的发数、再减去补进弹匣的 5 发）；右栏记录最后一行'已更换弹匣。'；带着的 .22 普通弹（原版物品）少了补进去的发数；左栏没有黄字用法说明",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "route";
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");
                    _brHeld = s.Right;
                    if (_brHeld == null || _brHeld.Weapon == null || !_brHeld.Weapon.IsGun || _brHeld.Weapon.Caliber != 22) return Fail("右手不是 .22 的枪（上一步没拿上巢火）");
                    _brHeld.Loaded = 1;
                    _brHeld.Jammed = false;
                    _brHeld.Rounds = AmmoKind.Standard;
                    int have;
                    s.Ammo.TryGetValue(std22, out have);
                    _brAmmoReg = have;
                    string made;
                    GameItem ammo = FoundWithRoom("small_pistol_ammo", out made);
                    if (ammo == null) return false;
                    s.Ammo.TryGetValue(std22, out have);
                    if (have != _brAmmoReg + GameBridge.AmmoRounds(ammo)) return Fail("搜到的 .22 普通弹没登记进备弹：" + _brAmmoReg + " → " + have);
                    _brAmmoState = have;
                    _brAmmoLeft = RunSession.DevAmmoLeft(std22);

                    if (ammo.onActivateSlotItemFunc != null) return Fail("搜到的弹药身上有使用回调（弹药不该再接双击）");

                    ProbeLog.Line("[开发] 路线图上双击右手的枪");
                    string how = RunSession.DevRouteDoubleClickGun(1);
                    _note = "右手巢火弹匣 1/" + _brHeld.Weapon.Magazine + " → 双击枪（" + how + "，用搜到的 .22 普通弹）" + (made != "" ? "；为放它销毁了搜来的 " + made : "");
                    return true;
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null || _brHeld == null) return "不对：没有状态";
                    int have, mag = _brHeld.Weapon.Magazine;
                    s.Ammo.TryGetValue(std22, out have);
                    int left = RunSession.DevAmmoLeft(std22);
                    string line = RunSession.DevHandLine(1), note = RunSession.DevNote;
                    string got = "弹匣 " + _brHeld.Loaded + "/" + mag + "；备弹（规则）" + _brAmmoReg + " → 登记后 " + _brAmmoState + " → " + have + "；原版物品 " + _brAmmoLeft + " → " + left
                        + "；左栏'" + line + "'；右栏'" + note + "'";
                    int used = System.Math.Min(mag - 1, _brAmmoState);
                    bool ok = _brHeld.Loaded == mag && have == _brAmmoState - used && left == _brAmmoLeft - used
                        && line.StartsWith("弹匣 " + mag + "/" + mag) && note.StartsWith("已更换弹匣");
                    return (ok ? "对：" : "不对：") + got;
                }
            });

        }

        private static void AddBridgeRest()
        {

            _steps.Add(new Step
            {
                Slug = "route-unjam", Name = "房间之间：右手巢火改成卡壳，在路线图上双击这把枪",
                Look = "右栏记录里'卡壳已排除。'；状态栏右手下面一行从'卡壳 6/6　普通弹　备弹 …'变回'弹匣 6/6　普通弹　备弹 …'",
                Stage = () =>
                {
                    if (_brHeld == null) return Fail("上一步没摆成");
                    string name;
                    GameItem gun = RunSession.DevItemOf(_brHeld.Weapon, out name);
                    if (gun == null || gun.onActivateSlotItemFunc == null) return Fail("找不到右手那把枪的原版物品，或它没接上使用回调");
                    _brHeld.Jammed = true;
                    ProbeLog.Line("[开发] 路线图上双击卡壳的 " + name + "（走原版物品的使用回调）");
                    gun.onActivateSlotItemFunc(gun, null, null);
                    _note = name + "：卡壳 → 双击";
                    return true;
                },
                Check = () =>
                {
                    string note = RunSession.DevNote, line = RunSession.DevHandLine(1);
                    return !_brHeld.Jammed && note.StartsWith("卡壳已排除") && line.StartsWith("弹匣 ")
                        ? "对：卡壳排除了；右栏'" + note + "'；左栏'" + line + "'"
                        : "不对：卡壳 " + _brHeld.Jammed + "；右栏'" + note + "'；左栏'" + line + "'";
                }
            });


            const int Heads = 11;
            _steps.Add(new Step
            {
                Slug = "summary-bounty", Name = "结算窗口（摆出来的）：贼窝打倒 " + Heads + " 名小偷；右手巢火保养度 92%，另一把同名巢火 86.4%",
                Look = "右栏'治安部赏金: +N信用点'，下面一行灰字'协助抓捕小偷 11 名，每名 K信用点。'（N = 11 × K）；屏幕顶上不弹原版那句到账提示；"
                    + "'枪械保养'里两行'“巢火”紧凑型手枪（右手）: 保养度 92%'和'“巢火”紧凑型手枪（背包）: 保养度 86%'（第二把在口袋里就写'口袋 #1'），没有小数；"
                    + "地面上的枪不列（2026-11-24 起，回店要丢），所以第二把原来在地面的先装进背包",
                Stage = () =>
                {
                    if (_brHeld == null) return Fail("前面没拿上巢火");
                    _brCare.Clear();
                    string rightName = "";
                    foreach (HandOption o in RunSession.DevGuns())
                        if (o.Held.Weapon == _brHeld.Weapon) rightName = o.Name;
                    int same = 0;
                    foreach (HandOption o in RunSession.DevGuns())
                    {
                        if (o.Name != rightName) continue;

                        if (!DevSpots.OnBody(o.Item) && !PackFromGround(o.Item)) continue;
                        same++;
                        _brCare[o.Held.Weapon] = o.Held.Weapon.Care;
                        o.Held.Weapon.Care = o.Held.Weapon == _brHeld.Weapon ? 920 : 864;
                    }
                    if (same < 2) return Fail("身上的枪里没有两把同名的（" + rightName + " 只有 " + same + " 把；地面上的装不上身也不算）");
                    _note = "摆的：小偷 " + Heads + " 名，保养度 92% / 86.4%（只改内存，不入账）";
                    return RunSession.DevStage("summary", Heads);
                },
                Check = () =>
                {
                    List<int> amounts = Aftermath.BountyAmounts(Heads, RunSession.DevCfg.ThiefBountyPerHead);
                    int total = 0;
                    foreach (int a in amounts) total += a;
                    int each = Aftermath.SameAmount(amounts);
                    string want = "治安部赏金: +" + total + "信用点｜协助抓捕小偷 " + Heads + " 名" + (each > 0 ? "，每名 " + each + "信用点" : "") + "。";
                    bool bounty = RunSession.DevBountyShown == want;
                    int labelled = 0;
                    bool dot = false, has92 = false, has86 = false;
                    foreach (string s in RunSession.DevCareShown)
                    {
                        if (s.Contains(".")) dot = true;
                        if (s.Contains("（") && s.Contains("）: 保养度")) labelled++;
                        if (s.Contains("（右手）: 保养度 92%")) has92 = true;
                        if (s.Contains("）: 保养度 86%")) has86 = true;
                    }
                    string got = "赏金'" + RunSession.DevBountyShown + "'" + (bounty ? "" : "（应为'" + want + "'）") + "；枪械保养：" + string.Join(" / ", RunSession.DevCareShown.ToArray());
                    return bounty && labelled >= 2 && has92 && has86 && !dot ? "对：" + got : "不对：" + got;
                }
            });
            _steps.Add(new Step
            {
                Slug = "summary-restore", Name = "把上一步摆的保养度改回去", Shot = false,
                Stage = () =>
                {
                    foreach (KeyValuePair<WeaponSpec, int> kv in _brCare) kv.Key.Care = kv.Value;
                    _brCare.Clear();
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "tooltips", Name = "物品提示框：每种物品各生成一件，拼出'[夜行]'那一段的文字", Shot = false,
                Stage = () => { TooltipCheck(); return true; }
            });
        }


        private static readonly string[] TipIds =
        {
            "bandage_item", "hemostatic_bandage_item", "topical_bandage_item", "smelling_salt", "blood_bag", "caffeine_pill",
            "rubbing_alcohol", "salve", "surgery_tool", "flashbang_grenade", "smoke_grenade", "li_eat_snackbar",
            GameBridge.GunPartId, GameBridge.TacticalLightId, GearWindow.ArmorId, "welder", "crowbar", Alarms.WireCutterId, "wire",
            "flashlight", GameBridge.XrayScannerId, "small_pistol_ammo", "heavy_pistol_ammo_p", "small_pistol_ammo_nl", "handmade_pistol", "pipe_weapon",
            "bipod", "ammo_display",
        };






        private static void TooltipCheck()
        {
            int bad = 0, done = 0;
            var problems = new List<string>();
            _index.AppendLine("—— 物品提示框的'[夜行]'一段（文字，不截图）——");
            var seen = new HashSet<string>();
            foreach (string id in TipIds)
            {
                seen.Add(id);
                GameItem item = GameBridge.DevSpawnLoose(id);
                if (item == null) { _index.AppendLine("    " + id + "：生成不了，跳过"); continue; }
                string text = "";
                ProbeLog.Try("拼提示框 " + id, () => text = GameBridge.DevTooltipText(item));
                string name = item.name;
                ProbeLog.Try("销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(item, "nightrun.dev"));
                done++;
                string why = TipProblem(text);
                if (why != null) { bad++; problems.Add(id + why); }
                WriteTip(id, name, text, why);
            }
            List<GameItem> carried = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            int extra = 0;
            if (carried != null)
                foreach (GameItem item in carried)
                {
                    if (item == null || extra >= 15 || !seen.Add(item.identifier)) continue;
                    extra++;
                    string text = "";
                    ProbeLog.Try("拼提示框 " + item.identifier, () => text = GameBridge.DevTooltipText(item));
                    if (text.IndexOf("[夜行]") < 0) { _index.AppendLine("    （带着的）" + item.identifier + "（" + item.name + "）：没有'[夜行]'一段"); continue; }
                    string why = TipProblem(text);
                    if (why != null) { bad++; problems.Add(item.identifier + why); }
                    WriteTip("（带着的）" + item.identifier, item.name, text, why);
                }
            string r = bad == 0 ? "对：" + done + " 种都有'[夜行]'一段，每行不超过 22 个字" : "不对：" + string.Join("；", problems.ToArray());
            _index.AppendLine("    自动核对：" + r);
            ProbeLog.Line("[巡检] 提示框核对：" + r);
        }

        private static string TipProblem(string text)
        {

            string head = Loc.T("nightrun.tip.gun_head");
            if (string.IsNullOrEmpty(text) || text.IndexOf(head) < 0) return " 没有'" + head + "'一段";
            if (head != "[夜行]") return null;
            foreach (string raw in text.Split('\n'))
            {

                string line = System.Text.RegularExpressions.Regex.Replace(raw.TrimEnd('\r'), "<[^>]*>", "");

                double width = 0;
                foreach (char ch in line) width += ch < 128 ? 0.5 : 1;
                if (width > 22) return " 有一行宽 " + width + " 个字：" + line;
            }
            return null;
        }

        private static void WriteTip(string id, string name, string text, string why)
        {
            var lines = new List<string>();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Trim().Length > 0) lines.Add(line);
            }
            string joined = string.Join(" / ", lines.ToArray());
            _index.AppendLine("    " + id + "（" + name + "）：" + joined + (why != null ? "　← 不对：" + why : ""));
            ProbeLog.Line("[巡检] 提示框 " + id + "（" + name + "）：" + joined);
        }


        private static GameItem FoundWithRoom(string id, out string made)
        {
            made = "";
            string why;
            GameItem item = RunSession.DevFound(id, out why);
            for (int i = 0; i < 6 && item == null; i++)
            {
                string what;
                if (!GameBridge.DevMakeRoom(out what)) break;
                made += (made == "" ? "" : "、") + what;
                item = RunSession.DevFound(id, out why);
            }
            if (item == null) Fail("地面放不下 " + id + "，也腾不出地方：" + why);
            return item;
        }


        private static bool PackFromGround(GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || it == null) return false;
            GameItem pack = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack != null) GraphUtils.TryAcceptAll(pack, it, -1);
            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                if (!DevSpots.OnBody(it) && pocket != null && pocket.childItem == null) pocket.TryAcceptAll(it);
            bool on = DevSpots.OnBody(it);
            ProbeLog.Line("[巡检] 地面上的 " + it.name + (on ? " 装上身了：" + GameBridge.WhereIs(it) : " 背包、口袋都放不下"));
            return on;
        }
    }
}

namespace NightRun
{











    internal static partial class DevInspect
    {
        private const int CareStart = 400;
        private const int CareShots = 3;
        private static WeaponSpec _careGun;
        private static GameItem _careItem;
        private static string _careName = "";
        private static int _careBefore, _careFired, _careJams, _carePartsBefore;
        private static string _careClean = "";

        private static void AddCareSteps()
        {
            ExpEnter("range-outer", "枪械保养");


            _steps.Add(new Step
            {
                Slug = "care-jam", Name = "外墙角：右手的枪保养度改成 40%，选定一个木人为目标",
                Look = "黑色命中牌子最后一行灰色小字'卡壳率 7.2%（保养度 40%，积垢）'，说明框里没有'你的射击'（可靠性那一份是 0，全是保养加的 600×120÷1000 = 千分之 72）；底下提示行指着攻击按钮时也是这句",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    _careGun = b.Player.Hands[h].Weapon;
                    _careGun.Care = CareStart;
                    _careItem = RunSession.DevItemOf(_careGun, out _careName);
                    Unit t = CareTarget(b, h);
                    if (t == null) return Fail("找不到打得到的木人");
                    BattleView.DevReset();
                    BattleView.DevClick(t.Pos.X, t.Pos.Y, false);
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    _note = (_careName != "" ? _careName : "右手的枪") + "：保养度 " + Weapons.CarePercent(_careGun.Care) + "%（只改内存）";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _careGun == null) return "不对：房间或枪没了";
                    int h = CareHand(b);
                    HeldItem held = h >= 0 ? b.Player.Hands[h] : null;
                    int want = Weapons.JamChance(_careGun, b.Cfg);
                    int byFormula = _careGun.JamPermille + (1000 - CareStart) * b.Cfg.CareJamPermilleAtZero / 1000;
                    string line = BattleView.JamLine(held, b.JamChance(_careGun));
                    bool badge = (BattleView.DevBadgeText ?? "").Contains(line), tip = BattleView.DevFireTip.Contains(line);
                    bool old = BattleView.DevHoverInfo.Contains("你的射击");
                    string got = "规则 JamChance 千分之 " + b.JamChance(_careGun) + "（公式 " + byFormula + "）；命中牌子" + (badge ? "有" : "没有") + "'" + line + "'；攻击按钮讲解" + (tip ? "有" : "没有") + (old ? "；说明框里还有'你的射击'" : "");
                    return want == byFormula && b.JamChance(_careGun) == want && badge && tip && !old ? "对：" + got : "不对：" + got;
                }
            });


            _steps.Add(new Step
            {
                Slug = "care-shots", Name = "外墙角：保养度 40% 的枪连开 " + CareShots + " 枪，再选定木人",
                Look = "记录里有 " + CareShots + " 次射击（可能夹着'武器卡壳。'）；命中牌子最后一行的卡壳率比上一张高一点、括号里保养度比 40% 低（每打出一发降 CareLossPerShot×(200−可修复性)÷100 千分点）",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _careGun == null || !Ready(b)) return false;
                    int h = CareHand(b);
                    if (h < 0) return Fail("手上已经不是上一步那把枪");
                    HeldItem held = b.Player.Hands[h];
                    _careGun.Care = CareStart;
                    _careGun.JamPermille = 0;
                    _careBefore = _careGun.Care;
                    _careFired = 0;
                    _careJams = 0;
                    for (int k = 0; k < CareShots; k++)
                    {
                        Ready(b);
                        held.Jammed = false;
                        if (held.Loaded <= 0) held.Loaded = _careGun.Magazine;
                        Unit t = CareTarget(b, h);
                        if (t == null) return Fail("第 " + (k + 1) + " 枪找不到打得到的木人");
                        int loaded = held.Loaded, jams = b.Stats.Jams;
                        if (!BattleView.DevDo(BattleAction.Shoot(h, t.Id))) return Fail("第 " + (k + 1) + " 枪没开成");
                        BattleView.DevSettle();
                        int jammed = b.Stats.Jams - jams;

                        _careFired += loaded - held.Loaded - (jammed > 0 ? Weapons.JamEject(_careGun, b.Cfg) : 0);
                        _careJams += jammed;
                    }
                    held.Jammed = false;
                    if (held.Loaded <= 0) held.Loaded = _careGun.Magazine;
                    Ready(b);
                    Unit look = CareTarget(b, h);
                    BattleView.DevReset();
                    if (look != null) { BattleView.DevClick(look.Pos.X, look.Pos.Y, false); BattleView.DevHover(look.Pos.X, look.Pos.Y); }
                    _note = "开了 " + CareShots + " 枪：打出 " + _careFired + " 发、卡壳 " + _careJams + " 次；保养度 " + Weapons.CarePercent(_careBefore) + "% → " + Weapons.CarePercent(_careGun.Care) + "%";
                    ProbeLog.Line("[巡检] 保养：" + _note + "（每发 -" + Weapons.CareLossPerShot(_careGun, b.Cfg) + " 千分点，可修复性 " + _careGun.Repairability + "）");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _careGun == null) return "不对：房间或枪没了";
                    int want = System.Math.Max(0, _careBefore - _careFired * Weapons.CareLossPerShot(_careGun, b.Cfg));
                    string got = "打出 " + _careFired + " 发、卡壳 " + _careJams + " 次，每发 -" + Weapons.CareLossPerShot(_careGun, b.Cfg) + "：保养度 " + _careGun.Care + "（应为 " + want + "）";
                    if (_careFired <= 0) return "不对：一发都没打出去；" + got;
                    int h = CareHand(b);
                    HeldItem held = h >= 0 ? b.Player.Hands[h] : null;
                    string line = BattleView.JamLine(held, b.JamChance(_careGun));
                    bool badge = (BattleView.DevBadgeText ?? "").Contains(line);
                    return _careGun.Care == want && badge ? "对：" + got + "；命中牌子写'" + line + "'" : "不对：" + got + (badge ? "" : "；命中牌子没有'" + line + "'（牌子写'" + BattleView.DevBadgeText + "'）");
                }
            });


            _steps.Add(new Step
            {
                Slug = "care-summary", Name = "结算窗口（摆出来的）：右栏'枪械保养'那一段",
                Look = "'枪械保养'一块（顶上标题条），每把带着的枪一行'名字 … 保养度 N%'（隔行深浅）；上一步那把不满的那一行有'清理'按钮（有枪械零件时）或最下面一行暗字'没有枪械零件'；窗口没顶出屏幕上沿",
                Stage = () =>
                {
                    if (_careGun == null) return Fail("前面没摆出保养度不满的枪");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "win";
                    return RunSession.DevStage("summary", 0);
                },
                Check = () => CareShownCheck()
            });


            _steps.Add(new Step
            {
                Slug = "care-board", Name = "目标板：右栏'枪械保养'那一段",
                Look = "目标板右边'保险'一块下面'枪械保养'一块（顶上标题条），同上：每把枪一行'名字 … 保养度 N%'、不满的有'清理'或'没有枪械零件'；窗口没顶出屏幕上沿、没压住背包窗口",
                Stage = () => _careGun != null ? RunSession.DevStage("board", 0) : Fail("前面没摆出保养度不满的枪"),
                Check = () => CareShownCheck()
            });


            _steps.Add(new Step
            {
                Slug = "care-clean", Name = "结算窗口：地面放一个枪械零件，点那把枪的'清理'",
                Look = "那把枪一行变成'保养度 100%'、后面没有按钮；别的枪也满时段末没有小字（'保养度低时卡壳率上升。'2026-11-19 删了）；地面上刚放的枪械零件没了",
                Stage = () =>
                {
                    if (_careGun == null || _careItem == null) return Fail("前面没摆出保养度不满的枪");
                    _careGun.Care = System.Math.Min(_careGun.Care, 999);
                    int before = GameBridge.CountCarriedGunParts();
                    GameBridge.DevGive(GameBridge.GunPartId);
                    int after = GameBridge.CountCarriedGunParts();

                    string made = "";
                    for (int i = 0; i < 6 && after <= before; i++)
                    {
                        string what;
                        if (!GameBridge.DevMakeRoom(out what)) break;
                        made += (made == "" ? "" : "、") + what;
                        GameBridge.DevGive(GameBridge.GunPartId);
                        after = GameBridge.CountCarriedGunParts();
                    }
                    if (after <= before) return Fail("地面放不下枪械零件（" + before + " → " + after + "），也腾不出地方，跳过：不动店里原有的零件");
                    if (!RunSession.DevStage("summary", 0)) return Fail("摆不出结算窗口");
                    _carePartsBefore = GameBridge.CountGunParts();
                    int careBefore = _careGun.Care;
                    string why;
                    bool ok = RunSession.DevCleanGun(_careItem, out why);
                    _careClean = (ok ? "清理了" : "没清理成：" + why) + "；保养度 " + Weapons.CarePercent(careBefore) + "% → " + Weapons.CarePercent(_careGun.Care) + "%";
                    _note = _careClean + (made != "" ? "（为放零件销毁了搜来的 " + made + "）" : "");
                    return true;
                },
                Check = () =>
                {
                    int parts = GameBridge.CountGunParts();
                    int stored = ModHelper.GetModDataInt(NightRunMod.Id, GameBridge.CareKeyPrefix + _careItem.uniqueId, -1);
                    string got = _careClean + "；枪械零件 " + _carePartsBefore + " → " + parts + "；mod 数据 " + GameBridge.CareKeyPrefix + _careItem.uniqueId + " = " + stored;
                    bool shown = false;
                    foreach (string s in RunSession.DevCareShown) if (s.StartsWith(RunSession.DevCareLabel(_careItem) + ": 保养度 100%") && !s.Contains("｜")) shown = true;
                    return _careGun.Care == 1000 && parts == _carePartsBefore - 1 && stored == 1000 && shown
                        ? "对：" + got : "不对：" + got + (shown ? "" : "；窗口里那一行不是'保养度 100%'（" + string.Join(" / ", RunSession.DevCareShown.ToArray()) + "）");
                }
            });
        }


        private static int CareHand(Battle b)
        {
            for (int h = 1; h >= 0; h--)
                if (b.Player.Hands[h] != null && b.Player.Hands[h].Weapon == _careGun) return h;
            return -1;
        }


        private static Unit CareTarget(Battle b, int h)
        {
            string why;
            foreach (Unit u in Others(b))
                if (b.CanApply(BattleAction.Shoot(h, u.Id), out why)) return u;
            return null;
        }


        private static string CareShownCheck()
        {
            string want = RunSession.DevCareLabel(_careItem) + ": 保养度 " + Weapons.CarePercent(_careGun.Care) + "%";
            int parts = GameBridge.CountGunParts();
            string tail = _careGun.Care < 1000 ? (parts > 0 ? "｜清理" : "｜没有零件") : "";
            bool found = false;
            foreach (string s in RunSession.DevCareShown) if (s == want + tail) found = true;
            string got = "那一段写的是：" + (RunSession.DevCareShown.Count > 0 ? string.Join(" / ", RunSession.DevCareShown.ToArray()) : "（没画）") + "；枪械零件 " + parts + " 个";
            return found ? "对：有'" + want + tail + "'；" + got : "不对：没有'" + want + tail + "'；" + got;
        }
    }
}

namespace NightRun
{






    internal static partial class DevInspect
    {
        private const int SneakTurns = 14;


        private const ulong SneakSeed = 1;
        private static int _sneakBox, _sneakTurn;
        private static bool _sneakStealthWas;
        private static int[] _sneakToBox;
        private static bool _sneakDone;
        private static bool _sneakGot;
        private static string _sneakWhat = "";
        private static Vector2 _zoomView;
        private static Pos _zoomCellPos;

        private static void AddCoreZoomSteps()
        {

            foreach (string slug in new[] { "den-core-1", "den-core-2" })
            {
                string s = slug;
                ExpEnter(s, "潜行路开局");
                _steps.Add(new Step
                {
                    Slug = "sneak-start", Name = s + " 开局：人站哪、朝哪、谁在巡逻",
                    Look = s == "den-core-1"
                        ? "拿铅管的在下面走廊 (11,6)、亮着往左走的箭头；拿刀的在右上间门边 (8,2) 面朝左；拿铁铸10 的在 (12,2) 半掩体后面面朝左；三个人的黄色视野都碰不到入口和左上角"
                        : "拿铅管的在下层走廊 (9,6)、拿刀的在上层右边 (13,2)，都亮着巡逻箭头；拿铁铸10 的在 (11,1) 半掩体后面面朝左；黄色视野碰不到入口和左边那间的左上角；左下小间的箱子在 (2,5)，下面一格是地面",
                    LogTail = 2,
                    Stage = () => { Battle b = Cur(); if (b == null) return false; BattleView.DevReset(); _note = "开局，没动"; return true; },
                    Check = () => StartCheck()
                });
            }


            ExpEnter("den-core-1", "潜行路", SneakSeed);
            _steps.Add(new Step
            {
                Slug = "sneak-kit", Name = "核心·取货 1：手上只留一根铅管、穿轻甲（关掉警觉条（和 --guns 布局检查里潜行的人一样）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                    b.Player.Hands[1] = null;
                    b.Player.ArmorWeight = ArmorWeight.Light;

                    _sneakStealthWas = b.Cfg.Stealth;
                    b.Cfg.Stealth = false;
                    _sneakBox = SneakRoute.MarkedBox(b);
                    if (_sneakBox < 0) return Fail("没有要拿的箱子");
                    _sneakToBox = SneakRoute.DistanceToBox(b, _sneakBox);
                    _sneakTurn = 0;
                    _sneakDone = false;
                    _sneakGot = false;
                    _sneakWhat = "";
                    BattleView.DevReset();
                    ProbeLog.Line("[巡检] 潜行路：只改规则里的手（左手铅管、右手空）和护甲轻重，装备窗口不跟着变；这一段关掉警觉条");
                    return true;
                }
            });
            for (int i = 0; i < SneakTurns; i++)
            {
                Step st = new Step { Slug = "sneak-" + (i + 1).ToString("00"), Name = "核心·取货 1：潜行第 " + (i + 1) + " 回合" };
                st.Look = "你走到的格子不在任何人的黄色视野里；走过的路也没踩进去；没人头上弹'!'；左下角进度字括号里写这回合怎么走的";
                st.LogTail = 3;
                st.Stage = () => SneakTurnStage(st);
                st.Check = () => _sneakWhat;
                _steps.Add(st);
            }

            _steps.Add(new Step
            {
                Slug = "sneak-got", Name = "核心·取货 1：潜行最后摸到了要拿的箱子", Shot = false,
                Stage = () => { Battle b = Cur(); if (b != null) b.Cfg.Stealth = _sneakStealthWas; return true; },
                Check = () => _sneakGot
                    ? "对：第 " + _sneakTurn + " 回合翻到了要拿的箱子"
                    : "不对：走了 " + _sneakTurn + " 回合没摸到箱子；最后一回合：" + _sneakWhat
            });

            AddZoomSteps();
        }






        private static void AddZoomSteps()
        {
            ExpEnter(BigRoomSlug, "缩放");
            _steps.Add(new Step
            {
                Slug = "zoom-min", Name = "大房间：滚轮缩到最小",
                Look = "整间房都在地图区域里、四周露出一点房间外的暗地板；人、墙、箱子跟着变小，没有哪一层留在原来的大小；不能再平移",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.Zoomable) return Fail("测试大房间不缩放（" + BattleView.DevZoomNote() + "）：房间不够大，测试要改");
                    BattleView.DevReset();
                    _note = BattleView.DevZoom(BattleView.DevCellView(b.Player.Pos), 0.01f);
                    return true;
                },
                Check = () => BattleView.DevCell == BattleView.DevCellMin && !BattleView.Pannable
                    ? "对：格子 " + BattleView.DevCell + " = 下限，整间房放得下（" + BattleView.DevZoomNote() + "）"
                    : "不对：" + BattleView.DevZoomNote()
            });
            _steps.Add(new Step
            {
                Slug = "zoom-max", Name = "大房间：滚轮放到最大",
                Look = "格子比默认（60）大一半左右；画面清楚、没有糊；平移范围跟着变大，你还在画面里",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.Zoomable) return Fail("测试大房间不缩放：房间不够大，测试要改");
                    BattleView.DevReset();
                    _note = BattleView.DevZoom(BattleView.DevCellView(b.Player.Pos), 100f);
                    return true;
                },
                Check = () => BattleView.DevCell == BattleView.DevCellMax && Mathf.Abs(BattleView.DevCell / 60f - 1.5f) < 0.05f
                    ? "对：格子 " + BattleView.DevCell + " = 上限，约默认的 1.5 倍（" + BattleView.DevZoomNote() + "）"
                    : "不对：" + BattleView.DevZoomNote()
            });
            _steps.Add(new Step
            {
                Slug = "zoom-center", Name = "大房间：先缩到最小，再指着正中那一格放到最大",
                Look = "鼠标指着的那一格（高亮的那格）放大后还在原来的位置附近、仍是高亮的那格；四周的东西以它为中心散开",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.Zoomable) return Fail("测试大房间不缩放：房间不够大，测试要改");
                    BattleView.DevReset();
                    BattleView.DevZoom(BattleView.DevCellView(b.Player.Pos), 0.01f);
                    _zoomCellPos = new Pos(b.Grid.W / 2, b.Grid.H / 2);
                    _zoomView = BattleView.DevCellView(_zoomCellPos);
                    _note = BattleView.DevZoom(_zoomView, 100f) + "；指着 " + _zoomCellPos;
                    BattleView.DevHover(_zoomCellPos.X, _zoomCellPos.Y);
                    return true;
                },
                Check = () =>
                {
                    Pos under = BattleView.DevCellAt(_zoomView);
                    Vector2 now = BattleView.DevCellView(_zoomCellPos);
                    float off = Mathf.Max(Mathf.Abs(now.x - _zoomView.x), Mathf.Abs(now.y - _zoomView.y));
                    bool ok = under == _zoomCellPos && BattleView.DevCell == BattleView.DevCellMax;
                    return (ok ? "对：" : "不对：") + "放大后鼠标位置 (" + Mathf.Round(_zoomView.x) + "," + Mathf.Round(_zoomView.y) + ") 底下是 " + under
                        + "（要 " + _zoomCellPos + "），那一格中心偏了 " + Mathf.Round(off) + "；" + BattleView.DevZoomNote();
                }
            });
        }


        private static string StartCheck()
        {
            Battle b = Cur();
            if (b == null) return "不对：房间没进成";
            var parts = new List<string>();
            foreach (Unit u in Others(b))
                parts.Add(Nm(u) + " " + u.Pos + " 朝" + u.Facing + (u.Patrol != null ? "，巡逻 " + u.Patrol[0] + "↔" + u.Patrol[1] : "，站岗"));
            Pos box = default(Pos);
            foreach (Container c in b.Containers) if (!c.Marked && c.Pos.X <= 3) box = c.Pos;
            string boxNote = "左下小间的箱子 " + box + (b.Grid.InBounds(new Pos(box.X, box.Y + 1)) && b.Grid.Get(new Pos(box.X, box.Y + 1)) != Terrain.FullCover ? "，下面一格不是墙" : "，下面一格是墙");
            return (SneakRoute.Spotted(b) ? "不对：一进门就被看见；" : "对：一进门没人发现你；") + string.Join("；", parts) + "；" + boxNote;
        }





        private static bool SneakTurnStage(Step st)
        {
            Battle b = Cur();
            if (b == null) return false;
            if (_sneakDone) return Fail("已经翻到箱子（或者已经走不下去），这一回合不用走（预期内）");
            if (_sneakToBox == null) return Fail("没有做准备那一步");
            BattleView.DevReset();
            _sneakTurn++;
            Pos from = b.Player.Pos;
            SneakRoute.Turn t = SneakRoute.Next(b, _sneakBox, _sneakToBox);
            if (t == null)
            {
                _sneakDone = true;
                _sneakWhat = "不对：第 " + _sneakTurn + " 回合在 " + from + " 哪儿都去不了（去哪这回合结束都会被看见）";
                _note = "走不下去";
                return true;
            }
            foreach (Pos stop in t.Stops)
            {
                BattleView.DevDo(BattleAction.Move(stop));
                BattleView.DevSettle();
            }
            if (t.Search >= 0)
            {
                BattleView.DevDo(BattleAction.Search(t.Search));
                BattleView.DevSettle();
            }
            if (!b.IsOver) BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            string how = t.Cells.Count == 0 ? "在 " + from + " 原地等" : from + " 走到 " + t.Dest + (t.Search >= 0 ? "，翻了箱子 " + b.Containers[t.Search].Pos : "");
            st.Name = "核心·取货 1：潜行第 " + _sneakTurn + " 回合，" + how;
            _note = how;
            bool spotted = SneakRoute.Spotted(b);
            var who = new List<string>();
            foreach (Unit u in Others(b)) if (u.Mood != Mood.Unaware && u.Mood != Mood.Pacified) who.Add(Nm(u) + " " + u.Pos);
            bool searched = t.Search >= 0 && b.Containers[t.Search].Searched;
            if (spotted || searched || t.Search >= 0) _sneakDone = true;
            if (searched && !spotted) _sneakGot = true;
            _sneakWhat = spotted ? "不对：第 " + _sneakTurn + " 回合（" + how + "）结束时被看见：" + string.Join("、", who)
                : t.Search >= 0 ? (searched ? "对：第 " + _sneakTurn + " 回合翻到了要拿的箱子，一路没人发现你" : "不对：翻箱子没成")
                : "对：第 " + _sneakTurn + " 回合（" + how + "）结束时没人发现你";
            ProbeLog.Line("[巡检] 潜行路：" + _sneakWhat);
            return true;
        }
    }
}

namespace NightRun
{










    internal static partial class DevInspect
    {
        private static Unit _fbUnit, _fbGun;
        private const int FbOverkillHp = 10;
        private static int _fbArmor = -1;
        private static Pos _fbFrom, _fbCorner, _fbTo;
        private static Vector2 _fbView;
        private static float _fbCellWant;

        private static void AddFeedbackSteps()
        {

            ExpEnter("den-core-1", "说明框重排");
            _steps.Add(new Step
            {
                Slug = "fb-tip-unaware", Name = "核心·取货 1：指着一个没发现你、不拿枪的小偷",
                Look = "说明框上半段：粗体'小偷N'，后面浅蓝'生命'和 x/y；浅蓝'持有：'加武器名；红字'正当目标'；'尚未发现你：原地张望…'或'尚未发现你：巡逻中…'。"
                    + "下面没有灰色小字的帮助（2026-11-19 起说明框只写信息，规则解释在帮助窗口里）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _fbUnit = null;
                    foreach (Unit u in Others(b)) if (u.Mood == Mood.Unaware && !FbArmed(u)) { _fbUnit = u; break; }
                    if (_fbUnit == null) return Fail("没有没发现你、不拿枪的人");
                    BattleView.DevReset();
                    BattleView.DevHover(_fbUnit.Pos.X, _fbUnit.Pos.Y);
                    _note = "指着 " + Nm(_fbUnit) + " " + _fbUnit.Pos;
                    return true;
                },
                Check = () => GoneCheck(BattleView.DevHoverInfo, SplitCheck(BattleView.DevHoverInfo, new[] { "生命", "正当目标", "尚未发现你：" }, new string[0]), "黄色为其视野", "偷袭")
            });
            _steps.Add(new Step
            {
                Slug = "fb-tip-head", Name = "核心·取货 1：指着同一个人头顶的图标（截图 19 那个框）",
                Look = "头顶图标上方一个框：第一行'尚未发现你：原地张望，本回合将转向X'（或'巡逻中…'）；下面没有灰色小字的帮助（2026-11-19 起只写信息）；框的高度刚好包住字，没有字露在框外",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _fbUnit == null || _fbUnit.Down) return Fail("上一步没找到人");
                    BattleView.DevReset();
                    if (!BattleView.DevHeadTip(_fbUnit)) return Fail(Nm(_fbUnit) + "头顶没有图标");
                    _note = "指着 " + Nm(_fbUnit) + " 头顶的图标";
                    return true;
                },
                Check = () => GoneCheck(BattleView.DevStatusTip, SplitCheck(BattleView.DevStatusTip, new[] { "尚未发现你：" }, new string[0]), "黄色为其视野", "有路可绕时")
            });
            _steps.Add(new Step
            {
                Slug = "fb-tip-vision", Name = "核心·取货 1：指着一格有人盯着（黄色）、走一次能到的地面",
                Look = "落点预览框：'移动后剩余 N 行动点'；黄字'将被发现：小偷N'；没有大段规则解释",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Pos stand, spot;
                    if (!VisionSpot(b, out stand, out spot)) return Fail("找不到一格没人盯着、走一次能踩进谁视野的站位");
                    Teleport(b, stand);
                    BattleView.DevReset();
                    BattleView.DevHover(spot.X, spot.Y);
                    _note = "你在 " + stand + "，指着 " + spot;
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "fb-tip-gun", Name = "核心·取货 1：拿枪的小偷翻脸，你站在空地上被他看见，指着他",
                Look = "上半段：'小偷N　生命 x/y'、'持有：“铁铸10”手枪'、'弹匣 x/y　备弹 n　卡壳率 z%'（项名浅蓝）、红字'正当目标'、'射击'或'寻找射界'；"
                    + "下面红字'向你射击：命中 N%，伤害 M'，紧跟一行灰色小字'按你当前的位置：枪 …，距离 … 格 -…'；没有教怎么躲的帮助字（不早教，《用户定的事》2026-11-20）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    RestoreArmor(b);
                    _fbGun = null;
                    foreach (Unit u in Others(b)) if (FbArmed(u)) { _fbGun = u; break; }
                    if (_fbGun == null) return Fail("这间房没有拿枪的人");
                    if (!GunStage(b, _fbGun, "open", false)) return false;
                    _note = Nm(_fbGun) + " 意图 " + _fbGun.Intent.Kind + "，你在 " + b.Player.Pos;
                    return true;
                },
                Check = () =>
                {
                    string info = BattleView.DevHoverInfo;
                    bool ranged = _fbGun != null && _fbGun.Intent.Ranged;
                    string r = SplitCheck(info, ranged ? new[] { "弹匣", "卡壳率", "正当目标", "向你射击" } : new[] { "弹匣", "卡壳率", "正当目标" }, new string[0]);
                    return ranged ? r : r + "（他的意图是 " + (_fbGun != null ? _fbGun.Intent.Kind.ToString() : "？") + "，不是射击类，这张看不到'向你射击'）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "fb-tip-two", Name = "核心·取货 1：你拿 .22、穿 5 点护甲，站到他看得见的最远处，选定他为目标",
                Look = "说明框只写他打你：红字'向你射击：命中 N%，伤害 M'＋灰色小字'按你当前的位置：枪 71，距离 … 格 -…'（伤害被护甲抵掉时再一行'伤害：枪 x，你的护甲 -5'），没有'你的射击'；他自己那把的卡壳率在上面'弹匣'那一行。"
                    + "黑色命中牌子：大字'命中 N%'、白字'伤害 M'，下面灰色小字一行'枪 67，距离 … 格 -…'、一行'卡壳率 x%'；牌子不压人、不出地图、字不叠，也不和说明框叠",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_fbGun == null || _fbGun.Down) return Fail("上一步没摆出拿枪的人");
                    if (!Ready(b) || !Gun22(b, false)) return false;
                    Pos far;
                    if (!FarSeen(b, _fbGun, out far)) return Fail("找不到他看得见、离他 5 格以上的空格");
                    Teleport(b, far);
                    if (_fbArmor < 0) { _fbArmor = b.Player.Armor; }
                    b.Player.Armor = 5;
                    PlanSure(b, _fbGun);
                    BattleView.DevReset();
                    BattleView.DevClick(_fbGun.Pos.X, _fbGun.Pos.Y, false);
                    BattleView.DevHover(_fbGun.Pos.X, _fbGun.Pos.Y);
                    _note = "你在 " + far + "（离 " + Nm(_fbGun) + " " + b.Grid.RangeCells(far, _fbGun.Pos) + " 格），护甲 5；他的意图 " + _fbGun.Intent.Kind;
                    return true;
                },
                Check = () =>
                {
                    string info = Plain(BattleView.DevHoverInfo);
                    string badge = Plain(BattleView.DevBadgeText ?? "");
                    bool enemy = info.Contains("向你射击");
                    bool mine = info.Contains("你的射击") || info.Contains("你的枪：");
                    bool split = badge.StartsWith("命中 ") && badge.Contains("伤害 ") && badge.Contains("　枪 ");
                    bool jam = badge.Contains("卡壳率 ");
                    bool ranged = _fbGun != null && _fbGun.Intent.Ranged;
                    string got = "说明框" + (enemy ? "有" : "没有") + "'向你射击'、" + (mine ? "还有" : "没有") + "'你的射击'；牌子写'" + badge + "'；意图 " + (_fbGun != null ? _fbGun.Intent.Kind.ToString() : "？");
                    bool ok = !mine && split && jam && (!ranged || enemy);
                    return (ok ? "对：" : "不对：") + got;
                }
            });
            _steps.Add(new Step
            {
                Slug = "fb-badge", Name = "核心·取货 1：他只剩 10 点生命，选定他（鼠标移开，只看命中牌子）",
                Look = "头上的命中牌子：大字'命中 N%'，小字'伤害 M'（可能跟着'目标有掩体'），下面灰色小字'枪 …，距离 … 格 -…'和'卡壳率 x%'；没有'可击倒'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _fbGun == null || _fbGun.Down || !Ready(b)) return Fail("上一步没摆出拿枪的人");
                    _fbGun.Hp = 10;
                    BattleView.DevReset();
                    BattleView.DevClick(_fbGun.Pos.X, _fbGun.Pos.Y, false);
                    BattleView.DevHover(-1, -1);
                    _note = Nm(_fbGun) + " 生命改成 1（只改内存）";
                    return true;
                },
                Check = () =>
                {
                    string t = BattleView.DevBadgeText ?? "";
                    bool ok = t.StartsWith("命中 ") && !t.Contains("可击倒") && t.Contains("　枪 ") && t.Contains("卡壳率 ");
                    return (ok ? "对：" : "不对：") + "牌子写的是'" + t + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "fb-overkill", Name = "核心·取货 1：一个不拿枪的小偷只剩 10 点生命，你用 .22 打他（必中）",
                Look = "他头上的血格开枪前是 1 格亮着；子弹到时飘红字'-N'（N 是实际伤害，比 1 大），血格直接全灭，中间没有先变成 N 格再灭；随后倒下",
                Frames = 24, IntervalMs = 50, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b) || !Gun22(b, false)) return false;
                    RestoreArmor(b);
                    _fbUnit = null;
                    foreach (Unit u in Others(b)) if (!FbArmed(u)) { _fbUnit = u; break; }
                    if (_fbUnit == null) return Fail("没有不拿枪的人");
                    Pos stand;
                    if (!ShotSpot(b, _fbUnit, out stand)) return Fail("找不到看得见" + Nm(_fbUnit) + "、离他 2 到 4 格的空格");
                    Teleport(b, stand);
                    _fbUnit.Hp = FbOverkillHp;
                    int h = GunHand(b);
                    if (h < 0) return Fail("手上没有枪");
                    ShotPreview v = b.PreviewShot(h, _fbUnit);
                    if (v.Damage <= FbOverkillHp) return Fail("这把枪打他只有 " + v.Damage + " 点伤害，不超过剩下的 " + FbOverkillHp + " 点，看不出超杀");
                    BattleView.DevReset();
                    _note = Nm(_fbUnit) + " 生命 " + FbOverkillHp + "（" + FbOverkillHp / BattleView.HpPerPip + " 格），这一枪伤害 " + v.Damage;
                    return true;
                },
                Act = () => ShootSure(_fbUnit),
                Check = () =>
                {
                    int start;
                    if (_fbUnit == null || !BattleView.DevPlayStartHp.TryGetValue(_fbUnit.Id, out start)) start = -1;
                    bool ok = start == FbOverkillHp && _fbUnit.Hp <= 0;
                    return (ok ? "对：" : "不对：") + "播放开始时他的血画 " + start + " 点（打之前是 " + FbOverkillHp + " 点 = " + FbOverkillHp / BattleView.HpPerPip + " 格）；现在生命 " + (_fbUnit != null ? _fbUnit.Hp.ToString() : "？")
                        + (_fbUnit != null && _fbUnit.Down ? "，已倒下" : "");
                }
            });


            ExpEnter("den-core-1", "拐弯");
            _steps.Add(new Step
            {
                Slug = "fb-corner", Name = "核心·取货 1：你斜对着一个墙角，走两步到墙角另一边",
                Look = "人先横（或竖）走一格到墙角旁边那格，再拐 90 度走一格；任何一张里人都没压在墙格上、没从墙角斜着切过去",
                Frames = 20, IntervalMs = 40, LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!CornerMove(b)) return Fail("找不到'斜对墙角、只能绕一格走过去'的两格");
                    Teleport(b, _fbFrom);
                    BattleView.DevReset();
                    _note = _fbFrom + " → " + _fbTo + "，墙 " + new Pos(_fbFrom.X + _fbTo.X - _fbCorner.X, _fbFrom.Y + _fbTo.Y - _fbCorner.Y) + "，要经过 " + _fbCorner;
                    return true;
                },
                Act = () => BattleView.DevDo(BattleAction.Move(_fbTo)) || Fail("走不过去"),
                Check = () =>
                {
                    List<Pos> w = BattleView.DevLastWalk;
                    string got = w == null ? "动画退回了直线（没找到路）" : "动画走的格子 " + string.Join(" → ", w.ConvertAll(p => p.ToString()).ToArray());
                    bool ok = w != null && w.Count == 3 && w[0] == _fbFrom && w[1] == _fbCorner && w[2] == _fbTo;
                    return (ok ? "对：" : "不对：") + got + "（要 " + _fbFrom + " → " + _fbCorner + " → " + _fbTo + "）";
                }
            });


            ExpEnter("den-core-1", "墙后追击");
            _steps.Add(new Step
            {
                Slug = "fb-pursue-wall", Name = "核心·取货 1：一个不拿枪的小偷翻脸追你，你站在他看不见的地方（墙后），指着他",
                Look = "从他身上一条虚线到他这回合停下的那格、描一圈框（咬得到你时再一段实线箭头到你、你脚下红框）；说明框'追击：'后面红字或绿字写本回合会不会被它攻击；灰色帮助'先移动至…虚线指向…'；没有'它不在你的视线内，图上不显示其路线'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _fbUnit = null;
                    foreach (Unit u in Others(b)) if (!FbArmed(u)) { _fbUnit = u; break; }
                    if (_fbUnit == null) return Fail("没有不拿枪的人");
                    Pos hide;
                    if (!HiddenNear(b, _fbUnit, out hide)) return Fail("找不到" + Nm(_fbUnit) + "看不见、离他 3 到 6 格的空格");
                    Teleport(b, hide);
                    ForceCard(b, _fbUnit, CardKind.Pursue);
                    if (_fbUnit.Intent.Kind != IntentKind.Pursue) return Fail(Nm(_fbUnit) + "的意图是 " + _fbUnit.Intent.Kind + "，不是追击");
                    BattleView.DevReset();
                    BattleView.DevHover(_fbUnit.Pos.X, _fbUnit.Pos.Y);
                    _note = "你在 " + hide + "，" + Nm(_fbUnit) + " 在 " + _fbUnit.Pos + "，互相看不见";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null || _fbUnit == null) return "不对：房间或人没了";
                    bool unseen = !b.CanSee(b.Player.Pos, _fbUnit.Pos);
                    bool drawn = BattleView.DevPursuersDrawn.Contains(_fbUnit.Id);
                    bool said = BattleView.DevHoverInfo.Contains("不在你的视线内");
                    bool ok = unseen && drawn && !said;
                    return (ok ? "对：" : "不对：") + (unseen ? "你看不见他" : "你看得见他（摆错了）") + "；路线" + (drawn ? "画了" : "没画") + "；说明框" + (said ? "还有" : "没有") + "'不在你的视线内'";
                }
            });

            AddPanZoomFeedbackSteps();
        }





        private static void AddPanZoomFeedbackSteps()
        {
            ExpEnter(BigRoomSlug, "平移、平滑缩放");
            _steps.Add(new Step
            {
                Slug = "fb-pan", Name = "大房间：镜头先到左上角，再当作按住方向键往右下挪（和真按键同一个函数 PanBy + PanSettle）",
                Look = "画面比上一张（左上角）往右下挪了：左边、上边的墙不在画面里了；左上角进度字括号里写'平移到 横 X 竖 Y；画面挪了 横 X 竖 Y'，两组数一样",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.Pannable) return Fail("测试大房间放得下、不平移（" + BattleView.DevPanNote() + "）：房间不够大，测试要改");
                    BattleView.DevReset();
                    BattleView.DevPanTo(0f, 0f);
                    _note = BattleView.DevPanBy(240f, 120f);
                    return true;
                },
                Check = () =>
                {
                    Vector2 shown = BattleView.DevPanShown, want = BattleView.DevPanWant;
                    bool ok = shown == want && (want.x > 0f || want.y > 0f);
                    return (ok ? "对：" : "不对：") + "要挪到 (" + want.x + "," + want.y + ")，画面上 _pan 在 (" + Mathf.Round(shown.x) + "," + Mathf.Round(shown.y) + ")；" + BattleView.DevPanNote();
                }
            });
            _steps.Add(new Step
            {
                Slug = "fb-zoom-in", Name = "大房间：鼠标指着你，滚轮往前滚两格（平滑放大）",
                Look = "约 0.2 秒里一帧帧变大，不是一下跳到最后；你一直在鼠标那一点附近；缩放中说明框、菜单不出现，停下后照常；四周没有露出黑边",
                Frames = 16, IntervalMs = 40,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !BattleView.Zoomable) return Fail("测试大房间不缩放：房间不够大，测试要改");
                    BattleView.DevReset();
                    BattleView.DevPanOn(b.Player.Pos);
                    _fbView = BattleView.DevCellView(b.Player.Pos);
                    _fbCellWant = Mathf.Round(Mathf.Clamp(BattleView.DevCell * 1.15f * 1.15f, BattleView.DevCellMin, BattleView.DevCellMax));
                    _note = "格子 " + BattleView.DevCell + "，要放大到 " + _fbCellWant;
                    return true;
                },
                Act = () => { Battle b = Cur(); if (b == null) return false; _note = BattleView.DevZoomSmooth(_fbView, 1.15f * 1.15f); return BattleView.DevZoomAnimating || Fail("没开始缩放：" + _note); },
                Check = () => ZoomSmoothCheck()
            });
            _steps.Add(new Step
            {
                Slug = "fb-zoom-out", Name = "大房间：滚轮一口气往后滚到底（平滑缩到最小）",
                Look = "一帧帧缩小到整间房放得下；缩到一半时画面四周露出的是暗色的房间外地板或同色的底，没有黑块、没有空白；最后一张整间房在地图区域里",
                Frames = 16, IntervalMs = 40,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !BattleView.Zoomable) return Fail("测试大房间不缩放：房间不够大，测试要改");
                    BattleView.DevReset();
                    _fbView = BattleView.DevCellView(b.Player.Pos);
                    _fbCellWant = BattleView.DevCellMin;
                    _note = "格子 " + BattleView.DevCell + "，要缩到 " + _fbCellWant;
                    return true;
                },
                Act = () => { Battle b = Cur(); if (b == null) return false; _note = BattleView.DevZoomSmooth(_fbView, 0.01f); return BattleView.DevZoomAnimating || Fail("没开始缩放：" + _note); },
                Check = () => ZoomSmoothCheck()
            });
        }



        private static string ZoomSmoothCheck()
        {
            Battle b = Cur();
            if (b == null) return "不对：房间没了";
            bool done = !BattleView.DevZoomAnimating;
            bool ok = done && BattleView.DevCell == _fbCellWant;
            return (ok ? "对：" : "不对：") + (done ? "缩放停下了" : "还在缩放中") + "，格子 " + BattleView.DevCell + "（要 " + _fbCellWant + "）；你在鼠标那一点底下是 "
                + BattleView.DevCellAt(_fbView) + "（你在 " + b.Player.Pos + "，到平移的边会偏）；" + BattleView.DevZoomNote();
        }


        private static bool FbArmed(Unit u) { return u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.IsGun; }


        private static string Plain(string s) { return Regex.Replace(s ?? "", "<[^>]*>", ""); }









        private static string GoneCheck(string text, string res, params string[] words)
        {
            var still = new List<string>();
            string plain = Plain(text ?? "");
            foreach (string w in words) if (plain.Contains(w)) still.Add("'" + w + "'");
            if (still.Count == 0) return res;
            return "不对：说明框里不该再有帮助文字" + string.Join("、", still.ToArray()) + "；" + res;
        }

        private static string SplitCheck(string text, string[] info, string[] help)
        {
            text = text ?? "";
            int cut = text.IndexOf("<size=6>");
            string top = Plain(cut >= 0 ? text.Substring(0, cut) : text), bottom = cut >= 0 ? Plain(text.Substring(cut)) : "";
            var miss = new List<string>();
            foreach (string w in info) if (!top.Contains(w)) miss.Add("信息段缺'" + w + "'");
            foreach (string w in help)
            {
                if (!bottom.Contains(w)) miss.Add("帮助段缺'" + w + "'");
                if (top.Contains(w)) miss.Add("'" + w + "'还在信息段");
            }
            string shown = top.Replace("\n", " / ") + (bottom != "" ? " ‖ " + bottom.Trim().Replace("\n", " / ") : "");
            return miss.Count == 0 ? "对：" + shown : "不对：" + string.Join("，", miss.ToArray()) + "；框里是：" + shown;
        }

        private static void RestoreArmor(Battle b)
        {
            if (_fbArmor >= 0 && b != null) { b.Player.Armor = _fbArmor; }
            _fbArmor = -1;
        }


        private static bool VisionSpot(Battle b, out Pos stand, out Pos spot)
        {
            stand = spot = default(Pos);
            var watched = new HashSet<Pos>();
            foreach (Unit u in Others(b)) if (u.Mood == Mood.Unaware) foreach (Pos c in b.VisionOf(u)) watched.Add(c);
            if (watched.Count == 0) return false;
            Pos keep = b.Player.Pos;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if ((!Free(b, p) && p != keep) || watched.Contains(p)) continue;
                b.Player.Pos = p;
                foreach (Pos c in b.ReachableCells(b.MoveCellsOf(b.Player)))
                    if (watched.Contains(c) && Free(b, c)) { stand = p; spot = c; b.Player.Pos = keep; return true; }
            }
            b.Player.Pos = keep;
            return false;
        }


        private static bool FarSeen(Battle b, Unit g, out Pos found)
        {
            found = default(Pos);
            int best = 4;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!Free(b, p) && p != b.Player.Pos) continue;
                int d = b.Grid.RangeCells(p, g.Pos);
                if (d <= best || !b.CanSee(g.Pos, p)) continue;
                best = d; found = p;
            }
            return best > 4;
        }


        private static bool ShotSpot(Battle b, Unit t, out Pos found)
        {
            found = default(Pos);
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!Free(b, p) && p != b.Player.Pos) continue;
                int d = b.Grid.Distance(p, t.Pos);
                if (d < 2 || d > 4 || !b.CanSee(p, t.Pos)) continue;
                found = p;
                return true;
            }
            return false;
        }


        private static bool HiddenNear(Battle b, Unit u, out Pos found)
        {
            found = default(Pos);
            int[] dist = b.Grid.Flood(u.Pos, q => b.IsOccupied(q) && q != b.Player.Pos, 6, null);
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!Free(b, p) && p != b.Player.Pos) continue;
                if (dist[i] < 3 || dist[i] > 6 || b.CanSee(u.Pos, p)) continue;
                found = p;
                return true;
            }
            return false;
        }





        private static bool CornerMove(Battle b)
        {
            Pos[] diag = { new Pos(1, 1), new Pos(1, -1), new Pos(-1, 1), new Pos(-1, -1) };
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                if (!Free(b, p) && p != b.Player.Pos) continue;
                foreach (Pos d in diag)
                {
                    Pos to = p + d, a = new Pos(p.X + d.X, p.Y), c = new Pos(p.X, p.Y + d.Y);
                    if (!Free(b, to)) continue;
                    bool aWall = b.Grid.InBounds(a) && b.Grid.Get(a) == Terrain.FullCover, cWall = b.Grid.InBounds(c) && b.Grid.Get(c) == Terrain.FullCover;
                    Pos via;
                    if (aWall && Free(b, c)) via = c;
                    else if (cWall && Free(b, a)) via = a;
                    else continue;

                    Pos keep = b.Player.Pos;
                    b.Player.Pos = p;
                    string why;
                    bool can = b.CanApply(BattleAction.Move(to), out why);
                    b.Player.Pos = keep;
                    if (!can) continue;
                    _fbFrom = p; _fbTo = to; _fbCorner = via;
                    return true;
                }
            }
            return false;
        }
    }
}

namespace NightRun
{











    internal static partial class DevInspect
    {
        private static int _rlHand = -1;
        private static int _rlStd = -1, _rlNl = -1;
        private static Pos _rlFrom, _rlTo;

        private static void AddReloadUiSteps()
        {
            int std22 = AmmoKeys.Key(22, AmmoKind.Standard), ap22 = AmmoKeys.Key(22, AmmoKind.Piercing), nl22 = AmmoKeys.Key(22, AmmoKind.NonLethal);
            ExpEnter("range-half", "换弹按钮");

            _steps.Add(new Step
            {
                Slug = "hand-buttons", Name = "半掩体后：右手巢火弹匣 1 发普通弹，身上有三种 .22；鼠标停在右手的换弹小按钮上",
                Look = "右手格子右侧上下两个小按钮（上：一圈箭头；下：三发子弹），框线和格子的框线重合、不压字；格子第二行'弹匣 1/6　普通弹　备弹 N'一行放下；"
                     + "左手格子（不拿枪）没有小按钮；提示行'换弹（2 行动点）：换上同一种弹药并装满弹匣；该弹种用完时换用其他弹种。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    _rlHand = GunHand(b);
                    if (_rlHand < 0) return Fail("右手没拿上枪");
                    HeldItem held = b.Player.Hands[_rlHand];
                    held.Loaded = 1;
                    held.Rounds = AmmoKind.Standard;
                    string made = EnsureAmmo(b.Player.Ammo, std22, 2) + EnsureAmmo(b.Player.Ammo, ap22, 2) + EnsureAmmo(b.Player.Ammo, nl22, 1);
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevRedraw();
                    BattleView.DevHoverHandButton(_rlHand, 0);
                    _note = "右手巢火 1/" + held.Weapon.Magazine + (made != "" ? "；内存里补了备弹：" + made : "");
                    return true;
                },
                Check = () =>
                {
                    string btn = BattleView.DevHandButtons(_rlHand), text = BattleView.DevHandText(_rlHand), hint = BattleView.DevHintLine;
                    string other = BattleView.DevHandButtons(1 - _rlHand);
                    bool ok = btn == "换弹 亮，换子弹 亮" && text.Contains("弹匣 1/") && text.Contains("普通弹") && text.Contains("备弹 ") && hint.StartsWith("换弹（");
                    return (ok ? "对：" : "不对：") + "按钮'" + btn + "'；另一只手'" + other + "'；格子'" + text + "'；提示行'" + hint + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "hand-jam", Name = "半掩体后：右手巢火改成卡壳；鼠标停在换弹小按钮上",
                Look = "换弹小按钮的图标右边多一个'!'；格子第二行'卡壳 1/6　普通弹　备弹 N'（'卡壳'是红字）；提示行'排除卡壳（1 行动点）：武器卡壳，排除后方可射击。也可右键点击这只手。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rlHand < 0) return Fail("上一步没摆成");
                    b.Player.Hands[_rlHand].Jammed = true;
                    BattleView.DevRedraw();
                    BattleView.DevHoverHandButton(_rlHand, 0);
                    return true;
                },
                Check = () =>
                {
                    string btn = BattleView.DevHandButtons(_rlHand), text = BattleView.DevHandText(_rlHand), hint = BattleView.DevHintLine;
                    bool ok = btn.Contains("带!") && text.Contains("卡壳 1/") && hint.StartsWith("排除卡壳");
                    return (ok ? "对：" : "不对：") + "按钮'" + btn + "'；格子'" + text + "'；提示行'" + hint + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "hand-unjam", Name = "半掩体后：点换弹小按钮（排除卡壳）",
                Look = "换弹按钮的'!'没了；格子第二行回到'弹匣 1/6　普通弹'；记录有排除卡壳那一行；行动点少 1",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rlHand < 0) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    BattleView.DevHandReload(_rlHand);
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string btn = BattleView.DevHandButtons(_rlHand), text = BattleView.DevHandText(_rlHand);
                    bool ok = !b.Player.Hands[_rlHand].Jammed && !btn.Contains("带!") && text.Contains("弹匣 1/");
                    return (ok ? "对：" : "不对：") + "卡壳 " + b.Player.Hands[_rlHand].Jammed + "；按钮'" + btn + "'；格子'" + text + "'；行动点 " + b.Player.AP;
                }
            });

            _steps.Add(new Step
            {
                Slug = "ammo-menu", Name = "半掩体后：行动点补满，点右手的换子弹小按钮",
                Look = "按钮上方弹出小菜单（青色细框），右边和右手格子对齐；标题'换子弹 · 2 行动点'；三行'普通弹 ×N''穿甲弹 ×N''非致命弹 ×N'都亮着，最后'取消'；"
                     + "换子弹按钮是按下（青底）的样子；菜单不压住底栏的字以外的东西出画面",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rlHand < 0) return Fail("上一步没摆成");
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    BattleView.DevToggleAmmoMenu(_rlHand);
                    return true;
                },
                Check = () =>
                {
                    string rows = BattleView.DevAmmoMenuRows, btn = BattleView.DevHandButtons(_rlHand);
                    bool ok = BattleView.DevMenuOpen && rows.Contains("普通弹 ×") && rows.Contains("穿甲弹 ×") && rows.Contains("非致命弹 ×") && !rows.Contains("暗") && btn.Contains("开着");
                    return (ok ? "对：" : "不对：") + "菜单" + (BattleView.DevMenuOpen ? "开着" : "没开") + "；行'" + rows + "'；按钮'" + btn + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "ammo-pick", Name = "半掩体后：在菜单里点'穿甲弹'",
                Look = "菜单收起；右手格子第二行'弹匣 6/6　穿甲弹　备弹 N'（N 少 6）；记录'已更换弹匣：穿甲弹。'；行动点少 2",
                LogTail = 2,
                Stage = () =>
                {
                    if (!BattleView.DevPickAmmo(AmmoKind.Piercing)) return Fail("菜单没开着");
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem held = b.Player.Hands[_rlHand];
                    string text = BattleView.DevHandText(_rlHand);
                    bool ok = held.Rounds == AmmoKind.Piercing && held.Loaded == held.Weapon.Magazine && !BattleView.DevMenuOpen
                        && text.Contains("穿甲弹") && BattleView.DevLogHas("已更换弹匣：穿甲弹");
                    return (ok ? "对：" : "不对：") + "弹种 " + held.Rounds + "，弹匣 " + held.Loaded + "/" + held.Weapon.Magazine + "；菜单" + (BattleView.DevMenuOpen ? "还开着" : "收起了")
                        + "；格子'" + text + "'；行动点 " + b.Player.AP;
                }
            });

            _steps.Add(new Step
            {
                Slug = "ammo-ap", Name = "半掩体后：行动点改成 0、弹匣改成 1 发，打开换子弹菜单，点'非致命弹'",
                Look = "菜单还开着，三行都压暗（行动点不够）；提示行'行动点不足：换弹需要 1 行动点，还差 1 点。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rlHand < 0) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    b.Player.AP = 0;
                    b.Player.Hands[_rlHand].Loaded = 1;
                    BattleView.DevRedraw();
                    BattleView.DevToggleAmmoMenu(_rlHand);
                    if (!BattleView.DevPickAmmo(AmmoKind.NonLethal)) return Fail("菜单没打开");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string hint = BattleView.DevHintLine, rows = BattleView.DevAmmoMenuRows;
                    bool ok = BattleView.DevMenuOpen && hint.StartsWith("行动点不足") && hint.Contains("还差") && b.Player.Hands[_rlHand].Rounds == AmmoKind.Piercing;
                    return (ok ? "对：" : "不对：") + "菜单" + (BattleView.DevMenuOpen ? "开着" : "关了") + "；行'" + rows + "'；提示行'" + hint + "'；弹种 " + b.Player.Hands[_rlHand].Rounds;
                }
            });

            _steps.Add(new Step
            {
                Slug = "ammo-single", Name = "半掩体后：.22 普通弹、非致命弹的备弹改成 0（只剩弹匣里的穿甲弹这一种）；鼠标停在换子弹小按钮上",
                Look = "换子弹小按钮压暗；换弹按钮照旧亮着；提示行先写换子弹的名字、花费、说明，另起一行'没有其他弹种。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _rlHand < 0) return Fail("上一步没摆成");
                    BattleView.DevReset();
                    b.Player.AP = b.Cfg.ActionPoints;
                    int have;
                    _rlStd = b.Player.Ammo.TryGetValue(std22, out have) ? have : -1;
                    _rlNl = b.Player.Ammo.TryGetValue(nl22, out have) ? have : -1;
                    if (_rlStd >= 0) b.Player.Ammo[std22] = 0;
                    if (_rlNl >= 0) b.Player.Ammo[nl22] = 0;
                    BattleView.DevRedraw();
                    BattleView.DevHoverHandButton(_rlHand, 1);
                    return true;
                },
                Check = () =>
                {
                    string btn = BattleView.DevHandButtons(_rlHand), hint = BattleView.DevHintLine;
                    bool ok = btn.Contains("换子弹 暗") && hint.StartsWith("换子弹（") && hint.EndsWith("\n" + Loc.T("nightrun.battle.no_other_ammo"));
                    return (ok ? "对：" : "不对：") + "按钮'" + btn + "'；提示行'" + hint + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "ammo-restore", Name = "把上一步改成 0 的备弹改回去", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return Fail("房间没了");
                    if (_rlStd >= 0) b.Player.Ammo[std22] = _rlStd;
                    if (_rlNl >= 0) b.Player.Ammo[nl22] = _rlNl;
                    BattleView.DevReset();
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "walk-diagonal", Name = "半掩体后：找一块 3×3 的空地，从一角走到对角（横竖各 2 格）",
                Look = "人沿一条斜线直着滑过去，不是先横后竖拐一个直角；任何一张里人都没压在掩体、墙格上",
                Frames = 20, IntervalMs = 40, LogTail = 1,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!FindDiagonal(b)) return Fail("找不到 3×3 的空地");
                    Teleport(b, _rlFrom);
                    BattleView.DevReset();
                    _note = _rlFrom + " → " + _rlTo;
                    return true;
                },
                Act = () => BattleView.DevDo(BattleAction.Move(_rlTo)) || Fail("走不过去"),
                Check = () =>
                {
                    List<Pos> run = BattleView.DevLastRun;
                    string got = run == null ? "动画退回了直线（没找到路）" : "动画的拐点 " + string.Join(" → ", run.ConvertAll(p => p.ToString()).ToArray());
                    bool ok = run != null && run.Count == 2 && run[0] == _rlFrom && run[1] == _rlTo;
                    return (ok ? "对：" : "不对：") + got + "（要 " + _rlFrom + " → " + _rlTo + " 一段直线）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "route-hand-buttons", Name = "房间之间：丢下房间；右手巢火弹匣 1 发普通弹，身上有 .22 普通弹和穿甲弹",
                Look = "右栏（饱食、水分、疼痛、体力四根条下面、状态小块上面）上下两块手块：右手块左边'右手'、右边两行'名字 / 弹匣 1/6　普通弹　备弹 N'，"
                     + "块右边上下两个小按钮（上：一圈箭头；下：三发子弹），都亮着，和战斗右栏手旁边的两个同大同位置；左手块不拿枪、没有按钮；"
                     + "左栏'状态'里手的那两行文字照旧、没有按钮（没在游戏里跑过）",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "route";
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");
                    HeldItem held = s.Right;
                    if (held == null || held.Weapon == null || !held.Weapon.IsGun || held.Weapon.Caliber != 22) return Fail("右手不是 .22 的枪");
                    held.Loaded = 1;
                    held.Jammed = false;
                    held.Rounds = AmmoKind.Standard;
                    string made = EnsureAmmo(s.Ammo, std22, 1) + EnsureAmmo(s.Ammo, ap22, 1);
                    RunSession.DevShowRoute();
                    _note = made != "" ? "内存里补了备弹：" + made : "";
                    return true;
                },
                Check = () =>
                {
                    string line = RunSession.DevHandLine(1);
                    string block = RouteView.DevHandBlockText(1), btn = RouteView.DevHandBlockButtons(1), tip = RouteView.DevButtonHover("nr_icon_reload") ?? "";
                    string leftBtn = RouteView.DevHandBlockButtons(0);
                    int leftIcons = RouteView.DevLeftIconButtons;
                    bool ok = line.StartsWith("弹匣 1/") && line.Contains("普通弹")
                        && block.StartsWith("右手　") && block.Contains("弹匣 1/") && block.Contains("普通弹")
                        && btn == "换弹 亮，换子弹 亮" && tip.StartsWith("换弹（不消耗行动点）") && leftBtn == "无" && leftIcons == 0;
                    return (ok ? "对：" : "不对：") + "左栏'" + line + "'；右栏右手块'" + block + "'；右手按钮'" + btn + "'；悬停换弹'" + tip + "'；左手按钮'" + leftBtn + "'；左栏图标按钮 " + leftIcons + " 个；" + RouteView.DevSideHands;
                }
            });

            _steps.Add(new Step
            {
                Slug = "route-jam-button", Name = "房间之间：右手巢火改成卡壳",
                Look = "右栏右手块右边'卡壳 1/6　普通弹　备弹 …'（卡壳二字红色，和战斗右栏一样），旁边换弹按钮的图标右边多一个'!'；悬停它写'排除卡壳（不消耗行动点）：武器卡壳，排除后方可射击。'（没在游戏里跑过）",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null || s.Right == null) return Fail("没有右手");
                    s.Right.Jammed = true;
                    RunSession.DevShowRoute();
                    return true;
                },
                Check = () =>
                {
                    string line = RunSession.DevHandLine(1);
                    string block = RouteView.DevHandBlockText(1), btn = RouteView.DevHandBlockButtons(1), tip = RouteView.DevButtonHover("nr_icon_reload") ?? "";
                    bool ok = line.StartsWith("卡壳 ") && block.Contains("卡壳 1/") && btn.Contains("带!") && tip.StartsWith("排除卡壳（不消耗行动点）");
                    return (ok ? "对：" : "不对：") + "左栏'" + line + "'；右栏右手块'" + block + "'；右手按钮'" + btn + "'；悬停换弹'" + tip + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "route-unjam-dblclick", Name = "房间之间：双击右手的枪（排除卡壳）",
                Look = "右栏记录里'卡壳已排除。'；右栏右手块'弹匣 1/6　普通弹 …'",
                Stage = () => { _note = RunSession.DevRouteDoubleClickGun(1); return true; },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    string note = RunSession.DevNote;
                    bool ok = s != null && s.Right != null && !s.Right.Jammed && note.StartsWith("卡壳已排除");
                    return (ok ? "对：" : "不对：") + "右栏'" + note + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "route-reload-btn", Name = "房间之间：点右手的换弹小按钮（弹匣 1 发普通弹，身上有普通弹和穿甲弹）",
                Look = "右栏记录'已更换弹匣。'；右栏右手块'弹匣 6/6　普通弹 …'，备弹少 5（补进去的发数）；行动点不涉及（路线图上不花）",
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null || s.Right == null || s.Right.Weapon == null) return Fail("没有右手的枪");
                    s.Right.Loaded = 1;
                    s.Right.Jammed = false;
                    s.Right.Rounds = AmmoKind.Standard;
                    EnsureAmmo(s.Ammo, std22, 1);
                    EnsureAmmo(s.Ammo, ap22, 1);
                    _rlStd = s.Ammo[std22];
                    RunSession.DevHandReloadBtn(1);
                    return true;
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    string note = RunSession.DevNote;
                    bool ok = s != null && s.Right.Loaded == s.Right.Weapon.Magazine && s.Ammo[std22] == _rlStd - (s.Right.Weapon.Magazine - 1) && note.StartsWith("已更换弹匣");
                    return (ok ? "对：" : "不对：") + "弹匣 " + (s != null ? s.Right.Loaded + "/" + s.Right.Weapon.Magazine : "?") + "；普通弹备弹 " + _rlStd + " → " + (s != null ? s.Ammo[std22] : -1) + "；右栏'" + note + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "route-ammo-panel", Name = "房间之间：点右手的换子弹小按钮",
                Look = "右栏两只手块下面（盖在状态小块和记录上面、右边对齐右栏）弹出和战斗右栏一样的青框小菜单'换子弹 · 不消耗行动点'：两行'普通弹 ×N''穿甲弹 ×N'都亮着，最后'取消'；"
                     + "右手的换子弹小按钮是按下的样子；路线块还是路线图（不换成面板）",
                Stage = () => { RunSession.DevToggleAmmoPanel(1); return true; },
                Check = () =>
                {
                    string rows = RunSession.DevAmmoPanelRows();
                    bool boxOk;
                    string box = RouteView.DevAmmoMenuBox(out boxOk);
                    string btn = RouteView.DevHandBlockButtons(1);


                    bool otherDim = System.Text.RegularExpressions.Regex.IsMatch(rows, "(穿甲弹|非致命弹) ×[1-9][0-9]* 暗");
                    bool ok = rows.Contains("普通弹 ×") && rows.Contains("穿甲弹 ×") && !otherDim && boxOk && btn.Contains("开着");
                    return (ok ? "对：" : "不对：") + "菜单行'" + rows + "'；菜单位置 " + box + "；右手按钮'" + btn + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "route-ammo-pick", Name = "房间之间：在换子弹小菜单里点'穿甲弹'",
                Look = "小菜单收起；右栏记录'已更换弹匣：穿甲弹。'；右栏右手块'弹匣 6/6　穿甲弹 …'",
                Stage = () => RunSession.DevPickKind(AmmoKind.Piercing) || Fail("面板没开着"),
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    string note = RunSession.DevNote;
                    bool ok = s != null && s.Right.Rounds == AmmoKind.Piercing && s.Right.Loaded == s.Right.Weapon.Magazine && note.Contains("穿甲弹") && RunSession.DevAmmoPanelRows() == "";
                    return (ok ? "对：" : "不对：") + "弹种 " + (s != null ? s.Right.Rounds.ToString() : "?") + "；右栏'" + note + "'；右栏右手块'" + RouteView.DevHandBlockText(1) + "'；小菜单" + (RunSession.DevAmmoPanelRows() == "" ? "已收起" : "还开着");
                }
            });
        }


        private static string EnsureAmmo(Dictionary<int, int> ammo, int key, int items)
        {
            int have, n = items * GameBridge.PerOfKey(key);
            ammo.TryGetValue(key, out have);
            if (have >= n) return "";
            ammo[key] = n;
            return GameBridge.AmmoLabel(key) + " " + have + "→" + n + "；";
        }


        private static bool FindDiagonal(Battle b)
        {
            Grid g = b.Grid;
            Pos me = b.Player.Pos;
            int[][] dirs = { new[] { 2, 2 }, new[] { 2, -2 }, new[] { -2, 2 }, new[] { -2, -2 } };
            for (int y = 0; y < g.H; y++)
                for (int x = 0; x < g.W; x++)
                    foreach (int[] d in dirs)
                    {
                        Pos from = new Pos(x, y), to = new Pos(x + d[0], y + d[1]);
                        if (!g.InBounds(to)) continue;
                        bool clear = true;
                        for (int yy = System.Math.Min(y, to.Y); yy <= System.Math.Max(y, to.Y) && clear; yy++)
                            for (int xx = System.Math.Min(x, to.X); xx <= System.Math.Max(x, to.X) && clear; xx++)
                            {
                                Pos c = new Pos(xx, yy);
                                if (c != me && !Free(b, c)) clear = false;
                            }
                        if (!clear) continue;
                        Pos keep = b.Player.Pos;
                        b.Player.Pos = from;
                        string why;
                        bool ok = b.CanApply(BattleAction.Move(to), out why);
                        b.Player.Pos = keep;
                        if (!ok) continue;
                        _rlFrom = from;
                        _rlTo = to;
                        return true;
                    }
            return false;
        }
    }
}

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static HeldItem _whyOther;
        private static int _whyOtherHand = -1;
        private static int _whyHand = -1;

        private static void AddWhySteps()
        {
            ExpEnter("range-half", "悬停写原因");

            _steps.Add(new Step
            {
                Slug = "why-aim-empty", Name = "半掩体后：右手巢火弹匣改成空、另一只手清空；鼠标停在底栏瞄准按钮上",
                Look = "瞄准按钮压暗；提示行写'弹匣已空，无法瞄准。'（只有原因，没有瞄准的讲解）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!Gun22(b, false)) return false;
                    _whyHand = GunHand(b);
                    if (_whyHand < 0) return Fail("右手没拿上枪");
                    _whyOtherHand = 1 - _whyHand;
                    _whyOther = b.Player.Hands[_whyOtherHand];
                    b.Player.Hands[_whyOtherHand] = null;
                    b.Player.Hands[_whyHand].Loaded = 0;
                    BattleView.DevSelectHand(_whyHand);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string line = BattleView.DevHoverBar("nr_icon_aim");
                    bool ok = !BattleView.DevBarUsable("nr_icon_aim") && line.StartsWith("瞄准（") && line.Contains("弹匣已空");
                    return (ok ? "对：" : "不对：") + "按钮" + (BattleView.DevBarUsable("nr_icon_aim") ? "亮" : "暗") + "；提示行'" + line + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "why-aim-jam", Name = "半掩体后：同一把枪装 1 发、改成卡壳；鼠标停在瞄准按钮上",
                Look = "提示行写'枪械卡壳，无法瞄准。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _whyHand < 0) return Fail("上一步没摆成");
                    b.Player.Hands[_whyHand].Loaded = 1;
                    b.Player.Hands[_whyHand].Jammed = true;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string line = BattleView.DevHoverBar("nr_icon_aim");
                    bool ok = !BattleView.DevBarUsable("nr_icon_aim") && line.StartsWith("瞄准（") && line.Contains("枪械卡壳");
                    return (ok ? "对：" : "不对：") + "提示行'" + line + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "why-aim-ap", Name = "半掩体后：枪排除卡壳、行动点 0、这回合免费瞄准次数用完；鼠标停在瞄准按钮上",
                Look = "提示行写'行动点不足：瞄准需要 N 行动点。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _whyHand < 0) return Fail("上一步没摆成");
                    b.Player.Hands[_whyHand].Jammed = false;
                    b.Player.AP = 0;
                    b.Player.FreeAimsUsed = 99;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string line = BattleView.DevHoverBar("nr_icon_aim");
                    bool ok = !BattleView.DevBarUsable("nr_icon_aim") && line.StartsWith("瞄准（") && line.Contains("行动点不足");
                    return (ok ? "对：" : "不对：") + "提示行'" + line + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "why-aim-stamina", Name = "半掩体后：行动点补满、体力 0；鼠标停在瞄准按钮上",
                Look = "提示行写'体力不足：瞄准需要体力 N，还差 N 点。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _whyHand < 0) return Fail("上一步没摆成");
                    b.Player.AP = b.Cfg.ActionPoints;
                    b.Player.Stamina = 0;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string line = BattleView.DevHoverBar("nr_icon_aim");
                    bool ok = !BattleView.DevBarUsable("nr_icon_aim") && line.StartsWith("瞄准（") && line.Contains("体力不足");
                    return (ok ? "对：" : "不对：") + "提示行'" + line + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "why-move-ap", Name = "半掩体后：体力补满、行动点 0；鼠标停在移动按钮上",
                Look = "移动按钮压暗；提示行写'行动点不足：移动需要 N 行动点。'，写在移动的讲解下一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.Stamina = b.StaminaCap;
                    b.Player.AP = 0;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string line = BattleView.DevHoverBar("nr_icon_move");
                    bool ok = !BattleView.DevBarUsable("nr_icon_move") && line.StartsWith("移动（") && line.Contains("行动点不足");
                    return (ok ? "对：" : "不对：") + "提示行'" + line + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "why-others", Name = "半掩体后：行动点补满；依次停在离开、撤销、攻击按钮上",
                Look = "离开：没走到入口时压暗、写'无法离开：……'；撤销：没有刚走完的移动时压暗、写'无法撤销：……'；攻击：视线里没有敌人时压暗、写'视线内没有可攻击的敌人。'；亮着的都不写原因",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    var sb = new System.Text.StringBuilder();
                    bool ok = true;
                    string[] icons = { "nr_icon_leave", "nr_icon_undo", "nr_icon_fire" };
                    string[] heads = { "无法离开", "无法撤销", "视线内没有" };
                    for (int i = 0; i < icons.Length; i++)
                    {
                        string line = BattleView.DevHoverBar(icons[i]);
                        bool usable = BattleView.DevBarUsable(icons[i]);
                        bool hasWhy = line.Contains(heads[i]);
                        if (usable == hasWhy) ok = false;
                        sb.Append(icons[i].Replace("nr_icon_", "")).Append(usable ? " 亮 " : " 暗 ").Append("'").Append(line.Length > 24 ? line.Substring(0, 24) + "…" : line).Append("'；");
                    }
                    return (ok ? "对：" : "不对：") + sb;
                }
            });

            _steps.Add(new Step
            {
                Slug = "why-restore", Name = "把另一只手放回去（开发，不截图）", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _whyOtherHand < 0) return true;
                    b.Player.Hands[_whyOtherHand] = _whyOther;
                    _whyOtherHand = -1;
                    BattleView.DevRedraw();
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "travel-log", Name = "房间之间：回到路线图，进路线上第一间能进的房",
                Look = "战斗右栏记录最后两行：'路途：饱食 -150，水分 -200。'、'进入房间：体力 +3，饱食 -30，水分 -30。'（走路那一笔在前、单独一句；数照规则实际扣的）；休整房则右栏记录一句里先写路途再写回体力",
                LogTail = 2,
                Stage = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    if (s == null) return Fail("还没出门");
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "route";
                    if (!RunSession.DevStage("route", 0)) return Fail("摆不出路线图");

                    _tlNeedsMade = s.Needs == null;
                    if (_tlNeedsMade) RunSession.DevStartNeeds();
                    if (s.Needs == null) return Fail("开不出饱食水分，写不出路途");
                    s.Stamina = 0;
                    for (int id = 0; id < 12; id++) if (RunSession.DevEnterNode(id)) break;
                    Battle b = RunSession.Current;
                    _note = b != null ? "进了战斗房，饱食 " + s.Needs.Fed + "、水分 " + s.Needs.Water : "进了休整房或没进成：" + RunSession.DevNote;
                    return true;
                },
                Check = () =>
                {
                    NightRun.Rules.Loadout s = RunSession.DevState;
                    Battle b = RunSession.Current;
                    RulesConfig c = b != null ? b.Cfg : new RulesConfig();
                    string want = Loc.T("nightrun.run.enter_travel", s != null && s.Needs != null ? s.Needs.RoomFed(c) : c.FedPerRoom, c.WaterPerRoom);
                    List<string> tail = BattleView.DevLogTail(2);
                    bool inBattle = b != null && tail.Count == 2 && tail[0] == want && tail[1].Contains(Loc.T("nightrun.skill.log_room_regain_plain", 0).Substring(0, 3));
                    bool inRest = b == null && RunSession.DevNote.StartsWith(want);
                    return (inBattle || inRest ? "对：" : "不对：") + "要的路途句'" + want + "'；战斗记录末两行'" + string.Join(" / ", tail.ToArray()) + "'；右栏记录'" + RunSession.DevNote + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "travel-log-end", Name = "丢下房间（开发，不截图）", Shot = false,
                Stage = () => { RunSession.DevAbandonRoom(); _roomOk = false; if (_tlNeedsMade) { RunSession.DevClearNeeds(); _tlNeedsMade = false; } return true; }
            });
        }

        private static bool _tlNeedsMade;
    }
}

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static Pos _fxCell;
        private static Vector2 _fxView, _fxDrag;


        private static void AddZoomDragStep()
        {
            ExpEnter(BigRoomSlug, "缩放中拖动");
            _steps.Add(new Step
            {
                Slug = "fix-zoom-drag", Name = "大房间：鼠标指着房间正中那一格开始放大，缩放进行中往右下拖 (60,30)（开发：和中键拖同一套记账）",
                Look = "放大停下了；正中那一格的中心在缩放开始时鼠标那一点往右下 60、30 的地方（核对里量）；画面没有黑边",

                Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !BattleView.Zoomable) return Fail("测试大房间不缩放：房间不够大，测试要改");
                    BattleView.DevReset();

                    _fxCell = new Pos(b.Grid.W / 2, b.Grid.H / 2);
                    BattleView.DevPanOn(_fxCell);
                    _fxView = BattleView.DevCellView(_fxCell);
                    _fxDrag = new Vector2(60f, 30f);
                    string z = BattleView.DevZoomSmooth(_fxView, 1.3f);
                    if (!BattleView.DevZoomAnimating) return Fail("没开始缩放：" + z);
                    _note = z + "；" + BattleView.DevZoomDrag(_fxDrag.x, _fxDrag.y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Vector2 now = BattleView.DevCellView(_fxCell), want = _fxView + _fxDrag;
                    bool done = !BattleView.DevZoomAnimating;
                    bool ok = done && Mathf.Abs(now.x - want.x) <= 2f && Mathf.Abs(now.y - want.y) <= 2f;
                    return (ok ? "对：" : "不对：") + (done ? "缩放停下了" : "还在缩放") + "，" + _fxCell + " 的中心在 (" + Mathf.Round(now.x) + "," + Mathf.Round(now.y) + ")，要 ("
                        + Mathf.Round(want.x) + "," + Mathf.Round(want.y) + ")（到平移的边会偏）；" + BattleView.DevZoomNote();
                }
            });
        }
    }
}
#endif
