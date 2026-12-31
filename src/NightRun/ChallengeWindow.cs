using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using NightRun.Rules;

namespace NightRun
{
















    internal static class ChallengeWindow
    {
        private static GameObject _holder;
        private static RectTransform _win;
        private static RectTransform _tip;
        private static LocationCard _card;
        private static RulesConfig _cfg;
        private static ChallengePick _pick;
        private static Action<List<string>> _onConfirm;
        private static Action _onClosed;

        private static Action<bool> _end;
        private static bool _intro;

        private static string _diffIntro;


        internal const string DifficultyIntroKey = "nightrun.difficulty_intro";


        private static int _page;

        private const float Pad = Ui.WinPad, Gap = 8f;
        private const float WinW = 1180f;
        private const float ColW = (WinW - 2f * Pad - Gap) / 2f;
        private const float SiteY = Ui.WinTop, SiteH = 32f;

        private static float AreaY { get { return SiteY + SiteH + 8f; } }
        private const float AreaH = 28f + 6f * (54f + Ui.RowGap);
        private const float SepH = 10f;
        private const float BtnH = 36f;
        private const float IntroW = 600f;

        private const float RowH = 54f, PagerH = 32f;

        private const float PagerW = 260f, ModW = 130f;

        private static float RowsY { get { return AreaY + RowH + Ui.RowGap + SepH; } }

        private static float PagerY { get { return AreaY + AreaH - PagerH; } }

        private static int FirstRows { get { return Mathf.Max(1, (int)((PagerY - RowsY) / (RowH + Ui.RowGap))); } }
        private static int MoreRows { get { return Mathf.Max(1, (int)((PagerY - AreaY) / (RowH + Ui.RowGap))); } }

        public static bool IsOpen { get { return _holder != null; } }

        internal static RectTransform DevWin { get { return _holder != null ? _win : null; } }

        public static bool IntroOpen { get { return _holder != null && (_intro || _diffIntro != null); } }

        public static bool DifficultyIntroOpen { get { return _holder != null && _diffIntro != null; } }


        internal static readonly List<string> DevTexts = new List<string>();


        private const string KeyPrefix = "nightrun.challenge.";


        public static string Name(string entry)
        {
            string key = Challenge.KeyOf(entry);
            string name = Loc.T(KeyPrefix + key + "_name");
            Challenge.Def d = Challenge.Of(key);
            return d != null && d.MaxLevel > 1 && entry.IndexOf(':') >= 0 ? Loc.T("nightrun.challenge.name_level", name, Challenge.LevelOf(entry)) : name;
        }


        public static string Desc(string key, RulesConfig c) { return Desc(Challenge.Of(key), key + "_desc", c); }

        private static string Desc(Challenge.Def d, string descKey, RulesConfig c)
        {
            int[] nums = d.DescNums(c);
            return Loc.T(KeyPrefix + descKey, nums.Length > 0 ? Array.ConvertAll(nums, n => (object)n) : new object[] { 0 });
        }


        public static string DifficultyName(RunDifficulty d)
        {
            Challenge.Def def = Challenge.OfRank(d);
            return def != null ? Loc.T(KeyPrefix + def.Key + "_name") : null;
        }


        public static string DifficultyTip(string key, string siteId, RulesConfig c, bool on)
        {
            string tip = Desc(key, c);
            int hp = ChallengePick.BossHpBonus(Challenge.Of(key).Rank, siteId);
            if (hp > 0) tip += "\n" + Loc.T("nightrun.challenge.boss_hp", hp);
            if (on) tip += "\n" + Loc.T("nightrun.challenge.unbalanced");
            return tip;
        }





        public static string BoardValue(List<string> chal, int pts, int cap, string siteId, RulesConfig c)
        {
            if (pts <= 0) return Loc.T("nightrun.board.tonight_none");
            if (pts > cap) return Loc.T("nightrun.board.challenge_over", pts, cap);
            RunDifficulty d = Challenge.DifficultyOf(chal);
            if (d != RunDifficulty.Normal)
                return Loc.TN("nightrun.board.challenge_difficulty", pts, pts, Loc.T(d == RunDifficulty.Master ? "nightrun.board.difficulty_master" : "nightrun.board.difficulty_expert"));
            return Loc.TN("nightrun.board.challenge_value", pts, pts, Challenge.ExtraMean(pts, siteId, c).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
        }


        public static string BoardTip(List<string> chal)
        {
            if (chal == null || chal.Count == 0) return null;
            var rest = new List<string>();
            foreach (string e in chal) { Challenge.Def d = Challenge.Of(Challenge.KeyOf(e)); if (d != null && !d.IsDifficulty) rest.Add(Name(e)); }
            string list = rest.Count > 0 ? Loc.T("nightrun.board.challenge_row_tip", string.Join(Loc.T("nightrun.run.list_sep"), rest.ToArray())) : null;
            string head = DifficultyName(Challenge.DifficultyOf(chal));
            if (head == null) return list;
            return list == null ? head : head + "\n" + list;
        }


        public static string CapHelp(int cap, string siteId, RulesConfig c)
        {
            int max = Challenge.MaxPoints(siteId, c);
            return Loc.T(cap >= max ? "nightrun.challenge.cap_help_max" : "nightrun.challenge.cap_help", c.ChallengeCapStep, max);
        }


        private static string WhereText(Challenge.Def d)
        {
            if (d.Sites == null) return null;
            var names = new List<string>();
            foreach (string id in d.Sites) names.Add(Sites.Find(id).Name);
            return string.Join(Loc.T("nightrun.run.list_sep"), names.ToArray());
        }




        public static bool Open(LocationCard card, List<string> current, bool insured, RulesConfig cfg, Action<List<string>> onConfirm, Action onClosed)
        {
            Close(false);
            _card = card; _cfg = cfg;
            bool locked = card != null && !RunSession.BossClearedAt(card.Id);
            int cap = card != null ? RunSession.ChallengeCapAt(card.Id) : 0;
            bool expertCleared = card != null && RunSession.BossClearedAt(card.Id, RunDifficulty.Expert);
            _pick = new ChallengePick(card != null ? card.Id : null, current, cap, locked, insured, expertCleared, cfg);
            _onConfirm = onConfirm;
            _onClosed = onClosed;
            _intro = false;
            _diffIntro = null;
            _page = 0;
            Draw();
            if (_holder == null) { _onConfirm = null; _onClosed = null; return false; }
            string site = card.Id;
            _end = confirmed => ChallengeButtons.Closed(site, Difficulty(), confirmed);
            ProbeLog.Line("[挑战] 打开挑战窗口：" + card.Name + "，现在勾着 " + (_pick.Entries().Count == 0 ? "（无）" : Challenge.Encode(_pick.Entries())) + (insured ? "，已投保" : "")
                + (locked ? "，难关房没打通过，全灰" : "，上限 " + cap + " 点") + (expertCleared ? "，以专家攻克过" : ""));
            return true;
        }


        public static bool OpenIntro(Action onOk)
        {
            Close(false);
            _intro = true;
            _diffIntro = null;
            _onConfirm = keys => { if (onOk != null) onOk(); };
            _onClosed = null;
            DrawIntro(Loc.T("nightrun.challenge.intro"), "challenge_intro");
            if (_holder == null) { _onConfirm = null; return false; }
            ProbeLog.Line("[挑战] 弹出第一次的提示");
            return true;
        }


        public static void Close(bool notify)
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _win = null;
            _tip = null;
            _diffIntro = null;
            Action done = _onClosed;
            _onClosed = null;
            if (notify && done != null) ProbeLog.Try("挑战窗口关上之后", done);
            Action<bool> end = TakeEnd();
            if (end != null) end(false);
        }


        private static Action<bool> TakeEnd() { Action<bool> end = _end; _end = null; return end; }


        private static void Redraw() { Later(Draw); }

        private static void Later(Action draw)
        {
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => { if (_holder != null && !_intro) ProbeLog.Try("重画挑战窗口", draw); });
        }




        private static RectTransform NewLayer()
        {
            RectTransform design = Ui.Layer("nightrun_challenge", out _holder);
            if (design == null) return null;
            _holder.transform.SetAsLastSibling();
            Ui.Cover(Ui.Box(design, -2000f, -2000f, 5920f, 5080f, new Color(0f, 0f, 0f, 0.45f)));
            return design;
        }


        private static void Place(RectTransform design, float w, float h, out float wx, out float wy, out float k)
        {
            float bx, by, bw, bh;
            if (TargetBoard.BoardRect(out bx, out by, out bw, out bh, out k))
            {
                wx = Mathf.Round(bx + (bw * k - w * k) / 2f);
                wy = Mathf.Round(Mathf.Max(4f, by + (bh * k - h * k) / 2f));
                return;
            }
            TargetBoard.PlaceAbove(design, w, h, out wx, out wy, out k);
        }


        internal static void Follow()
        {
            if (_holder == null || _win == null) return;
            float wx, wy, k;
            Place((RectTransform)_win.parent, _win.sizeDelta.x, _win.sizeDelta.y, out wx, out wy, out k);
            TargetBoard.Move(_win, wx, wy, k);
        }


        internal static float WinH
        {
            get { return AreaY + AreaH + Ui.RowH + Ui.RowGap + 58f + 8f + BtnH + Pad; }
        }

        private static void Draw()
        {
            if (_diffIntro != null) { DrawIntro(Loc.T("nightrun.challenge.difficulty_intro"), "difficulty_intro"); return; }
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            DevTexts.Clear();
            RectTransform design = NewLayer();
            if (design == null) return;
            RulesConfig c = _cfg;
            float totalY = AreaY + AreaH;
            float rewardY = totalY + Ui.RowH + Ui.RowGap;
            const float rewardH = 58f;
            float btnY = rewardY + rewardH + 8f;
            float winH = WinH;
            float wx, wy, k;
            Place(design, WinW, winH, out wx, out wy, out k);
            _win = Ui.Window(design, "challenge", wx, wy, WinW, winH, Loc.T("nightrun.challenge.title"));
            _win.localScale = new Vector3(k, k, 1f);
            DevTexts.Add("标题 " + Loc.T("nightrun.challenge.title"));

            float ix = Pad, iw = WinW - 2f * Pad;

            Ui.Box(_win, ix, SiteY, iw, SiteH, Ui.SecHead);
            Ui.Text(_win, ix + 8f, SiteY, iw - 16f, SiteH, 16f, TextAlignmentOptions.Center, Ui.White, _card.Name).enableWordWrapping = false;
            DevTexts.Add("地点 " + _card.Name);
            string under = _pick.Locked ? Loc.T("nightrun.challenge.locked") : Loc.TN("nightrun.challenge.cap", _pick.Cap, _pick.Cap);
            TextMeshProUGUI lt = Ui.Text(_win, ix + iw / 2f + 120f, SiteY, iw / 2f - 132f, SiteH, 15f, TextAlignmentOptions.Right, _pick.Locked ? Ui.Bad : Ui.White, under);
            lt.enableWordWrapping = false;
            lt.enableAutoSizing = true; lt.fontSizeMin = 11f; lt.fontSizeMax = 15f;
            DevTexts.Add((_pick.Locked ? "没打通｜" : "上限｜") + under);
            if (!_pick.Locked)
            {

                lt.rectTransform.sizeDelta = new Vector2(lt.rectTransform.sizeDelta.x - CapQW, SiteH);
                Ui.Button(_win, CapQX, SiteY + 2f, CapQW - 4f, SiteH - 4f, "?", 17f, null);
                DevTexts.Add("上限问号");
                Image capHit = Ui.Box(_win, CapHitX, SiteY, ix + iw - CapHitX, SiteH, new Color(1f, 1f, 1f, 0f), true);
                capHit.gameObject.AddComponent<RowHover>().OnHover = o => { if (o) ShowCapTip(); else TipBox.Clear(_tip); };
            }


            var conds = new List<Challenge.Def>();
            foreach (Challenge.Def d in Challenge.All) if (!d.IsDifficulty) conds.Add(d);
            int pages;
            ChallengePick.Slot[] slots = ChallengePick.PageSlots(conds.Count, FirstRows, MoreRows, 2, out pages);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            DevTexts.Add("页｜" + (_page + 1) + "/" + pages);


            bool first = _page == 0;
            Challenge.Def[] ranks = Ranks();
            for (int i = 0; i < ranks.Length; i++) DrawRow(ranks[i], i, RankX(i), AreaY, ColW, RowH, c, first);
            if (first) Ui.Box(_win, ix + 12f, AreaY + RowH + Ui.RowGap + SepH / 2f - 2f, iw - 24f, 2f, Ui.SecHead);

            float top = first ? RowsY : AreaY;
            for (int i = 0; i < conds.Count; i++)
            {
                ChallengePick.Slot sl = slots[i];
                DrawRow(conds[i], sl.Row, ix + sl.Col * (ColW + Gap), top + sl.Row * (RowH + Ui.RowGap), ColW, RowH, c, sl.Page == _page);
            }


            float px = ix + (iw - PagerW) / 2f;
            if (pages > 1)
            {
                const float pbW = 40f, pw = PagerW;
                Button(px, PagerY, pbW, PagerH, "<", false, _page > 0, () => { _page--; Redraw(); });
                string pageText = Loc.T("nightrun.challenge.page", _page + 1, pages);
                Ui.Text(_win, px + pbW, PagerY, pw - 2f * pbW, PagerH, 15f, TextAlignmentOptions.Center, Ui.White, pageText).enableWordWrapping = false;
                Button(px + pw - pbW, PagerY, pbW, PagerH, ">", false, _page < pages - 1, () => { _page++; Redraw(); });
                DevTexts.Add("页码｜" + pageText);
            }

            DrawModButtons(ix, px - 2f * Gap);

            int pts = _pick.Points();
            bool over = _pick.Over();
            string totalText = _pick.Locked ? Loc.TN("nightrun.challenge.points", pts, pts) : Loc.T(over ? "nightrun.challenge.total_over" : "nightrun.challenge.total_cap", pts, _pick.Cap);
            Ui.Row(_win, ix, totalY, iw, 0, Loc.T("nightrun.challenge.total"), totalText, pts > 0 ? Ui.Warn : Ui.White);
            DevTexts.Add("合计｜" + pts);
            DevTexts.Add("合计文｜" + totalText);

            DrawReward(ix, rewardY, iw, rewardH, c);

            float half = (iw - Gap) / 2f;
            Button(ix, btnY, half, BtnH, Loc.T("nightrun.challenge.ok"), true, true, Confirm);
            Button(ix + half + Gap, btnY, iw - half - Gap, BtnH, Loc.T("nightrun.common.cancel"), false, true, () => Close(true));
            _tip = Ui.Rect(_win, "challenge_tip", 0f, 0f, WinW, winH);
        }


        private static RunDifficulty Difficulty() { return Challenge.DifficultyOf(_pick.Effective()); }





        private static void DrawModButtons(float left, float right)
        {
            string site = _card.Id;
            List<ChallengeButton> mods = ChallengeButtons.At(site);
            if (mods.Count == 0) return;
            float w = Mathf.Min(ModW, Mathf.Floor((right - left - (mods.Count - 1) * Gap) / mods.Count));
            for (int i = 0; i < mods.Count; i++)
            {
                ChallengeButton d = mods[i];
                float x = left + i * (w + Gap);
                string label = ModText.Of(d.Source, d.NameKey);
                UiButton b = Button(x, PagerY, w, PagerH, label, false, true, () => ChallengeButtons.Click(d, site, Difficulty()));
                b.Label.enableWordWrapping = false;
                b.Label.overflowMode = TextOverflowModes.Ellipsis;
                b.Label.enableAutoSizing = true; b.Label.fontSizeMin = 9f; b.Label.fontSizeMax = 15f;
                string tip = label + (d.DescKey != null ? "\n" + ModText.Of(d.Source, d.DescKey) : "") + "\n" + Loc.T("nightrun.common.from_mod", ModText.SourceName(d.Source));
                DevTexts.Add("模组按钮 " + d.Source + " " + d.Name + "｜" + tip.Replace("\n", " / "));
                b.OnHover = o => { if (_tip == null) return; if (o) TipBox.Show(_tip, tip, x, PagerY, w, PagerH, WinW, WinH, above: true); else TipBox.Clear(_tip); };
            }
        }


        private static Challenge.Def[] Ranks() { return Array.FindAll(Challenge.All, d => d.IsDifficulty); }
        private static float RankX(int i) { return Pad + i * (ColW + Gap); }

        private const float CapQW = 36f;
        private static float CapQX { get { return WinW - Pad - CapQW; } }
        private static float CapHitX { get { return CapQX - 200f; } }

        private static void ShowCapTip()
        {
            if (_tip == null || _card == null) return;
            string tip = Loc.T("nightrun.challenge.cap_title") + "\n" + CapHelp(_pick.Cap, _card.Id, _cfg);
            TipBox.Show(_tip, tip, CapHitX, SiteY, WinW - Pad - CapHitX, SiteH, WinW, WinH, width: 420f);
        }


        public static string DevCapTip()
        {
            if (_holder == null || IntroOpen || _pick == null || _pick.Locked) return null;
            ShowCapTip();
            return TipBox.DevLast;
        }


        private static void DrawReward(float ix, float rewardY, float iw, float rewardH, RulesConfig c)
        {
            int pts = _pick.RewardPoints();
            Ui.RowBg(_win, ix, rewardY, iw, 1, rewardH);
            Ui.Text(_win, ix + 12f, rewardY, 160f, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Left, Ui.White, Loc.T("nightrun.challenge.reward")).enableWordWrapping = false;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string main = pts > 0 ? Loc.T("nightrun.challenge.reward_value", Challenge.ExtraMean(pts, _card.Id, c).ToString("0.#", inv)) : Loc.T("nightrun.board.tonight_none");
            TextMeshProUGUI mv = Ui.Text(_win, ix + 170f, rewardY, iw - 182f, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Right, pts > 0 ? Ui.Cyan : Ui.White, main);
            mv.enableWordWrapping = false;
            DevTexts.Add("奖励｜" + main);
            if (pts > 0)
            {
                bool over = _pick.Over();
                string sub = over ? Loc.T("nightrun.challenge.over_warn", _pick.Cap, Challenge.NextCap(_pick.Cap, _pick.Points(), Challenge.MaxPoints(_card.Id, c), c.ChallengeCapStep))
                    : Loc.T(pts >= c.ChallengeOddityFromPoints ? "nightrun.challenge.reward_note_odd" : "nightrun.challenge.reward_note");
                TextMeshProUGUI sv = Ui.Text(_win, ix + 12f, rewardY + 30f, iw - 24f, 22f, 13f, TextAlignmentOptions.Right, over ? Ui.Warn : Ui.Dim, sub);
                sv.enableWordWrapping = false;
                sv.enableAutoSizing = true; sv.fontSizeMin = 10f; sv.fontSizeMax = 13f;
                DevTexts.Add((over ? "越级｜" : "奖励小字｜") + sub);
            }
        }





        private static void DrawRow(Challenge.Def d, int i, float x, float y, float w, float h, RulesConfig c, bool shown)
        {
            bool usable = _pick.Usable(d);
            int lv = usable ? _pick.LevelNow(d.Key) : 0;
            int lockLv = usable && !d.IsDifficulty ? _pick.LockedLevel(d.Key) : 0;
            bool on = lv > 0, ranked = d.MaxLevel > 1, locked = lockLv > 0 && on;
            bool clickable = usable && !locked;
            string nameText = Loc.T(KeyPrefix + d.Key + "_name");
            if (locked) nameText = Loc.T("nightrun.challenge.locked_by", nameText, DifficultyName(_pick.Difficulty));
            string desc = Desc(d, Challenge.DescKey(d, _card != null ? _card.Id : null, _pick.Insured, _pick.Entries()), c);
            if (_card != null && !Challenge.At(d, _card.Id)) desc = Loc.T("nightrun.challenge.only_at", desc, WhereText(d));
            else if (d.BarsInsurance && _pick.Insured) { }
            else if (_pick.NeedsLookoutNow(d)) desc = Loc.T("nightrun.challenge.need_lookout", desc);

            int per = Challenge.Points(d.Key, c), pts = d.IsDifficulty ? _pick.BundlePoints(d.Key) : per * Math.Max(1, lv);
            string ptsText = Loc.TN("nightrun.challenge.points", pts, pts);
            string levelText = ranked ? Loc.T("nightrun.challenge.level", lv) : "";
            string state = !usable ? "灰" : locked ? "锁着" : on ? "勾着" : "没勾";
            DevTexts.Add("条件 " + d.Key + "｜" + nameText + "｜" + desc + "｜" + ptsText + (ranked ? "｜" + levelText : "") + "｜" + state);
            if (!shown) { DevTexts.Add("不在这一页｜" + d.Key); return; }

            Ui.RowBg(_win, x, y, w, i, h);


            string tip = d.IsDifficulty ? DifficultyTip(d.Key, _card.Id, c, on) : null;
            if (clickable || tip != null)
            {
                Image hit = Ui.Box(_win, x, y, w, h, new Color(1f, 1f, 1f, 0f), true);
                if (clickable)
                {
                    CardClick cc = hit.gameObject.AddComponent<CardClick>();
                    cc.Hover = hit;
                    string key = d.Key;
                    cc.OnClick = () => Toggle(key);
                }
                if (tip != null)
                {
                    string shownTip = tip;
                    float rx = x, ry = y, rw = w, rh = h;
                    var hv = hit.gameObject.AddComponent<RowHover>();
                    hv.OnHover = o => { if (_tip == null) return; if (o) TipBox.Show(_tip, shownTip, rx, ry, rw, rh, WinW, WinH); else TipBox.Clear(_tip); };
                    DevTexts.Add("难度说明 " + d.Key + "｜" + shownTip.Replace("\n", " / "));
                }
            }

            const float box = 26f;
            float bx = x + 14f, by = y + (h - box) / 2f;
            Ui.Frame(_win, bx, by, box, box, 2f, clickable || usable && on && !locked ? Ui.Cyan : Ui.CardEdge);
            if (on) Ui.Box(_win, bx + 6f, by + 6f, box - 12f, box - 12f, locked ? Ui.Dim : Ui.Cyan);
            const float ptsW = 70f, rankW = 128f;

            bool stepper = ranked && (_card == null || Challenge.At(d, _card.Id));
            float tx = bx + box + 14f, tw = w - (tx - x) - ptsW - 12f - (stepper ? rankW + 16f : 0f);
            Color nameColor = usable ? Ui.White : Ui.Dim;
            const float nameH = 22f, descH = 18f;
            TextMeshProUGUI nm = Ui.Text(_win, tx, y + 6f, tw, nameH, 16f, TextAlignmentOptions.Left, nameColor, nameText);
            nm.fontStyle = FontStyles.Bold;
            nm.enableWordWrapping = false;
            nm.enableAutoSizing = true; nm.fontSizeMin = 11f; nm.fontSizeMax = 16f;
            TextMeshProUGUI ds = Ui.Text(_win, tx, y + h - descH - 6f, tw, descH, 13f, TextAlignmentOptions.Left, Ui.Dim, desc);
            ds.enableWordWrapping = false;
            ds.enableAutoSizing = true; ds.fontSizeMin = 9f; ds.fontSizeMax = 13f;
            ds.ForceMeshUpdate();
            if (ds.textBounds.size.x > tw + 1f) DevTexts.Add("说明出格｜" + d.Key);
            TextMeshProUGUI pv = Ui.Text(_win, x + w - 12f - ptsW, y, ptsW, h, 17f, TextAlignmentOptions.Right, !usable ? Ui.Dim : on ? Ui.Warn : Ui.White, ptsText);
            pv.enableWordWrapping = false;
            if (stepper)
            {

                float rx = x + w - 12f - ptsW - 8f - rankW;
                const float sb = 30f;
                string key = d.Key;
                Button(rx, y + (h - sb) / 2f, sb, sb, "-", false, usable && _pick.CanStepDown(key), () => Step(key, -1));
                Ui.Text(_win, rx + sb, y, rankW - 2f * sb, h, 15f, TextAlignmentOptions.Center, !usable ? Ui.Dim : on ? Ui.Warn : Ui.Dim, levelText).enableWordWrapping = false;
                Button(rx + rankW - sb, y + (h - sb) / 2f, sb, sb, "+", false, usable && lv < d.MaxLevel, () => Step(key, 1));
            }
        }

        private static UiButton Button(float x, float y, float w, float h, string label, bool primary, bool usable, Action onClick)
        {
            UiButton b = Ui.Button(_win, x, y, w, h, label, 15f, () =>
            {
                if (onClick == null) return;
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("挑战窗口按钮 " + label, onClick); ProbeLog.Flush(); });
            });
            b.Usable = usable;
            b.Primary = primary && usable;
            b.Apply();
            DevTexts.Add("按钮 " + label + (usable ? "" : "（暗）") + (primary ? "（主）" : ""));
            return b;
        }


        private static void DrawIntro(string body, string name)
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _tip = null;
            DevTexts.Clear();
            RectTransform design = NewLayer();
            if (design == null) return;
            float tw = IntroW - 2f * (Pad + 20f);
            float bodyH = Ui.NoteH(body, tw, 17f);
            float bodyY = Ui.WinTop + 18f;
            float btnY = bodyY + bodyH + 28f;
            float winH = btnY + BtnH + Pad;
            float wx, wy, k;
            Place(design, IntroW, winH, out wx, out wy, out k);
            _win = Ui.Window(design, name, wx, wy, IntroW, winH, Loc.T("nightrun.challenge.intro_title"));
            _win.localScale = new Vector3(k, k, 1f);
            Ui.Note(_win, Pad + 20f, bodyY, tw, body, Ui.White, 17f);
            DevTexts.Add("标题 " + Loc.T("nightrun.challenge.intro_title"));
            DevTexts.Add("正文 " + body);
            Button(Pad, btnY, IntroW - 2f * Pad, BtnH, Loc.T("nightrun.challenge.ok"), true, true, IntroOk);
        }




        private static bool NeedDifficultyIntro(string key)
        {
            Challenge.Def d = Challenge.Of(key);
            if (d == null || !d.IsDifficulty || _pick.LevelNow(key) > 0 || !_pick.Usable(d)) return false;
            bool seen = true;
            ProbeLog.Try("读难度提示弹过没有", () => seen = ModHelper.GetModDataInt(NightRunMod.Id, DifficultyIntroKey, 0) > 0);
            return !seen;
        }


        private static void Toggle(string key)
        {
            if (NeedDifficultyIntro(key))
            {
                _diffIntro = key;
                ProbeLog.Line("[挑战] 第一次勾 " + key + "，先弹难度提示");
                Draw();
                return;
            }
            if (!Change(() => _pick.Toggle(key), false)) return;
            ProbeLog.Line("[挑战] 点了 " + key + "，现在 " + Challenge.Encode(_pick.Entries()) + "，" + _pick.Points() + " 点");
        }


        private static void Step(string key, int by)
        {
            if (!Change(() => _pick.Step(key, by), false)) return;
            ProbeLog.Line("[挑战] " + key + " 改成 " + _pick.LevelNow(key) + " 级，现在 " + _pick.Points() + " 点");
        }





        private static bool Change(Func<bool> change, bool now)
        {
            RunDifficulty was = Difficulty();
            if (!change()) return false;
            RunDifficulty after = Difficulty();
            string site = _pick.SiteId;
            Action draw = () =>
            {
                Draw();
                if (after != was) ChallengeButtons.Changed(site, after);
            };
            if (now) draw(); else Later(draw);
            return true;
        }

        private static void Confirm()
        {

            List<string> keys = _pick.Entries();
            Action<List<string>> ok = _onConfirm;
            _onConfirm = null;
            Action<bool> end = TakeEnd();
            Close(false);
            if (ok != null) ok(keys);
            if (end != null) end(true);
        }

        private static void IntroOk()
        {
            if (_diffIntro != null)
            {

                string key = _diffIntro;
                _diffIntro = null;
                ProbeLog.Try("记难度提示弹过", () => ModHelper.SetModDataInt(NightRunMod.Id, DifficultyIntroKey, 1));
                Change(() => _pick.Toggle(key), true);
                ProbeLog.Line("[挑战] 难度提示点了确认，勾上 " + key + "，现在 " + _pick.Points() + " 点");
                return;
            }
            Action<List<string>> ok = _onConfirm;
            _onConfirm = null;
            Close(false);
            if (ok != null) ok(null);
        }




        public static bool DevToggle(string key)
        {
            if (_holder == null || IntroOpen || _pick == null) return false;
            if (NeedDifficultyIntro(key)) { _diffIntro = key; Draw(); return true; }
            return Change(() => _pick.Toggle(key), true);
        }


        public static bool DevStep(string key, int by)
        {
            if (_holder == null || IntroOpen || _pick == null) return false;
            return Change(() => _pick.Step(key, by), true);
        }


        public static bool DevConfirm()
        {
            if (_holder == null) return false;
            if (IntroOpen) IntroOk(); else Confirm();
            return true;
        }


        public static bool DevCancel()
        {
            if (_holder == null || IntroOpen) return false;
            Close(true);
            return true;
        }


        public static int DevPage(int page)
        {
            if (_holder == null || IntroOpen) return 0;
            _page = page - 1;
            Draw();
            return _page + 1;
        }


        public static int DevPageNow { get { return _holder == null || IntroOpen ? 0 : _page + 1; } }


        public static int DevLevel(string key) { return _holder == null || _pick == null ? -1 : _pick.LevelNow(key); }


        public static string DevDifficultyTip(string key)
        {
            if (_holder == null || IntroOpen || _tip == null || _card == null || _page != 0) return null;
            Challenge.Def d = Challenge.Of(key);
            if (d == null || !d.IsDifficulty) return null;
            string tip = DifficultyTip(key, _card.Id, _cfg, _pick.LevelNow(key) > 0);
            float x = RankX(Array.IndexOf(Ranks(), d));
            TipBox.Show(_tip, tip, x, AreaY, ColW, RowH, WinW, WinH);
            return TipBox.DevLast;
        }
    }
}
