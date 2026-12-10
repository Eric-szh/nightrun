using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{










    internal static class ScarfSeller
    {
        public const string ClientId = "nightrun.georgio_scarf";
        public const string NextKey = "nightrun.scarf_seller_next";


        public const int RevisitDays = 2;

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


        public static bool ShouldVisit(bool scarfGiven, bool mentorRefilling, bool scarfAnywhere, int day, int nextDay)
        {
            return scarfGiven && !mentorRefilling && !scarfAnywhere && day >= nextDay;
        }


        public static bool ScarfAnywhere()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return true;
            var tops = new List<GameItem>();
            List<GameItem> a = e.GetAllItems();
            if (a != null) tops.AddRange(a);
            List<GameItem> b = e.GetAllAfterhourOwnedItems();
            if (b != null) tops.AddRange(b);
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

        private static Mentor.LineWatch _put;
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


        internal static void Tick()
        {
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
                int given = ModHelper.GetModDataInt(NightRunMod.Id, Mentor.NotesKey, 0);
                bool refilling = ModHelper.GetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, false);
                int next = ModHelper.GetModDataInt(NightRunMod.Id, NextKey, 0);
                if ((given & Mentor.Scarf) == 0 || refilling || day < next) return;
                _checkedDay = day;
                bool any = ScarfAnywhere();
                if (any)
                {
                    if (next != 0) ModHelper.SetModDataInt(NightRunMod.Id, NextKey, 0);
                    return;
                }
                if (!ShouldVisit(true, false, false, day, next)) return;
                if (mgr.clientStack != null)
                    foreach (StoreClient c in mgr.clientStack)
                        if (c != null && c.identifier == ClientId) return;
                mgr.AddClient(CreateClient());
                ModHelper.SetModDataInt(NightRunMod.Id, NextKey, day + RevisitDays);
                ProbeLog.Line("[乔治奥] 第 " + day + " 天店里和身上都没有头巾，排进顾客队伍，没买的话第 " + (day + RevisitDays) + " 天再来");
                ProbeLog.Flush();
            });
        }
    }
}
