#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {

        internal static int FestivalDay;

        private static HashSet<GameItem> _gfHad;
        private static int _gfAp;

        private static void GfDo(string slug, string name, Till till, Action act) { FtCheck("gf-" + slug, name, till, act); }


        private static bool GfClick(string key)
        {
            GameItem it = Ft(key);
            if (it == null || FtDead(it)) { _ftBad.Add(key + " 不在了"); return false; }
            if (it.mayActivateSlotItemFunc == null || !it.mayActivateSlotItemFunc(it, it.parentInventory, null)) return false;
            if (it.canActivateSlotItemFunc != null && !it.canActivateSlotItemFunc(it, it.parentInventory, null)) return false;
            it.onActivateSlotItemFunc(it, it.parentInventory, null);
            return true;
        }


        private static void GfOpen(string key, string toy, bool loot)
        {
            _gfHad = FtAll();
            FtNeed(GfClick(key), key + " 双击不了");
            FtNeed(FtDead(Ft(key)), key + " 还在，没拆掉");
            List<GameItem> got = FtAll().Where(x => !_gfHad.Contains(x)).ToList();
            FtNeed(got.Count == 1 && Festival.Toys.Any(t => t.Id == got[0].identifier), "该多出一件小道具，多出 " + string.Join("、", got.Select(x => x.identifier).ToArray()));
            if (got.Count != 1) return;
            _ft[toy] = got[0];
            FtNeed(DevSpots.OnBody(got[0]) || DevSpots.StillHere(got[0]), "拆出来的不在身上也不在地上");
            FtNeed(RunSession.DevIsLoot(got[0]) == loot, "拆出来的" + (loot ? "该算这一趟的货" : "该是自己的"));
            ProbeLog.Line("[礼物] 拆出 " + got[0].identifier);
        }

        private static void GfKept(string key, string hint, string said)
        {
            FtNeed(!FtDead(Ft(key)), key + " 没了，该留着");
            FtNeed(said == hint, "提示行 '" + said + "'，该是 '" + hint + "'");
        }

        private static void GfFill()
        {

            int n = 0;
            for (; n < 400; n++)
            {
                GameItem x = GameBridge.SpawnById(Popper.ItemId);
                if (x == null) { _ftBad.Add("礼花筒生成不了"); return; }
                if (!GameBridge.PutToy(x)) break;
                _ft["塞-" + n] = x;
            }
            FtNeed(n > 0 && n < 400, "没塞满：" + n);
            ProbeLog.Line("[礼物] 背包、口袋、地面塞了 " + n + " 件礼花筒");
        }

        private static void AddFestivalGiftSteps()
        {
            KeepAfterLeave = true;
            _room = "gifts";
            MCheck("gf-list", "记下店里原有的", () =>
            {
                CurrentSuite = "returnbag";
                _ft.Clear();
                _ftShop.Clear();
                foreach (GameItem it in FtAll()) if (!FtOutside(it)) _ftShop.Add(it);
                return LootGone.Has(Festival.GiftId) ? "不对：这个版本的游戏没有 gift，这一组测不了" : "对";
            });
            GfDo("bag", "原版的礼物放进背包", TillQuiet, () =>
            {
                if (!BkEmpty("gifts")) return;
                FtE.selectedBackpack = FtOwn("背包", "backpack_large", FtE.afterhourPocketSlotInvBackpack);
                RunSession.DevReloadCarried();
                FtOwn("礼物", Festival.GiftId, BkBag);
                FtNeed(Ft("礼物") != null && Ft("礼物").parentInventory != null && Ft("礼物").parentInventory.GetParentItem() == Ft("背包"), "不在背包里");
                FtNeed(!GameBridge.BackpackRefuses(Ft("礼物")), "背包说不收它");
            });
            GfDo("out", "从背包拖到地面，再拖回背包", TillQuietBoard, () =>
            {
                FtGround("礼物");
                FtNeed(FtE.afterhourInventory.childItems.Contains(Ft("礼物")), "不在地面上");
                FtInto("礼物", BkBag);
                FtOwn("小礼物", "gift_small", BkBag);
                FtOwn("带回店的", Festival.GiftId, BkBag);
            });
            GfDo("board", "目标板上还没出发：双击照原版", TillQuiet, () =>
            {
                GameItem it = Ft("礼物");
                FtNeed(it.mayActivateSlotItemFunc != null && it.mayActivateSlotItemFunc(it, it.parentInventory, null), "目标板上双击不了，原版的没还回去");
            });
            GfDo("go", "当今天是 12 月 25 日出发：箱子里有礼物", TillRoute, () =>
            {
                FestivalDay = 1225;
                FtNeed(ModSettings.FestivalContent, "模组设置里“节日内容”没勾，这一组测不了");
                FtGo(new FtTrip { Id = "gifts", Stealth = true });
                FestivalDay = 0;
                if (RunSession.DevRoute == null) return;
                int n = RunSession.DevRoute.Nodes.Where(x => x.Boxes != null).SelectMany(x => x.Boxes).Sum(b => b.Count(x => x.Id == Festival.GiftId));
                FtNeed(n >= 1 && n <= 3, "箱子里有 " + n + " 只礼物，该是 1 到 3 只");
                ProbeLog.Line("[礼物] 这一趟箱子里 " + n + " 只");
            });
            GfDo("tip", "提示框的夜行段", TillQuiet, () =>
            {
                string tip = GameBridge.DevTooltipText(Ft("礼物"));
                foreach (string k in new[] { Loc.T("nightrun.tip.festival_head"), Loc.T("nightrun.battle.cost_ap", 1), Loc.T("nightrun.tip.festival_home") }) FtNeed(tip.Contains(k), "提示框里没有“" + k + "”：" + tip);
            });
            GfDo("small", "路线图上双击小礼物：不拆，写一句", TillQuiet, () => { GfClick("小礼物"); GfKept("小礼物", Loc.T("nightrun.log.gift_home"), RunSession.DevNote); });
            GfDo("route", "路线图上双击背包里自己的礼物：拆开，不算货", TillRoute, () =>
            {
                GfOpen("礼物", "拆的一", false);
                FtNeed(Ft("拆的一") == null || RunSession.DevNote == Loc.T("nightrun.log.gift_opened", Ft("拆的一").name), "路线图提示写的是 '" + RunSession.DevNote + "'");
            });
            GfDo("hat", "圣诞帽在背包、护甲格、地面都算有", TillQuiet, () =>
            {
                foreach (GameItem x in FtAll().Where(x => x.identifier == SantaHatState.ItemId && !_ftShop.Contains(x)).ToList()) x.Destroy();
                FtNeed(!GameBridge.HasToy(SantaHatState.ItemId), "没有帽子也说有");
                FtOwn("帽子", SantaHatState.ItemId, BkBag);
                FtNeed(GameBridge.HasToy(SantaHatState.ItemId), "背包里的没认出来");
                FtGear("帽子", GearWindow.FirstArmorSlot);
                FtNeed(GameBridge.HasToy(SantaHatState.ItemId), "戴着的没认出来");
                FtGround("帽子");
                FtNeed(GameBridge.HasToy(SantaHatState.ItemId), "地上的没认出来");
                if (Ft("帽子") != null) Ft("帽子").Destroy();
            });
            GfDo("enter", "进私人的房（有箱子）", TillRoom, () =>
            {
                RouteNode at = RunSession.DevRoute == null ? null : Tonight.Order(RunSession.DevRoute).OrderBy(n => n.Core ? 1 : 0).FirstOrDefault(n => n.Layout != null && n.Layout.Private);
                if (at == null) _ftBad.Add("没有私人的房"); else FtEnter(at);
            });
            GfDo("found", "地上放两只搜到的礼物", TillRoom, () => { foreach (string k in new[] { "搜的一", "搜的二" }) FtFound(k, Festival.GiftId, null); });
            GfDo("open", "房间里双击地上那只：花 1 行动点，拆出来的算货", TillQuiet, () =>
            {
                Battle b = RunSession.Current;
                FtNeed(Ready(b), _why);
                _gfAp = b.Hero.AP;
                GfOpen("搜的一", "拆的二", true);
                FtNeed(b.Hero.AP == _gfAp - 1, "行动点 " + _gfAp + " → " + b.Hero.AP + "，该少 1");
                FtNeed(Ft("拆的二") == null || BattleView.DevLogHas(Loc.T("nightrun.log.gift_opened", Ft("拆的二").name)), "战斗记录里没写拆出什么");
            });
            GfDo("noap", "没有行动点：不拆，写原因", TillQuiet, () =>
            {
                Battle b = RunSession.Current;
                b.Player.AP = 0;
                GfClick("搜的二");
                GfKept("搜的二", WhyText.Plain("ap", 1), BattleView.DevHint);
                Ready(b);
            });
            GfDo("full", "背包、口袋、地面塞满：不拆、礼物留着、不花点；腾开以后又能拆", TillRoom, () =>
            {
                Battle b = RunSession.Current;
                FtNeed(Ready(b), _why);
                GfFill();
                _gfAp = b.Hero.AP;
                GfClick("搜的二");
                GfKept("搜的二", Loc.T("nightrun.log.gift_full"), BattleView.DevHint);
                FtNeed(b.Hero.AP == _gfAp, "没拆成却花了行动点：" + _gfAp + " → " + b.Hero.AP);
                foreach (string k in _ft.Keys.Where(k => k.StartsWith("塞-", StringComparison.Ordinal)).ToList()) { if (_ft[k] != null && !FtDead(_ft[k])) _ft[k].Destroy(); _ft.Remove(k); }
                GfOpen("搜的二", "拆的三", true);
            });
            GfDo("again", "只剩一件礼花筒的空位：同一只反复双击，头一下放不下的后面也放不下", TillQuiet, () =>
            {
                Battle b = RunSession.Current;
                int no = 0;
                for (int k = 0; k < 6; k++)
                {
                    _gfHad = FtAll();
                    GameItem it = FtOwn("反复的", Festival.GiftId, BkBag);
                    GameBridge.HookGift(it);
                    GfFill();
                    string last = "塞-" + (_ft.Keys.Count(x => x.StartsWith("塞-", StringComparison.Ordinal)) - 1);
                    _ft[last].Destroy();
                    _ft.Remove(last);
                    int first = 0;
                    for (int i = 1; i <= 15 && first == 0; i++) { FtNeed(Ready(b), _why); GfClick("反复的"); if (FtDead(it)) first = i; }
                    FtNeed(first <= 1, "第 " + (k + 1) + " 只双击到第 " + first + " 下才拆开，前面都放不下");
                    if (first == 0) no++;
                    foreach (GameItem x in FtAll().Where(x => !_gfHad.Contains(x)).ToList()) x.Destroy();
                    foreach (string x in _ft.Keys.Where(x => x.StartsWith("塞-", StringComparison.Ordinal)).ToList()) _ft.Remove(x);
                    _ft.Remove("反复的");
                }
                FtNeed(no > 0, "没有一只是一直放不下的，这一步没真查到");
                Ready(b);
            });
            GfDo("unpaid", "放小道具那一下行动点没了：扣不成就收回小道具，礼物留着", TillQuiet, () =>
            {
                Battle b = RunSession.Current;
                FtNeed(Ready(b), _why);
                GameItem it = FtOwn("没扣成的", Festival.GiftId, BkBag);
                GameBridge.HookGift(it);
                _gfHad = FtAll();
                GameInventory bag = it.parentInventory;
                var was = bag.onSlotAddItemEndFunc;
                int put = 0;
                bag.onSlotAddItemEndFunc = (x, inv, marker) => { if (was != null) was(x, inv, marker); put++; b.Hero.AP = 0; };
                try { GfClick("没扣成的"); }
                finally { bag.onSlotAddItemEndFunc = was; }
                FtNeed(put == 1, "小道具放进背包 " + put + " 次，这一步没真查到");
                FtNeed(!FtDead(it), "没扣成点，礼物却没了");
                List<GameItem> got = FtAll().Where(x => !_gfHad.Contains(x)).ToList();
                FtNeed(got.Count == 0, "没扣成点，却多出 " + string.Join("、", got.Select(x => x.identifier).ToArray()));
                foreach (GameItem x in got) x.Destroy();
                if (!FtDead(it)) it.Destroy();
                Ready(b);
            });
            GfDo("box", "搜一只放着礼物的箱子", TillQuiet, () => BkOpenBox(new BoxItem { Id = Festival.GiftId, Units = 1 }));
            FtWait("gf-wait", TillBox);
            GfDo("box-in", "还在箱子窗口里：双击不拆", TillQuiet, () =>
            {
                BkNameIn(LootWindow.DevItems(), Festival.GiftId, "箱里的");
                FtNeed(!GfClick("箱里的"), "还没拿就能双击");
                FtNeed(!FtDead(Ft("箱里的")), "箱里的礼物没了");
                BkPut("箱里的", BkBag);
            });
            GfDo("box-out", "拿进背包以后双击：拆开，算货", TillQuiet, () => { FtNeed(Ready(RunSession.Current), _why); GfOpen("箱里的", "拆的四", true); LootWindow.Close(); });
            GfDo("leave", "离开房间", TillQuiet, () => { FtDone(); FtLeaveRoom(); RunSession.DevCloseCapture(); });
            GfDo("over", "撤离，停在结算窗口", TillSummary, RunSession.DevFinish);
            GfDo("late", "结算窗口开着、还没回店：双击礼物不拆，弹一句", TillSummary, () =>
            {
                FtNeed(RunSession.StillOut && !RunSession.OnRoute, "没停在结算到回店之间");
                foreach (string k in new[] { "带回店的", "小礼物" })
                {
                    Toast.DevClear();
                    _gfHad = FtAll();
                    GfClick(k);
                    FtNeed(!FtDead(Ft(k)), k + " 没了，该留着");
                    List<GameItem> got = FtAll().Where(x => !_gfHad.Contains(x)).ToList();
                    FtNeed(got.Count == 0, k + " 拆出了 " + string.Join("、", got.Select(x => x.identifier).ToArray()));
                    FtNeed(Toast.DevSaw(Loc.T("nightrun.log.gift_home")), k + " 没弹提示，弹过的：" + Toast.DevRecentText);
                }
            });
            FtBack("gf");
            GfDo("shop", "回到店里双击自己带出去的那只：出原版的东西", TillHome, () =>
            {
                _gfHad = FtAll();
                FtNeed(_gfHad.Contains(Ft("带回店的")), "礼物没跟着回店");
                FtNeed(GfClick("带回店的"), "店里双击不了");
                FtNeed(FtDead(Ft("带回店的")), "原版没拆掉它");
                List<GameItem> got = FtAll().Where(x => !_gfHad.Contains(x)).ToList();
                FtNeed(got.Count > 0, "原版没给东西");
                ProbeLog.Line("[礼物] 店里照原版拆出 " + string.Join("、", got.Select(x => x.identifier).ToArray()));
            });
            FtCheck("gf-end", "收拾", TillCleaned, () =>
            {
                FestivalDay = 0;
                FtClean();
                CurrentSuite = "gifts";
                TargetBoard.DevTonight.Clear();
                TakePerks();
            });
            AddFestivalGiftShots();
        }




        private static void GfAfter(string slug, Action add)
        {
            int from = _steps.Count;
            add();
            List<Step> made = _steps.GetRange(from, _steps.Count - from);
            _steps.RemoveRange(from, made.Count);
            int at = _steps.FindLastIndex(x => x.Slug == slug);
            if (at < 0) { ProbeLog.Line("!! [礼物] 没有叫 " + slug + " 的步骤，这几步接在最后"); at = _steps.Count - 1; }
            _steps.InsertRange(at + 1, made);
        }


        private static string GfRun(Func<string> look)
        {
            _ftBad.Clear();
            string saw = "";
            try { saw = look(); } catch (Exception e) { _ftBad.Add("出错 " + e); }
            return (_ftBad.Count == 0 ? "对" : "不对：" + string.Join("；", _ftBad.ToArray())) + "（看到：" + saw + "）";
        }

        private static void GfSaw(string slug, string name, Func<string> look) { MCheck("gf-saw-" + slug, name, () => GfRun(look)); }


        private static void GfShot(string slug, string name, string look, Func<string> stage, Action after = null, Func<string> seen = null)
        {
            string said = "";
            _steps.Add(new Step
            {
                Slug = "gf-shot-" + slug, Name = name, Look = look,
                Stage = () => { said = GfRun(stage); return true; },
                Check = () =>
                {
                    string now = seen == null ? null : GfRun(seen);
                    if (after != null) ProbeLog.Try("巡检：截完收拾", after);
                    if (now == null) return said;
                    bool ok = said.StartsWith("对", StringComparison.Ordinal) && now.StartsWith("对", StringComparison.Ordinal);
                    return (ok ? "对" : "不对") + "：摆的时候" + said + "；截图时" + now;
                }
            });
        }


        private static string GfWhere(GameItem it)
        {
            if (it == null || FtDead(it)) return "没了";
            switch (DevSpots.WhereSlot(it))
            {
                case 2: return "护甲格";
                case 3: return "背包";
                case 4: return "口袋一";
                case 5: return "口袋二";
                case 6: return "地面";
                default: return "别处";
            }
        }

        private static string GfToy(string key)
        {
            GameItem it = Ft(key);
            if (it == null || FtDead(it)) { _ftBad.Add("没有拆出来的那件"); return "没有"; }
            return it.name + "（" + it.identifier + "），在" + GfWhere(it) + "，" + (RunSession.DevIsLoot(it) ? "算这一趟的货" : "算自己的");
        }

        private static string GfBoard()
        {
            Battle b = RunSession.Current;
            return b == null ? "不在房间里" : "行动点 " + b.Hero.AP;
        }


        private static int GfScrollFestival()
        {
            string[] names = { Loc.T("nightrun.modcfg.festival"), Loc.T("nightrun.modcfg.festival_any") };
            List<TMPro.TextMeshProUGUI> found = UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>().Where(t => t.text != null && names.Any(n => t.text.Contains(n))).ToList();
            UnityEngine.UI.ScrollRect sr = found.Count == 0 ? null : found[0].GetComponentInParent<UnityEngine.UI.ScrollRect>();
            if (sr != null && sr.content != null)
            {
                UnityEngine.Canvas.ForceUpdateCanvases();
                UnityEngine.RectTransform view = sr.viewport != null ? sr.viewport : (UnityEngine.RectTransform)sr.transform;
                float top = sr.content.rect.yMax - sr.content.InverseTransformPoint(found[0].rectTransform.position).y;
                float span = sr.content.rect.height - view.rect.height;
                if (span > 0f) sr.verticalNormalizedPosition = 1f - UnityEngine.Mathf.Clamp01((top - view.rect.height / 2f) / span);
            }
            return names.Count(n => found.Any(t => t.text.Contains(n)));
        }


        private static bool GfOnScreen(UnityEngine.RectTransform rt, UnityEngine.Transform top = null)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy || rt.GetComponentsInParent<UnityEngine.CanvasGroup>().Any(g => g.alpha < 0.05f)) return false;
            UnityEngine.Canvas canvas = rt.GetComponentInParent<UnityEngine.Canvas>();
            if (canvas == null) return false;
            UnityEngine.Camera cam = canvas.rootCanvas.renderMode == UnityEngine.RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            var world = new UnityEngine.Vector3[4];
            rt.GetWorldCorners(world);
            UnityEngine.Vector2[] at = world.Select(c => UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, c)).ToArray();
            if (at.Any(c => c.x < -1f || c.y < -1f || c.x > UnityEngine.Screen.width + 1f || c.y > UnityEngine.Screen.height + 1f)) return false;
            if (top == null) return true;
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = (at[0] + at[2]) / 2f };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hits);
            return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(top);
        }


        private static string GfTipShown()
        {
            PixelWindow w = OverlayHandler.current == null ? null : OverlayHandler.current.GetTooltipWindow();
            if (w == null || !w.IsVisible() || !GfOnScreen(w.rectTransform)) return "";
            return GfBare(string.Concat(w.rectTransform.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray()));
        }

        private static string GfBare(string text)
        {
            return System.Text.RegularExpressions.Regex.Replace(text ?? "", @"<[^>]*>|\s", "");
        }


        private static int GfFestivalSeen(CustomUIWindow win)
        {
            if (win == null || win.root == null) return 0;
            string[] names = { Loc.T("nightrun.modcfg.festival"), Loc.T("nightrun.modcfg.festival_any") };
            var texts = win.root.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Where(t => t.text != null).ToList();
            return names.Count(n => texts.Any(t =>
            {
                if (!t.text.Contains(n) || !GfOnScreen(t.rectTransform, win.root.transform)) return false;
                UnityEngine.UI.ScrollRect sr = t.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                if (sr == null) return true;
                UnityEngine.RectTransform view = sr.viewport != null ? sr.viewport : (UnityEngine.RectTransform)sr.transform;
                return view.rect.Contains((UnityEngine.Vector2)view.InverseTransformPoint(t.rectTransform.TransformPoint(t.rectTransform.rect.center)));
            }));
        }

        private static void AddFestivalGiftShots()
        {
            GfAfter("gf-go", () => GfSaw("go", "箱子里有几只礼物", () =>
                RunSession.DevRoute == null ? "没出发" : "这一趟箱子里 " + RunSession.DevRoute.Nodes.Where(x => x.Boxes != null).SelectMany(x => x.Boxes).Sum(b => b.Count(x => x.Id == Festival.GiftId)) + " 只礼物"));
            GfAfter("gf-route", () => GfSaw("route", "路线图上拆出哪一件", () => GfToy("拆的一")));
            GfAfter("gf-found", () =>
            {


                var drawn = new Till
                {
                    What = "背包里那只礼物画出来",
                    Ok = () =>
                    {
                        GameItemElement g = Ft("指的") as GameItemElement;
                        return TillRoom.Ok() && g != null && GearWindow.DevShown && GfOnScreen(g.rectTransform);
                    }
                };
                FtCheck("gf-tip-bag", "开背包窗口，背包里放一只礼物", drawn, () =>
                {
                    string tog;
                    if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                    FtOwn("指的", Festival.GiftId, BkBag);
                });
                GfShot("tip", "房间里指着背包里那只礼物：原版提示框带夜行那一段",
                    "背包窗口开着，原版提示框里有“[夜行]”一段：拆开得到一件节日道具、1 行动点、也可以带回店里拆开；字不出框、不压字", () =>
                    {
                        GameItem it = Ft("指的");
                        GameItemElement el = it as GameItemElement;
                        if (el == null || OverlayHandler.current == null) { _ftBad.Add("弹不出提示框"); return "没弹"; }
                        ItemTooltipHandler h = ItemTooltipHandler.current;
                        if (h != null) h.Disable();
                        UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
                        UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
                        OverlayHandler.current.ShowTooltip(at, tr, el.GetTooltip(), 60);
                        _prTipItem = it;
                        _prTipKeep = true;
                        _prTipHidden = 0;
                        if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
                        F21Keep(_token, at, tr, el);
                        return "礼物在" + GfWhere(it) + "，" + GfBoard();
                    }, () =>
                    {
                        F21TipOff();
                        if (Ft("指的") != null && !FtDead(Ft("指的"))) Ft("指的").Destroy();
                        _ft.Remove("指的");
                    }, () =>
                    {
                        GameItemElement el = Ft("指的") as GameItemElement;
                        bool seen = el != null && GearWindow.DevShown && GfOnScreen(el.rectTransform);
                        string tip = GfTipShown(), head = GfBare(Loc.T("nightrun.tip.festival_head"));
                        FtNeed(seen, "背包窗口里看不见那只礼物");
                        FtNeed(tip.Length > 0, "提示框没开着");
                        FtNeed(tip.Contains(head), "开着的提示框里没有“" + head + "”：" + tip);
                        return "礼物" + (seen ? "看得见" : "看不见") + "，提示框" + (tip.Length > 0 ? "开着" : "没开");
                    });
            });
            GfAfter("gf-open", () => GfShot("open", "刚拆开：小道具在身上或地上，右侧记录写拆出什么",
                "地面或背包里看得到拆出来的那件，右侧记录有一句“拆开礼物，得到某某。”，那只礼物不见了", () =>
                {
                    string toy = GfToy("拆的二");
                    GameItem it = Ft("拆的二");
                    string line = it == null ? "" : Loc.T("nightrun.log.gift_opened", it.name);
                    FtNeed(it != null && BattleView.DevLogHas(line), "记录里没有拆出什么那一句");
                    return "拆出 " + toy + "；拆之后" + GfBoard() + "（拆之前的数在提示框那一步）；记录“" + line + "”";
                }));
            GfAfter("gf-noap", () =>
            {
                GfShot("full", "背包、口袋、地面塞满时双击礼物：不拆、礼物留着、不花点",
                    "背包、口袋、地面全是礼花筒；提示行写“空间不足，无法拆开。”；地上那只礼物还在", () =>
                    {
                        Battle b = RunSession.Current;
                        FtNeed(Ready(b), _why);
                        GfFill();
                        int ap = b.Hero.AP;
                        GfClick("搜的二");
                        GfKept("搜的二", Loc.T("nightrun.log.gift_full"), BattleView.DevHint);
                        FtNeed(b.Hero.AP == ap, "没拆成却花了行动点");
                        return "塞了 " + _ft.Keys.Count(k => k.StartsWith("塞-", StringComparison.Ordinal)) + " 件；行动点 " + ap + " → " + b.Hero.AP + "；提示行“" + BattleView.DevHint + "”；礼物在" + GfWhere(Ft("搜的二"));
                    });

                FtCheck("gf-unfill", "删掉刚才塞的", TillRoom, () =>
                {
                    foreach (string k in _ft.Keys.Where(k => k.StartsWith("塞-", StringComparison.Ordinal)).ToList()) { if (_ft[k] != null && !FtDead(_ft[k])) _ft[k].Destroy(); _ft.Remove(k); }
                });
            });
            GfAfter("gf-full", () => GfSaw("full", "腾开以后拆出哪一件", () => GfToy("拆的三") + "；" + GfBoard()));
            GfAfter("gf-wait", () => GfShot("box", "箱子缴获窗口里有礼物", "箱子窗口里看得到那只原版礼物，占 3×3 格，图没缺", () =>
            {
                int n = LootWindow.DevItems().Count(x => x.identifier == Festival.GiftId);
                FtNeed(LootWindow.IsOpen && n == 1, "箱子窗口里 " + n + " 只礼物");
                return "箱子窗口里 " + n + " 只礼物";
            }));
            GfAfter("gf-box-out", () => GfSaw("box-out", "从箱子里拿的那只拆出哪一件", () => GfToy("拆的四")));

            CustomUIWindow cfgWin = null;
            GfAfter("gf-shop", () =>
            {
                GfSaw("shop", "店里双击出了什么", () =>
                {
                    List<GameItem> got = _gfHad == null ? new List<GameItem>() : FtAll().Where(x => !_gfHad.Contains(x)).ToList();
                    FtNeed(got.Count > 0, "原版没给东西");
                    return "店里双击出了 " + got.Count + " 件：" + string.Join("、", got.Select(x => x.name + "（" + x.identifier + "）").ToArray());
                });
                GfShot("settings", "模组设置里“节日内容”两项",
                    "长夜的设置窗口里看得到“节日内容”（勾着）和“节日内容不看日期”（没勾），字不出框、不压字", () =>
                    {
                        LoadedMod me = ModLoader.Mods == null ? null : ModLoader.Mods.FirstOrDefault(m => m != null && m.Manifest != null && m.Manifest.ID == NightRunMod.Id);
                        cfgWin = me == null ? null : ModConfigWindow.Open(me);
                        if (cfgWin == null) { _ftBad.Add("设置窗口建不出来"); return "没开"; }

                        cfgWin.root.transform.SetParent(CustomUIManager.Instance.GetLayerRoot(CustomUIManager.LAYER_OVERLAY), false);
                        cfgWin.Center();
                        cfgWin.BringToFront();

                        ModHelper.Delay(NightRunMod.Id, 0.1f, () => GfScrollFestival());
                        return "节日内容 " + (ModSettings.FestivalContent ? "勾" : "没勾") + "，不看日期 " + (ModSettings.FestivalAnyDate ? "勾" : "没勾");
                    }, () => { if (cfgWin != null) cfgWin.Close(); cfgWin = null; }, () =>
                    {
                        int n = GfFestivalSeen(cfgWin);
                        FtNeed(cfgWin != null && cfgWin.IsVisible, "设置窗口没开着");
                        FtNeed(n == 2, "看得见的范围里只有 " + n + " 项");
                        return "看得见 " + n + " 项";
                    });
            });
        }
    }
}
#endif
