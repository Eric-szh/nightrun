#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static Container _bxBox, _bxOther;
        private static int _bxTotal;
        private static string _bxTaken;
        private static int _bxLoot0, _bxHot0;
        private static long _bxStolen0;
        private static List<string> _bxPlanned = new List<string>();
        private static List<GameItem> _bxKept;

        private static GameItem _bxCovItem;
        private static UnityEngine.Vector2 _bxCovAt;
        private static string _bxCovNote = "";
        private static bool _bxCovOk;







        private static void CoverProbe()
        {
            GameGridInventory g = LootWindow.DevGrid;
            GameItem last = null;
            if (g != null && g.childItems != null)
                foreach (GameItem c in g.childItems) if (c != null && LootWindow.DevIsCovered(c)) last = c;
            if (last == null) { _bxCovNote = "格子里没有盖着的"; return; }
            UnityEngine.Vector2 at;
            if (!ItemCellPoint(last, out at)) { _bxCovNote = last.identifier + " 没有渲染节点，算不出指哪"; return; }
            _bxCovItem = last;
            _bxCovAt = at;
            bool may = MayRemoveOf(last);
            string top;
            bool hit = RayHitsItem(last, at, out top);
            _bxCovOk = !may && !hit;
            _bxCovNote = last.identifier + " 盖着：原版答应拿出 " + may + "，鼠标在 (" + UnityEngine.Mathf.Round(at.x) + "," + UnityEngine.Mathf.Round(at.y) + ") 落在它身上 " + hit + "（最上面是 " + top + "）";
            ProbeLog.Line("[巡检] 盖着的拖不拖得动：" + _bxCovNote);
        }

        private static bool MayRemoveOf(GameItem it)
        {
            bool may = true;
            ProbeLog.Try("问能不能拿出", () => may = it.MayRemove());
            return may;
        }


        private static bool ItemCellPoint(GameItem it, out UnityEngine.Vector2 screen)
        {
            screen = UnityEngine.Vector2.zero;
            GameItemElement el = it as GameItemElement;
            UnityEngine.RectTransform mid = el != null ? el.rectTransform : null;
            if (mid == null) return false;
            int g = 16;
            try { if (UISettings.current != null && UISettings.current.gridSize > 0) g = UISettings.current.gridSize; } catch (Exception) { }
            UnityEngine.Canvas sc = mid.GetComponentInParent<UnityEngine.Canvas>();
            UnityEngine.Camera cam = sc != null && sc.rootCanvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            screen = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, mid.TransformPoint(new UnityEngine.Vector3(g / 2f, -g / 2f, 0f)));
            return true;
        }





        private static bool RayHitsItem(GameItem it, UnityEngine.Vector2 screen, out string top)
        {
            top = "没有东西";
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) { top = "没有 EventSystem"; return false; }
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, hits);
            GameItemElement el = it as GameItemElement;
            foreach (UnityEngine.EventSystems.RaycastResult r in hits)
            {
                if (r.gameObject == null) continue;
                TreeNodeRender tn = r.gameObject.GetComponent<TreeNodeRender>();
                if (tn == null) continue;
                top = "带 TreeNodeRender 的 " + r.gameObject.name;
                return el != null && el.handler != null && tn.transform.IsChildOf(el.handler.transform);
            }
            if (hits.Count > 0 && hits[0].gameObject != null) top = "没有带 TreeNodeRender 的，最上面是 " + hits[0].gameObject.name;
            return false;
        }
        private static int _bxOpts;

        private static void AddBoxSteps()
        {

            LayoutEntry room = LayoutCatalog.All().Where(e => e.Site == LayoutCatalog.DenSite).OrderByDescending(e => BoxLoot.Marks(e.Layout).Count).First();
            ExpEnter(room.Slug, "搜箱子弹容器窗口（" + BoxLoot.Marks(room.Layout).Count + " 个箱子）");
            _steps.Add(new Step
            {
                Slug = "box-open", Name = "站到东西最多的箱子旁边，搜索（连拍看揭晓）",
                Look = "先弹出'箱子'窗口（原版灰色容器窗口、标题牌'容器'），每件东西一打开就按大小占好格子、盖着暗块和三个点（三格宽以上写'载入中……'），看不出是什么；"
                    + "轮到的那件框和点变亮、三个点依次亮（没有进度条），等够时间露出来，一件接一件，值钱的后出、等得久；窗口不压住箱子周围 4 格、不压背包窗口",

                Frames = 60, IntervalMs = 250, LogTail = 4, NoOverlay = true,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    _bxBox = null; _bxOther = null; _bxTotal = 0;
                    foreach (Container c in b.Containers)
                    {
                        c.Searched = false; c.Emptied = false;
                        int n = RunSession.DevBoxLeft(c.Id).Count;
                        Pos s;
                        if (!Beside(b, c.Pos, out s)) continue;
                        if (_bxBox == null || n > _bxTotal) { if (_bxBox != null && _bxOther == null) _bxOther = _bxBox; _bxBox = c; _bxTotal = n; }
                        else if (_bxOther == null) _bxOther = c;
                    }
                    if (_bxBox == null || _bxTotal < 2) return Fail("没有一个旁边能站、里面至少 2 件的箱子（最多 " + _bxTotal + " 件）");


                    List<BoxItem> left = RunSession.DevBoxLeft(_bxBox.Id);
                    left.Clear();
                    foreach (string id in new[] { "small_pistol_ammo", "red_beer", "pipe_weapon", "shotgun" }) left.Add(new BoxItem { Id = id, Units = 1 });
                    _bxTotal = left.Count;
                    _bxPlanned = RunSession.DevBoxLeft(_bxBox.Id).ConvertAll(e => e.Id);
                    Pos stand;
                    Beside(b, _bxBox.Pos, out stand);
                    Teleport(b, stand);
                    BattleView.DevReset();
                    return true;
                },
                Act = () =>
                {
                    bool done = BattleView.DevDo(BattleAction.Search(_bxBox.Id));

                    _bxCovItem = null; _bxCovNote = "没试"; _bxCovOk = false;
                    if (done && LootWindow.IsOpen) ProbeLog.Try("试盖着的拖不拖得动", CoverProbe);
                    return done;
                },
                Check = () =>
                {
                    bool open = LootWindow.IsOpen && LootWindow.Box == _bxBox.Id;

                    var order = LootWindow.DevPlanOrder.ToList();
                    SiteLootTable den = SiteLoot.For(Sites.DenId);
                    bool sorted = true;
                    for (int i = 1; i < order.Count; i++)
                    {
                        int t0 = Math.Max(0, den.TierOf(order[i - 1])), t1 = Math.Max(0, den.TierOf(order[i]));
                        if (t1 < t0 || (t1 == t0 && GameBridge.ItemInfo(order[i]).Value < GameBridge.ItemInfo(order[i - 1]).Value)) sorted = false;
                    }
                    bool same = order.OrderBy(x => x).SequenceEqual(_bxPlanned.OrderBy(x => x));

                    bool covered = LootWindow.DevShown + LootWindow.DevPending == _bxTotal && LootWindow.DevCovered == LootWindow.DevPending;
                    bool ok = open && same && sorted && order.Count == _bxTotal && covered && _bxCovOk;
                    return (ok ? "对" : "不对") + "：盖着的拖不动 " + _bxCovOk + "（" + _bxCovNote + "）；窗口开着 " + open + "；出场 " + string.Join("、", order.ToArray()) + "（出发时定好的 " + string.Join("、", _bxPlanned.ToArray()) + "）；先低后高 " + sorted
                        + "；已揭晓 " + LootWindow.DevShown + "、盖着 " + LootWindow.DevCovered + "、没揭晓 " + LootWindow.DevPending + "（共 " + _bxTotal + "），还要 " + LootWindow.DevSecondsLeft.ToString("0.0") + " 秒；" + LootWindow.DevPlacedAt;
                }
            });

            Step boxWait = new Step { Slug = "box-wait", Name = "等揭晓完（不截图）", Shot = false };
            boxWait.Stage = () =>
            {
                if (!LootWindow.IsOpen) return Fail("箱子窗口没开着");
                boxWait.Pause = LootWindow.DevSecondsLeft + 0.5f;
                ProbeLog.Line("[巡检] 等揭晓完 " + boxWait.Pause.ToString("0.0") + " 秒");
                return true;
            };
            _steps.Add(boxWait);
            _steps.Add(new Step
            {
                Slug = "box-shown", Name = "揭晓完：窗口里是箱子里的全部",
                Look = "窗口里几件东西都在；记录'搜索箱子。'",
                Stage = () => true,
                Check = () => (LootWindow.IsOpen && LootWindow.DevShown == _bxTotal && LootWindow.DevPending == 0 ? "对" : "不对") + "：格子里 " + LootWindow.DevShown + " 件、没揭晓 " + LootWindow.DevPending + "（共 " + _bxTotal + "）；揭晓动效累计 " + RevealFx.DevPlayed + " 次"
            });

            _steps.Add(new Step
            {
                Slug = "box-cover-ctrl", Name = "对照：刚才盖着的那件揭晓后拖得动（同一点、同一套试法）", Shot = false,
                Stage = () => _bxCovItem != null || Fail("打开箱子时没找到盖着的那件，没有对照"),
                Check = () =>
                {
                    bool may, hit;
                    string top;
                    if (!LootWindow.IsOpen || _bxCovItem == null || LootWindow.DevIsCovered(_bxCovItem)) return "不对：窗口没开着或那件还盖着";
                    may = MayRemoveOf(_bxCovItem);
                    hit = RayHitsItem(_bxCovItem, _bxCovAt, out top);
                    return (may && hit ? "对" : "不对") + "：" + _bxCovItem.identifier + " 揭晓后 原版答应拿出 " + may + "，鼠标在 (" + UnityEngine.Mathf.Round(_bxCovAt.x) + "," + UnityEngine.Mathf.Round(_bxCovAt.y) + ") 落在它身上 " + hit + "（最上面是 " + top + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-take", Name = "把窗口里第一件拖进背包",
                Look = "那件东西从箱子窗口里没了，出现在下面的背包里；记录'取出某某。'",
                LogTail = 3,
                Stage = () =>
                {
                    _bxLoot0 = RunSession.DevLootCount; _bxStolen0 = RunSession.DevStolenValue; _bxHot0 = RunSession.DevHotCount;
                    string where;
                    GameItem it = LootWindow.DevDragFirstOut(out where);
                    if (it == null) return Fail("背包、口袋、地面都拖不进去");
                    _note = "拖进了" + where;
                    _bxTaken = it.identifier + "|" + it.name;
                    return true;
                },
                Check = () =>
                {
                    string name = _bxTaken != null ? _bxTaken.Split('|')[1] : "?";
                    bool ok = LootWindow.DevShown == _bxTotal - 1 && BattleView.DevLogHas(Loc.T("nightrun.log.box_take", name)) && RunSession.DevLootCount == _bxLoot0 + 1;
                    return (ok ? "对" : "不对") + "：格子里剩 " + LootWindow.DevShown + "（预期 " + (_bxTotal - 1) + "）；拿的是 " + name + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + (_bxLoot0 + 1) + "）";
                }
            });

            _steps.Add(new Step
            {
                Slug = "box-return", Name = "把刚拿走的那件放回箱子格子",
                Look = "那件东西回到箱子窗口里；记录'放回某某。'",
                LogTail = 3,
                Stage = () => LootWindow.DevReturnLast() != null || Fail("放不回箱子格子"),
                Check = () =>
                {
                    string name = _bxTaken != null ? _bxTaken.Split('|')[1] : "?";
                    bool ok = LootWindow.DevShown == _bxTotal && LootWindow.DevTakenCount == 0 && RunSession.DevLootCount == _bxLoot0
                        && RunSession.DevStolenValue == _bxStolen0 && RunSession.DevHotCount == _bxHot0
                        && BattleView.DevLogHas(Loc.T("nightrun.log.box_return", name));
                    return (ok ? "对" : "不对") + "：格子里 " + LootWindow.DevShown + "（预期 " + _bxTotal + "）；结算里的货 " + RunSession.DevLootCount + "（预期 " + _bxLoot0 + "）；盗窃价值 "
                        + RunSession.DevStolenValue + "（预期 " + _bxStolen0 + "）；热度件数 " + RunSession.DevHotCount + "（预期 " + _bxHot0 + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-retake", Name = "再拖走窗口里第一件",
                Look = "和第一次拿走一样：那件出现在背包里；记录'取出某某。'",
                LogTail = 3,
                Stage = () =>
                {
                    string where;
                    GameItem it = LootWindow.DevDragFirstOut(out where);
                    if (it == null) return Fail("背包、口袋、地面都拖不进去");
                    _note = "拖进了" + where;
                    _bxTaken = it.identifier + "|" + it.name;
                    return true;
                },
                Check = () =>
                {
                    bool ok = LootWindow.DevShown == _bxTotal - 1 && RunSession.DevLootCount == _bxLoot0 + 1;
                    return (ok ? "对" : "不对") + "：格子里剩 " + LootWindow.DevShown + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + (_bxLoot0 + 1) + "，再拿一次只算一次）";
                }
            });

            int taShown0 = 0, taTaken0 = 0, taLoot0 = 0;
            GameItem taPack = null;
            _steps.Add(new Step
            {
                Slug = "box-takeall", Name = "点箱子窗口下面的'全部转移'",
                Look = "窗口下面有'全部转移'按钮；点完揭晓过的进了背包、口袋，放不下的放到地面并写一句'已放到地面'",
                LogTail = 4,
                Stage = () =>
                {
                    taShown0 = LootWindow.DevShown; taTaken0 = LootWindow.DevTakenCount; taLoot0 = RunSession.DevLootCount;
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包格");
                    if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    {
                        taPack = ModHelper.SpawnItem("backpack_large");
                        e.afterhourPocketSlotInvBackpack.TryAcceptAll(taPack);
                        if (e.afterhourPocketSlotInvBackpack.childItem != taPack) return Fail("背不上背包");
                    }
                    LootWindow.TakeAllNow();
                    return true;
                },
                Check = () =>
                {
                    int moved = LootWindow.DevTakenCount - taTaken0, left = LootWindow.DevShown;
                    bool said = left == 0;
                    GameItem pack = EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.childItem;
                    int inPack = pack != null ? pack.FindAllChildItems().Count : 0;
                    bool ok = moved > 0 && inPack > 0 && moved + left == taShown0 && RunSession.DevLootCount == taLoot0 + moved && said;
                    return (ok ? "对" : "不对") + "：原来 " + taShown0 + " 件，拿走 " + moved + "、剩 " + left + "；背包里 " + inPack + " 件；结算里的货 " + taLoot0 + " → " + RunSession.DevLootCount + "；放不下的话写了 " + said;
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-takeall-undo", Name = "把刚才'全部转移'拿走的放回箱子（不截图）", Shot = false,
                Stage = () =>
                {
                    while (LootWindow.DevTakenCount > taTaken0) if (LootWindow.DevReturnLast() == null) return Fail("放不回箱子格子");
                    if (taPack != null && taPack.FindAllChildItems().Count == 0) { taPack.Destroy(); taPack = null; }
                    return true;
                },
                Check = () => (LootWindow.DevShown == taShown0 && RunSession.DevLootCount == taLoot0 ? "对" : "不对") + "：格子里 " + LootWindow.DevShown + "（预期 " + taShown0 + "）"
            });

            GameItem taOwnPack = null;
            int taGround0 = 0, taPockets0 = 0;
            var taFill = new List<GameItem>();
            Func<int> pockets = () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                return (e.afterhourPocketSlotInvLeft.childItem != null ? 1 : 0) + (e.afterhourPocketSlotInvRight.childItem != null ? 1 : 0);
            };
            _steps.Add(new Step
            {
                Slug = "box-takeall-ground", Name = "不背背包、地面清空，点'全部转移'",
                Look = "口袋装不下的几件到了地面上，提示条写'N 件物品已放到地面。'，箱子里一件不剩",
                LogTail = 4, Pause = 0.5f,
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || !LootWindow.IsOpen) return Fail("箱子窗口没开着");
                    taOwnPack = e.afterhourPocketSlotInvBackpack.childItem;
                    if (taOwnPack != null) e.afterhourPocketSlotInvBackpack.Expel(taOwnPack);
                    RunSession.DevLoadoutClearGround();
                    taShown0 = LootWindow.DevShown; taTaken0 = LootWindow.DevTakenCount; taGround0 = GameBridge.DevGroundItems().Count; taPockets0 = pockets();
                    LootWindow.TakeAllNow();
                    return true;
                },
                Check = () =>
                {
                    int moved = LootWindow.DevTakenCount - taTaken0, toGround = moved - (pockets() - taPockets0), now = GameBridge.DevGroundItems().Count;
                    bool said = toGround > 0 && RunSession.DevLastNotify == Loc.TN("nightrun.log.take_all_ground", toGround, toGround);
                    bool ok = LootWindow.DevShown == 0 && moved == taShown0 && now > taGround0 && said;
                    return (ok ? "对" : "不对") + "：原来 " + taShown0 + " 件，拿走 " + moved + "（到地面 " + toGround + "），地面 " + taGround0 + " → " + now + "；提示 '" + RunSession.DevLastNotify + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-takeall-full", Name = "放回箱子、地面塞满，再点'全部转移'",
                Look = "地面放不下的还在箱子里，红提示条写'地面放不下，还剩 N 件物品。'",
                LogTail = 4, Pause = 0.5f,
                Stage = () =>
                {
                    while (LootWindow.DevTakenCount > taTaken0) if (LootWindow.DevReturnLast() == null) return Fail("放不回箱子格子");
                    EmporiumEntry e = EmporiumEntry.Instance;
                    foreach (string id in new[] { "shotgun", "pipe_weapon", "bandage_item", Abilities.FlashlightId })
                        for (int k = 0; k < 200; k++)
                        {
                            GameItem it = ModHelper.SpawnItem(id);
                            if (it == null) break;
                            if (GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) > 0) { it.Destroy(); break; }
                            taFill.Add(it);
                        }
                    taShown0 = LootWindow.DevShown; taTaken0 = LootWindow.DevTakenCount; taPockets0 = pockets();
                    LootWindow.TakeAllNow();
                    return true;
                },
                Check = () =>
                {
                    int left = LootWindow.DevShown;
                    bool said = left > 0 && RunSession.DevLastNotify != null && RunSession.DevLastNotify.EndsWith(Loc.TN("nightrun.log.take_all_left", left, left));
                    return (said ? "对" : "不对") + "：地面塞了 " + taFill.Count + " 件；原来 " + taShown0 + " 件，还剩 " + left + "；提示 '" + RunSession.DevLastNotify + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-takeall-ground-undo", Name = "放回箱子、清空地面、背回背包（不截图）", Shot = false,
                Stage = () =>
                {
                    while (LootWindow.DevTakenCount > 0 && LootWindow.DevTakenCount > taTaken0) if (LootWindow.DevReturnLast() == null) return Fail("放不回箱子格子");
                    RunSession.DevLoadoutClearGround();
                    taFill.Clear();
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (taOwnPack != null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(taOwnPack);
                    return true;
                },
                Check = () => "对：格子里 " + LootWindow.DevShown + " 件"
            });
            _steps.Add(new Step
            {
                Slug = "box-close", Name = "关上窗口，鼠标停在这个箱子上",
                Look = "箱子画成打开的样子（原色）；说明'已搜索，还有物品。'；记录'箱子里还剩 N 件物品。'",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;

                    _bxKept = LootWindow.DevItems();
                    _bxOpts = RunSession.DevCarried != null ? RunSession.DevCarried.Options.Count : -1;
                    LootWindow.Close();
                    BattleView.DevReset();
                    BattleView.DevHover(_bxBox.Pos.X, _bxBox.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    int left = RunSession.DevBoxLeft(_bxBox.Id).Count;
                    string tip = BattleView.DevHoverInfo;
                    bool ok = !LootWindow.IsOpen && left == _bxTotal - 1 && _bxBox.Searched && !_bxBox.Emptied && tip.Contains("还有物品");
                    return (ok ? "对" : "不对") + "：箱子里记回 " + left + " 件；搜过 " + _bxBox.Searched + " 搜空 " + _bxBox.Emptied + "；说明 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-reopen-go", Name = "再搜一次这个箱子（不截图；上次都揭晓过，不用等）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    return BattleView.DevDo(BattleAction.Search(_bxBox.Id)) || Fail("再搜不开");
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-reopen", Name = "再打开：拿走的那件不在了，剩下的直接露出来",
                Look = "窗口里比第一次少一件，少的是拖进背包的那件；上次都揭晓过，一打开就全露着，没有'载入中'的盖层",
                Stage = () => true,
                Check = () =>
                {
                    string id = _bxTaken != null ? _bxTaken.Split('|')[0] : "?";
                    var order = LootWindow.DevRevealOrder.ToList();
                    var want = new List<string>(_bxPlanned);
                    want.Remove(id);
                    bool noWait = LootWindow.DevPending == 0 && LootWindow.DevCovered == 0;
                    bool ok = LootWindow.IsOpen && noWait && order.OrderBy(x => x).SequenceEqual(want.OrderBy(x => x));
                    return (ok ? "对" : "不对") + "：这次出场 " + string.Join("、", order.ToArray()) + "（预期 " + string.Join("、", want.ToArray()) + "）；盖着 "
                        + LootWindow.DevCovered + "、没揭晓 " + LootWindow.DevPending + "（预期都是 0）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "box-same", Name = "再打开的是同一批物品、能拿的不多出来、箱子里的枪不算带着的（不截图）", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    List<GameItem> now = LootWindow.DevItems();
                    bool same = _bxKept != null && now.Count == _bxKept.Count && now.All(i => _bxKept.Contains(i));
                    Carried c = RunSession.DevCarried;
                    int opts = c != null ? c.Options.Count : -1;
                    List<HandOption> guns = RunSession.DevGuns();
                    var inBoxGuns = new List<string>();
                    bool gunsOut = true;
                    foreach (GameItem it in now)
                    {
                        int at = c != null ? c.OptionOf(it) : -1;
                        if (at < 0 || !c.Options[at].IsGun) continue;
                        inBoxGuns.Add(it.identifier);
                        if (guns.Any(o => o.Item == it) || RunSession.DevCareGuns().Any(o => o.Item == it)) gunsOut = false;
                    }
                    bool ok = same && opts == _bxOpts && gunsOut;
                    return (ok ? "对" : "不对") + "：关上前 " + (_bxKept != null ? _bxKept.Count : -1) + " 件、再开 " + now.Count + " 件，是同一批 " + same
                        + "；能拿的 " + _bxOpts + " → " + opts + " 项（预期不变）；箱子里揭晓过的枪 " + (inBoxGuns.Count > 0 ? string.Join("、", inBoxGuns.ToArray()) : "没有")
                        + "，不在带着的枪里 " + gunsOut;
                }
            });

            GameItem bxOwnBar = null, bxOwnBand = null, bxOwnFridge = null;
            int bxLoot1 = -1, bxShown1 = -1;
            _steps.Add(new Step
            {
                Slug = "box-put", Name = "自己带的手电筒、绷带放进箱子，冰箱放不进（不截图）", Shot = false, Pause = 0.3f,
                Stage = () =>
                {
                    if (!LootWindow.IsOpen || LootWindow.DevGrid == null) return Fail("箱子窗口没开着");

                    bxOwnBar = ModHelper.SpawnItem(Abilities.FlashlightId); bxOwnBand = ModHelper.SpawnItem("bandage_item"); bxOwnFridge = ModHelper.SpawnItem("fridge");
                    if (bxOwnBar == null || bxOwnBand == null || bxOwnFridge == null) return Fail("手电筒、绷带、冰箱生成不了");
                    foreach (GameItem it in new[] { bxOwnBar, bxOwnBand, bxOwnFridge }) GameBridge.DevToGround(it, bxOwnBar, bxOwnBand, bxOwnFridge);
                    RunSession.DevRegisterCarried(new List<GameItem> { bxOwnBand });
                    bxLoot1 = RunSession.DevLootCount;
                    bxShown1 = LootWindow.DevShown;
                    foreach (GameItem it in new[] { bxOwnBar, bxOwnBand, bxOwnFridge }) GraphUtils.TryAcceptAll(LootWindow.DevGrid, it, -1);
                    return true;
                },
                Check = () =>
                {
                    GameInventory g = LootWindow.DevGrid;
                    bool bar = bxOwnBar.parentInventory == g, band = bxOwnBand.parentInventory == g, fridge = bxOwnFridge.parentInventory == g;
                    bool unreg = !GameBridge.IsRegistered(RunSession.DevCarriedNow, bxOwnBand);
                    bool log = BattleView.DevLogHas(Loc.T("nightrun.log.box_put", bxOwnBar.name));
                    bool ok = bar && band && !fridge && unreg && log && RunSession.DevLootCount == bxLoot1 && LootWindow.DevShown == bxShown1 + 2;
                    return (ok ? "对" : "不对") + "：撬棍进了箱子 " + bar + "、绷带 " + band + "、冰箱 " + fridge + "（应为 False）；绷带不算带着的 " + unreg
                        + "；记录'放入撬棍。' " + log + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + bxLoot1 + "）；格子里 " + LootWindow.DevShown + "（预期 " + (bxShown1 + 2) + "）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-put-back", Name = "放进去的手电筒、绷带再拿出来（先进背包，放不下放地面；不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    if (bxOwnBar == null || bxOwnBand == null) return Fail("上一步没放进去");

                    if (bxOwnFridge != null) { GameItem f = bxOwnFridge; bxOwnFridge = null; ProbeLog.Try("销毁冰箱", () => { RunSession.TrashForgetDestroyed(f); f.Destroy(); }); }

                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                    foreach (GameItem it in new[] { bxOwnBar, bxOwnBand })
                    {
                        if (pack != null) GraphUtils.TryAcceptAll(pack, it, -1);
                        if (e != null)
                            foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                                if (it.parentInventory == LootWindow.DevGrid && pocket != null && pocket.childItem == null) pocket.TryAcceptAll(it);
                        if (it.parentInventory == LootWindow.DevGrid) GameBridge.DevToGround(it, bxOwnBar, bxOwnBand);
                        string where = it.parentInventory == null ? "并进了别的一叠" : it.parentInventory == LootWindow.DevGrid ? "还在箱子里" : DevSpots.OnGround(it) ? "地面" : "背包或口袋";
                        ProbeLog.Line("[巡检] " + it.identifier + " 拿出来到了 " + where + "（地上 " + (e != null && e.afterhourInventory != null && e.afterhourInventory.childItems != null ? e.afterhourInventory.childItems.Count : -1)
                            + " 件，背包里 " + (pack != null ? pack.FindAllChildItems().Count : -1) + " 件）");
                        if (it.parentInventory == LootWindow.DevGrid) return Fail(it.identifier + " 背包、地面、口袋都放不下");
                    }
                    return true;
                },
                Check = () =>
                {
                    bool out1 = DevSpots.StillHere(bxOwnBar) && DevSpots.StillHere(bxOwnBand);
                    bool reg = GameBridge.IsRegistered(RunSession.DevCarriedNow, bxOwnBand);
                    bool ok = out1 && reg && RunSession.DevLootCount == bxLoot1 && LootWindow.DevShown == bxShown1;
                    string r = (ok ? "对" : "不对") + "：都拿出来了（背包或地面） " + out1 + "；绷带算回带着的 " + reg + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + bxLoot1 + "，不算搜到的）；格子里 " + LootWindow.DevShown + "（预期 " + bxShown1 + "）";
                    RunSession.AsideTook(bxOwnBand);
                    foreach (GameItem it in new[] { bxOwnBar, bxOwnBand, bxOwnFridge }) { GameItem x = it; if (x != null && x.parentInventory != null && x.parentInventory != LootWindow.DevGrid) ProbeLog.Try("销毁 " + x.identifier, () => { RunSession.TrashForgetDestroyed(x); x.Destroy(); }); }
                    return r;
                }
            });

            UnityEngine.Vector2 bxPos0 = UnityEngine.Vector2.zero;
            int bxAp0 = -1;
            _steps.Add(new Step
            {
                Slug = "box-refocus", Name = "窗口开着时再点一下这只箱子（双击的第二下）",
                Look = "箱子窗口还在箱子旁边的原处，没有跳到画面左上角；里面的东西不变；行动点不变",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !LootWindow.IsOpen || LootWindow.Window == null) return Fail("箱子窗口没开着");
                    bxPos0 = LootWindow.Window.rectTransform.anchoredPosition;
                    bxAp0 = b.Player.AP;
                    _bxKept = LootWindow.DevItems();
                    BattleView.DevClick(_bxBox.Pos.X, _bxBox.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    PixelWindow w = LootWindow.Window;
                    UnityEngine.Vector2 now = w != null ? w.rectTransform.anchoredPosition : new UnityEngine.Vector2(float.NaN, float.NaN);
                    List<GameItem> items = LootWindow.DevItems();
                    bool same = _bxKept != null && items.Count == _bxKept.Count && items.All(i => _bxKept.Contains(i));
                    bool ok = LootWindow.IsOpen && LootWindow.Box == _bxBox.Id && (now - bxPos0).sqrMagnitude < 0.01f && same && b != null && b.Player.AP == bxAp0;
                    return (ok ? "对" : "不对") + "：窗口位置 " + bxPos0 + " → " + now + "；东西是同一批 " + same + "；行动点 " + bxAp0 + " → " + (b != null ? b.Player.AP : -1);
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-empty", Name = "全拿到地面上、关上，鼠标停在箱子上",
                Look = "箱子画成打开的样子、压暗（和刚才'还有物品'的分得开）；说明'已空。'；记录'箱子已搜空。'",
                LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    RunSession.DevLoadoutClearGround();
                    LootWindow.DevTakeAll();
                    LootWindow.Close();
                    BattleView.DevReset();
                    BattleView.DevHover(_bxBox.Pos.X, _bxBox.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    string why = "";
                    bool can = b != null && b.CanApply(BattleAction.Search(_bxBox.Id), out why);
                    string tip = BattleView.DevHoverInfo;
                    int left = RunSession.DevBoxLeft(_bxBox.Id).Count;
                    bool ok = _bxBox.Emptied && left == 0 && !can && why == "empty" && tip.Contains(Loc.T("nightrun.battle.tip_box_emptied").Split('\n').Last()) && BattleView.DevLogHas(Loc.T("nightrun.log.box_empty"));
                    return (ok ? "对" : "不对") + "：搜空 " + _bxBox.Emptied + "，剩 " + left + "；再搜 " + can + "（" + why + "）；说明 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-xray", Name = "地面放一台便携式X射线扫描仪，鼠标停在另一个没开过的箱子上",
                Look = "说明末尾一行青色'X射线：'后面列出箱子里的东西（值钱的在前）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_bxOther == null) return Fail("房间里没有第二个箱子");
                    string put = RunSession.DevLoadoutPut(GameBridge.XrayScannerId, 1, RunSession.DevToGround, false);
                    if (put.Contains("放不下")) { RunSession.DevLoadoutClearGround(); put = RunSession.DevLoadoutPut(GameBridge.XrayScannerId, 1, RunSession.DevToGround, false); }
                    if (!put.StartsWith("已放到")) return Fail("扫描仪放不下：" + put);
                    BattleView.DevReset();
                    BattleView.DevHover(_bxOther.Pos.X, _bxOther.Pos.Y);
                    return true;
                },
                Check = () =>
                {
                    List<BoxItem> left = RunSession.DevBoxLeft(_bxOther.Id);
                    string tip = BattleView.DevHoverInfo;
                    bool named = left.Count > 0 && left.All(e => tip.Contains(GameBridge.ItemInfo(e.Id).Key));
                    bool ok = tip.Contains("X射线：") && named;
                    return (ok ? "对" : "不对") + "：箱子里 " + string.Join("、", left.ConvertAll(e => GameBridge.ItemInfo(e.Id).Key).ToArray()) + "；说明 '" + tip.Replace("\n", " / ") + "'";
                }
            });
            AddBoxFoodSteps();
            AddBoxOverflowSteps();
            AddCaptureSteps();
        }






        private static void AddBoxOverflowSteps()
        {
            string[] real = { "loot_crate_security", "loot_crate_service", "system_module_efficiancy", "cassette11d", "paper_towel",
                "hemostatic_bandage_item", "laser_toy", "small_pistol_ammo_p", "crypto_module_cmd", "mag_10mm_ext" };
            int[] realTier = { 2, 2, 1, 1, 0, 0, 0, 0, 0, 0 };
            string[] extra = { "cup_noodle", "bandage_item", "zerochew", "nightrun.ammo_12g", "bandage_item", "processed_meat", "processed_meat",
                "zerochew", "cassette8d", "salve", "hemostatic_bandage_item", "system_module_efficiancy", "eng_keycard" };
            int[] extraTier = { 0, 0, 0, 1, 0, 0, 0, 0, 1, 1, 0, 1, 1 };
            Step open = new Step
            {
                Slug = "box-over-open", Name = "第二个箱子换成玩家那只塞满的难关房箱子（两只 6×4 物资箱），站过去搜（不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_bxOther == null) return Fail("房间里没有第二个箱子");
                    if (LootWindow.IsOpen) LootWindow.Close();
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    _bxOther.Searched = false; _bxOther.Emptied = false;
                    List<BoxItem> left = RunSession.DevBoxLeft(_bxOther.Id);
                    left.Clear();
                    for (int i = 0; i < real.Length; i++) left.Add(new BoxItem { Id = real[i], Units = 1, Tier = realTier[i] });
                    left.Add(new BoxItem { Id = SiteLoot.WaterBottle, Units = 1, ChallengeKind = 1 });
                    for (int i = 0; i < extra.Length; i++) left.Add(new BoxItem { Id = extra[i], Units = 1, Tier = extraTier[i], ChallengeKind = 2 });
                    Pos stand;
                    if (!Beside(b, _bxOther.Pos, out stand)) return Fail("第二个箱子旁边站不了人");
                    Teleport(b, stand);
                    RunSession.DevLoadoutClearGround();
                    if (b.Player.AP < 6) b.Player.AP = 6;
                    string why;
                    if (!b.CanApply(BattleAction.Search(_bxOther.Id), out why)) return Fail("搜不了第二个箱子：" + why);
                    BattleView.DevReset();
                    return BattleView.DevDo(BattleAction.Search(_bxOther.Id)) || Fail("搜第二个箱子没做成");
                },
                Check = () =>
                {
                    if (!LootWindow.IsOpen || LootWindow.Box != _bxOther.Id) return "不对：窗口没开着";
                    List<string> shown = LootWindow.DevItems().ConvertAll(i => LootWindow.Src(i));
                    var missing = new List<string>();
                    foreach (string id in real.Concat(new[] { SiteLoot.WaterBottle }))
                        if (!shown.Remove(id)) missing.Add(id);
                    var shape = LootWindow.DevGrid.inventoryShape;

                    int total = LootWindow.DevItems().Count;
                    return (missing.Count == 0 && total == 18 ? "对" : "不对") + "：格子 " + shape.width + "×" + shape.height + "，放进去 " + total
                        + " 件（预期 18）；真货没放进格子的 " + (missing.Count == 0 ? "没有" : string.Join("、", missing.ToArray())) + "；" + LootWindow.DevPlacedAt;
                }
            };
            _steps.Add(open);
            Step wait = new Step { Slug = "box-over-wait", Name = "等揭晓完（不截图）", Shot = false };
            wait.Stage = () =>
            {
                if (!LootWindow.IsOpen) return Fail("箱子窗口没开着");
                wait.Pause = LootWindow.DevSecondsLeft + 0.5f + 0.1f * LootWindow.DevPending;
                return true;
            };
            _steps.Add(wait);
            _steps.Add(new Step
            {
                Slug = "box-over-shown", Name = "塞满的箱子揭晓完",
                Look = "箱子窗口里两只上锁物资箱都在；窗口整个在画面里，不压下面的背包窗口，不出界",
                Stage = () => LootWindow.IsOpen || Fail("箱子窗口没开着"),
                Check = () => (LootWindow.DevPending == 0 ? "对" : "不对") + "：格子里 " + LootWindow.DevShown + " 件、没揭晓 " + LootWindow.DevPending
            });
            _steps.Add(new Step
            {
                Slug = "box-over-empty", Name = "看得见的全拿到地面、关上：箱子里一件不剩（不截图）", Shot = false, Pause = 0.8f,
                Stage = () =>
                {
                    if (!LootWindow.IsOpen) return Fail("箱子窗口没开着");

                    for (int i = 0; i < 4 && LootWindow.DevItems().Count > 0; i++)
                    {
                        RunSession.DevLoadoutClearGround();
                        LootWindow.DevTakeAll();
                    }
                    if (LootWindow.DevItems().Count > 0) return Fail("地面放不下，格子里还剩 " + LootWindow.DevItems().Count + " 件");
                    LootWindow.Close();
                    BattleView.DevReset();
                    return true;
                },
                Check = () =>
                {
                    List<BoxItem> left = RunSession.DevBoxLeft(_bxOther.Id);
                    return (left.Count == 0 && _bxOther.Emptied ? "对" : "不对") + "：窗口拿空后箱子里还剩 " + left.Count + " 件"
                        + (left.Count > 0 ? "（" + string.Join("、", left.ConvertAll(e => e.Id).ToArray()) + "，再打开就冒出来）" : "") + "；搜空 " + _bxOther.Emptied;
                }
            });
        }

        private static GameItem _bxFood;
        private static int _bxFed0, _bxFoodKcal;
        private static string _bxFoodWhere = "";






        private static void AddBoxFoodSteps()
        {
            _steps.Add(new Step
            {
                Slug = "box-food-open", Name = "第二个箱子换成一根能量棒，站过去搜（不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    if (_bxOther == null) return Fail("房间里没有第二个箱子");
                    if (LootWindow.IsOpen) LootWindow.Close();
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    _bxOther.Searched = false; _bxOther.Emptied = false;
                    List<BoxItem> left = RunSession.DevBoxLeft(_bxOther.Id);
                    left.Clear();
                    left.Add(new BoxItem { Id = "li_eat_snackbar", Units = 1 });
                    Pos stand;
                    if (!Beside(b, _bxOther.Pos, out stand)) return Fail("第二个箱子旁边站不了人");
                    Teleport(b, stand);
                    RunSession.DevLoadoutClearGround();
                    if (b.Player.AP < 6) b.Player.AP = 6;
                    string why;
                    if (!b.CanApply(BattleAction.Search(_bxOther.Id), out why)) return Fail("搜不了第二个箱子：" + why);
                    BattleView.DevReset();

                    return BattleView.DevDo(BattleAction.Search(_bxOther.Id)) || Fail("搜第二个箱子没做成");
                },
                Check = () =>
                {
                    bool ok = LootWindow.IsOpen && LootWindow.Box == _bxOther.Id;
                    return (ok ? "对" : "不对") + "：窗口开着 " + LootWindow.IsOpen + "（箱子 " + LootWindow.Box + "）";
                }
            });
            Step foodWait = new Step { Slug = "box-food-wait", Name = "等能量棒揭晓完（不截图）", Shot = false };
            foodWait.Stage = () =>
            {
                if (!LootWindow.IsOpen) return Fail("箱子窗口没开着");
                foodWait.Pause = LootWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(foodWait);
            _steps.Add(new Step
            {
                Slug = "box-food-take", Name = "把能量棒拖进背包（不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    _bxFood = LootWindow.DevDragFirstOut(out _bxFoodWhere);
                    if (_bxFood == null) return Fail("背包、口袋、地面都拖不进去");
                    return true;
                },

                Check = () =>
                {
                    bool hooked = GameBridge.IsHookedLive(_bxFood);
                    return (hooked ? "对" : "不对") + "：拖进了" + _bxFoodWhere + "（" + (_bxFood != null ? _bxFood.identifier : "?") + "）；抢先补丁认它 " + hooked;
                }
            });

            _steps.Add(new Step
            {
                Slug = "box-food-back", Name = "能量棒放回箱子，在箱子里双击它，再拿出来（不截图）", Shot = false, Pause = 0.6f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || LootWindow.DevReturnLast() != _bxFood) return Fail("能量棒没放回箱子");
                    if (b.Player.Needs == null) b.Player.Needs = NightRun.Rules.Needs.Start(b.Cfg);
                    b.Player.Needs.Fed = 800;
                    if (b.Player.AP < b.Cfg.CostOther) b.Player.AP = b.Cfg.CostOther;
                    bool may = _bxFood.MayActivateSlotItem();
                    _bxFood.ActivateSlotItem();
                    if (may || b.Player.Needs.Fed != 800 || _bxFood.parentInventory == null) return Fail("箱子里的能量棒双击用掉了（问能不能用答 " + may + "，饱食 " + b.Player.Needs.Fed + "）");
                    return LootWindow.DevDragFirstOut(out _bxFoodWhere) == _bxFood || Fail("能量棒没再拿出来");
                }
            });
            _steps.Add(new Step
            {
                Slug = "box-food-eat", Name = "照原版双击的入口用这根能量棒（不截图）", Shot = false, Pause = 0.6f, LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _bxFood == null) return Fail("没有拿到能量棒");
                    if (b.Player.Needs == null) b.Player.Needs = NightRun.Rules.Needs.Start(b.Cfg);
                    b.Player.Needs.Fed = 800;
                    if (b.Player.AP < b.Cfg.CostOther) b.Player.AP = b.Cfg.CostOther;
                    _bxFed0 = b.Player.Needs.Fed;
                    _bxFoodKcal = Provisions.Kcal(_bxFood);
                    BattleView.DevReset();
                    _bxFood.ActivateSlotItem();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    int fed = b != null && b.Player.Needs != null ? b.Player.Needs.Fed : -1;
                    bool gone = _bxFood == null || _bxFood.parentInventory == null;
                    bool ok = fed == _bxFed0 + _bxFoodKcal && _bxFoodKcal > 0 && gone;
                    return (ok ? "对" : "不对") + "：饱食 " + _bxFed0 + " → " + fed + "（这根 " + _bxFoodKcal + " 千卡）；能量棒没了 " + gone;
                }
            });
        }

        private static int _capLoot0, _capAmmo0;
        private static GameItem _capSneak;
        private static string _capGunId, _capTaken;
        private static Battle _capBattle;
        private static GameItem _capGun;






        private static void AddCaptureSteps()
        {
            _steps.Add(new Step
            {
                Slug = "cap-open", Name = "放倒一个人（留下巢火和 2 份备弹），走回入口离开，回到路线图（连拍看缴获窗口）",
                Look = "回到路线图，弹出'缴获'窗口（原版灰色容器窗口、标题牌'容器'），贴在路线块里当前房间站圈的左边、竖着和站圈居中、不压背包窗口和右边下一层的卡片；里面一把枪、弹药按大小占好格子、盖着暗块和三个点，"
                    + "一件接一件露出来（便宜的先出、枪最后），没有进度条；路线栏没有'已放到地面'",

                Frames = 44, IntervalMs = 250, LogTail = 0, NoOverlay = true,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                    LootWindow.Close();
                    Unit u = b.Units.FirstOrDefault(x => !x.IsAlly && !x.Down && !x.Pest);
                    if (u == null) return Fail("房间里没有能放倒的人");
                    u.Gun = HeldItem.Of(Enemies.Nestfire(b.Cfg));
                    u.Gun.Loaded = 3;
                    u.LeavesGun = true;
                    u.SpareMags = 2;
                    u.Down = true; u.Body = BodyState.Unconscious;
                    _capGunId = u.Gun.Weapon.Id;
                    _capBattle = b;
                    _capGun = null;
                    _capLoot0 = RunSession.DevLootCount;
                    if (b.Player.Pos != _entry)
                    {
                        if (b.UnitAt(_entry) != null) return Fail("入口上站着人");
                        Teleport(b, _entry);
                    }
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    return true;
                },
                Act = () =>
                {
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    _room = "route";
                    return true;
                },
                Check = () =>
                {
                    var plan = CaptureWindow.DevPlanOrder.ToList();
                    bool open = CaptureWindow.IsOpen;
                    bool covered = CaptureWindow.DevCovered == CaptureWindow.DevPending;
                    bool all = CaptureWindow.DevShown + CaptureWindow.DevPending == plan.Count && plan.Count >= 2 && plan.Contains(_capGunId);
                    bool gunLast = plan.Count > 0 && plan[plan.Count - 1] == _capGunId;
                    bool locked = CaptureWindow.DevPending == 0 || !CaptureWindow.DevMayRemoveCovered();
                    bool ok = open && covered && all && gunLast && locked && RunSession.DevLootCount == _capLoot0;
                    return (ok ? "对" : "不对") + "：窗口开着 " + open + "；出场 " + string.Join("、", plan.ToArray()) + "（枪最后 " + gunLast + "）；已揭晓 " + CaptureWindow.DevShown
                        + "、盖着 " + CaptureWindow.DevCovered + "、没揭晓 " + CaptureWindow.DevPending + "，还要 " + CaptureWindow.DevSecondsLeft.ToString("0.0") + " 秒；盖着的拿不出 " + locked
                        + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + _capLoot0 + "，没拿不算）；" + CaptureWindow.DevPlacedAt;
                }
            });
            Step capWait = new Step { Slug = "cap-wait", Name = "等缴获揭晓完（不截图）", Shot = false };
            capWait.Stage = () =>
            {
                if (!CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                capWait.Pause = CaptureWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(capWait);
            _steps.Add(new Step
            {
                Slug = "cap-shown", Name = "缴获揭晓完：枪已经能拿在手上",
                Look = "窗口里的东西都露出来了，没有盖层；枪的提示框和别的带着的枪一样有'[夜行]'那一段",
                Stage = () => true,
                Check = () =>
                {
                    GameItem gun = CaptureWindow.DevItems().FirstOrDefault(i => i.identifier == _capGunId);
                    _capGun = gun;
                    Carried c = RunSession.DevCarried;
                    int at = c != null && gun != null ? c.OptionOf(gun) : -1;
                    bool ok = CaptureWindow.IsOpen && CaptureWindow.DevPending == 0 && CaptureWindow.DevCovered == 0 && at >= 0 && c.Options[at].Held.Loaded == 3;
                    return (ok ? "对" : "不对") + "：格子里 " + CaptureWindow.DevShown + " 件、没揭晓 " + CaptureWindow.DevPending + "；枪登记成能拿的 #" + at
                        + (at >= 0 ? "（弹匣 " + c.Options[at].Held.Loaded + "，预期 3）" : "");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cap-take", Name = "把缴获窗口里第一件拖进背包",
                Look = "那件从缴获窗口里没了，出现在下面的背包（或口袋、地面）里",
                Stage = () =>
                {
                    _capLoot0 = RunSession.DevLootCount;
                    Rules.Loadout st = RunSession.DevState;
                    int have = 0;
                    if (st != null) st.Ammo.TryGetValue(AmmoKeys.Key(22, AmmoKind.Standard), out have);
                    _capAmmo0 = have;
                    string where;
                    GameItem it = CaptureWindow.DevDragFirstOut(out where);
                    if (it == null) return Fail("背包、口袋、地面都拖不进去");
                    _note = "拖进了" + where;
                    _capTaken = it.identifier;
                    return true;
                },
                Check = () =>
                {
                    Rules.Loadout st = RunSession.DevState;
                    int have = 0;
                    if (st != null) st.Ammo.TryGetValue(AmmoKeys.Key(22, AmmoKind.Standard), out have);
                    bool ammo = _capTaken != _capGunId && _capTaken != Rules.Abilities.CasingId && !_capTaken.Contains("used_casing");
                    bool ok = CaptureWindow.DevTakenCount == 1 && RunSession.DevLootCount == _capLoot0 + 1 && (!ammo || have > _capAmmo0);
                    return (ok ? "对" : "不对") + "：拿的是 " + _capTaken + "；结算里的货 " + RunSession.DevLootCount + "（预期 " + (_capLoot0 + 1) + "）"
                        + (ammo ? "；.22 普通弹备弹 " + _capAmmo0 + " → " + have : "");
                }
            });
            _steps.Add(new Step
            {
                Slug = "cap-close", Name = "关上缴获窗口：没拿的放到地面",
                Look = "缴获窗口没了，剩下的东西在下面的地面窗口里；路线栏最后一句'未取走的缴获物品已放到地面。'（地面满了写'地面已满……未能放下。'）",
                Stage = () =>
                {
                    if (!CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                    _capLoot0 = RunSession.DevLootCount;

                    _capSneak = ModHelper.SpawnItem("bandage");
                    if (_capSneak != null && !CaptureWindow.DevSneakIn(_capSneak)) { ProbeLog.Line("[缴获] 绷带塞不进缴获格子"); _capSneak.Destroy(); _capSneak = null; }
                    CaptureWindow.Close();
                    return true;
                },
                Check = () =>
                {
                    string note = RunSession.DevNote ?? "";
                    int g = RunSession.DevCaptureGrounded, lost = RunSession.DevCaptureLost;
                    string want = lost == 0 ? Loc.T("nightrun.run.capture_grounded") : g > 0 ? Loc.T("nightrun.run.capture_ground_full_some") : Loc.T("nightrun.run.capture_ground_full");

                    bool sneakOk = _capSneak != null && (DevSpots.StillHere(_capSneak) || lost > 0);
                    string sneak = _capSneak == null ? "没塞进去" : (GameBridge.WhereIs(_capSneak) ?? "哪儿都不在");

                    bool ok = !CaptureWindow.IsOpen && g + lost > 0 && note.EndsWith(want) && RunSession.DevLootCount <= _capLoot0 + g && RunSession.DevLootCount > _capLoot0 - 1 && sneakOk;
                    return (ok ? "对" : "不对") + "：放到地面 " + g + " 件、放不下 " + lost + " 件；结算里的货 " + _capLoot0 + " → " + RunSession.DevLootCount + "；路线栏最后 '" + note.Replace("\n", " / ") + "'"
                        + "；绕过登记塞进格子的绷带在 " + sneak + "（预期在地面）";
                }
            });

            _steps.Add(new Step
            {
                Slug = "cap-care", Name = "缴获的枪：在身上的进结算'枪械保养'，地面上的不进，销毁了的从能拿的里去掉（不截图）", Shot = false,
                Stage = () => _capGun != null || Fail("前面没认出缴获的枪"),
                Check = () =>
                {
                    Carried c = RunSession.DevCarried;
                    int at = c != null ? c.OptionOf(_capGun) : -1;
                    bool inGuns = RunSession.DevGuns().Any(o => o.Item == _capGun), inCare = RunSession.DevCareGuns().Any(o => o.Item == _capGun);
                    string where = GameBridge.WhereIs(_capGun) ?? "哪儿都不在";
                    bool ok, body = DevSpots.OnBody(_capGun), here = DevSpots.StillHere(_capGun);
                    if (body) ok = at >= 0 && inGuns && inCare;
                    else if (here) ok = at >= 0 && inGuns && !inCare;
                    else ok = at < 0 && !inGuns && !inCare;
                    return (ok ? "对" : "不对") + "：枪在 " + where + "；能拿的 #" + at + "；带着的枪里 " + inGuns + "、结算会列 " + inCare
                        + "（预期：身上的两样都有，地面上的只在带着的里，销毁了的都没有、能拿的里也没有）";
                }
            });

            _steps.Add(new Step
            {
                Slug = "cap-fail", Name = "缴获窗口建不出来（开发开关故意抛错）：同一间房的缴获直接放到地面",
                Look = "不弹缴获窗口；下面地面窗口里多了一把巢火和 2 份 .22 弹药；路线栏最后一句'未取走的缴获物品已放到地面。'",
                Stage = () =>
                {
                    if (_capBattle == null) return Fail("前面没留下那间房");
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                    RunSession.DevLoadoutClearGround();
                    _capLoot0 = RunSession.DevLootCount;
                    RunSession.DevFailCaptureOnce = true;
                    RunSession.DevOpenCapture(_capBattle);
                    return true;
                },
                Check = () =>
                {
                    string note = RunSession.DevNote ?? "";
                    int n = RunSession.DevCaptureCount, g = RunSession.DevCaptureGrounded, lost = RunSession.DevCaptureLost;
                    Carried c = RunSession.DevCarried;

                    bool gun = c != null && c.Options.Any(o => o.Item != null && o.Item.identifier == _capGunId && o.Item != _capGun && GameBridge.WhereIs(o.Item) == Loc.T("nightrun.tip.where_ground"));
                    bool ok = !CaptureWindow.IsOpen && RunSession.DevCaptureFallback && n >= 3 && g == n && lost == 0 && gun
                        && note.EndsWith(Loc.T("nightrun.run.capture_grounded")) && RunSession.DevLootCount == _capLoot0 + n;
                    return (ok ? "对" : "不对") + "：走了'建不出来'那条路 " + RunSession.DevCaptureFallback + "；窗口开着 " + CaptureWindow.IsOpen + "；生成 " + n + " 件、放到地面 " + g + " 件、放不下 " + lost
                        + " 件；地面上的巢火登记成能拿的 " + gun + "；结算里的货 " + _capLoot0 + " → " + RunSession.DevLootCount + "（预期 +" + n + "）；路线栏最后 '" + note.Replace("\n", " / ") + "'";
                }
            });

            GameItem capOwnPack = null;
            int capShown0 = 0;
            string capList = "";
            Func<int> ammo22 = () =>
            {
                Rules.Loadout st = RunSession.DevState;
                int have = 0;
                if (st != null) st.Ammo.TryGetValue(AmmoKeys.Key(22, AmmoKind.Standard), out have);
                return have;
            };
            _steps.Add(new Step
            {
                Slug = "cap-takeall-open", Name = "同一间房的缴获再开一次窗口（不截图）", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    if (_capBattle == null) return Fail("前面没留下那间房");
                    RunSession.DevLoadoutClearGround();
                    RunSession.DevOpenCapture(_capBattle);
                    return CaptureWindow.IsOpen || Fail("缴获窗口没开着");
                }
            });
            Step capWait2 = new Step { Slug = "cap-takeall-wait", Name = "等缴获揭晓完（不截图）", Shot = false };
            capWait2.Stage = () =>
            {
                if (!CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                capWait2.Pause = CaptureWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(capWait2);
            _steps.Add(new Step
            {
                Slug = "cap-takeall-ground", Name = "不背背包、口袋占着，点缴获窗口的'全部转移'",
                Look = "窗口里一件不剩，都到了下面地面窗口里；提示条写'N 件物品已放到地面。'",
                Pause = 0.8f,
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || !CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                    capOwnPack = e.afterhourPocketSlotInvBackpack.childItem;
                    if (capOwnPack != null) e.afterhourPocketSlotInvBackpack.Expel(capOwnPack);
                    foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                        if (pocket.childItem == null) pocket.TryAcceptAll(ModHelper.SpawnItem("red_beer"));
                    capShown0 = CaptureWindow.DevShown;
                    capList = string.Join("、", CaptureWindow.DevItems().ConvertAll(i => i.identifier + "×" + i.unitCount).ToArray());
                    _capLoot0 = RunSession.DevLootCount;
                    _capAmmo0 = ammo22();
                    CaptureWindow.TakeAllNow();
                    return true;
                },
                Check = () =>
                {
                    bool said = RunSession.DevLastNotify == Loc.TN("nightrun.log.take_all_ground", capShown0, capShown0);
                    bool ok = CaptureWindow.DevShown == 0 && capShown0 >= 3 && said && RunSession.DevLootCount == _capLoot0 + capShown0 && ammo22() > _capAmmo0;
                    return (ok ? "对" : "不对") + "：窗口里原来 " + capList + "，还剩 " + CaptureWindow.DevShown + "；提示 '" + RunSession.DevLastNotify + "'；结算里的货 " + _capLoot0 + " → " + RunSession.DevLootCount
                        + "；.22 备弹 " + _capAmmo0 + " → " + ammo22();
                }
            });
            _steps.Add(new Step
            {
                Slug = "cap-takeall-undo", Name = "关上缴获窗口、清地面、背回背包（不截图）", Shot = false,
                Stage = () =>
                {
                    if (CaptureWindow.IsOpen) CaptureWindow.Close();
                    RunSession.DevLoadoutClearGround();
                    if (capOwnPack != null) EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.TryAcceptAll(capOwnPack);
                    return true;
                }
            });
        }
    }
}


namespace NightRun
{










    internal static partial class DevInspect
    {
        private static GameItem _trBottle, _trGun, _trBag, _trInside, _trLeft;
        private static HashSet<GameItem> _trBefore;
        private static int _trAp = -1, _trEmptyW;
        private static bool _trSettingBefore;

        private static void TrLine(string s)
        {
            _index.AppendLine("    " + s);
            ProbeLog.Line("[销毁测试] " + s);
        }

        private static GameItem TrSpawn(string id)
        {
            GameItem it = GameBridge.SpawnById(id);
            if (it != null && !GameBridge.DevToGround(it)) { it.Destroy(); it = null; }
            if (it == null) TrLine(id + " 放不到地面上");
            return it;
        }

        private static GameItem TrBagItem()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
        }

        private static HashSet<GameItem> TrOwned()
        {
            var set = new HashSet<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null) foreach (GameItem it in e.GetAllAfterhourOwnedItems()) if (it != null) set.Add(it);
            foreach (GameItem it in GearWindow.Items()) set.Add(it);
            if (TrashWindow.Item != null) set.Add(TrashWindow.Item);
            return set;
        }

        private static bool TrOnGround(GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return it != null && e != null && e.afterhourInventory.childItems.Contains(it);
        }

        private static string TrWhere(GameItem it)
        {
            if (it == null) return "（没有这件）";
            if (TrashWindow.Item == it) return "销毁格子";
            return GameBridge.WhereIs(it) ?? (it.parentInventory != null ? "别的格子" : "哪儿都不在");
        }


        private static Rect TrBox(PixelWindow w)
        {
            RectTransform rt = w.rectTransform;
            Canvas c = rt.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(Vector3.zero));
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static string TrR(Rect r) { return "x " + Mathf.Round(r.xMin) + "–" + Mathf.Round(r.xMax) + "、y " + Mathf.Round(r.yMin) + "–" + Mathf.Round(r.yMax); }


        private static void TrGeometry(BdJudge j, out string seen)
        {
            PixelWindow bag = BagDock.Bag, t = TrashWindow.Window, g = GearWindow.DevWindow;
            seen = "";
            j.Want(t != null && TrashWindow.Shown, "销毁窗口显示着", TrashWindow.DevState());
            if (bag == null || t == null || !TrashWindow.Shown) return;
            Rect b = TrBox(bag), r = TrBox(t);
            seen = "背包 " + TrR(b) + "；销毁 " + TrR(r) + "（" + t.widthPixels + "×" + t.heightPixels + "）；屏幕 " + Screen.width + "×" + Screen.height;
            j.Want(Mathf.Abs(r.xMin - b.xMax) <= 3f, "销毁窗口左边贴背包右边", "差 " + (r.xMin - b.xMax).ToString("0.#"));
            j.Want(Mathf.Abs(r.yMin - b.yMin) <= 3f, "底边对齐", "差 " + (r.yMin - b.yMin).ToString("0.#"));
            j.Want(Mathf.Abs(r.yMax - b.yMax) <= 4f, "顶边对齐（高度一样）", "差 " + (r.yMax - b.yMax).ToString("0.#"));
            j.Want(r.xMin >= -1f && r.yMin >= -1f && r.xMax <= Screen.width + 1f && r.yMax <= Screen.height + 1f, "销毁窗口在屏幕里", TrR(r));
            if (g != null && g.IsVisible())
            {
                Rect gr = TrBox(g);
                seen += "；装备 " + TrR(gr);
                j.Want(gr.xMin >= -3f && gr.xMax <= b.xMin + 3f, "装备窗口在屏幕里、不压背包", TrR(gr));
            }
        }

        private static void TrCloseButton(BdJudge j, ref string seen)
        {
            GameObject go = BagCloseButton.DevButtonObject;
            j.Want(go != null && BagCloseButton.DevOverTrash, "\"关闭\"按钮在销毁窗口上面", BagCloseButton.DevWhere);
            if (go == null || TrashWindow.Window == null) return;
            var rt = (RectTransform)go.transform;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas sc = rt.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            Rect r = Rect.MinMaxRect(a.x, a.y, b.x, b.y), t = TrBox(TrashWindow.Window);
            seen += "；关闭按钮 " + TrR(r);
            j.Want(r.yMin >= t.yMax - 1f, "按钮底边不压销毁窗口", "按钮底 " + Mathf.Round(r.yMin) + "，窗口顶 " + Mathf.Round(t.yMax));
            j.Want(r.xMin >= -1f && r.xMax <= Screen.width + 1f && r.yMax <= Screen.height + 1f, "按钮在屏幕里", TrR(r));
        }



        private static PixelWindow _trSplit;






        private static bool TrSplitPlace(bool overflow, bool tall = false)
        {
            PixelWindow bag = BagDock.Bag;
            if (bag == null || bag.rectTransform == null) return Fail("没有外出窗口");
            if (_trSplit == null || _trSplit.rectTransform == null)
            {
                var panels = new MachineryPanel[3];
                for (int i = 0; i < 3; i++) panels[i] = MachineHelper.Panel("口袋", new GameSlotInventory(3, 3, false, false), "nightrun_devsplit" + i, true);
                _trSplit = new PixelWindow(false, "口袋 / 背包", WindowStyle.Machinery);
                _trSplit.Attach(new MachineryPanelRow(panels).SetColumns(3));
                _trSplit.Validate();
                _trSplit.Show();
                TrLine("造了一个当口袋窗口用的窗口 " + _trSplit.widthPixels + "×" + _trSplit.heightPixels);
            }
            BagDock.DevSplit = _trSplit;
            RectTransform b = bag.rectTransform;
            if (!_trSplitScale.HasValue) _trSplitScale = b.localScale;

            b.localScale = tall && bag.widthPixels > 0 && bag.heightPixels > 0 ? new Vector3(320f / bag.widthPixels, 547f / bag.heightPixels, 1f) : Vector3.one;
            b.anchoredPosition = new Vector2(0f, overflow ? 7.67f : 0f);
            if (!_trSplit.IsVisible()) _trSplit.Show();
            _trSplit.rectTransform.anchoredPosition = new Vector2(bag.widthPixels * b.localScale.x + 2f, b.anchoredPosition.y);
            GearWindow.Replace();
            return true;
        }

        private static Vector3? _trSplitScale;

        private static void TrSplitOff()
        {
            BagDock.DevSplit = null;
            PixelWindow bag = BagDock.Bag;
            if (_trSplitScale.HasValue && bag != null && bag.rectTransform != null) bag.rectTransform.localScale = _trSplitScale.Value;
            _trSplitScale = null;
            if (_trSplit != null && _trSplit.rectTransform != null) { _trSplit.Hide(); _trSplit.Destroy(); }
            _trSplit = null;
        }


        private static float TrOverlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }


        private static void TrSplitGeometry(BdJudge j, List<string> s)
        {
            PixelWindow bag = BagDock.Bag, t = TrashWindow.Window, g = GearWindow.DevWindow, p = BagDock.SplitPocket;
            j.Want(p != null, "认出外出窗口被拆开", BagDock.DevSplitLine());
            j.Want(!BagDock.Reserving && !BagDock.FellBack, "界面不让位、没退回常驻", "Reserving " + BagDock.Reserving + "，退回 " + BagDock.FellBack + " " + BagDock.DevFallbackWhy);
            j.Want(TrashWindow.Shown && GearWindow.DevShown && p != null && p.IsVisible(), "销毁窗口、装备窗口、口袋窗口都显示", TrashWindow.DevState() + "；装备 " + GearWindow.DevShown + "；" + BagDock.DevSplitLine());
            if (bag == null || t == null || g == null || p == null || !TrashWindow.Shown || !GearWindow.DevShown) return;
            Rect b = TrBox(bag), pr = TrBox(p), gr = TrBox(g), tr = TrBox(t);
            s.Add("地面 " + TrR(b) + "；口袋 " + TrR(pr) + "；装备 " + TrR(gr) + "；销毁 " + TrR(tr) + "（" + t.widthPixels + "×" + t.heightPixels + "）；屏幕 " + Screen.width + "×" + Screen.height);
            const float tol = 9f;
            j.Want(TrOverlap(gr, b) <= tol && TrOverlap(gr, pr) <= tol, "装备窗口不压地面窗口和口袋窗口", "和地面叠 " + Mathf.Round(TrOverlap(gr, b)) + "、和口袋叠 " + Mathf.Round(TrOverlap(gr, pr)));
            j.Want(TrOverlap(tr, b) <= tol && TrOverlap(tr, pr) <= tol && TrOverlap(tr, gr) <= tol, "销毁窗口不压地面、口袋、装备窗口", "和地面叠 " + Mathf.Round(TrOverlap(tr, b)) + "、和口袋叠 " + Mathf.Round(TrOverlap(tr, pr)) + "、和装备叠 " + Mathf.Round(TrOverlap(tr, gr)));
            j.Want(Mathf.Abs(tr.xMin - gr.xMax) <= 3f && Mathf.Abs(tr.yMin - gr.yMin) <= 3f, "销毁窗口接在装备窗口右边、底边齐", "左差 " + (tr.xMin - gr.xMax).ToString("0.#") + "、底差 " + (tr.yMin - gr.yMin).ToString("0.#"));
            j.Want(gr.xMin >= b.xMax - 3f, "装备窗口在地面窗口右边", "装备左 " + Mathf.Round(gr.xMin) + "，地面右 " + Mathf.Round(b.xMax));
            foreach (Rect r in new[] { gr, tr })
                j.Want(r.xMin >= -1f && r.yMin >= -1f && r.xMax <= Screen.width + 1f && r.yMax <= Screen.height + 1f, "装备、销毁窗口在屏幕里", TrR(r));
            if (BagDock.Current == BagDock.Mode.Open)
            {
                string seen = "";
                TrCloseButton(j, ref seen);
                s.Add(seen.TrimStart('；'));
            }
        }

        private static void TrAct(string slug, string name, Func<bool> stage, float pause = 1.0f)
        {
            BdStep("tr-" + slug, name, null, stage, null, false, pause);
        }

        private static void TrCheck(string slug, string name, Action<BdJudge, List<string>> check, bool shot = false, string look = null)
        {
            BdStep("tr-" + slug, name, look, () => true, () =>
            {
                var j = new BdJudge();
                var seen = new List<string>();
                check(j, seen);
                string text = string.Join("；", seen.ToArray());
                return (j.Ok ? "对" : "不对") + "：" + text + (j.Ok ? "" : "；不对的：" + string.Join("；", j.Why.ToArray()));
            }, shot, 0.8f);
        }


        private static void TrNewTrip(string slug, string name, bool insured)
        {
            TrAct(slug + "-out", name + "：从店里再出门", () => BdDo(0, "出门", "goto night"), 6f);
            if (insured) TrAct(slug + "-insure", name + "：开通并投保", () => BdDo(0, "开通保险", "set insurance on") && BdDo(0, "投保", "set insured 1"), 1f);
            TrAct(slug + "-room", name + "：进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 2f);
            TrAct(slug + "-open", name + "：打开背包", () => BdDo(0, "打开背包", "bag open"), 1f);
            TrAct(slug + "-put", name + "：瓶子放进销毁格子", () =>
            {
                _trLeft = TrSpawn("empty_beer_bottle");
                string why;
                if (_trLeft == null) return Fail("没有瓶子");
                return TrashWindow.DevPut(_trLeft, out why) || Fail(why);
            });
        }

        private static void AddTrashSteps()
        {
            MsgListen();
            KeepAfterLeave = true;
            _trBottle = _trGun = _trBag = _trInside = _trLeft = null;

            TrAct("setup", "设置开着，摆目标板，地面收干净", () =>
            {
                _trSettingBefore = BagDock.Setting;
                if (!(BdDo(0, "设置", "bag setting 1") && BdDo(0, "目标板", "goto board") && BdDo(0, "收地面", "ground clear"))) return false;

                if (TrBagItem() == null)
                {
                    GameItem pack = GameBridge.SpawnById("backpack_medium");
                    if (pack != null) EmporiumEntry.Instance.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                    TrLine("背包槽原来是空的，背上一个中型背包：" + (TrBagItem() != null));
                }
                return TrBagItem() != null || Fail("背包槽里没有背包");
            }, 1.5f);
            TrCheck("board", "目标板上没有销毁窗口", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(TargetBoard.IsOpen && !TrashWindow.Shown, "目标板开着、没有销毁窗口", TrashWindow.DevState());
            });

            TrAct("route", "去路线图（背包收着）", () => BdDo(0, "路线图", "goto route"), 1.5f);
            TrCheck("route-collapsed", "路线图背包收着：销毁窗口跟着藏", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.Window != null && !TrashWindow.Shown, "窗口建了、藏着", TrashWindow.DevState());
            });
            TrAct("route-open", "打开背包", () => BdDo(0, "打开背包", "bag open"), 1.5f);
            TrCheck("route-shown", "路线图打开背包：右边是销毁窗口", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                TrCloseButton(j, ref seen);
                s.Add(seen);
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.DevState().Contains("button=灰"), "格子空着时按钮灰", TrashWindow.DevState());
                bool ok;
                string rows = Term("layout kind=button", out ok);
                j.Want(rows.Contains(Loc.T("nightrun.trash.button")), "可点清单里有\"销毁\"按钮", ok ? "没有" : FirstLine(rows));
            }, true,"背包右边是'销毁'窗口，标题'销毁'、一个空格子、灰的'销毁'按钮，高和背包窗口一样；'关闭'按钮在它上面");



            TrAct("foreign-hide", "别的 mod 把外出窗口藏起来（照《更大的地面》的折叠：原版窗口 Hide）", () =>
            {
                PixelWindow bag = BagDock.Bag;
                if (bag == null || !bag.IsVisible()) return Fail("外出窗口没开着");
                bag.Hide();
                return true;
            }, 1.2f);
            TrCheck("foreign-hidden", "外出窗口被别的 mod 藏了：销毁窗口、装备窗口跟着藏", (j, s) =>
            {
                PixelWindow bag = BagDock.Bag;
                s.Add("外出窗口" + (bag != null && bag.IsVisible() ? "显示" : "藏着") + "；装备窗口" + (GearWindow.DevShown ? "显示" : "藏着") + "；" + TrashWindow.DevState());
                j.Want(bag != null && !bag.IsVisible(), "外出窗口还藏着（我们没把它抢回来）", "");
                j.Want(!TrashWindow.Shown, "销毁窗口藏着", TrashWindow.DevState());
                j.Want(!GearWindow.DevShown, "装备窗口藏着", "");
            });
            TrAct("foreign-show", "别的 mod 把外出窗口展开（原版窗口 Show，再照原版摆回位置）", () =>
            {
                PixelWindow bag = BagDock.Bag;
                if (bag == null) return Fail("没有外出窗口");
                bag.Show();
                EmporiumEntry.Instance.Validate(true);
                return true;
            }, 1.2f);
            TrCheck("foreign-back", "外出窗口回来了：销毁窗口、装备窗口跟着回来，位置照旧", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                s.Add(seen);
                s.Add("装备窗口" + (GearWindow.DevShown ? "显示" : "藏着") + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Shown, "销毁窗口显示", TrashWindow.DevState());
                j.Want(GearWindow.DevShown, "装备窗口显示", "");
            });


            TrAct("split-on", "模拟别的 mod 拆开外出窗口：外出窗口当地面窗口摆到左上角，口袋窗口贴它右边", () => TrSplitPlace(false), 1.5f);
            TrCheck("split-placed", "拆开时装备、销毁窗口摆在地面、口袋窗口右边，不压它们", (j, s) => TrSplitGeometry(j, s), true,
                "左上是背包（当地面窗口）、它右边贴着三格的'口袋'窗口；装备窗口、销毁窗口排在背包右边、底边和背包齐，不压背包和口袋窗口；'关闭'在销毁窗口上面");
            TrAct("split-fold", "别的 mod 点'折叠'（对地面窗口 Hide）", () =>
            {
                PixelWindow bag = BagDock.Bag;
                if (bag == null || !bag.IsVisible()) return Fail("外出窗口没开着");
                bag.Hide();
                return true;
            }, 1.2f);
            TrCheck("split-folded", "拆开时它折叠了：当作收起背包，口袋、装备、销毁窗口跟着藏", (j, s) =>
            {
                PixelWindow bag = BagDock.Bag, p = _trSplit;
                s.Add("模式 " + BagDock.Current + "；" + BagDock.DevSplitLine() + "；装备 " + (GearWindow.DevShown ? "显示" : "藏着") + "；" + TrashWindow.DevState() + "；关闭按钮 " + BagCloseButton.Shown);
                j.Want(BagDock.Current == BagDock.Mode.Collapsed, "我们这边变成收起", BagDock.Current.ToString());
                j.Want(bag != null && !bag.IsVisible(), "地面窗口藏着", "");
                j.Want(p != null && !p.IsVisible(), "口袋窗口跟着藏", "");
                j.Want(!GearWindow.DevShown && !TrashWindow.Shown && !BagCloseButton.Shown, "装备、销毁窗口和关闭按钮都没了", "");
            });
            TrAct("split-reopen", "按背包键再打开，它把地面窗口摆回左上角（31 行高，上沿伸出画布一点）", () =>
            {
                if (!BdDo(0, "打开背包", "bag open")) return false;
                return TrSplitPlace(true);
            }, 1.5f);
            TrCheck("split-reopened", "再打开：口袋窗口跟着出来，伸出画布不退回常驻，摆法同上", (j, s) =>
            {
                s.Add("模式 " + BagDock.Current);
                j.Want(BagDock.Current == BagDock.Mode.Open, "临时打开", BagDock.Current.ToString());
                TrSplitGeometry(j, s);
            }, true, "同上一张：背包上沿顶到画面最上面；口袋窗口在它右边；装备、销毁窗口在右边底下，'关闭'在销毁窗口上面");
            TrAct("split-pin", "拆开时设成常开背包", () => BdDo(0, "常开背包", "bag setting 0") && TrSplitPlace(true), 2f);
            TrCheck("split-pinned", "拆开时常开背包：界面不让位（路线图用到画面底）", (j, s) =>
            {
                s.Add("模式 " + BagDock.Current + "；Reserving " + BagDock.Reserving + "；底下空 " + BagDock.BottomReserve(0f).ToString("0.#") + "；" + BagDock.DevAreas());
                j.Want(BagDock.Current == BagDock.Mode.Pinned && !BagDock.Reserving && BagDock.BottomReserve(0f) < 0.5f, "常驻但底下不空", "");
                j.Want(RouteView.IsOpen && !RouteView.DevBagButton, "路线图重画过、没有'背包'按钮（常驻没有）", "按钮 " + RouteView.DevBagButton);
                TrSplitGeometry(j, s);
            }, true, "路线图一直到画面底（没给背包让出底下一截），背包、口袋窗口盖在左边；装备、销毁窗口在背包右边");
            TrAct("split-off", "不再模拟拆开，设置改回收起，按原版的路重摆背包", () =>
            {

                if (!BdDo(0, "收起背包设置", "bag setting 1")) return false;
                TrSplitOff();
                return BdDo(0, "打开背包", "bag open");
            }, 2f);
            TrCheck("split-back", "不拆开了：回到原来的一排", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                s.Add(seen);
                j.Want(!BagDock.Split, "不算拆开", BagDock.DevSplitLine());
            });

            TrAct("bottle-put", "空啤酒瓶从背包放进格子", () =>
            {
                _trBottle = TrSpawn("empty_beer_bottle");
                if (_trBottle == null) return Fail("没有瓶子");
                GameItem bag = TrBagItem();
                if (bag == null) return Fail("没有背包");
                GraphUtils.TryAcceptAll(bag, _trBottle, -1);
                TrLine("瓶子先放在 " + TrWhere(_trBottle));
                if (TrOnGround(_trBottle)) return Fail("瓶子没进背包");
                _trBefore = TrOwned();
                string why;
                return TrashWindow.DevPut(_trBottle, out why) || Fail(why);
            });
            TrCheck("bottle-in", "瓶子在格子里、按钮能点", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.Item == _trBottle && TrashWindow.DevState().Contains("button=可点"), "瓶子在格子里、按钮可点", TrashWindow.DevState());
            });
            TrAct("bottle-out", "拖回背包", () =>
            {
                GameItem bag = TrBagItem();
                if (bag != null) GraphUtils.TryAcceptAll(bag, _trBottle, -1);
                else GameBridge.DevToGround(_trBottle);
                return true;
            });
            TrCheck("bottle-back", "拿出来东西还在、按钮变灰", (j, s) =>
            {
                s.Add("瓶子在 " + TrWhere(_trBottle) + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Item == null && TrOwned().Contains(_trBottle), "格子空、瓶子还在", TrWhere(_trBottle));
                j.Want(TrashWindow.DevState().Contains("button=灰"), "按钮灰", TrashWindow.DevState());
            });
            TrAct("bottle-destroy", "再放进去，点'销毁'", () =>
            {
                string why, what;
                if (!TrashWindow.DevPut(_trBottle, out why)) return Fail(why);
                return TrashWindow.DevPress(out what) || Fail(what);
            }, 1.2f);
            TrCheck("bottle-gone", "瓶子没了，少的只有这一件", (j, s) =>
            {
                HashSet<GameItem> now = TrOwned();
                var lost = new List<string>();
                foreach (GameItem it in _trBefore) if (!now.Contains(it)) lost.Add(it == _trBottle ? "这个瓶子" : it.identifier);
                s.Add("少了：" + string.Join("、", lost.ToArray()) + "；瓶子在 " + TrWhere(_trBottle) + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Item == null && _trBottle.parentInventory == null, "格子空、瓶子不在任何格子", TrWhere(_trBottle));
                j.Want(lost.Count == 1 && lost[0] == "这个瓶子", "少的只有这一件", string.Join("、", lost.ToArray()));
            });

            TrAct("gun-put", "冲锋枪放进格子", () =>
            {
                _trGun = TrSpawn("smg");
                string why;
                if (_trGun == null) return Fail("没有冲锋枪");
                return TrashWindow.DevPut(_trGun, out why) || Fail(why);
            }, 1.5f);
            TrCheck("gun-in", "大件放得进，三个窗口仍排得下", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                TrCloseButton(j, ref seen);
                s.Add(seen);
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.Item == _trGun, "冲锋枪在格子里", TrashWindow.DevState());
            }, true, "销毁格子里是冲锋枪；三个窗口底边齐、不出屏、不叠；按钮在格子下面能看全");
            TrAct("gun-out", "冲锋枪拿回地面", () => { GameBridge.DevToGround(_trGun); return true; }, 1.5f);
            TrCheck("gun-back", "拿走大件后窗口缩回", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                s.Add(seen);
                j.Want(TrOnGround(_trGun), "冲锋枪在地面", TrWhere(_trGun));
                j.Want(TrashWindow.Window != null && TrashWindow.Window.widthPixels < 90, "窗口宽缩回", TrashWindow.Window != null ? TrashWindow.Window.widthPixels.ToString() : "?");
            });
            TrAct("narrow-put", "窄东西（空瓶）放进格子", () =>
            {
                GameItem it = TrSpawn("empty_beer_bottle");
                _trEmptyW = TrashWindow.Window != null ? TrashWindow.Window.widthPixels : 0;
                string why;
                _trInside = it;
                if (it == null) return Fail("没有瓶子");
                return TrashWindow.DevPut(it, out why) || Fail(why);
            }, 1.2f);
            TrCheck("narrow-in", "放进窄东西时小窗口不变窄", (j, s) =>
            {
                int w = TrashWindow.Window != null ? TrashWindow.Window.widthPixels : 0;
                s.Add("空着宽 " + _trEmptyW + "，放进瓶子宽 " + w);
                j.Want(w >= _trEmptyW && _trEmptyW > 0, "不比空着时窄", w.ToString());
            }, true, "销毁格子里一个空瓶；小窗口和空着时一样宽；格子上方、按钮上方没有空白的灰标签；按钮比标题栏略矮、能看清");
            TrAct("narrow-out", "瓶子拿回地面", () => { GameBridge.DevToGround(_trInside); return true; }, 1.2f);

            TrAct("from-pocket", "口袋里的放进格子再销毁", () =>
            {
                GameItem it = TrSpawn("empty_beer_bottle");
                if (it == null) return Fail("没有瓶子");
                EmporiumEntry e = EmporiumEntry.Instance;
                GameSlotInventory pocket = e.afterhourPocketSlotInvLeft.childItem == null ? e.afterhourPocketSlotInvLeft : e.afterhourPocketSlotInvRight;
                if (pocket.childItem == null) pocket.TryAcceptAll(it);
                string from = TrWhere(it), why, what;
                if (!TrashWindow.DevPut(it, out why)) return Fail(from + "：" + why);
                TrLine("从 " + from + " 放进销毁格子：收下了");
                return TrashWindow.DevPress(out what) || Fail(what);
            }, 1.2f);
            TrAct("from-hand", "手格里的匕首、护甲格里的衬垫放进格子再销毁", () =>
            {
                GameItem knife = TrSpawn("crowbar"), lining = TrSpawn(GearWindow.ArmorId);
                string why, what;
                if (knife != null)
                {
                    bool held = GearWindow.DevPut(0, knife, out why);
                    TrLine("撬棍放进左手：" + held + " " + why);
                    if (!TrashWindow.DevPut(knife, out why)) return Fail("手里的撬棍放不进：" + why);
                    TrLine("撬棍从" + (held ? "左手" : "地面") + "进了销毁格子；左手现在 " + (GearWindow.ItemIn(0) == null ? "空" : GearWindow.ItemIn(0).identifier));
                    TrashWindow.DestroyHeld();
                }
                if (lining == null) return Fail("没有衬垫");
                bool worn = GearWindow.DevPut(GearWindow.FirstArmorSlot, lining, out why);
                TrLine("衬垫放进护甲格：" + worn + " " + why);
                if (!TrashWindow.DevPut(lining, out why)) return Fail("护甲格的衬垫放不进：" + why);
                return TrashWindow.DevPress(out what) || Fail(what);
            }, 1.5f);
            TrCheck("from-gone", "手格、护甲格都空了，格子也空了", (j, s) =>
            {
                s.Add(TrashWindow.DevState() + "；左手 " + (GearWindow.ItemIn(0) == null ? "空" : GearWindow.ItemIn(0).identifier) + "；护甲格 " + GearWindow.ArmorItems().Count + " 件");
                j.Want(TrashWindow.Item == null, "销毁格子空", TrashWindow.DevState());
                j.Want(GearWindow.ItemIn(0) == null && GearWindow.ArmorItems().Count == 0, "手格和护甲格空", "还有东西");
            });

            TrAct("backpack", "装着绷带的挎包放进格子（里面有东西先拒收）", () =>
            {
                _trBag = TrSpawn("satchel");
                if (_trBag == null) return Fail("没生成挎包");
                string why;
                if (GameBridge.DevGiveInto(_trBag, "bandage_item", out why) == null) return Fail("没装进绷带：" + why);
                Toast.DevClear();
                bool put = TrashWindow.DevPut(_trBag, out why);
                TrLine("装着东西的挎包：收下=" + put + "，" + why);
                return true;
            });
            TrCheck("backpack-refused", "装着东西的挎包拒收并写原因（看板 607）", (j, s) =>
            {
                string note = Toast.DevRecentText;
                s.Add("提示条 '" + note + "'；" + TrashWindow.DevState());
                j.Want(TrashWindow.Item == null && TrOnGround(_trBag), "挎包没进格子、还在地面", TrWhere(_trBag));
                j.Want(Toast.DevSaw(Loc.T("nightrun.trash.bag_filled", _trBag != null ? _trBag.name : "")), "红色提示条写先把里面的东西拿出来", note);
            }, true, "顶上原版提示条下面弹红色提示条'无法销毁……：请先把里面的东西拿出来。'；挎包没进销毁格子");
            TrAct("backpack-empty", "倒空挎包再放进格子，点'销毁'", () =>
            {
                foreach (GameItem child in new List<GameItem>(_trBag.FindAllChildItems())) GameBridge.DevToGround(child);
                string why, what;
                if (!TrashWindow.DevPut(_trBag, out why)) return Fail(why);
                return TrashWindow.DevPress(out what) || Fail(what);
            }, 1.2f);
            TrCheck("backpack-ask", "空挎包也弹确认框", (j, s) =>
            {
                string body = ConfirmBody();
                s.Add("确认框 '" + body + "'");
                j.Want(ConfirmOpen() && body == Loc.T("nightrun.trash.confirm_bag", _trBag.name), "正文是销毁挎包那一句", body);
                j.Want(TrashWindow.Item == _trBag, "东西还在格子里", TrashWindow.DevState());
            }, true, "原版样子的确认框，正文'挎包将被永久销毁。确定要销毁吗？'，按钮'销毁''取消'");
            TrAct("backpack-confirm", "点'销毁'确认", () => { if (!ConfirmOpen()) return Fail("没有确认框"); GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 1.2f);
            TrCheck("backpack-gone", "挎包没了", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(!ConfirmOpen() && TrashWindow.Item == null, "框关了、格子空了", TrashWindow.DevState());
            });

            TrAct("box-full", "装着种子的种子袋放进格子", () =>
            {
                _trBag = TrSpawn("nutrifruit_seed_packet");
                if (_trBag == null) return Fail("没生成种子袋");
                _trInside = null;
                foreach (GameItem child in _trBag.FindAllChildItems()) { _trInside = child; break; }
                if (_trInside == null)
                {
                    _trInside = TrSpawn("nutrifruit_seed");
                    if (_trInside == null) return Fail("没生成种子");
                    GraphUtils.TryAcceptAll(_trBag, _trInside, -1);
                }
                if (_trBag.FindAllChildItems().Count == 0) return Fail("种子没装进袋子");
                string why;
                return TrashWindow.DevPut(_trBag, out why) || Fail(why);
            });
            TrAct("box-press", "点'销毁'：装着东西的要先问", () => { string what; return TrashWindow.DevPress(out what) || Fail(what); }, 1.2f);
            TrCheck("box-ask", "弹原版确认框、写件数", (j, s) =>
            {
                string body = ConfirmBody();
                s.Add("确认框 '" + body + "'");
                int n = 0;
                foreach (GameItem c in _trBag.FindAllChildItems()) if (c != null && c.parentInventory != null && c.parentInventory.GetParentItem() == _trBag) n++;
                j.Want(ConfirmOpen() && n > 0 && body == Loc.T("nightrun.trash.confirm_items", _trBag.name, n), "正文带件数", body);
                j.Want(TrashWindow.Item == _trBag, "东西还在格子里", TrashWindow.DevState());
            }, true, "原版样子的确认框，正文写件数，按钮'销毁''取消'");
            TrAct("box-cancel", "点'取消'", () => { if (!ConfirmOpen()) return Fail("没有确认框"); GenericConfirmationUIManager.Instance.CancelButtonPressed(); return true; }, 1.0f);
            TrCheck("box-kept", "取消后箱子还在", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(!ConfirmOpen() && TrashWindow.Item == _trBag && _trBag.FindAllChildItems().Count > 0, "框关了、种子袋和种子还在", TrashWindow.DevState());
            });
            TrAct("box-take", "拖回地面", () => { GameBridge.DevToGround(_trBag); return TrashWindow.Item == null || Fail("拿不出来"); }, 1.2f);
            TrAct("lock-put", "锁着的治安部物资箱（里面一卷绷带）放进格子", () =>
            {
                _trLeft = TrSpawn("sec_box");
                string why;
                if (_trLeft == null || GameBridge.DevGiveInto(_trLeft, "bandage_item", out why) == null) return Fail("没备好箱子");
                LockHelper.LockUpContainer(_trLeft);
                if (!DevSpots.LockedShut(_trLeft)) return Fail("没锁上");
                return TrashWindow.DevPut(_trLeft, out why) || Fail(why);
            }, 1.2f);
            TrAct("lock-press", "点'销毁'", () => { string what; return TrashWindow.DevPress(out what) || Fail(what); }, 1.2f);
            TrCheck("lock-ask", "弹确认框、不报件数", (j, s) =>
            {
                string body = ConfirmBody();
                s.Add("确认框 '" + body + "'");
                j.Want(ConfirmOpen() && body == Loc.T("nightrun.trash.confirm_locked", _trLeft.name), "正文是锁着那一句", body);
            }, true, "确认框写箱子上着锁，没有件数");
            TrAct("lock-confirm", "点'销毁'确认", () => { if (!ConfirmOpen()) return Fail("没有确认框"); GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 1.2f);
            TrCheck("lock-gone", "锁着的箱子没了", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(!ConfirmOpen() && TrashWindow.Item == null, "框关了、格子空了", TrashWindow.DevState());
            });
            TrAct("box-empty", "倒空种子袋再放", () =>
            {
                var inside = new List<GameItem>(_trBag.FindAllChildItems());
                foreach (GameItem child in inside) GameBridge.DevToGround(child);
                string why;
                return TrashWindow.DevPut(_trBag, out why) || Fail(why);
            }, 1.2f);
            TrCheck("box-accepted", "倒空后收得下", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.Item == _trBag, "种子袋在格子里", TrashWindow.DevState());
            }, true, "销毁格子里是种子袋，按钮亮着");
            TrAct("box-destroy", "销毁空种子袋", () => { string what; return TrashWindow.DevPress(out what) || Fail(what); }, 1.2f);

            TrAct("refuse", "危险废料、重要物品（放大镜）放进格子（应拒收）", () =>
            {
                string why;
                foreach (string id in new[] { "nuclear_waste", "magnifier" })
                {
                    GameItem it = GameBridge.SpawnById(id);
                    if (it == null) { TrLine(id + " 生成失败"); continue; }
                    bool put = TrashWindow.DevPut(it, out why);
                    string key = TrashWindow.RefuseKey(it);
                    string want = id == "nuclear_waste" ? "nightrun.trash.hazard" : "nightrun.trash.important";
                    TrLine(id + "：收下=" + put + "，拒收原因键 " + key + "（应是 " + want + "），归属 " + GeneralHelper.IsItemOwned(it));
                    if (put) TrashWindow.PutBack("测试");
                    it.Destroy();
                    if (put || key != want) return Fail(id + " 判得不对");
                }
                return true;
            });

            TrAct("route-hidden", "收起背包：销毁窗口跟着藏", () => BdDo(0, "收起背包", "bag collapse"), 1f);
            TrCheck("route-hidden-check", "收起时一起消失", (j, s) =>
            {
                s.Add(TrashWindow.DevState());
                j.Want(TrashWindow.Window != null && !TrashWindow.Shown, "藏着", TrashWindow.DevState());
            });

            TrAct("room", "进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 2f);
            TrAct("room-open", "战斗里打开背包，瓶子放进格子", () =>
            {
                if (!BdDo(0, "打开背包", "bag open")) return false;
                _trBottle = TrSpawn("empty_beer_bottle");
                string why;
                if (_trBottle == null) return Fail("没有瓶子");
                return TrashWindow.DevPut(_trBottle, out why) || Fail(why);
            }, 1.5f);
            TrCheck("battle-shown", "战斗里的样子", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                TrCloseButton(j, ref seen);
                s.Add(seen);
            }, true, "战斗画面下面三个窗口：装备、背包、销毁（里面一个空瓶，按钮亮着）；'关闭'在销毁窗口上面");
            TrAct("battle-destroy", "记行动点，点'销毁'", () =>
            {
                _trAp = RunSession.Current != null ? RunSession.Current.Player.AP : -1;
                string what;
                return TrashWindow.DevPress(out what) || Fail(what);
            }, 1.2f);
            TrCheck("battle-ap", "行动点不变", (j, s) =>
            {
                int ap = RunSession.Current != null ? RunSession.Current.Player.AP : -1;
                s.Add("行动点 " + _trAp + " → " + ap + "；瓶子在 " + TrWhere(_trBottle));
                j.Want(ap == _trAp && ap >= 0, "行动点不变", _trAp + " → " + ap);
                j.Want(_trBottle.parentInventory == null, "瓶子销毁了", TrWhere(_trBottle));
            });


            TrAct("split-battle", "战斗里模拟拆开：外出窗口拉成整屏高的地面窗口摆左上角，口袋窗口贴右边", () => TrSplitPlace(true, true), 1.5f);
            TrCheck("split-battle-check", "战斗里拆开时：装备、销毁窗口在地面窗口右边底下，底栏上移到它们上面、在屏幕里", (j, s) =>
            {
                TrSplitGeometry(j, s);
                string barLine;
                DevBarCheck.BarOk(out barLine);
                s.Add(barLine);
                j.Want(DevBarCheck.LastClear && DevBarCheck.LastInScreen && DevBarCheck.LastEndOurs && BattleView.DevBarLift > 0f,
                    "底栏上移到装备、销毁窗口上面，提示行和结束回合按钮在屏幕里、按钮点得到", barLine);

                s.Add("提示行中间最上层是我们的：" + DevBarCheck.LastHintOurs);
            }, true, "左边整屏高的背包（拉变形了，当地面窗口）、右边口袋窗口；装备、销毁窗口在背包右边贴底；战斗底栏连提示行上移到装备窗口上面，没出屏幕");
            TrAct("split-battle-off", "撤掉模拟，收起再打开", () =>
            {
                if (!BdDo(0, "收起", "bag collapse")) return false;
                TrSplitOff();
                return BdDo(0, "打开背包", "bag open");
            }, 2f);

            TrAct("pin", "设置成常开背包", () => BdDo(0, "常开背包", "bag setting 0"), 2f);
            TrCheck("pinned", "常开背包时三个窗口不压右栏", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                RectTransform host = Ui.Host();
                if (host != null && TrashWindow.Window != null)
                {
                    Canvas c = host.GetComponentInParent<Canvas>();
                    Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
                    float side = RectTransformUtility.WorldToScreenPoint(cam, host.TransformPoint(new Vector3(SideCol.SlabLeft - 960f, 0f, 0f))).x;
                    Rect r = TrBox(TrashWindow.Window);
                    seen += "；右栏左边 x " + Mathf.Round(side);
                    j.Want(r.xMax <= side + 1f, "销毁窗口不压右栏", "窗口右边 " + Mathf.Round(r.xMax) + "，右栏 " + Mathf.Round(side));
                }
                j.Want(BagDock.Current == BagDock.Mode.Pinned && !BagCloseButton.Shown, "常驻、没有关闭按钮", BagDock.Current + " " + BagCloseButton.Shown);
                s.Add(seen);
            }, true, "战斗画面让开下面三个窗口，销毁窗口不伸进右边那一栏");
            TrAct("unpin", "设置改回收起，打开背包", () => BdDo(0, "收起背包设置", "bag setting 1") && BdDo(0, "打开背包", "bag open"), 2f);

            TrAct("big-pack", "换成大型军用背包", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                GameItem old = TrBagItem();
                if (old != null) old.Destroy();
                GameItem big = GameBridge.SpawnById("backpack_large_military");
                if (big == null) return Fail("大背包生成失败");
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(big);
                return TrBagItem() == big || Fail("背包槽没收下");
            }, 2.5f);
            TrCheck("big-pack-check", "大背包时不出屏、不叠", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                TrCloseButton(j, ref seen);
                s.Add(seen + "；背包窗口 " + BagDock.Bag.widthPixels + "×" + BagDock.Bag.heightPixels);
            }, true, "大背包：三个窗口都在屏幕里、互相不压，销毁窗口的字和按钮看得全");
            TrAct("big-pack-pin", "大背包 + 常开背包", () => BdDo(0, "常开背包", "bag setting 0"), 2.5f);
            TrCheck("big-pack-pinned", "大背包常开时", (j, s) =>
            {
                string seen;
                TrGeometry(j, out seen);
                s.Add(seen + "；缩放 " + GearWindow.DevRowScale.ToString("0.###"));
            }, true, "大背包常开：三个窗口一起缩小，不出屏、不进右栏");
            TrAct("big-pack-unpin", "设置改回", () => BdDo(0, "收起背包设置", "bag setting 1"), 1.5f);

            TrAct("capture", "缴获窗口里没拿的进不来", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return Fail("没在房间里");
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) { u.Down = true; u.Body = BodyState.Unconscious; }
                RunSession.DevOpenCapture(b);
                if (!CaptureWindow.IsOpen || CaptureWindow.DevGrid == null || CaptureWindow.DevGrid.childItems == null || CaptureWindow.DevGrid.childItems.Count == 0)
                { TrLine("这间房没有缴获可开，这一项没核对到"); return true; }
                GameItem first = CaptureWindow.DevGrid.childItems[0];
                string why;
                bool put = TrashWindow.DevPut(first, out why);
                TrLine("缴获窗口里的 " + first.identifier + "：收下=" + put + "（应是 False），" + why);
                if (put) TrashWindow.PutBack("测试");
                RunSession.DevCloseCapture();
                return !put || Fail("缴获窗口里的东西进了销毁格子");
            }, 1.5f);


            TrAct("capture-big", "缴获窗口放一把装了消音器和激光的霰弹枪，要进格子", () =>
            {
                GameItem sg = GameBridge.SpawnById("shotgun");
                if (sg == null) return Fail("霰弹枪生成失败");
                foreach (string m in new[] { "silencer", "laser" })
                {
                    string w;
                    if (!GameBridge.DevFitMod(sg, m, out w)) TrLine("霰弹枪没装上 " + m + "：" + w);
                }
                string shape = GameBridge.DevShapeText(sg.modifiedShape);
                bool dropped = false;
                CaptureWindow.Open("缴获", new List<GameItem> { sg }, null, null, null, (left, rev) => { dropped = left.Count > 0; foreach (GameItem x in left) x.Destroy(); });
                bool inGrid = CaptureWindow.DevItems().Contains(sg);
                string gs = CaptureWindow.DevGridSize;
                TrLine("霰弹枪形状 " + shape + "，格子 " + gs + "，进了格子=" + inGrid);
                CaptureWindow.Close();
                if (!dropped && sg != null) ProbeLog.Try("销毁测试霰弹枪", sg.Destroy);
                return inGrid || Fail("霰弹枪没进缴获窗口的格子（形状 " + shape + "，格子 " + gs + "）");
            }, 1.5f);

            AddTrashMsgSteps();


            TrAct("leave-route", "出房间回路线图，瓶子放进格子", () =>
            {
                RunSession.DevAbandonRoom();
                if (!BdDo(0, "路线图", "goto route") || !BdDo(0, "打开背包", "bag open")) return false;
                _trLeft = TrSpawn("empty_beer_bottle");
                string why;
                if (_trLeft == null) return Fail("没有瓶子");
                return TrashWindow.DevPut(_trLeft, out why) || Fail(why);
            }, 1.5f);
            TrAct("extract", "撤离（开发结束这一趟：走得到撤离点就走过去撤，否则直接结算，同一个 FinishRun）", () => { RunSession.DevFinish(); return true; }, 2.5f);
            TrCheck("extracted", "撤离时放回地面，结算窗口上销毁窗口还在", (j, s) =>
            {
                s.Add("瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(SummaryView.IsOpen && TrashWindow.Item == null && TrOnGround(_trLeft), "结算开着、格子空、瓶子在地面", TrWhere(_trLeft));
                j.Want(TrashWindow.Shown, "结算窗口上销毁窗口显示", TrashWindow.DevState());
            }, true, "结算窗口下面三个窗口，销毁格子空、按钮灰，瓶子回到地面");
            TrAct("summary-put", "结算窗口上再放进去，点'返回店铺'", () =>
            {
                string why;
                if (!TrashWindow.DevPut(_trLeft, out why)) return Fail(why);
                if (SummaryView.DevBack == null) return Fail("没有返回店铺");
                SummaryView.DevBack();
                return true;
            }, 1.5f);
            TrCheck("confirm", "弹原版确认框，瓶子已经在地面", (j, s) =>
            {
                s.Add("确认框 '" + ConfirmBody().Replace("\n", " ") + "'；瓶子在 " + TrWhere(_trLeft));
                j.Want(ConfirmOpen(), "确认框开着", "没开");
                j.Want(TrashWindow.Item == null && TrOnGround(_trLeft), "瓶子在地面", TrWhere(_trLeft));
            }, true, "原版'丢在地上的物品将被遗弃'确认框；销毁格子空");
            TrAct("cancel", "点取消", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.CancelButtonPressed(); return true; }, 1.5f);
            TrCheck("cancelled", "取消后东西留在地面", (j, s) =>
            {
                s.Add("瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(!ConfirmOpen() && TrOnGround(_trLeft) && TrashWindow.Item == null, "瓶子在地面、格子空", TrWhere(_trLeft));
            });
            TrAct("leave-again", "再点'返回店铺'，确认", () => { SummaryView.DevBack(); return true; }, 1.5f);
            TrAct("leave-confirm", "点离开", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 5f);
            TrCheck("home", "回店后没有那个瓶子，销毁窗口没了", (j, s) =>
            {
                bool inShop = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Contains(_trLeft);
                s.Add("还在外面 " + RunSession.Active + "；瓶子在店里 " + inShop + "；" + TrashWindow.DevState());
                j.Want(!inShop && _trLeft.parentInventory == null, "店里没有这个瓶子", TrWhere(_trLeft));
                j.Want(TrashWindow.Window == null, "销毁窗口关了", TrashWindow.DevState());
            });

            AddTrashMsgNoneStep("home");

            TrNewTrip("insured", "有保险倒下", true);
            TrAct("insured-down", "倒下", () => { _trBefore = TrOwned(); RunSession.DevDown(); return true; }, 8f);
            TrCheck("insured-summary", "倒下（有保险）：瓶子回地面、不报错", (j, s) =>
            {
                s.Add("结算开着 " + SummaryView.IsOpen + "；瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(SummaryView.IsOpen && TrashWindow.Item == null && TrOnGround(_trLeft), "瓶子在地面、格子空", TrWhere(_trLeft));
            });
            TrAct("insured-back", "返回店铺", () => { SummaryView.DevBack(); return true; }, 5f);
            TrCheck("insured-home", "回店后没有凭空多出或留下", (j, s) =>
            {
                bool inShop = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Contains(_trLeft);
                s.Add("瓶子在店里 " + inShop + "；还在外面 " + RunSession.Active + "；" + TrashWindow.DevState());
                j.Want(!inShop && TrashWindow.Window == null && !RunSession.Active, "店里没有、窗口关了", TrWhere(_trLeft));
            });

            TrNewTrip("uninsured", "没保险倒下", false);
            TrAct("uninsured-down", "倒下", () => { RunSession.DevDown(); return true; }, 8f);
            TrCheck("uninsured-summary", "倒下（没保险）：瓶子和别的携带物一样丢", (j, s) =>
            {
                s.Add("结算开着 " + SummaryView.IsOpen + "；瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(SummaryView.IsOpen && TrashWindow.Item == null && _trLeft.parentInventory == null, "瓶子没了、格子空", TrWhere(_trLeft));
            });
            TrAct("uninsured-back", "返回店铺", () => { SummaryView.DevBack(); return true; }, 5f);
            TrCheck("uninsured-home", "回到店里", (j, s) =>
            {
                s.Add("还在外面 " + RunSession.Active + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Window == null && !RunSession.Active, "回到店里、窗口关了", TrashWindow.DevState());
            });

            TrNewTrip("full", "地面塞满", false);
            TrAct("full-fill", "地面用空瓶塞满，然后撤离", () =>
            {
                int n = 0;
                while (n < 200 && GameBridge.DevSpawnFound("empty_beer_bottle") != null) n++;
                TrLine("塞了 " + n + " 个瓶子到地面放不下");
                RunSession.DevAbandonRoom();
                RunSession.DevFinish();
                return true;
            }, 3f);
            TrCheck("full-check", "地面满时放进背包或口袋", (j, s) =>
            {
                s.Add("瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Item == null && !TrOnGround(_trLeft) && TrOwned().Contains(_trLeft), "瓶子进了背包或口袋", TrWhere(_trLeft));
            });
            TrAct("full-back", "返回店铺并确认", () => { SummaryView.DevBack(); return true; }, 1.5f);
            TrAct("full-confirm", "点离开", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 5f);



            TrNewTrip("fullcap", "缴获开着、只空一格", false);
            TrAct("fullcap-fill", "开缴获窗口，背包口袋塞满、地面只留一格，然后撤离", () =>
            {
                Battle b = RunSession.Current;
                EmporiumEntry e = EmporiumEntry.Instance;
                if (b == null || e == null) return Fail("没在房间里");
                foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) { u.Down = true; u.Body = BodyState.Unconscious; }
                RunSession.DevAbandonRoom();

                GameItem held = GameBridge.SpawnById("empty_beer_bottle");
                if (held == null) return Fail("生成不了换来的瓶子");
                RunSession.DevFateBarter(held);
                if (!CaptureWindow.IsOpen) RunSession.DevOpenCapture(b);
                if (!CaptureWindow.IsOpen || CaptureWindow.DevItems().Count == 0) return Fail("缴获窗口没开出来");
                int bag = 0, pockets = 0;
                GameItem pack = TrBagItem();
                for (int i = 0; i < 200 && pack != null; i++)
                {
                    GameItem x = GameBridge.SpawnById("empty_beer_bottle");
                    if (x == null) break;
                    if (GraphUtils.TryAcceptAll(pack, x, -1) == 0) { bag++; continue; }
                    x.Destroy(); break;
                }
                foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                {
                    if (pocket == null || pocket.childItem != null) continue;
                    GameItem x = GameBridge.SpawnById("empty_beer_bottle");
                    if (x == null) continue;
                    pocket.TryAcceptAll(x);
                    if (pocket.childItem == x) pockets++; else x.Destroy();
                }
                GameItem last = null;
                int ground = 0;
                for (int i = 0; i < 300; i++)
                {
                    GameItem x = GameBridge.DevSpawnFound("empty_beer_bottle");
                    if (x == null) break;
                    last = x; ground++;
                }
                if (last != null) { last.Destroy(); ground--; }
                TrLine("缴获窗口开着 " + CaptureWindow.IsOpen + "（" + (CaptureWindow.IsOpen ? CaptureWindow.DevItems().Count : 0) + " 件）；塞了背包 " + bag + "、口袋 " + pockets + "、地面 " + ground + " 个瓶子，地面空一格");
                RunSession.DevFinish();
                return true;
            }, 3f);
            TrCheck("fullcap-check", "只空一格时，销毁格里自己的瓶子先放回地面，没被销毁", (j, s) =>
            {
                bool alive = _trLeft != null;
                s.Add("瓶子在 " + TrWhere(_trLeft) + "；" + TrashWindow.DevState());
                j.Want(alive && TrashWindow.Item == null && (TrOnGround(_trLeft) || TrOwned().Contains(_trLeft)), "瓶子放回了地面、背包或口袋", TrWhere(_trLeft));
            });
            TrAct("fullcap-back", "返回店铺并确认", () => { SummaryView.DevBack(); return true; }, 1.5f);
            TrAct("fullcap-confirm", "点离开", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 5f);
            TrCheck("full-home", "回到店里，设置复原", (j, s) =>
            {
                BagDock.SetSetting(_trSettingBefore);
                KeepAfterLeave = false;
                s.Add("还在外面 " + RunSession.Active + "；" + TrashWindow.DevState());
                j.Want(TrashWindow.Window == null && !RunSession.Active, "回到店里、窗口关了", TrashWindow.DevState());
            });
        }
    }
}
#endif
