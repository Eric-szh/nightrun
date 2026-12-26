#if !NR_RELEASE

using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private const string RtPack = "鼠群", RtSecond = "鼠群二", RtBag = "背包-自己的大背包";
        private const string RtRelease = "nightrun:rat_release", RtRecall = "nightrun:rat_recall", RtScatter = "nightrun:rat_scatter", RtBite = "nightrun:rat_bite", RtPin = "nightrun:rat_pin";


        private static readonly string[] RtKeys = { "鼠-甲", "鼠-乙", "鼠-丙", "鼠-丁", "鼠-戊", "鼠-己", "鼠-死的", "鼠-太小" };
        private static readonly float[,] RtSpec = { { 400, 100 }, { 800, 90 }, { 200, 100 }, { 300, 80 }, { 600, 60 }, { 350, 40 }, { 450, 100 }, { 150, 100 } };
        private static readonly int[] RtFull = { 20, 36, 10, 12, 19, 7 };


        private static readonly Dictionary<string, string> _rtWant = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _rtIn = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> _rtSpot = new Dictionary<string, string>();
        private static GameItem _rtSaved;
        private static string _rtSign;



        private static string RtState(bool dead, float grams, float health) { return (dead ? "死 " : "活 ") + grams.ToString("0") + "g 血" + health.ToString("0.##"); }

        private static string RtOne(GameItem r)
        {

            if (HusbandryHelper.IsAnimalDead(r) && r.spritePath != HusbandryHelper.GetAnimalSprite(r)) _ftBad.Add("死老鼠的图没换：" + r.spritePath);
            return RtState(HusbandryHelper.IsAnimalDead(r), RpNum(r, HusbandryHelper.ANIMAL_WEIGHT_TAG), RpNum(r, HusbandryHelper.ANIMAL_HEALTH_TAG));
        }

        private static List<GameItem> RtAllRats() { return FtAll().Where(x => RatPackItem.IsRat(x) && !_ftShop.Contains(x)).ToList(); }

        private static void RtCount(int want)
        {
            int n = RtAllRats().Sum(x => Math.Max(1, x.unitCount));
            FtNeed(n == want, "老鼠该有 " + want + " 只，数出 " + n);
        }


        private static void RtRats()
        {
            foreach (KeyValuePair<string, string> kv in _rtWant)
            {
                GameItem r = Ft(kv.Key);
                if (r == null || FtDead(r)) { _ftBad.Add(kv.Key + " 没了"); continue; }
                FtNeed(RatPackItem.PackOf(r) == Ft(_rtIn[kv.Key]), kv.Key + " 不在" + _rtIn[kv.Key] + "里");
                FtNeed(RtOne(r) == kv.Value, kv.Key + " 是'" + RtOne(r) + "'，该是'" + kv.Value + "'");
            }
            RtCount(_rtWant.Count);
        }

        private static void RtNowDead(string key) { int i = Array.IndexOf(RtKeys, key); _rtWant[key] = RtState(true, RtSpec[i, 0], 0); }
        private static void RtNowHealth(string key, float health) { int i = Array.IndexOf(RtKeys, key); _rtWant[key] = RtState(false, RtSpec[i, 0], health); }

        private static string RtWhere(GameItem it)
        {
            return (it.parentInventory != null && it.parentInventory.GetParentItem() == Ft(RtBag) ? "背包 " : "别处 ") + it.modifiedShape.minX + "," + it.modifiedShape.minY;
        }

        private static void RtStill(string key) { FtNeed(RtWhere(Ft(key)) == _rtSpot[key], key + " 原来在 " + _rtSpot[key] + "，现在 " + RtWhere(Ft(key))); }


        private static void RtLocked(string key)
        {
            AgLocked(key);
            AgDim(key, true);
            RtStill(key);
            GameItem pack = Ft(key);
            foreach (GameItem r in RatPackRats.Rats(pack)) FtNeed(!r.MayRemove(), key + " 里的老鼠问能不能拿走，说能");
            GameItem food = FtOwn("放-猫条", "cat_bar", null);
            foreach (GameInventory inv in GraphUtils.FindAllChildrenType<GameInventory>(pack.contentWindow))
                FtNeed(inv.mayInventoryAddItemFunc != null && !inv.mayInventoryAddItemFunc(food, inv), key + " 锁着还收猫条");
            if (food != null) food.Destroy();
            _ft.Remove("放-猫条");
            FtNeed(!Ft(RtBag).MayRemove(), "装着它的背包问能不能拿走，说能");
        }

        private static void RtFree(string key)
        {
            AgAt(key, PackAt.Slot);
            AgDim(key, false);
            RtStill(key);
            FtNeed(Ft(key).MayRemove(), key + " 收回来了还锁着");
        }


        private static void RtUnit(string key, int rats, int hp, int max)
        {
            Unit u = AgUnit(RunSession.Current, key);
            if (u == null) { _ftBad.Add(key + " 不在场上"); return; }
            FtNeed(u.Hp == hp && u.MaxHp == max, "生命 " + u.Hp + "/" + u.MaxHp + "，该是 " + hp + "/" + max);
            string tag = BattleView.DevAllyTag(u);
            FtNeed(tag == Loc.T("nightrun.ratpack.left", rats), "头顶写'" + tag + "'，该是 " + rats + " 只");
            AgAt(key, PackAt.Field);
        }

        private static void RtTipHas(string what)
        {
            string said = Plain(BattleView.DevHoverInfo);
            FtNeed(said.Contains(Plain(what)), "说明框里没有'" + what + "'：" + said.Replace("\n", " / "));
        }

        private static void RtNoFriend() { FtNeed(!RunSession.Current.Units.Any(u => AllyRules.IsFriend(u) && !u.Escaped), "场上多出一个友方"); }

        private static void RtAsks(bool left)
        {
            string said = RunSession.DevLastConfirm;
            bool wrote = said.Contains(Loc.T("nightrun.run.left_warning")) && said.Contains(Ft(RtPack).name);
            FtNeed(wrote == left, "确认框" + (left ? "没写会丢鼠群" : "不该写会丢") + "：" + said.Replace("\n", " / "));
        }



        private static void RtIn1(string p, string slug, string name, Action act) { FtCheck(p + "-" + slug, name, TillQuiet, act); }


        private static void RtShot(string p, string slug, string name, string look, Action act)
        {
            string result = "对";
            _steps.Add(new Step
            {
                Slug = p + "-" + slug, Name = name, Look = look,
                Stage = () =>
                {
                    _ftBad.Clear();
                    try { act(); } catch (Exception e) { _ftBad.Add("出错 " + e); }
                    result = _ftBad.Count == 0 ? "对" : "不对：" + string.Join("；", _ftBad.ToArray());
                    return true;
                },
                Check = () => result
            });
        }

        private static GameItem RtMakePack(string key)
        {
            GameItem pack = GameBridge.SpawnById(RatPackItem.Id);
            if (pack == null) { _ftBad.Add("造不出鼠群"); return null; }
            _ft[key] = pack;
            return pack;
        }

        private static void RtRat(string key, string packKey, float grams, float health, bool dead = false)
        {
            GameItem r = PreBuiltItemHelper.CreateRat(HusbandryHelper.MALE, 5, true);
            RpSet(r, HusbandryHelper.ANIMAL_WEIGHT_TAG, grams);
            RpSet(r, HusbandryHelper.ANIMAL_HEALTH_TAG, health);
            _ft[key] = r;
            GraphUtils.TryAcceptAll(Ft(packKey), r, -1);
            FtNeed(RatPackItem.PackOf(r) == null, key + " 夜行途中还放得进" + packKey);
            RatPackItem.Belongs(r, Ft(packKey));
            GraphUtils.TryAcceptAll(Ft(packKey), r, -1);
            FtNeed(RatPackItem.PackOf(r) == Ft(packKey), key + " 放不进" + packKey);
            if (dead) HusbandryHelper.OnAnimalDead(r, false);
            _rtWant[key] = RtOne(r);
            _rtIn[key] = packKey;
        }

        private static void RtIntoBag(string key)
        {
            FtInto(key, Ft(RtBag));
            FtNeed(Ft(key).uniqueId != 0, key + " 没有编号");
            _rtSpot[key] = RtWhere(Ft(key));
        }

        private static void RtForget() { _rtWant.Clear(); _rtIn.Clear(); _rtSpot.Clear(); }


        private static void RtBring(int n)
        {
            RtForget();
            if (RtMakePack(RtPack) == null) return;
            for (int i = 0; i < n; i++) RtRat(RtKeys[i], RtPack, RtSpec[i, 0], RtSpec[i, 1], RtKeys[i] == "鼠-死的");
            RtIntoBag(RtPack);
        }

        private static void RtStart(string p, Action bring, bool insured = false)
        {
            RsStart(p, RsRat, null, "挨着的两间普通房", r => RsTwoRooms(r) && (_rsExit = 0) == 0, insured);
            FtCheck(p + "-bring", "鼠群放进背包", TillRoute, bring);
        }

        private static bool RtPress(string id)
        {
            BattleView.DevRedraw();
            if (BattleView.DevActPress(id)) return true;
            _ftBad.Add("没有按钮 " + id);
            return false;
        }


        private static void RtPick(int rats)
        {
            string want = Loc.T("nightrun.ratpack.left", rats);
            if (!BattleView.DevMenuOpen && !RtPress(RtRelease)) return;
            if (!BattleView.DevMenuOpen) return;
            string row = BattleView.DevMenuLabels().Split('、').FirstOrDefault(x => x.Contains(want));
            FtNeed(row != null && BattleView.DevMenuPick(row), "小菜单里没有'" + want + "'那一群：" + BattleView.DevMenuLabels());
        }


        private static void RtPlaceAt(string key)
        {
            Battle b = RunSession.Current;
            Pos? at = AllyRules.Nearest(b, b.Player.Pos);
            if (at == null) { _ftBad.Add("旁边没有空格"); return; }
            _agAt = at.Value;
            BattleView.DevClick(_agAt.X, _agAt.Y, false);
            BattleView.DevClick(_agAt.X, _agAt.Y, false);
            BattleView.DevSettle();
            Unit u = AgUnit(b, key);
            FtNeed(u != null && u.Pos == _agAt && b.Grid.Adjacent(b.Hero.Pos, u.Pos), key + " 没站到主角旁边 " + _agAt.X + "," + _agAt.Y);
            FtNeed(b.Hero.AP == b.Cfg.ActionPoints - 1, "放出花了 " + (b.Cfg.ActionPoints - b.Hero.AP) + " 点，该是 1");
        }

        private static void RtOut(string key)
        {
            FtNeed(Ready(RunSession.Current), _why);
            if (RtPress(RtRelease)) RtPlaceAt(key);
        }

        private static void RtBack(string key)
        {
            Battle b = RunSession.Current;
            FtNeed(Ready(b), _why);
            Unit u = AgUnit(b, key);
            if (u == null) { _ftBad.Add(key + " 不在场上，收不了"); return; }
            if (!RtPress(RtRecall)) return;
            BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
            BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
            BattleView.DevSettle();
            FtNeed(b.Hero.AP == b.Cfg.ActionPoints - 1, "收回花了 " + (b.Cfg.ActionPoints - b.Hero.AP) + " 点，该是 1");
        }


        private static void RtHurt(string key, int n)
        {
            Unit u = AgUnit(RunSession.Current, key);
            if (u == null) { _ftBad.Add(key + " 不在场上，扣不了血"); return; }
            RunSession.Current.DevLoseHp(u, n);
            BattleView.DevPump();
            BattleView.DevSettle();
            BattleView.DevRedraw();
        }

        private static void RtEndTurn()
        {
            Battle b = RunSession.Current;
            RsCalm(b);
            FtNeed(Ready(b), _why);
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
        }


        private static void RtMove(Battle b, string key, bool follow)
        {
            Unit u = AgUnit(b, key);
            if (u == null) { _ftBad.Add(key + " 不在场上，挪不了"); return; }
            Pos? best = null;
            int got = 0;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos c = b.Grid.At(i);
                if (c == b.Entry || !AllyRules.CanPlace(b, c)) continue;
                int d = b.Grid.RangeCells(b.Entry, c);
                if (follow ? d > 4 : d < 5) continue;
                if (best == null || (follow ? d > got : d < got)) { best = c; got = d; }
            }
            if (best == null) { _ftBad.Add("没有合适的格子"); return; }
            FtNeed(got == (follow ? 4 : 5), "只挑到离门口 " + got + " 格的");
            u.Pos = best.Value;
            _agAt = best.Value;
            BattleView.DevRedraw();
        }

        private static void RtToExit(string p)
        {
            FtCheck(p + "-toexit", "站到撤离点前那间", TillRoute, () => { if (_rsR != null) FtNeed(RunSession.DevSetHere(_rsR.Exits[_rsExit].Room), "站不过去"); });
            FtCheck(p + "-press", "点撤离，看确认框", TillConfirm, () => FtNeed(RunSession.DevPressLeaveButton(Loc.T("nightrun.run.leave_extract")), "点不动，现在是 " + RunSession.DevLeaveButtons()));
        }

        private static void RtExit(string p, bool left)
        {
            RtToExit(p);
            FtCheck(p + "-ask", "确认框写没写会丢鼠群", 0f, () => RtAsks(left));
            FtConfirm(p);
        }


        private static void RtSettled(string p, int rats, bool lost, Action home)
        {
            FtCheck(p + "-count", "结算窗口：数老鼠", 0f, () =>
            {
                FtNeed(SummaryView.IsOpen, "没走到结算窗口");
                RtCount(rats);
                FtNeed(SummaryView.DevTexts.Contains(Loc.T("nightrun.run.sum_left")) == lost, "结算窗口" + (lost ? "没写" : "不该写") + "丢了哪几样：" + SummaryView.DevTexts);
                AmResetSwitches();
            });
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-end", "回店再数一遍，清掉这一趟的", TillQuiet, () =>
            {
                FtNeed(!RunSession.Active && EmporiumEntry.Instance != null, "没回到店里");
                RtCount(rats);
                home();
                FtClean();
            });
            _rsNeedOut = true;
        }


        private static void RtHomeKept(params string[] packs)
        {
            foreach (string key in packs)
            {
                GameItem it = Ft(key);
                FtNeed(!FtDead(it) && it.parentInventory != null && it.MayRemove(), key + " 回店后没了或还锁着");
            }
            RtRats();
        }



        private static void AddRatPackTripSteps()
        {
            AgBegin();
            _room = "ratpack";
            RtLootTrip();
            RtKeepTrip();
            RtFewTrip();
            RtLeftTrip();
            RtDownTrips();
            RtTwoTrip();
            RtPinTrip();
            RtGivenTrip();
            RtSaveTrip();
        }


        private static void RtLootTrip()
        {
            const string p = "rt-loot", key = "搜到的小老鼠";
            string sign = null;
            Func<GameItem, string> say = r => RpAge(r) + " 天 " + r.GetTagReadonly(HusbandryHelper.ANIMAL_SEXE_TAG).GetString() + " " + RpNum(r, HusbandryHelper.ANIMAL_WEIGHT_TAG).ToString("0") + "g "
                + string.Join(" ", AnimalSpecies.Rat.geneticTraitIDs.ToArray().Select(g => RpNum(r, g).ToString("0.###")).ToArray());

            RtStart(p, RtForget);
            RsWalk(p, "a", "第一间", () => _rsA);
            FtCheck(p + "-box", "搜箱子，里面是一只小老鼠", TillQuiet, () => FtOpenBox(new[] { LiveRat.Id }));
            FtWait(p + "-boxwait", TillBox);
            RtShot(p, "found", "箱子里搜出小老鼠", "箱子窗口里有一只活老鼠，图和原版小老鼠一样，没出格", () =>
            {
                GameItem r = LootWindow.IsOpen ? LootWindow.DevItems().FirstOrDefault(RatPackItem.IsLiveRat) : null;
                if (r == null) { _ftBad.Add("箱子里没有活老鼠"); return; }
                _ft[key] = r;
                sign = say(r);
                ProbeLog.Line("[巡检·活老鼠] " + sign);
                FtNeed(RpAge(r) >= 1 && RpAge(r) <= 3, "年纪 " + RpAge(r) + " 天");
                foreach (string gene in AnimalSpecies.Rat.geneticTraitIDs)
                {
                    float basis = AnimalSpecies.Rat.geneticBaseValues[gene];

                    float top = gene == HusbandryHelper.ANIMAL_HUNGER_RATE_TAG ? basis : basis * 1.5f;
                    foreach (string tag in new[] { gene + "_ALLELE_A", gene + "_ALLELE_B", gene })
                        FtNeed(RpNum(r, tag) >= basis - 0.001f && RpNum(r, tag) <= top + 0.001f, tag + " 是 " + RpNum(r, tag) + "，平均值 " + basis);
                }
                GameItem again = RunSession.DevRatAgain(1), second = RunSession.DevRatAgain(2);
                FtNeed(say(again) == sign, "读档重来不是同一只：" + sign + " / " + say(again));
                FtNeed(say(second) != sign, "同一只箱子里第二只和第一只一模一样：" + sign);
                again.Destroy();
                second.Destroy();
            });
            FtCheck(p + "-take", "拿走，装进背包（留在地面上的回店会丢）", TillQuiet, () =>
            {
                LootWindow.DevTakeAll();
                LootWindow.Close();
                GameItem r = Ft(key);
                if (r == null || FtDead(r)) { _ftBad.Add("老鼠没拿到手"); return; }
                FtInto(key, Ft(RtBag));
                FtNeed(r.parentInventory != null && r.parentInventory.GetParentItem() == Ft(RtBag), "老鼠没装进背包");
            });
            RsLeave(p, "out", "离开这间", false, b => { });
            RtExit(p, false);
            FtBack(p);
            WaitStep(p + "-settle", "等回店去向账写完", TillLedger);
            FtCheck(p + "-home", "回店：老鼠还在、活着", TillQuiet, () =>
            {
                FtNeed(!RunSession.Active, "没回到店里");
                GameItem r = Ft(key);
                if (r == null || FtDead(r) || r.parentInventory == null) { _ftBad.Add("老鼠没带回来"); return; }
                FtNeed(RatPackItem.IsLiveRat(r), "回店是死的");
                FtNeed(say(r) == sign, "回店变了：" + sign + " / " + say(r));
                r.Destroy();
                FtClean();
            });
            _rsNeedOut = true;
        }


        private static void RtKeepTrip()
        {
            const string p = "rt-keep";
            RtStart(p, () => { RtBring(RtKeys.Length); RtRats(); });
            RsWalk(p, "a", "第一间", () => _rsA);
            RtShot(p, "bag", "进房后：背包窗口和按钮", "背包窗口里有鼠群那件（不暗）；底栏主角的技能框里有'放出鼠群'按钮，没有'收回鼠群'；没压住没出界", () =>
            {
                Battle b = RunSession.Current;
                List<ActDef> l = ActRules.Buttons(b, b.Hero);
                FtNeed(l.Any(d => d.Id == RtRelease), "没有放出鼠群的按钮");
                FtNeed(!l.Any(d => d.Id == RtRecall), "还没放过就有收回鼠群的按钮");
                RtFree(RtPack);
                AgBag();
            });
            Pk(p + "-fold", "背包收回去", AgBag, TillQuiet);
            RtIn1(p, "out", "放出来：6 只、104 点，背包那格锁着", () =>
            {
                RtOut(RtPack);
                RtUnit(RtPack, 6, 104, 104);
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u != null) FtNeed(u.AP == 3 && BattleView.DevAllyPicture(u) == "nr_ratpack_m", "行动点 " + u.AP + "，图 " + BattleView.DevAllyPicture(u));
                RtLocked(RtPack);
                RtRats();
            });
            RtShot(p, "bagout", "放出去以后打开背包", "背包里鼠群那件画暗，别的照常亮", () => AgBag());
            Pk(p + "-foldout", "背包收回去", AgBag, TillQuiet);
            RtShot(p, "field", "放出来站在主角旁边", "鼠群站在主角挨着的一格，头顶血条下写'剩余 6 只'，不叠字；背包里鼠群那件画暗", () => RtUnit(RtPack, 6, 104, 104));
            RtShot(p, "tip", "指着鼠群的说明框", "名字、生命 104/104、撕咬那行、缠住 2 回合、六行'1 只：生命 x/x'；没出界、没盖住鼠群", () =>
            {
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u == null) { _ftBad.Add("鼠群不在场上"); return; }
                BattleView.DevHover(u.Pos.X, u.Pos.Y);
                RtTipHas(Loc.T("nightrun.ratpack.tip_bite", 17, 80, 13));
                RtTipHas(Loc.T("nightrun.ratpack.tip_hold", 2));
                foreach (int n in RtFull) RtTipHas(Loc.T("nightrun.ratpack.tip_hp", 1, n, n));
            });
            RtShot(p, "select", "选中鼠群的底栏和按钮", "框在鼠群脚下，底栏是移动、'缠住'、'撕咬'、'散开'，主角的攻击按钮没了；左下小队栏两格", () =>
            {
                Battle b = RunSession.Current;
                Unit u = AgUnit(b, RtPack);
                if (u == null) { _ftBad.Add("鼠群不在场上"); return; }
                BattleView.DevHover(0, 0);
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                FtNeed(b.Player == u, "没换过去");
                string ids = string.Join(",", ActRules.Buttons(b, u).Select(d => d.Id).ToArray());
                FtNeed(ids == RtPin + "," + RtBite + "," + RtScatter, "他的按钮是 " + ids);
            });
            RtIn1(p, "tips", "身边没有敌人：'缠住'、'撕咬'暗着，写名字、花费、说明，原因另起一行、写明要相邻", () =>
            {
                int dark;
                string bad = BattleView.DevTipsBad(out dark);
                FtNeed(BattleView.DevActTip(RtBite).Contains(Loc.T("nightrun.squad.act_none_near")), "撕咬没写要相邻：" + BattleView.DevActTip(RtBite));
                FtNeed(bad == "" && dark >= 2, "暗着 " + dark + " 个，没写全：" + bad);
            });
            RtShot(p, "tipshot", "鼠标停在暗着的'撕咬'上", "底栏讲解两行：第一行'撕咬（1 行动点，相邻）'接说明，第二行提示色写相邻的格子没有可选目标；字没出框、没压按钮", () => BattleView.DevHoverAct(RtBite));
            RtShot(p, "spread", "散开的样子", "鼠群换成散开的图，和聚着的看得出区别；行动点条少一段", () =>
            {
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u == null) { _ftBad.Add("鼠群不在场上"); return; }
                if (!RtPress(RtScatter)) return;
                BattleView.DevSettle();
                BattleView.DevRedraw();
                FtNeed(BattleView.DevAllyPicture(u) == "nr_ratpack_spread" && u.AP == 2, "图 " + BattleView.DevAllyPicture(u) + "，行动点 " + u.AP);
            });
            RtIn1(p, "hurt", "打死一只、伤一只", () =>
            {
                Battle b = RunSession.Current;
                BattleView.DevClick(b.Hero.Pos.X, b.Hero.Pos.Y, false);
                FtNeed(b.Player == b.Hero, "没换回主角");
                RtHurt(RtPack, 9999);
                RtUnit(RtPack, 5, 94, 104);
                RtHurt(RtPack, 5);
                RtUnit(RtPack, 5, 89, 104);
            });
            RtIn1(p, "back", "收回：背包里那两只变死、变伤", () =>
            {
                RtBack(RtPack);
                RtFree(RtPack);
                RtNoFriend();
                RtNowDead("鼠-丙");
                RtNowHealth("鼠-丁", 47);
                RtRats();
            });
            RtIn1(p, "again", "再放出来：5 只、89 点，点数是没花完的", () =>
            {
                RtOut(RtPack);
                RtUnit(RtPack, 5, 89, 94);
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u != null) FtNeed(u.AP == 2, "行动点 " + u.AP + "，收回前剩 2");
                RtRats();
            });
            RsLeave(p, "a1", "离 4 格，没清场就走", false, b => RtMove(b, RtPack, true));
            FtCheck(p + "-follow", "路线图上：跟着走，第一间没留下", 0f, () =>
            {
                AgAt(RtPack, PackAt.Next);
                FtNeed(RunSession.LeftHere(_rsR.Nodes[_rsA]) == null, "第一间写着留下了东西");
                RtRats();
            });
            AgWalkB(p);
            RtIn1(p, "there", "第二间：在主角旁边，数不变", () =>
            {
                Battle b = RunSession.Current;
                RtUnit(RtPack, 5, 89, 94);
                Unit u = AgUnit(b, RtPack);
                if (u != null) FtNeed(b.Grid.Adjacent(b.Hero.Pos, u.Pos), "没站在主角旁边：" + u.Pos.X + "," + u.Pos.Y);
                RtLocked(RtPack);
                RtRats();
            });
            RsLeave(p, "b1", "离 5 格，没清场就走", false, b => RtMove(b, RtPack, false));
            FtCheck(p + "-stay", "留在第二间：账上、锁着、路线图上写着", 0f, () =>
            {
                AgAt(RtPack, PackAt.Room);
                RtLocked(RtPack);
                string here = RunSession.LeftHere(_rsR.Nodes[_rsB]);
                FtNeed(here != null && here.Contains(Ft(RtPack).name), "第二间的说明没写：" + here);
                FtNeed(RunSession.LeftHere(_rsR.Nodes[_rsA]) == null, "第一间也写了");
                RtRats();
            });
            FtCheck(p + "-before", "站回第一间之前", TillRoute, () => FtNeed(_rsR != null && (_rsFrom >= 0 ? RunSession.DevSetHere(_rsFrom) : RunSession.DevSetEntry()), "站不过去"));
            RsWalk(p, "a2", "回第一间", () => _rsA);
            FtCheck(p + "-none", "第一间里没有它，背包那格还锁着", 0f, () => { AgAt(RtPack, PackAt.Room); RtNoFriend(); RtLocked(RtPack); RtRats(); });
            RsLeave(p, "a3", "什么都不做就走", false, RsNothing);
            FtCheck(p + "-turn", "站回第一间", TillRoute, () => FtNeed(_rsR != null && RunSession.DevSetHere(_rsA), "站不过去"));
            RsWalk(p, "b2", "回第二间", () => _rsB);
            FtCheck(p + "-again2", "还站在原处，数一样", 0f, () =>
            {
                RtUnit(RtPack, 5, 89, 94);
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u != null) FtNeed(u.Pos == _agAt, "站在 " + u.Pos.X + "," + u.Pos.Y + "，原来在 " + _agAt.X + "," + _agAt.Y);
                RtRats();
            });
            FtCheck(p + "-clear", "全放倒，自动收回背包", TillQuiet, () =>
            {
                FtDone();
                foreach (Unit f in RunSession.Current.Units.Where(x => !x.IsAlly && !x.Down).ToList()) RunSession.Current.DevLoseHp(f, 9999);
                RtEndTurn();
                RtFree(RtPack);
                RtNoFriend();
                RtRats();
            });
            RsLeave(p, "b3", "做完走", false, RsNothing);
            RtExit(p, false);
            RtSettled(p, RtKeys.Length, false, () => RtHomeKept(RtPack));
        }


        private static void RtFewTrip()
        {
            const string p = "rt-few";
            RtStart(p, () => RtBring(6));
            RsWalk(p, "a", "第一间", () => _rsA);
            RtIn1(p, "three", "打死三只：还在场上", () =>
            {
                RtOut(RtPack);
                for (int i = 0; i < 3; i++) RtHurt(RtPack, 9999);
                RtUnit(RtPack, 3, 75, 104);
                Unit u = AgUnit(RunSession.Current, RtPack);
                if (u != null) FtNeed(BattleView.DevAllyPicture(u) == "nr_ratpack_s", "图 " + BattleView.DevAllyPicture(u));
            });
            RtIn1(p, "hide", "再死一只：剩 2 只躲起来", () =>
            {
                RtHurt(RtPack, 9999);
                RtNoFriend();
                AgAt(RtPack, PackAt.Slot);
                string said = Loc.T("nightrun.ratpack.log_hide", 1);
                FtNeed(BattleView.DevLogHas(said), "战斗记录没写'" + said + "'");
                RtEndTurn();
                foreach (string key in new[] { "鼠-甲", "鼠-丙", "鼠-丁", "鼠-己" }) RtNowDead(key);
                RtRats();
                RtFree(RtPack);
            });
            RtShot(p, "refuse", "不足 3 只时点放出鼠群", "左下提示写'可放出的老鼠不足 3 只。'；场上没有鼠群，背包那件不暗", () =>
            {
                Battle b = RunSession.Current;
                FtNeed(Ready(b), _why);
                if (!RtPress(RtRelease)) return;
                FtNeed(BattleView.DevStateLine.Contains(Loc.T("nightrun.ratpack.few")), "提示不对：" + BattleView.DevStateLine);
                FtNeed(b.Hero.AP == b.Cfg.ActionPoints, "放不出来还花了点");
                RtNoFriend();
                AgAt(RtPack, PackAt.Slot);
            });
            RsLeave(p, "a1", "走", false, b => FtDone());
            RtExit(p, false);
            RtSettled(p, 6, false, () => RtHomeKept(RtPack));
        }


        private static void RtLeftTrip()
        {
            const string p = "rt-left";
            string[] others = { RtBag, "背包里-自己的两卷绷带", "背包里-自己的螺丝刀", "背包里-倒下不丢的左轮" };
            RtStart(p, () => RtBring(6));
            RsWalk(p, "a", "第一间", () => _rsA);
            RtIn1(p, "out", "放出去", () => RtOut(RtPack));
            RsLeave(p, "a1", "离 5 格，没清场就走", false, b => RtMove(b, RtPack, false));
            FtCheck(p + "-stay", "留在那间房", 0f, () => { AgAt(RtPack, PackAt.Room); RtLocked(RtPack); });
            AgWalkB(p);
            RsLeave(p, "b1", "做完走", false, b => FtDone());
            RtToExit(p);
            RtShot(p, "confirm", "撤离确认框", "确认框里写着会丢鼠群、留在哪间房，字没出框", () => RtAsks(true));
            FtConfirm(p);
            RtSettled(p, 0, true, () =>
            {
                FtNeed(FtDead(Ft(RtPack)), "鼠群还在");
                foreach (string key in others) FtNeed(!FtDead(Ft(key)), key + " 也没了");
            });
        }


        private static void RtDownTrips()
        {
            foreach (bool insured in new[] { false, true })
            {
                bool kept = insured;
                string p = kept ? "rt-downins" : "rt-down";
                RtStart(p, () => RtBring(6), kept);
                RsWalk(p, "a", "第一间", () => _rsA);
                RtIn1(p, "out", "放出去", () => RtOut(RtPack));
                FtCheck(p + "-down", "放着的时候倒下", TillSummary, RunSession.DevDown);
                RtSettled(p, kept ? 6 : 0, false, () =>
                {
                    if (kept) RtHomeKept(RtPack);
                    else FtNeed(FtDead(Ft(RtPack)), "没投保，鼠群还在");
                });
            }
        }


        private static void RtPinTrip()
        {
            const string p = "rt-pin";
            RtStart(p, () => RtBring(6));
            RsWalk(p, "a", "第一间", () => _rsA);
            RtIn1(p, "out", "放出去，把一个敌人挪到它旁边", () =>
            {
                RtOut(RtPack);
                Battle b = RunSession.Current;
                Unit u = AgUnit(b, RtPack), f = b.Units.FirstOrDefault(x => !x.IsAlly && !x.Down);
                if (u == null || f == null) { _ftBad.Add("没有鼠群或者没有敌人"); return; }
                Pos at = Enumerable.Range(0, 9).Select(i => new Pos(u.Pos.X - 1 + i % 3, u.Pos.Y - 1 + i / 3)).First(c => b.Grid.Walkable(c) && b.UnitAt(c) == null && !b.Grid.Adjacent(c, b.Hero.Pos));
                f.Pos = at;
                _rtFoe = f.Id;
                BattleView.DevRedraw();
            });
            RtShot(p, "pick", "选好要缠谁", "敌人头顶换成新意图，底下写要几回合挣脱", () =>
            {
                Battle b = RunSession.Current;
                Unit u = AgUnit(b, RtPack), f = b.Find(_rtFoe);
                if (u == null || f == null) { _ftBad.Add("鼠群或敌人不在"); return; }
                BattleView.DevClick(u.Pos.X, u.Pos.Y, false);
                if (!RtPress(RtPin)) return;
                BattleView.DevClick(f.Pos.X, f.Pos.Y, false);
            });
            RtShot(p, "held", "缠住了", "老鼠扒在敌人脚上，不挡上半身；敌人状态写被缠住、剩 2 回合；记录有一句", () =>
            {
                Battle b = RunSession.Current;
                Unit u = AgUnit(b, RtPack), f = b.Find(_rtFoe);
                if (u == null || f == null) { _ftBad.Add("鼠群或敌人不在"); return; }
                BattleView.DevClick(f.Pos.X, f.Pos.Y, false);
                PinnedState s = f.State<PinnedState>();
                FtNeed(s != null && s.LeftOf(u.Id) == 2, "没缠住，或者不是 2 回合：" + (s == null ? "没状态" : s.LeftOf(u.Id).ToString()));
                BattleView.DevHover(f.Pos.X, f.Pos.Y);
            });
            RsLeave(p, "a1", "缠着人就走", false, b => BattleView.DevClick(b.Hero.Pos.X, b.Hero.Pos.Y, false));
            FtCheck(p + "-stay", "缠着人的留在那间房", 0f, () => { AgAt(RtPack, PackAt.Room); RtLocked(RtPack); });
            RsStop(p);
        }
        private static int _rtFoe;


        private static void RtTwoTrip()
        {
            const string p = "rt-two";
            string[] one = { "群一-甲", "群一-乙", "群一-丙" }, two = { "群二-甲", "群二-乙", "群二-丙", "群二-丁" };
            RtStart(p, () =>
            {
                RtForget();
                if (RtMakePack(RtPack) == null || RtMakePack(RtSecond) == null) return;
                foreach (string key in one) RtRat(key, RtPack, 400, 100);
                foreach (string key in two) RtRat(key, RtSecond, 800, 100);
                RtIntoBag(RtPack);
                RtIntoBag(RtSecond);
                RtRats();
            });
            RsWalk(p, "a", "第一间", () => _rsA);
            RtShot(p, "menu", "两群的选单", "主角头上的小菜单两行，一行'剩余 3 只'、一行'剩余 4 只'，没出界", () =>
            {
                FtNeed(Ready(RunSession.Current), _why);
                if (!RtPress(RtRelease)) return;
                string labels = BattleView.DevMenuLabels();
                FtNeed(labels.Contains(Loc.T("nightrun.ratpack.left", 3)) && labels.Contains(Loc.T("nightrun.ratpack.left", 4)), "小菜单是'" + labels + "'");
            });
            RtIn1(p, "out1", "放第一群", () =>
            {
                RtPick(3);
                RtPlaceAt(RtPack);
                RtUnit(RtPack, 3, 60, 60);
                AgAt(RtSecond, PackAt.Slot);
                AgDim(RtSecond, false);
            });
            RtIn1(p, "out2", "再放第二群", () =>
            {
                FtNeed(Ready(RunSession.Current), _why);
                RtPick(4);
                RtPlaceAt(RtSecond);
                RtUnit(RtSecond, 4, 160, 160);
                RtUnit(RtPack, 3, 60, 60);
                RtLocked(RtPack);
                RtLocked(RtSecond);
                RtRats();
            });
            RtIn1(p, "back", "伤第二群一只，两群各收回", () =>
            {
                RtHurt(RtSecond, 16);
                RtUnit(RtSecond, 4, 144, 160);
                RtBack(RtSecond);
                RtFree(RtSecond);
                AgAt(RtPack, PackAt.Field);
                RtBack(RtPack);
                RtFree(RtPack);
                RtNoFriend();
                List<string> hurt = two.Where(k => RtOne(Ft(k)) == RtState(false, 800, 60)).ToList();
                if (hurt.Count == 1) _rtWant[hurt[0]] = RtState(false, 800, 60);
                else _ftBad.Add("第二群里健康 60 的有 " + hurt.Count + " 只，该是 1");
                RtRats();
            });
            RsLeave(p, "a1", "走", false, b => FtDone());
            RtExit(p, false);
            RtSettled(p, 7, false, () => RtHomeKept(RtPack, RtSecond));
        }


        private static void RtGivenTrip()
        {
            const string p = "rt-given";
            RtStart(p, () => { RtForget(); RtGiven(RtPack, "mid", 6); });
            RsWalk(p, "a", "第一间", () => _rsA);
            RtShot(p, "out", "控制台给的六只", "鼠群站在主角旁边，头顶写'剩余 6 只'", () =>
            {
                FtNeed(Ready(RunSession.Current), _why);
                RtPick(6);
                RtPlaceAt(RtPack);
                RtUnit(RtPack, 6, 120, 120);
            });
            RtIn1(p, "back", "收回，房间里再给一群小的", () =>
            {
                RtBack(RtPack);
                RtGiven(RtSecond, "small", 3);
            });
            RtIn1(p, "small", "放那群小的", () =>
            {
                FtNeed(Ready(RunSession.Current), _why);
                RtPick(3);
                RtPlaceAt(RtSecond);
                RtUnit(RtSecond, 3, 54, 54);
            });
            RsStop(p);
        }

        private static void RtGiven(string key, string size, int rats)
        {
            bool ok;
            List<GameItem> was = FtAll().Where(RatPackItem.Is).ToList();
            string said = DevConsole.RunInProcess("spawn " + RatPackItem.Id + " rats=" + size + " where=backpack", out ok);
            GameItem pack = FtAll().FirstOrDefault(x => RatPackItem.Is(x) && !was.Contains(x));
            if (!ok || pack == null) { _ftBad.Add("控制台没给成：" + said); return; }
            _ft[key] = pack;
            FtNeed(RatPackRats.Rats(pack).Count == rats, "里面 " + RatPackRats.Rats(pack).Count + " 只，该是 " + rats);
        }


        private static void RtSaveTrip()
        {
            const string p = "rt-save";
            FtCheck(p + "-save", "店里放一件 6 只的鼠群，存档", TillQuiet, () =>
            {
                RpClean();
                RtForget();
                _rtSaved = null;
                GameItem pack = RtMakePack(RtPack);
                if (pack == null) return;
                for (int i = 0; i < 6; i++) RtRat(RtKeys[i], RtPack, RtSpec[i, 0], RtSpec[i, 1]);
                ModHelper.MoveItemToInventory(pack);
                FtNeed(pack.parentInventory != null, "店里放不下鼠群");
                _rtSaved = pack;
                _rtSign = RpSign(RatPackRats.Rats(pack));
                bool saved;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·鼠群] " + t), out saved);
                FtNeed(saved, "没存上：" + s);
            });
            RtStart(p, () =>
            {
                if (_rtSaved == null) { _ftBad.Add("前面没存上"); return; }
                _ft[RtPack] = _rtSaved;
                for (int i = 0; i < 6; i++) _ft[RtKeys[i]] = RatPackRats.Rats(_rtSaved).FirstOrDefault(r => RtOne(r) == _rtWant[RtKeys[i]]);
                RtIntoBag(RtPack);
                RtRats();
            });
            RsWalk(p, "a", "第一间", () => _rsA);
            RtIn1(p, "die", "放出去死两只，收回写进物品，再放出去停在这里", () =>
            {
                RtOut(RtPack);
                RtHurt(RtPack, 9999);
                RtHurt(RtPack, 9999);
                RtBack(RtPack);
                RtNowDead("鼠-丙");
                RtNowDead("鼠-丁");
                RtRats();
                RtOut(RtPack);
                RtUnit(RtPack, 4, 82, 82);
            });

            FtCheck(p + "-destroy", "锁着的鼠群连老鼠一起销毁：不出错，一件不剩", 0f, () =>
            {
                GameItem pack = Ft(RtPack);
                List<GameItem> inside = RatPackRats.Rats(pack);
                try { pack.Destroy(); }
                catch (Exception e) { _ftBad.Add("销毁出错"); ProbeLog.Line("[巡检·鼠群] 销毁的经过：" + e); }
                FtNeed(FtDead(pack) && pack.parentInventory == null, "鼠群还在");
                int left = inside.Count(r => !FtDead(r));
                FtNeed(left == 0, "还剩 " + left + " 只没销毁");
            });
        }

        private static void AddRatPackTripReloadSteps()
        {
            _room = "ratpack";
            KeepAfterLeave = true;
            MCheck("rt-loaded", "读档后：鼠群和存的时候一样，拿得走，那一趟当没发生过", () =>
            {
                List<GameItem> packs = RpPacks();
                if (packs.Count != 1) return "不对：鼠群 " + packs.Count + " 件";
                List<GameItem> rats = RatPackRats.Rats(packs[0]);
                string sign = RpSign(rats);
                bool alive = rats.Count == 6 && !rats.Any(HusbandryHelper.IsAnimalDead);
                bool free = packs[0].parentInventory != null && packs[0].MayRemove();
                bool gone = AllyPacksState.In(RunSession.LastBag).Count == 0;
                RpClean();
                return RpOk(sign == _rtSign && alive && free && gone, rats.Count + " 只、都活着 " + alive + "；" + sign + "（存的 " + _rtSign + "）；拿得走 " + free + "；不在外面 " + gone);
            });
        }
    }
}
#endif
