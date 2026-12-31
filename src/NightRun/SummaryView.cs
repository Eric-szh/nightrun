using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal sealed class SumItem
    {
        public string Name, Value, Text;
        public Color Color = Ui.White;

        public Func<RectTransform, float, float, float, float> Draw;

        public Action<RectTransform, float, float, float> DrawLast;

        public bool Joined;

        public int PagedCount;
        public Func<RectTransform, float, float, float, int, int, float> DrawPage;
    }


    internal sealed class SumBlock
    {
        public string Title;

        public string Aside;

        public bool Dense;
        public readonly List<SumItem> Items = new List<SumItem>();
        public SumBlock(string title) { Title = title; }
        public SumBlock Row(string name, string value, Color color) { Items.Add(new SumItem { Name = name, Value = value, Color = color }); return this; }
        public SumBlock Note(string text, Color color) { if (!string.IsNullOrEmpty(text)) Items.Add(new SumItem { Text = text, Color = color }); return this; }
        public SumBlock Paged(int count, Func<RectTransform, float, float, float, int, int, float> draw) { Items.Add(new SumItem { PagedCount = count, DrawPage = draw }); return this; }


        public SumBlock Sub(string text, string value, Color color)
        {
            Items.Add(new SumItem { Text = text, Value = value, Joined = true, Draw = (p, x, y, w) => SummaryDraw.Sub(p, x, y, w, text, value, color) });
            return this;
        }


        public SumBlock Line()
        {
            Items.Add(new SumItem { Joined = true, Draw = (p, x, y, w) => { Ui.Box(p, x + 4f, y + 3f, w - 8f, 1f, Ui.CyanDim); return y + 8f; } });
            return this;
        }
    }


    internal sealed class SummarySpec
    {
        public string Title;
        public SumBlock Left;
        public readonly List<SumBlock> Right = new List<SumBlock>();
        public string BackLabel = NightRun.Rules.Loc.T("nightrun.summary.back");
        public Action OnBack;
        public bool Escaped;
    }














    internal static class SummaryView
    {

        private const float Pad = Ui.WinPad, Gap = Ui.WinPad;
        private const float LeftW = 616f;
        private const float W = 1100f;
        private const float RightW = W - 2f * Pad - LeftW - Gap;
        private const float BtnH = 36f;
        internal const float In = 8f;
        private const float DenseH = 25f, DenseGap = 2f;

        private static GameObject _holder;

        private static readonly List<List<CanvasGroup>> _items = new List<List<CanvasGroup>>();
        private static readonly List<List<CanvasGroup>> _lastItems = new List<List<CanvasGroup>>();
        private static bool _departed;
        private static Action _rebuild;
        private static int _token;
        private static float _builtTop = -1f, _builtMid = -1f;
        private static bool _builtBagBtn;

        private static int _page, _take = int.MaxValue, _pagedCount;
        private static RectTransform _tip;
        private static string _devGeom = "（没开）";

        public static string DevTexts = "";
        private static float _devWinBottom, _devContentBottom, _devBagTop, _devX, _devY, _devW;
        private static bool _devCentered;

        public static bool IsOpen { get { return _holder != null; } }

        internal static Action DevBack;

        internal static Action DevNextPage;
        internal static string DevPage = "";


        public static RectTransform TipLayer() { return _tip; }

        public static void Close()
        {
            _token++;
            SummaryIntro.Reset();
            _items.Clear();
            _departed = false;
            _page = 0;
            if (_holder == null) return;
            try { UnityEngine.Object.Destroy(_holder); }
            catch (Exception e) { ProbeLog.Line("!! 关结算窗口出错: " + e.GetType().Name + ": " + e.Message); }
            _holder = null;
            _tip = null;
            GearFold.Release();
            ProbeLog.Line("[窗口] 关了 " + RunSession.SummaryId);
            WinReport.Closed("结算");
            BagDock.SummaryClosed();
            BagDock.Sync("结算窗口关了");
        }


        internal static float DevBuiltTop { get { return _builtTop; } }


        internal static void RelayoutIfChanged()
        {
            if (_holder == null || _rebuild == null) return;
            float top, mid;
            BagGeom(out top, out mid);
            if (Mathf.Abs(top - _builtTop) <= 0.5f && Mathf.Abs(mid - _builtMid) <= 0.5f && _builtBagBtn == BagDock.SummaryButton) return;
            ProbeLog.Line("[窗口] 结算窗口：地面窗口顶边 " + _builtTop + " → " + top + "，重画（背包换了模式）");
            ProbeLog.Try("重画结算窗口", _rebuild);
        }


        public static void Show(SummarySpec spec, Action rebuild) { Build(spec, rebuild, int.MaxValue); }



        internal static int DevBuilds;

        private static void Build(SummarySpec spec, Action rebuild, int take)
        {
            DevBuilds++;
            _take = take;
            _pagedCount = 0;
            DevNextPage = null;
            DevPage = "";
            _rebuild = rebuild;
            bool was = _holder != null;
            _items.Clear();
            _lastItems.Clear();
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _tip = null;
            RectTransform design = Ui.Layer("nightrun_summary", out _holder);
            if (design == null) return;
            if (!was) GearFold.Hold();
#if !NR_RELEASE
            RunSession.DevFailMid("窗口画到一半");
#endif
            BagDock.Sync("结算窗口");

            float bagTop, bagRight;
            string how = BagGeom(out bagTop, out bagRight);
            _builtTop = bagTop;
            _builtMid = bagRight;


            RectTransform back = Ui.Rect(design, "summary_back", 0f, 0f, 0f, 0f);
            RectTransform front = Ui.Rect(design, "summary_front", 0f, 0f, 0f, 0f);
            float top = Ui.WinTop;


            float lx = Pad, ly = top + Ui.SecHeadH + 8f;
            if (spec.Left != null) ly = SafeItems(front, spec.Left, lx + In, ly, LeftW - 2f * In);
            float leftBottom = ly + 4f;


            float rx = Pad + LeftW + Gap, ry = top;
            var blocks = new List<KeyValuePair<SumBlock, Vector2>>();
            foreach (SumBlock b in spec.Right)
            {
                if (b == null) continue;
                float by = ry + Ui.SecHeadH;
                if (b.Aside == null) by = SafeItems(front, b, rx + In, by + 8f, RightW - 2f * In) + 4f;
                blocks.Add(new KeyValuePair<SumBlock, Vector2>(b, new Vector2(ry, by)));
                ry = by + Gap;
            }
            _items.AddRange(_lastItems);
            float rightBottom = ry + BtnH;
            float bottom = Mathf.Max(leftBottom, rightBottom);

            float h = Mathf.Ceil(bottom + Pad);
            float x = Mathf.Round(Mathf.Clamp(Mathf.Min(bagRight - W, (1920f - W) / 2f), 8f, 1920f - W - 8f));

            bool centered = !BagDock.Reserving;
            float y = centered ? Mathf.Round((bagTop - h) / 2f) : bagTop - h;

            PixelWindow measuredBag;
            if (!BagDock.SummaryDecided && BagDock.Current == BagDock.Mode.Pinned && BagDock.PinnedBag(out measuredBag))
            {
                BagDock.SummaryMarkDecided();
                if ((y < 2f || BagDock.SummaryNoFit) && BagDock.SummaryAutoCollapse()) { Show(spec, rebuild); return; }
            }

            float limit = bagTop - (centered ? 4f : 2f);
            if (h > limit && _pagedCount > 0 && take > 1 && rightBottom > leftBottom)
            {
                int shown = Mathf.Min(take, _pagedCount);
                int less = Mathf.Max(1, Mathf.CeilToInt((h - limit) / (Ui.RowH + Ui.RowGap)));
                Build(spec, rebuild, Mathf.Max(1, shown - less));
                return;
            }
            float scale = h > limit ? limit / h : 1f;
            if (scale < 1f)
            {
                ProbeLog.Line("!! 结算窗口高 " + h + "，背包窗口顶边 " + bagTop + "，放不下，缩到 " + scale);
                y = 2f;
            }
            RectTransform win = Ui.Window(design, "summary", x, y, W, h, spec.Title ?? "");
            if (scale < 1f) win.localScale = new Vector3(scale, scale, 1f);
            back.SetParent(win, false);
            front.SetParent(win, false);
            back.SetAsLastSibling();
            front.SetAsLastSibling();

            if (spec.Left != null) Ui.Section(back, lx, top, LeftW, bottom - top, spec.Left.Title);
            foreach (KeyValuePair<SumBlock, Vector2> kv in blocks)
                Ui.Section(back, rx, kv.Value.x, RightW, kv.Value.y - kv.Value.x, kv.Key.Title, kv.Key.Aside);

            Action back2 = spec.OnBack;
            DevBack = back2;

            _builtBagBtn = BagDock.SummaryButton;
            float bagBtnW = 0f;
            if (_builtBagBtn)
            {
                string bagLabel = Loc.T("nightrun.battle.btn_bag");
                bagBtnW = Mathf.Max(96f, Ui.TextW(bagLabel, 16f) + 32f);
                string bagTip = Loc.T("nightrun.battle.bag_tip", KeyBinds.Name(KeyBinds.Bag));
                TipButton(front, rx, bottom - BtnH, bagBtnW, BtnH, bagLabel, 16f, () => KeyBinds.Dispatch(KeyBinds.Bag, "按钮"), bagTip, () => _tip, W, h);
                bagBtnW += Gap;
            }
            TipButton(front, rx + bagBtnW, bottom - BtnH, RightW - bagBtnW, BtnH, spec.BackLabel, 16f, back2, null, () => _tip, W, h);


            if (spec.Escaped && !_departed) { _departed = true; ProbeLog.Try("撤离的声音", () => NightSfx.Vanilla("撤离", "SHIP_UNDOCK")); }
            var intro = new List<List<CanvasGroup>>(_items);
            ProbeLog.Try("结算逐项出现", () => SummaryIntro.Attach(win, intro));

            _tip = Ui.Rect(win, "summary_tip", 0f, 0f, W, h);
            _tip.SetAsLastSibling();

            ProbeLog.Try("记结算窗口的排法", () =>
            {
#if !NR_RELEASE
                RunSession.DevFailMid("窗口画完以后");
#endif
                _devX = x; _devW = W; _devY = y; _devCentered = centered;
                _devWinBottom = y + h * scale;
                _devContentBottom = y + bottom * scale;
                _devBagTop = bagTop;
                var texts = new List<string> { spec.Title };
                var all = new List<SumBlock>();
                if (spec.Left != null) all.Add(spec.Left);
                all.AddRange(spec.Right);
                foreach (SumBlock b in all)
                {
                    if (b == null) continue;
                    texts.Add("【" + b.Title + "】" + b.Aside);
                    foreach (SumItem it in b.Items)
                        if (it.Name != null) texts.Add(it.Name + "…" + it.Value);
                        else if (!string.IsNullOrEmpty(it.Text)) texts.Add(it.Text + (it.Value != null ? "…" + it.Value : ""));
                }
                texts.Add("[" + spec.BackLabel + "]");
                DevTexts = string.Join("｜", texts.ToArray());
                _devGeom = "窗口 x " + x + "–" + (x + W) + "、y " + y + "–" + (y + h) + "；内容底 " + (y + bottom) + "；地面窗口顶边 " + Mathf.Round(bagTop * 10f) / 10f
                    + "、右边 " + Mathf.Round(bagRight * 10f) / 10f + "（" + how + "）；左块内容到 " + Mathf.Round(leftBottom) + "，右边到 " + Mathf.Round(rightBottom) + "（窗口内）";
                ProbeLog.Line("[窗口] " + (was ? "重画" : "开了") + " " + RunSession.SummaryId + "（" + spec.Title + "），" + _devGeom);
                WinReport.Note("结算", win, RunSession.SummaryId);
            });
            int token = ++_token;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }


        private static float SafeItems(RectTransform parent, SumBlock b, float x, float y, float w)
        {
            int kids = parent.childCount, groups = _items.Count, last = _lastItems.Count;
            float end = y;
            bool ok = false;
            ProbeLog.Try("结算窗口：画“" + b.Title + "”", () => { end = Items(parent, b, x, y, w); ok = true; });
            if (ok) return end;
            for (int c = parent.childCount - 1; c >= kids; c--)
            {
                GameObject half = parent.GetChild(c).gameObject;
                half.SetActive(false);
                UnityEngine.Object.Destroy(half);
            }
            _items.RemoveRange(groups, _items.Count - groups);
            _lastItems.RemoveRange(last, _lastItems.Count - last);
            return y;
        }


        private static float Items(RectTransform parent, SumBlock b, float x, float y, float w)
        {
            int i = 0;
            foreach (SumItem it in b.Items)
            {
                int first = parent.childCount;
                if (it.DrawPage != null)
                {
                    y = Page(parent, it, x, y, w);
                }
                else if (it.Draw != null)
                {
                    float at = y;
                    y = it.Draw(parent, x, y, w);
                    if (it.DrawLast != null)
                    {
                        int mark = parent.childCount;
                        it.DrawLast(parent, x, at, w);
                        _lastItems.Add(Groups(parent, mark, parent.childCount));
                        AddItem(Groups(parent, first, mark), it.Joined);
                        continue;
                    }
                }
                else if (it.Name != null)
                {
                    y = b.Dense ? Ui.Row(parent, x, y, w, i++, it.Name, it.Value ?? "", it.Color, 15f, DenseH, DenseGap) : Ui.Row(parent, x, y, w, i++, it.Name, it.Value ?? "", it.Color);
                }
                else if (!string.IsNullOrEmpty(it.Text))
                {
                    y = Ui.Note(parent, x + 4f, y, w - 8f, it.Text, it.Color) + 2f;
                }
                AddItem(Groups(parent, first, parent.childCount), it.Joined);
            }
            return y;
        }

        private static List<CanvasGroup> Groups(RectTransform parent, int from, int to)
        {
            var made = new List<CanvasGroup>();
            for (int c = from; c < to; c++) made.Add(parent.GetChild(c).gameObject.AddComponent<CanvasGroup>());
            return made;
        }

        private static void AddItem(List<CanvasGroup> made, bool joined)
        {
            if (made.Count == 0) return;
            if (joined && _items.Count > 0) _items[_items.Count - 1].AddRange(made);
            else _items.Add(made);
        }


        private static float Page(RectTransform parent, SumItem it, float x, float y, float w)
        {
            _pagedCount = it.PagedCount;
            Action next;
            string desc;
            y = Pager(parent, x, y, w, it.PagedCount, _take, _page, it.DrawPage,
                p => { _page = p; if (_rebuild != null) _rebuild(); }, () => _tip, out next, out desc);
            if (next != null) { DevNextPage = next; DevPage = desc; }
            return y;
        }






        internal static float Pager(RectTransform parent, float x, float y, float w, int count, int take, int page,
            Func<RectTransform, float, float, float, int, int, float> draw, Action<int> turn, Func<RectTransform> tipLayer, out Action next, out string desc)
        {
            next = null;
            desc = "";
            int per = Mathf.Max(1, Mathf.Min(take, count));
            int pages = Mathf.Max(1, (count + per - 1) / per);
            int now = page % pages;
            int from = now * per;
            y = draw(parent, x, y, w, from, per);
            if (pages <= 1) return y;
            y += (per - Mathf.Min(per, count - from)) * (Ui.RowH + Ui.RowGap);
            string label = Loc.T("nightrun.route.care_page", now + 1, pages);
            float bw = Mathf.Max(96f, Ui.TextW(label, 14f) + 24f), bh = Ui.RowH - 4f;
            next = () => turn((now + 1) % pages);
            TipButton(parent, x + w - bw - 4f, y + 2f, bw, bh, label, 14f, next, null, tipLayer, 0f, 0f);
            desc = "第 " + (now + 1) + "/" + pages + " 页，一页 " + per + " 个，共 " + count + " 个";
            return y + bh + 4f;
        }






        public static UiButton TipButton(RectTransform parent, float x, float y, float w, float h, string label, float size, Action act, string tip,
            Func<RectTransform> tipLayer, float boundsW, float boundsH)
        {
            UiButton b = Ui.Button(parent, x, y, w, h, label, size, () =>
            {
                if (act == null) return;
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("按钮 " + label, act); ProbeLog.Flush(); });
            });
            if (!string.IsNullOrEmpty(tip))
                b.OnHover = on =>
                {
                    if (BattleView.RealInputBlocked) return;
                    RectTransform l = tipLayer != null ? tipLayer() : null;
                    if (l == null) return;

                    float bw = boundsW > 0f ? boundsW : l.rect.width, bh = boundsH > 0f ? boundsH : l.rect.height;
                    if (on) TipBox.Show(l, tip, x, y, w, h, bw, bh);
                    else TipBox.Clear(l);
                };
            b.Apply();
            return b;
        }







        private static string BagGeom(out float top, out float right)
        {
            float scale = 0.4994f, canvasW = 959f, freeH = 358f, bagRight = 456.7f + 218.5f;
            bool measured = false;
            RectTransform host = Ui.Host();
            if (host != null && host.localScale.y > 0f) scale = host.localScale.y;
            var canvas = host != null ? host.parent as RectTransform : null;
            if (canvas != null && canvas.rect.width > 1f) canvasW = canvas.rect.width;

            freeH = BagDock.FreeH(freeH);
            PixelWindow bag;
            if (BagDock.PinnedBag(out bag))
            {
                RectTransform b = bag.rectTransform;
                bagRight = (BagDrag.Moved ? BagDrag.HomeX(bag) : b.anchoredPosition.x) + bag.widthPixels * b.localScale.x;
                measured = true;
            }
            else
            {

                PixelWindow hidden = BagDock.Bag;
                RectTransform hb = hidden != null ? hidden.rectTransform : null;
                if (hb != null && hb.anchoredPosition != Vector2.zero && BagDock.Night && _holder != null) bagRight = (BagDrag.Moved ? BagDrag.HomeX(hidden) : hb.anchoredPosition.x) + hidden.widthPixels * hb.localScale.x;
            }
            top = freeH / scale;

            right = BagDock.Split ? 1920f : (bagRight - canvasW / 2f) / scale + 960f;
            return (measured ? "量到的" : "背包窗口还没摆好，按旧数") + "：顶边 " + freeH + "、右边 " + bagRight + "（画布单位），画布宽 " + canvasW + "，缩放 " + scale;
        }


        private static void Watch(int token)
        {
            if (token != _token || _holder == null) return;
            if (RunSession.BackHome) { ProbeLog.Try("回店后结算窗口还开着", () => RunSession.HomeSteps.Stranded("开着时看到的")); return; }
            float top, mid;
            BagGeom(out top, out mid);
            if ((Mathf.Abs(top - _builtTop) > 0.5f || Mathf.Abs(mid - _builtMid) > 0.5f || _builtBagBtn != BagDock.SummaryButton) && _rebuild != null)
            {
                ProbeLog.Line("[窗口] 结算窗口：地面窗口顶边 " + _builtTop + " → " + top + "、右边 " + _builtMid + " → " + mid + "，重画");
                ProbeLog.Try("重画结算窗口", _rebuild);
                return;
            }
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => Watch(token));
        }





        public static string DevGeom(out bool ok)
        {
            ok = false;
            if (_holder == null) return "（没开）";
            float top, mid;
            BagGeom(out top, out mid);
            float above = _devY, below = top - _devWinBottom;
            bool seam = _devCentered ? above >= 0f && Mathf.Abs(above - below) <= 1f : Mathf.Abs(below) <= 0.5f;
            bool shown = _devContentBottom <= top + 0.5f;
            bool inside = _devX >= 0f && _devX + _devW <= 1920f && _devWinBottom - _devContentBottom >= 0f;
            bool notRight = _devX <= (1920f - W) / 2f + 0.5f;
            ok = seam && shown && inside && notRight;
            return _devGeom + "；现在量的地面窗口顶边 " + Mathf.Round(top * 10f) / 10f + "、右边 " + Mathf.Round(mid * 10f) / 10f
                + "；上边距 " + Mathf.Round(above * 10f) / 10f + "、下边距 " + Mathf.Round(below * 10f) / 10f
                + (_devCentered ? (seam ? "；背包收起，上下居中" : "；!! 背包收起但上下边距不一样") : seam ? "；底边贴着地面窗口顶边" : "；!! 底边 " + _devWinBottom + " 没对上地面窗口顶边")
                + (shown ? "" : "；!! 内容压到地面窗口下面了") + (inside ? "" : "；!! 左右出了屏幕")
                + (notRight ? "" : "；!! 比左右居中更靠右（x " + _devX + "）");
        }
    }
}
