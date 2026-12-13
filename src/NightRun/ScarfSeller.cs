using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{











    internal static class ScarfSeller
    {
        public const string ClientId = "nightrun.georgio_scarf";

        public const string OfferedKey = "nightrun.scarf_seller_offered";


        public const string NextKey = "nightrun.scarf_seller_next";


        public const int FindPercent = 3;

        private const string DumpGroup = "dumpingGroundTG";

        public const int LineCount = 3;


        public static string Line(int i)
        {
            switch (i)
            {
                case 0: return LocHelper.GetLocalizedDialogue("dialog_georgio_intro_1", new object[0]);
                case 1: return Loc.T("nightrun.georgio_scarf.line_2");
                case 2: return Loc.T("nightrun.georgio_scarf.line_3");
            }
            return "";
        }


        public static bool ShouldVisit(bool scarfGiven, bool mentorRefilling, bool scarfAnywhere, bool offered)
        {
            return scarfGiven && !mentorRefilling && !scarfAnywhere && !offered;
        }

        private static bool Offered()
        {
            return ModHelper.GetModDataBool(NightRunMod.Id, OfferedKey, false) || ModHelper.GetModDataInt(NightRunMod.Id, NextKey, 0) != 0;
        }

        private static bool Given() { return (ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0) & Mentor.Scarf) != 0; }

        private static bool Refilling() { return ModHelper.GetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false); }


        public static bool ScarfAnywhere()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return true;
            var tops = new List<GameItem>();
            List<GameItem> a = e.GetAllItems();
            if (a != null) tops.AddRange(a);
            List<GameItem> b = e.GetAllAfterhourOwnedItems();
            if (b != null) tops.AddRange(b);
            if (e.afterhourInventory != null)
                foreach (GameItem g in e.afterhourInventory.childItems) tops.Add(g);
            for (int i = 0; i < 3; i++)
            {
                GameItem g = GearWindow.ItemIn(i);
                if (g != null) tops.Add(g);
            }
            foreach (GameItem top in tops)
            {
                if (top == null) continue;
                foreach (GameItem it in GameBridge.SelfAndKids(top, "头巾在不在"))
                    if (it != null && it.identifier == Repute.HeadscarfId) return true;
            }
            return false;
        }

        private static Mentor.LineWatch _seen, _put;
        private static int _checkedDay = -1;


        public static StoreClient CreateClient()
        {
            StoreClient c = StoreClientUniqueList.CreateGeorgioBackpack();
            c.identifier = ClientId;
            c.isOfferWholesale = false;
            c.wholesaleDiscount = 0;
            Dialogue first = new Dialogue();
            Dialogue d = first;
            for (int i = 0; i < LineCount; i++)
            {
                d.SetText(c.displayName, Line(i));
                if (i == 0) _seen = new Mentor.LineWatch(d, "乔治奥问过了", MarkOffered);
                if (i == LineCount - 1) _put = new Mentor.LineWatch(d, "乔治奥摆头巾", PutScarf);
                else d = d.NextDialogue();
            }
            c.mainDialogue = first;
            CustomerWatcher.Start();
            return c;
        }

        private static void PutScarf()
        {
            if (PlayerStore.Instance == null) return;
            PlayerStore.Instance.AddDirectSellingItemToTableMiddle(Mentor.MakeScarf(), false);
            ProbeLog.Line("[乔治奥] 头巾摆上了柜台");
            ProbeLog.Flush();
        }

        private static void MarkOffered()
        {
            ModHelper.SetModDataBool(NightRunMod.Id, OfferedKey, true);
            ProbeLog.Line("[乔治奥] 他到柜台了，以后不再上门");
            ProbeLog.Flush();
        }


        internal static void Tick()
        {
            if (_seen != null) { _seen.Tick(); if (_seen.Done) _seen = null; }
            if (_put != null) { _put.Tick(); if (_put.Done) _put = null; }
        }


        public static void OnGenerateCustomer(StoreClientManager mgr)
        {
            ProbeLog.Try("乔治奥卖头巾", () =>
            {
                if (mgr == null || PlayerStore.Instance == null || StoreStation.Instance == null) return;
                if (DevAutoTest.Active || DevInspect.Running || RunSession.Active) return;
                int day = StoreStation.Instance.dayCounter;
                if (day == _checkedDay) return;
                if (!Given() || Refilling()) return;
                _checkedDay = day;
                Queue(mgr, day);
            });
        }


        public static void Queue(StoreClientManager mgr, int day)
        {
            if (!Given() || Refilling()) return;
            if (ScarfAnywhere())
            {

                if (Offered())
                {
                    ModHelper.SetModDataBool(NightRunMod.Id, OfferedKey, false);
                    ModHelper.SetModDataInt(NightRunMod.Id, NextKey, 0);
                }
                return;
            }
            if (!ShouldVisit(true, false, false, Offered())) return;
            if (mgr.clientStack != null)
                foreach (StoreClient c in mgr.clientStack)
                    if (c != null && c.identifier == ClientId) return;
            mgr.AddClient(CreateClient());
            ProbeLog.Line("[乔治奥] 第 " + day + " 天店里和身上都没有头巾，排进顾客队伍");
            ProbeLog.Flush();
        }


        public static void OnLootRolled(LootRollContext roll)
        {
            if (roll == null || roll.groupId != DumpGroup) return;
            ProbeLog.Try("垃圾场搜出头巾", () =>
            {
                if (RunSession.Active || !Given() || Refilling() || !Offered()) return;
                if (!RNG.Roll(FindPercent) || ScarfAnywhere()) return;
                roll.itemId = Repute.HeadscarfId;
                ProbeLog.Line("[垃圾场] 这一下搜出头巾");
                ProbeLog.Flush();
            });
        }
    }
}
