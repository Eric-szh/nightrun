#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static GameItem _p830Gun, _p830Bottle, _p830Cheap, _p830Rich, _p830Own;
        private static int _p830Day;

        private static void AddPerk830Steps()
        {
            MCheck("p830-defs", "四条登记上了（点数 老伙计 1、手痒 -1、心软 -2、抽成 -2；手痒、心软互斥）", () =>
            {
                StartingPerk g = StartingPerkList.GetModPerk(Perks.OldGun), i = StartingPerkList.GetModPerk(Perks.Itchy),
                    h = StartingPerkList.GetModPerk(Perks.SoftHeart), c = StartingPerkList.GetModPerk(Perks.Cut);
                if (g == null || i == null || h == null || c == null) return "不对：有没登记上的";
                bool ok = g.cost == 1 && i.cost == -1 && h.cost == -2 && c.cost == -2
                    && i.incompatiblePerks.Contains(Perks.SoftHeart) && h.incompatiblePerks.Contains(Perks.Itchy);
                return (ok ? "对" : "不对") + "：" + g.cost + "、" + i.cost + "、" + h.cost + "、" + c.cost + "，手痒排斥 " + i.incompatiblePerks.Count + " 个、心软排斥 " + h.incompatiblePerks.Count + " 个";
            });
            Pk("p830-home", "丢下房间，结算", () => { KeepAfterLeave = true; TakePerks(); RunSession.DevAbandonRoom(); RunSession.DevFinish(); return true; }, 3f);
            PkBack("p830-home");


            Pk("p830-gun-give", "挂上老伙计，发开局的东西", () => { GivePerks(Perks.OldGun); Perks.GiveStart("dev"); return true; }, 1f);
            MCheck("p830-gun-got", "店里有左轮和 .45 弹，左轮挂着两个标签", () =>
            {
                _p830Gun = null;
                int ammo = 0;
                foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems(false, false))
                {
                    if (it.identifier == "revolver" && Keepsake.Is(it)) _p830Gun = it;
                    if (it.identifier == ModItems.Ammo45) ammo++;
                }
                if (_p830Gun == null) return "不对：店里没有挂标签的左轮";
                return (_p830Gun.IsTag("NOT_FOR_RESALE") && ammo > 0 ? "对" : "不对") + "：" + _p830Gun.name + "，不转售 " + _p830Gun.IsTag("NOT_FOR_RESALE") + "，.45 " + ammo + " 件";
            });
            Pk("p830-gun-out", "出门", () => BdDo(0, "出门", "goto night"), 6f);
            Pk("p830-gun-take", "左轮拿在右手，背包里放一个瓶子", () =>
            {
                string why;
                EmporiumEntry e = EmporiumEntry.Instance;
                if (_p830Gun == null) return Fail("没有左轮");
                if (!GearWindow.DevPut(1, _p830Gun, out why)) return Fail("左轮拿不到手上：" + why);
                if (e.afterhourPocketSlotInvBackpack.childItem == null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(GameBridge.SpawnById("backpack_medium"));
                _p830Bottle = ModHelper.SpawnItem("empty_beer_bottle");
                if (_p830Bottle == null || e.afterhourPocketSlotInvBackpack.childItem == null) return Fail("没有瓶子或背包");
                GraphUtils.TryAcceptAll(e.afterhourPocketSlotInvBackpack.childItem, _p830Bottle, -1);
                return true;
            }, 1.5f);
            MCheck("p830-gun-fee", "保费的货值不算左轮", () =>
            {
                long all = 0;
                foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()) all += it.unitValue * Math.Max(1, it.unitCount);
                foreach (GameItem it in GearWindow.Items()) all += it.unitValue * Math.Max(1, it.unitCount);
                long gun = 0;
                foreach (GameItem it in GameBridge.SelfAndKids(_p830Gun, "测试")) gun += it.unitValue * Math.Max(1, it.unitCount);
                long counted = Aftermath.CarriedValue();
                return (gun > 0 && counted == all - gun ? "对" : "不对") + "：带着 " + all + "，左轮 " + gun + "，计入 " + counted;
            });
            Pk("p830-gun-room", "进房间，不投保", () => { string why; RunSession.DevInsured(false, out why); return BdDo(0, "进房间", "goto room " + RoomSlug()); }, 3f);
            Pk("p830-gun-down", "倒下", () => { RunSession.DevDown(); return true; }, 8f);
            MCheck("p830-gun-kept", "没投保倒下：左轮回到店里，瓶子丢了", () =>
            {
                bool home = EmporiumEntry.Instance.GetAllOwnedItems(false, false).Contains(_p830Gun);
                bool lost = _p830Bottle.parentInventory == null;
                return (SummaryView.IsOpen && home && lost ? "对" : "不对") + "：结算开着 " + SummaryView.IsOpen + "，左轮在店里 " + home + "，瓶子没了 " + lost;
            });
            PkBack("p830-gun");


            Pk("p830-cut-out", "只挂有人抽成，出门", () => { TakePerks(); GivePerks(Perks.Cut); return BdDo(0, "出门", "goto night"); }, 6f);
            Pk("p830-cut-room", "进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 3f);
            Pk("p830-cut-loot", "地上两件搜到的、一件自己的，撤离", () =>
            {
                _p830Cheap = ModHelper.SpawnItem("empty_beer_bottle");
                _p830Rich = ModHelper.SpawnItem("flashlight");
                _p830Own = ModHelper.SpawnItem("glock_receiver");
                if (_p830Cheap == null || _p830Rich == null || _p830Own == null) return Fail("生成不出");
                RunSession.DevAbandonRoom();
                foreach (GameItem it in new[] { _p830Cheap, _p830Rich, _p830Own })
                    if (!GameBridge.DevToGround(it, _p830Cheap, _p830Rich, _p830Own)) return Fail("地面放不下 " + it.identifier);
                RunSession.DevLootAdd(_p830Cheap);
                RunSession.DevLootAdd(_p830Rich);
                RunSession.DevFinish();
                return true;
            }, 3f);
            MCheck("p830-cut-check", "最贵的搜到货没了，结算写名字", () =>
            {
                bool gone = _p830Rich.parentInventory == null, cheap = _p830Cheap.parentInventory != null, own = _p830Own.parentInventory != null;
                bool said = SummaryView.DevTexts.Contains(Loc.T("nightrun.perk.cut_name"));
                return (gone && cheap && own && said ? "对" : "不对") + "：手电没了 " + gone + "，瓶子还在 " + cheap + "，自己的哨兵还在 " + own + "，结算有这一行 " + said;
            });
            PkBack("p830-cut");

            PkCutGun("p830-cutgun", false);
            PkCutGun("p830-cuthand", true);
            PkCapGun("p830-capfull", false);
            PkCapGun("p830-capdrop", true);


            PkTrip("p830-quiet", "没放倒人就撤", null, Perks.Itchy);
            MCheck("p830-quiet-day", "手痒记到明天：明天罚、后天不罚", () => PkDays(() => Perks.ItchyNow, false, true));
            Pk("p830-client", "叫一位顾客进来（夜里回店也能叫，导师就是这么上门的）", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                if (ps.currentClientInstance != null) return true;
                ps.storeClientManager.AddNextClient(ScarfSeller.CreateClient());
                if (!ps.CanNextClient()) return Fail("CanNextClient 为假");
                ps.TryCallNextClient();
                return true;
            }, 8f);
            MCheck("p830-itchy-trade", "受罚那天交易区的东西挂 8% 惩罚，别的日子不挂", PkTrade);
            PkTrip("p830-knock", "打昏一屋子人再撤", BodyState.Unconscious, Perks.SoftHeart);
            MCheck("p830-knock-day", "只打昏：心软不罚", () => PkDays(() => Perks.SoftHeartNow, false, false));
            PkTrip("p830-kill", "打死一屋子人再撤", BodyState.Dead, Perks.SoftHeart);
            MCheck("p830-kill-door", "心软：明天店门拦住、字对，后天放行", () =>
            {
                StoreDoor door = UnityEngine.Object.FindObjectOfType<StoreDoor>();
                if (door == null) return "不对：找不到店门";
                StoreStation st = StoreStation.Instance;
                int today = st.dayCounter, visits = PlayerStore.Instance.visitLeftTonight;
                HealthData hd = PlayerStore.Instance.healthData;
                var wound = hd.woundState;
                hd.woundState = 0;
                st.dayCounter = today + 1;
                PlayerStore.Instance.visitLeftTonight = 1;
                bool rest = StartingPerkContent.IsAgoraphobiaResting();
                string tip = door.GetTooltip();
                door.OnClick();
                bool stayed = !RunSession.Active;
                st.dayCounter = today + 2;
                bool after = StartingPerkContent.IsAgoraphobiaResting();
                st.dayCounter = today;
                PlayerStore.Instance.visitLeftTonight = visits;
                hd.woundState = wound;
                return (rest && tip == Loc.T("nightrun.perk.softheart_door") && stayed && !after ? "对" : "不对") + "：明天拦 " + rest + "，门上写 " + tip + "，点了没出门 " + stayed + "，后天还拦 " + after;
            }, 2f);
            MCheck("p830-done", "摘掉特质，记的天数清掉", () =>
            {
                TakePerks();
                ModHelper.SetModDataInt(NightRunMod.Id, "perk_itchy_day", 0);
                ModHelper.SetModDataInt(NightRunMod.Id, "perk_softheart_day", 0);
                KeepAfterLeave = false;
                return !Perks.Has(Perks.SoftHeart) ? "对" : "不对";
            });
            AddPerk832Steps();
            AddPerk850Steps();
        }

        private static void Pk(string slug, string name, Func<bool> stage, float pause)
        {
            _steps.Add(new Step { Slug = slug, Name = name, Shot = false, Stage = stage, Pause = pause });
        }


        private static void PkCutGun(string slug, bool hand)
        {
            Pk(slug + "-out", "只挂有人抽成，再出门", () => { TakePerks(); GivePerks(Perks.Cut); return BdDo(0, "出门", "goto night"); }, 6f);
            Pk(slug + "-room", "进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 3f);
            Pk(slug + "-loot", (hand ? "手上" : "背包里") + "一把搜到的枪，装着自己的消音器，撤离", () =>
            {
                string why;
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e.afterhourPocketSlotInvBackpack.childItem == null) e.afterhourPocketSlotInvBackpack.TryAcceptAll(GameBridge.SpawnById("backpack_large"));
                GameItem pack = e.afterhourPocketSlotInvBackpack.childItem;
                _p830Rich = ModHelper.SpawnItem("handmade_pistol");
                if (pack == null || _p830Rich == null) return Fail("没有背包或枪");
                RunSession.DevLootAdd(_p830Rich);
                RunSession.DevCameWith(_p830Rich);
                if (!GameBridge.DevFitMod(_p830Rich, "silencer", out why)) return Fail("消音器装不上：" + why);
                _p830Own = null;
                foreach (GameItem k in GameBridge.SelfAndKids(_p830Rich, "测试")) if (k.identifier == "silencer") _p830Own = k;
                if (_p830Own == null) return Fail("枪上找不到消音器");
                RunSession.DevAbandonRoom();
                if (!hand) GraphUtils.TryAcceptAll(pack, _p830Rich, -1);
                else if (!GearWindow.DevPut(1, _p830Rich, out why)) return Fail("枪拿不到手上：" + why);
                if (_p830Rich.parentInventory == null) return Fail("枪没放进去");
                RunSession.DevFinish();
                return true;
            }, 3f);
            MCheck(slug + "-check", "枪没了，自己的消音器还在、不在枪上", () =>
            {
                bool gone = _p830Rich.parentInventory == null, own = _p830Own.parentInventory != null;
                bool off = !GameBridge.SelfAndKids(_p830Rich, "测试").Contains(_p830Own);
                return (gone && own && off ? "对" : "不对") + "：枪没了 " + gone + "，消音器还在 " + own + "，从枪上下来了 " + off;
            });
            PkBack(slug);
        }




        private static void PkCapGun(string slug, bool drop)
        {
            Pk(slug + "-out", "摘掉特质，再出门", () => { TakePerks(); return BdDo(0, "出门", "goto night"); }, 6f);
            Pk(slug + "-room", "进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 3f);
            Pk(slug + "-open", "缴获窗口里一把枪，装上自己的消音器", () =>
            {
                string why;
                _p830Rich = GameBridge.SpawnById("handmade_pistol");
                if (_p830Rich == null) return Fail("生成不出枪");
                RunSession.DevAbandonRoom();
                if (!RunSession.DevShowCapture(new List<GameItem> { _p830Rich })) return Fail("缴获窗口没开出来");
                if (!GameBridge.DevFitMod(_p830Rich, "silencer", out why)) return Fail("消音器装不上：" + why);
                _p830Own = null;
                foreach (GameItem k in GameBridge.SelfAndKids(_p830Rich, "测试")) if (k.identifier == "silencer") _p830Own = k;
                return _p830Own != null || Fail("枪上找不到消音器");
            }, 2f);
            Pk(slug + "-close", drop ? "窗口开着时放弃并返回" : "地面放满，关上缴获窗口", () =>
            {
                if (drop) { RunSession.DevCloseCaptureDropping(); return true; }
                int n = 0;
                while (n < 200 && GameBridge.DevSpawnFound("empty_beer_bottle") != null) n++;
                RunSession.DevCloseCapture();
                return true;
            }, 2f);
            MCheck(slug + "-check", "枪没了，自己的消音器还在、不在枪上", () =>
            {
                bool gone = _p830Rich.parentInventory == null, own = _p830Own.parentInventory != null;
                bool off = !GameBridge.SelfAndKids(_p830Rich, "测试").Contains(_p830Own);
                return (gone && own && off ? "对" : "不对") + "：枪没了 " + gone + "，消音器还在 " + own + "，从枪上下来了 " + off;
            });
            Pk(slug + "-home", "丢下房间，结算", () => { RunSession.DevFinish(); return true; }, 3f);
            PkBack(slug);
        }


        private static void PkBack(string slug)
        {
            Pk(slug + "-back", "返回店铺", () => { if (SummaryView.DevBack == null) return Fail("没有返回店铺"); SummaryView.DevBack(); return true; }, 2f);
            Pk(slug + "-leave", "有确认框就点离开", () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }, 5f);
        }


        private static void PkTrip(string slug, string name, BodyState? body, string perk)
        {
            Pk(slug + "-out", name + "：出门", () => { TakePerks(); GivePerks(perk); return BdDo(0, "出门", "goto night"); }, 6f);
            Pk(slug + "-room", name + "：进房间", () => BdDo(0, "进房间", "goto room " + RoomSlug()), 3f);
            Pk(slug + "-finish", name + "：撤离", () =>
            {
                Battle b = RunSession.Current;
                if (b == null) return Fail("不在房间里");
                if (body.HasValue)
                {
                    int n = b.DevDownAllEnemies();
                    foreach (Unit u in b.Units) if (!u.IsAlly && u.Down) u.Body = body.Value;
                    if (n == 0 || RunSession.DevKeepIncidents() <= 0) return Fail("没有记上一笔（放倒 " + n + "）");
                }
                RunSession.DevAbandonRoom();
                RunSession.DevFinish();
                return true;
            }, 3f);
            PkBack(slug);
        }


        private static string PkDays(Func<bool> now, bool today, bool tomorrow)
        {
            StoreStation st = StoreStation.Instance;
            int d = st.dayCounter;
            _p830Day = d;
            bool a = now();
            st.dayCounter = d + 1;
            bool b = now();
            st.dayCounter = d + 2;
            bool c = now();
            st.dayCounter = d;
            return (a == today && b == tomorrow && !c ? "对" : "不对") + "：第 " + d + " 天起 今天 " + a + "、明天 " + b + "、后天 " + c;
        }


        private static string PkTrade()
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps.currentClientInstance == null) return "不对：没有顾客";
            StoreClient c = ps.currentClientInstance.GetClientBlueprint();
            var intent = c.clientIntent;
            c.clientIntent = (StoreClient.ClientIntent)3;
            StoreStation st = StoreStation.Instance;
            int d = st.dayCounter;

            ModHelper.SetModDataInt(NightRunMod.Id, "perk_itchy_day", d + 1);
            GivePerks(Perks.Itchy);
            string seen = "";
            bool ok = true;
            try
            {
                for (int day = d + 1; day >= d; day--)
                {
                    st.dayCounter = day;
                    GameItem mine = ModHelper.SpawnItem("flashlight"), theirs = ModHelper.SpawnItem("flashlight");
                    GeneralHelper.SetItemOwned(mine, true);
                    GeneralHelper.SetItemOwned(theirs, false);
                    mine.OnAddedToWeightedArea(true);
                    theirs.OnAddedToWeightedArea(true);
                    int sell = PkFeature(mine, ItchyPenalty.SellId), buy = PkFeature(theirs, ItchyPenalty.BuyId);
                    bool punished = day == d + 1;
                    ok &= punished ? sell == -RunSession.Config.ItchyPenaltyPct && buy == RunSession.Config.ItchyPenaltyPct : sell == 0 && buy == 0;
                    seen += (punished ? "受罚日" : "平常日") + " 卖 " + sell + "、买 " + buy + "；";
                    mine.Destroy();
                    theirs.Destroy();
                }
            }
            finally
            {
                st.dayCounter = d;
                c.clientIntent = intent;
            }
            return (ok ? "对" : "不对") + "：" + seen;
        }

        private static int PkFeature(GameItem item, string id)
        {
            foreach (ItemFeature f in item.itemFeatures) if (f != null && f.identifier == id) return f.GetCurrentValueMod();
            return 0;
        }
    }
}
#endif
