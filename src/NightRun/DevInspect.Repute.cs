
#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

#if !NR_RELEASE


namespace NightRun
{







    internal static partial class DevInspect
    {
        private static void AddRepute(bool spot)
        {
            _room = spot ? "repute-spot" : "repute-calm";
            string tag = spot ? "被发现过再偷" : "没被发现地偷";

            MCheck(_room, "拾荒营地一间私人房：" + (spot ? "警觉条涨满被发现，" : "不碰警觉条，") + "拿走一件货，离开，" + (spot ? "" : "进难关房让人打到，离开，") + "结算", () =>
            {
                string err0 = ProbeLog.LastError;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.ScavId), new string[0]);
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                string owner = RunSession.DevOwner;
                if (owner == null) return "不对：拾荒营地没有失主，测不了盗窃";
                RouteNode node = Tonight.Order(RunSession.DevRoute).FirstOrDefault(n => n.Layout != null && n.Layout.Private && n.Kind != RoomKind.Rest);
                if (node == null) return "不对：路线上没有私人区域的房间";
                if (!GrEnter(node)) return "不对：" + _why;
                Battle b = RunSession.Current;
                if (b == null || !b.Private) return "不对：进了房间但不是私人区域（战斗 " + (b != null) + "）";
                if (!Ready(b)) return "不对：" + _why;
                var sb = new System.Text.StringBuilder();
                sb.Append("#" + node.Id + " " + node.Kind + "，开局已被发现 " + b.Stats.Spotted + " 次（要 0）");
                bool ok = b.Stats.Spotted == 0 && !RunSession.DevSpotted;

                if (spot)
                {
                    bool set;
                    string s = DevCmds.SetAlert(19, 0, out set);
                    if (!set) return "不对：" + sb + "；" + s;
                    BattleView.DevDo(BattleAction.EndTurn());
                    BattleView.DevSettle();
                    ok &= b.Stats.Spotted > 0;
                    sb.Append("；警觉条摆到 19 后结束回合，被发现 " + b.Stats.Spotted + " 次（要 ≥ 1）");
                }

                RunSession.DevLoadoutClearGround();
                string why;
                GameItem it = RunSession.DevTakeStolen("shotgun", out why);
                if (it == null) return "不对：" + sb + "；拿不到货：" + why;
                long value = RunSession.DevStolenValue;
                ok &= value > 0;
                sb.Append("；拿走 shotgun，盗窃累计价值 " + value);

                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                bool left = RunSession.Current == null;
                ok &= left;
                sb.Append("；离开房间 " + left);
                if (!left) return "不对：" + sb;

                bool spottedRun = RunSession.DevSpotted;
                ok &= spottedRun == spot;
                sb.Append("；这一趟记成被发现过 " + spottedRun + "（预期 " + spot + "）");


                if (!spot)
                {
                    if (!GaEnterBoss()) return "不对：" + sb + "；" + _why;
                    Battle boss = RunSession.Current;
                    for (int i = 0; i < 8 && boss.Stats.Spotted == 0 && !boss.IsOver; i++)
                    {
                        Ready(boss);
                        BattleView.DevDo(BattleAction.EndTurn());
                        BattleView.DevSettle();
                    }
                    if (boss.IsOver || boss.Stats.Spotted == 0) return "不对：" + sb + "；难关房里 8 回合没人打到你（发现 " + boss.Stats.Spotted + "，结束 " + boss.IsOver + "），测不了";
                    int now;
                    RunSession.RepNow(boss).Final.TryGetValue(owner, out now);
                    ok &= now == 0;
                    sb.Append("；难关房里被发现 " + boss.Stats.Spotted + " 次，右栏这时 " + Aftermath.FactionName(owner) + " " + now + "（要 0）");
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    RunSession.DevCloseCapture();
                    if (RunSession.Current != null) return "不对：" + sb + "；离不开难关房";
                    ok &= !RunSession.DevSpotted;
                    sb.Append("；离开后记成被发现过 " + RunSession.DevSpotted + "（要 False）");
                }

                RunSession.DevFinish();
                bool settled = !RunSession.Active && ProbeLog.LastError == err0;
                ok &= settled;
                sb.Append("；结算 " + (settled ? "正常收尾" : "没收尾或有报错：" + ProbeLog.LastError));


                RulesConfig cfg = RunSession.DevCfg;
                long n = (value + cfg.RepTheftValuePer - 1) / cfg.RepTheftValuePer;
                if (n > cfg.RepTheftMax) n = cfg.RepTheftMax;
                int want = spot ? -(int)n : 0;
                int got = RunSession.DevTheftRep, applied = RunSession.DevRepAppliedFor(owner);
                ok &= got == want;

                ok &= spot ? applied < 0 : applied == 0;
                sb.Append("；" + tag + "：盗窃扣 " + got + "（预期 " + want + "，货值 " + value + "，每 " + cfg.RepTheftValuePer + " 点 1，最多 " + cfg.RepTheftMax + "），"
                    + Aftermath.FactionName(owner) + " 声望实际变 " + applied + (spot ? "（要 < 0）" : "（要 0）"));
                return (ok ? "对" : "不对") + "：" + sb;
            });
        }
    }
}
#endif

#if !NR_RELEASE


namespace NightRun
{











    internal static partial class DevInspect
    {

        private const string R282Scarf = Repute.HeadscarfId;

        private static int _rcKo = -1, _rcStand = -1, _rcDown = -1;
        private static int _rpNode = -1, _rpAlertBefore = -1, _rpEntryDrawn = -1;
        private static string _rpKeyRoom;
        private static string _rpScoutBoxes;
        private static int _rpScoutPeople = -1, _rpScoutItems = -1, _rpScoutRoom = -1;
        private static GameItem _rpItem, _rmScarf;

        private static string R282Status(Battle b, Unit u)
        {
            if (b == null || u == null) return "";
            return string.Join("、", StatusList.Other(b, u).Select(e => e.Key + (string.IsNullOrEmpty(e.Icon) ? "" : "(" + e.Icon + ")")).ToArray());
        }

        private static bool R282HasWitness(Battle b, Unit u)
        {
            return b != null && u != null && StatusList.Other(b, u).Any(e => e.Key == "witness" || e.Icon == "nr_icon_witness");
        }




        private static void AddWitnessDenSteps()
        {
            _room = "witness-den";
            KeepAfterLeave = false;
            int thief = -1;
            _steps.Add(new Step
            {
                Slug = "wd-tip", Name = "贼窝里指着目击者：说明框",
                Look = "小偷头上一只眼睛图标；说明框里目击那一行是'他看见过你。在这里被看见不会损失声望。'，没有'算到你头上'",
                Stage = () =>
                {
                    _roomOk = false;
                    if (!GoWith(Sites.DenId, TonightKind.None)) return Fail(_why);
                    Battle b = null;
                    Unit u = null;
                    foreach (RouteNode n in Tonight.Order(RunSession.DevRoute).Where(x => x.Layout != null && !x.Boss && x.Kind != RoomKind.Rest))
                    {
                        if (!GrEnter(n)) continue;
                        Battle c = RunSession.Current;
                        u = c == null ? null : c.Units.FirstOrDefault(x => !x.IsAlly && !x.Down && !x.Pest && x.Identity == Identity.Target);
                        if (u != null) { b = c; break; }
                        RunSession.DevAbandonRoom();
                    }
                    if (b == null) return Fail("路线上没有有小偷的房");
                    _roomOk = true;
                    if (!Ready(b)) return Fail(_why);
                    u.SawYou = true;
                    thief = u.Id;
                    BattleView.DevSettle();
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(thief) : null;
                    string tip = BattleView.DevHoverInfo ?? "";
                    bool here = tip.Contains(Loc.T("nightrun.rep.tip_witness_noowner"));
                    bool owned = tip.Contains(Loc.T("nightrun.rep.tip_witness"));
                    bool ok = u != null && b.IsWitness(u) && !b.Masked && here && !owned && R282HasWitness(b, u);
                    return (ok ? "对" : "不对") + "：状态[" + R282Status(b, u) + "]；说明框有贼窝那句 " + here + "、有别处那句 " + owned + "（要 False）；'" + tip.Replace("\n", " / ") + "'";
                }
            });
        }



        private static void AddRepCartelSteps()
        {
            _room = "rep-cartel";
            KeepAfterLeave = false;
            string bm = Aftermath.FactionName(Factions.BlackMarket);


            MCheck("rc-fewer-off", "这一组要一间有 3 个卡特尔士兵的房：普通难度普通房少几个人临时设成 0（看板 292 的减人在 difficulty 组测）", () =>
            {
                _rcFewerHold = RunSession.DevCfg.NormalRoomFewer;
                RunSession.DevCfg.NormalRoomFewer = 0;
                return "对：NormalRoomFewer " + _rcFewerHold + " → 0";
            });

            MCheck("rc-setup", "卡特尔散货点（今晚无）进一间有至少 3 个卡特尔士兵的房，闷棍放倒一个没察觉你的：右栏'本趟声望'有黑市一行，他不是目击者", () =>
            {
                _rcKo = _rcStand = _rcDown = -1;
                _roomOk = false;

                _rcCapsWas = ModSettings.DevSetRepCaps(RcGainCap, 15);
                bool went = GoWith(Sites.CartelId, TonightKind.None);
                if (_rcCapsWas != null) ModSettings.DevSetRepCaps(_rcCapsWas[0], _rcCapsWas[1]);
                if (!went) return "不对：" + _why;
                Route r = RunSession.DevRoute;
                Battle b = null;
                string tried = "";
                foreach (RouteNode n in Tonight.Order(r).Where(x => x.Layout != null && !x.Boss && x.Kind != RoomKind.Rest))
                {
                    if (!GrEnter(n)) { tried += " #" + n.Id + "进不去"; continue; }
                    Battle c = RunSession.Current;
                    int soldiers = c == null ? 0 : c.Units.Count(u => !u.IsAlly && !u.Down && u.Def.IsCartel);
                    tried += " #" + n.Id + " " + soldiers + "人";
                    if (soldiers >= 3) { b = c; break; }
                    RunSession.DevAbandonRoom();
                }
                if (b == null) return "不对：路线上没有至少 3 个卡特尔士兵的房（试过" + tried + "）";
                _roomOk = true;
                if (!Ready(b)) return "不对：" + _why;
                var sb = new System.Text.StringBuilder("试过" + tried + "；开局被发现 " + b.Stats.Spotted + " 次");

                Unit ko = b.Units.Where(u => !u.IsAlly && !u.Down && u.Def.IsCartel && !u.SawYou)
                                 .OrderByDescending(u => b.Grid.Distance(u.Pos, b.Player.Pos)).FirstOrDefault();
                if (ko == null) return "不对：" + sb + "；没有还没察觉你的士兵可闷棍";
                string why = b.DevKnockOut(ko);
                if (why != null) return "不对：" + sb + "；放倒不了 " + Nm(ko) + "：" + why;
                _rcKo = ko.Id;
                BattleView.DevSettle();
                BattleView.DevRedraw();
                string block = RepBlock.LastText ?? "";
                bool line = block.Contains(bm);
                bool notWit = !b.IsWitness(ko) && !R282HasWitness(b, ko);
                bool ok = line && notWit && ko.Down;
                sb.Append("；闷棍放倒 " + Nm(ko) + "（" + ko.Body + "），察觉过你 " + ko.SawYou + "，算目击者 " + b.IsWitness(ko) + "（要 False），头上状态[" + R282Status(b, ko) + "]");
                sb.Append("；右栏本趟声望'" + block + "'（要有'" + bm + "'）");
                return (ok ? "对" : "不对") + "：" + sb;
            });

            MCheck("rc-caps", "模组设置一趟最多加 3、最多扣 15 出发，出发后改回原值：这一趟还是 3（治安部 1）、15，日志写了这一趟的上限", () =>
            {
                RulesConfig cfg = RunSession.DevCfg;
                bool log = ProbeLog.DevTail(400, "[声望] 这一趟每个派系最多扣 15、最多加 " + RcGainCap + "（治安部 1）").Count > 0;
                bool ok = _rcCapsWas != null && cfg.RepTripGainMax == RcGainCap && cfg.RepTripMax == -15 && cfg.RepGainCap(Factions.Security) == 1 && cfg.RepGainCap(Factions.Upper) == RcGainCap
                    && ModSettings.RepGainMax() == _rcCapsWas[0] && log;
                return (ok ? "对" : "不对") + "：设置原来 " + (_rcCapsWas == null ? "（没登记上）" : _rcCapsWas[0] + " / " + _rcCapsWas[1]) + "，已改回 " + ModSettings.RepGainMax() + " / " + ModSettings.RepLossMax()
                    + "；这一趟 最多加 " + cfg.RepTripGainMax + "（治安部 " + cfg.RepGainCap(Factions.Security) + "）、最多扣 " + (-cfg.RepTripMax) + "；日志那行 " + log;
            });

            MCheck("rc-witness", "警觉条摆到 19、结束回合，有人察觉你；留一个站着的目击者，再打昏一个察觉过你的（倒地的目击者）：两人头上都有眼睛", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：" + _why;
                if (!Ready(b)) return "不对：" + _why;
                bool set;
                string s = DevCmds.SetAlert(19, 0, out set);
                if (!set) return "不对：摆警觉条：" + s;
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                if (b.IsOver) return "不对：结束回合后房间结束了（你倒下了？）";
                Ready(b);
                var sb = new System.Text.StringBuilder("结束回合后被发现 " + b.Stats.Spotted + " 次");
                List<Unit> saw = b.Units.Where(u => !u.IsAlly && !u.Down && !u.Pest && u.Def.IsCartel && u.SawYou).ToList();
                sb.Append("，察觉你、还站着的士兵 " + saw.Count + " 人（" + string.Join("、", saw.Select(Nm).ToArray()) + "）");
                if (saw.Count == 0) return "不对：" + sb + "；警觉条涨满后没有士兵察觉你";
                if (saw.Count < 2)
                {

                    Unit extra = b.Units.Where(u => !u.IsAlly && !u.Down && u.Def.IsCartel && !u.SawYou).FirstOrDefault();
                    if (extra == null) return "不对：" + sb + "；只有一个察觉你的，房里没有别的站着的士兵可补摆";
                    extra.SawYou = true;
                    saw.Add(extra);
                    sb.Append("；只有一人察觉，补摆 " + Nm(extra) + " 也察觉过你");
                }
                Unit stand = saw[0], down = saw[1];
                string why = b.DevKnockOut(down);
                if (why != null) return "不对：" + sb + "；打昏不了 " + Nm(down) + "：" + why;
                BattleView.DevSettle();
                _rcStand = stand.Id;
                _rcDown = down.Id;
                bool w1 = b.IsWitness(stand) && R282HasWitness(b, stand);
                bool w2 = down.Down && b.IsWitness(down) && R282HasWitness(b, down);
                Unit ko = b.Find(_rcKo);
                bool w0 = ko != null && !b.IsWitness(ko);
                BattleView.DevRedraw();
                string block = RepBlock.LastText ?? "";
                bool ok = w1 && w2 && w0 && block.Contains(bm);
                sb.Append("；站着的 " + Nm(stand) + " 算目击者 " + b.IsWitness(stand) + "、头上[" + R282Status(b, stand) + "]");
                sb.Append("；被打昏的 " + Nm(down) + "（" + down.Body + "）算目击者 " + b.IsWitness(down) + "、头上[" + R282Status(b, down) + "]");
                sb.Append("；闷棍的 " + Nm(ko) + " 算目击者 " + (ko != null && b.IsWitness(ko)) + "（要 False）");
                sb.Append("；目击者名单 " + b.Witnesses().Count + " 人；右栏'" + block + "'");
                return (ok ? "对" : "不对") + "：" + sb;
            });

            _steps.Add(new Step
            {
                Slug = "rc-side", Name = "右栏'本趟声望'",
                Look = "战斗画面右栏状态小块下面一块'本趟声望'：一行'黑市'、右边红色负数（到 10 时后面写'（已达上限）'）；不压记录、不压别的块",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    string block = RepBlock.LastText ?? "";
                    RepTrip now = b != null ? RunSession.RepNow(b) : null;
                    int v = 0;
                    if (now != null) now.Final.TryGetValue(Factions.BlackMarket, out v);
                    bool log = BattleView.DevLogHas(bm);
                    bool ok = block.Contains(bm) && v < 0 && log;
                    return (ok ? "对" : "不对") + "：右栏'" + block + "'；现在离开算黑市 " + v + "（要 < 0）；战斗记录有黑市声望那行 " + log;
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-tip-stand", Name = "指着站着的目击者：说明框",
                Look = "他头上一只眼睛图标（和别的状态图标不叠）；说明框有'看见过你'一类的一行，还有'伤害他会降低黑市声望'一类的一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcStand) : null;
                    if (u == null) return Fail("找不到站着的目击者");
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcStand) : null;
                    string tip = BattleView.DevHoverInfo ?? "";
                    string head = u != null ? BattleView.DevHeadNames(u) : "";
                    bool wit = tip.Contains(Loc.T("nightrun.rep.tip_witness"));
                    bool fac = tip.Contains(Loc.T("nightrun.rep.tip_faction", bm));
                    bool ok = wit && fac && R282HasWitness(b, u);
                    return (ok ? "对" : "不对") + "：" + Nm(u) + " 头顶[" + head + "]，状态[" + R282Status(b, u) + "]；说明框有目击那句 " + wit + "、有黑市声望那句 " + fac + "；'" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-tip-down", Name = "指着被打昏倒地的目击者：说明框",
                Look = "倒在地上的人头上也有眼睛图标；说明框有'看见过你'一类的一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    if (u == null) return Fail("找不到倒地的目击者");
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    string tip = BattleView.DevHoverInfo ?? "";
                    bool wit = tip.Contains(Loc.T("nightrun.rep.tip_witness"));
                    bool ok = wit && R282HasWitness(b, u);
                    return (ok ? "对" : "不对") + "：" + Nm(u) + "（" + (u != null ? u.Body.ToString() : "-") + "）状态[" + R282Status(b, u) + "]；说明框有目击那句 " + wit + "；'" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-tip-bleed", Name = "指着倒地流血的那个人（看板 812）：不算目击者",
                Look = "倒在地上流血的人头上没有眼睛图标；说明框没有'看见过你'那一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    if (u == null) return Fail("找不到倒地的目击者");
                    u.Body = BodyState.Bleeding; u.BleedOutLeft = 3;
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    string tip = BattleView.DevHoverInfo ?? "";
                    bool wit = tip.Contains(Loc.T("nightrun.rep.tip_witness"));
                    bool ok = u != null && !wit && !R282HasWitness(b, u) && !b.IsWitness(u);
                    return (ok ? "对" : "不对") + "：" + Nm(u) + "（" + (u != null ? u.Body.ToString() : "-") + "）状态[" + R282Status(b, u) + "]；说明框有目击那句 " + wit + "（要 False）；'" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-tip-saved", Name = "同一个人包扎好了（看板 812）：又算目击者",
                Look = "倒在地上的人头上眼睛图标回来了；说明框又有'看见过你'那一行",
                Stage = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    if (u == null) return Fail("找不到倒地的目击者");
                    u.Body = BodyState.Unconscious; u.Rescued = false;
                    BattleView.DevReset();
                    BattleView.DevHover(u.Pos.X, u.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    Unit u = b != null ? b.Find(_rcDown) : null;
                    string tip = BattleView.DevHoverInfo ?? "";
                    bool wit = tip.Contains(Loc.T("nightrun.rep.tip_witness"));
                    bool ok = wit && R282HasWitness(b, u);
                    return (ok ? "对" : "不对") + "：" + Nm(u) + "（" + (u != null ? u.Body.ToString() : "-") + "）状态[" + R282Status(b, u) + "]；说明框有目击那句 " + wit + "；'" + tip.Replace("\n", " / ") + "'";
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-summary", Name ="从入口离开、结算：黑市实际变化 = Repute.Trip 算的封顶后的数",
                Look = "结算窗口声望一栏：黑市一行是负数，扣到 15 的下面缩进一行'本趟最多扣 15'、右边 -15；没有'减半'那一句；黑市掉 2 以上时另一个派系是正数，下面缩进一行'乐见卡特尔吃亏 +N'（超过最多加的接着写'本趟最多加 N'）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    Ready(b);

                    _rcIncidents = b.Incidents();
                    _rcUnseen = b.Witnesses().Count == 0;
                    _rcErr = ProbeLog.LastError;
                    BattleView.DevReset();
                    Toast.DevRecent.Clear();
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    RunSession.DevCloseCapture();
                    _roomOk = false;
                    if (RunSession.Current != null) return Fail("点了离开还在房间里（你站在 " + b.Player.Pos + "，入口 " + b.Entry + "）");
                    RunSession.DevFinish();
                    return !RunSession.Active;
                },
                Check = () =>
                {
                    RulesConfig cfg = RunSession.DevCfg;
                    var sb = new System.Text.StringBuilder();
                    List<Incident> inc = _rcIncidents ?? new List<Incident>();
                    RepTrip want = Repute.Trip(inc, null, 0, cfg);
                    int wantFinal, raw = 0;
                    want.Final.TryGetValue(Factions.BlackMarket, out wantFinal);
                    Dictionary<string, int> rawD = Economy.Reputation(inc, cfg);
                    rawD.TryGetValue(Factions.BlackMarket, out raw);

                    int hand = _rcUnseen ? Repute.RoundAway(raw * cfg.RepNoWitnessPct / 100.0) : raw;
                    if (hand < cfg.RepTripMax) hand = cfg.RepTripMax;
                    int applied = RunSession.DevRepAppliedFor(Factions.BlackMarket);
                    RepTrip got = RunSession.DevRepTrip;
                    int gotFinal = 0;
                    if (got != null) got.Final.TryGetValue(Factions.BlackMarket, out gotFinal);
                    bool probe = ProbeLog.DevTail(80, "[声望] 打折前").Count > 0;
                    bool settled = !RunSession.Active && ProbeLog.LastError == _rcErr;
                    string texts = SummaryView.DevTexts ?? "";
                    bool capLine = !want.Capped.Contains(Factions.BlackMarket) || texts.Contains(Loc.T("nightrun.rep.line_loss_cap", -cfg.RepTripMax));

                    bool appliedOk = applied == wantFinal || (wantFinal < 0 && applied < 0 && applied > wantFinal);

                    int wantGloat = wantFinal < 0 ? -wantFinal * cfg.RepCartelGloatPct / 100 : 0;
                    RepPoint gloat = got != null && got.AfterCap.Count > 0 ? got.AfterCap[0] : null;
                    string gf = gloat != null ? gloat.Faction : null;
                    int gotGloat = gloat != null ? gloat.Points : 0;
                    bool gloatOk;
                    string gloatInfo;
                    if (wantGloat > 0)
                    {
                        int gApplied = gf != null ? RunSession.DevRepAppliedFor(gf) : 0;


                        int cap = gf != null ? cfg.RepGainCap(gf) : 0, gFinal = 0;
                        if (got != null && gf != null) got.Final.TryGetValue(gf, out gFinal);
                        bool capped = wantGloat > cap;

                        bool line = gf != null && texts.Contains(Loc.T("nightrun.rep.line_gloat") + "…+" + wantGloat) && (!capped || texts.Contains(Loc.T("nightrun.rep.line_gain_cap", cap)));
                        gloatOk = gf != null && System.Array.IndexOf(CartelRules.GloatFactions, gf) >= 0 && gotGloat == wantGloat && gApplied > 0 && line
                            && ProbeLog.DevTail(80, "[声望] 乐见卡特尔倒霉").Count > 0
                            && gFinal == System.Math.Min(wantGloat, cap) && (got.GainCapped.Contains(gf) == capped);
                        gloatInfo = "乐见：要 +" + wantGloat + "，记的 " + (gf ?? "（空）") + " +" + gotGloat + "，这一趟最多加 " + cap + "，封顶后 " + gFinal + "，实际变 " + gApplied
                            + "，结算窗口那行 " + line + "（封住 " + capped + "）";
                    }
                    else
                    {
                        gloatOk = gf == null && !texts.Contains(Loc.T("nightrun.rep.line_gloat"));
                        gloatInfo = "乐见：黑市掉 " + (-wantFinal) + "，不该加，记的 " + (gf ?? "（空）");
                    }
                    bool leftToast = Toast.DevSaw(Loc.T("nightrun.rep.toast_witness_left"));
                    bool ok = raw < 0 && hand == wantFinal && gotFinal == wantFinal && appliedOk && probe && settled && capLine && gloatOk && leftToast;
                    sb.Append("撤出时弹了留有目击者的提示 " + leftToast + "（要 True）；");
                    sb.Append("这间房 " + inc.Count + " 笔，离开时没人认出 " + _rcUnseen + "（要 False）");
                    sb.Append("；黑市打折前 " + raw + "，Repute.Trip 封顶后 " + wantFinal + "，手算 " + hand + "，游戏结算记的 " + gotFinal + "，实际变 " + applied);
                    sb.Append("；日志有'[声望] 打折前' " + probe + "；结算 " + (settled ? "正常收尾" : "没收尾或有报错：" + ProbeLog.LastError));
                    sb.Append("；封顶 " + want.Capped.Contains(Factions.BlackMarket) + "，结算窗口封顶那行 " + capLine);
                    sb.Append("；" + gloatInfo);
                    return (ok ? "对" : "不对") + "：" + sb;
                }
            });

            _steps.Add(new Step
            {
                Slug = "rc-summary-done", Name = "结算窗口逐项出完以后",
                Look = "声望一栏缩进行齐了、没压住别的字、没出界",
                Stage = () => true,
                Check = () => "对：" + SummaryIntro.DevNote
            });
            foreach (bool blocked in new[] { false, true })
            {
                bool b = blocked;
                _steps.Add(new Step
                {
                    Slug = b ? "rc-sample-blocked" : "rc-sample", Name = "照玩家那一趟的数重画声望" + (b ? "（黑市被别的 mod 拦下）" : ""),
                    Look = b ? "黑市 0，下面缩进'本应 -28，可能被其他模组拦下'" : "黑市 -28 下面逐笔：击毙 13 名、盗窃 -8、本趟最多扣 33（补回来几点）、卡特尔代理人致谢 +5，加起来是 -28。革命军 +10 下面：乐见 +16、本趟最多加 10 -6",
                    Stage = () => { RunSession.DevRepSample(b); return true; },
                    Check = () =>
                    {
                        string texts = SummaryView.DevTexts ?? "";
                        bool ok = b ? texts.Contains(Loc.T("nightrun.rep.line_refused", "-28"))
                            : texts.Contains(Loc.T("nightrun.rep.line_loss_cap", 33)) && texts.Contains(Loc.T("nightrun.rep.line_ledger"));
                        return (ok ? "对：" : "不对：") + texts;
                    }
                });
            }
            MCheck("rc-fewer-restore","还原普通难度普通房少几个人（开头 rc-fewer-off 关掉的）", () =>
            {
                RunSession.DevCfg.NormalRoomFewer = _rcFewerHold;
                return "对：NormalRoomFewer 还原成 " + _rcFewerHold;
            });
        }

        private static int _rcFewerHold = -1;
        private static List<Incident> _rcIncidents;

        private static int[] _rcCapsWas;

        private const int RcGainCap = 3;
        private static bool _rcUnseen;
        private static string _rcErr;




        private static bool RpGo(string site)
        {
            if (!RunSession.Active) ProbeLog.Try("rep-perfect：重开一晚", RunSession.Arrive);
            if (!RunSession.Active) return Fail("重开一晚后没进夜行");
            TargetBoard.DevTonight.Clear();
            TargetBoard.DevTonight[site] = TonightKind.None;
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            RunSession.DevSetChallenge(TargetBoard.ById(site), new string[0]);
            if (!RunSession.DevGo(site)) return Fail("出发不了");
            Refill();
            return true;
        }

        private static void AddRepPerfectSteps()
        {
            _room = "rep-perfect";
            KeepAfterLeave = false;

            MCheck("rp-go", "清掉营地的踩点键，记下出发前的戒备，营地出发（今晚无、没挑战）：不等着挑入口", () =>
            {
                _rpNode = -1; _rpItem = null; _rpEntryDrawn = -1;
                _roomOk = false;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                LocationCard card = TargetBoard.ById(Sites.ScavId);
                if (card == null) return "不对：目标板上没有营地";
                RunSession.SetScouted(card, false);
                _rpAlertBefore = TargetBoard.ReadAlert(card, RunSession.DevCfg);
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                RunSession.DevSetChallenge(card, new string[0]);
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                int after = TargetBoard.ReadAlert(card, RunSession.DevCfg);
                bool ok = !RunSession.PickingEntry && RunSession.DevOwner != null;
                return (ok ? "对" : "不对") + "：出发前戒备 " + _rpAlertBefore + "，出发后 " + after + "；等着挑入口 " + RunSession.PickingEntry + "（要 False）；失主 " + (RunSession.DevOwner ?? "没有");
            });

            MCheck("rp-room", "私人区拿一件货（没人察觉），把一间潜行或取货房做完，从入口离开", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null) return "不对：没有路线";
                List<RouteNode> rooms = Tonight.Order(r).Where(n => n.Layout != null && n.Kind != RoomKind.Rest && !n.Boss).ToList();
                RouteNode both = rooms.FirstOrDefault(n => n.Layout.Private && (n.Kind == RoomKind.Sneak || n.Kind == RoomKind.Fetch));
                RouteNode priv = both ?? rooms.FirstOrDefault(n => n.Layout.Private);
                RouteNode done = both ?? rooms.FirstOrDefault(n => n.Kind == RoomKind.Sneak || n.Kind == RoomKind.Fetch);
                if (priv == null) return "不对：路线上没有私人区域的房间";
                if (done == null) return "不对：路线上没有潜行房、取货房（做完不用动手的）";
                var sb = new System.Text.StringBuilder();
                bool ok = true;


                if (!GrEnter(priv)) return "不对：" + _why;
                Battle b = RunSession.Current;
                if (b == null || !b.Private) return "不对：#" + priv.Id + " 进了却不是私人区域";
                if (!Ready(b)) return "不对：" + _why;
                sb.Append("#" + priv.Id + " " + priv.Kind + "（私人区），开局被发现 " + b.Stats.Spotted + " 次");
                RunSession.DevLoadoutClearGround();
                string why;
                _rpItem = RunSession.DevTakeStolen("shotgun", out why);
                if (_rpItem == null) return "不对：" + sb + "；拿不到货：" + why;
                bool hot = StolenHelper.IsStolenItem(_rpItem);
                sb.Append("；拿走 shotgun，拿走时带热度 " + hot + "（要 True）");
                ok &= hot;
                if (priv == done)
                {
                    b.DevCompleteObjective();
                    sb.Append("；任务做完 " + b.ObjectiveDone);
                }
                ok &= b.Stats.Spotted == 0 && !b.HurtAnyone();
                Toast.DevRecent.Clear();
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                RunSession.DevCloseCapture();
                if (RunSession.Current != null) return "不对：" + sb + "；离开不了（你在 " + b.Player.Pos + "，入口 " + b.Entry + "）";


                if (priv != done)
                {
                    if (!GrEnter(done)) return "不对：" + sb + "；" + _why;
                    Battle d = RunSession.Current;
                    if (d == null || !Ready(d)) return "不对：" + sb + "；#" + done.Id + " " + _why;
                    d.DevCompleteObjective();
                    sb.Append("；#" + done.Id + " " + done.Kind + " 任务做完 " + d.ObjectiveDone + "，被发现 " + d.Stats.Spotted + " 次");
                    ok &= d.ObjectiveDone && d.Stats.Spotted == 0 && !d.HurtAnyone();
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    RunSession.DevCloseCapture();
                    if (RunSession.Current != null) return "不对：" + sb + "；离开不了 #" + done.Id;
                }
                _rpNode = done.Id;
                bool quietToast = Toast.DevSaw(Loc.T("nightrun.rep.toast_witness_left"));
                ok &= !quietToast;
                sb.Append("；撤出弹了留有目击者的提示 " + quietToast + "（要 False）");
                bool isDone = r.Nodes[done.Id].Done;
                ok &= isDone && !RunSession.DevSpotted && RunSession.DevRoomsDone >= 1;
                sb.Append("；#" + done.Id + " 路线图上已完成 " + isDone + "，这一趟被发现过 " + RunSession.DevSpotted + "（要 False），做完 " + RunSession.DevRoomsDone + " 间");
                return (ok ? "对" : "不对") + "：" + sb;
            });

            _steps.Add(new Step
            {
                Slug = "rp-summary", Name = "结算：完美潜行",
                Look = "结算窗口声望一栏：'完美潜行：无人察觉你来过。'，下面'货物不带热度''戒备没有升高''下次出发前可看到人员和箱内物品'（营地只有一个入口，不写可自选入口）；没有扣营地那派声望",
                Stage = () =>
                {
                    if (RunSession.Current != null) return Fail("还在房间里");
                    _rcErr = ProbeLog.LastError;
                    RunSession.DevFinish();
                    return !RunSession.Active;
                },
                Check = () =>
                {
                    LocationCard card = TargetBoard.ById(Sites.ScavId);
                    bool perfect = RunSession.DevPerfect;
                    bool cold = _rpItem != null && !StolenHelper.IsStolenItem(_rpItem);
                    int alert = card != null ? TargetBoard.ReadAlert(card, RunSession.DevCfg) : -1;
                    bool scouted = RunSession.Scouted(card);
                    string texts = SummaryView.DevTexts ?? "";
                    bool line = texts.Contains(Loc.T("nightrun.rep.sum_perfect"));
                    bool gate = texts.Contains(Loc.T("nightrun.rep.sum_perfect_scout_gate")) && !texts.Contains(Loc.T("nightrun.rep.sum_perfect_scout"));
                    bool settled = !RunSession.Active && ProbeLog.LastError == _rcErr;
                    bool ok = perfect && cold && alert == _rpAlertBefore && scouted && line && gate && settled;
                    return (ok ? "对" : "不对") + "：完美潜行 " + perfect + "，撤热度 " + RunSession.DevPerfectHeat + " 件；那件 shotgun 还带热度 " + (_rpItem != null && StolenHelper.IsStolenItem(_rpItem)) + "（要 False）"
                        + "；营地戒备 " + alert + "（出发前 " + _rpAlertBefore + "）；踩点键 " + scouted + "（要 True）；结算窗口有完美潜行那行 " + line + "；踩点那行不写可自选入口 " + gate + "（要 True）"
                        + "；结算 " + (settled ? "正常收尾" : "没收尾或有报错：" + ProbeLog.LastError);
                }
            });


            _steps.Add(new Step
            {
                Slug = "rp-scout-board", Name = "重开一晚，目标板选营地：多一行'踩点'，指上去一间房一行",
                Look = "营地情报最后多一行青字'踩点 … 共 N 人，箱内物品 M 件'；指着它的说明框摆在浮窗旁边、不盖情报那一栏，一间房一行（房间种类、人员、箱内物品），物品名不从中间折行；说明框没出窗口",
                Pause = 0.5f,
                Stage = () =>
                {
                    _rpScoutBoxes = null; _rpScoutPeople = _rpScoutItems = _rpScoutRoom = -1;
                    ProbeLog.Try("rep-perfect：重开一晚", RunSession.Arrive);
                    if (!RunSession.Active) return Fail("重开一晚后没进夜行");
                    TargetBoard.DevTonight.Clear();
                    TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevSetChallenge(TargetBoard.ById(Sites.ScavId), new string[0]);
                    if (!RunSession.DevBoardSelect(Sites.ScavId)) return Fail("选不了营地");
                    TargetBoard.DevScoutHover();
                    return true;
                },
                Check = () =>
                {
                    LocationCard card = TargetBoard.ById(Sites.ScavId);
                    RunSession.ScoutView v = card != null ? RunSession.ScoutPreview(card, TargetBoard.ReadAlert(card, RunSession.DevCfg)) : null;
                    string row = TargetBoard.DevTexts.FirstOrDefault(t => t.StartsWith("情报 " + Loc.T("nightrun.scout.board_row") + "｜"));
                    string tip = TipBox.DevLast;
                    _rpScoutBoxes = card != null ? RunSession.DevStoredBoxes(card) : null;
                    if (v != null) { _rpScoutPeople = v.People; _rpScoutItems = v.Items; }
                    bool clear;
                    string screen = TargetBoard.DevScreen(out clear);
                    bool ok = v != null && row != null && v.People > 0 && v.Rooms.Count > 0 && !string.IsNullOrEmpty(tip) && !tip.Contains("nightrun.")
                        && tip.Split('\n').Length == v.Rooms.Count && !string.IsNullOrEmpty(_rpScoutBoxes) && TargetBoard.DevFits && clear;
                    bool aside = TargetBoard.DevScoutTipClear();
                    ok = ok && aside;
                    return (ok ? "对" : "不对") + "：情报行「" + (row ?? "没有") + "」；说明框 " + TipBox.DevLastAt + " 大小 " + TipBox.DevLastSize + (aside ? "，不盖情报那一栏" : "，!! 盖住情报那一栏") + "；说明 " + (tip ?? "(无)").Replace("\n", " / ") + "；房间 " + (v != null ? v.Rooms.Count : 0) + " 间；存下的箱子 " + (_rpScoutBoxes ?? "(无)")
                        + "；" + TargetBoard.DevLayout + "；" + screen;
                }
            });

            _steps.Add(new Step
            {
                Slug = "rp-gate", Name = "再出发去营地：只有正门一个入口，不用挑",
                Look = "营地路线图：从正门进，没有'已踩点，选择入口'那行字，没有闪的入口；房间能直接点",
                Pause = 0.5f,
                Stage = () => RpGo(Sites.ScavId),
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    int hit = RouteMap.DevFirstHit();
                    bool ok = r != null && !RunSession.PickingEntry && r.Entries.Count == 1 && hit >= 0
                        && RouteMap.DevBlinks == 0 && RouteMap.DevPickLine.Length == 0;
                    return (ok ? "对" : "不对") + "：等着挑入口 " + RunSession.PickingEntry + "（要 False）；入口 " + (r != null ? r.Entries.Count : 0) + " 个（要 1）"
                        + "；能点的房间 " + (hit >= 0 ? "#" + hit : "没有（要有）") + "；闪的入口 " + RouteMap.DevBlinks + " 个（要 0）；提示行「" + RouteMap.DevPickLine + "」（要空）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "rp-scout-map", Name = "路线图：房间卡片多一行人数和件数，指着一间写明细",
                Look = "每间有人的房卡片里多一行'N 人，M 件'（写了哪儿都压线的卡不写这一行）；卡片不压线；指着的那张卡片旁出说明框，两行'人员：…''箱内物品：…'，字都在框里；说明框没出画面",
                Pause = 0.5f,
                Stage = () =>
                {
                    Route r = RunSession.DevRoute;
                    _rpScoutRoom = -1;
                    if (r == null) return Fail("没有路线");
                    RouteNode pick = Tonight.Order(r).FirstOrDefault(n => RunSession.ScoutCardTip(n) != null && RunSession.DevScoutPeople[n.Id].Count > 0);
                    if (pick == null) return Fail("路线上没有踩过点、有人的房");
                    _rpScoutRoom = pick.Id;
                    RouteMap.DevHoverNode(r, pick.Id);
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;
                    RouteNode n = r != null && _rpScoutRoom >= 0 ? r.Nodes[_rpScoutRoom] : null;
                    string tip = TipBox.DevLast ?? "";
                    string line = RunSession.ScoutCardLine(n);
                    bool ok = n != null && line != null && tip.Contains(Loc.T("nightrun.scout.tip_people", "").Trim()) && tip.Contains(Loc.T("nightrun.scout.tip_items", "").Trim()) && !tip.Contains("nightrun.");
                    bool fit;
                    string cards = RouteMap.DevCardFit(out fit);
                    bool offLine;
                    string onLine = RouteMap.DevCardsOnLine(out offLine);
                    return (ok && fit ? "对" : "不对") + "：#" + _rpScoutRoom + " 卡片一行「" + (line ?? "没有") + "」；说明 " + tip.Replace("\n", " / ") + "；说明框宽 " + TipBox.DevLastSize.x + "；" + cards + "；" + onLine;
                }
            });

            MCheck("rp-scout-same", "出发后的箱子、人数和目标板上看到的一样", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null) return "不对：没有路线";
                string boxes = RunSession.DevBoxesNow;
                Dictionary<int, List<string>> people = RunSession.DevScoutPeople;
                int nPeople = 0, nItems = 0;
                if (people != null)
                    foreach (RouteNode n in r.Nodes)
                    {
                        List<string> who;
                        if (!people.TryGetValue(n.Id, out who)) continue;
                        nPeople += who.Count;
                        if (n.Boxes != null) foreach (List<BoxItem> box in n.Boxes) nItems += RunSession.XrayCount(box, false);
                    }
                bool ok = people != null && boxes == _rpScoutBoxes && nPeople == _rpScoutPeople && nItems == _rpScoutItems;
                return (ok ? "对" : "不对") + "：箱子和预先看到的一样 " + (boxes == _rpScoutBoxes) + "（现在 " + boxes + "）；人 " + nPeople + "（目标板上 " + _rpScoutPeople + "），货 " + nItems + "（目标板上 " + _rpScoutItems + "）";
            });


            MCheck("rp-scout-room", "进一间没进过的普通房和难关房：里面的人和路线图上踩点写的一样", () =>
            {
                Route r = RunSession.DevRoute;
                Dictionary<int, List<string>> scout = RunSession.DevScoutPeople;
                if (r == null || scout == null) return "不对：没有路线或这一趟没踩过点";
                var parts = new List<string>();
                bool ok = true;
                foreach (bool boss in new[] { false, true })
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();

                    RouteNode pick = (boss ? r.Nodes : Tonight.Order(r)).FirstOrDefault(n => scout.ContainsKey(n.Id) && scout[n.Id].Count > 0 && n.Memory == null && !n.Done && n.Boss == boss);
                    if (pick == null) { ok = false; parts.Add((boss ? "难关房" : "普通房") + "：没有没进过、有人的"); continue; }
                    if (!GrEnter(pick)) { ok = false; parts.Add("#" + pick.Id + " " + _why); continue; }
                    Battle b = RunSession.Current;
                    if (b == null) { ok = false; parts.Add("进了 #" + pick.Id + " 却没有对局"); continue; }
                    var real = new List<string>();
                    foreach (Unit u in b.Units) if (!u.IsAlly) real.Add(BattleView.ScoutName(u));
                    var want = new List<string>(scout[pick.Id]);
                    real.Sort(string.CompareOrdinal); want.Sort(string.CompareOrdinal);
                    bool same = real.SequenceEqual(want);
                    ok &= same;
                    parts.Add((same ? "" : "【不一样】") + "#" + pick.Id + " " + pick.Kind + (boss ? "（难关）" : "") + " 进去有 " + real.Count + " 人：" + string.Join("、", real.ToArray()) + "；踩点写的 " + want.Count + " 人：" + string.Join("、", want.ToArray()));
                    RunSession.DevAbandonRoom();
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", parts.ToArray());
            });

            _steps.Add(new Step
            {
                Slug = "rp-pick", Name = "踩过点出发去卡特尔散货点：路线图等着挑入口",
                Look = "散货点路线图：三个入口都亮着、都能点；房间先不能点",
                Pause = 0.5f,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (RunSession.Active) RunSession.DevFinish();
                    RunSession.SetScouted(TargetBoard.ById(Sites.CartelId), true);
                    if (!RpGo(Sites.CartelId)) return false;
                    _rpEntryDrawn = RunSession.DevRoute != null ? RunSession.DevRoute.Entry : -1;
                    return true;
                },
                Check = () =>
                {
                    Route r = RunSession.DevRoute;

                    Vector2 dotAt;
                    int hit = RouteMap.DevFirstHit();
                    bool dot = RouteMap.DevDotAt(out dotAt);
                    bool ok = r != null && RunSession.PickingEntry && r.Entries.Count >= 2 && hit < 0 && !dot
                        && RouteMap.DevBlinks == r.Entries.Count && RouteMap.DevPickLine.Length > 0;
                    return (ok ? "对" : "不对") + "：等着挑入口 " + RunSession.PickingEntry + "（要 True）；入口 " + (r != null ? r.Entries.Count : 0) + " 个，抽到的是 " + _rpEntryDrawn
                        + "；能点的房间 " + (hit < 0 ? "没有" : "#" + hit + "（要没有）") + "；圆点 " + (dot ? "画了（要不画）" : "没画")
                        + "；闪的入口 " + RouteMap.DevBlinks + " 个；提示行「" + RouteMap.DevPickLine + "」";
                }
            });


            MCheck("rp-keys-entry", "挑入口时按方向键：选中的是入口，能选的只有入口", () =>
            {
                string targets = RouteMap.DevKeyTargets, sel = null;
                foreach (string k in new[] { "右", "左", "上", "下" }) { sel = RouteMap.DevKey(k); if (sel != null) break; }
                bool onlyEntries = targets.Length > 0 && targets.Split(',').All(t => t.StartsWith("e"));
                bool ok = onlyEntries && sel != null && sel.StartsWith("e");
                return (ok ? "对" : "不对") + "：能选的 " + targets + "（要只有 e 开头的入口）；按方向键后选中 " + (sel ?? "没选上");
            });

            MCheck("rp-picked", "挑一个不同于抽到的入口：入口换了、不再等着挑、踩点键清掉", () =>
            {
                Route r = RunSession.DevRoute;
                LocationCard card = TargetBoard.ById(Sites.CartelId);
                if (r == null || r.Entries.Count < 2) return "不对：没有路线或入口不到 2 个";
                int pick = (_rpEntryDrawn + 1 + r.Entries.Count) % r.Entries.Count;
                RunSession.PickEntry(pick);

                bool rehung = !r.Exits.Exists(x => x.Entry == pick) && r.Exits.Exists(x => x.Entry == _rpEntryDrawn) && r.Exits.FindAll(x => x.FromEntry).Count == r.Entries.Count - 1;

                Vector2 dotAt;
                bool dot = RouteMap.DevDotAt(out dotAt);
                int hit = RouteMap.DevFirstHit();
                bool ok = r.Entry == pick && r.Entry != _rpEntryDrawn && !RunSession.PickingEntry && !RunSession.Scouted(card) && rehung && dot && hit >= 0
                    && RouteMap.DevBlinks == 0 && RouteMap.DevPickLine.Length == 0;
                string s = "抽到 " + _rpEntryDrawn + "，挑 " + pick + "，现在入口 " + r.Entry + "；还在等着挑 " + RunSession.PickingEntry + "（要 False）；踩点键 " + RunSession.Scouted(card) + "（要 False）；入口当的撤离点重挂 " + rehung
                    + "；圆点 " + (dot ? "在 " + Mathf.Round(dotAt.x) + "," + Mathf.Round(dotAt.y) : "没画（要画）") + "；能点的房间 " + (hit >= 0 ? "#" + hit : "没有（要有）") + "；闪的入口 " + RouteMap.DevBlinks + "（要 0）、提示行「" + RouteMap.DevPickLine + "」（要空）";
                RunSession.SetScouted(card, false);
                return (ok ? "对" : "不对") + "：" + s;
            });


            MCheck("rp-keys-room", "挑完入口按方向键选一间房，再按确认", () =>
            {
                string targets = RouteMap.DevKeyTargets, sel = null;
                foreach (string k in new[] { "右", "左", "上", "下" }) { sel = RouteMap.DevKey(k); if (sel != null && sel.StartsWith("n")) break; }
                _rpKeyRoom = sel != null && sel.StartsWith("n") ? sel.Substring(1) : null;
                bool ok = _rpKeyRoom != null && RouteMap.DevKeySel == sel;
                if (ok) RouteMap.DevKey("确认");
                return (ok ? "对" : "不对") + "：能选的 " + targets + "；方向键选中 " + (sel ?? "没选上") + (ok ? "，按了确认" : "（要选中一间 n 开头的房）");
            }, 0.3f);

            MCheck("rp-keys-walk", "按确认后圆点往选中的那间走（或已经走到、进了房）", () =>
            {
                string walk = RouteMap.DevWalk;
                bool ok = _rpKeyRoom != null && (walk.Contains("走到 #" + _rpKeyRoom + "：") || BattleView.IsOpen);
                string open = "；战斗画面开着 " + BattleView.IsOpen;
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                return (ok ? "对" : "不对") + "：选中的房 #" + (_rpKeyRoom ?? "没有") + "；圆点最近一趟 " + (walk.Length > 0 ? walk : "没走") + open;
            });
        }



        private static void AddRepMaskSteps()
        {
            _room = "rep-mask";
            KeepAfterLeave = false;

            _steps.Add(new Step
            {
                Slug = "rm-board", Name = "目标板上把头巾放进护甲格",
                Look = "左下装备窗口第一个护甲格里是头巾（48×48 图），第二个护甲格空着",
                Pause = 0.5f,
                Stage = () =>
                {
                    _roomOk = false;
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    _rmScarf = GameBridge.SpawnById(R282Scarf);
                    if (_rmScarf == null) return Fail("生成不了 " + R282Scarf + "（物品没注册？）");
                    _rmMayBoard = GearWindow.DevMayAdd(GearWindow.FirstArmorSlot, _rmScarf);
                    GameItem other = GearWindow.ArmorIn(1);
                    if (other != null) GameBridge.DevToGround(other, _rmScarf);
                    string why;
                    if (!GearWindow.DevPut(GearWindow.FirstArmorSlot, _rmScarf, out why)) return Fail("头巾放不进护甲格：" + why);
                    return true;
                },
                Check = () =>
                {
                    bool worn = GearWindow.ArmorIn(0) == _rmScarf;
                    bool inArmor = GearWindow.HeadscarfIn() == _rmScarf;
                    bool ok = _rmMayBoard && worn && inArmor;
                    return (ok ? "对" : "不对") + "：目标板上护甲格收头巾 " + _rmMayBoard + "；放进去了、算戴着 " + worn + "；护甲格里有（不算护甲件） " + inArmor;
                }
            });

            MCheck("rm-tip", "头巾提示框：写不提供护甲值、两名耐久来源、耐久度、店里修理那一行；磨掉一些后写剩下的数，缩起来也看得到", () =>
            {
                if (_rmScarf == null) return "不对：没有头巾";
                RulesConfig c = RunSession.Config;
                int max = GameBridge.ArmorMax(_rmScarf, c), now = GameBridge.ArmorNow(_rmScarf, c);
                string full = GameBridge.DevTooltipText(_rmScarf);
                GameBridge.SetArmorNow(_rmScarf, 10);
                string worn = GameBridge.DevTooltipText(_rmScarf), folded = GameBridge.DevTooltipText(_rmScarf, true);
                GameBridge.SetArmorNow(_rmScarf, now);
                ProbeLog.Line("[巡检] 头巾提示框（" + now + "/" + max + "）：" + Flat(full));
                ProbeLog.Line("[巡检] 头巾提示框（10，缩起来）：" + Flat(folded));
                bool a = max == c.HeadscarfDur && full.Contains(Loc.T("nightrun.tip.headscarf_head")) && full.Contains(Loc.T("nightrun.tip.headscarf_wear", c.HeadscarfWitnessDur)) && full.Contains(Loc.T("nightrun.tip.headscarf_hit", c.HeadscarfHitDur));
                bool dur = full.Contains(Loc.T("nightrun.tip.armor_dur", now, max));
                bool b = worn.Contains(Loc.T("nightrun.tip.armor_dur", 10, max));
                bool f = folded.Contains(Loc.T("nightrun.tip.armor_dur", 10, max));
                return (a && dur && b && f ? "对" : "不对") + "：身上标签 " + now + "/" + max + "（满要 " + c.HeadscarfDur + "）；满的提示框写不提供护甲值和耐久来源 " + a + "、耐久度 " + dur + "；剩 10 时写 " + b + "；缩起来也写 " + f;
            });

            _steps.Add(new Step
            {
                Slug = "rm-tipshot", Name = "头巾提示框摆出来截图",
                Look = "头巾的提示框：置于护甲格：不提供护甲值、灰色两行（每留下一名目击者…、仅能在店内…）、效果那一句、耐久度 34/34、已完全修复，字都在框里、没出屏幕",
                Pause = 1f,
                Stage = () => { bool ok; string s = DevTip(_rmScarf, out ok); return ok || Fail("提示框摆不出来：" + s); },
                Check = () => "对：提示框开着，看截图"
            });

            MCheck("rm-room","营地出发进一间有拾荒客的房：这间房记成蒙面、头巾在护甲格但不增加护甲件数、战斗中护甲格不收", () =>
            {
                bool off; DevTip(null, out off);
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.ScavId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.ScavId), new string[0]);
                if (!RunSession.DevGo(Sites.ScavId)) return "不对：出发不了";
                Refill();
                Route r = RunSession.DevRoute;
                Battle b = null;
                string tried = "";
                foreach (RouteNode n in Tonight.Order(r).Where(x => x.Layout != null && !x.Boss && x.Kind != RoomKind.Rest))
                {
                    if (!GrEnter(n)) { tried += " #" + n.Id + "进不去"; continue; }
                    Battle c = RunSession.Current;
                    int terr = c == null ? 0 : c.Units.Count(u => !u.IsAlly && !u.Down && !u.Pest && u.Attitude == Attitude.Territorial && u.Mood == Mood.Unaware);
                    tried += " #" + n.Id + " " + terr + "人";
                    if (terr > 0) { b = c; break; }
                    RunSession.DevAbandonRoom();
                }
                if (b == null) return "不对：路线上没有有护地盘、还没发现你的人的房（试过" + tried + "）";
                _roomOk = true;
                _rmEntry = b.Player.Pos;
                if (!Ready(b)) return "不对：" + _why;
                GameItem spare = GameBridge.SpawnById(R282Scarf);
                bool mayFight = spare != null && GearWindow.DevMayAdd(GearWindow.FirstArmorSlot + 1, spare);
                if (spare != null) GameBridge.DevToGround(spare, _rmScarf);
                Rules.Loadout st = RunSession.DevState;
                bool inArmor = GearWindow.HeadscarfIn() == _rmScarf;
                bool ok = b.Masked && inArmor && spare != null && !mayFight && st != null && st.Worn == null;
                return (ok ? "对" : "不对") + "：试过" + tried + "；Battle.Masked " + b.Masked + "（要 True）；头巾在护甲格、不算护甲件 " + inArmor
                    + "；护甲 " + (st != null ? (st.Worn != null ? st.Worn.Length : 0) + " 件（要 0）" : "没有状态")
                    + "；战斗中护甲格 2 收另一条头巾 " + mayFight + "（要 False" + (spare == null ? "，另一条生成不了" : "") + "）";
            });

            MCheck("rm-give", "贴着一个还没发现你的拾荒客：戴着头巾'给予'吃的被拒；同一刻当作没戴就能给（对照）", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：" + _why;
                if (!Ready(b)) return "不对：" + _why;
                Unit t = b.Units.FirstOrDefault(u => !u.IsAlly && !u.Down && !u.Pest && u.Attitude == Attitude.Territorial && u.Mood == Mood.Unaware);
                if (t == null) return "不对：没有还没发现你的拾荒客";
                Pos? spot = null;
                foreach (Pos p in new[] { new Pos(t.Pos.X - 1, t.Pos.Y), new Pos(t.Pos.X + 1, t.Pos.Y), new Pos(t.Pos.X, t.Pos.Y - 1), new Pos(t.Pos.X, t.Pos.Y + 1) })
                    if (b.Grid.InBounds(p) && Free(b, p)) { spot = p; break; }
                if (spot == null) return "不对：" + Nm(t) + " 旁边没有空格";
                string why = b.DevPlaceUnit(b.Player, spot.Value);
                if (why != null) return "不对：摆不到他旁边：" + why;
                b.Player.Items[(int)ItemKind.Food] = System.Math.Max(1, b.Player.Items[(int)ItemKind.Food]);
                string whyMasked, whyBare;
                bool canMasked = b.CanApply(BattleAction.Give(t.Id, ItemKind.Food), out whyMasked);

                int dur = b.MaskDur;
                b.MaskDur = -1; b.Masked = false;
                bool canBare = b.CanApply(BattleAction.Give(t.Id, ItemKind.Food), out whyBare);
                b.MaskDur = dur; b.Masked = true;
                _rmTarget = t.Id;
                bool ok = !canMasked && canBare;
                return (ok ? "对" : "不对") + "：" + Nm(t) + " 在 " + t.Pos + "，你在 " + b.Player.Pos + "；戴着头巾能给 " + canMasked + "（" + whyMasked + "，要 False）；当作没戴能给 " + canBare + "（" + whyBare + "，要 True）";
            });

            MCheck("rm-hostile", "警觉条摆到 19、结束回合被发现：护地盘的人直接翻脸，不喝问", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：" + _why;
                if (!Ready(b)) return "不对：" + _why;
                bool set;
                string s = DevCmds.SetAlert(19, 0, out set);
                if (!set) return "不对：摆警觉条：" + s;
                BattleView.DevDo(BattleAction.EndTurn());
                BattleView.DevSettle();
                List<Unit> terr = b.Units.Where(u => !u.IsAlly && !u.Pest && u.Attitude == Attitude.Territorial && u.SawYou).ToList();
                bool anyChallenge = b.Units.Any(u => !u.IsAlly && !u.Down && u.Mood == Mood.Challenging);
                bool hostile = terr.Count > 0 && terr.All(u => u.Down || u.Mood == Mood.Hostile);
                bool ok = hostile && !anyChallenge;
                string who = string.Join("、", terr.Select(u => Nm(u) + " " + u.Mood).ToArray());
                return (ok ? "对" : "不对") + "：被发现 " + b.Stats.Spotted + " 次；察觉你的护地盘的人 [" + who + "]（要都是 Hostile）；有人在喝问 " + anyChallenge + "（要 False）";
            });

            MCheck("rm-wear", "从入口离开这间房：头巾耐久按目击者掉下来（挨打掉血的已由战斗记录走），提示框写掉下来的数", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：" + _why;
                if (!Ready(b)) return "不对：" + _why;
                RulesConfig c = RunSession.Config;
                int before = GameBridge.ArmorNow(_rmScarf, c), max = GameBridge.ArmorMax(_rmScarf, c);
                if (b.Player.Pos != _rmEntry)
                {
                    string moved = b.DevPlaceUnit(b.Player, _rmEntry);
                    if (moved != null) return "不对：回不到入口：" + moved;
                }
                BattleView.DevReset();
                string why;
                if (!b.CanApply(BattleAction.Leave(), out why)) return "不对：离开不了：" + why;
                int witnesses = b.Witnesses().Count;
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                _roomOk = false;
                int after = GameBridge.ArmorNow(_rmScarf, c);
                string tip = GameBridge.DevTooltipText(_rmScarf);
                bool ok = witnesses > 0 && after < before && tip.Contains(Loc.T("nightrun.tip.armor_dur", after, max)) && tip.Contains(Loc.T("nightrun.tip.headscarf_head"));
                ProbeLog.Line("[巡检] 离房后头巾提示框：" + Flat(tip));
                return (ok ? "对" : "不对") + "：目击者 " + witnesses + " 个；身上耐久 " + before + " → " + after + "/" + max + "（要变少）；提示框写着这个数和头巾开头行 " + (tip.Contains(Loc.T("nightrun.tip.armor_dur", after, max)) && tip.Contains(Loc.T("nightrun.tip.headscarf_head")));
            });
            AddRepMaskOffStep();
        }

        private static void AddRepMaskOffStep()
        {
            MCheck("rm-in2", "再进一间房：还戴着头巾，这间房记成蒙面", () =>
            {
                Route r = RunSession.DevRoute;
                if (r == null) return "不对：不在路线上了";
                RulesConfig c = RunSession.Config;
                GameBridge.SetArmorNow(_rmScarf, GameBridge.ArmorMax(_rmScarf, c));
                int before = GameBridge.ArmorNow(_rmScarf, c);
                Battle b = null;
                foreach (RouteNode n in Tonight.Order(r).Where(x => x.Layout != null && !x.Boss && x.Kind != RoomKind.Rest))
                {
                    if (!GrEnter(n)) continue;
                    if (RunSession.Current != null && RunSession.Current.Masked) { b = RunSession.Current; break; }
                    RunSession.DevAbandonRoom();
                }
                if (b == null) return "不对：进不了第二间房";
                _roomOk = true;
                _rmOffDur = before;
                return "对：第二间房进来了，蒙面 " + b.Masked + "，头巾耐久 " + before;
            }, 1f);

            MCheck("rm-off", "战斗中把头巾拖出护甲格：这间房从此按没戴算，剩的耐久留在头巾身上", () =>
            {
                Battle b = Cur();
                if (b == null) return "不对：" + _why;
                if (!Ready(b)) return "不对：" + _why;
                RulesConfig c = RunSession.Config;
                int before = _rmOffDur;
                GameBridge.DevToGround(_rmScarf);
                bool masked = b.Masked;
                int after = GameBridge.ArmorNow(_rmScarf, c);
                RunSession.DevAbandonRoom();
                _roomOk = false;
                bool out_ = GearWindow.ArmorIn(0) != _rmScarf && GearWindow.ArmorIn(1) != _rmScarf;
                bool ok = out_ && !masked && after == before;
                return (ok ? "对" : "不对") + "：头巾出了护甲格 " + out_ + "；拿下来以后 Battle.Masked " + masked + "（要 False）；头巾耐久 " + before + " → " + after + "（要不变）";
            });
        }

        private static Pos _rmEntry;
        private static int _rmOffDur;
        private static bool _rmMayBoard;
        private static int _rmTarget = -1;
    }
}
#endif

#if !NR_RELEASE


namespace NightRun
{












    internal static partial class DevInspect
    {
        private static readonly List<GameItem> _rvMade = new List<GameItem>();
        private static double _rvBm0 = double.NaN;

        private static readonly string[] RvFactions =
        {
            StoreReputation.FACTION_LOWER_LEVEL, StoreReputation.FACTION_UPPER_LEVEL, StoreReputation.FACTION_SECURITY, StoreReputation.FACTION_BLACK_MARKET,
            StoreReputation.FACTION_REVOLUTION, StoreReputation.FACTION_TOURIST, StoreReputation.FACTION_CHURCH, StoreReputation.FACTION_CARTEL,
        };

        private static Dictionary<string, double> RvSnap()
        {
            var d = new Dictionary<string, double>();
            foreach (string f in RvFactions)
            {
                StoreReputation r = StoreReputation.GetStoreReputation(f);
                if (r != null) d[f] = r.GetReputationExact();
            }
            return d;
        }


        private static int RvSetBm(double v)
        {
            StoreReputation r = Guarantee.BlackMarket();
            if (r == null) return int.MinValue;
            if (double.IsNaN(_rvBm0)) _rvBm0 = r.GetReputationExact();
            r.ModReputationRaw(v - r.GetReputationExact());
            return r.GetReputation();
        }

        private static int RvBm() { StoreReputation r = Guarantee.BlackMarket(); return r != null ? r.GetReputation() : int.MinValue; }

        private static GameItem RvMake(bool toShop)
        {
            GameItem it = ModHelper.SpawnItem(Guarantee.Id);
            if (it == null) return null;
            _rvMade.Add(it);
            if (toShop) GraphUtils.EmporiumTryAdd(it);
            return it;
        }


        private static string RvUse(GameItem it, bool force)
        {
            bool may = it.mayActivateSlotItemFunc != null && it.mayActivateSlotItemFunc(it, it.parentInventory, null);
            bool can = it.canActivateSlotItemFunc != null && it.canActivateSlotItemFunc(it, it.parentInventory, null);
            Guarantee.LastResult = "";
            if ((may && can) || force) it.onActivateSlotItemFunc(it, it.parentInventory, null);
            return "may " + may + "、can " + can + "、结果「" + Guarantee.LastResult + "」";
        }

        private static void RvCleanup()
        {
            foreach (GameItem it in _rvMade)
                if (it != null && it.parentInventory != null) ProbeLog.Try("无人测试 rep-voucher：销毁", it.Destroy);
            _rvMade.Clear();
        }

        private static void AddVoucherSteps()
        {
            _room = "rep-voucher";
            _rvMade.Clear();
            _rvBm0 = double.NaN;
            KeepAfterLeave = true;

            MCheck("rv-night", "营地出发停在路线图上，黑市 −80：担保函双击不能用、硬调回调也不理，声望不变、不销毁、提示框不写'双击以使用'", () =>
            {
                if (!GoWith(Sites.ScavId, TonightKind.None)) return "不对：" + _why;
                if (!RunSession.Active) return "不对：出发后 RunSession.Active 是假";
                int bm = RvSetBm(-80);
                GameItem it = RvMake(false);
                if (it == null) return "不对：生成不了 " + Guarantee.Id + "（物品没注册？）";
                if (!Guarantee.Has(it)) return "不对：造出来的担保函身上没挂双击回调";
                string tip = GameBridge.DevTooltipText(it);
                int used0 = Guarantee.UsedCount;
                string use = RvUse(it, false);
                bool canNight = it.canActivateSlotItemFunc(it, null, null);
                string forced = RvUse(it, true);
                int after = RvBm();
                bool kept = Guarantee.UsedCount == used0;
                bool ok = bm == -80 && after == -80 && !canNight && Guarantee.LastResult == "夜行里" && kept && !tip.Contains(Loc.T("nightrun.guarantee.hint"));
                RvCleanup();
                return (ok ? "对" : "不对") + "：黑市摆成 " + bm + "；照原版双击 " + use + "；硬调 " + forced + "；之后黑市 " + after + "（要 -80），担保函还在 " + kept + "；提示框「" + tip + "」（不该有双击提示）";
            });

            _steps.Add(new Step
            {
                Slug = "rv-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) RunSession.DevHomeDirect();
                    return true;
                }
            });

            MCheck("rv-use", "店里黑市 −80（黑名单、无法参保开着）：双击 → 黑市 0、担保函没了、两样特权关掉、别的派系不变；−150 再用一张也回到 0", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                int bm = RvSetBm(-80);
                bool dis0 = StoreReputation.IsPerkUnlocked("BM_DISTRUSTED"), un0 = StoreReputation.IsPerkUnlocked("BM_UNINSURABLE");
                Dictionary<string, double> before = RvSnap();
                GameItem it = RvMake(true);
                if (it == null) return "不对：生成不了担保函";
                bool inShop = it.parentInventory != null;
                string tip = GameBridge.DevTooltipText(it);
                string use = RvUse(it, false);
                StoreReputation rep = Guarantee.BlackMarket();
                double exact = rep != null ? rep.GetReputationExact() : double.NaN;
                bool gone = it.parentInventory == null;
                bool dis1 = StoreReputation.IsPerkUnlocked("BM_DISTRUSTED"), un1 = StoreReputation.IsPerkUnlocked("BM_UNINSURABLE");
                Dictionary<string, double> afterSnap = RvSnap();
                var moved = new List<string>();
                foreach (var kv in before)
                    if (kv.Key != StoreReputation.FACTION_BLACK_MARKET && afterSnap.ContainsKey(kv.Key) && afterSnap[kv.Key] != kv.Value)
                        moved.Add(kv.Key + " " + kv.Value + "→" + afterSnap[kv.Key]);
                if (bm != -80) r.Add("黑市摆不成 -80（" + bm + "）");
                if (!dis0 || !un0) r.Add("-80 时黑名单 " + dis0 + "、无法参保 " + un0 + "（预期都开着）");
                if (!tip.Contains(Loc.T("nightrun.guarantee.hint"))) r.Add("店里提示框没有'双击以使用'：" + tip);
                if (Guarantee.LastResult != "用上了") r.Add("双击结果不是'用上了'");
                if (exact != 0) r.Add("用完黑市精确值 " + exact + "（要 0）");
                if (!gone) r.Add("担保函没用掉");
                if (dis1 || un1) r.Add("用完黑名单 " + dis1 + "、无法参保 " + un1 + "（要都关掉）");
                if (moved.Count > 0) r.Add("别的派系动了：" + string.Join("、", moved.ToArray()));
                string s1 = "-80 → 在店里 " + inShop + "，" + use + "，用完黑市 " + exact + "，担保函没了 " + gone + "，特权 黑名单 " + dis0 + "→" + dis1 + "、无法参保 " + un0 + "→" + un1 + "，别的派系变了 " + moved.Count + " 个";

                int low = RvSetBm(-150);
                GameItem it2 = RvMake(true);
                string use2 = it2 != null ? RvUse(it2, false) : "生成不了";
                int after2 = RvBm();
                bool gone2 = it2 != null && it2.parentInventory == null;
                if (after2 != 0 || !gone2) r.Add("摆成 " + low + " 后用：黑市 " + after2 + "、用掉 " + gone2);
                string s2 = "；摆 -150 读出 " + low + "（原版下限照实记），" + use2 + "，之后 " + after2 + "，用掉 " + gone2;
                RvCleanup();
                return (r.Count == 0 ? "对：" : "不对：" + string.Join("；", r.ToArray()) + "。") + s1 + s2;
            });

            MCheck("rv-zero", "黑市 0、+5 各双击一次：不用掉、声望不变、结果'用不上'", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                string s = "";
                foreach (int v in new[] { 0, 5 })
                {
                    int set = RvSetBm(v);
                    GameItem it = RvMake(true);
                    if (it == null) return "不对：生成不了担保函";
                    string use = RvUse(it, false);
                    int after = RvBm();
                    bool kept = it.parentInventory != null;
                    if (set != v || after != v || !kept || Guarantee.LastResult != "用不上") r.Add("黑市 " + v + "：摆成 " + set + "，" + use + "，之后 " + after + "，还在 " + kept);
                    s += "黑市 " + set + "：" + use + "，之后 " + after + "，还在 " + kept + "；";
                }
                RvCleanup();
                return (r.Count == 0 ? "对：" : "不对：" + string.Join("；", r.ToArray()) + "。") + s;
            });

            MCheck("rv-place", "notes_given 清掉第 128 位按导师的放法放一次：柜台多一张担保函、位记上；再放一次不再多；基础价 0", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                int saved = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                int start = saved & ~Mentor.GuaranteeBit;
                var before = new HashSet<GameItem>(SellerAmmo.CounterItems());
                int g1 = Mentor.PlacePages(Mentor.GuaranteeBit, start, "无人测试 rep-voucher 第一次");
                List<GameItem> new1 = SellerAmmo.CounterItems().Where(x => !before.Contains(x)).ToList();
                int g2 = Mentor.PlacePages(Mentor.GuaranteeBit, g1, "无人测试 rep-voucher 第二次");
                List<GameItem> new2 = SellerAmmo.CounterItems().Where(x => !before.Contains(x)).ToList();
                GameItem placed = new1.FirstOrDefault(x => x.identifier == Guarantee.Id);
                long value = placed != null ? placed.GetBaseValue() : -1;
                bool hooked = placed != null && Guarantee.Has(placed);
                foreach (GameItem x in new2) _rvMade.Add(x);
                int now = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                bool ok = placed != null && new1.Count == 1 && (g1 & Mentor.GuaranteeBit) != 0 && g2 == g1 && new2.Count == 1 && value == 0 && hooked && now == saved;
                string names = string.Join("、", new2.Select(x => x.identifier + "「" + x.name + "」").ToArray());
                RvCleanup();
                return (ok ? "对" : "不对") + "：第一次柜台新多 " + new1.Count + " 件、位 " + ((g1 & Mentor.GuaranteeBit) != 0) + "；第二次后共新多 " + new2.Count + " 件（要 1）、位不变 " + (g2 == g1)
                    + "；新的是 " + names + "；基础价 " + value + "（要 0）、挂了双击回调 " + hooked + "；存档里 notes_given " + now + "（测前 " + saved + "，这步不写存档）";
            });

            MCheck("rv-restore", "复原：黑市回到测前的值，测试造的担保函销毁", () =>
            {
                RvCleanup();
                StoreReputation rep = Guarantee.BlackMarket();
                if (rep == null || double.IsNaN(_rvBm0)) return "对：没改过黑市";
                rep.ModReputationRaw(_rvBm0 - rep.GetReputationExact());
                double now = rep.GetReputationExact();
                bool ok = System.Math.Abs(now - _rvBm0) < 1e-6;
                return (ok ? "对" : "不对") + "：黑市 " + now + "（测前 " + _rvBm0 + "）";
            });
        }
    }
}
#endif
