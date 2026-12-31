#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using NightRunShared;


namespace NightRun
{











    internal static partial class DevInspect
    {
        private static Unit _caA, _caB;

        private static LayoutEntry CartelRoom(string slug) { return LayoutCatalog.BySlug(slug); }

        private static string CaState() { return BattleView.DevCartelState(); }

        private static bool CaLog(string part) { return BattleView.DevLogHas(part); }

        private static string CaLogTail() { return "记录末尾 [" + string.Join(" / ", BattleView.DevLogTail(5).ToArray()) + "]"; }







        private static void CaChargeMenuPick()
        {
            SkCheck("cartel-charge-menu-pick", "看板 341：卷帘门开着，点门右边 (8,3) 没发现你的士兵、菜单选'攻击'：先停下等选落脚格，再点他身旁离你最远的一格才冲到那一格（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) { _why = "房间没准备好"; return null; }
                if (_caA == null) { _why = "房里没有卡特尔士兵"; return null; }
                if (_caA.Down) { _caA.Down = false; _caA.Body = BodyState.Up; _caA.Hp = _caA.MaxHp; }
                if (!b.Doors.Where(d => d.Shutter).All(d => d.Open)) { _why = "卷帘门没开（上一步没按成）"; return null; }
                BattleView.DevReset();
                b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                b.Player.AP = b.Cfg.ActionPoints;
                b.Player.ChargeUsed = false; b.Player.Stamina = b.Cfg.StaminaMax;
                _caA.Pos = new Pos(8, 3);
                _caA.Facing = Dir.Right;
                _caA.Patrol = null;
                _caA.Mood = Mood.Unaware;
                Teleport(b, new Pos(5, 3));
                BattleView.DevSelectHand(0);
                BattleView.DevRedraw();
                Pos far;
                SkFarLanding(b, 0, _caA, out far);
                string w0;
                if (!b.CanApply(BattleAction.Charge(0, _caA.Id, far), out w0)) { _why = "士兵身旁没有冲得到的格子：" + w0; return null; }
                int hp = _caA.Hp, ap = b.Player.AP;
                Pos from = b.Player.Pos;
                BattleView.DevClick(8, 3, false);
                if (!BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_attack"))) { BattleView.DevReset(); return "不对：菜单里没有'攻击'：" + BattleView.DevMenuLabels(); }
                BattleView.DevSettle();
                BattleView.DevRedraw();
                bool stayed = b.Player.Pos == from && b.Player.AP == ap && _caA.Hp == hp;
                bool held = BattleView.DevPendTargetId == _caA.Id;
                string hint = BattleView.DevHintLine ?? "";
                BattleView.DevClick(far.X, far.Y, false);
                BattleView.DevSettle();
                BattleView.DevRedraw();
                bool landed = b.Player.Pos == far && b.Player.AP == ap - b.Cfg.CostCharge;
                bool ok = stayed && held && landed;
                string res = (ok ? "对" : "不对") + "：选'攻击'后你在 " + (stayed ? "原地" : "别处") + "（预期原地，没扣行动点、没打到他），士兵是选着的 " + held + "（预期是）；提示行 '" + hint + "'；"
                    + "挑的落脚格 " + far + "，站到 " + b.Player.Pos + "，行动点 " + ap + "→" + b.Player.AP + "；" + CaLogTail();

                BattleView.DevReset();
                _caA.Hp = Math.Max(hp, _caA.Hp);
                _caA.Down = false;
                _caA.Mood = Mood.Unaware;
                return res;
            });
        }





        private static void CaChargeThroughShutter()
        {
            SkCheck("cartel-charge-shutter", "看板 278：卷帘门开着，门右边 (8,3) 的士兵没发现你、背对你；你拿铅管站在 (5,3)：冲锋按钮亮、能选他、冲过门打到他（不截图）", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) { _why = "房间没准备好"; return null; }
                if (_caA == null || _caA.Down) { _why = "房里没有站着的卡特尔士兵"; return null; }
                if (!b.Doors.Where(d => d.Shutter).All(d => d.Open)) { _why = "卷帘门没开（上一步没按成）"; return null; }
                BattleView.DevReset();
                b.Player.Hands[0] = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, b.Cfg));
                if (b.Player.Hands[1] != null && b.Player.Hands[1].Weapon != null) b.Player.Hands[1].Weapon.TwoHanded = false;
                b.Player.AP = b.Cfg.ActionPoints;
                b.Player.ChargeUsed = false; b.Player.Stamina = b.Cfg.StaminaMax;
                _caA.Pos = new Pos(8, 3);
                _caA.Facing = Dir.Right;
                _caA.Patrol = null;
                _caA.Mood = Mood.Unaware;
                Teleport(b, new Pos(5, 3));
                BattleView.DevSelectHand(0);
                BattleView.DevRedraw();
                bool usable = BattleView.DevChargeUsable;
                string why = BattleView.DevChargeWhy;
                bool picked = BattleView.DevPickSkill("charge");
                int n = BattleView.DevChargePickable;
                int hp = _caA.Hp;

                int hitMin = b.Cfg.HitMin;
                b.Cfg.HitMin = 100;
                BattleView.DevClick(8, 3, false);
                BattleView.DevClick(8, 3, false);
                BattleView.DevSettle();
                b.Cfg.HitMin = hitMin;
                BattleView.DevRedraw();
                bool hit = _caA.Hp < hp || _caA.Down;
                bool moved = b.Grid.Adjacent(b.Player.Pos, _caA.Pos);
                bool ok = usable && why == null && picked && n >= 1 && hit && moved && _caA.Attitude == Attitude.Territorial;
                BattleView.DevReset();
                return (ok ? "对" : "不对") + "：士兵 " + _caA.Attitude + "/" + _caA.Mood + "；冲锋按钮" + (usable ? "亮" : "暗") + "（预期亮），原因 '" + (why ?? "") + "'；进入选人 " + picked + "，能冲 " + n + " 人（预期 ≥1）；"
                    + "冲完你在 " + b.Player.Pos + "，挨着他 " + moved + "，他生命 " + hp + "→" + _caA.Hp + "（预期少了）；" + CaLogTail();
            });
        }


        private static void CaChallenge(Battle b, Unit u)
        {
            u.Mood = Mood.Challenging;
            u.ChallengeLeft = 2;
            u.Intent = new Intent();
            u.Facing = DirUtil.Toward(u.Pos, b.Player.Pos, u.Facing);
        }


        private static void SneakLook(string slug, int soldiers, int shutters, string look)
        {
            LayoutEntry e = CartelRoom(slug);
            if (e == null) { MCheck(slug + "-missing", "潜行房 " + slug, () => "不对：目录里没有 " + slug); return; }
            PeekEnter(e, "看板 290 的简单潜行房");
            _steps.Add(new Step
            {
                Slug = slug + "-look", Name = "开局：" + e.Name, Look = look,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    _note = CaState();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int n = b.Units.Count(u => !u.IsAlly && u.Def.IsCartel && !Battle.IsGrunt(u));
                    int sh =b.Doors.Count(d => d.Shutter), machines = Cartel.MachineCount(e.Layout);
                    bool unseen = b.Units.Where(u => !u.IsAlly).All(u => u.Mood == Mood.Unaware);
                    bool ok = n == soldiers && sh == shutters && b.Switches.Count == shutters && b.Machines.Count == machines && BattleView.DevMachinesDrawn == machines && unseen;
                    return (ok ? "对" : "不对") + "：士兵 " + n + "/" + soldiers + "，卷帘门 " + sh + "/" + shutters + "，开关 " + b.Switches.Count + "，机器 " + b.Machines.Count + "/" + machines
                        + "（画了 " + BattleView.DevMachinesDrawn + "），开局都没发现你 " + unseen + "；" + CaState();
                }
            });
        }

        private static void AddCartelSteps()
        {
            _room = "cartel";
            KeepAfterLeave = false;
            string L(string zh) { return Loc.T(zh); }


            MCheck("cartel-fewer-off", "这一组照布局人数测：普通难度普通房少几个人临时设成 0（看板 292 的减人在 difficulty 组测）", () =>
            {
                _caFewerHold = RunSession.DevCfg.NormalRoomFewer;
                RunSession.DevCfg.NormalRoomFewer = 0;
                return "对：NormalRoomFewer " + _caFewerHold + " → 0";
            });


            MCheck("cartel-draw", "四个地点开放后每晚抽三个：第 1–7 天抽到哪几个（只记，不判）", () =>
            {
                var open = new List<string> { Sites.RatId, Sites.ScavId, Sites.DenId, Sites.CartelId };
                var parts = new List<string>();
                for (int day = 1; day <= 7; day++)
                    parts.Add("第 " + day + " 天 " + string.Join("、", Tonight.DrawSites(open, day, TargetBoard.BoardSlots).Select(Sites.NameOf).ToArray()));
                return "对：" + string.Join("；", parts.ToArray()) + "（今天第 " + (StoreStation.Instance != null ? StoreStation.Instance.dayCounter : -1) + " 天）";
            });
            _steps.Add(new Step
            {
                Slug = "cartel-board", Name = "目标板选卡特尔散货点（今晚无）",
                Look = "剖面图下层区有站'卡特尔散货点'（潜入、一个骷髅）；浮窗左边卡特尔的地点图，右边情报八行：人员'卡特尔士兵，多持刀棍'、威胁、战利品'化学用品、麻醉品，带有热度'、房间、戒备、今晚'无'、挑战、警报'被察觉后未脱身即离开房间，视同触发警报。'（红字，看板 245）；没有出框、压字",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    TargetBoard.DevTonight.Clear();
                    TargetBoard.DevTonight[Sites.CartelId] = TonightKind.None;
                    if (!RunSession.DevBoardSelect(Sites.CartelId)) return Fail("目标板上选不了卡特尔散货点");
                    return true;
                },
                Check = () =>
                {
                    List<string> t = TargetBoard.DevTexts;
                    bool card = t.Any(s => s.StartsWith("卡片 卡特尔散货点（选中）｜潜入｜骷髅 1"));
                    bool who = t.Contains("情报 人员｜" + L("nightrun.cartel.board_cartel_who"));
                    bool loot = t.Contains("情报 战利品｜" + L("nightrun.cartel.board_cartel_loot"));
                    bool noSug = !t.Any(s => s.StartsWith("情报 建议｜") || s.StartsWith("情报 Suggested｜"));
                    bool clear;
                    string screen = TargetBoard.DevScreen(out clear);
                    bool ok = card && who && loot && noSug && TargetBoard.DevFits && clear && TargetBoard.ById(Sites.CartelId).Open;
                    return (ok ? "对" : "不对") + "：卡 " + card + "，人员 " + who + "，战利品 " + loot + "，没有建议行 " + noSug + "；" + TargetBoard.DevLayout + "；" + screen;
                }
            });
            BoardShot(Sites.CartelId, TonightKind.Packed, "cartel-board-packed", "卡特尔散货点、货已装箱，指着'今晚'",
                "'今晚 … 货已装箱'（黄字）；说明写药品集中装在入口附近待运的箱子里、多 2 名守卫、里面几间的货少了，最后'起因：报纸上的“发现假冒医疗用品！”'");
            BoardShot(Sites.CartelId, TonightKind.Testing, "cartel-board-testing", "卡特尔散货点、守卫在试货，指着'今晚'",
                "'今晚 … 守卫在试货'；说明写察觉范围减少 1 格、不受疼痛影响、生命值各增加 30 点，最后'起因：报纸上的“奥克西莫成瘾情况日益严重”'");
            MCheck("cartel-board-armed", "卡特尔散货点、全副武装：说明写卡特尔士兵（不是小偷）", () =>
            {
                string tip = TargetBoard.TonightTip(TonightKind.Armed, Sites.CartelId, null, RunSession.Config) ?? "";
                bool ok = tip.Contains(L("nightrun.cartel.unit_cartel")) && !tip.Contains("小偷") && !tip.Contains("nightrun.");
                return (ok ? "对" : "不对") + "：'" + tip.Replace("\n", " / ") + "'";
            });


            _steps.Add(new Step
            {
                Slug = "cartel-route", Name = "出发去卡特尔散货点（今晚无）：路网图",
                Look = "路线图是卡特尔两张路网图里的一张（装卸区 / 熬药间）：三个入口、两个撤离点、核心在中间、右边或下边一条死胡同；站的卡片写潜行、核心·盗窃",
                Stage = () => GoWith(Sites.CartelId, TonightKind.None),
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null) return "不对：没有路线";
                    int machines = r.Nodes.Count(n => n.MachinePhases != null);
                    bool ok = r.SiteId == Sites.CartelId && r.Net && r.MapExitCount == 2 && r.Nodes.Count >= 9 && machines > 0;
                    return (ok ? "对" : "不对") + "：图 " + r.MapId + "，" + r.Nodes.Count + " 间房、撤离点 " + r.MapExitCount + " 个（加入口当的 " + (r.Exits.Count - r.MapExitCount) + " 个），抽了机器节奏的房 " + machines + " 间";
                }
            });
            MCheck("cartel-rooms", "整条路线每间房各进一次：人、机器、卷帘门、开关、还收几次", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null || r.SiteId != Sites.CartelId) return "不对：不在卡特尔的路线上";
                var bad = new List<string>();
                var rooms = new List<string>();
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Layout == null || n.Kind == RoomKind.Rest) continue;
                    Refill();
                    if (!RunSession.DevEnterAny(n.Id)) { bad.Add("#" + n.Id + " 进不去"); continue; }
                    Battle b = RunSession.Current;
                    BattleView.DevRedraw();
                    int soldiers = b.Units.Count(u => !u.IsAlly && u.Def.IsCartel);
                    int wrongId = b.Units.Count(u => !u.IsAlly && u.Def.IsCartel && (u.Identity != (b.LedgerRoom ? Identity.Target : Identity.Faction) || u.FactionId != Factions.BlackMarket));
                    int machines = Cartel.MachineCount(n.Layout), shutters = b.Doors.Count(d => d.Shutter);
                    string line = "#" + n.Id + " 士兵 " + soldiers + " 机器 " + b.Machines.Count + "/" + machines + "（原版图 " + BattleView.DevMachinesArt + "）卷帘门 " + shutters + " 开关 " + b.Switches.Count + " 还收 " + b.CartelGiftsLeft;
                    rooms.Add(line);
                    if (soldiers == 0 || wrongId > 0) bad.Add(line + "：人不对");
                    if (b.Machines.Count != machines || BattleView.DevMachinesDrawn != machines || BattleView.DevMachinesArt != machines) bad.Add(line + "：机器不对");
                    if (shutters > 0 && b.Switches.Count == 0 && !b.LedgerRoom) bad.Add(line + "：有卷帘门没开关");
                    if (b.CartelGiftsLeft != b.Cfg.CartelGiftsPerTrip) bad.Add(line + "：还收几次不对");
                    RunSession.DevAbandonRoom();
                }
                return (bad.Count == 0 ? "对" : "不对") + "：" + string.Join("；", rooms.ToArray()) + (bad.Count > 0 ? "；错 " + string.Join("；", bad.ToArray()) : "");
            });
            MCheck("cartel-fx-none", "今晚无：每间房人数、枪数照布局", () => EffectCheck(Sites.CartelId, TonightKind.None));
            MCheck("cartel-fx-packed", "货已装箱：入口旁那间多 2 个守卫、货搬过去", () => EffectCheck(Sites.CartelId, TonightKind.Packed));
            MCheck("cartel-fx-armed", "全副武装：拿刀棍的卡特尔士兵换成拿枪的", () => EffectCheck(Sites.CartelId, TonightKind.Armed));
            MCheck("cartel-fx-testing", "守卫在试货：察觉范围少 1 格、不吃痛、多 30 点生命", () =>
            {
                if (!GoWith(Sites.CartelId, TonightKind.Testing)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                RouteNode n = r.Nodes.FirstOrDefault(x => x.Layout != null && x.Kind != RoomKind.Rest && Tonight.Count(x.Layout, "cq") > 0);
                if (n == null || !RunSession.DevEnterAny(n.Id)) return "不对：进不了有士兵的房";
                Battle b = RunSession.Current;
                Unit u = b.Units.First(x => !x.IsAlly && x.Def.IsCartel);
                Unit plain = Enemies.CartelMelee(999, u.Pos, b.Cfg);
                bool ok = !u.FeelsPain && u.MaxHp == plain.MaxHp + b.Cfg.TonightHighHp && u.VisionCells == Math.Max(1, plain.VisionCells - b.Cfg.TonightHighVisionLoss);
                string s = "#" + n.Id + " " + u.Kind + "：不吃痛 " + !u.FeelsPain + "，生命 " + u.MaxHp + "（平时 " + plain.MaxHp + "），察觉 " + u.VisionCells + "（平时 " + plain.VisionCells + "）";
                RunSession.DevAbandonRoom();
                return (ok ? "对" : "不对") + "：" + s;
            });



            SneakLook("cartel-sneak-1", 3, 0,
                "一间敞开的屋子，没有隔墙：左边入口、右边出口在同一行；中间一台加热板（头上四格节奏），几格半掩体，左下角一只箱子；"
                + "三个卡特尔士兵：右上一个、右下一个（拿枪）、中下一个；右上的人朝右下的人画盯人的黄线（或中下的人盯右下的人）");
            SneakLook("cartel-sneak-2", 3, 1,
                "一间敞开的屋子：右上角一个小隔间（竖墙里一扇关着的卷帘门，琥珀灯），隔间里一只箱子；门左边一台加热板；入口左下地上一根开关立柱；"
                + "出口在右墙偏下；三个卡特尔士兵：左上一个、隔间下面一个、右下一个，盯人的黄线连着隔间下面那个人");


            LayoutEntry sw = CartelRoom("dev-cartel-switch");
            if (sw == null) MCheck("cartel-missing", "开发房", () => "不对：目录里没有 dev-cartel-switch");
            else PeekEnter(sw, "罩里的开关");
            _steps.Add(new Step
            {
                Slug = "cartel-scene", Name = "第 1 回合：你站到开关左边 (4,5)，指着开关 (5,5)",
                Look = "蒸发器 (3,2) 四周 4 格地上一层淡紫、外沿描一圈亮紫；蒸发器头上一排四格'亮亮暗暗'（第一格下面一道白线）；(6,3) 竖墙里关着的卷帘门（琥珀灯）；"
                    + "(5,5) 地上一根开关立柱（琥珀灯，脚下有影子，和机器差不多大，不压住你）；右边房里卡特尔士兵外面一圈蓝色描边；说明框'开关 / 开启卷帘门：1 行动点，需相邻。卷帘门升起时声响较大。'，下面没有警觉那一行（开关和卷帘门都在罩里，没人听得见）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    Teleport(b, new Pos(4, 5));
                    BattleView.DevHover(5, 5);
                    _note = CaState();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string hover = BattleView.DevHoverInfo ?? "";
                    bool scene = BattleView.DevMachinesArt == 1 && BattleView.DevHoodCells > 0 && BattleView.DevHoodEdges > 0 && BattleView.DevBeats.Contains("3,2:1100")
                        && b.Doors.Any(d => d.Shutter && !d.Open) && b.Switches.Count == 1 && BattleView.DevOutlined == "nightrun:cartel";
                    bool tip = hover.Contains("开启卷帘门") && !hover.Contains("警觉");
                    return (scene && tip ? "对" : "不对") + "：" + CaState() + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-hood-press", Name = "点开关：罩里按，卷帘门升起，没人听见", LogTail = 4,
                Look = "卷帘门换成开着的图（绿灯、门洞露出地面）；开关换成按过的图（绿灯）；记录'按下开关：卷帘门升起。'，没有声波圈、没有'升门声：警觉'那一句",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(5, 5, false);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool open = b.Doors.Where(d => d.Shutter).All(d => d.Open) && b.SwitchOn(b.Switches[0]);
                    bool log = CaLog(L("nightrun.cartel.log_shutter_raised")) && !CaLog("升门声");
                    return (open && log && b.Player.AP == b.Cfg.ActionPoints - b.Cfg.ShutterSwitchCost * b.Cfg.CostOther ? "对" : "不对") + "：门开 " + open + "，行动点 " + b.Player.AP + "，条 " + b.AlertLevel + "；" + CaLogTail();
                }
            });


            LayoutEntry sh = CartelRoom("dev-cartel-shutter");
            if (sh != null) PeekEnter(sh, "卷帘门和开关");
            _steps.Add(new Step
            {
                Slug = "cartel-switch-preview", Name = "你在开关右边 (2,5)，士兵挪到 (3,3) 背对你；指着开关 (1,5)",
                Look = "说明框'开关 / 开启卷帘门……'，下面黄字'警觉 +4~8：升门声被未察觉你的人听见'（数照配置）；警觉条上一段空心斜线格",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _caA = b.Units.FirstOrDefault(u => !u.IsAlly && u.Def.IsCartel);
                    if (_caA == null) return Fail("房里没有卡特尔士兵");
                    BattleView.DevReset();
                    _caA.Pos = new Pos(3, 3);
                    _caA.Facing = Dir.Up;
                    _caA.Patrol = null;
                    Teleport(b, new Pos(2, 5));
                    BattleView.DevHover(1, 5);
                    return true;
                },
                Check = () =>
                {
                    string hover = BattleView.DevHoverInfo ?? "";
                    return (hover.Contains("开启卷帘门") && hover.Contains("升门声") ? "对" : "不对") + "：说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-switch-press", Name = "点开关：门升起，升门声涨条", LogTail = 4,
                Look = "卷帘门开着、开关绿灯；你身边 1 格一小圈、卷帘门 (6,3) 四周 4 格一大圈灰白声波（看板 261）；记录'按下开关：卷帘门升起。''升门声：警觉 +N（M/20）。'；士兵没有翻脸",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevShutterSound = null;
                    BattleView.DevClick(1, 5, false);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = b.Doors.Where(d => d.Shutter).All(d => d.Open) && CaLog(L("nightrun.cartel.log_shutter_raised")) && CaLog("升门声") && _caA.Mood != Mood.Hostile
                        && BattleView.DevShutterSound == "按钮，升门";
                    return (ok ? "对" : "不对") + "：" + CaState() + "，士兵 " + _caA.Mood + "，条 " + b.AlertLevel + "，音效 " + (BattleView.DevShutterSound ?? "没播") + "；" + CaLogTail();
                }
            });
            CaChargeThroughShutter();
            CaChargeMenuPick();
            if (sh != null) PeekEnter(sh, "撬卷帘门");
            _steps.Add(new Step
            {
                Slug = "cartel-pry-hover", Name = "带着撬棍站到卷帘门左边 (5,3)，士兵挪到门右边 (8,3) 背对你；指着卷帘门 (6,3)",
                Look = "说明框'卷帘门 / 已关闭：按下开关即可开启。'、'撬棍：2 行动点，撬开几率 50%，有噪音'、黄字'警觉 +4~8：撬锁声被未察觉你的人听见'；没有'线缆'那一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _caA = b.Units.FirstOrDefault(u => !u.IsAlly && u.Def.IsCartel);
                    if (_caA == null) return Fail("房里没有卡特尔士兵");
                    BattleView.DevReset();
                    b.HasCrowbar = true;
                    b.HasWire = true;
                    _caA.Pos = new Pos(8, 3);
                    _caA.Facing = Dir.Right;
                    _caA.Patrol = null;
                    Teleport(b, new Pos(5, 3));
                    BattleView.DevHover(6, 3);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string hover = BattleView.DevHoverInfo ?? "";
                    bool ok = hover.Contains("撬开几率 " + (b != null ? b.ShutterPryChance : 50) + "%") && hover.Contains("撬锁声") && !hover.Contains("线缆");
                    return (ok ? "对" : "不对") + "：说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-pry-menu", Name = "点卷帘门：小菜单",
                Look = "卷帘门旁一个小菜单，标题'卷帘门'，只有'撬棍'一项（和取消），没有'线缆'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(6, 3, false);
                    return true;
                },
                Check = () =>
                {
                    string labels = BattleView.DevMenuLabels();
                    return (BattleView.DevMenuOpen && labels.Contains(L("nightrun.battle.tool_crowbar")) && !labels.Contains(L("nightrun.battle.tool_wire")) ? "对" : "不对") + "：菜单 [" + labels + "]";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-pry", Name = "点'撬棍'：撬一下（2 行动点，开不开看运气）", LogTail = 4,
                Look = "记录'撬棍撬开卷帘门，发出噪音。'或'未能撬开卷帘门，发出噪音。'，接着'撬锁：警觉 +N'；你四周一圈灰白声波；撬开了门换开着的图",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.DevMenuPick(L("nightrun.battle.tool_crowbar"))) return Fail("菜单里点不到撬棍：" + BattleView.DevMenuLabels());
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool log = CaLog(L("nightrun.cartel.log_shutter_pried")) || CaLog(L("nightrun.cartel.log_shutter_pry_failed"));
                    bool ap = b.Player.AP == b.Cfg.ActionPoints - b.Cfg.ShutterPryCost * b.Cfg.CostOther;
                    return (log && ap && CaLog("撬锁：警觉") ? "对" : "不对") + "：行动点 " + b.Player.AP + "，" + CaState() + "；" + CaLogTail();
                }
            });


            if (sh != null) PeekEnter(sh, "砸卷帘门");
            _steps.Add(new Step
            {
                Slug = "cartel-bash-hover", Name = "没带撬棍、空手，站到卷帘门左边 (5,3)；指着卷帘门 (6,3)",
                Look = "说明框'卷帘门 / 已关闭…'、'耐久：200/200'、'每次扣除 30 耐久。'、'撬棍：…'、红字'未携带撬棍。'；字不出框、不压住别的",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _caA = b.Units.FirstOrDefault(u => !u.IsAlly && u.Def.IsCartel);
                    if (_caA == null) return Fail("房里没有卡特尔士兵");
                    BattleView.DevReset();
                    b.HasCrowbar = false;
                    b.Player.Hands[0] = null;
                    b.Player.Hands[1] = null;
                    _caA.Pos = new Pos(8, 3);
                    _caA.Facing = Dir.Right;
                    _caA.Patrol = null;
                    Teleport(b, new Pos(5, 3));
                    BattleView.DevRedraw();
                    BattleView.DevHover(6, 3);
                    return true;
                },
                Check = () =>
                {
                    string hover = BattleView.DevHoverInfo ?? "";
                    return (hover.Contains("200/200") && hover.Contains("扣除 30 耐久") ? "对" : "不对") + "：说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-bash-menu", Name = "点卷帘门：小菜单",
                Look = "小菜单标题'卷帘门'，只有'砸门'和取消（没带撬棍、手上没枪）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevShutterHits = 0;
                    BattleView.DevClick(6, 3, false);
                    return true;
                },
                Check = () =>
                {
                    string labels = BattleView.DevMenuLabels();
                    bool ok = BattleView.DevMenuOpen && labels.Contains(L("nightrun.cartel.menu_bash")) && !labels.Contains(L("nightrun.battle.tool_crowbar")) && !labels.Contains(L("nightrun.cartel.menu_shoot"));
                    return (ok ? "对" : "不对") + "：菜单 [" + labels + "]";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-bash", Name = "点'砸门'：扣 30 耐久", LogTail = 4,
                Look = "记录'…击中卷帘门，扣除 30 耐久。'；你四周灰白声波；门还关着",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.DevMenuPick(L("nightrun.cartel.menu_bash"))) return Fail("菜单里点不到砸门：" + BattleView.DevMenuLabels());
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Door d = b.Doors.First(x => x.Pos == new Pos(6, 3));
                    return (BattleView.DevShutterHits == 1 && d.Damage == 30 && !d.Open && CaLog("扣除 30 耐久") ? "对" : "不对") + "：门已扣 " + d.Damage + "，行动点 " + b.Player.AP + "；" + CaLogTail();
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-bash-break", Name = "焊死、只剩 5 耐久，再砸一下：打坏", LogTail = 4, Shot = false,
                Look = "门换开着的图；记录'卷帘门已被打坏，敞开。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Door d = b.Doors.First(x => x.Pos == new Pos(6, 3));
                    d.Welded = true;
                    d.Damage = b.ShutterHpMax - 5;
                    b.DevDownAllEnemies();
                    BattleView.DevPumpShown();
                    BattleView.DevReset();
                    BattleView.DevShutterSound = null;
                    BattleView.DevShutterHits = 0;
                    BattleView.DevClick(6, 3, false);
                    if (!BattleView.DevMenuPick(L("nightrun.cartel.menu_bash"))) return Fail("菜单里点不到砸门：" + BattleView.DevMenuLabels());
                    return true;
                },

                Until = new Till { What = "动画播完", Ok = () => !BattleView.DevPlaying },
            });
            _steps.Add(new Step
            {
                Slug = "cartel-bash-broken", Name = "打坏以后", LogTail = 4,
                Look = "门换开着的图；记录'卷帘门已被打坏，敞开。'", Stage = () => true,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Door d = b.Doors.First(x => x.Pos == new Pos(6, 3));
                    bool ok = d.Open && d.Pried && CaLog(L("nightrun.cartel.log_shutter_broken")) && BattleView.DevShutterHits == 1 && (BattleView.DevShutterSound ?? "").Contains("升门");
                    return (ok ? "对" : "不对") + "：门开 " + d.Open + "，打中声 " + BattleView.DevShutterHits + "，音效 " + (BattleView.DevShutterSound ?? "没播") + "；" + CaLogTail();
                }
            });
            if (sh != null) PeekEnter(sh, "朝卷帘门开枪");
            _steps.Add(new Step
            {
                Slug = "cartel-shoot", Name = "两只手都放一把手枪，点卷帘门，选'射击'", LogTail = 4,
                Look = "菜单有'砸门''射击'；点完记录'…击中卷帘门，扣除 N 耐久。'，不报错",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    b.HasCrowbar = false;
                    b.Player.Hands[0] = HeldItem.Of(Weapons.Gun("pistol", 10, 30, 45, 35, 42, 50, b.Cfg));
                    b.Player.Hands[1] = HeldItem.Of(Weapons.Gun("pistol", 10, 30, 45, 35, 42, 50, b.Cfg));
                    foreach (HeldItem gun in b.Player.Hands) NoJam(gun);
                    Teleport(b, new Pos(5, 3));
                    BattleView.DevRedraw();
                    BattleView.DevClick(6, 3, false);
                    if (!BattleView.DevMenuPick(L("nightrun.cartel.menu_shoot"))) return Fail("菜单里点不到射击：" + BattleView.DevMenuLabels());
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Door d = b.Doors.First(x => x.Pos == new Pos(6, 3));
                    return (d.Damage > 0 && CaLog("击中卷帘门") ? "对" : "不对") + "：门已扣 " + d.Damage + "，行动点 " + b.Player.AP + "；" + CaLogTail();
                }
            });


            LayoutEntry hood = CartelRoom("dev-cartel-hood");
            if (hood != null) PeekEnter(hood, "收买");
            _steps.Add(new Step
            {
                Slug = "cartel-gift-hover", Name = "左上的士兵 (5,1) 喝问你（你在 (4,1)）；指着他",
                Look = "说明框写卡特尔士兵、'派系成员：打伤或打死将降低其派系声望'、'只收纯度不低于 70% 的化学制品，本趟还会收 2 次'、红字'正在喝问，剩余 2 回合'；他外面一圈蓝色描边",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _caA = At(b, 5, 1); _caB = At(b, 8, 4);
                    if (_caA == null || _caB == null) return Fail("(5,1)(8,4) 上少了人");
                    BattleView.DevReset();
                    Teleport(b, new Pos(4, 1));
                    CaChallenge(b, _caA);
                    b.Player.Items[(int)ItemKind.DreamDust] = 3;
                    b.Player.Items[(int)ItemKind.BasicBandage] = Math.Max(1, b.Player.Items[(int)ItemKind.BasicBandage]);
                    BattleView.DevRedraw();
                    BattleView.DevHover(5, 1);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string hover = BattleView.DevHoverInfo ?? "";
                    bool ok = b != null && b.CartelGiftsLeft == 2 && hover.Contains("本趟还会收 2 次") && hover.Contains("70%");
                    return (ok ? "对" : "不对") + "：还收 " + (b != null ? b.CartelGiftsLeft : -9) + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-gift-refuse", Name = "点他选'给予'，先给纯度 69% 的梦尘、再给一卷绷带：都不收",
                Look = "提示行'纯度不足：对方只收纯度不低于 70% 的。'（不写这一件的纯度）被后一句'对方只收化学制品。'换掉；他还在喝问，没收东西",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevClick(5, 1, false);
                    if (!BattleView.DevMenuPick(L("nightrun.battle.menu_give"))) return Fail("菜单里没有给予：" + BattleView.DevMenuLabels());
                    _note = "选了给予后提示 '" + BattleView.DevHint + "'";
                    bool g1 = BattleView.GiveChem(ItemKind.DreamDust, 69);
                    _note += "；69% 给出去 " + g1 + "，提示 '" + BattleView.DevHint + "'";
                    bool g2 = BattleView.GiveChem(ItemKind.BasicBandage, 0);
                    _note += "；绷带给出去 " + g2;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = _note.Contains("化学制品") && _note.Contains("纯度不足") && !_note.Contains("69%，") && _note.Contains("69% 给出去 False") && _note.Contains("绷带给出去 False")
                        && BattleView.DevHint.Contains("只收化学制品") && b.CartelGiftsLeft == 2 && _caA.Mood == Mood.Challenging;
                    return (ok ? "对" : "不对") + "：" + _note + "；现在提示 '" + BattleView.DevHint + "'";
                }
            });
            MCheck("cartel-gift-ok", "给纯度 70% 的梦尘：收下，放行他，还收 1 次", () =>
            {
                Battle b = Cur();
                if (b == null || !Ready(b)) return "不对：" + _why;
                bool g = BattleView.GiveChem(ItemKind.DreamDust, 70);
                BattleView.DevSettle();
                bool ok = g && b.CartelGiftsLeft == 1 && _caA.Mood == Mood.Pacified && b.CartelGiftsGiven == 1;
                return (ok ? "对" : "不对") + "：给出去 " + g + "，还收 " + b.CartelGiftsLeft + "，他 " + _caA.Mood + "，梦尘剩 " + b.Player.Items[(int)ItemKind.DreamDust] + "；" + CaLogTail();
            });
            _steps.Add(new Step
            {
                Slug = "cartel-gift-second", Name = "右下的士兵 (8,4) 喝问你（你在 (7,4)），指着他；给 70% 的：收满",
                Look = "截图时已经给过：他放行（头上放行图标）；记录'本趟卡特尔不再收受物品。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    Teleport(b, new Pos(7, 4));
                    CaChallenge(b, _caB);
                    BattleView.DevRedraw();
                    BattleView.DevHover(8, 4);
                    _note = "给之前说明框 '" + (BattleView.DevHoverInfo ?? "").Replace("\n", " / ") + "'";
                    BattleView.DevClick(8, 4, false);
                    if (!BattleView.DevMenuPick(L("nightrun.battle.menu_give"))) return Fail("菜单里没有给予：" + BattleView.DevMenuLabels());
                    bool g = BattleView.GiveChem(ItemKind.DreamDust, 75);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    _note += "；75% 给出去 " + g;
                    return true;
                },
                LogTail = 4,
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    bool ok = _note.Contains("本趟还会收 1 次") && _note.Contains("给出去 True") && b.CartelGiftsLeft == 0 && CaLog(L("nightrun.cartel.log_gift_limit"));
                    return (ok ? "对" : "不对") + "：" + _note + "；还收 " + b.CartelGiftsLeft + "；" + CaLogTail();
                }
            });
            _steps.Add(new Step
            {
                Slug = "cartel-gift-full", Name = "收满以后：左上的士兵又喝问你（开发摆的），指着他，再点他",
                Look = "说明框红字'本趟不再收受物品：只能离开'；点他出的小菜单只有'攻击'（没有'给予'）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    Teleport(b, new Pos(4, 1));
                    CaChallenge(b, _caA);
                    BattleView.DevRedraw();
                    BattleView.DevHover(5, 1);
                    _note = "说明框 '" + (BattleView.DevHoverInfo ?? "").Replace("\n", " / ") + "'";
                    BattleView.DevClick(5, 1, false);
                    _note += "；菜单 [" + BattleView.DevMenuLabels() + "]";
                    return true;
                },
                Check = () =>
                {
                    bool ok = _note.Contains("只能离开") && _note.Contains("菜单 [") && !_note.Contains(L("nightrun.battle.menu_give") + "、") && !_note.EndsWith(L("nightrun.battle.menu_give") + "]");
                    return (ok ? "对" : "不对") + "：" + _note;
                }
            });


            MCheck("cartel-gift-trip", "出发，进第一间有士兵的房，给一个人 70% 的梦尘，从入口出来；进下一间：还收 1 次", () =>
            {
                if (!GoWith(Sites.CartelId, TonightKind.None)) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                List<RouteNode> rooms = r.Nodes.Where(x => x.Layout != null && x.Kind != RoomKind.Rest && Tonight.Count(x.Layout, "cq") > 0).ToList();
                if (rooms.Count < 2) return "不对：有士兵的房不到两间";
                if (!RunSession.DevEnterAny(rooms[0].Id)) return "不对：进不了 #" + rooms[0].Id;
                Battle b = RunSession.Current;
                Unit u = b.Units.First(x => !x.IsAlly && x.Def.IsCartel);
                Pos spot = b.Player.Pos;
                for (int dx = -1; dx <= 1 && spot == b.Player.Pos; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var q = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                        if ((dx != 0 || dy != 0) && b.Grid.InBounds(q) && b.Grid.Walkable(q) && b.UnitAt(q) == null && !b.ClosedDoorAt(q)) { spot = q; break; }
                    }
                Ready(b);
                b.Player.Pos = spot;
                b.Player.Items[(int)ItemKind.DreamDust] = 2;
                CaChallenge(b, u);
                BattleView.DevRedraw();
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                if (!BattleView.DevMenuPick(L("nightrun.battle.menu_give"))) return "不对：菜单里没有给予 [" + BattleView.DevMenuLabels() + "]";
                bool g = BattleView.GiveChem(ItemKind.DreamDust, 80);
                BattleView.DevSettle();
                b.Player.Pos = b.Entry;
                Ready(b);
                string why;
                if (!b.CanApply(BattleAction.Leave(), out why)) return "不对：入口离开不了：" + why;
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                int gifts = CartelTrip.GiftsOf(r);
                if (!RunSession.DevEnterAny(rooms[1].Id)) return "不对：进不了 #" + rooms[1].Id;
                int left = RunSession.Current.CartelGiftsLeft;
                RunSession.DevAbandonRoom();
                return (g && gifts == 1 && left == 1 ? "对" : "不对") + "：#" + rooms[0].Id + " 给出去 " + g + "，出来后这一趟收了 " + gifts + " 次；进 #" + rooms[1].Id + " 还收 " + left + " 次";
            });


            _steps.Add(new Step
            {
                Slug = "cartel-exit", Name = "出发、站到撤离点前那间（开发：记成做完），点撤离点撤出来：结算窗口",
                Look = "撤离窗口照另三个地点的样子：左边卡特尔的地点图、完成房间、剩余生命；右边伤势；'返回店铺'",
                Stage = () =>
                {
                    if (!GoWith(Sites.CartelId, TonightKind.None)) return false;
                    Route r = RunSession.DevRoute;
                    if (r.Exits.Count == 0) return Fail("没有撤离点");
                    if (!RunSession.DevSetHere(r.Exits[0].Room)) return Fail("站不到 #" + r.Exits[0].Room);
                    if (!RunSession.DevExit(0)) return Fail("撤不出去");
                    return true;
                },
                Check = () => (RunSession.DevExitUsed == 0 && !RunSession.Active ? "对" : "不对") + "：从撤离点 " + RunSession.DevExitUsed + " 撤，这一趟结束 " + !RunSession.Active
            });
            MCheck("cartel-fewer-restore", "还原普通难度普通房少几个人（开头 cartel-fewer-off 关掉的）", () =>
            {
                RunSession.DevCfg.NormalRoomFewer = _caFewerHold;
                return "对：NormalRoomFewer 还原成 " + _caFewerHold;
            });
        }

        private static int _caFewerHold = -1;
    }
}


namespace NightRun
{










    internal static partial class DevInspect
    {
        private static int _crNode = -1, _crSoldier = -1, _crNext = -1;





        private static GameItem CrBottle(out string why)
        {
            why = "";
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
                foreach (GameSlotInventory slot in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                {
                    if (slot == null || slot.childItem != null) continue;
                    GameItem it = GameBridge.SpawnById("empty_beer_bottle");
                    if (it == null) { why = "空啤酒瓶生成不了"; return null; }
                    slot.TryAcceptAll(it);
                    if (slot.childItem != it) { it.Destroy(); why = "口袋不收"; continue; }
                    RunSession.DevRegisterCarried(new List<GameItem> { it });
                    ProbeLog.Line("[开发] 空啤酒瓶放进口袋");
                    return it;
                }
            return RunSession.DevFound("empty_beer_bottle", out why);
        }

        private static void AddCartelReportSteps()
        {
            _room = "cartelreport";
            KeepAfterLeave = false;
            string L(string key) { return Loc.T(key); }


            _steps.Add(new Step
            {
                Slug = "cr-junk-board", Name = "目标板：没带小垃圾时选中卡特尔，'未携带'多一行'小垃圾'",
                Look = "目标板右栏'未携带'一节里有一行'小垃圾'（选中的是卡特尔散货点）",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevDropJunk();
                    if (!TargetBoard.DevSelect(Sites.CartelId)) return Fail("选不中卡特尔散货点");
                    RunSession.DevShowBoard();
                    return true;
                },
                Check = () =>
                {
                    string junk = L("nightrun.term.item_junk");
                    bool Has(string s) { return Array.IndexOf((s ?? "").Split('｜'), junk) >= 0; }
                    string cartel0 = RunSession.DevMissing;
                    TargetBoard.DevSelect(Sites.RatId);
                    RunSession.DevShowBoard();
                    string rat = RunSession.DevMissing;
                    TargetBoard.DevSelect(Sites.CartelId);
                    string why;
                    GameItem bottle = CrBottle(out why);
                    RunSession.DevShowBoard();
                    string cartel1 = RunSession.DevMissing;
                    RunSession.DevDropJunk();
                    RunSession.DevShowBoard();
                    bool ok = Has(cartel0) && !Has(rat) && bottle != null && !Has(cartel1);
                    return (ok ? "对" : "不对") + "：没带、卡特尔'" + cartel0 + "'；没带、鼠患'" + rat + "'；带一个空瓶（" + (bottle != null ? "放上了" : why) + "）、卡特尔'" + cartel1 + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-route", Name = "出发去卡特尔散货点（今晚无）：路线图右栏",
                Look = "右栏记录顶上一行红字'被察觉后未脱身即离开房间，视同触发警报。'；房间卡片都没有'有防备'、没有红框",
                Stage = () =>
                {
                    _roomOk = false;
                    _crNode = _crSoldier = _crNext = -1;
                    if (!GoWith(Sites.CartelId, TonightKind.None)) return false;
                    _room = "route";
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    string line = RunSession.DevCartelAlarmLine() ?? "";
                    bool ok = r != null && r.SiteId == Sites.CartelId && !r.AlarmRaised && line == L("nightrun.cartel.report_rule") && RouteMap.DevWaryDrawn.Count == 0;
                    return (ok ? "对" : "不对") + "：右栏卡特尔那行'" + line + "'，有防备的卡片 " + RouteMap.DevWaryDrawn.Count + " 张";
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-junk-route", Name = "路线图右栏：没带小垃圾时多一行红字'未携带小垃圾。'，带上一个就没有",
                Look = "右栏记录顶上，卡特尔那行红字下面一行红字'未携带小垃圾。'",
                Stage = () =>
                {
                    RunSession.DevDropJunk();
                    _room = "route";
                    RunSession.DevShowRoute();
                    return true;
                },
                Check = () =>
                {
                    string l0 = RunSession.DevJunkLine();
                    string why;
                    GameItem bottle = CrBottle(out why);
                    string l1 = RunSession.DevJunkLine();
                    bool ok = l0 == L("nightrun.cartel.no_junk") && bottle != null && l1 == null;
                    return (ok ? "对" : "不对") + "：没带'" + (l0 ?? "（没有）") + "'；带一个空瓶（" + (bottle != null ? "放上了" : why) + "）后'" + (l1 ?? "（没有）") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-watching", Name = "卡特尔潜行房：一个士兵在出口旁喝问你，你走上出口",
                Look = "出口旁那个士兵头上除了喝问的红'!'，血条旁还有一个红色铃铛（不和'!'、血条叠住）；记录有'卡特尔士兵N察觉到你。此时离开将视同触发警报。'；"
                     + "地图上方警觉条那一组最右边红底字'离开会报信：1 人'（别人也看见了你时人数跟着多）；底栏'离开'按钮的框和图标是红的",
                LogTail = 4,
                Stage = () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null || r.SiteId != Sites.CartelId) return Fail("不在卡特尔的路线上");
                    RouteNode room = r.Nodes.FirstOrDefault(n => n.Layout != null && !n.Boss && n.Kind == RoomKind.Sneak)
                                  ?? r.Nodes.FirstOrDefault(n => n.Layout != null && !n.Boss && n.Kind == RoomKind.Fetch);
                    if (room == null) return Fail("路线上没有潜行房、取货房");
                    Refill();
                    if (!RunSession.DevEnterAny(room.Id)) return Fail("进不去 #" + room.Id);
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了却没有战斗");
                    _roomOk = true;
                    _room = "cartelreport";
                    _crNode = room.Id;
                    if (!b.CartelReport) return Fail("这间房 CartelReport 为假");
                    if (!b.HasExit) return Fail("这间房没有出口");
                    Unit soldier = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && u.Def.IsCartel);
                    if (soldier == null) return Fail("房里没有卡特尔士兵");
                    Pos e = b.Exit;

                    var near = new List<Pos>();
                    foreach (Pos p in new[] { new Pos(e.X - 1, e.Y), new Pos(e.X + 1, e.Y), new Pos(e.X, e.Y - 1), new Pos(e.X, e.Y + 1) })
                        if (b.Grid.InBounds(p) && Free(b, p)) near.Add(p);
                    if (near.Count == 0) return Fail("出口旁没有空格");
                    Pos a = near[0];
                    Pos? s = null;
                    for (int dy = -2; dy <= 2 && s == null; dy++)
                        for (int dx = -2; dx <= 2 && s == null; dx++)
                        {
                            var p = new Pos(e.X + dx, e.Y + dy);
                            if (p == e || p == a || !b.Grid.InBounds(p) || !Free(b, p)) continue;
                            if (Math.Max(Math.Abs(p.X - a.X), Math.Abs(p.Y - a.Y)) > 2) continue;
                            s = p;
                        }
                    if (s == null) return Fail("出口两格内找不到给士兵站的空格");
                    string why = b.DevPlaceUnit(b.Player, a) ?? b.DevPlaceUnit(soldier, s.Value);
                    if (why != null) return Fail("摆不了：" + why);
                    CaChallenge(b, soldier);
                    if (!Ready(b)) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevDo(BattleAction.Move(e))) return Fail("走不上出口 " + e);
                    BattleView.DevSettle();
                    if (b.Player.Pos != e) return Fail("没站到出口上（在 " + b.Player.Pos + "）");
                    if (!b.ObjectiveDone) b.DevCompleteObjective();
                    _crSoldier = soldier.Id;
                    BattleView.DevReset();
                    _note = "#" + room.Id + " " + room.Kind + "，" + Nm(soldier) + " 在 " + soldier.Pos + "，" + soldier.Mood;
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    Unit u = b.Find(_crSoldier);
                    List<Unit> rep = b.Reporters();
                    bool isRep = u != null && b.IsReporter(u);
                    string heads = u != null ? BattleView.DevHeadNames(u) : "";
                    bool bell = heads.Contains(L("nightrun.cartel.status_reporter"));
                    bool log = BattleView.DevLogHas(Loc.T("nightrun.cartel.log_watching", ""));
                    string alert = BattleView.DevAlertReporters ?? "";
                    bool alertOk = rep.Count > 0 && alert == Loc.T("nightrun.cartel.alert_reporters", rep.Count);
                    bool red = BattleView.DevLeaveRed;
                    string s = Nm(u) + " " + (u != null ? u.Mood.ToString() : "-") + "，IsReporter " + isRep + "，名单 " + rep.Count + " 人（" + string.Join("、", rep.Select(Nm).ToArray()) + "）"
                        + "；头顶状态[" + heads + "]；记录" + (log ? "有那句" : "没那句") + "；警觉条那块'" + alert + "'；离开按钮" + (red ? "红" : "不红");
                    return (isRep && bell && log && alertOk && red ? "对：" : "不对：") + s;
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-tip", Name = "指着察觉着你的士兵：说明框",
                Look = "他的说明框里多一行红字'此时离开房间，他会报信：视同触发警报。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_crSoldier) : null;
                    if (u == null) return Fail("找不到那个士兵");
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string tip = BattleView.DevHoverInfo ?? "";
                    bool ok = tip.Contains(L("nightrun.cartel.tip_reporter"));
                    return (ok ? "对" : "不对") + "：说明框'" + tip.Replace("\n", " / ") + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-leave1", Name = "第一次点'离开'：不走，提示行提醒",
                Look = "还在房间里；底栏'离开'按钮整块红底；提示行写'卡特尔士兵N仍察觉到你。离开后视同触发警报：之后的房间人数增加，且已有防备。再次点击离开。'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevPressBar("nr_icon_leave")) return Fail("底栏没有离开按钮");
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：第一下就离开了房间";
                    string hint = BattleView.DevHintLine ?? "";
                    string tail = Loc.T("nightrun.cartel.leave_armed_hint", "");
                    bool names = b.Reporters().All(u => hint.Contains(L("nightrun.cartel.unit_cartel") + u.Id));
                    bool ok = !b.IsOver && BattleView.DevLeaveArmed && BattleView.DevLeaveRed && hint.EndsWith(tail) && names;
                    return (ok ? "对" : "不对") + "：还在房间 " + !b.IsOver + "，等再点 " + BattleView.DevLeaveArmed + "，提示行'" + hint + "'";
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-leave2", Name = "再点一次'离开'：真离开，回路线图",
                Look = "回到路线图；右栏记录顶上那行红字换成'警报已触发：之后的房间人数增加。'（没有卡特尔那句了）；刚出来那间卡片'已完成'右边红字'已报信'；"
                     + "还没进过的清场、取货、潜行、核心房卡片描红框、骷髅右边红字'有防备'（难关房、休整房没有）；同一张卡上'警报''有防备'都在时并排不叠字",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (!BattleView.DevPressBar("nr_icon_leave")) return Fail("底栏没有离开按钮");
                    BattleView.DevSettle();
                    _roomOk = false;
                    _room = "route";
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    if (r == null) return "不对：没有路线";
                    RouteNode n = _crNode >= 0 && _crNode < r.Nodes.Count ? r.Nodes[_crNode] : null;
                    string line = RunSession.DevAlarmLine() ?? "", cline = RunSession.DevCartelAlarmLine();
                    var want = r.Nodes.Where(x => RouteMap.WaryTag(r, x) != null).Select(x => x.Id).OrderBy(x => x).ToList();
                    var drawn = RouteMap.DevWaryDrawn.OrderBy(x => x).ToList();
                    bool waryOk = want.Count > 0 && want.SequenceEqual(drawn) && drawn.All(id => Alarms.Eligible(r.Nodes[id]));
                    _crNext = want.Count > 0 ? want[0] : -1;
                    bool fit;
                    string fitNote = RouteMap.DevCardFit(out fit);
                    bool ok = RunSession.Current == null && r.AlarmRaised && n != null && n.CartelReported && RouteMap.DevReportDrawn.Contains(_crNode)
                        && line == L("nightrun.run.alarm_raised") && cline == null && waryOk && fit;
                    return (ok ? "对" : "不对") + "：" + (RunSession.Current == null ? "回到了路线图" : "还在房间里") + "，AlarmRaised=" + r.AlarmRaised
                        + "，#" + _crNode + " 已报信 " + (n != null && n.CartelReported) + "（画了 " + RouteMap.DevReportDrawn.Contains(_crNode) + "）"
                        + "；右栏'" + line + "'" + (cline != null ? "、还有卡特尔那行" : "")
                        + "；该标有防备 [" + string.Join(",", want.Select(x => x.ToString()).ToArray()) + "]，画了 [" + string.Join(",", drawn.Select(x => x.ToString()).ToArray()) + "]；" + fitNote;
                }
            });


            _steps.Add(new Step
            {
                Slug = "cr-next", Name = "进一间'有防备'的房",
                Look = "所有人一开局就是敌对；记录有'警报已触发过：此处的人已有防备。'；比布局多摆了人",
                LogTail = 4,
                Stage = () =>
                {
                    if (_crNext < 0) return Fail("上一步没有'有防备'的房间");
                    Refill();
                    if (!RunSession.DevEnterAny(_crNext)) return Fail("进不去 #" + _crNext);
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("进了却没有战斗");
                    _roomOk = true;
                    _room = "cartelreport";
                    BattleView.DevReset();
                    _note = "#" + _crNext + " 开局多摆 " + b.AlarmExtraPlaced + " 人";
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没进成";
                    bool log = BattleView.DevLogHas(L("nightrun.log.site_alerted"));
                    bool ok = b.SiteAlerted && log && b.AlarmExtraPlaced == b.Cfg.AlarmExtraPerRoom && !b.CartelReport;
                    return (ok ? "对" : "不对") + "：SiteAlerted " + b.SiteAlerted + "，多摆 " + b.AlarmExtraPlaced + "（要 " + b.Cfg.AlarmExtraPerRoom + "），记录" + (log ? "有那句" : "没那句")
                        + "，这间还算报信 " + b.CartelReport;
                }
            });
        }
    }
}



namespace NightRun
{













    internal static partial class DevInspect
    {
        private static int _lgPrizeWas = -1, _lgClearWas = -1, _lgCapWas = -1, _lgFrom, _lgAp, _lgDep;
        private static string _lgNote = "";
        private static GameItem _lgPill;
        private static RouteNode _lgNode;
        private static Unit _lgBoss;
        private static Dictionary<int, int> _lgPhase = new Dictionary<int, int>();
        private static Dictionary<int, string> _lgDoors = new Dictionary<int, string>();
        private static HashSet<int> _lgBusy = new HashSet<int>();
        private static Dictionary<int, Pos> _lgAlive = new Dictionary<int, Pos>();
        private static int _lgSpawned;
        private static bool _lgIntentFlip;


        private static string LgOpenPried(string v) { return v.Substring(0, 1) + (v.EndsWith("撬") ? "撬" : ""); }

        private static List<BattleEvent> LgSince(Battle b) { return b.Events.Skip(_lgFrom).ToList(); }

        private static string LgBeat(Battle b, Door d) { return new string(b.ShutterBeat(d, 4).Select(x => x ? '1' : '0').ToArray()); }

        private static HashSet<int> LgBusyDoors(Battle b) { return new HashSet<int>(b.Doors.Where(d => d.Shutter && (b.UnitAt(d.Pos) != null || b.BodyAt(d.Pos) != null)).Select(d => d.Id)); }


        private static Dictionary<int, string> LgDoorMap(Battle b)
        {
            var m = new Dictionary<int, string>();
            foreach (Door d in b.Doors) if (d.Shutter) m[d.Id] = (d.Open ? "开" : "关") + LgBeat(b, d) + (d.Pried ? "撬" : "");
            return m;
        }


        private static List<string> LgBeatMismatch(Battle b)
        {
            var bad = new List<string>();
            foreach (Door d in b.Doors.Where(x => x.Shutter))
            {
                string want = d.Pos.X + "," + d.Pos.Y + ":" + LgBeat(b, d);
                if (!BattleView.DevShutterBeats.Contains(want)) bad.Add(want);
            }
            return bad;
        }


        private static void LgEndTurn(Battle b)
        {
            if (b.Player.MaxHp < 2000) b.Player.MaxHp = 2000;
            b.Player.Pain = 0;
            Ready(b);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }

        private static string LgDoorsLine(Dictionary<int, string> m) { return string.Join(" ", m.OrderBy(k => k.Key).Select(k => k.Key + k.Value).ToArray()); }

        private static void AddLedgerSteps()
        {
            _room = "ledger";
            MsgListen();


            _steps.Add(new Step
            {
                Slug = "ledger-route", Name = "卡特尔出发（三个存档键记下后清零），路线图上药盒放进辅助格 1；看难关房卡片",
                Look = "死胡同里一张卡片，标题'难关'，危险四个骷髅（比'核心'多一个）；左下装备窗口辅助格 1 里是卡特尔药盒（扁金属盒、盒面一道暗紫斜纹、正中琥珀搭扣）",
                Pause = 1f,
                Stage = () =>
                {
                    _lgPrizeWas = DbKey(RunSession.PrizeCartelKey);
                    _lgClearWas = DbKey(RunSession.BossClearedKey(Sites.CartelId));
                    _lgCapWas = DbKey(RunSession.ChallengeCapKey(Sites.CartelId));
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeCartelKey, 0);
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.BossClearedKey(Sites.CartelId), 0);
                    RunSession.DevPrizeRoll = -1;

                    if (!GaBoard(Sites.CartelId)) return false;
                    bool cleared;
                    string said = RunSession.DevClearGroundAll(false, out cleared);
                    ProbeLog.Line("[巡检] ledger：" + said);
                    if (!cleared) return Fail("清不了地面：" + said);
                    string err = GaGo(Sites.CartelId);
                    if (err != null) return Fail(err);

                    if (!DfExpertRoute(Sites.CartelId)) return false;
                    _lgPill = WSpawn(Abilities.CartelPillboxId);
                    if (_lgPill == null) return Fail("卡特尔药盒放不到地面上");
                    string why;
                    if (!GearWindow.DevPut(GearWindow.FirstUtilitySlot, _lgPill, out why)) return Fail("药盒放不进辅助格 1：" + why);
                    _lgNode = GaBossNode();
                    return true;
                },
                Check = () =>
                {
                    RouteNode n = _lgNode;
                    if (n == null) return "不对：路线上没有难关房";
                    RouteNode core = RunSession.DevRoute.Nodes.FirstOrDefault(x => x.Core);
                    string title = RunSession.DevKindName(n);
                    Rules.Loadout st = RunSession.DevState;
                    bool pas = st != null && (st.Passives & Passive.Pillbox) != 0;
                    bool inSlot = GearWindow.ItemIn(GearWindow.FirstUtilitySlot) == _lgPill;
                    bool ok = title == Sites.BossLabel && n.Side && n.Danger == 4 && core != null && n.Danger == core.Danger + Sites.BossExtraDanger && Ledger.IsLedger(n.Layout)
                              && n.ShutterPhases != null && n.ShutterPhases.Length == 12 && n.LedgerSpawns != null && n.LedgerSpawns.Length == 2 && pas && inSlot
                              && _lgPill.name == Loc.T("nightrun.item.pillbox_name") && _lgPill.unitValue == 160;

                    string tip = RouteMap.DevHoverNode(RunSession.DevRoute, n.Id) ?? "";
                    bool why = tip.Contains(Loc.T("nightrun.route.ledger_why"));
                    ok = ok && why;
                    return (ok ? "对" : "不对") + "：#" + n.Id + " 卡片'" + title + "'，旁支 " + n.Side + "，危险 " + n.Danger + "（核心 " + (core != null ? core.Danger.ToString() : "没有") + "）；账房布局 " + Ledger.IsLedger(n.Layout)
                        + "，门起点 " + (n.ShutterPhases == null ? "空" : string.Join("", n.ShutterPhases.Select(x => x.ToString()).ToArray())) + "，刷人隔间 " + (n.LedgerSpawns == null ? "空" : string.Join("、", n.LedgerSpawns.Select(x => x.ToString()).ToArray()))
                        + "；药盒 '" + _lgPill.name + "' 价值 " + _lgPill.unitValue + "，在辅助格 1 " + inSlot + "，被动有药劲 " + pas
                        + "；卡片悬停有来由 " + why + "（'" + tip.Replace("\n", " / ") + "'）"
                        + "；开跑前 prize_cartel = " + _lgPrizeWas + "、boss_cleared_cartel = " + _lgClearWas + "、challenge_cap_cartel = " + _lgCapWas;
                }
            });


            _steps.Add(new Step
            {
                Slug = "ledger-enter", Name = "进账房：开局",
                Look = "17×11 的九宫格，隔墙上 12 扇卷帘门（开的、关的都有），每扇门头上一排四个小方格（亮紫 = 那一回合开着，暗灰 = 关着，第一格下面一道白线）；"
                     + "房间外沿两处各一道暗紫小门（正中一盏暗琥珀灯）；右上（或右下）隔间里头目、账台、两个箱子；5 个士兵分在别的隔间、入口隔间和挨着的两间没人；卡特尔的人不描蓝色派系色（正当目标，和小偷一样）；标题'难关'、四个骷髅",
                Pause = 1f,
                Stage = () =>
                {
                    _lgNode = GaBossNode();
                    if (!GaEnterBoss()) return false;
                    _roomOk = true;
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    _lgBoss = b.LedgerBoss;
                    var shutters = b.Doors.Where(d => d.Shutter).ToList();
                    int beat = shutters.Count(d => d.Beat);
                    bool sched = shutters.All(d => d.Open == b.Scheduled(d, b.Round));
                    List<string> bad = LgBeatMismatch(b);
                    int unaware = b.Units.Count(u => !u.IsAlly && !u.Down && u.Mood != Mood.Hostile);
                    bool lever = _lgBoss != null && b.DeckList(_lgBoss).Contains(CardKind.CartelLever);
                    int doors = BattleView.DevSideDoors.Count;
                    bool ok = b.Boss && b.LedgerRoom && shutters.Count == 12 && beat == 12 && sched && bad.Count == 0 && BattleView.DevShutterBeats.Count == 12
                              && _lgBoss != null && _lgBoss.MaxHp == b.BossHp(b.Cfg.LedgerBossHp, Sites.CartelId, Ledger.BossChar) && b.Difficulty == RunDifficulty.Expert && b.LedgerSoldiers == 5 && unaware == 0 && lever
                              && b.LedgerSpawns.Count == 2 && doors == 2 && b.Switches.Count == 0
                              && b.BossPrizeId == Abilities.CartelPillboxId && b.BossPrizePct == 100;
                    int notRed = b.Units.Count(u => !u.IsAlly && u.Def.IsCartel && u.Identity != Identity.Target);
                    ok = ok && notRed == 0;
                    return (ok ? "对" : "不对") + "：不是红框的卡特尔的人 " + notRed + "；难关房 " + b.Boss + "，账房 " + b.LedgerRoom + "，卷帘门 " + shutters.Count + "（跟节奏 " + beat + "，开关照节奏 " + sched + "），开关 " + b.Switches.Count
                        + "；头目 " + (_lgBoss == null ? "没有" : "#" + _lgBoss.Id + " " + _lgBoss.Hp + "/" + _lgBoss.MaxHp + "，牌里有拉闸 " + lever) + "，士兵 " + b.LedgerSoldiers + "，不敌对的 " + unaware
                        + "；刷人点 " + string.Join("、", b.LedgerSpawns.Select(s => "隔间" + s.Room + "@" + s.Cell + s.Side).ToArray()) + "；头奖 " + b.BossPrizeId + " " + b.BossPrizePct + "%"
                        + "；画面 " + BattleView.DevLedgerState() + (bad.Count > 0 ? "；对不上 " + string.Join(" ", bad.ToArray()) : "");
                }
            });


            _steps.Add(new Step
            {
                Slug = "ledger-pillbox", Name = "体力清零，房间里喝一瓶努特加（药盒在辅助格）",
                Look = "顶栏行动点没少；体力条满格；记录'饮用努特加：疼痛 -N。'后面一句'药劲上来了：体力恢复至 N。'",
                Pause = 1f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    b.Player.Stamina = 0;
                    Drugs.DevSetDep(Habit.Alcohol, 0);
                    GameItem n = WSpawn("nudka");
                    if (n == null) return Fail("努特加放不到地面上");
                    RunSession.DevRegister(n);
                    _lgAp = b.Player.AP;
                    _lgFrom = b.Events.Count;
                    string why;
                    if (!RunSession.DevUseThis(n, out why)) return Fail(why);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    RulesConfig c = b.Cfg;
                    var kick = LgSince(b).Where(e => e.Type == EventType.PillboxKick).ToList();
                    int dep = Drugs.LoadDep()[0];
                    _lgDep = dep;
                    string line = Loc.T("nightrun.log.pillbox_kick", b.StaminaCap);
                    bool ok = b.Player.AP == _lgAp && b.Player.Stamina == b.StaminaCap && kick.Count == 1 && kick[0].Amount == b.StaminaCap && BattleView.DevLogHas(line)
                              && dep == c.NudkaLevel * c.PillboxDependMul && !b.PillboxFree(ItemKind.Nudka);
                    return (ok ? "对" : "不对") + "：行动点 " + _lgAp + " → " + b.Player.AP + "，体力 " + b.Player.Stamina + "/" + b.StaminaCap + "，药劲事件 " + kick.Count
                        + "，记录有'" + line + "' " + BattleView.DevLogHas(line) + "；酒精依赖 0 → " + dep + "（要 " + c.NudkaLevel + " × " + c.PillboxDependMul + "）；这回合还能免费 " + b.PillboxFree(ItemKind.Nudka);
                }
            });
            MCheck("ledger-pillbox-again", "同一回合再喝一瓶：照平常花行动点、不回体力、没有药劲那一句", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                b.Player.Stamina = 0;
                GameItem n = WSpawn("nudka");
                if (n == null) return "不对：努特加放不到地面上";
                RunSession.DevRegister(n);
                int ap = b.Player.AP;
                _lgFrom = b.Events.Count;
                Drugs.DevSetDep(Habit.Alcohol, 0);
                _lgDep = 0;
                string why;
                if (!RunSession.DevUseThis(n, out why)) return "不对：" + why;

                if (ConfirmOpen()) { GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); Drugs.RunLater(); }
                BattleView.DevSettle();
                int kick = LgSince(b).Count(e => e.Type == EventType.PillboxKick);
                int dep = Drugs.LoadDep()[0];


                int want = System.Math.Min(b.Cfg.DependenceMax, _lgDep + b.Cfg.NudkaLevel * b.Cfg.PillboxDependMul);
                bool ok = b.Player.AP == ap - b.Cfg.SubstanceCost && b.Player.Stamina == 0 && kick == 0 && dep == want;
                return (ok ? "对" : "不对") + "：行动点 " + ap + " → " + b.Player.AP + "（要少 " + b.Cfg.SubstanceCost + "），体力 " + b.Player.Stamina + "，药劲事件 " + kick
                    + "；酒精依赖 " + _lgDep + " → " + dep + "（要 " + want + "：房间里第二瓶也翻倍，封顶 " + b.Cfg.DependenceMax + "）";
            });


            _steps.Add(new Step
            {
                Slug = "ledger-lever", Name = "头目亮'拉闸'（开发：把这一回合的意图摆成拉闸），指着他头上的图标",
                Look = "头目头上一个闸刀图标、旁边'下回合'；小卡：标题'拉闸'、一句'下回合所有卷帘门开关互换，不攻击'；门头四格第 2 格起已是翻转后的样子（和没拉闸时不一样的门有好几扇）",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _lgBoss = b.LedgerBoss;
                    if (_lgBoss == null) return Fail("没有头目");
                    _lgBoss.Intent = new Intent { Kind = IntentKind.Lever, Card = CardKind.CartelLever, From = _lgBoss.Pos };
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    if (!BattleView.DevHeadTip(_lgBoss)) return Fail("头目头上没有图标");
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    string icon = BattleView.DevHeadIcon(_lgBoss);
                    string tip = BattleView.DevStatusTip ?? "";
                    List<string> bad = LgBeatMismatch(b);

                    int differ = b.Doors.Count(d => d.Shutter && d.Beat && !d.Pried && b.Scheduled(d, b.Round + 2) != b.Scheduled(d, b.Round + 2, b.Cfg.ShutterOpenRounds) && LgBeat(b, d)[2] == (b.Scheduled(d, b.Round + 2, b.Cfg.ShutterOpenRounds) ? '1' : '0'));
                    bool ok = icon.StartsWith("nr_icon_lever") && icon.Contains(Loc.T("nightrun.card.head_next")) && tip.Contains(Loc.T("nightrun.card.cartel_lever")) && tip.Contains(Loc.T("nightrun.card.fx_lever"))
                              && b.PendingFlipRound == b.Round + 1 && bad.Count == 0 && differ > 0
                              && b.Doors.Where(d => d.Shutter && d.Beat && !d.Pried && b.UnitAt(d.Pos) == null && b.BodyAt(d.Pos) == null).All(d => LgBeat(b, d)[1] == (b.Scheduled(d, b.Round + 1, b.Cfg.ShutterOpenRounds) ? '1' : '0'));
                    return (ok ? "对" : "不对") + "：头上 " + icon + "；小卡 '" + tip.Replace("\n", " / ") + "'；翻转回合 " + b.PendingFlipRound + "（现在第 " + b.Round + " 回合）；门头第 3 格按翻转后算的门 " + differ + " 扇"
                        + (bad.Count > 0 ? "；画的和规则对不上 " + string.Join(" ", bad.ToArray()) : "") + "；" + BattleView.DevLedgerState();
                }
            });

            MCheck("ledger-flip", "结束回合：头目拉下电闸；再结束一回合：敌人回合开头所有门翻转（起点挪 2 格），门格有人的不翻", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                BattleView.DevHoverEnd();
                _lgFrom = b.Events.Count;
                LgEndTurn(b);
                var pulled = LgSince(b).Where(e => e.Type == EventType.LeverPulled).ToList();

                bool pullLog = pulled.Count == 1 && BattleView.DevLogHas(Loc.T("nightrun.log.lever_pulled", Loc.T("nightrun.cartel.unit_ledger_boss")));
                int flipAt = b.LeverFlipRound;

                BattleView.DevRedraw();
                var still = b.Doors.Where(d => d.Shutter && d.Beat && !d.Pried && b.UnitAt(d.Pos) == null && b.BodyAt(d.Pos) == null).ToList();
                int told = still.Count(d => b.ShutterBeat(d, 4)[0] == !d.Open);
                List<string> drawn = LgBeatMismatch(b);
                bool first = still.Count > 0 && told == still.Count && drawn.Count == 0;
                _lgPhase.Clear();
                foreach (Door d in b.Doors) if (d.Shutter) _lgPhase[d.Id] = d.Phase;
                _lgFrom = b.Events.Count;
                LgEndTurn(b);
                var flipped = LgSince(b).Where(e => e.Type == EventType.ShuttersFlipped).ToList();
                int moved = b.Doors.Count(d => d.Shutter && d.Beat && !d.Pried && d.Phase == (_lgPhase[d.Id] + b.Cfg.ShutterOpenRounds) % (b.Cfg.ShutterOpenRounds + b.Cfg.ShutterClosedRounds));
                int held = flipped.Count > 0 ? flipped[0].TargetId : -1;
                bool sched = b.Doors.Where(d => d.Shutter && d.Beat && !d.Pried).Count(d => d.Open != b.Scheduled(d, b.Round)) <= System.Math.Max(0, held) + LgSince(b).Where(e => e.Type == EventType.ShuttersCycled).Sum(e => e.TargetId);
                string flipLine = held > 0 ? Loc.T("nightrun.log.shutters_flipped_held", held) : Loc.T("nightrun.log.shutters_flipped");
                bool ok = first && pullLog && flipAt > 0 && flipped.Count == 1 && moved + held == 12 && sched && BattleView.DevLogHas(flipLine) && b.LeverFlipRound == 0;
                return (ok ? "对" : "不对") + "：拉闸 " + pulled.Count + " 次（记录 " + pullLog + "），定在第 " + flipAt + " 回合翻；翻转事件 " + flipped.Count + "，起点挪了 2 格的 " + moved + " 扇、门下有人没翻 " + held
                    + "，翻之前门头第 1 格按翻后画的 " + told + "/" + still.Count + (drawn.Count > 0 ? "（画的和规则对不上 " + string.Join(" ", drawn.ToArray()) + "）" : "")
                    + "，现在开关照新节奏 " + sched + "，记录有'" + flipLine + "' " + BattleView.DevLogHas(flipLine) + "；第 " + b.Round + " 回合";
            });


            _steps.Add(new Step
            {
                Slug = "ledger-warn", Name = "放倒一个士兵（场上 4 个才刷人），结束回合直到侧门亮预告",
                Look = "一道侧门正中的灯变红，那一格上一块红边小牌子'下回合有人进入'；记录'侧门有动静：下回合将有人进入。'",
                Pause = 1f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Unit far = b.Units.Where(u => !u.IsAlly && !u.Down && !u.LedgerBoss && u.Def.IsCartel).OrderByDescending(u => System.Math.Abs(u.Pos.X - b.Player.Pos.X) + System.Math.Abs(u.Pos.Y - b.Player.Pos.Y)).FirstOrDefault();
                    if (far == null) return Fail("没有士兵");
                    b.DevKill(far);
                    BattleView.DevSettle();
                    _lgFrom = b.Events.Count;
                    for (int i = 0; i < 6 && !b.IsOver && !Enumerable.Range(0, b.LedgerSpawns.Count).Any(b.SpawnWarned); i++) LgEndTurn(b);
                    if (b.IsOver) return Fail("房间结束了：" + b.Outcome);
                    Ready(b);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    int lit = Enumerable.Range(0, b.LedgerSpawns.Count).Count(b.SpawnWarned);
                    bool doorLit = BattleView.DevSideDoors.Any(s => s.EndsWith("亮"));
                    bool ok = lit == 1 && doorLit && BattleView.DevLedgerWarn.Contains(Loc.T("nightrun.battle.ledger_warn_tag")) && BattleView.DevLogHas(Loc.T("nightrun.log.ledger_warn"));
                    return (ok ? "对" : "不对") + "：第 " + b.Round + " 回合，亮预告的刷人点 " + lit + "，士兵 " + b.LedgerSoldiers + "；" + BattleView.DevLedgerState();
                }
            });
            MCheck("ledger-spawned", "再结束一回合：从侧门进来一个卡特尔士兵（敌对），记录那一句", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                _lgFrom = b.Events.Count;
                LgEndTurn(b);
                var sp = LgSince(b).Where(e => e.Type == EventType.LedgerSpawned).ToList();
                Unit u = sp.Count > 0 ? b.Find(sp[0].UnitId) : null;
                bool ok = sp.Count == 1 && u != null && u.Def.IsCartel && u.Mood == Mood.Hostile && b.LedgerSpawned == 1 && BattleView.DevLogHas(u.Id + Loc.T("nightrun.log.ledger_spawned", ""));
                return (ok ? "对" : "不对") + "：进来 " + sp.Count + " 个" + (u != null ? "（#" + u.Id + " " + u.Kind + " 在 " + sp[0].To + "）" : "") + "，整场刷了 " + b.LedgerSpawned + "，第 " + b.Round + " 回合";
            });


            _steps.Add(new Step
            {
                Slug = "ledger-reenter", Name = "回入口离开房间，再进账房",
                Look = "和离开前一样：卷帘门哪些开哪些关、门头四格一样；倒下的士兵不在了，侧门进来的那个人还在他站的格子；侧门照旧两道",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (b.Player.Pos != b.Entry)
                    {
                        if (!Free(b, b.Entry)) return Fail("入口那一格被占着");
                        Teleport(b, b.Entry);
                    }
                    _lgDoors = LgDoorMap(b);
                    _lgBusy = LgBusyDoors(b);


                    _lgIntentFlip = b.PendingFlipRound > 0 && !(b.LeverFlipRound > 0 && b.LeverFlipRound >= b.Round);
                    _lgAlive = b.Units.Where(u => !u.IsAlly && !u.Down).ToDictionary(u => u.Id, u => u.Pos);
                    _lgSpawned = b.LedgerSpawned;
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    RunSession.DevCloseCapture();
                    _roomOk = false;
                    if (RunSession.Current != null) return Fail("离开不了房间");
                    if (_lgNode == null) return Fail("不知道账房是路线上的哪间");
                    if (!GrEnter(_lgNode)) return false;
                    _roomOk = true;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    Dictionary<int, string> now = LgDoorMap(b);
                    var alive = b.Units.Where(u => !u.IsAlly && !u.Down).ToDictionary(u => u.Id, u => u.Pos);

                    _lgIntentFlip = _lgIntentFlip || (b.PendingFlipRound > 0 && !(b.LeverFlipRound > 0 && b.LeverFlipRound >= b.Round));
                    var busy = new HashSet<int>(_lgBusy);
                    busy.UnionWith(LgBusyDoors(b));
                    bool doors = now.Count == _lgDoors.Count && now.All(k => _lgDoors.ContainsKey(k.Key) && (_lgIntentFlip || busy.Contains(k.Key) ?LgOpenPried(_lgDoors[k.Key]) == LgOpenPried(k.Value) : _lgDoors[k.Key] == k.Value));
                    bool ids = alive.Count == _lgAlive.Count && alive.Keys.All(_lgAlive.ContainsKey);
                    var mismatch = _lgAlive.Where(k => b.Find(k.Key) != null && b.Find(k.Key).Pos != k.Value).Select(k => "#" + k.Key + " " + k.Value + "→" + b.Find(k.Key).Pos).ToList();
                    bool ok = doors && ids && b.LedgerSpawned == _lgSpawned && b.LedgerSpawns.Count == 2 && LgBeatMismatch(b).Count == 0;
                    return (ok ? "对" : "不对") + "：门 " + doors + (_lgIntentFlip ? "（离开时头目亮着拉闸意图、没拉，只比开关和撬）" : "") + (busy.Count > 0 ? "（离开前或再进后门下有人、拉了闸也不翻，只比开关和撬的门：" + string.Join("、", busy.OrderBy(x => x)) + "）" : "") + "（离开前 " + LgDoorsLine(_lgDoors) + "；再进 " + LgDoorsLine(now) + "）；还站着的人 " + ids + "（" + string.Join(" ", alive.Keys.Select(x => "#" + x).ToArray())
                        + "），刷了 " + _lgSpawned + " → " + b.LedgerSpawned + "；站的格和离开前不一样的（布局里的人照布局重摆，刷进来的照记下的格）：" + (mismatch.Count == 0 ? "无" : string.Join("、", mismatch.ToArray()));
                }
            });


            _steps.Add(new Step
            {
                Slug = "ledger-grenade", Name = "头目下挂装 1 发、亮'榴弹射击'（开发：摆意图、把你挪到打得到的格子），指着他",
                Look = "头顶是手雷图标；说明框标题'账房头目'（不带编号），卡名'榴弹射击'，红字'向你发射榴弹：你将受到 N 点伤害'、灰字'落点 5×5，正中……周围……'，没有'向你射击：命中 N%'；"
                     + "以你为中心有 3×3 的锁定框，外面描落点范围；框、小牌子、说明框互相不压住字",
                Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _lgBoss = b.LedgerBoss;
                    if (_lgBoss == null) return Fail("没有头目");
                    b.Player.MaxHp = b.Player.Hp = 300;
                    _lgBoss.UnderLoaded = 1;
                    _lgBoss.Gun.Jammed = false;
                    _lgBoss.Gun.Loaded = System.Math.Max(1, _lgBoss.Gun.Loaded);
                    Pos was = b.Player.Pos;
                    bool found = false;
                    for (int i = 0; i < b.Grid.Count && !found; i++)
                    {
                        Pos p = b.Grid.At(i);
                        if (b.Grid.Distance(p, _lgBoss.Pos) < 2 || !Free(b, p)) continue;
                        b.Player.Pos = p;

                        _lgBoss.Intent = new Intent { Kind = IntentKind.Zone, Card = CardKind.GrenadeShot, From = _lgBoss.Pos, Dest = _lgBoss.Pos, PlanAt = p, HasPlanAt = true, TargetId = b.Player.Id };
                        ShotPreview v = b.PreviewEnemyShot(_lgBoss);
                        found = v.Grenade && v.Visible && v.Chance > 0 && v.Damage > 0;
                    }
                    if (!found) { b.Player.Pos = was; return Fail("没找到头目打得到榴弹的格子"); }
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevHover(_lgBoss.Pos.X, _lgBoss.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    string tip = BattleView.DevHoverInfo;
                    string card = BattleView.CardNumbers(_lgBoss, b.CurrentCard(_lgBoss));
                    ShotPreview v = b.PreviewEnemyShot(_lgBoss);
                    bool title = tip.Contains(Loc.T("nightrun.cartel.unit_ledger_boss")) && !tip.Contains(Loc.T("nightrun.cartel.unit_cartel"));
                    bool head = tip.Contains(Loc.T("nightrun.battle.et_grenade")) && Plain(tip).Contains(Loc.T("nightrun.battle.et_damage") + " " + v.Damage) && !tip.Contains(Loc.T("nightrun.card.grenade_shot"));
                    int n, shown = b.EnemyShotShown(_lgBoss, b.CurrentCard(_lgBoss), out n);
                    bool small = card.Contains(Loc.T("nightrun.card.damage", shown));
                    bool noHit = !tip.Contains(Loc.T("nightrun.card.hit", "+15"));
                    bool ok = title && head && small && noHit;
                    return (ok ? "对" : "不对") + "：标题叫账房头目 " + title + "，说明框写发射榴弹 " + head + "，不写命中 +15 " + noHit + "，小卡的数 '" + card + "' " + small + "；说明框 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            MCheck("ledger-grenade-fire", "结束回合：头目真的朝你发下挂榴弹，记录'账房头目发射榴弹。'", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                BattleView.DevHoverEnd();
                _lgFrom = b.Events.Count;
                int boss = _lgBoss.Id;
                b.LeverFlipRound = 0;
                LgEndTurn(b);
                int blasts = LgSince(b).Count(e => e.Type == EventType.GrenadeBlast && e.UnitId == boss && e.TargetId == 2);
                string line = Loc.T("nightrun.log.grenade_enemy", Loc.T("nightrun.cartel.unit_ledger_boss"));
                bool log = BattleView.DevLogHas(line, 60);
                return (blasts == 1 && log ? "对" : "不对") + "：下挂榴弹 " + blasts + " 发，下挂剩 " + _lgBoss.UnderLoaded + "，记录有'" + line + "' " + log;
            });


            MCheck("ledger-walk", "每回合拉一次闸、把你挪远，敌人回合的动画一件件播完：走路不退回直线穿墙，播完画的门和规则一致", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                int straight = BattleView.DevWalkStraight, late = 0, moves = 0, rounds = 0, stale = 0;
                var rnd = new System.Random(775);
                for (; rounds < 30 && !b.IsOver && (rounds < 8 || late < 5); rounds++)
                {
                    Unit boss = b.LedgerBoss;
                    if (boss != null && !boss.Down) boss.Intent = new Intent { Kind = IntentKind.Lever, Card = CardKind.CartelLever, From = boss.Pos };
                    var free = Enumerable.Range(0, b.Grid.Count).Select(b.Grid.At).Where(p => Free(b, p)).ToList();
                    if (free.Count > 0) Teleport(b, free[rnd.Next(free.Count)]);
                    if (b.Player.MaxHp < 2000) b.Player.MaxHp = 2000;
                    b.Player.Hp = 2000; b.Player.Pain = 0;
                    Ready(b);
                    int from = b.Events.Count;
                    BattleView.DevDo(BattleAction.EndTurn());
                    for (int i = 0; i < 2000 && BattleView.DevPlaying; i++) BattleView.DevFrame(1f);
                    BattleView.DevSettle();
                    foreach (BattleEvent e in b.Events.Skip(from).Where(e => e.Type == EventType.Moved && e.UnitId != b.Player.Id && e.Amount > 1))
                    {
                        moves++;
                        int d = b.Grid.Flood(e.From, b.ClosedDoorAt, 999, null)[b.Grid.Index(e.To)];
                        if (d < 0 || d > e.Amount) late++;
                    }
                    if (PlayScreen.Now != b) stale++;
                }
                int bad = BattleView.DevWalkStraight - straight;
                bool ok = bad == 0 && late > 0 && stale == 0;
                return (ok ? "对" : "不对") + "：" + rounds + " 回合，敌人走了 " + moves + " 次（超过一格的），其中走过的门回合末已关的 " + late + " 次，动画退回直线 " + bad + " 次，播完画面没回到规则这一局 " + stale + " 次";
            });


            _steps.Add(new Step
            {
                Slug = "ledger-open", Name = "放倒头目",
                Look = "12 扇卷帘门全部升起，门头四格全亮紫；两道侧门的灯都是暗琥珀、没有预告牌子；记录在头目倒下那句后面'卷帘门全部升起。'",
                Pause = 1f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    _lgBoss = b.LedgerBoss;
                    if (_lgBoss == null) return Fail("没有头目");
                    _lgFrom = b.Events.Count;
                    b.DevKill(_lgBoss);
                    BattleView.DevPump();
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：不在房间里";
                    var opened = LgSince(b).Where(e => e.Type == EventType.LedgerOpened).ToList();
                    bool allOpen = b.Doors.Where(d => d.Shutter).All(d => d.Open);
                    bool beats = BattleView.DevShutterBeats.Count == 12 && BattleView.DevShutterBeats.All(s => s.EndsWith(":1111"));
                    bool noWarn = !Enumerable.Range(0, b.LedgerSpawns.Count).Any(b.SpawnWarned) && BattleView.DevSideDoors.All(s => s.EndsWith("暗"));
                    bool ok = b.LedgerOpen && allOpen && opened.Count == 1 && beats && noWarn && BattleView.DevLogHas(Loc.T("nightrun.log.ledger_opened")) && !b.BossCleared;
                    return (ok ? "对" : "不对") + "：门全开 " + b.LedgerOpen + "（都开着 " + allOpen + "，这一下升起 " + (opened.Count > 0 ? opened[0].Amount.ToString() : "?") + " 扇），门头全亮 " + beats + "，侧门不亮 " + noWarn
                        + "，还没打通 " + !b.BossCleared + "（剩士兵 " + b.LedgerSoldiers + "）；" + BattleView.DevLedgerState();
                }
            });
            MCheck("ledger-open-stay", "再结束两回合：门不再落，不刷人", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：不在房间里";
                _lgFrom = b.Events.Count;
                int spawned = b.LedgerSpawned;
                for (int i = 0; i < 2 && !b.IsOver; i++) LgEndTurn(b);
                bool allOpen = b.Doors.Where(d => d.Shutter).All(d => d.Open);
                int warn = LgSince(b).Count(e => e.Type == EventType.LedgerSpawnWarn || e.Type == EventType.LedgerSpawned);
                bool ok = allOpen && warn == 0 && b.LedgerSpawned == spawned;
                return (ok ? "对" : "不对") + "：第 " + b.Round + " 回合，门都开着 " + allOpen + "，刷人或预告 " + warn + " 件";
            });


            _steps.Add(new Step
            {
                Slug = "ledger-capture", Name = "放倒剩下的人（头奖第一次必掉），离开回路线图：缴获窗口",
                Look = "路线图上开着'缴获'窗口：左上第一格是卡特尔药盒（2×2 的扁金属盒）；图不出格、不被别的东西压住",
                Pause = 1.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    DevCmds.DownAll(false);
                    BattleView.DevSettle();
                    string prize = Loc.T("nightrun.log.boss_prize", Loc.T("nightrun.item.pillbox_name"));
                    _lgNote = "打通 " + b.BossCleared + "，打通事件 " + b.Events.Any(e => e.Type == EventType.BossCleared) + "，掷过 " + b.BossPrizeJudged + "，掉了 " + b.BossPrizeWon
                        + "，记录有'" + prize + "' " + BattleView.DevLogHas(prize);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    return true;
                },
                Check = () =>
                {
                    List<string> order = CaptureWindow.IsOpen ? new List<string>(CaptureWindow.DevPlanOrder) : new List<string>();
                    bool first = order.Count > 0 && order[0] == Abilities.CartelPillboxId;
                    int key = DbKey(RunSession.PrizeCartelKey), clear = DbKey(RunSession.BossClearedKey(Sites.CartelId));
                    bool ok = first && key == 1 && clear == 1 && _lgNote.Contains("掉了 True") && _lgNote.Contains("打通 True");
                    return (ok ? "对" : "不对") + "：" + _lgNote + "；缴获窗口开着 " + CaptureWindow.IsOpen + "，出场顺序 " + (order.Count == 0 ? "（空）" : string.Join("、", order.Take(6).ToArray()))
                        + "；prize_cartel = " + key + "，boss_cleared_cartel = " + clear + "，challenge_cap_cartel = " + DbKey(RunSession.ChallengeCapKey(Sites.CartelId));
                }
            });
            MsgBossCheck("cartel", 1, Sites.CartelId, -1, () => Abilities.CartelPillboxId);

            MCheck("ledger-rep", "打通账房离开后：这一趟记了黑市 +5（本趟声望里有，日志有'打通卡特尔账房'；看板 295）", () =>
            {
                RepTrip now = RunSession.RepNow(null);
                int got = now != null ? now.Road.Sum(x => x.Points) : 0;
                bool log = ProbeLog.DevTail(400, "[声望] 打通卡特尔账房").Count > 0;
                bool ok = now != null && got == RunSession.DevCfg.RepLedgerCleared && log;
                return (ok ? "对" : "不对") + "：账房加分 " + (now != null ? got.ToString() : "（空）") + "（要 " + RunSession.DevCfg.RepLedgerCleared + "），日志那行 " + log
                    + "，本趟声望黑市 " + (now != null && now.Final.ContainsKey(Factions.BlackMarket) ? now.Final[Factions.BlackMarket].ToString() : "0");
            });

            MCheck("ledger-chal", "挑战窗口：卡特尔散货点打通后能勾（187）", () =>
            {
                RunSession.DevCloseCapture();
                bool after = RunSession.BossClearedAt(Sites.CartelId);
                if (!ChOpenWindow(Sites.CartelId)) return "不对：" + _why;
                bool lock1, grey1; string total1;
                string how1 = CgWindow(out lock1, out grey1, out total1);
                bool tog = ChallengeWindow.DevToggle("crowded");
                ChallengeWindow.Close(false);
                bool ok = after && !lock1 && !grey1 && tog;
                return (ok ? "对" : "不对") + "：算打通过 " + after + "，窗口 " + how1 + "，人满为患点得动 " + tog + "，点数上限 " + RunSession.ChallengeCapAt(Sites.CartelId);
            });

            MCheck("ledger-cleanup", "收尾：关缴获窗口、辅助格的药盒销毁，三个存档键改回开跑前的值", () =>
            {
                RunSession.DevCloseCapture();
                RunSession.DevAbandonRoom();
                if (_lgPill != null)
                {
                    GameItem p = _lgPill;
                    _wSpawned.Remove(p);
                    ProbeLog.Try("收尾：销毁辅助格里的药盒", () => { GameBridge.DevToGround(p); p.Destroy(); });
                    _lgPill = null;
                }
                if (_lgPrizeWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeCartelKey, _lgPrizeWas);
                if (_lgClearWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.BossClearedKey(Sites.CartelId), _lgClearWas);
                if (_lgCapWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.ChallengeCapKey(Sites.CartelId), _lgCapWas);
                return "对：prize_cartel 改回 " + DbKey(RunSession.PrizeCartelKey) + "，boss_cleared_cartel 改回 " + DbKey(RunSession.BossClearedKey(Sites.CartelId))
                     + "，challenge_cap_cartel 改回 " + DbKey(RunSession.ChallengeCapKey(Sites.CartelId)) + "；专家攻克的键 " + DfRestoreExpertKeys();
            });
        }
    }
}



namespace NightRun
{













    internal static partial class DevInspect
    {
        private static int _pzScavKeyWas = -1, _pzRatKeyWas = -1;

        private static bool? _pzOwnWas;
        private static CustomUIWindow _pzCfgWin;
        private static GameItem _pzGun;
        private static int _pzFrom;
        private static bool _pzWon, _pzLog;
        private static string _pzHow = "";
        private static readonly List<GameItem> _pzMade = new List<GameItem>();


        private static string PzKey(string site) { string item, key; return RunSession.PrizeOf(site, out item, out key) ? key : null; }
        private static string PzItem(string site) { string item, key; return RunSession.PrizeOf(site, out item, out key) ? item : null; }
        private static string PzName(string site) { return ModItems.NameOf(PzItem(site)); }
        private static int PzKeyNow(string site) { return ModHelper.GetModDataInt(NightRunMod.Id, PzKey(site), 0); }





        private static List<string> PzOrder()
        {
            return CaptureWindow.IsOpen ? new List<string>(CaptureWindow.DevPlanOrder) : new List<string>();
        }





        private static bool PzClearGround()
        {
            if (!GaBoard(Sites.ScavId)) return false;
            bool ok;
            string said = RunSession.DevClearGroundAll(false, out ok);
            ProbeLog.Line("[巡检] prize：" + said);
            return ok || Fail("清不了地面：" + said);
        }


        private static string PzEnter(string site, int roll, int wantPct)
        {
            string err = GaGo(site);
            if (err != null) return err;
            RunSession.DevPrizeRoll = roll;
            if (!GaEnterBoss()) return "不对：" + _why;
            Battle b = RunSession.Current;
            if (b.BossPrizeId != PzItem(site)) return "不对：头奖是 " + (b.BossPrizeId ?? "空") + "（要 " + PzItem(site) + "）";
            if (b.BossPrizePct != wantPct) return "不对：概率 " + b.BossPrizePct + "%（要 " + wantPct + "%）";
            if (roll >= 0 && b.BossPrizeRoll != roll) return "不对：掷数 " + b.BossPrizeRoll + "（定死的是 " + roll + "）";
            return null;
        }


        private static string PzClear(string site, out bool won, out bool logLine, out bool first)
        {
            won = logLine = first = false;
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            string down = DevCmds.DownAll(false);
            BattleView.DevSettle();
            won = b.BossPrizeWon;
            bool ev = b.Events.Any(e => e.Type == EventType.BossPrize);
            logLine = BattleView.DevLogHas(Loc.T("nightrun.log.boss_prize", PzName(site)));
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            List<string> order = PzOrder();
            first = order.Count > 0 && order[0] == PzItem(site);
            bool any = order.Contains(PzItem(site));
            return down + "；打通 " + b.BossCleared + "，掷过 " + b.BossPrizeJudged + "，掉了 " + won + "，BossPrize 事件 " + ev + "，记录有'" + Loc.T("nightrun.log.boss_prize", PzName(site)) + "' " + logLine
                 + "；缴获窗口开着 " + CaptureWindow.IsOpen + "，出场顺序 " + (order.Count == 0 ? "（空）" : string.Join("、", order.ToArray())) + "，里面有头奖 " + any
                 + "；存档键 " + PzKey(site) + " = " + PzKeyNow(site);
        }


        private static GameItem PzArmor(int k, string id, int dur)
        {
            GameItem it = ModHelper.SpawnItem(id);
            if (it == null) { Fail(id + " 生成不了"); return null; }
            _pzMade.Add(it);
            LiningArt.ApplyLogged(it, "无人测试 prize");
            if (dur >= 0) GameBridge.SetArmorNow(it, dur);
            string why;
            if (!GearWindow.DevPut(GearWindow.FirstArmorSlot + k, it, out why)) { Fail(id + " 放不进护甲格 " + (k + 1) + "：" + why); return null; }
            return it;
        }


        private static void PzSetDurs(Battle b, params int[] durs)
        {
            ArmorPiece[] ps = b.Player.Kit != null ? b.Player.Kit.CopyPieces() : new ArmorPiece[0];
            for (int i = 0; i < ps.Length && i < durs.Length; i++) ps[i].Dur = durs[i];
            b.Player.Kit = ArmorKit.Of(ps);
        }


        private static void PzClearArmor()
        {
            for (int k = 0; k < GearWindow.MaxArmorLayers; k++)
            {
                GameItem it = GearWindow.ArmorIn(k);
                if (it == null) continue;
                GameBridge.DevToGround(it);
                if (GearWindow.ArmorIn(k) == it || _pzMade.Contains(it)) ProbeLog.Try("无人测试 prize：销毁护甲格里的", it.Destroy);
            }
        }


        private static GameItem PzFabric()
        {
            GameItem f = null;
            for (int k = 0; k < 4 && f == null; k++)
            {
                f = GameBridge.DevSpawnFound(Abilities.FabricId);
                string gone;
                if (f == null && !GameBridge.DevMakeRoom(out gone, true)) break;
            }
            if (f != null) _pzMade.Add(f);
            return f;
        }


        private static RouteNode PzPlainNode()
        {
            Route r = RunSession.DevRoute;
            return r == null ? null : r.Nodes.FirstOrDefault(n => n.Layout != null && n.Kind != RoomKind.Rest && !n.Boss);
        }

        private static void AddPrizeSteps()
        {
            MsgListen();
            _room = "prize";
            _pzMade.Clear();


            foreach (string site in new[] { Sites.ScavId, Sites.RatId })
            {
                string s = site;
                string tag = site == Sites.ScavId ? "scav" : "rat";
                _steps.Add(new Step
                {
                    Slug = "prize-" + tag + "-first", Name = (s == Sites.ScavId ? "营地" : "鼠患") + "：存档键清零，进难关房、放倒全部、离开 → 缴获窗口第一件是头奖",
                    Look = "路线图上开着'缴获'窗口：左上第一格是" + PzName(s) + "（" + (s == Sites.ScavId ? "4×3 的铁管手枪" : "3×3 的皮革护垫") + "），图不出格、不被别的东西压住",
                    Pause = 1.5f,
                    Stage = () =>
                    {
                        if (s == Sites.ScavId) _pzScavKeyWas = PzKeyNow(s); else _pzRatKeyWas = PzKeyNow(s);
                        ModHelper.SetModDataInt(NightRunMod.Id, PzKey(s), 0);
                        string err = PzEnter(s, -1, 100);
                        if (err != null) return Fail(err);
                        bool first;
                        _pzHow = PzClear(s, out _pzWon, out _pzLog, out first);
                        return true;
                    },
                    Check = () =>
                    {
                        List<string> order = PzOrder();
                        bool first = order.Count > 0 && order[0] == PzItem(s);
                        bool ok = first && PzKeyNow(s) == 1 && _pzWon && _pzLog;
                        return (ok ? "对" : "不对") + "：" + _pzHow;
                    }
                });
                MsgBossCheck(tag + "-first", 1, s, -1, () => PzItem(s));
                MCheck("prize-" + tag + "-24", "同一档再来一趟，掷数定死 24（概率 25%）→ 掉，排第一个", () =>
                {
                    string err = PzEnter(s, 24, RunSession.Config.BossPrizeRepeatPct);
                    if (err != null) return err;
                    bool won, logLine, first;
                    string how = PzClear(s, out won, out logLine, out first);
                    RunSession.DevCloseCapture();
                    return (won && logLine && first ? "对" : "不对") + "：" + how;
                });
                MsgBossCheck(tag + "-24", 1, s, -1, () => PzItem(s));
                MCheck("prize-" + tag + "-25", "再来一趟，掷数定死 25 → 不掉，缴获里没有它", () =>
                {
                    string err = PzEnter(s, 25, RunSession.Config.BossPrizeRepeatPct);
                    if (err != null) return err;
                    bool won, logLine, first;
                    string how = PzClear(s, out won, out logLine, out first);
                    bool none = !PzOrder().Contains(PzItem(s));
                    RouteNode n = GaBossNode();
                    bool judged = n != null && n.PrizeJudged;
                    RunSession.DevCloseCapture();
                    return (!won && !logLine && none && judged ? "对" : "不对") + "：" + how + "；路线节点记下掷过 " + judged;
                });
                MsgBossCheck(tag + "-25", 0, s, -1, null);
                MCheck("prize-" + tag + "-again", "退出再进同一间难关房：不再掷（概率 -1），不掉", () =>
                {
                    RouteNode n = GaBossNode();
                    if (n == null) return "不对：路线上没有难关房";
                    if (!GrEnter(n)) return "不对：" + _why;
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没进房";
                    int pct = b.BossPrizePct;
                    DevCmds.DownAll(false);
                    BattleView.DevSettle();
                    bool ev = b.Events.Any(e => e.Type == EventType.BossPrize);
                    RunSession.DevAbandonRoom();
                    return (pct == -1 && !ev ? "对" : "不对") + "：再进时概率 " + pct + "（要 -1），BossPrize 事件 " + ev;
                });
            }


            MCheck("prize-divvy-tip", "分赃手枪的提示框'[夜行]'那一段：1 发、伤害 38、命中 75%、卡壳率 15% 那一行（枪类别折算后的现行数，看板 396、602 顺手改检查）", () =>
            {
                GameItem it = GameBridge.DevSpawnLoose(Abilities.DivvyPistolId);
                if (it == null) return "不对：生成不了";
                string tip = GameBridge.DevTooltipText(it);
                WeaponSpec w = GameBridge.GunSpec(it, RunSession.Config);
                string line = Loc.T("nightrun.tip.gun_runaway", (RunSession.Config.DivvyJamPermille / 10f).ToString("0.#"));
                string vals = Loc.T("nightrun.tip.gun_line", 75, 1, 38);
                bool ok = w != null && w.Runaway && w.ShotsPerAction == 1 && w.Damage == 38 && w.HitPct == 75 && tip.Contains(vals) && tip.Contains(line)
                          && it.name == Loc.T("nightrun.item.divvy_name") && it.contentWindow != null;
                ProbeLog.Try("销毁测试枪", it.Destroy);
                return (ok ? "对" : "不对") + "：名字 '" + it.name + "'，规则 " + (w == null ? "认不出是枪" : w.ShotsPerAction + " 发、伤害 " + w.Damage + "、命中 " + w.HitPct + "%、卡壳千分之 " + w.JamPermille + "、走火 " + w.Runaway + "、口径 " + w.Caliber)
                     + "；提示框有'" + vals + "' " + tip.Contains(vals) + "，有'" + line + "' " + tip.Contains(line) + "；提示框全文：" + tip.Replace("\n", "｜");
            });
            _steps.Add(new Step
            {
                Slug = "prize-divvy-panel", Name = "营地出发进难关房，右手拿分赃手枪，打开它的原版改枪窗口，装上红点瞄准镜（rds）",
                Look = "改枪窗口标题'“分赃”手枪'，下面一排配件槽（枪托、导轨、枪管、弹匣、下挂、三个特殊），导轨上是红点瞄准镜；旁边'枪械属性'面板，最底下'已装配件：红点瞄准镜'；面板不压改枪窗口",
                Pause = 1f,
                Stage = () =>
                {
                    if (!PzClearGround()) return false;
                    string err = GaGo(Sites.ScavId);
                    if (err != null) return Fail(err);
                    if (!GaEnterBoss()) return false;
                    Battle b = RunSession.Current;
                    string why;
                    if (!RunSession.DevHoldGunId(Abilities.DivvyPistolId, "分赃手枪", out why)) return Fail("拿不到分赃手枪：" + why);
                    _pzGun = GearWindow.ItemIn(1);
                    if (_pzGun == null || _pzGun.identifier != Abilities.DivvyPistolId) return Fail("右手格不是分赃手枪");
                    if (_pzGun.contentWindow == null) return Fail("分赃手枪没有改枪窗口");
                    if (!GameBridge.DevFitMod(_pzGun, "rds", out why)) return Fail("装不上红点瞄准镜：" + why);
                    GunPanel.DevShow(_pzGun);
                    Ready(b);
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    bool open = GunPanel.DevOpen && GunPanel.DevItem == _pzGun;
                    bool rds = _pzGun != null && GameBridge.DevModsOn(_pzGun).Contains("rds");
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    bool redDot = h != null && h.Weapon != null && h.Weapon.RedDot;
                    return (open && rds ? "对" : "不对") + "：面板开着 " + open + "，装着 rds " + rds + "（手上那份红点 " + redDot + "），配件 " + (_pzGun != null ? string.Join("、", GameBridge.DevModsOn(_pzGun).ToArray()) : "无");
                }
            });
            _steps.Add(new Step
            {
                Slug = "prize-runaway", Name = "走火：弹匣装满、这一枪必定卡壳，朝一个拾荒者开枪（连拍）",
                Look = "子弹从你身上朝瞄的人左右散开飞出去好几发（不是一条线），有的打在墙上停下；之后记录里'“分赃”手枪走火了，打出 N 发。'；右栏右手弹匣 0",
                Frames = 14, IntervalMs = 70, LogTail = 8,
                Stage = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return Fail("不在房间里");
                    if (_pzGun != null && _pzGun.contentWindow != null) _pzGun.contentWindow.Hide();
                    GunPanel.DevScanNow();
                    Ready(b);
                    HeldItem h = b.Player.Hands[1];
                    if (h == null || h.Weapon == null || !h.Weapon.Runaway) return Fail("右手不是分赃手枪");
                    h.Loaded = h.Weapon.Magazine;
                    h.Jammed = false;
                    h.Weapon.JamPermille = 1000;
                    _pzFrom = b.Events.Count;
                    return true;
                },
                Act = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return false;
                    string why;
                    Unit t = b.Units.Where(u => !u.IsAlly && !u.Down && b.CanApply(BattleAction.Shoot(1, u.Id), out why))
                                    .OrderBy(u => b.Grid.Distance(u.Pos, b.Player.Pos)).FirstOrDefault();
                    if (t == null) return Fail("没有能开枪打的人");
                    _note = "朝 #" + t.Id + " 开枪，弹匣 " + b.Player.Hands[1].Loaded;
                    return BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    BattleView.DevSettle();
                    HeldItem h = b.Player.Hands[1];
                    if (h != null && h.Weapon != null) h.Weapon.JamPermille = RunSession.Config.DivvyJamPermille;
                    var ev = b.Events.Skip(_pzFrom).ToList();
                    int ri = ev.FindIndex(e => e.Type == EventType.Runaway);
                    int n = ri >= 0 ? ev[ri].Amount : -1;
                    int shots = ev.Count(e => e.Type == EventType.ShotHit || e.Type == EventType.ShotMiss);
                    bool jammed = ev.Any(e => e.Type == EventType.Jammed);
                    string line = ri >= 0 ? Loc.TN("nightrun.log.runaway", n, ModItems.NameOf(Abilities.DivvyPistolId), n) : "（没有走火）";
                    bool ok = ri >= 0 && n >= 2 && shots == n && !jammed && h != null && h.Loaded == 0 && !h.Jammed && BattleView.DevLogHas(line);
                    return (ok ? "对" : "不对") + "：" + _note + "；走火事件 " + (ri >= 0 ? n + " 发" : "无") + "，后面子弹 " + shots + " 件，卡住 " + jammed
                         + "，弹匣现在 " + (h != null ? h.Loaded.ToString() : "?") + "，记录有'" + line + "' " + BattleView.DevLogHas(line);
                }
            });


            MCheck("prize-guard", "养鼠人护具：护甲格 → 读到一件、满耐久 167、不能战斗中修；加一件衬垫 → 267；辅助格不收", () =>
            {
                RunSession.DevAbandonRoom();
                PzClearArmor();
                GameItem g = PzArmor(0, Abilities.RatGuardId, -1);
                if (g == null) return "不对：" + _why;
                Rules.Loadout st = RunSession.DevState;
                ArmorPiece rp = st != null && st.Worn != null && st.Worn.Length == 1 ? st.Worn[0] : null;
                string read = rp == null ? "没读到一件护甲" : rp.Id + " 耐久 " + rp.Dur + "/" + rp.Max + "，效率 " + rp.Eff + "，防护 " + rp.Prot + "，能修 " + rp.Fixable;
                bool readOk = rp != null && rp.Id == Abilities.RatGuardId && rp.Max == RunSession.Config.RatGuardDur && !rp.Fixable && rp.Eff == 4 * RunSession.Config.ArmorEffScale;
                bool util = GearWindow.DevMayAdd(GearWindow.FirstUtilitySlot, g);
                RouteNode n = PzPlainNode();
                if (n == null || !GrEnter(n)) return "不对：进不了普通房（" + _why + "）";
                Battle b = RunSession.Current;
                int one = Battle.ArmorMaxOf(b.Player), oneNow = Battle.ArmorDurOf(b.Player);
                string chips1 = BattleView.DevChipNames;
                RunSession.DevAbandonRoom();
                if (PzArmor(1, GearWindow.ArmorId, -1) == null) return "不对：" + _why;
                if (!GrEnter(n)) return "不对：" + _why;
                b = RunSession.Current;
                int two = Battle.ArmorMaxOf(b.Player), twoNow = Battle.ArmorDurOf(b.Player);
                string chips2 = BattleView.DevChipNames;
                RunSession.DevAbandonRoom();
                bool ok = readOk && !util && one == RunSession.Config.RatGuardDur && oneNow == one && two == one + RunSession.Config.ArmorDurPerLayer && twoNow == two && chips1.Contains("护甲 " + one + "/" + one) && chips2.Contains("护甲 " + two + "/" + two);
                return (ok ? "对" : "不对") + "：读进来 " + read + "；辅助格收 " + util + "（要 False）；只穿护具耐久 " + oneNow + "/" + one + "（小块 '" + chips1 + "'），加衬垫 " + twoNow + "/" + two + "（小块 '" + chips2 + "'）";
            });


            _steps.Add(new Step
            {
                Slug = "prize-fix-bar", Name = "护甲格一件磨过的衬垫（耐久 32）、地面一块韧棉织物，进房：底栏锈橙框里'修理'按钮亮着",
                Look = "底栏右边锈橙框里多一个盾形图标的按钮（修理），亮着；和冲刺、别的按钮不叠、不压，框没伸出底栏；右栏'护甲 32/100'",
                Pause = 1f,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    PzClearArmor();
                    if (PzArmor(0, GearWindow.ArmorId, 32) == null) return false;
                    if (PzFabric() == null) return Fail("地面放不下韧棉织物");
                    RouteNode n = PzPlainNode();
                    if (n == null) return Fail("路线上没有普通房");
                    if (!GrEnter(n)) return false;
                    Ready(RunSession.Current);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：不在房间里";
                    string rows = BattleView.DevSkillMenuRows;
                    string want = Loc.T("nightrun.skill.row_repair", RunSession.Config.ArmorFixCost) + " 亮";
                    bool ok = rows.Contains(want) && b.Player.Fabrics >= 1 && b.FixArmorPick() == 0;
                    return (ok ? "对" : "不对") + "：按钮 '" + rows + "'（要有'" + want + "'），织物 " + b.Player.Fabrics + " 份，要修第 " + b.FixArmorPick() + " 件；" + BattleView.DevBarLayout;
                }
            });
            MCheck("prize-fix-do", "点'修理'：花 2 点，衬垫回满 100、物品标签当场也是 100，织物少一份，记录那一句", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                Ready(b);
                int ap = b.Player.AP, fab = GameBridge.CountFabrics(), hp = Battle.ArmorDurOf(b.Player);
                string tip = BattleView.DevSkillTip(Loc.T("nightrun.skill.repair"));
                bool clicked = BattleView.DevPickSkill("repair");
                BattleView.DevSettle();
                int[] pieces = b.ArmorPiecesOf(b.Player).Select(x => x.Dur).ToArray();
                int fab2 = GameBridge.CountFabrics();
                GameItem lining = GearWindow.ArmorIn(0);
                int tagNow = lining != null ? GameBridge.ArmorNow(lining, RunSession.Config) : -1;
                string line = Loc.T("nightrun.log.armor_fixed");
                bool ok = clicked && b.Player.AP == ap - RunSession.Config.ArmorFixCost && pieces.Length == 1 && pieces[0] == 100 && fab2 == fab - 1
                          && Battle.ArmorDurOf(b.Player) == 100 && BattleView.DevLogHas(line) && tip == Loc.T("nightrun.skill.repair_tip", RunSession.Config.ArmorFixCost)
                          && tagNow == 100;
                return (ok ? "对" : "不对") + "：点了 " + clicked + "，行动点 " + ap + " → " + b.Player.AP + "，衬垫耐久 " + string.Join("、", pieces.Select(x => x.ToString()).ToArray())
                     + "，物品标签 " + tagNow + "，护甲耐久 " + hp + " → " + Battle.ArmorDurOf(b.Player) + "，身上和地面织物 " + fab + " → " + fab2 + "，记录有'" + line + "' " + BattleView.DevLogHas(line) + "；悬停 '" + tip + "'";
            });
            MCheck("prize-fix-nofabric", "没有织物：衬垫又磨了、织物 0 → 按钮暗，悬停'没有韧棉织物。'", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                Ready(b);
                PzSetDurs(b, 10);
                b.Player.Fabrics = 0;
                BattleView.DevRedraw();
                string rows = BattleView.DevSkillMenuRows;
                string tip = BattleView.DevSkillTip(Loc.T("nightrun.skill.repair"));
                string want = Loc.T("nightrun.skill.why_repair_nofabric");
                bool ok = rows.Contains(Loc.T("nightrun.skill.row_repair", RunSession.Config.ArmorFixCost) + " 暗") && tip.Contains(want);
                return (ok ? "对" : "不对") + "：按钮 '" + rows + "'，悬停 '" + tip + "'（要'" + want + "'）";
            });
            MCheck("prize-fix-guard", "护甲格只有养鼠人护具（磨过）、地面有织物：战斗里没有'修理'这一行（护具只在店里修，看板 710）", () =>
            {
                RunSession.DevAbandonRoom();
                PzClearArmor();
                if (PzArmor(0, Abilities.RatGuardId, 60) == null) return "不对：" + _why;
                if (GameBridge.CountFabrics() <= 0 && PzFabric() == null) return "不对：地面放不下韧棉织物";
                RouteNode n = PzPlainNode();
                if (n == null || !GrEnter(n)) return "不对：进不了普通房";
                Battle b = RunSession.Current;
                Ready(b);
                BattleView.DevRedraw();
                string rows = BattleView.DevSkillMenuRows;
                bool ok = rows.Length > 0 && !rows.Contains(Loc.T("nightrun.skill.repair")) && b.Player.Fabrics >= 1;
                RunSession.DevAbandonRoom();
                return (ok ? "对" : "不对") + "：织物 " + b.Player.Fabrics + " 份，按钮 '" + rows + "'";
            });
            MCheck("prize-fix-sync", "护甲格一件衬垫加一件养鼠人护具，进房后把规则层耐久改成磨过的值、调同步，两件物品的标签当场等于规则层", () =>
            {
                RunSession.DevAbandonRoom();
                PzClearArmor();
                if (PzArmor(0, GearWindow.ArmorId, -1) == null) return "不对：" + _why;
                if (PzArmor(1, Abilities.RatGuardId, -1) == null) return "不对：" + _why;
                RouteNode n = PzPlainNode();
                if (n == null || !GrEnter(n)) return "不对：进不了普通房（" + _why + "）";
                Battle b = RunSession.Current;
                Ready(b);
                PzSetDurs(b, 40, 120);
                RunSession.SyncArmorTags();
                int[] pieces = b.ArmorPiecesOf(b.Player).Select(x => x.Dur).ToArray();
                GameItem l = GearWindow.ArmorIn(0), g = GearWindow.ArmorIn(1);
                int tag0 = l != null ? GameBridge.ArmorNow(l, RunSession.Config) : -1;
                int tag1 = g != null ? GameBridge.ArmorNow(g, RunSession.Config) : -1;
                RunSession.DevAbandonRoom();
                bool ok = pieces.Length == 2 && tag0 == pieces[0] && tag1 == pieces[1];
                return (ok ? "对" : "不对") + "：规则层 " + string.Join("、", pieces.Select(x => x.ToString()).ToArray()) + "，衬垫标签 " + tag0 + "，护具标签 " + tag1;
            });


            MCheck("prize-route-fix", "路线图上：织物拖到护甲格里耐久 0 的衬垫上修满，下一间房开局护甲值满；护具在路线图上不收", () =>
            {
                RunSession.DevAbandonRoom();
                PzClearArmor();
                GameItem l = PzArmor(0, GearWindow.ArmorId, 0);
                if (l == null) return "不对：" + _why;
                GameItem f = PzFabric();
                if (f == null) return "不对：地面放不下韧棉织物";
                bool may = f.MayTarget(l), can = f.CanTarget(l);
                string tip = GameBridge.DevTooltipText(l);
                bool hint = tip.Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                if (may && can) DevDrop(f, l);
                string dur = GameBridge.ArmorNow(l, RunSession.Config) + "/" + GameBridge.ArmorMax(l, RunSession.Config);
                Rules.Loadout st = RunSession.DevState;
                int stPiece = st != null && st.Worn != null && st.Worn.Length > 0 ? st.Worn[0].Dur : -1;

                GameItem g = PzArmor(1, Abilities.RatGuardId, 50);
                GameItem f2 = PzFabric();
                bool gMay = g != null && f2 != null && f2.MayTarget(g);
                bool gHint = g != null && GameBridge.DevTooltipText(g).Contains(Loc.T("nightrun.tip.armor_repair_hint"));
                if (g != null) { GameBridge.DevToGround(g); ProbeLog.Try("销毁", g.Destroy); }
                RouteNode n = PzPlainNode();
                if (n == null || !GrEnter(n)) return "不对：进不了普通房";
                Battle b = RunSession.Current;
                int hp = Battle.ArmorDurOf(b.Player), max = Battle.ArmorMaxOf(b.Player);
                RunSession.DevAbandonRoom();
                bool ok = may && can && hint && dur == "100/100" && stPiece == 100 && !gMay && !gHint && hp == 100 && max == 100;
                return (ok ? "对" : "不对") + "：衬垫 MayTarget " + may + "、CanTarget " + can + "，修前提示框有修理提示 " + hint + "，修后 " + dur + "，路线状态里那件 " + stPiece
                     + "；护具 MayTarget " + gMay + "（要 False）、提示框有修理提示 " + gHint + "（要 False）；下一间房护甲耐久 " + hp + "/" + max;
            });




            MCheck("prize-toggle-window", "原版 Mods 菜单里长夜的设置建得出（ModConfigWindow.Open 不报错）：有'自制头奖'一项、默认勾着", () =>
            {
                {
                    LoadedMod me = ModLoader.Mods == null ? null : ModLoader.Mods.FirstOrDefault(m => m != null && m.Manifest != null && m.Manifest.ID == NightRunMod.Id);
                    if (me == null) return "不对：ModLoader.Mods 里找不到长夜";
                    _pzCfgWin = ModConfigWindow.Open(me);
                    if (_pzCfgWin == null) return "不对：设置窗口建不出来";
                }
                {
                    ModConfig cfg = ModConfig.Find(NightRunMod.Id);
                    ConfigEntry e = cfg == null || cfg.Entries == null ? null : cfg.Entries.FirstOrDefault(x => x != null && x.Key == "own_prizes");
                    bool ok = e != null && Equals(e.BoxedDefault, true) && ModSettings.OwnPrizes;
                    string said = e == null ? "没有 own_prizes 这一项" : "own_prizes 默认 " + e.BoxedDefault + "、现在 " + e.BoxedValue;
                    if (_pzCfgWin != null) { ProbeLog.Try("关设置窗口", _pzCfgWin.Close); _pzCfgWin = null; }
                    return (ok ? "对" : "不对") + "：" + said + "（名字'" + Loc.T("nightrun.modcfg.own_prizes") + "'）";
                }
            });
            MCheck("prize-toggle-common", "设置里勾掉'自制头奖'、不放单独名单（看板 602：四间房共用 8 件）：鼠患难关房头奖是共用名单里的一件、掉了、记录写原版名字、缴获第一件是它、没有养鼠人护具", () =>
            {
                bool? was = ModSettings.DevSetOwnPrizes(false);
                if (was == null) return "不对：设置里没有'自制头奖'这一项";
                if (_pzOwnWas == null) _pzOwnWas = was;
                string err = GaGo(Sites.RatId);
                if (err != null) return err;
                RunSession.DevPrizeRoll = 0;
                if (!GaEnterBoss()) return "不对：" + _why;
                Battle b = RunSession.Current;
                string id = b.BossPrizeId; int pct = b.BossPrizePct;
                string[] list = Abilities.VanillaPrizeList(Sites.RatId, "normal");
                RunSession.DevPrizeRoll = -1;
                DevCmds.DownAll(false);
                BattleView.DevSettle();
                string name = id == null ? "" : GameBridge.VanillaItemName(id);
                bool gotLine = id != null && BattleView.DevLogHas(Loc.T("nightrun.log.boss_prize", name));
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                List<string> order = PzOrder();
                bool first = id != null && order.Count > 0 && order[0] == id;
                bool noOwn = !order.Contains(Abilities.RatGuardId);
                RunSession.DevCloseCapture();
                bool ok = list.Length == 8 && id != null && list.Contains(id) && pct >= 0 && b.BossPrizeWon && gotLine && first && noOwn;
                return (ok ? "对" : "不对") + "：名单 " + list.Length + " 件，头奖 " + (id ?? "空") + "，概率 " + pct + "，掉了 " + b.BossPrizeWon + "，原版名字 '" + name + "'，记录有'获得了' " + gotLine
                     + "，缴获出场顺序 " + (order.Count == 0 ? "（空）" : string.Join("、", order.ToArray()));
            });
            MCheck("prize-toggle-list", "勾掉'自制头奖'、临时给鼠患名单放一件消音器（silencer），掷数定死 0 → 掉消音器、记录写原版名字、缴获第一件是它", () =>
            {
                Abilities.DevSetVanillaPrizes(Sites.RatId, "normal", new[] { "silencer" });
                try
                {
                    ModSettings.DevSetOwnPrizes(false);
                    string err = GaGo(Sites.RatId);
                    if (err != null) return err;
                    RunSession.DevPrizeRoll = 0;
                    if (!GaEnterBoss()) return "不对：" + _why;
                    Battle b = RunSession.Current;
                    string id = b.BossPrizeId;
                    DevCmds.DownAll(false);
                    BattleView.DevSettle();
                    string name = GameBridge.VanillaItemName("silencer");
                    bool logLine = BattleView.DevLogHas(Loc.T("nightrun.log.boss_prize", name));
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    List<string> order = PzOrder();
                    bool first = order.Count > 0 && order[0] == "silencer";
                    RunSession.DevCloseCapture();
                    bool ok = id == "silencer" && b.BossPrizeWon && logLine && first && name != "silencer";
                    return (ok ? "对" : "不对") + "：头奖 " + (id ?? "空") + "，掉了 " + b.BossPrizeWon + "，原版名字 '" + name + "'，记录有'" + Loc.T("nightrun.log.boss_prize", name) + "' " + logLine
                         + "，缴获出场顺序 " + (order.Count == 0 ? "（空）" : string.Join("、", order.ToArray()));
                }
                finally { Abilities.DevSetVanillaPrizes(Sites.RatId, "normal", null); RunSession.DevPrizeRoll = -1; }
            });
            MCheck("prize-toggle-on", "勾回'自制头奖'（不重启）：再进鼠患难关房，头奖又是养鼠人护具", () =>
            {
                ModSettings.DevSetOwnPrizes(true);
                string err = GaGo(Sites.RatId);
                if (err != null) return err;
                if (!GaEnterBoss()) return "不对：" + _why;
                string id = RunSession.Current.BossPrizeId;
                RunSession.DevAbandonRoom();
                return (id == Abilities.RatGuardId && ModSettings.OwnPrizes ? "对" : "不对") + "：头奖 " + (id ?? "空") + "，设置读到 " + ModSettings.OwnPrizes;
            });

            MCheck("prize-cleanup", "收尾：护甲格清空，存档键改回开跑前的值", () =>
            {
                if (_pzOwnWas != null) { ModSettings.DevSetOwnPrizes(_pzOwnWas.Value); _pzOwnWas = null; }
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                PzClearArmor();
                foreach (GameItem it in _pzMade) if (it != null) ProbeLog.Try("无人测试 prize：销毁", it.Destroy);
                _pzMade.Clear();
                if (_pzScavKeyWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeScavKey, _pzScavKeyWas);
                if (_pzRatKeyWas >= 0) ModHelper.SetModDataInt(NightRunMod.Id, RunSession.PrizeRatKey, _pzRatKeyWas);
                return "对：存档键改回 " + _pzScavKeyWas + "、" + _pzRatKeyWas + "；存读档后两件物品和键还在：要读档重开场景，留给大 QA";
            });
        }
    }
}


namespace NightRun
{





    internal static partial class DevInspect
    {
        private static Container _rmBox;
        private static readonly List<GameItem> _rmItems = new List<GameItem>();

        private static int RmKey() { return ModHelper.GetModDataInt(NightRunMod.Id, RunSession.RemainsKey, 0); }

        private static void RmSetKey(int v) { ModHelper.SetModDataInt(NightRunMod.Id, RunSession.RemainsKey, v); }

        private static int RmCount()
        {
            Battle b = RunSession.Current;
            return b == null ? -1 : b.Containers.Count(c => c.Remains);
        }

        private static string RmContents()
        {
            Battle b = RunSession.Current;
            if (b == null) return "";
            Container r = b.Containers.FirstOrDefault(c => c.Remains);
            if (r == null) return "";
            return string.Join("、", RunSession.DevBoxLeft(r.Id).Select(x => x.Id + (x.Units > 1 ? "×" + x.Units : "")).ToArray());
        }

        private static string RmWant()
        {
            return string.Join("、", PredecessorRemains.Contents(RunSession.Config).Select(x => x.Id + (x.Units > 1 ? "×" + x.Units : "")).ToArray());
        }


        private static int RmGo(string site, bool insured, out string why)
        {
            why = "";
            if (!GnReset()) { why = _why; return -1; }
            if (insured)
            {
                if (!(BdDo(0, "现金", "set cash 5000") && BdDo(0, "开通保险", "set insurance on"))) { why = _why; return -1; }
            }
            string s;
            if (!RunSession.DevInsured(insured, out s) && insured) { why = "投保不成：" + s; return -1; }
            TargetBoard.DevTonight[site] = TonightKind.None;
            if (!RunSession.DevGo(site)) { why = "出发不了 " + site; return -1; }
            Refill();
            foreach (RouteNode n in RunSession.DevRoute.Nodes.Where(n => n.Layout != null && !n.IsCorridor && n.Kind != RoomKind.Rest))
                if (RunSession.DevEnterAny(n.Id))
                {
                    BattleView.DevSettle();
                    _roomOk = true;
                    _why = "";
                    return n.Id;
                }
            why = "一间房都进不去";
            return -1;
        }


        private static bool RmStand()
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return false;
            foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
            _rmBox = b.Containers.FirstOrDefault(c => c.Remains);
            if (_rmBox == null) return Fail("这间房没有遗骸");
            Pos stand;
            if (!Beside(b, _rmBox.Pos, out stand)) return Fail("遗骸旁边没有能站的格子");
            Teleport(b, stand);
            BattleView.DevReset();
            return true;
        }


        private static string RmOpen()
        {
            if (!RmStand()) return _why;
            if (!BattleView.DevDo(BattleAction.Search(_rmBox.Id))) return "搜不开";
            if (!LootWindow.IsOpen || LootWindow.Box != _rmBox.Id) return "搜了但窗口没开";
            _rmItems.Clear();
            _rmItems.AddRange(LootWindow.DevItems());
            return "";
        }


        private static void RmExtract()
        {
            LootWindow.Close();
            RunSession.DevAbandonRoom();
            _roomOk = false;
            RunSession.DevFinish();
        }


        private static void RmBackStep(string slug, bool goOut = true)
        {
            MCheck(slug, "结算窗口开着就点返回店铺", () =>
            {
                if (SummaryView.IsOpen) { SummaryView.DevBack(); return "对：点了返回店铺"; }
                return "对：没有结算窗口";
            }, 7f);
            if (goOut) DrGoOut(slug + "-out");
        }

        private static void AddRemainsSteps(bool reload)
        {
            _room = "remains";
            KeepAfterLeave = true;
            _rmBox = null;
            _rmItems.Clear();

            if (reload)
            {
                MCheck("rm-loaded", "读档后记录还是存档时的\"没有了\"；去鼠患第一间房没有遗骸", () =>
                {
                    RunSession.DevRemains = true;
                    int key = RmKey();
                    string why;
                    int id = RmGo(Sites.RatId, false, out why);
                    if (id < 0) return "不对：" + why;
                    int n = RmCount();
                    return (key == 1 && n == 0 ? "对" : "不对") + "：读档后记录 " + key + "（该是 1），#" + id + " 里遗骸 " + n + " 具（该是 0）";
                });
                MCheck("rm-reload-cleanup", "收尾", () => { RunSession.DevRemains = false; TargetBoard.DevTonight.Clear(); RunSession.DevAbandonRoom(); _roomOk = false; return "对：收尾"; });
                return;
            }


            MCheck("rm-first", "没记过：去鼠患，第一间房有一具、六样齐；同一趟别的房间没有；回到第一间还在", () =>
            {
                RunSession.DevRemains = true;
                RmSetKey(0);
                string why;
                int id = RmGo(Sites.RatId, false, out why);
                if (id < 0) return "不对：" + why;
                int n1 = RmCount();
                string got = RmContents(), want = RmWant();
                RunSession.DevAbandonRoom();
                int other = -2, n2 = -1;
                foreach (RouteNode n in RunSession.DevRoute.Nodes.Where(n => n.Id != id && n.Layout != null && !n.IsCorridor && n.Kind != RoomKind.Rest))
                    if (RunSession.DevEnterAny(n.Id)) { BattleView.DevSettle(); other = n.Id; n2 = RmCount(); break; }
                RunSession.DevAbandonRoom();
                if (!RunSession.DevEnterAny(id)) return "不对：回不到第一间";
                BattleView.DevSettle();
                int n3 = RmCount();
                _roomOk = true;
                return (n1 == 1 && got == want && n2 == 0 && n3 == 1 && RmContents() == want ? "对" : "不对") + "：#" + id + " 遗骸 " + n1 + " 具，里面 " + got
                    + "；另一间 #" + other + " 遗骸 " + n2 + "；回第一间 " + n3 + " 具";
            });
            _steps.Add(new Step
            {
                Slug = "rm-look", Name = "站到遗骸旁边，鼠标停在它上面", Pause = 0.5f,
                Look = "鼠患房间里多一具白骨靠着挎包，大小、画风和箱子、老鼠一致，不浮空、不出格；说明第一行'前辈遗骸'",
                Stage = () =>
                {
                    if (!RmStand()) return false;
                    BattleView.DevHover(_rmBox.Pos.X, _rmBox.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    string tip = BattleView.DevHoverInfo;
                    return (tip.Contains(Loc.T("nightrun.remains.tip_title")) ? "对" : "不对") + "：说明 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            for (int i = 1; i <= 3; i++)
            {
                int art = i;
                _steps.Add(new Step
                {
                    Slug = "rm-art" + art, Name = "遗骸换成第 " + art + " 张图", Pause = 0.5f,
                    Look = "白骨靠着挎包，大小、画风和箱子、老鼠一致，脚下影子对得上，不浮空、不出格",
                    Stage = () =>
                    {
                        RunSession.DevRemainsArt(art);
                        return RmStand();
                    },
                    Check = () => (Art.Get("nr_remains_" + art) != null ? "对" : "不对") + "：图 nr_remains_" + art + " 读到 " + (Art.Get("nr_remains_" + art) != null)
                });
            }
            _steps.Add(new Step
            {
                Slug = "rm-open", Name = "搜索遗骸", Pause = 0.5f,
                Look = "弹出容器窗口，标题'前辈遗骸'，格子装得下六件、盖着暗块揭晓；记录'搜索遗骸。'",
                LogTail = 3,
                Stage = () =>
                {
                    if (!RmStand()) return false;
                    return BattleView.DevDo(BattleAction.Search(_rmBox.Id)) || Fail("搜不开");
                },
                Check = () =>
                {
                    _rmItems.Clear();
                    if (LootWindow.IsOpen) _rmItems.AddRange(LootWindow.DevItems());
                    int want = 5 + RunSession.Config.RemainsBandages;
                    return (LootWindow.IsOpen && LootWindow.Box == _rmBox.Id && _rmItems.Count == want ? "对" : "不对") + "：窗口开着 " + LootWindow.IsOpen + "，里面 " + _rmItems.Count + " 件（该是 " + want + "）";
                }
            });
            Step wait = new Step { Slug = "rm-wait", Name = "等揭晓完（不截图）", Shot = false };
            wait.Stage = () =>
            {
                if (!LootWindow.IsOpen) return Fail("遗骸窗口没开着");
                wait.Pause = LootWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(wait);
            _steps.Add(new Step
            {
                Slug = "rm-shown", Name = "揭晓完：厨刀、铅管、旧的韧棉衬垫、2 卷绷带、瓶装水、挎包", Pause = 0.5f,
                Look = "六件都在窗口里、不出界不叠住；绷带显示 2",
                Stage = () => true,
                Check = () =>
                {
                    GameItem lining = _rmItems.FirstOrDefault(x => x.identifier == ArmorDefs.Lining);
                    int dur = lining != null ? GameBridge.ArmorNow(lining, RunSession.Config) : -1;
                    int rolls = _rmItems.Where(x => x.identifier == "bandage_item").Sum(x => Math.Max(1, x.unitCount));
                    bool ok = LootWindow.DevShown == 5 + RunSession.Config.RemainsBandages && LootWindow.DevPending == 0 && dur == RunSession.Config.RemainsLiningDur && rolls == RunSession.Config.RemainsBandages;
                    return (ok ? "对" : "不对") + "：露出 " + LootWindow.DevShown + "、没揭晓 " + LootWindow.DevPending + "；衬垫耐久 " + dur + "；绷带 " + rolls + " 卷；"
                        + string.Join("、", _rmItems.Select(x => x.identifier + "「" + x.name + "」").ToArray());
                }
            });

            MCheck("rm-extract", "拿走能拿的，撤离回店：记成\"没有了\"", () =>
            {
                int took = LootWindow.DevTakeAll();
                RmExtract();
                return (!RunSession.Active || SummaryView.IsOpen ? (RmKey() == 1 ? "对" : "不对") : "不对") + "：拿走 " + took + " 件；记录 " + RmKey() + "（该是 1）";
            }, 5f);
            RmBackStep("rm-extract-back");
            MCheck("rm-gone", "下一趟鼠患第一间房没有遗骸；接着没保险倒下", () =>
            {
                string why;
                int id = RmGo(Sites.RatId, false, out why);
                if (id < 0) return "不对：" + why;
                int n = RmCount();
                RunSession.DevDown();
                return (n == 0 ? "对" : "不对") + "：#" + id + " 遗骸 " + n + " 具（该是 0）";
            }, 8f);

            MCheck("rm-died", "倒下后记回\"有一具\"", () => (RmKey() == 0 ? "对" : "不对") + "：记录 " + RmKey() + "（该是 0）");
            RmBackStep("rm-died-back");

            MCheck("rm-open-die", "又有一具、只一具；搜开拿走，再倒下", () =>
            {
                string why;
                int id = RmGo(Sites.RatId, false, out why);
                if (id < 0) return "不对：" + why;
                int n = RmCount();
                string open = RmOpen();
                if (open != "") return "不对：" + open;
                int took = LootWindow.DevTakeAll();
                LootWindow.Close();
                RunSession.DevDown();
                return (n == 1 && took > 0 ? "对" : "不对") + "：#" + id + " 遗骸 " + n + " 具，拿走 " + took + " 件";
            }, 8f);
            MCheck("rm-lost", "倒下后：拿的东西丢了，记录还是\"有一具\"", () =>
            {
                var left = _rmItems.Where(x => !Gone(x)).Select(x => x.identifier + "（" + WhereDk(x) + "）").ToArray();
                return (left.Length == 0 && RmKey() == 0 ? "对" : "不对") + "：记录 " + RmKey() + "；还在的 " + (left.Length == 0 ? "没有" : string.Join("、", left));
            });
            RmBackStep("rm-lost-back");

            MCheck("rm-abandon", "下一趟还有一具、六样齐；搜开后放弃并返回", () =>
            {
                string why;
                int id = RmGo(Sites.RatId, false, out why);
                if (id < 0) return "不对：" + why;
                string got = RmContents();
                string open = RmOpen();
                if (open != "") return "不对：" + open;
                LootWindow.Close();
                RunSession.DevAbandonRoom();
                _roomOk = false;
                bool left = RunSession.DevAbandonRun();
                return (got == RmWant() && left && RmKey() == 0 ? "对" : "不对") + "：里面 " + got + "；放弃成了 " + left + "；记录 " + RmKey() + "（该是 0）";
            }, 5f);
            RmBackStep("rm-abandon-back");

            MCheck("rm-unopened", "下一趟还有；不开就撤离", () =>
            {
                string why;
                int id = RmGo(Sites.RatId, false, out why);
                if (id < 0) return "不对：" + why;
                int n = RmCount();
                RmExtract();
                return (n == 1 && RmKey() == 0 ? "对" : "不对") + "：#" + id + " 遗骸 " + n + " 具；撤离后记录 " + RmKey() + "（该是 0）";
            }, 5f);
            RmBackStep("rm-unopened-back");

            MCheck("rm-insured", "记成\"没有了\"，投保去拾荒客营地（第一间房没有遗骸）倒下", () =>
            {
                RmSetKey(1);
                string why;
                int id = RmGo(Sites.ScavId, true, out why);
                if (id < 0) return "不对：" + why;
                int n = RmCount();
                RmSetKey(0);
                int clean = RmCount();
                RmSetKey(1);
                RunSession.DevDown();
                return (n == 0 && clean == 0 ? "对" : "不对") + "：营地 #" + id + " 遗骸 " + n + " 具";
            }, 8f);
            MCheck("rm-insured-died", "倒下后记回\"有一具\"", () => (RmKey() == 0 ? "对" : "不对") + "：记录 " + RmKey() + "（该是 0）");
            RmBackStep("rm-insured-back");

            MCheck("rm-others", "记着\"有一具\"：营地、贼窝、黑帮的第一间房都没有", () =>
            {
                var seen = new List<string>();
                bool ok = true;
                foreach (string site in new[] { Sites.ScavId, Sites.DenId, Sites.CartelId })
                {
                    string why;
                    int id = RmGo(site, false, out why);
                    if (id < 0) { seen.Add(site + "：没进成（" + why + "）"); if (site != Sites.CartelId) ok = false; continue; }
                    int n = RmCount();
                    if (n != 0) ok = false;
                    seen.Add(site + " #" + id + " 遗骸 " + n);
                }
                return (ok && RmKey() == 0 ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
            });

            MCheck("rm-home", "结束这一趟回店", () => { RmExtract(); return "对：结束了"; }, 5f);
            RmBackStep("rm-home-back", false);
            MCheck("rm-save", "记成\"没有了\"存档，再把内存里改回\"有一具\"", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                RmSetKey(1);
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·遗骸] " + t), out saved);
                RmSetKey(0);
                RunSession.DevRemains = false;
                TargetBoard.DevTonight.Clear();
                return (saved ? "对" : "不对") + "：存档：" + s;
            });
        }
    }
}

namespace NightRun
{








    internal static partial class DevInspect
    {
        private static void AddTonightSteps()
        {
            _room = "tonight";
            KeepAfterLeave = false;


            MCheck("tonight-today", "今天的报纸和三个地点自然抽到的情况；同一晚读两次、重画一次都一样", () =>
            {
                TargetBoard.DevTonight.Clear();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                HashSet<string> news = TargetBoard.TodayNews();
                var parts = new List<string>();
                bool same = true;
                foreach (string site in new[] { Sites.RatId, Sites.ScavId, Sites.DenId })
                {
                    LocationCard card = TargetBoard.ById(site);
                    string n1, n2;
                    TonightKind a = TargetBoard.TonightOf(card, RunSession.Config, out n1);
                    TonightKind b = TargetBoard.TonightOf(card, RunSession.Config, out n2);
                    RunSession.DevBoardSelect(site);
                    string drawn = TargetBoard.DevTonightLast;
                    bool ok = a == b && n1 == n2 && drawn.StartsWith(site + "=" + Tonight.KeyOf(a));
                    if (!ok) same = false;
                    parts.Add(card.Name + " " + Tonight.KeyOf(a) + (n1 != null ? "（" + n1 + "）" : "") + "，画的是 " + drawn);
                }
                return (same ? "对" : "不对") + "：今天报纸上的事件 [" + string.Join(", ", news.ToArray()) + "]（第 " + (StoreStation.Instance != null ? StoreStation.Instance.dayCounter : -1) + " 天）；" + string.Join("；", parts.ToArray());
            });
            MCheck("tonight-board-all", "每个地点每条情况：情报'今晚'一行的名字、悬停说明、起因", () =>
            {
                var bad = new List<string>();
                int n = 0;
                foreach (string site in new[] { Sites.RatId, Sites.ScavId, Sites.DenId })
                {
                    var kinds = new List<TonightKind> { TonightKind.None };
                    foreach (Tonight.Def d in Tonight.All) if (Tonight.At(d, site)) kinds.Add(d.Kind);
                    foreach (TonightKind k in kinds)
                    {
                        TargetBoard.DevTonight[site] = k;
                        RunSession.DevBoardSelect(site);
                        n++;
                        string name = TargetBoard.TonightName(k);
                        bool row = TargetBoard.DevTexts.Contains("情报 今晚｜" + name);
                        string tip = TargetBoard.DevTonightHover();
                        Tonight.Def d = Tonight.Of(k);
                        bool tipOk = k == TonightKind.None ? tip == null : !string.IsNullOrEmpty(tip) && !tip.Contains("nightrun.") && (d.News == null) == !tip.Contains("起因");

                        if (site == Sites.RatId && tip != null && tip.Contains("个人")) tipOk = false;
                        if (!row || !tipOk) bad.Add(site + " " + Tonight.KeyOf(k) + "：行 " + row + "，说明 '" + (tip ?? "(无)").Replace("\n", " / ") + "'");
                    }
                }
                TargetBoard.DevTonight.Clear();
                bool fits = TargetBoard.DevFits && !TargetBoard.DevLayout.Contains("!!");
                return (bad.Count == 0 && fits ? "对" : "不对") + "：查了 " + n + " 种，错 " + bad.Count + (bad.Count > 0 ? "：" + string.Join("；", bad.ToArray()) : "") + "；" + TargetBoard.DevLayout;
            });
            BoardShot(Sites.DenId, TonightKind.GunBuyers, "tonight-board-den", "贼窝、高价收枪，指着'今晚'",
                "情报六行，最后一行'今晚 … 高价收枪'（黄字）；大图上下比原来各少一窄条；指着它的说明框写革命军高价收枪、拿手枪的改用铅管，最后一句'起因：报纸上的“武器需求增加”'；说明框没出窗口；窗口底边没压住背包窗口");
            BoardShot(Sites.ScavId, TonightKind.Barter, "tonight-board-scav", "拾荒客营地、换吃喝的人，指着'今晚'",
                "'今晚 … 换吃喝的人'；说明写无人喝问、给食物或水换小物品、翻私人物品被看见仍有敌意，起因是一条缺食物或缺水的报纸标题");
            BoardShot(Sites.RatId, TonightKind.None, "tonight-board-rat", "鼠患储藏区、今晚无",
                "'今晚 … 无'（白字），没有说明框；六行都在'情报'一块里，'出发'按钮没被挤下去");
            BoardShot(Sites.RatId, TonightKind.Sparse, "tonight-board-rat-sparse", "鼠患储藏区、稀稀拉拉，指着'今晚'",
                "'今晚 … 稀稀拉拉'；说明写比平时少 2 只老鼠（不是 2 个人）、一部分东西被拖走了、货物少一箱");


            foreach (string site in new[] { Sites.RatId, Sites.ScavId, Sites.DenId })
            {
                var kinds = new List<TonightKind> { TonightKind.None };
                foreach (Tonight.Def d in Tonight.All) if (Tonight.At(d, site)) kinds.Add(d.Kind);
                foreach (TonightKind k in kinds)
                {
                    string s = site; TonightKind kk = k;
                    MCheck("tonight-fx-" + site.Replace("nightrun.", "") + "-" + Tonight.KeyOf(k), Sites.NameOf(site) + "，" + Tonight.KeyOf(k) + "：出发、每间房进一次", () => EffectCheck(s, kk));
                }
            }

            foreach (string site in new[] { Sites.RatId, Sites.DenId })
            {
                string s = site;
                MCheck("tonight-sparse-hint-" + site.Replace("nightrun.", ""), Sites.NameOf(site) + "，稀稀拉拉：搜被清空的那只箱子，弹'被带走'的提示", () => SparseHintCheck(s));
            }


            FxShot("tonight-in-blackout", Sites.DenId, TonightKind.Blackout, "贼窝、停电，进一间有小偷的房，指着一个没发现你的小偷",
                "画面整体比平时暗；指着的小偷黄色视野比平时小一圈（察觉 3 格）；战斗记录照常", (b, n) =>
                {
                    var watch = b.Units.Where(u => !u.IsAlly && !u.Pest && u.Mood == Mood.Unaware).ToList();
                    if (watch.Count == 0) return "不对：没有没发现你的人";

                    bool hadLight = b.LightOn;
                    b.Player.UtilityLight = false;
                    for (int h = 0; h < b.Player.Hands.Length; h++) if (b.Player.Hands[h] != null && b.Player.Hands[h].Lights) b.Player.Hands[h] = null;


                    Unit t = null;
                    int dark = 0, lit = 0;
                    var all = new List<string>();
                    foreach (Unit u in watch)
                    {
                        int d0 = b.VisionOf(u).Count;
                        b.Dark = false; int l0 = b.VisionOf(u).Count; b.Dark = true;
                        all.Add("#" + u.Id + " " + d0 + "/" + l0);
                        if (t == null || l0 - d0 > lit - dark) { t = u; dark = d0; lit = l0; }
                    }
                    BattleView.DevRedraw();
                    BattleView.DevHover(t.Pos.X, t.Pos.Y);
                    return (b.Dark && !b.LightOn && dark < lit ? "对" : "不对") + "：停电 " + b.Dark + "，指着 #" + t.Id + "，能看见你的格子 " + dark + " 格（不停电时 " + lit + " 格；这间没发现你的人停电/不停电 " + string.Join("、", all.ToArray()) + "；原来开着灯 " + hadLight + "，这一张拿掉了）；画面压暗 " + BattleView.Ambient;
                }, n => n.Layout != null && Tonight.Count(n.Layout, "tkgG") > 0);
            FxShot("tonight-in-mob", Sites.DenId, TonightKind.MobJustice, "贼窝、私刑过后，进少了小偷的那间",
                "所有小偷一开局都朝着你（敌对，没有黄色视野）；战斗记录有'私刑过后，此处的人已有防备。'；人比布局少", (b, n) =>
                {
                    int unaware = b.Units.Count(u => !u.IsAlly && !u.Pest && u.Mood == Mood.Unaware);
                    bool log = BattleView.DevLogHas("私刑过后");
                    return (unaware == 0 && log && b.TonightRemoved == n.TonightFewer ? "对" : "不对") + "：没发现你的人 " + unaware + "（预期 0），记录有那句 " + log + "，拿掉 " + b.TonightRemoved + " 人（预期 " + n.TonightFewer + "）";
                }, n => n.TonightFewer > 0);
            FxShot("tonight-in-armed", Sites.DenId, TonightKind.Armed, "贼窝、全副武装，进换了枪的那间",
                "比布局多拿枪的小偷（头上开枪、找射界一类的图标在他们翻脸后才有；没发现你时看人物手里的枪）", (b, n) =>
                {

                    int guns = b.Units.Count(u => !u.IsAlly && u.Gun != null && !Battle.IsGrunt(u));
                    int gruntGuns = b.Units.Count(u => Battle.IsGrunt(u) && u.Gun != null);
                    int want = Tonight.Count(n.Layout, Tonight.Pistols) + n.TonightToGun;
                    return (guns == want && n.TonightToGun > 0 ? "对" : "不对") + "：拿枪的 " + guns + " 人（布局 " + Tonight.Count(n.Layout, Tonight.Pistols) + " + 换的 " + n.TonightToGun + "；另加的莽夫里拿枪的 " + gruntGuns + " 人不算）";
                }, n => n.TonightToGun > 0);
            FxShot("tonight-in-pickpockets", Sites.DenId, TonightKind.Pickpockets, "贼窝、扒手出门了，进有人要回来的那间，结束回合直到有人回来",
                "入口附近站着一个刚回来的小偷，头上飘过'归来'；战斗记录'小偷N从入口回来了。'；之后放倒他，缴获里有他带的货（核对写件数）", (b, n) =>
                {
                    for (int i = 0; i < 8 && b.ReturnersArrived == 0 && !b.IsOver; i++)
                    {
                        b.Player.AP = 0;
                        BattleView.DevDo(BattleAction.EndTurn());
                        BattleView.DevSettle();
                    }
                    Unit r = b.Units.FirstOrDefault(u => u.CarriesGoods);
                    bool log = BattleView.DevLogHas("从入口回来了");
                    string capture = "（没回来，不试缴获）";
                    if (r != null)
                    {
                        BattleView.DevPanOn(r.Pos);
                        var copy = b.Clone(1);
                        Unit rc = copy.Find(r.Id);
                        rc.Down = true; rc.Body = BodyState.Unconscious;
                        bool opened = RunSession.DevOpenCapture(copy);
                        capture = "放倒后缴获窗口 " + opened + "，" + RunSession.DevCaptureCount + " 件";
                        RunSession.DevCloseCapture();
                    }
                    return (r != null && log && RunSession.DevCaptureCount >= RunSession.Config.TonightCarried ? "对" : "不对") + "：第 " + b.Round + " 回合回来 " + b.ReturnersArrived + " 人，"
                        + (r != null ? "#" + r.Id + " 在 " + r.Pos + "（入口 " + b.Entry + "）" : "没人回来") + "，记录 " + log + "；" + capture;
                }, n => n.TonightReturners > 0);
            FxShot("tonight-in-barter", Sites.ScavId, TonightKind.Barter, "拾荒客营地、换吃喝的人，进一间有两个以上人的房，先当作地面已满给一个人一份食物，再走到另一个人旁边给一份",
                "所有拾荒客头上是'交易'图标（没发现你的人照样有黄色视野）；你旁边那个人收了食物、头上换成放行，记录'已将物品给予…''…换给你…'（地面有空是'已放到地面'，地面满了是'地面已满，离开此处后放入缴获'）", (b, n) =>
                {
                    int heads = b.Units.Count(u => !u.IsAlly && !u.Pest && u.Barters);
                    var parts = new List<string>();
                    bool ok = true;

                    Unit t1 = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Pest && u.Barters);
                    if (t1 == null) return "不对：没有肯换的人";
                    RunSession.DevBarterGroundFull = true;
                    string r1;
                    try { r1 = GiveFood(b, t1); }
                    finally { RunSession.DevBarterGroundFull = false; }
                    bool held = RunSession.DevLastBarter != null && BattleView.BarterHeld && RunSession.DevBarterHeldCount == 1 && !t1.Barters && LastLog().Contains("换给你") && LastLog().Contains("放入缴获");
                    ok &= held;

                    bool opened = RunSession.DevOpenCapture(b.Clone(1));
                    int inWin = RunSession.DevCaptureCount;
                    RunSession.DevCloseCapture();
                    bool capOk = opened && inWin == 1 && RunSession.DevBarterHeldCount == 0;
                    ok &= capOk;
                    parts.Add("#" + t1.Id + "（当作地面已满）" + r1 + "，留着 " + held + "；缴获窗口开了 " + opened + "、里面 " + inWin + " 件（预期 1）");

                    Unit t2 = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Pest && u.Barters && u != t1);
                    if (t2 == null) { ok = false; parts.Add("没有第二个肯换的人"); }
                    else
                    {
                        string r2 = GiveFood(b, t2);
                        bool ground = RunSession.DevLastBarter != null && !BattleView.BarterHeld && LastLog().Contains("换给你") && LastLog().Contains("已放到地面");
                        bool held2 = RunSession.DevLastBarter != null && BattleView.BarterHeld && RunSession.DevBarterHeldCount == 1;
                        ok &= (ground || held2) && !t2.Barters;
                        parts.Add("#" + t2.Id + "（照实际地面）" + r2 + "，" + (ground ? "放到地面" : held2 ? "地面满了、留着进缴获" : "两条都没走"));
                        if (held2) { RunSession.DevOpenCapture(b.Clone(1)); RunSession.DevCloseCapture(); }
                    }
                    return (ok ? "对" : "不对") + "：肯换的 " + heads + " 人；" + string.Join("；", parts.ToArray()) + "；" + string.Join(" / ", BattleView.DevLogTail(4).ToArray());
                }, n => n.Layout != null && Tonight.Count(n.Layout, "sw") + n.TonightExtra >= 2);
            MCheck("tonight-cleanup", "收尾：清掉强制的情况、回到目标板", () =>
            {
                TargetBoard.DevTonight.Clear();
                RunSession.DevAbandonRoom();
                return RunSession.DevStage("board", 0) ? "对：回到目标板" : "不对：摆不回目标板";
            });
        }

        private static string LastLog() { List<string> l = BattleView.DevLogTail(1); return l.Count > 0 && l[0] != null ? l[0] : ""; }


        private static string GiveFood(Battle b, Unit t)
        {
            Pos spot = new Pos(-1, -1);
            foreach (Pos st in b.Grid.Steps)
            {
                Pos q = t.Pos + st;
                if (b.Grid.InBounds(q) && b.Grid.Walkable(q) && !b.IsOccupied(q)) { spot = q; break; }
            }
            if (spot.X < 0) return "他旁边没空地";
            b.Player.Pos = spot;
            b.Player.AP = RunSession.Config.ActionPoints;
            if (b.Player.Items[(int)ItemKind.Food] <= 0) b.Player.Items[(int)ItemKind.Food] = 1;
            BattleView.DevRedraw();
            RunSession.DevLastBarter = null;
            bool gave = BattleView.DevDo(BattleAction.Give(t.Id, ItemKind.Food));
            BattleView.DevSettle();
            return "给了 " + gave + "，换来 " + (RunSession.DevLastBarter ?? "(没有)") + "，他还肯换 " + t.Barters + "（预期 False）";
        }


        private static void BoardShot(string site, TonightKind k, string slug, string name, string look)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    TargetBoard.DevTonight[site] = k;
                    if (!RunSession.DevBoardSelect(site)) return Fail("选不了地点");
                    string tip = TargetBoard.DevTonightHover();
                    _note = TargetBoard.DevTonightLast;
                    return true;
                },
                Check = () =>
                {
                    string name2 = TargetBoard.TonightName(k);
                    bool row = TargetBoard.DevTexts.Contains("情报 今晚｜" + name2);
                    bool clear;
                    string screen = TargetBoard.DevScreen(out clear);
                    bool fits = TargetBoard.DevFits && clear;
                    string tip = k == TonightKind.None ? null : TipBox.DevLast;
                    bool ok = row && fits && (k == TonightKind.None || (!string.IsNullOrEmpty(tip) && tip.Contains(TargetBoard.TonightTip(k, site, Tonight.Of(k).News != null ? Tonight.Of(k).News[0] : null, RunSession.Config).Split('\n')[0])));
                    return (ok ? "对" : "不对") + "：'今晚'行 " + row + "（" + name2 + "），说明框 '" + (tip ?? "(无)").Replace("\n", " / ") + "' 在 " + TipBox.DevLastAt + "；" + TargetBoard.DevLayout + "；" + screen;
                }
            });
        }


        private static void FxShot(string slug, string site, TonightKind k, string name, string look, Func<Battle, RouteNode, string> check, Func<RouteNode, bool> pick)
        {
            RouteNode node = null;
            string result = null;
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, LogTail = 4,
                Stage = () =>
                {
                    if (!GoWith(site, k)) return false;
                    Route r = RunSession.DevRoute;
                    node = null;
                    foreach (RouteNode n in Tonight.Order(r)) if (pick(n)) { node = n; break; }
                    if (node == null) return Fail("这条路线上没有合适的房间（" + r.MapId + "）");
                    if (!RunSession.DevEnterAny(node.Id)) return Fail("进不了 #" + node.Id);
                    BattleView.DevSettle();
                    result = null;
                    ProbeLog.Try("巡检：" + slug, () => result = check(RunSession.Current, node));
                    BattleView.DevRedraw();
                    _note = Tonight.KeyOf(k) + " #" + node.Id;
                    return true;
                },
                Check = () => result ?? "不对：核对时出错（看日志）"
            });
        }


        private static bool GoWith(string site, TonightKind k)
        {
            RunSession.DevAbandonRoom();
            RunSession.DevCloseCapture();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[site] = k;
            if (!RunSession.DevGo(site)) return Fail("出发不了（" + site + "）");
            if (RunSession.DevRoute == null || RunSession.DevRoute.Tonight != k) return Fail("路线上的情况不对：" + (RunSession.DevRoute != null ? Tonight.KeyOf(RunSession.DevRoute.Tonight) : "没有路线"));
            Refill();
            return true;
        }


        private static void Refill()
        {
            Rules.Loadout s = RunSession.DevStateNow;
            if (s == null) return;
            s.Hp = -1;
            if (s.Needs != null) RunSession.DevStartNeeds();
        }





        private static string SparseHintCheck(string site)
        {
            if (!GoWith(site, TonightKind.Sparse)) return "不对：" + _why;
            Route r = RunSession.DevRoute;
            RouteNode room = null;
            int idx = -1;
            foreach (RouteNode n in r.Nodes)
            {
                if (n.Boxes == null || n.Layout == null) continue;
                List<bool> marks = BoxLoot.Marks(n.Layout);
                for (int i = 0; i < n.Boxes.Count && i < marks.Count && room == null; i++)
                    if (!marks[i] && n.Boxes[i].Count == 0) { room = n; idx = i; }
                if (room != null) break;
            }
            if (room == null) return "不对：稀稀拉拉没有清空的箱子";
            string text = Loc.T(site == Sites.RatId ? "nightrun.log.box_taken_tonight_rat" : "nightrun.log.box_taken_tonight");
            Refill();
            if (!RunSession.DevEnterAny(room.Id)) return "不对：#" + room.Id + " 进不去";
            try
            {
                Battle b = RunSession.Current;
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                Container box = b.Containers.Find(c => c.Id == idx);
                if (box == null) return "不对：#" + room.Id + " 找不到箱子 " + idx;
                Pos stand;
                if (!Beside(b, box.Pos, out stand)) return "不对：#" + room.Id + " 箱子 " + idx + " 旁边没地方站";
                Teleport(b, stand);
                BattleView.DevReset();
                BattleView.DevDo(BattleAction.Search(box.Id));
                int at = BattleView.DevLogIndex(text);
                bool open = LootWindow.IsOpen && LootWindow.Box == box.Id;
                int inside = LootWindow.IsOpen ? LootWindow.DevShown + LootWindow.DevPending : -1;
                if (LootWindow.IsOpen) LootWindow.Close();

                string other = "这间房没有别的有东西的箱子，没对照";
                bool otherOk = true;
                Container full = b.Containers.Find(c => c.Id != idx && RunSession.DevBoxLeft(c.Id).Count > 0);
                if (full != null && Beside(b, full.Pos, out stand))
                {
                    Teleport(b, stand);
                    BattleView.DevReset();
                    string searched = Loc.T("nightrun.log.searched");
                    int s1 = BattleView.DevLogIndex(searched);
                    BattleView.DevDo(BattleAction.Search(full.Id));
                    int s2 = BattleView.DevLogIndex(searched);
                    if (s2 <= s1) return "不对：对照那只有东西的箱子 " + full.Id + " 没搜成（'搜索箱子'行 " + s1 + " → " + s2 + "）";

                    int at2 = BattleView.DevLogIndex(text);
                    otherOk = at2 == at;
                    other = "有东西的箱子 " + full.Id + " 搜了" + (otherOk ? "没出这句" : "也出了这句（第 " + at2 + " 行）");
                    if (LootWindow.IsOpen) LootWindow.Close();
                }
                bool ok = at >= 0 && open && inside == 0 && otherOk;
                return (ok ? "对" : "不对") + "：#" + room.Id + " 箱子 " + idx + "，战斗记录'" + text + "'在第 " + at + " 行（预期 >= 0）；箱子窗口开着 " + open + "；里面 " + inside + " 件（预期 0）；" + other;
            }

            finally { BattleView.DevSettle(); RunSession.DevAbandonRoom(); }
        }


        private static string EffectCheck(string site, TonightKind k)
        {
            if (!GoWith(site, k)) return "不对：" + _why;
            Route r = RunSession.DevRoute;
            RulesConfig c = RunSession.Config;
            var bad = new List<string>();
            var rooms = new List<string>();
            int extra = 0, fewer = 0, toGun = 0, toPipe = 0, back = 0, rats = 0;
            foreach (RouteNode n in r.Nodes)
            {
                extra += n.TonightExtra; fewer += n.TonightFewer; toGun += n.TonightToGun; toPipe += n.TonightToPipe; back += n.TonightReturners; rats += n.TonightRats;
                if (n.Layout == null || n.Kind == RoomKind.Rest) continue;
                Refill();
                if (!RunSession.DevEnterAny(n.Id)) { bad.Add("#" + n.Id + " 进不去"); continue; }
                Battle b = RunSession.Current;
                bool holes = b.Holes.Count > 0;
                int people = b.Units.Count(u => !u.IsAlly && !Battle.IsGrunt(u) && StandingPeople.Of(u.Kind) == null) + b.Reinforcements + b.Holes.Count(h => h.Pending);
                int basePeople = MapFoes.Heads(n.Layout) + (holes ? n.Layout.Reinforcements + n.Extra - n.TonightRats : 0);
                int normalFewer = b.NormalFewerFor(r.SiteId ?? site, n.BudgetGuns);
                int wantPeople = basePeople + n.TonightExtra + (holes ? n.TonightRats : 0) - n.TonightFewer - normalFewer;
                int guns = b.Units.Count(u => !u.IsAlly && u.Gun != null && !Battle.IsGrunt(u));

                int layoutGuns = Tonight.Count(n.Layout, Tonight.Pistols);
                int gunsCut = Math.Min(layoutGuns, Math.Max(0, n.TonightFewer + normalFewer - (MapFoes.Heads(n.Layout) - layoutGuns)));
                int wantGuns = layoutGuns + n.TonightToGun - n.TonightToPipe - gunsCut;
                int unaware = b.Units.Count(u => !u.IsAlly && !u.Pest && u.Mood == Mood.Unaware);
                bool dark = k == TonightKind.Blackout || k == TonightKind.LowerBlackout;
                string line = "#" + n.Id + " 人 " + people + "/" + wantPeople + " 枪 " + guns + "/" + wantGuns + " 没发现你 " + unaware + " 停电 " + b.Dark + " 交易 " + b.Barter + " 回来 " + b.ReturnersLeft;
                rooms.Add(line);

                if (!n.Boss && people != wantPeople) bad.Add(line + "：人数不对");
                if (!n.Boss && guns != wantGuns) bad.Add(line + "：枪数不对");
                if (b.Dark != dark) bad.Add(line + "：停电不对");
                if (!n.Boss && k == TonightKind.MobJustice && unaware > 0) bad.Add(line + "：私刑过后还有没发现你的人");

                if (!n.Boss && b.Barter != (k == TonightKind.Barter)) bad.Add(line + "：交易不对");
                if (!n.Boss && k == TonightKind.Barter && b.Units.Any(u => Battle.JoinsBarter(u) && !u.Barters)) bad.Add(line + "：有人不肯换");
                if (b.ReturnersLeft != n.TonightReturners) bad.Add(line + "：回来的人数不对");
                RunSession.DevAbandonRoom();
            }

            string want = "";
            switch (k)
            {
                case TonightKind.Crowded: if (extra + rats != c.TonightCrowd) want = "多 " + (extra + rats) + " 人（预期 " + c.TonightCrowd + "）"; break;
                case TonightKind.Sparse: if (fewer != c.TonightCrowd) want = "少 " + fewer + " 人（预期 " + c.TonightCrowd + "）"; break;
                case TonightKind.Armed: case TonightKind.NewGuns: if (toGun != c.TonightArmed) want = "换枪 " + toGun; break;
                case TonightKind.GunBuyers: if (toPipe != c.TonightGunsSold) want = "收枪 " + toPipe; break;
                case TonightKind.MobJustice: if (fewer != c.TonightLynched) want = "少 " + fewer; break;
                case TonightKind.Pickpockets: if (fewer != c.TonightOut || back != c.TonightOut) want = "少 " + fewer + "、回来 " + back; break;
                case TonightKind.Barter: if (extra != c.TonightTraders) want = "多 " + extra; break;
                case TonightKind.Relief: if (extra != c.TonightReliefPeople) want = "多 " + extra; break;
                case TonightKind.FreshTrash: if (rats != c.TonightRats) want = "老鼠多 " + rats; break;
                case TonightKind.None: if (extra + fewer + toGun + toPipe + back + rats != 0) want = "无却改了人"; break;
            }
            if (want != "") bad.Add("整趟：" + want);

            string boxes = "";
            if (k == TonightKind.FreshTrash || k == TonightKind.Relief)
            {
                string[] list = k == TonightKind.FreshTrash ? Tonight.TrashMaterials : Tonight.ReliefGoods;
                RouteNode core = r.Nodes.FirstOrDefault(n => n.Vault);
                bool has = core != null && core.Boxes != null && core.Boxes.Any(bx => bx.Any(i => list.Contains(i.Id)));
                boxes = "核心房（营地是私藏间）箱子里有多的那件 " + has;
                if (!has) bad.Add(boxes);
            }
            else if (k == TonightKind.Sparse)
            {
                int empty = 0;
                foreach (RouteNode n in r.Nodes)
                {
                    if (n.Boxes == null) continue;
                    List<bool> marks = BoxLoot.Marks(n.Layout);
                    for (int i = 0; i < n.Boxes.Count && i < marks.Count; i++) if (!marks[i] && n.Boxes[i].Count == 0) empty++;
                }
                boxes = "清空的箱子 " + empty;
                if (empty < 1) bad.Add(boxes);
            }
            return (bad.Count == 0 ? "对" : "不对") + "：图 " + r.MapId + "，" + Tonight.KeyOf(k) + "；" + (bad.Count > 0 ? "错：" + string.Join("；", bad.ToArray()) + "｜" : "") + string.Join("；", rooms.ToArray()) + (boxes != "" ? "；" + boxes : "");
        }
    }
}
#endif
