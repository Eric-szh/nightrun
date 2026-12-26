#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{









    internal static partial class DevInspect
    {
        private static int _chMed = -1, _chNear = -1;
        private static Route _chRoute;
        private static int _chSteps0, _chCount0;

        private static string ChLine(string s) { ProbeLog.Line("[chase877] " + s); return s; }

        private static void AddChase877Steps()
        {
            _room = "chase877";
            MCheck("ch-route", "进上层区路线图：还没有追兵", () =>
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
                Refill();
                Route r = RunSession.DevRoute;
                _chRoute = r;
                if (r == null || !r.Net || !GateTrip.On(r)) return "不对：不是上层区路网图";
                _chMed = -1;
                foreach (RouteNode n in r.Nodes) if (n.Theme == UpperStorage.ThemeMed && _chMed < 0) _chMed = n.Id;
                bool ok = _chMed >= 0 && GateTrip.SquadsOf(r).Count == 0;
                return ChLine((ok ? "对" : "不对") + "：医疗主题房 #" + _chMed + "，路线上追兵 " + GateTrip.SquadsOf(r).Count + " 队（该是 0）");
            });

            _steps.Add(new Step
            {
                Slug = "ch-toast", Name = "走进医疗区冷库（还没刷过卡）：弹刷卡后果的提示条，人还没翻脸", Shot = true, Pause = 1.2f,
                Look = "战斗画面里有一条红色提示条'刷卡开启隔间将惊动所有守卫。此后进入的房间内守卫均为敌对，并有追兵前来。'，字全、没出界",
                Stage = () => RunSession.DevEnterAny(_chMed),
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：没进医疗主题房";
                    string want = Loc.T("nightrun.gate.swipe_warn");
                    int calm = b.Units.Count(u => !u.IsAlly && !u.Down && !u.Pest && u.Mood != Mood.Hostile);
                    bool ok = want != "nightrun.gate.swipe_warn" && RunSession.DevLastNotify == want && calm > 0;
                    return ChLine((ok ? "对" : "不对") + "：提示条「" + RunSession.DevLastNotify + "」，没敌对的 " + calm + " 人（该大于 0）");
                }
            });

            MCheck("ch-swipe", "进医疗主题房、给一张医疗卡、刷开隔间门：路线上多出两队（一快一慢）", () =>
            {
                string why;
                GameItem card = RunSession.DevSpawnInPocket(KeyCards.Ids[2], out why);
                if (card == null) return "不对：医疗卡生成不了：" + why;
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在医疗主题房里";
                Door door = b.Doors.FirstOrDefault(d => d.CardDept == 2);
                if (door == null) return "不对：房里没有医疗部门的卡门";
                if (b.Player.Keys[2] < 1) b.Player.Keys[2] = 1;
                if (!GtPutNear(b, door.Pos)) return "不对：门旁边没有空格";
                if (!GtDo(b, BattleAction.Swipe(door.Id, 2), out why)) return "不对：刷不了：" + why;
                Route r = _chRoute;
                int fast = GateTrip.SquadsOf(r).Count(s => s.Fast), slow = GateTrip.SquadsOf(r).Count(s => !s.Fast);
                int steps;
                bool counting = b.ChaseCounting(out steps);
                int calm = b.Units.Count(u => !u.IsAlly && !u.Down && !u.Pest && u.Mood != Mood.Hostile);
                if (calm > 0) return ChLine("不对：刷完卡这间还有 " + calm + " 人没转敌对（看板 955）");
                bool ok = door.Open && GateTrip.SwipedOf(r) == 1 && GateTrip.SquadsOf(r).Count == 2 && fast == 1 && slow == 1 && b.MercPostSwipe && counting && b.RadioId >= 0;
                return ChLine((ok ? "对" : "不对") + "：门" + (door.Open ? "开了" : "没开") + "；路线上追兵 " + GateTrip.SquadsOf(r).Count + " 队（快 " + fast + "、慢 " + slow + "，该是 2 队一快一慢）：" + RunSession.DevChasers()
                    + "；右栏在数 " + counting + "，还差 " + steps + " 站；对讲机 #" + b.RadioId + "，他还有 " + b.RadioLeft() + " 回合叫下一队");
            });
            _steps.Add(new Step
            {
                Slug = "ch-panel", Name = "刷完卡的房间：右栏有追兵这一行、带对讲机的人头上有小标", Shot = true, Pause = 1.2f,
                Look = "战斗画面右栏（你的状态）里有一行'追兵：还差 N 站'；房里有一个敌人头上有带小号数字的对讲机小标（奶白机身、灰屏、红钮的像素对讲机，看板 882）；没压住别的、字是中文",
                Stage = () => { BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：不在房间里";
                    int steps;
                    bool counting = b.ChaseCounting(out steps);
                    string want = Loc.T("nightrun.chase.status");
                    return ChLine((counting && want != "" && want != "nightrun.chase.status" ? "对" : "不对") + "：在数 " + counting + "，还差 " + steps + " 站，标题「" + want + "」");
                }
            });

            _steps.Add(new Step
            {
                Slug = "ch-radio-tip", Name = "指着对讲机小标：出说明框", Shot = true, Pause = 1.2f,
                Look = "带对讲机的人头上状态一排里有红色对讲机小标，和意图一排的图标同样大、认得出；说明框写刷卡后每 4 回合呼叫一队追兵、还有几回合，字全、没出界",
                Stage = () => { BattleView.DevRedraw(); return true; },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    Unit u = b == null ? null : b.Units.FirstOrDefault(x => b.IsRadio(x));
                    if (u == null) return "不对：房里没有带对讲机的人";
                    string want = Loc.T("nightrun.chase.status_radio_tip", b.Cfg.RadioCallRounds);
                    for (int i = 0; i < 12; i++)
                    {
                        string tip = BattleView.DevHeadStatusHover(u, i);
                        if (tip == null) break;
                        if (tip.StartsWith(want)) return ChLine("对：第 " + (i + 1) + " 个小标，头上画着「" + BattleView.DevHeadNames(u) + "」，说明「" + tip.Replace('\n', '/') + "」");
                    }
                    return ChLine("不对：他头上没有指得到的对讲机小标，画着「" + BattleView.DevHeadNames(u) + "」");
                }
            });

            MCheck("ch-rounds", "再打几回合：对讲机叫来一队、追兵走一站", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                Route r = _chRoute;
                int steps0;
                b.ChaseCounting(out steps0);
                int count0 = GateTrip.SquadsOf(r).Count;
                string why = "";


                for (int i = 0; i < 8 && !b.IsOver && GateTrip.SquadsOf(r).Count <= count0; i++)
                {
                    Cheats.DevForce = Cheats.God = true; Cheats.Apply(b);
                    b.Player.Hp = b.Player.MaxHp;
                    b.Player.AP = b.Cfg.ActionPoints;
                    if (!GtDo(b, BattleAction.EndTurn(), out why)) break;
                }
                Cheats.DevForce = Cheats.God = false; Cheats.Apply(b);
                int steps1;
                b.ChaseCounting(out steps1);
                bool ok = GateTrip.SquadsOf(r).Count == count0 + 1 && (steps1 < steps0 || steps1 == -1);
                return ChLine((ok ? "对" : "不对") + "：打到回合 " + b.Round + "；路线上 " + count0 + " → " + GateTrip.SquadsOf(r).Count + " 队（对讲机叫了一队，该多 1）；还差 " + steps0 + " → " + steps1 + " 站（该少）" + (why != "" ? "；停在：" + why : "") + "；" + RunSession.DevChasers());
            });

            MCheck("ch-leave", "把房记成做完、退回路线图", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                Route r = _chRoute;
                if (!r.Nodes[_chMed].Done || r.Current != _chMed) RunSession.DevSetHere(_chMed);
                return ChLine((RunSession.Current == null ? "对" : "不对") + "：站在 #" + r.Current + "，追兵：" + RunSession.DevChasers());
            });
            _steps.Add(new Step
            {
                Slug = "ch-map", Name = "路线图：追兵是站旁边的红点", Shot = true, Pause = 1.2f,
                Look = "路线图上有追兵的地方是站右下方一个红点（几队往下叠），没有字牌；没盖住站名和出口的字",
                Stage = () => true,
                Check = () =>
                {
                    Route r = _chRoute;
                    bool ok = GateTrip.SquadsOf(r).Count >= 2 && RunSession.DevRoute != null;
                    return ChLine((ok ? "对" : "不对") + "：路线上 " + GateTrip.SquadsOf(r).Count + " 队：" + RunSession.DevChasers());
                }
            });

            _steps.Add(new Step
            {
                Slug = "ch-dots", Name = "两队和你同站：指着每个红点的圆心都出追兵说明（看板 1231）", Shot = true, Pause = 1.2f,
                Look = "路线图上主角圆点右下两个红点，其中一个上面浮着追兵说明框，字全、没出界",
                Stage = () =>
                {
                    Route r = _chRoute;
                    _chAt = GateTrip.SquadsOf(r).Select(s => s.At).ToArray();
                    foreach (ChaserSquad s in GateTrip.SquadsOf(r).Take(2)) { s.At = r.Current; s.Delay = 0; }
                    return RunSession.DevStage("route", 0);
                },
                Check = () =>
                {
                    string line;
                    bool ok = RouteMap.DevChaserHover(out line);
                    string blocked;
                    ok &= RouteMap.DevChaserBlocks(out blocked);
                    line += "；" + blocked;
                    Route r = _chRoute;
                    for (int i = 0; i < _chAt.Length; i++) GateTrip.SquadsOf(r)[i].At = _chAt[i];
                    return ChLine((ok ? "对" : "不对") + "：" + line);
                }
            });

            MCheck("ch-meet", "去相邻的一站、慢的一队已经在那站等着：进房时他们就在房里", () =>
            {
                Route r = _chRoute;
                List<int> opts = RouteNet.Options(r, RunSession.DevCfg);
                _chNear = -1;
                foreach (int id in opts)
                {
                    if (id < 0 || id == r.Current || id >= r.Nodes.Count) continue;
                    RouteNode n = r.Nodes[id];
                    if (n.Layout != null && n.Kind != RoomKind.Rest && !n.Done) { _chNear = id; break; }
                }
                if (_chNear < 0) return "不对：旁边没有能进的站";
                ChaserSquad slow = GateTrip.SquadsOf(r).FirstOrDefault(s => !s.Fast && !s.Fight);
                if (slow == null) return "不对：没有慢的一队可摆";
                slow.At = _chNear;
                slow.Skip = true;
                slow.Delay = 0;
                Toast.DevRecent.Clear();
                if (!RunSession.DevEnterAny(_chNear)) return "不对：进不了 #" + _chNear + "（" + RunSession.DevChaseLast + "）";
                string said = Loc.T("nightrun.chase.run_enter");
                int times = Toast.DevRecent.Count(t => t == said);
                Battle b = RunSession.Current;
                int placed = b == null ? -1 : b.Units.Count(u => !u.IsAlly && u.ChaseSquad == slow.Id && !u.Down);
                int own = b == null ? -1 : b.Units.Count(u => !u.IsAlly && !u.Down && !u.Pest && u.ChaseSquad < 0);
                int calm = b == null ? -1 : b.Units.Count(u => !u.IsAlly && !u.Down && !u.Pest && u.ChaseSquad < 0 && u.Mood != Mood.Hostile);
                ChLine((own > 0 && calm == 0 ? "对" : "不对") + "：刷卡后进下一间，这间自己的守卫 " + own + " 人，没敌对的 " + calm + "（该是 0，看板 955）");
                bool ok = b != null && own > 0 && calm == 0 && placed == slow.Men.Count && RunSession.DevChaseLast.StartsWith("房间") && times == 1;
                return ChLine((ok ? "对" : "不对") + "：进 #" + _chNear + "，在房里的追兵 " + placed + " 人（该是 " + slow.Men.Count + "），碰上记「" + RunSession.DevChaseLast + "」，「" + said + "」弹了 " + times + " 次：" + Toast.DevRecentText);
            });
            _steps.Add(new Step
            {
                Slug = "ch-meet-room", Name = "碰上的那间房：追兵已经在房里朝着你", Shot = true, Pause = 1.2f,
                Look = "战斗画面里有一队两个人已经站在房里（步枪手和重甲的），不是从门口进来的；右栏仍有'追兵'一行",
                Stage = () => { BattleView.DevRedraw(); return true; },
                Check = () => ChLine("对：（看截图）" + RunSession.DevChasers())
            });
            MCheck("ch-settle", "打倒一个、留一个带伤：退回路线图，活着的带着伤留在路线上", () =>
            {
                Battle b = RunSession.Current;
                Route r = _chRoute;
                if (b == null) return "不对：不在房间里";
                var chasers = b.Units.Where(u => !u.IsAlly && u.ChaseSquad >= 0 && !u.Down).ToList();
                if (chasers.Count < 2) return "不对：房里的追兵不到 2 个（" + chasers.Count + "）";
                Unit dead = chasers[0], hurt = chasers[1];
                dead.Hp = 0; dead.Down = true; dead.Body = BodyState.Dead;
                hurt.Hp = Math.Max(1, hurt.MaxHp / 3);
                int hp = hurt.Hp, squad = hurt.ChaseSquad, slot = hurt.ChaseSlot;
                string why;

                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                ChaserSquad s = Chasers.Find(r, squad);
                ChaserMan m = s == null ? null : s.Men.FirstOrDefault();
                bool ok = s != null && m != null && m.Hp == hp && s.Men.Count == 1 && !s.Fight;
                return ChLine((ok ? "对" : "不对") + "：这队剩 " + (s == null ? -1 : s.Men.Count) + " 人（该是 1），伤着的血 " + (m == null ? -1 : m.Hp) + "（该是 " + hp + "），不在对局里 " + (s != null && !s.Fight) + "：" + RunSession.DevChasers());
            });
            MCheck("ch-door", "一队和你从同一站动身进旁边一间：走进来的从你进来的那扇门进（看板 1278）", () =>
            {
                Route r = _chRoute;
                RunSession.DevSetHere(_chMed);
                int from = r.Current;

                int to = RouteNet.Options(r, RunSession.DevCfg).FirstOrDefault(id => id >= 0 && id < r.Nodes.Count && id != from && r.Nodes[id].Layout != null && r.Nodes[id].Kind != RoomKind.Rest && !r.Nodes[id].Done
                    && RouteNet.Move(r, id, RunSession.DevCfg).Path.Count == 2);
                ChaserSquad s = GateTrip.SquadsOf(r).Where(x => !x.Fight).OrderByDescending(x => x.Men.Count).FirstOrDefault();
                if (from != _chMed || s == null || r.Nodes[to].Done || to == from) return "不对：摆不出（站 " + from + "，旁边 " + to + "）";
                GateTrip.SquadsOf(r).RemoveAll(x => x != s);
                s.At = from;
                s.Fast = true;
                s.Delay = 0;
                if (!RunSession.DevEnterAny(to)) return "不对：进不了 #" + to;
                Battle b = RunSession.Current;
                if (b == null) return "不对：没开打";
                Cheats.DevForce = Cheats.God = true; Cheats.Apply(b);
                string why;
                bool turned = GtDo(b, BattleAction.EndTurn(), out why);
                Cheats.DevForce = Cheats.God = false; Cheats.Apply(b);
                BattleView.DevRedraw();
                List<Unit> came = b.Units.Where(u => !u.IsAlly && u.ChaseSquad == s.Id).ToList();
                int near = came.Count(u => Math.Abs(u.Pos.X - b.Entry.X) < Math.Abs(u.Pos.X - b.Exit.X));
                bool ok = turned && r.CameFrom == from && came.Count == s.Men.Count && near == came.Count;
                return ChLine((ok ? "对" : "不对") + "：从 #" + from + " 进 #" + to + "（记的来路 #" + r.CameFrom + "），进场 " + came.Count + "/" + s.Men.Count + " 人，靠进来那扇门的 " + near + "：" + string.Join(" ", came.Select(u => "(" + u.Pos.X + "," + u.Pos.Y + ")").ToArray()) + (turned ? "" : "；结束回合不了：" + why));
            });
            _steps.Add(new Step
            {
                Slug = "ch-door-room", Name = "追兵从你进来的那扇门进场", Shot = true, Pause = 1.2f,
                Look = "战斗画面里追兵站在左边你进来的那扇门附近（不是右边出口那扇），没有人贴着主角或站在主角身上",
                Stage = () => { BattleView.DevRedraw(); return true; },
                Check = () => ChLine("对：（看截图）" + RunSession.DevChasers())
            });
            MCheck("ch-door-leave", "清掉这间、退回路线图", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return "不对：不在房间里";
                string why;
                b.DevCompleteObjective();
                if (!GtLeave(b, false, out why)) return "不对：离开不了：" + why;
                return ChLine((RunSession.Current == null ? "对" : "不对") + "：回到路线图");
            });
            MCheck("ch-finish", "开发收尾", () =>
            {
                RunSession.DevCloseCapture();
                RunSession.DevAmbushOff = null;
                RunSession.DevAmbushHold = false;
                if (RunSession.Active) RunSession.DevAbandonRun();
                AmResetSwitches();
                RunSession.DevDenSeen = null;
                return ChLine((!RunSession.Active ? "对" : "不对") + "：这一趟" + (RunSession.Active ? "还在进行" : "结束了"));
            }, 2f);
            MCheck("ch-texts", "nightrun.chase.* 的字都读得出，不是键名原样（英文下也不含中文）", () =>
            {
                string[] keys = { "status", "status_tip", "status_left", "status_radio", "status_radio_tip", "radio_called", "log_come", "run_enter", "tag_fast", "tag_slow",
                    "tag_tip_fast", "tag_tip_slow", "tag_tip_next", "tag_tip_late", "tag_tip_hurt" };
                bool en = (GameText.Code() ?? "").StartsWith("en");
                var bad = new List<string>();
                foreach (string k in keys)
                {
                    string full = "nightrun.chase." + k;
                    string t = Loc.T(full, 3, 2, 4);
                    if (string.IsNullOrEmpty(t) || t == full || t.Contains(full)) { bad.Add(k + "→键名原样"); continue; }
                    if (en && t.Any(c => c >= '一' && c <= '鿿')) bad.Add(k + "→英文里有中文「" + t + "」");
                }
                return ChLine((bad.Count == 0 ? "对" : "不对") + "：读了 " + keys.Length + " 个键（" + (en ? "英文" : "中文") + "）" + (bad.Count > 0 ? "，有问题：" + string.Join("；", bad.ToArray()) : "，都有字"));
            });
        }

        private static int[] _chAt;
    }

    internal static partial class RouteMap
    {

        internal static bool DevChaserBlocks(out string line)
        {
            Canvas sc = _devRoot.GetComponentInParent<Canvas>();
            Camera cam = sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            Transform layer = _devRoot.Find("chase_hits");
            int seen = 0, under = 0;
            foreach (SpriteButton b in _devRoot.GetComponentsInChildren<SpriteButton>())
            {
                var rect = (RectTransform)b.transform;
                if (layer == null || rect.IsChildOf(layer)) continue;
                var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { position = RectTransformUtility.WorldToScreenPoint(cam, rect.TransformPoint(rect.rect.center)) };
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, hits);
                seen++;
                if (hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(layer)) under++;
            }
            line = "站圈和卡片中心 " + seen + " 处，被红点点击区盖住 " + under + " 处";
            return layer != null && seen > 0 && under == 0;
        }


        internal static bool DevChaserHover(out string line)
        {
            var said = new List<string>();
            bool all = DevChasers.Count >= 2;
            Canvas sc = _devRoot.GetComponentInParent<Canvas>();
            Camera cam = sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            foreach (string dot in DevChasers)
            {
                string[] xy = dot.Substring(dot.LastIndexOf(' ') + 1).Split(',');
                Vector2 at = new Vector2(float.Parse(xy[0]), float.Parse(xy[1]));
                var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { position = RectTransformUtility.WorldToScreenPoint(cam, _devRoot.TransformPoint(new Vector3(at.x, -at.y, 0f))) };
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, hits);
                _devTip = "";

                GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
                RowHover row = top != null ? top.GetComponentInParent<RowHover>() : null;
                SpriteButton button = top != null ? top.GetComponentInParent<SpriteButton>() : null;
                Action<bool> hover = row != null ? row.OnHover : button != null ? button.OnHover : null;
                if (hover != null) hover(true);
                bool ok = (_devTip ?? "").Contains(Loc.T("nightrun.chase.status"));
                if (hover != null) hover(false);
                all &= ok;
                said.Add(dot.Substring(0, dot.IndexOf(' ')) + " " + (ok ? "指得出" : "指不出（最上层 " + (hits.Count > 0 ? hits[0].gameObject.name : "没有") + "）"));
            }
            line = "红点 " + DevChasers.Count + " 个：" + string.Join("；", said.ToArray());
            return all;
        }
    }
}
#endif
