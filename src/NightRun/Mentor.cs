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

        public const int PageNight = 1, PageFight = 2, PageSupply = 4;


        public const int PageDrugs = 256;





        public const int Scarf = 8, PageStealth = 16, PageWitness = 32, PageGear = 64, Kit282 = Scarf | PageStealth | PageWitness | PageGear;





        public const int GuaranteeBit = 128;


        private sealed class Chapter
        {
            public readonly int Bit;
            public readonly string Title, Group;
            public readonly Func<RulesConfig, string> Body;
            public Chapter(int bit, string title, Func<RulesConfig, string> body, string group) { Bit = bit; Title = title; Body = body; Group = group; }
        }

        private const string Depart = "nightrun.handbook.group_depart", Reference = "nightrun.handbook.group_ref";






        private static readonly Chapter[] Chapters =
        {
            new Chapter(PageNight, "nightrun.mentor.page_night_title", c => Loc.T("nightrun.mentor.page_night_body", Hail()), Depart),
            new Chapter(PageFight, "nightrun.mentor.page_fight_title", c =>

                Loc.T(Battle.SneakMul(c) == 2 ? "nightrun.mentor.page_fight_body" : "nightrun.mentor.page_fight_body_mult",
                    c.ActionPoints, c.CostAttack, c.CostOther, Battle.SneakMul(c), Battle.PistolShotAp(c), Battle.RifleSingleAp(c), Loc.T("nightrun.mentor.para_pain")), Depart),
            new Chapter(PageSupply, "nightrun.mentor.page_supply_title", c => Loc.T("nightrun.mentor.page_supply_body", c.CostOther), Depart),
            new Chapter(PageStealth, "nightrun.mentor.page_stealth_title", c => Loc.T("nightrun.mentor.page_stealth_body", Hail()), Reference),

            new Chapter(PageWitness, "nightrun.mentor.page_witness_title", c => Loc.T("nightrun.mentor.page_witness_body", -c.RepTripMax, c.RepQuietLossCap(), c.RepNoWitnessPct), Reference),
            new Chapter(PageGear, "nightrun.mentor.page_gear_title", c => Loc.T("nightrun.mentor.page_gear_body", Battle.CareTierPct(c.CareCleanFrom), Battle.CareTierPct(c.CareHeavyBelow)), Reference),

            new Chapter(PageDrugs, "nightrun.mentor.page_drug_title", c => Loc.T("nightrun.mentor.page_drug_body", c.DreamDustSafeLayers, c.OxymoSafeLayers, c.FantaSafeLayers), Reference),
        };

        private static string Hail() { return Loc.T("nightrun.mentor.para_hail"); }

        private static Chapter ChapterOf(int bit) { return Array.Find(Chapters, c => c.Bit == bit); }


        public static string GroupOf(int bit) { Chapter c = ChapterOf(bit); return c != null ? Loc.T(c.Group) : null; }


        public const int HandbookBit = 1024;





        public const string CheckKey = "nightrun.handbook_check";


        public static int[] ChaptersOf(int given)
        {
            var list = new List<int>();
            foreach (Chapter c in Chapters) if ((given & c.Bit) != 0) list.Add(c.Bit);
            return list.ToArray();
        }

        public static int[] GivenChapters() { return ChaptersOf(ModHelper.GetModDataInt(NightRunMod.Id, NotesKey, 0)); }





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
            int want = WantedPages(false, true, false, false);
            given = GiveHandbook(want, given, "导师第 8 句");
            given = PlacePages(want, given, "导师第 8 句");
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
            Chapter c = ChapterOf(page);
            if (c != null) return Loc.T(c.Title);
            if (page == Scarf) return Loc.T("nightrun.rep.headscarf_name");
            if (page == GuaranteeBit) return Loc.T("nightrun.guarantee.name");
            return "";
        }


        public static string PageBody(int page, RulesConfig c)
        {
            Chapter ch = ChapterOf(page);
            return ch != null ? ch.Body(c) : "";
        }


        public static string Signature() { return GameText.UI("intel_mentor_signature"); }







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

        private static string TitleTag(GameItem page)
        {
            TagState t = page.GetTagReadonly("TUTORIAL_PAGE_TITLE");
            return t != null ? (t.GetString() ?? "") : "";
        }


        public static bool Collectable(GameItem it)
        {
            return it != null && it.identifier == "tutorial_page" && PageOfTitle(TitleTag(it)) != 0 && !GeneralHelper.HasCustomName(it);
        }


        private static string WhereIs(EmporiumEntry e, GameItem page)
        {
            GameItem box = ItemPlaces.Holder(page);
            if (box != null) return "在 " + box.identifier + " 里";
            GameInventory inv = page.parentInventory;
            if (inv == null) return "不在任何格子里";
            if (inv == e.frontInvinvElement) return "前台柜台";
            if (inv == e.backInvinvElement) return "后台柜台";
            if (inv == e.invElement) return "店里的库存";
            return "格子 " + inv.identifier;
        }






        internal static int CollectPages()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return 0;
            List<GameItem> all = ItemPlaces.List(PlaceRules.MentorPapers);
            var pages = new List<GameItem>();
            var folders = new List<GameItem>();
            foreach (GameItem it in all)
            {
                if (it == null) continue;
                if (it.identifier == Folder.Id) { folders.Add(it); continue; }
                if (it.identifier != "tutorial_page") continue;
                GameItem page = it;
                ProbeLog.Try("认导师笔记", () =>
                {
                    bool take = Collectable(page);
                    if (take) pages.Add(page);
                    ProbeLog.Line("[导师笔记] " + (take ? "收走" : "不动（认不出标题，或改过名）") + "：「" + TitleTag(page) + "」，" + WhereIs(e, page) + "（uniqueId " + page.uniqueId + "）");
                });
            }

            var spare = new List<GameItem>();
            foreach (GameItem folder in folders)
            {
                GameItem f = folder;
                ProbeLog.Try("看夜行文件夹里面", () => { if (OnlyOurPages(f)) spare.Add(f); });
            }
            int gone = 0;
            foreach (GameItem page in pages)
            {
                GameItem p = page;
                ProbeLog.Try("收走导师笔记", () => { p.Destroy(); gone++; });
            }
            foreach (GameItem folder in spare)
            {
                GameItem f = folder;
                ProbeLog.Try("收走夜行文件夹", f.Destroy);
            }
            ProbeLog.Line("[导师笔记] 收走纸页 " + gone + " / " + pages.Count + " 张；夜行文件夹 " + folders.Count + " 个，收走 " + spare.Count + " 个");
            return gone;
        }

        private static bool OnlyOurPages(GameItem folder)
        {
            if (folder.contentWindow == null || GeneralHelper.HasCustomName(folder)) return false;
            var grids = GraphUtils.FindAllChildrenType<GameInventory>(folder.contentWindow);
            if (grids == null || grids.Count == 0) return false;
            foreach (GameInventory g in grids)
            {
                if (g == null || g.childItems == null) return false;
                foreach (GameItem it in g.childItems) if (it != null && !Collectable(it)) return false;
            }
            return true;
        }


        public static GameItem MakeScarf() { return DirectoryMaster.Item(Rules.Repute.HeadscarfId, true); }





        public static bool Place(GameItem page)
        {
            if (page == null || PlayerStore.Instance == null) return false;
            return PlayerStore.Instance.TryAddDirectSellingItemToTable(page, true);
        }





        internal static int GiveHandbook(int want, int given, string why)
        {
            int chapters = 0;
            foreach (Chapter c in Chapters) chapters |= c.Bit;
            int fresh = want & chapters & ~given;
            if ((given & HandbookBit) == 0)
            {
                if (((want | given) & chapters) == 0) return given;
                bool ok = false;
                ProbeLog.Try("放夜行手册", () => ok = Place(DirectoryMaster.Item(Handbook.Id, true)));
                ProbeLog.Line("[导师] " + why + "：夜行手册" + (ok ? " 放上了柜台" : " 没放上（柜台放不下，原版已销毁这一件），下一个早上再放"));
                if (!ok) return given;
                ModHelper.SetModDataBool(NightRunMod.Id, CheckKey, true);

                ProbeLog.Try("收旧纸页", () => { if (CollectPages() > 0) Toast.Info(Loc.T("nightrun.handbook.toast_collected")); });
                return given | HandbookBit | fresh;
            }
            if (fresh != 0)
            {
                var names = new List<string>();
                foreach (int c in ChaptersOf(fresh)) names.Add(PageTitle(c));
                Toast.Info(Loc.T("nightrun.handbook.toast_new", string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray())));
                ProbeLog.Line("[导师] " + why + "：手册新增 " + string.Join("、", names.ToArray()));
            }
            return given | fresh;
        }


        internal static int PlacePages(int want, int given, string why)
        {
            foreach (int p in new[] { Scarf, GuaranteeBit })
            {
                if ((want & p) == 0 || (given & p) != 0) continue;
                bool ok = false;
                int pp = p;
                ProbeLog.Try("放 " + PageTitle(p), () => ok = Place(pp == Scarf ? MakeScarf() : DirectoryMaster.Item(Guarantee.Id, true)));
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
                given = LookForHandbook(given);
                int after = GiveHandbook(want, given, "早上开卷帘门");
                after = PlacePages(want, after, "早上开卷帘门");
                ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, after);
                ProbeLog.Flush();
            });
        }


        internal static void ForgetGiven(int bit) { ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, ModHelper.GetModDataInt(NightRunMod.Id, NotesKey, 0) & ~bit); }


        internal static int LookForHandbook(int given)
        {
            if (!ModHelper.GetModDataBool(NightRunMod.Id, CheckKey, false) || EmporiumEntry.Instance == null) return given;
            bool gone = (given & HandbookBit) != 0 && ItemPlaces.Ask(PlaceRules.MentorPapers, "手册在不在").First(it => it.identifier == Handbook.Id) == null;
            ModHelper.SetModDataBool(NightRunMod.Id, CheckKey, false);
            if (!gone) return given;
            ProbeLog.Line("[导师] 手册哪儿都没有（柜台上没拿走，或倒下丢了），这个早上再放一本");
            given &= ~HandbookBit;
            ModHelper.SetModDataInt(NightRunMod.Id, NotesKey, given);
            return given;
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
