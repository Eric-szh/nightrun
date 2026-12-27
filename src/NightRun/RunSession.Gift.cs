using System;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {




        private static bool FestivalNow()
        {
            DateTime now = DateTime.Now;
            int month = now.Month, day = now.Day;
#if !NR_RELEASE
            if (DevInspect.Running || DevAutoTest.Active)
            {
                if (DevInspect.FestivalDay == 0) return false;
                month = DevInspect.FestivalDay / 100;
                day = DevInspect.FestivalDay % 100;
            }
#endif
            bool on = Festival.On(ModSettings.FestivalContent, ModSettings.FestivalAnyDate, month, day);
            if (on && LootGone.Has(Festival.GiftId)) ProbeLog.Line("[礼物] 在节期里，这个版本的游戏没有 " + Festival.GiftId + "，不放");
            return on;
        }





        internal static void OpenGift(GameItem gift)
        {
            if (RoomSettling) { BattleView.RefuseSettling(null, gift.identifier); return; }
            SettleNow(gift);
            if (gift.identifier != Festival.GiftId) { GiftSay(Loc.T("nightrun.log.gift_home"), false); return; }
            bool room = Fighting;
            if (room && !BattleView.MayOpenGift(gift)) return;
            string id = Festival.Open(_route.Seed, (ulong)gift.GetUniqueID(), GameBridge.HasToy);
            GameItem toy = id != null ? GameBridge.SpawnById(id) : null;
            if (toy == null) { ProbeLog.Line("!! [礼物] 拆不出东西：" + (id ?? "名单里没有能出的") + "，礼物留着"); return; }
            string name = toy.name;
            if (!GameBridge.PutToy(toy)) { GiftSay(Loc.T("nightrun.log.gift_full"), false); return; }
            if (room && !BattleView.PayGift(gift))
            {
                ProbeLog.Line("[礼物] 行动点没扣成，拆出来的 " + id + " 收回，礼物留着");
                toy.Destroy();
                return;
            }
            LootLeft(gift, toy);
            ProbeLog.Try("礼物的热度", () => GameBridge.CopyHeat(gift, toy));
            if (_loot.NotMine(gift)) { ForgetStashedLoot(gift); _loot.Forget(gift); }
            gift.Destroy();
            RegisterLoose("拆礼物");
            ProbeLog.Line("[礼物] 拆出 " + id + "（uniqueId " + toy.uniqueId + "），" + (room ? "花了 " + Cfg.CostOther + " 行动点" : "不在房间里，不花行动点") + "，" + (_loot.NotMine(toy) ? "算这一趟的货" : "是自己的"));
            GiftSay(Loc.T("nightrun.log.gift_opened", name), true);
        }


        private static void GiftSay(string text, bool done)
        {
            if (Fighting) { if (done) BattleView.LogLine(text); else BattleView.GiftHint(text); return; }
            _note = text;
            ShowRouteSoon();
        }
    }
}
