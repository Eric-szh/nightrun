using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{
    internal enum Deck { Upper, Lower }


    internal sealed class LocationCard
    {
        public string Id;

        public string Name { get { SiteDef s = Sites.ById(Id); return s != null ? s.Name : Id; } }

        public Deck Deck = Deck.Lower;
        public bool Sweep;
        public string Owner;
        public string[] LootTables;
        public int Tier;

        public Func<string> WhoText, DangersText, LootText, StoryText;
        public string Story { get { return StoryText != null ? StoryText() : ""; } }
        public string Who { get { return WhoText != null ? WhoText() : ""; } }
        public string Dangers { get { return DangersText != null ? DangersText() : ""; } }
        public string Loot { get { return LootText != null ? LootText() : ""; } }
        public int Rooms;
        public bool Built;

        public Func<bool> Gate;

        public Func<string> GateText;

        public bool Open { get { return Built && (Gate == null || Gate()); } }

        public bool Locked { get { return Built && !Open; } }
        public string Picture;



        public Color Ambient = Color.white;

        public Vector2 Focus = new Vector2(0.5f, 0.5f);
    }










    internal static partial class TargetBoard
    {
        public const string WindowId = "nightrun_board";


        private static LocationCard[] WithDistrict(LocationCard[] cards)
        {
            if (!NightRunRatDirector.HiveBoard.Enabled) return cards;
            try { return (LocationCard[])NightRunRatDirector.HiveBoard.Append(cards); }
            catch (Exception e)
            {
                NightRunRatDirector.Director.Warn("据点站牌加载失败 " + e.GetType().Name);
                return cards;
            }
        }

        private static LocationCard[] Cards => WithDistrict(BaseCards);

        private static LocationCard[] BaseCards
        {
            get
            {
                int day = Today();
                var open = new List<string>();
                var locked = new List<LocationCard>();
                foreach (LocationCard c in AllCards)
                {
                    if (c.Open) open.Add(c.Id);
                    else if (c.Locked) locked.Add(c);
                }

                int save = SaveSeed();
                string sig = string.Join(",", open.ToArray()) + "|" + DevShowSite + "|" + save;
                if (_tonightCards != null && _tonightDay == day && _tonightSig == sig) return _tonightCards;
                var list = new List<LocationCard>();
                List<string> drawn = Tonight.DrawSites(open, day, BoardSlots, save);

                if (NightRunMod.Dev && DevShowSite != null && open.Contains(DevShowSite) && !drawn.Contains(DevShowSite) && drawn.Count > 0)
                {
                    drawn[drawn.Count - 1] = DevShowSite;
                    drawn.Sort((a, b) => open.IndexOf(a).CompareTo(open.IndexOf(b)));
                }

                _closed = new HashSet<string>();
                foreach (string id in open)
                {
                    list.Add(ById(id));
                    if (!drawn.Contains(id)) _closed.Add(id);
                }

                list.AddRange(locked);

                if (_tonightDay != day)
                    for (int i = 0; i < list.Count; i++) if (list[i].Open && !_closed.Contains(list[i].Id)) { _selected = i; break; }
                _tonightCards = list.ToArray();
                _tonightDay = day;
                _tonightSig = sig;
                return _tonightCards;
            }
        }
        public const int BoardSlots = 3;
        private static HashSet<string> _closed = new HashSet<string>();


        public static bool Closed(LocationCard c)
        {
            if (c == null || !c.Open) return false;
            LocationCard[] _ = Cards;
            return _closed.Contains(c.Id);
        }


        public static bool CanGo(LocationCard c) { return c != null && c.Open && !Closed(c); }

        private static LocationCard[] _tonightCards;
        private static int _tonightDay = -1;
        private static string _tonightSig;


        public static void ForgetTonight() { _tonightCards = null; }

        private static readonly LocationCard[] AllCards =
        {
            new LocationCard
            {
                Id = "nightrun.rat_storage", Sweep = true, Tier = 0,
                WhoText = () => Loc.T("nightrun.board.rat_who"), DangersText = () => Loc.T("nightrun.board.rat_dangers"), LootText = () => Loc.T("nightrun.board.rat_loot"), StoryText = () => Loc.T("nightrun.board.rat_story"),

                LootTables = new[] { Sites.RatId },
                Rooms = 3, Built = true, Picture = "nr_card_rats",
                Focus = new Vector2(0.45f, 0.75f)
            },
            new LocationCard
            {
                Id = "nightrun.scav_camp", Sweep = false, Tier = 0, Owner = Factions.Lower,
                WhoText = () => Loc.T("nightrun.board.scav_who"), DangersText = () => Loc.T("nightrun.board.scav_dangers"), LootText = () => Loc.T("nightrun.board.scav_loot"), StoryText = () => Loc.T("nightrun.board.scav_story"),

                LootTables = new[] { Sites.ScavId },
                Rooms = 3, Built = true, Picture = "nr_card_scav",
                Focus = new Vector2(0.52f, 0.5f)
            },
            new LocationCard
            {
                Id = "nightrun.thieves_den", Sweep = true, Tier = 1,
                WhoText = () => Loc.T("nightrun.board.den_who"), DangersText = () => Loc.T("nightrun.board.den_dangers"), LootText = () => Loc.T("nightrun.board.den_loot"), StoryText = () => Loc.T("nightrun.board.den_story"),



                LootTables = new[] { Sites.DenId },
                Rooms = 4, Built = true, Picture = "nr_card_den",
                Focus = new Vector2(0.42f, 0.5f)
            },
            new LocationCard
            {

                Id = Sites.CartelId, Sweep = false, Tier = 1, Owner = Factions.BlackMarket,
                WhoText = () => Loc.T("nightrun.cartel.board_cartel_who"), DangersText = () => Loc.T("nightrun.cartel.board_cartel_dangers"), LootText = () => Loc.T("nightrun.cartel.board_cartel_loot"), StoryText = () => Loc.T("nightrun.cartel.board_cartel_story"),
                LootTables = new[] { Sites.CartelId },
                Rooms = 4, Built = true, Picture = "nr_card_cartel",
                Focus = new Vector2(0.5f, 0.5f)
            },
            new LocationCard
            {

                Id = Sites.UpperId, Deck = Deck.Upper, Sweep = true, Tier = 2,
                WhoText = () => Loc.T("nightrun.board.upper_who"), DangersText = () => Loc.T("nightrun.board.upper_dangers"), LootText = () => Loc.T("nightrun.board.upper_loot"), StoryText = () => Loc.T("nightrun.board.upper_story"),
                LootTables = new[] { Sites.UpperId },
                Rooms = 13, Built = true, Picture = "nr_card_upper",
                Focus = new Vector2(0.5f, 0.5f),

                Gate = Aftermath.UpperUnlocked,
                GateText = () => Loc.T("nightrun.run.ins_unlock_hint")
            },
        };


        public static List<string> ClosedNames()
        {
            var names = new List<string>();
            foreach (LocationCard c in Cards) if (Closed(c)) names.Add(c.Name);
            return names;
        }

        public static LocationCard ById(string id)
        {
            if (id == Sites.HiveId && NightRunRatDirector.Director.HiveAvailable)
                return NightRunRatDirector.HiveSite.Card();
            foreach (LocationCard c in AllCards) if (c.Id == id) return c;
            return null;
        }


        private static bool AlertAddsEnemies(LocationCard card)
        {
            SiteDef site = Sites.ById(card.Id);
            if (site == null || site.Maps == null) return false;
            foreach (RouteMapDef m in site.Maps) if (m.AlertOrder != null && m.AlertOrder.Length > 0) return true;
            return false;
        }

        public static LocationCard FirstOpen()
        {
            foreach (LocationCard c in Cards) if (CanGo(c)) return c;
            return null;
        }



        private static int Today()
        {
            return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
        }

        private const string SeedKey = "nightrun.world_seed";





        public static int SaveSeed()
        {
            if (DevAutoTest.Active || DevInspect.Running || StoreStation.Instance == null) return 0;
            int seed = ModHelper.GetModDataInt(NightRunMod.Id, SeedKey, 0);
            if (seed != 0) return seed;
            seed = UnityEngine.Random.Range(1, int.MaxValue);
            ModHelper.SetModDataInt(NightRunMod.Id, SeedKey, seed);
            ProbeLog.Line("[目标板] 这个存档的地点随机数 " + seed);
            return seed;
        }


        public static int ReadAlert(LocationCard card, RulesConfig cfg)
        {
            int stored = ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".alert", 0);
            int day = ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".alert_day", 0);
            return Economy.CurrentAlert(stored, day, Today(), cfg);
        }


        public static void RecordVisit(LocationCard card, int alertNow, RulesConfig cfg)
        {
            int after = Economy.AlertAfterVisit(alertNow, cfg);
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert", after);
            int day = Economy.AlertRecordDay(ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".alert_day", 0), Today());
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert_day", day);
            ProbeLog.Line("[目标板] " + card.Name + " 的戒备 " + alertNow + " → " + after + "，记在第 " + day + " 天");
        }


        public static void LockAlert(LocationCard card, RulesConfig cfg)
        {
            int day = Today() + cfg.AlertLockDays;
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert", cfg.AlertMax);
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert_day", day);
            ProbeLog.Line("[目标板] " + card.Name + " 的戒备锁在 " + cfg.AlertMax + " 档，第 " + day + " 天起照常回落");
        }




        public static List<string> ReadChallenge(LocationCard card)
        {
            if (NRD.DirectorHost.Native)
            {
                List<string> outcome = default;
                if (!NRD.HiveRead.Allow(card, ref outcome)) return outcome;
            }
            if (card == null) return new List<string>();
            string s = ModHelper.GetModData(NightRunMod.Id, card.Id + ".challenge", "");

            return ModHelper.GetModData(NightRunMod.Id, card.Id + ".challenge_v", "") == "2" ? Challenge.Parse(s) : Challenge.ParseOld(s);
        }


        public static void WriteChallenge(LocationCard card, IEnumerable<string> keys)
        {
            if (NRD.DirectorHost.Native && !NRD.HiveWrite.Allow(card)) return;
            if (card == null) return;
            string s = Challenge.Encode(keys);
            ModHelper.SetModData(NightRunMod.Id, card.Id + ".challenge", s);
            ModHelper.SetModData(NightRunMod.Id, card.Id + ".challenge_v", "2");
            ProbeLog.Line("[挑战] " + card.Name + " 记下：" + (s == "" ? "（无）" : s));
        }


        internal static bool BoardRect(out float x, out float y, out float w, out float h, out float k)
        {
            x = y = 0f; w = WinW; h = WinH; k = 1f;
            if (_holder == null || _holder.transform.childCount == 0) return false;
            var rt = _holder.transform.GetChild(0).Find("board") as RectTransform;
            if (rt == null) return false;
            x = rt.anchoredPosition.x;
            y = -rt.anchoredPosition.y;
            k = rt.localScale.x;
            return true;
        }




        public static readonly Dictionary<string, TonightKind> DevTonight = new Dictionary<string, TonightKind>();





        public static HashSet<string> TodayNews()
        {
            var ids = new HashSet<string>();
            ProbeLog.Try("读今天的报纸事件", () =>
            {
                StoreStation st = StoreStation.Instance;
                if (st != null && st.storeEventManager != null)
                    foreach (StoreEvent e in st.storeEventManager.GetActiveEvents())
                        if (e != null && !string.IsNullOrEmpty(e.identifier)) ids.Add(e.identifier);
            });
            ProbeLog.Try("读垃圾场新倒的垃圾", () => { if (ModHelper.IsAfterhourEventActive(Tonight.FreshDump)) ids.Add(Tonight.FreshDump); });
            return ids;
        }


        public static TonightKind TonightOf(LocationCard card, RulesConfig cfg, out string newsId)
        {
            if (NRD.DirectorHost.Native)
            {
                TonightKind outcome = default;
                newsId = default;
                if (!NRD.HiveBoardTonight.Allow(card, ref newsId, ref outcome)) return outcome;
            }
            newsId = null;
            if (card == null) return TonightKind.None;
            TonightKind forced;
            if (NightRunMod.Dev && DevTonight.TryGetValue(card.Id, out forced))
            {
                Tonight.Def d = Tonight.Of(forced);
                newsId = d != null && d.News != null ? d.News[0] : null;
                return forced;
            }
            return Tonight.Pick(card.Id, Today(), TodayNews(), cfg, out newsId, SaveSeed());
        }


        public static string TonightName(TonightKind k)
        {
            if (!NRD.DirectorHost.Native) return TonightNameBase(k);
            string outcome = TonightNameBase(k);
            NRD.NewsLabel.After(ref outcome);
            return outcome;
        }

        private static string TonightNameBase(TonightKind k)
        {
            string key = TonightPrefix + Tonight.KeyOf(k) + "_name";
            return k == TonightKind.None ? Loc.T("nightrun.board.tonight_none") : Loc.T(key);
        }


        public static string TonightTip(TonightKind k, string siteId, string newsId, RulesConfig cfg)
        {
            if (!NRD.DirectorHost.Native) return TonightTipBase(k, siteId, newsId, cfg);
            string outcome = TonightTipBase(k, siteId, newsId, cfg);
            NRD.NewsTip.After(siteId, ref outcome);
            return outcome;
        }

        private static string TonightTipBase(TonightKind k, string siteId, string newsId, RulesConfig cfg)
        {
            if (k == TonightKind.None) return null;

            bool rats = siteId == Sites.RatId && (k == TonightKind.Crowded || k == TonightKind.Sparse);

            bool cartelArmed = siteId == Sites.CartelId && k == TonightKind.Armed;
            string descKey = TonightPrefix + Tonight.KeyOf(k) + (rats ? "_rat_desc" : cartelArmed ? "_cartel_desc" : "_desc");

            string tip = k == TonightKind.Testing ? Loc.T(descKey, cfg.TonightHighVisionLoss, cfg.TonightHighHp) : Loc.T(descKey, TonightNumber(k, cfg));
            if (newsId == Tonight.FreshDump) tip += "\n" + Loc.T("nightrun.board.tonight_cause_dump");
            else if (!string.IsNullOrEmpty(newsId))
            {
                string newsKey = TonightPrefix + "news_" + newsId.ToLowerInvariant();
                tip += "\n" + Loc.T("nightrun.board.tonight_cause_news", Loc.T(newsKey));
            }
            return tip;
        }

        private const string TonightPrefix = "nightrun.board.tonight_";


        private static int TonightNumber(TonightKind k, RulesConfig c)
        {
            switch (k)
            {
                case TonightKind.Crowded: case TonightKind.Sparse: return c.TonightCrowd;
                case TonightKind.Armed: case TonightKind.NewGuns: return c.TonightArmed;
                case TonightKind.GunBuyers: return c.TonightGunsSold;
                case TonightKind.MobJustice: return c.TonightLynched;
                case TonightKind.Pickpockets: return c.TonightOut;
                case TonightKind.Barter: return c.TonightTraders;
                case TonightKind.Relief: return c.TonightReliefPeople;
                case TonightKind.FreshTrash: return c.TonightRats;
                case TonightKind.Blackout: case TonightKind.LowerBlackout: return c.DarkVisionLoss;
                case TonightKind.Packed: return c.TonightPackedGuards;
                default: return 0;
            }
        }














        public static void Close()
        {
            if (NRD.DirectorHost.Native) NRD.HiveBoardClose.Before();
            _token++;
            ProbeLog.Try("关挑战窗口", () => ChallengeWindow.Close(false));
            if (_holder != null)
            {
                try { UnityEngine.Object.Destroy(_holder); }
                catch (Exception e) { ProbeLog.Line("!! 关目标板出错: " + e.GetType().Name + ": " + e.Message); }
                ProbeLog.Line("[窗口] 关了 " + WindowId);
                WinReport.Closed("目标板");
                _holder = null;
                BagDock.ClearManual("目标板关了");
                BagDock.Sync("目标板关了");
            }
            _holder = null;
            _page = 0;
        }

        public static bool IsOpen { get { return _holder != null; } }

        private static int _selected;


        public static LocationCard Selected { get { return _selected >= 0 && _selected < Cards.Length ? Cards[_selected] : null; } }


        public static bool DevSelect(string id)
        {
            for (int i = 0; i < Cards.Length; i++) if (Cards[i].Id == id && !Closed(Cards[i])) { _selected = i; return true; }

            if (!NightRunMod.Dev || DevShowSite == id) return false;
            DevShowSite = id;
            ForgetTonight();
            ProbeLog.Line("[开发] 目标板今晚没抽到 " + id + "，换进来");
            for (int i = 0; i < Cards.Length; i++) if (Cards[i].Id == id) { _selected = i; return true; }
            return false;
        }


        public static string DevSelectClosed()
        {
            DevShowSite = null;
            ForgetTonight();
            for (int i = 0; i < Cards.Length; i++) if (Closed(Cards[i])) { _selected = i; return Cards[i].Id; }
            return null;
        }


        internal static string DevShowSite;


        private const float Pad = Ui.WinPad, Gap = 8f;
        private const float ListW = 240f, InfoW = 608f, SideW = 360f;
        private const float WinW = Pad + ListW + Gap + InfoW + Gap + SideW + Pad;
        private const float GoW = 420f;
        private const float SecTop = Ui.WinTop;
        private const float SecH0 = 578f;




        private static float _extraH;
        private static float SecH { get { return SecH0 + _extraH; } }


        private static int _page, _take, _pagedCount;
        private static float _pagedH;
        private const float PageScale = 0.85f;
        private const int MinPerPage = 3;

        internal static Action DevNextPage;
        internal static string DevPage = "";
        private static float BtnY { get { return SecTop + SecH + Gap; } }
        private const float BtnH = 36f;
        private static float WinH { get { return BtnY + BtnH + Pad; } }
        private const float BagGap = 6f;

        private static GameObject _holder;
        private static int _token;
        private static Action _rebuild;
        private static RectTransform _tip;
        private static string _devLayout = "";
        private static readonly List<string> _devTexts = new List<string>();
        private static readonly List<KeyValuePair<string, Action>> _devButtons = new List<KeyValuePair<string, Action>>();







        public static void Show(RulesConfig cfg, Action<LocationCard, int> onGo, Action<BoardSide> side, Action onSkip)
        {
            if (_selected < 0 || _selected >= Cards.Length) _selected = 0;
            _rebuild = () => Show(cfg, onGo, side, onSkip);
            bool was = _holder != null;
            _extraH = 0f;
            RectTransform win = null;
            float bagTop = 0f, bagMid = 0f, wx = 0f, wy = 0f, k = 1f;


            _take = int.MaxValue;
            for (int pass = 0; ; pass++)
            {
                if (_holder != null) UnityEngine.Object.Destroy(_holder);
                _holder = null;
                _token++;
                _devTexts.Clear();
                _devButtons.Clear();
                _pagedCount = 0;
                DevNextPage = null;
                DevPage = "";

                RectTransform design = Ui.Layer("nightrun_board", out _holder);
                if (design == null) return;
                if (pass == 0) BagDock.Sync("目标板");
                BagEdge(design, out bagTop, out bagMid);
                Spot(WinW, WinH, bagTop, bagMid, out wx, out wy, out k);
                win = Ui.Window(design, "board", wx, wy, WinW, WinH, Loc.T("nightrun.board.title"));
                win.localScale = new Vector3(k, k, 1f);

                LocationCard card = Cards[_selected];
                int alert = 0;
                if (card.Open) ProbeLog.Try("读戒备", () => alert = ReadAlert(card, cfg));
                if (pass == 0 && (!was || _devLast != card.Id)) ProbeLog.Line("[目标板] 看的是 " + card.Name + "：" + (CanGo(card) ? "能去，戒备 " + alert + " 档" : Closed(card) ? "今晚不开放" : "尚未开放"));
                _devLast = card.Id;

                const float listX = Pad, infoX = listX + ListW + Gap, sideX = infoX + InfoW + Gap;
                _tip = null;
                float listBottom = 0f, infoBottom = 0f, sideBottom = 0f;
                RectTransform w0 = win;

                ProbeLog.Try("目标板：地图", () => listBottom = infoBottom = DrawMap(w0, listX, card, alert, cfg, onGo, side, onSkip));
                ProbeLog.Try("目标板：出发", () => DrawGo(w0, infoX, card, alert, onGo));
                var data = new BoardSide();
                _builtSideKey = null;
                if (SideKey != null) ProbeLog.Try("目标板：记下右栏", () => _builtSideKey = SideKey());
                ProbeLog.Try("目标板：右边几块", () => side(data));
                ProbeLog.Try("目标板：右边", () => sideBottom = DrawSide(w0, sideX, data, onSkip));


                _builtBagBtn = BagDock.ButtonShown;
                if (_builtBagBtn)
                    ProbeLog.Try("目标板：背包按钮", () => Button(w0, listX, BtnY, ListW, BtnH, Loc.T("nightrun.battle.btn_bag"), () => KeyBinds.Dispatch(KeyBinds.Bag, "按钮"),
                        Loc.T("nightrun.battle.bag_tip", KeyBinds.Name(KeyBinds.Bag)), true, false));


                _tip = Ui.Rect(win, "board_tip", 0f, 0f, WinW, WinH);
                _tip.SetAsLastSibling();

                _listBottom = listBottom;
                _infoBottom = infoBottom;
                _sideBottom = sideBottom;
                float over = sideBottom - (SecTop + SecH);
                if (_extraH > 0f || over <= 0.5f) break;
                float tooTall = WinH + over - (bagTop - BagGap - 4f) / PageScale;
                int shown = Mathf.Min(_take, _pagedCount);
                if (tooTall > 0f && shown > MinPerPage)
                {
                    _take = Mathf.Max(MinPerPage, shown - Mathf.Max(1, Mathf.CeilToInt(tooTall / (_pagedH / shown))));
                    continue;
                }
                _extraH = Mathf.Ceil(over / 2f) * 2f;
                ProbeLog.Line("[目标板] 右栏画到 " + Mathf.Round(sideBottom) + "，超出分区底 " + Mathf.Round(SecTop + SecH0) + "：三块一起加高 " + _extraH + " 重画");
            }
            CheckLayout(wx, wy, k, bagTop, bagMid);
            if (!was) ProbeLog.Line("[窗口] 开了 " + WindowId + "，" + _devLayout);
            WinReport.Note("目标板", win);




            _hiddenWatches = 0;
            _hidden = !was && !BagPlaced();
            if (_hidden) SetVisible(win, false);
            if (StoreShelf.IsOpen) SetVisible(win, false);

            int token = _token;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }

        private static string _devLast;
        private static bool _builtBagBtn;
        private static float _devK = 1f;
        private static float _listBottom, _infoBottom, _sideBottom;
        private static bool _hidden;
        private static int _hiddenWatches;
        private const int WatchHideMax = 3;








        private static void Spot(float w, float h, float top, float mid, out float wx, out float wy, out float k)
        {
            k = top - 4f >= h ? 1f : Mathf.Max(MinBoardScale, (top - BagGap - 4f) / h);
            wx = Mathf.Round(Mathf.Clamp(mid - w * k / 2f, 8f, 1920f - 8f - w * k));
            wy = BagDock.Current == BagDock.Mode.Collapsed
                ? Mathf.Round((1080f - h * k) / 2f)
                : Mathf.Round(Mathf.Max(4f, top - BagGap - h * k));
        }




        internal static void PlaceAbove(RectTransform design, float w, float h, out float wx, out float wy, out float k)
        {
            float top, mid;
            BagEdge(design, out top, out mid);
            Spot(w, h, top, mid, out wx, out wy, out k);
        }


        private const float MinBoardScale = 0.5f;


        private static void CheckLayout(float wx, float wy, float k, float bagTop, float bagMid)
        {
            float limit = SecTop + SecH;
            _devK = k;
            DevLeft = wx; DevTop = wy; DevRight = wx + WinW * k; DevBottom = wy + WinH * k;
            _devLayout ="窗口 x " + wx + "–" + (wx + WinW * k) + "、y " + wy + "–" + (wy + WinH * k) + (k < 0.999f ? "、缩到 " + k.ToString("0.###") : "") + "（设计单位；背包窗口顶边 " + Mathf.Round(bagTop) + "，下面那一排中线 " + Mathf.Round(bagMid) + "：" + _devBag + "）"
                + "；内容底：地点 " + Mathf.Round(_listBottom) + "、情报 " + Mathf.Round(_infoBottom) + "、右边 " + Mathf.Round(_sideBottom) + "（分区底 " + limit + "）";
            bool inside = Mathf.Max(_listBottom, Mathf.Max(_infoBottom, _sideBottom)) <= limit + 0.5f;
            bool above = BagDock.Current == BagDock.Mode.Collapsed || wy + WinH * k <= bagTop + 0.5f;
            DevFits = inside && above;
            if (!inside) ProbeLog.Line("!! 目标板内容超出分区：" + _devLayout);
            if (!above) ProbeLog.Line("!! 目标板压住了背包窗口：" + _devLayout);
        }

        private static bool BagPlaced()
        {

            PixelWindow bag;
            return !BagDock.Reserving || BagDock.PinnedBag(out bag);
        }


        public static void SetShown(bool on)
        {
            if (_holder == null) return;
            RectTransform design = _holder.transform.childCount > 0 ? (RectTransform)_holder.transform.GetChild(0) : null;
            RectTransform win = design != null ? design.Find("board") as RectTransform : null;
            _hidden = false;
            SetVisible(win, on);
        }


        public static bool DevShown
        {
            get
            {
                if (_holder == null) return false;
                RectTransform design = _holder.transform.childCount > 0 ? (RectTransform)_holder.transform.GetChild(0) : null;
                RectTransform win = design != null ? design.Find("board") as RectTransform : null;
                if (win == null) return false;
                CanvasGroup g = win.GetComponent<CanvasGroup>();
                return g == null || (g.alpha > 0.5f && g.blocksRaycasts);
            }
        }


        private static void SetVisible(RectTransform win, bool on)
        {
            if (win == null) return;
            CanvasGroup g = win.GetComponent<CanvasGroup>();
            if (g == null) { if (on) return; g = win.gameObject.AddComponent<CanvasGroup>(); }
            WinReport.Visible("目标板", on, StoreShelf.IsOpen ? "库存窗口开着" : null);
            g.alpha = on ? 1f : 0f;
            g.blocksRaycasts = on;
            g.interactable = on;
        }






        public static void Follow()
        {
            if (_holder == null) return;
            RectTransform design = _holder.transform.childCount > 0 ? (RectTransform)_holder.transform.GetChild(0) : null;
            RectTransform win = design != null ? design.Find("board") as RectTransform : null;
            if (win == null) return;

            if (BagDock.ButtonShown != _builtBagBtn && _rebuild != null)
            {
                ProbeLog.Line("[窗口] 目标板：背包" + (BagDock.Reserving ? "改成常驻" : "改成不常驻") + "，'背包'按钮" + (BagDock.ButtonShown ? "加上" : "拿掉") + "，重画");
                _rebuild();
                return;
            }
            float top, mid;
            BagEdge(design, out top, out mid);
            bool placed = BagPlaced();
            float wx, wy, k;
            Spot(WinW, WinH, top, mid, out wx, out wy, out k);
            if (Move(win, wx, wy, k))
            {
                ProbeLog.Line("[窗口] 目标板挪到 x " + wx + "、y " + wy + (k < 0.999f ? "、缩到 " + k.ToString("0.###") : "")
                    + "（不重画；背包 " + BagDock.Current + "，顶边 " + Mathf.Round(top) + "，中线 " + Mathf.Round(mid) + "）");
                CheckLayout(wx, wy, k, top, mid);
                WinReport.Note("目标板", win);
            }
            if (_hidden && !StoreShelf.IsOpen && (placed || _hiddenWatches >= WatchHideMax))
            {
                _hidden = false;
                SetVisible(win, true);
                if (!placed) ProbeLog.Line("!! 目标板：背包窗口 " + WatchHideMax + " 次都没摆好，照默认位置露出来");
            }
        }


        internal static bool Move(RectTransform win, float wx, float wy, float k)
        {
            if (Mathf.Abs(win.anchoredPosition.x - wx) <= 0.5f && Mathf.Abs(win.anchoredPosition.y + wy) <= 0.5f
                && Mathf.Abs(win.localScale.x - k) <= 0.001f) return false;
            win.anchoredPosition = new Vector2(wx, -wy);
            win.localScale = new Vector3(k, k, 1f);
            return true;
        }


        private static void Watch(int token)
        {
            if (token != _token || _holder == null) return;
            if (_hidden) _hiddenWatches++;
            ProbeLog.Try("目标板跟着背包窗口挪", Follow);
            if (token != _token || _holder == null) return;

            if (SideKey != null && _rebuild != null && !StoreShelf.IsOpen && !LookWindow.IsOpen && DevShown)
            {
                string now = null;
                ProbeLog.Try("目标板：看右栏变没变", () => now = SideKey());
                if (now != null && now != _builtSideKey)
                {
                    ProbeLog.Line("[目标板] 未携带变了（'" + _builtSideKey + "' → '" + now + "'），重画");
                    _rebuild();
                    return;
                }
            }
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }


        internal static Func<string> SideKey;
        private static string _builtSideKey;









        private static void BagEdge(RectTransform design, out float top, out float mid)
        {
            top = 717f;
            mid = 785f;




            PixelWindow bag;
            if (!BagDock.Reserving || BagDrag.Moved)
            {
                mid = 960f;
                _devBag ="背包" + (BagDock.Current == BagDock.Mode.Open ? "临时打开" : "收起") + "，左右按屏幕正中";

                if (BagDock.Current == BagDock.Mode.Open && !BagDock.Split && !BagDrag.Moved && design != null
                    && BagDock.ShownBag(out bag) && bag.rectTransform.anchoredPosition != Vector2.zero)
                    top = Mathf.Min(top, 540f - TopLeft(design, bag.rectTransform).y);
                return;
            }
            if (!BagDock.PinnedBag(out bag) || design == null) return;
            RectTransform b = bag.rectTransform;
            RectTransform host = Ui.Host();
            float scale = host != null && host.localScale.x > 0f ? host.localScale.x : 0.4994f;
            Vector3 tl = TopLeft(design, b);
            top = 540f - tl.y;
            float left = 960f + tl.x, right = left + bag.widthPixels * b.localScale.x / scale;
            float rowLeft = left - GearWindow.OpenWidthPixels / scale;
            mid = (rowLeft + right) / 2f;
            _devBag = "地面窗口 x " + Mathf.Round(left) + "–" + Mathf.Round(right) + "，装备窗口空手宽 " + Mathf.Round(GearWindow.OpenWidthPixels / scale) + "，那一排 " + Mathf.Round(rowLeft) + "–" + Mathf.Round(right);
        }


        private static Vector3 TopLeft(RectTransform design, RectTransform window)
        {
            var c = new Vector3[4];
            window.GetWorldCorners(c);
            return design.InverseTransformPoint(c[1]);
        }

        private static string _devBag = "（背包窗口还没摆好）";





        private static void CardPicture(RectTransform win, LocationCard c, float x, float y, float w, float h)
        {
            Sprite s = Art.Get(c.Picture);
            if (s == null || s.texture == null) { Ui.Box(win, x, y, w, h, Ui.PanelDark); return; }
            Texture2D tex = s.texture;
            Rect r = s.textureRect;
            float k = r.width / PixelUi.CardW;
            float cw = Mathf.Min(r.width, w / 2f * k), ch = Mathf.Min(r.height, h / 2f * k);
            float cx = Mathf.Clamp(c.Focus.x * r.width - cw / 2f, 0f, r.width - cw);

            float cyTop = Mathf.Clamp(c.Focus.y * r.height - ch / 2f, 0f, r.height - ch);
            float cyTex = r.height - cyTop - ch;
            RawImage img = Ui.Rect(win, "card_pic", x, y, w, h).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.uvRect = new Rect((r.x + cx) / tex.width, (r.y + cyTex) / tex.height, cw / tex.width, ch / tex.height);
            img.raycastTarget = false;
        }







        public static string Threat(LocationCard card, bool denSeen, RulesConfig cfg)
        {
            if (card == null) return "";
            return !denSeen && card.Tier >= cfg.NeedsFromTier ? Loc.T("nightrun.board.threat_far", card.Dangers) : card.Dangers;
        }


        public static int AlertDecayDaysLeft(int storedDay, int today, int decay)
        {
            if (decay <= 0) return 0;
            if (storedDay > today) return storedDay - today + decay;
            return decay - (today - storedDay) % decay;
        }


        public static string DevAlertDecayNote(int storedDay, int today, int decay)
        {
            int left = AlertDecayDaysLeft(storedDay, today, decay);
            return left <= 0 ? "" : "，" + left + " 天后降 1 档";
        }


        private static float InfoRows(RectTransform win, float ix, float y, float iw, LocationCard card, int alert, RulesConfig cfg)
        {
            if (!NRD.DirectorHost.Native) return InfoRowsBase(win, ix, y, iw, card, alert, cfg);
            NRD.HiveAlertBoardData hiveAlertBoardState = default;
            NRD.HiveNews newsRowState = default;
            try
            {
                NRD.HiveAlertBoard.Before(card, alert, cfg, out hiveAlertBoardState);
                NRD.NewsRow.Before(card, cfg, out newsRowState);
                float outcome = InfoRowsBase(win, ix, y, iw, card, alert, cfg);
                return outcome;
            }
            finally
            {
                NRD.HiveAlertBoard.Restore(hiveAlertBoardState);
                NRD.NewsRow.Restore(newsRowState);
            }
        }

        private static float InfoRowsBase(RectTransform win, float ix, float y, float iw, LocationCard card, int alert, RulesConfig cfg)
        {

            string alertText = Loc.T("nightrun.board.alert_none");
            if (card.Open && alert > 0)
            {



                int cut = SiteLoot.AlertValueCutPct(card.Id, alert, cfg);
                int left = AlertDecayDaysLeft(ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".alert_day", 0), Today(), cfg.AlertDecayDays);
                bool adds = AlertAddsEnemies(card);
                if (adds && left > 0) alertText = Loc.TN("nightrun.board.alert_adds_decay", left, alert, cut, left);
                else if (adds) alertText = Loc.T("nightrun.board.alert_adds", alert, cut);
                else if (left > 0) alertText = Loc.TN("nightrun.board.alert_decay", left, alert, cut, left);
                else alertText = Loc.T("nightrun.board.alert_plain", alert, cut);
            }

            TonightKind tonight = TonightKind.None;
            string newsId = null;

            bool closed = Closed(card);
            if (CanGo(card)) ProbeLog.Try("读今晚的情况", () => tonight = TonightOf(card, cfg, out newsId));
            string tonightTip = TonightTip(tonight, card.Id, newsId, cfg);

            List<string> chal = card.Open ? RunSession.ChallengeKeysFor(card) : new List<string>();
            int chalPts = Challenge.Total(chal, card.Id, cfg);

            int chalCap = card.Open ? RunSession.ChallengeCapAt(card.Id) : 0;
            string chalText = ChallengeWindow.BoardValue(chal, chalPts, chalCap, card.Id, cfg);
            string chalTip = ChallengeWindow.BoardTip(chal);

            bool chalLocked = card.Open && !RunSession.BossClearedAt(card.Id);
            if (chalLocked) { chalText = Loc.T("nightrun.board.challenge_locked"); chalTip = Loc.T("nightrun.challenge.locked"); }

            if (card.Open && !chalLocked)
            {
                string capLine = Loc.TN("nightrun.challenge.cap", chalCap, chalCap) + "\n" + ChallengeWindow.CapHelp(chalCap, card.Id, cfg);
                chalTip = chalTip == null ? capLine : chalTip + "\n" + capLine;
            }
            string[,] rows = {
                { Loc.T("nightrun.board.row_who"), card.Who },
                { Loc.T("nightrun.board.row_threat"), Threat(card, RunSession.DenSeen(), cfg) },
                { Loc.T("nightrun.board.row_loot"), card.Loot },
                { Loc.T("nightrun.board.row_alert"), alertText },
                { Loc.T("nightrun.board.row_tonight"), closed ? Loc.T("nightrun.board.tonight_closed") : TonightName(tonight) },
                { Loc.T("nightrun.board.row_challenge"), chalText } };
            int tonightIndex = 4, chalIndex = 5;
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float top = y;
                bool tonightRow = i == tonightIndex;
                bool warn = tonightRow && (closed || tonight != TonightKind.None) || i == chalIndex && chalPts > 0;
                y = Ui.Row(win, ix, y, iw, i, rows[i, 0], rows[i, 1], warn ? Ui.Warn : i == chalIndex && chalLocked ? Ui.Dim : Ui.White);
                _devTexts.Add("情报 " + rows[i, 0] + "｜" + rows[i, 1]);
                if (i == chalIndex && chalTip != null)
                {
                    float rx = ix, ry = top, rh = y - Ui.RowGap - top;
                    Image hit = Ui.Box(win, rx, ry, iw, rh, new Color(1f, 1f, 1f, 0f), true);
                    var hv = hit.gameObject.AddComponent<RowHover>();
                    hv.OnHover = on => { if (on) TipBox.Show(_tip, chalTip, rx, ry, iw, rh, WinW, WinH); else TipBox.Clear(_tip); };
                    _devTexts.Add("挑战说明｜" + chalTip.Replace("\n", " / "));
                }
                if (tonightRow && !string.IsNullOrEmpty(tonightTip))
                {
                    float rx = ix, ry = top, rh = y - Ui.RowGap - top;
                    Image hit = Ui.Box(win, rx, ry, iw, rh, new Color(1f, 1f, 1f, 0f), true);
                    var hv = hit.gameObject.AddComponent<RowHover>();
                    hv.OnHover = on => { if (on) TipBox.Show(_tip, tonightTip, rx, ry, iw, rh, WinW, WinH); else TipBox.Clear(_tip); };
                    _devTonightTip = () => TipBox.Show(_tip, tonightTip, rx, ry, iw, rh, WinW, WinH);
                    _devTexts.Add("今晚说明｜" + tonightTip.Replace("\n", " / "));
                }
            }
            int extraRow = rows.GetLength(0);

            if (card.Id == Sites.CartelId)
            {
                string rule = Loc.T("nightrun.cartel.report_rule");
                y = Ui.Row(win, ix, y, iw, extraRow++, Loc.T("nightrun.cartel.row_alarm"), rule, Ui.Bad);
                _devTexts.Add("情报 " + Loc.T("nightrun.cartel.row_alarm") + "｜" + rule);
            }

            RunSession.ScoutView scout = card.Open && !closed ? RunSession.ScoutPreview(card, alert) : null;
            if (scout != null)
            {
                string val = Loc.T("nightrun.scout.board_value", scout.People, scout.Items);
                string tip = string.Join("\n", scout.Rooms.ToArray());
                float top = y;
                y = Ui.Row(win, ix, y, iw, extraRow++, Loc.T("nightrun.scout.board_row"), val, Ui.Cyan);
                _devTexts.Add("情报 " + Loc.T("nightrun.scout.board_row") + "｜" + val);
                _devTexts.Add("踩点说明｜" + tip.Replace("\n", " / "));
                float rx = ix, ry = top, rh = y - Ui.RowGap - top;

                float right = rx + iw + 8f + 8f, left = rx - FloatPicW - 16f - 8f - ScoutTipW;
                float? side = right + ScoutTipW <= WinW - 4f ? right : left >= 4f ? left : (float?)null;
                Action show = () => TipBox.Show(_tip, tip, rx, ry, iw, rh, WinW, WinH, side, false, ScoutTipW);
                Image hit = Ui.Box(win, rx, ry, iw, rh, new Color(1f, 1f, 1f, 0f), true);
                hit.gameObject.AddComponent<RowHover>().OnHover = on => { if (on) show(); else TipBox.Clear(_tip); };
                _devScoutTip = show;
                _devScoutRows = new Rect(rx, 0f, iw, WinH);
            }
            else _devScoutTip = null;

            if (card.Locked && card.GateText != null)
            {
                string gate = card.GateText();
                y = Ui.Row(win, ix, y, iw, extraRow, Loc.T("nightrun.board.row_unlock"), gate, Ui.Warn);
                _devTexts.Add("情报 " + Loc.T("nightrun.board.row_unlock") + "｜" + gate);
            }
            if (tonightTip == null) _devTonightTip = null;
            _devTonightLast = card.Id + "=" + Tonight.KeyOf(tonight) + (newsId != null ? "（" + newsId + "）" : "");
            return y - Ui.RowGap;
        }


        private static void DrawGo(RectTransform win, float x, LocationCard card, int alert, Action<LocationCard, int> onGo)
        {
            if (!NRD.DirectorHost.Native)
            {
                DrawGoBase(win, x, card, alert, onGo);
                return;
            }
            try
            {
                NRD.HiveEntry.Before(card);
                DrawGoBase(win, x, card, alert, onGo);
            }
            finally
            {
                NRD.HiveEntry.Restore();
            }
        }

        private static void DrawGoBase(RectTransform win, float x, LocationCard card, int alert, Action<LocationCard, int> onGo)
        {

            if (CanGo(card))
            {

                Button(win, x, BtnY, GoW, BtnH, Loc.T("nightrun.pack.next"), () => onGo(card, alert),
                    null, true, true);

                Button(win, x + GoW + Gap, BtnY, InfoW - GoW - Gap, BtnH, Loc.T("nightrun.board.challenge"), () => RunSession.OpenChallenge(card),
                    Loc.T("nightrun.board.challenge_tip"), true, false);
            }
            else
            {

                string lockTip = Closed(card) ? Loc.T("nightrun.board.go_closed_tip") : Loc.T("nightrun.board.go_locked_tip");
                Button(win, x, BtnY, GoW, BtnH, Loc.T("nightrun.pack.next"), null, lockTip, false, true);
                Button(win, x + GoW + Gap, BtnY, InfoW - GoW - Gap, BtnH, Loc.T("nightrun.board.challenge"), null,
                    lockTip, false, false);
            }
            _devGoUsable = CanGo(card);
        }



        private static float DrawSide(RectTransform win, float x, BoardSide data, Action onSkip)
        {
            float y = SecTop;
            foreach (BoardBlock b in data.Blocks)
            {
                if (b == null) continue;

                Image bg = Ui.Box(win, x, y, SideW, Ui.SecHeadH, Ui.SecBg);
                Ui.Box(win, x, y, SideW, Ui.SecHeadH, Ui.SecHead);
                Ui.Text(win, x + 8f, y, SideW - 16f, Ui.SecHeadH, 16f, TextAlignmentOptions.Center, Ui.White, b.Title).enableWordWrapping = false;
                _devTexts.Add("块 " + b.Title);
                float cy = y + Ui.SecHeadH + 8f, ix = x + 8f, iw = SideW - 16f;
                int row = 0;
                foreach (BoardItem it in b.Items)
                {
                    if (it == null) continue;
                    if (it.DrawPage != null)
                    {
                        float yy = cy;
                        BoardItem paged = it;
                        ProbeLog.Try("目标板：" + b.Title, () =>
                        {
                            _pagedCount = paged.PagedCount;
                            Action next;
                            string desc;
                            yy = SummaryView.Pager(win, ix, yy, iw, paged.PagedCount, _take, _page,
                                (p, x2, y2, w2, from, take) =>
                                {
                                    float end = paged.DrawPage(p, x2, y2, w2, from, take, () => _tip, WinW, WinH);
                                    _pagedH = end - y2;
                                    return end;
                                },
                                n => { _page = n; if (_rebuild != null) _rebuild(); }, () => _tip, out next, out desc);
                            DevNextPage = next;
                            DevPage = desc;
                        });
                        cy = yy;
                    }
                    else if (it.Draw != null)
                    {
                        float yy = cy;
                        ProbeLog.Try("目标板：" + b.Title, () => yy = it.Draw(win, ix, yy, iw, () => _tip, WinW, WinH));
                        cy = yy;
                    }
                    else if (it.Button != null && it.Button2 != null)
                    {
                        float half = (iw - Ui.RowGap) / 2f;
                        Button(win, ix, cy, half, 32f, it.Button, it.OnClick, it.Tip, it.Usable, false);
                        Button(win, ix + half + Ui.RowGap, cy, iw - half - Ui.RowGap, 32f, it.Button2, it.OnClick2, it.Tip2, true, false);
                        _devTexts.Add("按钮 " + it.Button + (it.Usable ? "" : "（暗）"));
                        _devTexts.Add("按钮 " + it.Button2);
                        cy += 32f + Ui.RowGap;
                    }
                    else if (it.Button != null)
                    {
                        Button(win, ix, cy, iw, 32f, it.Button, it.OnClick, it.Tip, it.Usable, false);
                        _devTexts.Add("按钮 " + it.Button + (it.Usable ? "" : "（暗）"));
                        cy += 32f + Ui.RowGap;
                    }
                    else if (it.Name != null)
                    {
                        cy = Ui.Row(win, ix, cy, iw, row++, it.Name, it.Value, it.ValueColor);
                        _devTexts.Add("行 " + it.Name + "｜" + it.Value);
                    }
                    if (!string.IsNullOrEmpty(it.Note))
                    {
                        cy = Ui.Note(win, ix + 4f, cy, iw - 8f, TipBox.NoBreak(it.Note), it.NoteColor) + 4f;
                        _devTexts.Add("小字 " + it.Note);
                    }
                }
                float h = cy + 4f - y;
                bg.rectTransform.sizeDelta = new Vector2(SideW, h);
                y += h + Gap;
            }

            foreach (KeyValuePair<string, Color> note in data.Notes)
            {
                if (string.IsNullOrEmpty(note.Key)) continue;
                y = Ui.Note(win, x + 4f, y, SideW - 8f, TipBox.NoBreak(note.Key), note.Value) + 2f;
                _devTexts.Add("回应 " + note.Key);
            }
            Button(win, x, BtnY, SideW, BtnH, Loc.T("nightrun.board.skip"), onSkip, null, true, false);
            return y - Gap;
        }





        private static void Button(RectTransform win, float x, float y, float w, float h, string label, Action onClick, string tip, bool usable, bool primary)
        {
            if (NRD.DirectorHost.Native) NRD.HiveButtons.Before(win, ref onClick, usable, primary);
            UiButton b = Ui.Button(win, x, y, w, h, label, 15f, () =>
            {
                if (onClick == null) return;
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("目标板按钮 " + label, onClick); ProbeLog.Flush(); });
            });
            b.Usable = usable;
            b.Primary = primary && usable;
            if (!string.IsNullOrEmpty(tip))
                b.OnHover = on =>
                {
                    if (BattleView.RealInputBlocked) return;
                    if (on) TipBox.Show(_tip, tip, x, y, w, h, WinW, WinH);
                    else TipBox.Clear(_tip);
                };
            b.Apply();
            _devButtons.Add(new KeyValuePair<string, Action>(label, string.IsNullOrEmpty(tip) ? (Action)null : () => TipBox.Show(_tip, tip, x, y, w, h, WinW, WinH)));
        }




        public static string DevLayout { get { return _holder == null ? "（没开）" : _devLayout; } }


        public static bool DevFits { get; private set; }


        public static float DevScale { get { return _devK; } }


        public static float DevLeft, DevTop, DevRight, DevBottom;


        internal static bool BoardRect(out float l, out float t, out float r, out float b)
        {
            l = DevLeft; t = DevTop; r = DevRight; b = DevBottom;
            return _holder != null && !_hidden && DevBottom > 0f;
        }


        public static string DevScaleLine { get { return _devK < 0.999f ? "缩到 " + _devK.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) : "没缩"; } }


        public static LocationCard DevCard(string id)
        {
            foreach (LocationCard c in Cards) if (c.Id == id) return c;
            return null;
        }

        private static bool _devGoUsable;

        public static bool DevGoUsable { get { return _holder != null && _devGoUsable; } }


        public static bool DevBagButton { get { return _holder != null && _builtBagBtn; } }





        public static string DevCenter(out bool ok)
        {
            ok = false;
            if (_holder == null || _holder.transform.childCount == 0) return "（没开）";
            var design = (RectTransform)_holder.transform.GetChild(0);
            Transform board = design.Find("board");
            if (board == null) return "（找不到窗口）";
            float top, mid;
            BagEdge(design, out top, out mid);
            var rt = (RectTransform)board;
            float wx = rt.anchoredPosition.x, wMid = wx + WinW * rt.localScale.x / 2f;
            float yMid = -rt.anchoredPosition.y + WinH * rt.localScale.x / 2f;
            ok = Mathf.Abs(wMid - mid) <= 2f && wx > 8.5f && (BagDock.Current != BagDock.Mode.Collapsed || Mathf.Abs(yMid - 540f) <= 2f);
            return "目标板 x " + Mathf.Round(wx) + "–" + Mathf.Round(wx + WinW) + "，中线 " + Mathf.Round(wMid) + "、上下中线 " + Mathf.Round(yMid) + "；该对的中线 " + Mathf.Round(mid) + "（" + _devBag + "）；差 " + Mathf.Round(wMid - mid);
        }


        public static List<string> DevTexts { get { return _devTexts; } }

        private static Action _devTonightTip, _devScoutTip;
        private static Rect _devScoutRows;


        private const float ScoutTipW = 260f;


        public static string DevScoutHover()
        {
            if (_devScoutTip == null) return null;
            _devScoutTip();
            return TipBox.DevLast;
        }


        public static bool DevScoutTipClear()
        {
            var r = new Rect(TipBox.DevLastAt, TipBox.DevLastSize);
            return r.xMin >= _devScoutRows.xMax || r.xMax <= _devScoutRows.xMin;
        }
        private static string _devTonightLast = "";


        public static string DevTonightHover()
        {
            if (_devTonightTip == null) return null;
            _devTonightTip();
            return TipBox.DevLast;
        }


        public static string DevTonightLast { get { return _devTonightLast; } }


        public static string DevButtonHover(string label)
        {
            foreach (KeyValuePair<string, Action> kv in _devButtons)
                if (kv.Key == label && kv.Value != null) { kv.Value(); return TipBox.DevLast; }
            return null;
        }


        public static string DevScreen(out bool clear)
        {
            clear = false;
            if (_holder == null || _holder.transform.childCount == 0) return "（没开）";
            Transform design = _holder.transform.GetChild(0);
            Transform board = design.Find("board");
            if (board == null) return "（找不到窗口）";
            var c = new Vector3[4];
            ((RectTransform)board).GetWorldCorners(c);
            Canvas canvas = board.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, c[1]), br = RectTransformUtility.WorldToScreenPoint(cam, c[3]);
            float sh = Screen.height;
            string s = "目标板外框 x " + Mathf.Round(tl.x) + "–" + Mathf.Round(br.x) + "、y " + Mathf.Round(sh - tl.y) + "–" + Mathf.Round(sh - br.y) + "（屏幕 " + Screen.width + "×" + Screen.height + "）";
            PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
            if (bag != null && bag.rectTransform != null)
            {
                var bc = new Vector3[4];
                bag.rectTransform.GetWorldCorners(bc);
                Canvas bcv = bag.rectTransform.GetComponentInParent<Canvas>();
                Camera bcam = bcv != null && bcv.renderMode != RenderMode.ScreenSpaceOverlay ? bcv.worldCamera : null;
                float bagTop = sh - RectTransformUtility.WorldToScreenPoint(bcam, bc[1]).y;
                s += "；背包窗口顶边 y " + Mathf.Round(bagTop);
                clear = (BagDock.Current == BagDock.Mode.Collapsed || sh - br.y <= bagTop + 0.5f) && sh - tl.y >= 0f;
            }
            return s;
        }
    }


    internal sealed class BoardItem
    {
        public string Name, Value;
        public Color ValueColor = Ui.White;
        public string Note;
        public Color NoteColor = Ui.Dim;
        public string Button;
        public Action OnClick;
        public string Tip;
        public bool Usable = true;
        public BoardDraw Draw;

        public int PagedCount;
        public BoardPageDraw DrawPage;

        public string Button2;
        public Action OnClick2;
        public string Tip2;

        public static BoardItem Row(string name, string value, Color? color = null) { return new BoardItem { Name = name, Value = value, ValueColor = color ?? Ui.White }; }
        public static BoardItem Text(string note, Color color) { return new BoardItem { Note = note, NoteColor = color }; }
        public static BoardItem Btn(string label, Action onClick, string tip, bool usable = true) { return new BoardItem { Button = label, OnClick = onClick, Tip = tip, Usable = usable }; }
        public static BoardItem Pair(string label, Action onClick, string tip, string label2, Action onClick2, string tip2)
        {
            return new BoardItem { Button = label, OnClick = onClick, Tip = tip, Button2 = label2, OnClick2 = onClick2, Tip2 = tip2 };
        }
        public static BoardItem Custom(BoardDraw draw) { return new BoardItem { Draw = draw }; }
        public static BoardItem Paged(int count, BoardPageDraw draw) { return new BoardItem { PagedCount = count, DrawPage = draw }; }
    }


    internal delegate float BoardDraw(RectTransform parent, float x, float y, float w, Func<RectTransform> tipLayer, float boundsW, float boundsH);


    internal delegate float BoardPageDraw(RectTransform parent, float x, float y, float w, int from, int take, Func<RectTransform> tipLayer, float boundsW, float boundsH);


    internal sealed class BoardBlock
    {
        public string Title;
        public readonly List<BoardItem> Items = new List<BoardItem>();
        public BoardBlock(string title) { Title = title; }
        public BoardBlock Add(BoardItem item) { Items.Add(item); return this; }
    }


    internal sealed class BoardSide
    {
        public readonly List<BoardBlock> Blocks = new List<BoardBlock>();
        public readonly List<KeyValuePair<string, Color>> Notes = new List<KeyValuePair<string, Color>>();
        public void Note(string text, Color color) { if (!string.IsNullOrEmpty(text)) Notes.Add(new KeyValuePair<string, Color>(text, color)); }
    }


    internal class RowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> OnHover;
        public void OnPointerEnter(PointerEventData eventData) { if (BattleView.RealInputBlocked || OnHover == null) return; ProbeLog.Try("目标板行悬停", () => OnHover(true)); }
        public void OnPointerExit(PointerEventData eventData) { if (BattleView.RealInputBlocked || OnHover == null) return; ProbeLog.Try("目标板行离开", () => OnHover(false)); }
    }


    internal class CardClick : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Hover;
        public Action OnClick;
        private static float _last = -1f;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (BattleView.BlockClick("目标板卡片")) return;
            float now = Time.unscaledTime;
            if (now - _last < 0.25f) return;
            _last = now;
            Action a = OnClick;
            if (a != null) NightSfx.Press(true);
            if (a != null) ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("目标板卡片", a); ProbeLog.Flush(); });
        }

        public void OnPointerEnter(PointerEventData eventData) { if (Hover != null) Hover.color = new Color(1f, 1f, 1f, 0.06f); NightSfx.Hover(transform); }
        public void OnPointerExit(PointerEventData eventData) { if (Hover != null) Hover.color = new Color(1f, 1f, 1f, 0f); NightSfx.HoverEnd(); }
    }
}
