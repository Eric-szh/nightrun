using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightRun.Rules;

namespace NightRun
{








    internal static class UpdateNotice
    {

        internal static readonly string[] Versions = { "0_3_9", "0_3_8","0_3_7_1", "0_3_7", "0_3_6_1", "0_3_6", "0_3_5_3", "0_3_5_2","0_3_5_1", "0_3_5","0_3_4_1", "0_3_4", "0_3_3_1", "0_3_3", "0_3_2_1", "0_3_2","0_3_1", "0_3_0_2","0_3_0_1", "0_3_0","0_2_2_3","0_2_2_2", "0_2_2_1", "0_2_2", "0_2_1","0_2_0_1", "0_2_0", "0_1_8_1", "0_1_8", "0_1_7_1", "0_1_7", "0_1_6_1", "0_1_6", "0_1_5", "0_1_4", "0_1_3", "0_1_0" };


        internal const string SeenFile = "notice.txt";

        internal const string OffFile = "notice_off.txt";


        internal static string ModVersion = "";

        private static PaperUI _paper;




        private const float PaperW = 314f, Left = 40f, Right = 24f;
        private const float BodyW = PaperW - Left - Right;
        private const float HeaderY = 14f, TitleY = 34f, TabY = 58f, TabH = 15f, TabGap = 2f, BodyGap = 5f, BodyBottom = 16f;
        private const int MinTabsPerRow = 7, MaxTabRows = 5;


        internal static int TabsPerRowFor(int count) { return Math.Max(MinTabsPerRow, (count + MaxTabRows - 1) / MaxTabRows); }

        public static bool IsOpen { get { return _paper != null && _paper.IsAlive && _paper.IsVisible; } }

        public static int Page { get { return IsOpen ? _paper.CurrentPage : -1; } }

        internal static PaperUI DevPaper { get { return _paper; } }


        internal static string Dotted(string v) { return v.Replace('_', '.'); }


        internal static string TitleOf(string v) { return Loc.T(KeyPrefix + v + ".title"); }


        internal static string TabOf(string v) { return Loc.T(KeyPrefix + v + ".tab"); }


        private const string KeyPrefix = "nightrun.notice.";


        internal static List<string> Lines(string v)
        {
            var list = new List<string>();
            for (int i = 1; i < 20; i++)
            {
                string key = KeyPrefix + v + "." + i;
                string s = Loc.T(key);
                if (string.IsNullOrEmpty(s) || s == key) break;
                list.Add(s);
            }
            return list;
        }




        public static void OnGameLoaded()
        {
            if (NightRunMod.Dev && DevAutoTest.Active) { ProbeLog.Line("[公告] 无人测试在跑，不自己弹"); return; }

            if (TestMachine()) { ProbeLog.Line("[公告] 有 " + OffFile + "（测试机），不自己弹"); return; }
            AutoPop("读档后");
        }


        internal static bool TestMachine()
        {
            string off = null;
            ProbeLog.Try("公告：看测试开关", () => off = ModHelper.ReadModDataFileText(NightRunMod.Id, OffFile));
            return !string.IsNullOrEmpty(off);
        }


        internal static void AutoPop(string why)
        {
            string seen = ReadSeen();
            if (seen == ModVersion) { ProbeLog.Line("[公告] 版本 " + ModVersion + " 看过了，不弹（" + why + "）"); return; }
            ProbeLog.Line("[公告] 看过的是「" + seen + "」，现在 " + ModVersion + "，1.5 秒后弹（" + why + "）");
            ModHelper.Delay(NightRunMod.Id, 1.5f, () => ProbeLog.Try("公告：自己弹出", () =>
            {
                if (!Open(0, why)) return;
                WriteSeen(ModVersion);


                PaperUI p = _paper;
                if (p != null) p.Closed += closed => ProbeLog.Try("公告：关上后放册子", () => GiveBook(why + "，关上公告后"));
            }));
        }

        private static string GridInfo(string name, GameGridInventory g)
        {
            if (g == null) return name + " 没有";
            int n = g.childItems != null ? g.childItems.Count : -1;
            string first = "";
            if (g.childItems != null) foreach (GameItem it in g.childItems) if (it != null) { first = it.identifier + "（" + (it is GameItemElement ? DrawInfo((GameItemElement)it) : "非画面元素") + "）"; break; }
            return name + " " + n + " 件" + (first.Length > 0 ? "，头一件 " + first : "");
        }

        private static string DrawInfo(GameItemElement el)
        {
            RectTransform rt = null;
            try { rt = el.rectTransform; } catch (Exception) { }
            if (rt == null) return "没有矩形";
            return "显示 " + rt.gameObject.activeInHierarchy + "，大小 " + rt.rect.width + "×" + rt.rect.height + "，世界位置 " + rt.position + "，缩放 " + rt.lossyScale.x;
        }


        private static void ProbeBook(GameItem book)
        {
            ModHelper.Delay(NightRunMod.Id, 2f, () => ProbeLog.Try("公告：册子探针", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                GameInventory parent = book.parentInventory;
                GameGridInventory counter = parent as GameGridInventory;
                bool inCounter = e != null && (parent == e.backInvinvElement || parent == e.invElement || parent == e.frontInvinvElement);
                GameItemElement el = book as GameItemElement;
                string draw = el == null ? "不是画面元素（" + book.GetType().Name + "）" : "画面元素 " + DrawInfo(el);

                string other = "";
                if (counter != null && counter.childItems != null)
                    foreach (GameItem it in counter.childItems)
                        if (it != null && it != book) { GameItemElement oe = it as GameItemElement; other = it.identifier + " " + (oe == null ? "不是画面元素（" + it.GetType().Name + "）" : DrawInfo(oe)); break; }
                ProbeLog.Line("[公告] 册子 2 秒后：编号 " + book.uniqueId + "，在柜台格子里 " + inCounter + "，所在格子 " + (parent == null ? "（无）" : parent.ToString()) + (e != null && parent == e.backInvinvElement ? "（后台柜台）" : e != null && parent == e.invElement ? "（店里的库存）" : e != null && parent == e.frontInvinvElement ? "（前台桌子）" : "") + "，上层 " + (book.parents != null ? book.parents.Count : -1) + " 个；" + draw + "；对照柜台上 " + other);
                ProbeLog.Flush();
            }));
        }




        internal const string BookId = "nightrun.notice_book";

        private const string BookGivenKey = "notice_book_given";






        public static void RegisterItem(ModItemDirectory dir)
        {
            if (dir == null) return;
            dir.Add(BookId, MakeBook);
            ProbeLog.Line("[物品] 注册了 " + BookId);
        }

        internal static GameItem MakeBook()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(BookId);
            item.SetSpriteAndShape("Items/items_misc", "manual1");
            item.name = Loc.T("nightrun.notice.book_name");
            item.shortDescription = Loc.T("nightrun.notice.book_desc");
            item.EnableTag("DOCUMENT");
            item.SetGameItemType("DOCUMENT");
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag("GUIDE_PAPER_TAG");
            BookHelper.InitPaperGuide(item);
            item.unitValue = 50;
            item.canActivateSlotItemFunc = (it, inv, slot) => HealthData.CanRead();
            item.mayActivateSlotItemFunc = (it, inv, slot) => HealthData.CanRead();
            item.onActivateSlotItemFunc = (it, inv, slot) => ProbeLog.Try("公告：双击册子", () => Open(0, "双击册子"));
            return item;
        }







        public static void OnShutterOpened()
        {
            ProbeLog.Try("早上补放公告册子", () =>
            {
                if (PlayerStore.Instance == null || DevAutoTest.Active) return;
                if (TestMachine()) return;
                MorningBook("早上开卷帘门");
            });
        }


        internal static void MorningBook(string why)
        {
            if (ModHelper.GetModDataBool(NightRunMod.Id, BookGivenKey)) return;
            GiveBook(why, true);
        }





        internal static void GiveBook(string why, bool morning = false)
        {
            if (ModHelper.GetModDataBool(NightRunMod.Id, BookGivenKey)) { ProbeLog.Line("[公告] 这个存档给过册子，不再放（" + why + "）"); return; }


            GameItem book = DirectoryMaster.Item(BookId, true);
            if (book == null) { ProbeLog.Line("!! 公告：册子造不出来（" + BookId + " 没登记进物品目录？）"); return; }
            if (morning)
            {
                bool placed = Mentor.Place(book);
                if (placed) ModHelper.SetModDataBool(NightRunMod.Id, BookGivenKey, true);
                ProbeLog.Line("[公告] 册子放上前台柜台：" + (placed ? "放上了" : "柜台放不下（原版已销毁这一本），下一个早上再放") + "，编号 " + book.uniqueId + "（" + why + "）");
                ProbeLog.Flush();
                return;
            }



            EmporiumEntry e = EmporiumEntry.Instance;
            GameGridInventory back = e != null ? e.backInvinvElement : null;
            string where = "后台柜台";
            if (e != null)
                ProbeLog.Line("[公告] 放册子前：" + GridInfo("后台 backInvinvElement", e.backInvinvElement) + "；" + GridInfo("后台柜台 backInvinvElementCounter", e.backInvinvElementCounter) + "；" + GridInfo("前台 frontInvinvElement", e.frontInvinvElement));
            if (back != null)
            {
                try { int r = GraphUtils.TryAcceptAll(back, book, -1); ProbeLog.Line("[公告] 放后台 backInvinvElement 返回 " + r + "，所在格子 " + (book.parentInventory == back)); }
                catch (Exception ex) { ProbeLog.Line("[公告] 册子放后台柜台出错：" + ex.GetType().Name + ": " + ex.Message); }
            }
            bool ok = back != null && book.parentInventory == back;


            GameGridInventory store = e != null ? e.invElement : null;
            if (!ok && store != null)
            {
                where = "店里的库存（后台柜台放不下）";
                try { int r = GraphUtils.TryAcceptAll(store, book, -1); ProbeLog.Line("[公告] 放店里的库存 invElement 返回 " + r + "，所在格子 " + (book.parentInventory == store)); }
                catch (Exception ex) { ProbeLog.Line("[公告] 册子放店里的库存出错：" + ex.GetType().Name + ": " + ex.Message); }
                ok = book.parentInventory == store;
            }
            if (!ok) { where = "前台桌子（后台柜台、店里的库存都放不下，下次开门看得到）"; ok = Mentor.Place(book); }
            if (ok) ModHelper.SetModDataBool(NightRunMod.Id, BookGivenKey, true);
            ProbeBook(book);
            ProbeLog.Line("[公告] 册子放上柜台：" + (ok ? "放上了" + where : "后台柜台、前台桌子都放不下，下次弹出再放") + "，编号 " + book.uniqueId + "（" + why + "）");
            ProbeLog.Flush();
        }


        internal static void DevForgetBook() { ModHelper.SetModDataBool(NightRunMod.Id, BookGivenKey, false); }

        internal static string ReadSeen()
        {
            string s = null;
            ProbeLog.Try("公告：读看过的版本", () => s = ModHelper.ReadModDataFileText(NightRunMod.Id, SeenFile));
            return (s ?? "").Trim();
        }

        internal static void WriteSeen(string v)
        {
            ProbeLog.Try("公告：记下看过的版本", () => ModHelper.WriteModDataFileText(NightRunMod.Id, SeenFile, v ?? ""));
        }




        public static bool Open(int page, string why)
        {
            Close();
            PaperUI p = Build();
            if (p == null) return false;
            p.Show();
            ProbeLog.Try("公告：换上原版的图", () => Skin(p));
            int n = p.PageCount;
            int to = Math.Max(0, Math.Min(page, n - 1));
            if (to != p.CurrentPage) p.FlipTo(to);
            _paper = p;
            ProbeLog.Line("[公告] 打开（" + why + "），" + n + " 页，翻到第 " + (to + 1) + " 页");
            ProbeLog.Flush();
            return p.IsVisible;
        }

        public static void Close()
        {
            PaperUI p = _paper;
            _paper = null;
            if (p != null && p.IsAlive) ProbeLog.Try("公告：关上", p.Close);
        }


        internal static void Flip(int i)
        {
            if (_paper == null || !_paper.IsAlive) return;
            ProbeLog.Try("公告：翻页", () => _paper.FlipTo(i));
            ProbeLog.Line("[公告] 翻到第 " + (i + 1) + " 页（" + Dotted(Versions[Math.Max(0, Math.Min(i, Versions.Length - 1))]) + "）");
            ProbeLog.Flush();
        }

        private static PaperUI Build()
        {
            if (CustomUIManager.Instance == null || !CustomUIManager.HasLayer(PaperUI.LAYER))
            {
                ProbeLog.Line("!! 公告：没有纸面那一层（不在店里的场景），不开");
                return null;
            }
            PaperUI p = PaperUI.Create("update_notice", "notebook_manual", 0f, 0f, NightRunMod.Id);
            p.SetChrome(true, true, false, false);
            string header = Loc.T("nightrun.notice.header");
            int count = Versions.Length;
            int tabsPerRow = TabsPerRowFor(count);
            int rows = (count + tabsPerRow - 1) / tabsPerRow;
            int perRow = Math.Min(count, tabsPerRow);
            float tabW = (BodyW - TabGap * (perRow - 1)) / perRow;
            float bodyY = TabY + rows * (TabH + TabGap) + BodyGap;
            for (int i = 0; i < count; i++)
            {
                string v = Versions[i];
                p.AddPage(Dotted(v));
                p.AddText(0f, HeaderY, PaperW, 18f, header, "header", "header_" + i, "center");

                if (p.Last != null) p.Last.color = "#355271";
                p.AddText(0f, TitleY, PaperW, 18f, TitleOf(v), "title", "title_" + i, "center");
                for (int j = 0; j < count; j++)
                {
                    int row = j / tabsPerRow, col = j % tabsPerRow;
                    float x = Left + col * (tabW + TabGap), y = TabY + row * (TabH + TabGap);
                    string label = TabOf(Versions[j]);
                    if (j == i)
                    {

                        p.AddText(x, y, tabW, TabH, label, "label", "tab_" + i + "_" + j, "center");
                        SetSize(p, 7f);
                        p.AddLine(x + 2f, y + TabH, x + tabW - 2f, y + TabH, 1.5f, "", "none", "tabline_" + i + "_" + j);
                    }
                    else
                    {
                        int to = j;
                        p.AddButton(x, y, tabW, TabH, label, () => Flip(to), "tab_" + i + "_" + j);
                        SetSize(p, 7f);
                    }
                }
                string flow = "body_" + i;
                p.AddFlow(Left, bodyY, BodyW, 402f - bodyY - BodyBottom, flow, 7f, "left");
                foreach (string line in Lines(v)) p.AddFlowText(flow, line, "body");
            }
            return p;
        }







        private static void Skin(PaperUI p)
        {
            var have = new Dictionary<string, Sprite>();
            MultiPageUIManager mp = MultiPageUIManager.Instance;
            GameObject book = mp != null ? mp.panel : null;
            if (book != null)
            {
                Image own = book.GetComponent<Image>();
                if (own != null && own.sprite != null) have[own.sprite.name] = own.sprite;
                foreach (Transform t in book.transform)
                {
                    Image im = t.GetComponent<Image>();
                    if (im != null && im.sprite != null && !have.ContainsKey(im.sprite.name)) have[im.sprite.name] = im.sprite;
                }
            }
            var missing = new List<string>();
            Image bg = p.Root != null ? p.Root.GetComponent<Image>() : null;
            Put(bg, have, "notebook_manual", missing);
            CustomUIElement close = p.Get("close"), zoom = p.Get("zoom");
            Put(close != null ? close.image : null, have, "paper_buttons_close1", missing);
            Put(zoom != null ? zoom.image : null, have, "paper_buttons_screen_0", missing);


            Nudge(close, -6f, 10f);
            Nudge(zoom, -6f, 10f);
            int tabs = 0;
            if (p.Root != null)
                foreach (Button b in p.Root.GetComponentsInChildren<Button>(true))
                {
                    if (b.gameObject.name.IndexOf("tab_", StringComparison.Ordinal) < 0) continue;
                    Image im = b.targetGraphic as Image;
                    if (im != null) im.color = new Color(1f, 1f, 1f, 0f);
                    TMPro.TMP_Text label = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                    if (label != null) label.color = TabInk;
                    tabs++;
                }
            ProbeLog.Line("[公告] 换图：原版指南本上找到 " + have.Count + " 张，" + (missing.Count == 0 ? "纸、关闭、放大都换上了" : "没换上 " + string.Join("、", missing.ToArray())) + "；页签按钮 " + tabs + " 个藏了底图");
        }


        private static void Nudge(CustomUIElement e, float dx, float dy)
        {
            RectTransform rt = e != null ? e.Rect : null;
            if (rt == null || rt.rect.width < 1f) return;
            float k = rt.rect.width / 28f;
            rt.anchoredPosition += new Vector2(dx * k, -dy * k);
        }

        private static void Put(Image im, Dictionary<string, Sprite> have, string name, List<string> missing)
        {
            Sprite s;
            if (im == null || !have.TryGetValue(name, out s)) { missing.Add(name); return; }
            im.sprite = s;
            im.type = Image.Type.Simple;
            im.color = Color.white;
        }


        private static readonly Color TabInk = new Color(0.13f, 0.11f, 0.10f, 0.55f);


        private static void SetSize(PaperUI p, float size)
        {
            PaperElementData e = p.Last;
            if (e != null) e.fontSize = size;
        }
    }
}
