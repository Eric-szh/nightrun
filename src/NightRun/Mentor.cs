using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{














    internal static class Mentor
    {
        public const string ClientId = "nightrun.mentor_nightrun";
        public const string MentorKey = "nightrun.mentor_intro";
        public const string WentKey = "nightrun.went_once";
        public const string NotesKey = "nightrun.notes_given";


        public const int VisitDay = 4;

        public const int PageNight = 1, PageFight = 2, PageSupply = 4, AllPages = 7;


        public const int PageDrugs = 256;





        public const int Scarf = 8, PageStealth = 16, PageWitness = 32, PageGear = 64, Kit282 = Scarf | PageStealth | PageWitness | PageGear;





        public const int GuaranteeBit = 128;


        public const int FolderBit = 512;
        public const string FolderOwedKey = "nightrun.folder_owed";





        public const int GuaranteeFallbackDay = 7;


        public static int WantedMorning(int wantedPages, int day)
        {
            return wantedPages | (day >= GuaranteeFallbackDay ? GuaranteeBit : 0);
        }


        public const string ScarfLostKey = "nightrun.headscarf_lost";


        public static bool DevForceVisit;




        public const int LineCount = 9;


        public static string Line(int i)
        {
            switch (i)
            {
                case 0: return Loc.T("nightrun.mentor.line_1");
                case 1: return Loc.T("nightrun.mentor.line_2");
                case 2: return Loc.T("nightrun.mentor.line_3");
                case 3: return Loc.T("nightrun.mentor.line_4");
                case 4: return Loc.T("nightrun.mentor.line_5");
                case 5: return Loc.T("nightrun.mentor.line_6");
                case 6: return Loc.T("nightrun.mentor.line_7");
                case 7: return Loc.T("nightrun.mentor.line_8");
                case 8: return Loc.T("nightrun.mentor.line_9");
            }
            return "";
        }


        public const int GiveLine = 7, EndLine = 8;


        public static string Speaker() { return GameText.ClientName("name_mentor"); }


        public static StoreClient CreateClient()
        {
            StoreClient c = new StoreClient();
            c.identifier = ClientId;
            c.displayName = GameText.ClientName("name_the_mentor");
            c.spriteName = "mentor";
            c.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            c.dismissable = false;
            c.mainDialogue = CreateDialogue();
            return c;
        }






        public static Dialogue CreateDialogue()
        {
            string speaker = Speaker();
            Dialogue first = new Dialogue();
            Dialogue d = first;
            for (int i = 0; i < LineCount; i++)
            {
                d.SetText(speaker, Line(i));
                if (i == GiveLine) _give = new LineWatch(d, "导师放笔记", OnGiveLine);
                if (i == EndLine) _end = new LineWatch(d, "导师讲完", OnEndLine);
                if (i < LineCount - 1) d = d.NextDialogue();
            }
            CustomerWatcher.Start();
            return first;
        }






        internal sealed class LineWatch
        {
            private readonly Dialogue _line;
            private readonly string _name;
            private readonly Action _act;
            private bool _shown, _done;
            private float _waitSince = -1f;

            public LineWatch(Dialogue line, string name, Action act) { _line = line; _name = name; _act = act; }

            public bool Done { get { return _done; } }

            public void Tick()
            {
                if (_done) return;
                DialogUIManager ui = DialogUIManager.Instance;
                if (ui == null) return;
                bool current = ui.currentDialog == _line;
                if (current)
                {
                    _shown = true;
                    if (!ui.isWaitingForManualAdvance) { _waitSince = -1f; return; }
                    if (_waitSince < 0f) _waitSince = UnityEngine.Time.unscaledTime;
                    if (UnityEngine.Time.unscaledTime - _waitSince < 1.1f) return;
                }
                else if (!_shown) return;
                _done = true;
                ProbeLog.Try(_name, _act);
            }
        }

        private static LineWatch _give, _end;


        internal static void Tick()
        {
            if (_give != null) { _give.Tick(); if (_give.Done) _give = null; }
            if (_end != null) { _end.Tick(); if (_end.Done) _end = null; }
            ScarfSeller.Tick();
        }

        private static void OnGiveLine()
        {
            int given = ModHelper.GetModDataInt(NightRunMod.Id, NotesKey, 0);
            given = PlaceFolder(given, "导师第 8 句");
            given = PlacePages(PageNight | PageFight | Kit282 | GuaranteeBit, given, "导师第 8 句");
            ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, given);
            ProbeLog.Flush();
        }

        private static void OnEndLine()
        {
            ModHelper.SetModDataBool(NightRunMod.Id, MentorKey, true);
            ProbeLog.Line("[导师] 讲完，记下 " + MentorKey + "，走人");

            PlayerStore.Instance.DismissCurrentClient(false, true, true);
            ProbeLog.Flush();
        }



        public static string PageTitle(int page)
        {
            switch (page)
            {
                case PageNight: return Loc.T("nightrun.mentor.page_night_title");
                case PageFight: return Loc.T("nightrun.mentor.page_fight_title");
                case PageSupply: return Loc.T("nightrun.mentor.page_supply_title");
                case PageStealth: return Loc.T("nightrun.mentor.page_stealth_title");
                case PageWitness: return Loc.T("nightrun.mentor.page_witness_title");
                case PageGear: return Loc.T("nightrun.mentor.page_gear_title");
                case PageDrugs: return Loc.T("nightrun.mentor.page_drug_title");
                case Scarf: return Loc.T("nightrun.rep.headscarf_name");
                case GuaranteeBit: return Loc.T("nightrun.guarantee.name");
            }
            return "";
        }


        public static string PageBody(int page, RulesConfig c)
        {
            switch (page)
            {
                case PageNight:
                    return Loc.T("nightrun.mentor.page_night_body");
                case PageFight:

                    return Battle.SneakMul(c) == 2
                        ? Loc.T("nightrun.mentor.page_fight_body", c.ActionPoints, c.CostAttack, c.CostOther, Battle.SneakMul(c), Battle.PistolShotAp(c), Battle.RifleSingleAp(c))
                        : Loc.T("nightrun.mentor.page_fight_body_mult", c.ActionPoints, c.CostAttack, c.CostOther, Battle.SneakMul(c), Battle.PistolShotAp(c), Battle.RifleSingleAp(c));
                case PageSupply:
                    return Loc.T("nightrun.mentor.page_supply_body", c.CostOther);
                case PageStealth:
                    return Loc.T("nightrun.mentor.page_stealth_body");
                case PageWitness:
                    return Loc.T("nightrun.mentor.page_witness_body", -c.RepTripMax, c.RepQuietLossCap(), c.RepNoWitnessPct);
                case PageGear:
                    return Loc.T("nightrun.mentor.page_gear_body", Battle.CareTierPct(c.CareCleanFrom), Battle.CareTierPct(c.CareHeavyBelow));
                case PageDrugs:

                    return Loc.T("nightrun.mentor.page_drug_body", c.DreamDustSafeLayers, c.OxymoSafeLayers, c.FantaSafeLayers);
            }
            return "";
        }


        public static string Signature() { return GameText.UI("intel_mentor_signature"); }


        public static GameItem MakePage(int page)
        {
            string title = PageTitle(page);
            GameItem it = DirectoryMaster.Item("tutorial_page", true);
            if (it == null) return null;
            IntelHelper.InitTutorialPage(it, title, PageBody(page, RunSession.Config), Signature());
            it.name = title;
            return it;
        }







        private static readonly KeyValuePair<int, string[]>[] KnownTitles =
        {
            new KeyValuePair<int, string[]>(PageNight, new[] { "导师笔记：夜行", "Mentor's Note: Night Run" }),
            new KeyValuePair<int, string[]>(PageFight, new[] { "导师笔记：交火", "Mentor's Note: Firefights" }),
            new KeyValuePair<int, string[]>(PageGear, new[] { "导师笔记：装备", "Mentor's Note: Gear", "导师笔记：头巾", "Mentor's Note: Headscarf" }),
            new KeyValuePair<int, string[]>(PageStealth, new[] { "导师笔记：潜行", "Mentor's Note: Stealth" }),
            new KeyValuePair<int, string[]>(PageWitness, new[] { "导师笔记：目击者", "Mentor's Note: Witnesses" }),
            new KeyValuePair<int, string[]>(PageSupply, new[] { "导师笔记：远行补给", "Mentor's Note: Supplies for the Road" }),
            new KeyValuePair<int, string[]>(PageDrugs, new[] { "导师笔记：伤痛与药品", "Mentor's Note: Pain and Drugs", "导师笔记：药品", "Mentor's Note: Drugs" }),
        };


        public static int PageOfTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return 0;
            foreach (KeyValuePair<int, string[]> kv in KnownTitles)
                foreach (string t in kv.Value)
                    if (t == title) return kv.Key;
            return 0;
        }

        private static string TagText(GameItem it, string key)
        {
            TagState t = it.GetTagReadonly(key);
            return t != null ? (t.GetString() ?? "") : "";
        }





        internal static int RewriteOldPages()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return 0;
            List<GameItem> all = e.GetAllItems();
            if (all == null) return 0;
            int changed = 0;
            foreach (GameItem it in new List<GameItem>(all))
            {
                if (it == null || it.identifier != "tutorial_page") continue;
                string old = TagText(it, "TUTORIAL_PAGE_TITLE");
                int page = PageOfTitle(old);
                if (page == 0) continue;
                string title = PageTitle(page), body = PageBody(page, RunSession.Config), sign = Signature();
                if (old == title && it.name == title && TagText(it, "TUTORIAL_PAGE_BODY") == body && TagText(it, "TUTORIAL_PAGE_SIGNATURE") == sign) continue;
                IntelHelper.InitTutorialPage(it, title, body, sign);
                it.name = title;
                changed++;
                ProbeLog.Line("[导师笔记] 读档换字：「" + old + "」→「" + title + "」（uniqueId " + it.uniqueId + "）");
            }
            return changed;
        }


        public static GameItem MakeScarf() { return DirectoryMaster.Item(Rules.Repute.HeadscarfId, true); }





        public static bool Place(GameItem page)
        {
            if (page == null || PlayerStore.Instance == null) return false;
            return PlayerStore.Instance.TryAddDirectSellingItemToTable(page, true);
        }





        internal static int PlaceFolder(int given, string why)
        {
            if ((given & FolderBit) != 0) return given;
            bool ok = false;
            ProbeLog.Try("放夜行文件夹", () => ok = Place(DirectoryMaster.Item(Folder.Id, true)));
            ModHelper.SetModDataBool(NightRunMod.Id, FolderOwedKey, !ok);
            if (ok) given |= FolderBit;
            ProbeLog.Line("[导师] " + why + "：夜行文件夹" + (ok ? " 放上了柜台" : " 没放上（柜台放不下，原版已销毁这一件），下一个早上再放"));
            return given;
        }


        internal static int PlacePages(int want, int given, string why)
        {
            foreach (int p in new[] { PageNight, PageFight, PageGear, PageStealth, PageWitness, PageSupply, PageDrugs, Scarf, GuaranteeBit })
            {
                if ((want & p) == 0 || (given & p) != 0) continue;
                bool ok = false;
                int pp = p;
                ProbeLog.Try("放笔记 " + PageTitle(p), () => ok = Place(pp == Scarf ? MakeScarf() : pp == GuaranteeBit ? DirectoryMaster.Item(Guarantee.Id, true) : MakePage(pp)));
                if (ok) given |= p;
                string bm = "";
                if (pp == GuaranteeBit) { StoreReputation r = Guarantee.BlackMarket(); bm = "（黑市声望 " + (r != null ? r.GetReputation().ToString() : "读不到") + "）"; }
                ProbeLog.Line("[导师] " + why + "：" + PageTitle(p) + (ok ? " 放上了柜台" : " 没放上（柜台放不下，原版已销毁这一件），下一个早上再放") + bm);
            }
            return given;
        }





        public static bool ShouldVisit(bool storyOn, bool afterhoursIntroduced, int day, bool mentorDone, bool playedBefore)
        {
            return storyOn && afterhoursIntroduced && day >= VisitDay && !VanillaMentorDay(day) && !mentorDone && !playedBefore;
        }




        public static bool VanillaMentorDay(int day)
        {
            return day == 1 || day == 2 || day == 3 || day == 5 || day == 7 || day == 8;
        }


        public static bool Discovered(bool noMentor, bool mentorDone, bool playedBefore)
        {
            return noMentor || mentorDone || playedBefore;
        }



        public static int WantedPages(bool noMentor, bool mentorDone, bool playedBefore, bool denSeen)
        {
            if (!(mentorDone || noMentor || playedBefore)) return 0;
            return PageNight | PageFight | Kit282 | GuaranteeBit | (denSeen ? PageSupply | PageDrugs : 0);
        }




        public static bool NoMentor()
        {
            PlayerStore ps = PlayerStore.Instance;
            return ps != null && (ps.skipIntro || !ps.enableStoryClient);
        }

        public static bool MentorDone() { return ModHelper.GetModDataBool(NightRunMod.Id, MentorKey, false); }





        public static bool PlayedBefore()
        {
            List<string> keys = ModHelper.GetModDataKeys(NightRunMod.Id);
            if (keys == null) return false;
            foreach (string k in keys) if (PlayKey(k)) return true;
            return false;
        }

        public static bool PlayKey(string k)
        {
            if (string.IsNullOrEmpty(k)) return false;
            return k.EndsWith(".alert") || k == "loadout" || k == "nightrun.den_seen" || k == "nightrun.needs_intro" || k == RunSession.ScavKey || k == RunSession.Tier1Key || k == WentKey;
        }


        public static bool StationShown() { return NightRunMod.Dev || StationShownNow(); }


        public static bool StationShownNow()
        {
            if (PlayerStore.Instance == null) return true;
            return Discovered(NoMentor(), MentorDone(), PlayedBefore());
        }




        public static void OnGenerateCustomer(StoreClientManager mgr)
        {
            ProbeLog.Try("导师上不上门", () =>
            {
                if (mgr == null || PlayerStore.Instance == null || StoreStation.Instance == null) return;
                if (DevAutoTest.Active) return;
                PlayerStore ps = PlayerStore.Instance;
                int day = StoreStation.Instance.dayCounter;
                bool force = DevForceVisit;
                bool should = ShouldVisit(ps.enableStoryClient && !ps.skipIntro, ps.isAfterhoursIntroduced, day, MentorDone(), PlayedBefore());
                if (!should && !force) return;
                DevForceVisit = false;
                if (mgr.clientStack != null)
                    foreach (StoreClient c in mgr.clientStack)
                        if (c != null && c.identifier == ClientId) return;
                mgr.AddClient(CreateClient());
                ProbeLog.Line("[导师] 第 " + day + " 天排进顾客队伍" + (force ? "（开发：强行）" : ""));
                ProbeLog.Flush();
            });
        }


        public static void OnShutterOpened()
        {
            ProbeLog.Try("早上的导师笔记", () =>
            {
                if (PlayerStore.Instance == null || DevAutoTest.Active) return;
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                int want = WantedMorning(WantedPages(NoMentor(), MentorDone(), PlayedBefore(), RunSession.DenSeen()), day);
                int given = ModHelper.GetModDataInt(NightRunMod.Id, NotesKey, 0);
                if (ModHelper.GetModDataBool(NightRunMod.Id, ScarfLostKey, false))
                {

                    given &= ~Scarf;
                    ModHelper.SetModDataBool(NightRunMod.Id, ScarfLostKey, false);
                    ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, given);
                    ProbeLog.Line("[导师] 头巾丢了，这个早上再放一条");
                }
                if (ModHelper.GetModDataBool(NightRunMod.Id, FolderOwedKey, false))
                {
                    given = PlaceFolder(given, "早上开卷帘门");
                    ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, given);
                    ProbeLog.Flush();
                }
                if ((want & ~given) == 0) return;
                int after = PlacePages(want, given, "早上开卷帘门");
                ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, after);
                ProbeLog.Flush();
            });
        }


        public static void NoteDeparted()
        {
            if (DevInspect.Running) return;
            ModHelper.SetModDataBool(NightRunMod.Id, WentKey, true);
        }


        public static void DevVisit()
        {
            PlayerStore ps = PlayerStore.Instance;
            StoreClientManager mgr = ps != null ? ps.storeClientManager : null;
            if (mgr == null) { DevForceVisit = true; ProbeLog.Line("[导师] 开发：没有顾客队伍，下一个早上来"); return; }
            mgr.TryAddClient(CreateClient(), true);
            ProbeLog.Line("[导师] 开发：排进顾客队伍");
        }
    }
}
