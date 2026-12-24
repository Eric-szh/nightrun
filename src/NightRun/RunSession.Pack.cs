using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static partial class RunSession
    {
        private static LocationCard _packCard;


        private static bool _caseEquipped;

        private static void OpenPack(LocationCard card, int alert)
        {
            if (HeadingHome || _route != null || !Active || LookWindow.IsOpen) return;
            if (!card.Open)
            {
                ProbeLog.Line("[门槛] " + card.Name + " 尚未开放，不整备");
                return;
            }
            CloseShelf("整备", false);
            _packCard = card;
            _trip.PresetNote = "";
            _packMissPage = 0;
            if (!StoreShelf.Open(() => CloseShelf("整备点了返回", true), DrawPackBar, PackKey))
            {
                ProbeLog.Line("!! [整备] 库存窗口打不开，直接出发");
                _packCard = null;
                StartRun(card, alert);
                return;
            }
            TargetBoard.SetShown(false);
            if (!_caseEquipped)
            {
                _caseEquipped = true;
                ProbeLog.Try("装备箱上身", EquipFromCase);
            }
            StoreShelf.RedrawBar();
            ProbeLog.Flush();
        }

        private static void DepartFromPack()
        {
            LocationCard card = _packCard;
            if (card == null || _route != null) return;
            StartRun(card, TargetBoard.ReadAlert(card, Cfg));

            if (_route == null) CloseShelf("出发没成", true);
        }


        private static string PackKey()
        {
            Rect inv, bag;
            string at = PackScreenRects(out inv, out bag) ? inv.ToString("F0") + bag.ToString("F0") : "";
            return at + "#" + (MissingKey() ?? "") + "#" + _caseNote + "#" + _trip.PresetNote + "#" + GameBridge.StillNeeded(GameBridge.DecodeEntries(ReadPreset())).Count;
        }


        private static bool PackScreenRects(out Rect inv, out Rect bag)
        {
            inv = bag = new Rect();
            PixelWindow b;
            if (!StoreShelf.WindowActive || !BagDock.ShownBag(out b)) return false;
            return PackScreenRect(StoreShelf.DevWindow, out inv) && PackScreenRect(b, out bag);
        }

        private static bool PackScreenRect(PixelWindow w, out Rect r)
        {
            r = new Rect();
            if (w == null || w.rectTransform == null) return false;
            RectTransform rt = w.rectTransform;

            var c = new[] { rt.TransformPoint(new Vector3(0f, -w.heightPixels, 0f)), Vector3.zero, rt.TransformPoint(new Vector3(w.widthPixels, 0f, 0f)) };
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), z = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            r = Rect.MinMaxRect(a.x, a.y, z.x, z.y);
            return r.width > 1f && r.height > 1f;
        }





        private static Rect PackColumn(RectTransform design)
        {
            const float gap = 10f, maxW = 330f, minW = 250f, edge = 1908f;
            Rect si, sb;
            if (!PackScreenRects(out si, out sb)) return new Rect(edge - maxW, 340f, maxW, 730f);
            Canvas dc = design.GetComponentInParent<Canvas>();
            Camera dcam = dc != null && dc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dc.rootCanvas.worldCamera : null;
            System.Func<Rect, Rect> to = r =>
            {
                Vector2 a, z;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(design, new Vector2(r.xMin, r.yMax), dcam, out a);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(design, new Vector2(r.xMax, r.yMin), dcam, out z);
                return Rect.MinMaxRect(a.x + 960f, 540f - a.y, z.x + 960f, 540f - z.y);
            };
            Rect inv = to(si), bag = to(sb);
            float left = Mathf.Max(inv.xMax, bag.xMax) + gap, top = Mathf.Max(12f, inv.yMin), bottom = Mathf.Min(1076f, bag.yMax);
            if (edge - left < minW)
            {
                left = Mathf.Min(inv.xMax + gap, edge - minW);
                bottom = bag.yMin - gap;
                top = Mathf.Max(12f, Mathf.Min(top, bottom - 520f));
            }
            return new Rect(Mathf.Round(left), Mathf.Round(top), Mathf.Round(Mathf.Min(maxW, edge - left)), Mathf.Round(bottom - top));
        }


        private static float PackBlock(RectTransform win, float x, float y, float w, string title, System.Func<float, float, float, float> inside)
        {
            const float pad = 10f;
            UnityEngine.UI.Image bg = Ui.Box(win, x, y, w, Ui.SecHeadH, Ui.SecBg);
            Ui.Box(win, x, y, w, Ui.SecHeadH, Ui.SecHead);
            Ui.Text(win, x + pad, y, w - 2f * pad, Ui.SecHeadH, 16f, TMPro.TextAlignmentOptions.Center, Ui.White, title).enableWordWrapping = false;
            float bottom = inside(x + pad, y + Ui.SecHeadH + pad, w - 2f * pad) + pad;
            bg.rectTransform.sizeDelta = new Vector2(w, bottom - y);
            return bottom;
        }


        private static int _packMissPage;


        internal static List<string> DevPackMissing;
        internal static void DevPackNote(string note) { _trip.PresetNote = note; }

        private static RectTransform _packWin;

        private static void DrawPackBar(RectTransform design, System.Action<RectTransform> made)
        {
            LocationCard card = _packCard;
            if (card == null) return;
            Rect at = PackColumn(design);
            List<string> missing = GameBridge.MissingKit(NeedsOn(card), BringOf(card));
            if (DevPackMissing != null) missing.AddRange(DevPackMissing);

            float bottom = at.yMax, maxH = bottom - Mathf.Min(at.y, 12f), need;
            RectTransform win = DrawPackColumn(design, card, missing, at.x, bottom - maxH, at.width, maxH, out need);
            float h = Mathf.Clamp(need, at.height, maxH);
            if (h < maxH - 0.5f)
            {
                win.gameObject.SetActive(false);
                Object.Destroy(win.gameObject);
                win = DrawPackColumn(design, card, missing, at.x, bottom - h, at.width, h, out need);
            }
            _packWin = win;
            made(win);
        }


        private static RectTransform DrawPackColumn(RectTransform design, LocationCard card, List<string> missing,
            float left, float top, float w, float h, out float need)
        {
            const float pad = 12f, gap = 12f, inGap = 6f, btnH = 34f, goH = 46f, blockPad = 10f;
            RectTransform win = Ui.Window(design, "packbar", left, top, w, h, card.Name);
            float x0 = pad, inner = w - 2f * pad, y = Ui.WinTop + 2f;

            float go = h - pad - goH, back = go - inGap - btnH, limit = back - gap;
            GameItem box = GearCase.InStore();
            if (box != null)
                y = PackBlock(win, x0, y, inner, Loc.T("nightrun.gearcase.name"), (ix, iy, iw) =>
                {
                    int now = GearCase.Page(box), pages = GearCase.PageCount(box);

                    float one = Mathf.Floor((iw - inGap) / 2f);
                    for (int k = 0; k < pages; k++)
                    {
                        int n = k;
                        string name = GearCase.PageName(box, k);
                        string label = k == now ? Loc.T("nightrun.gearcase.page_on", name) : name;
                        Ui.Button(win, ix + (k % 2) * (one + inGap), iy + (k / 2) * (btnH + inGap), one, btnH, label, 15f, () =>
                            ModHelper.Delay(NightRunMod.Id, 0.05f, () => ProbeLog.Try("装备箱：换页", () => PickCasePage(n))));
                    }
                    int rows = (pages + 1) / 2;
                    float end = iy + rows * btnH + (rows - 1) * inGap;
                    if (_caseNote != "") end = Ui.Note(win, ix, end + inGap, iw, _caseNote, Ui.Warn);
                    return end;
                }) + gap;
            float cut = 0f;
            List<GameBridge.PresetEntry> want = GameBridge.DecodeEntries(ReadPreset());
            if (want.Count > 0)
                y = PackBlock(win, x0, y, inner, Loc.T("nightrun.run.preset_label"), (ix, iy, iw) =>
                {
                    int total = want.Count, lack = GameBridge.StillNeeded(want).Count;
                    float end = Ui.Note(win, ix, iy, iw, lack == 0 ? Loc.TN("nightrun.run.preset_all", total, total) : Loc.TN("nightrun.run.preset_lack", total, total, lack), lack == 0 ? Ui.Good : Ui.White);
                    if (lack > 0)
                    {
                        end += inGap;
                        Ui.Button(win, ix, end, iw, btnH, Loc.T("nightrun.run.preset_pull"), 15f, () =>
                            ModHelper.Delay(NightRunMod.Id, 0.05f, () => { PullPreset(); StoreShelf.RedrawBar(); }));
                        end += btnH;
                    }
                    if (_trip.PresetNote != "")
                    {
                        float full = Ui.NoteH(_trip.PresetNote, iw), room = limit - blockPad - end - inGap;
                        if (full <= room) end = Ui.Note(win, ix, end + inGap, iw, _trip.PresetNote, Ui.Warn);
                        else if (room >= 20f)
                        {
                            TMPro.TextMeshProUGUI t = Ui.Text(win, ix, end + inGap, iw, room, 14f, TMPro.TextAlignmentOptions.TopLeft, Ui.Warn, _trip.PresetNote);
                            t.enableWordWrapping = true;
                            t.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                            end += inGap + room;
                            cut = full - room;
                        }
                        else cut = full + inGap;
                    }
                    return end;
                }) + gap;
            float content = y - gap;
            if (missing.Count > 0)
            {
                var hs = new float[missing.Count];
                float rows = -Ui.RowGap;
                for (int i = 0; i < hs.Length; i++)
                {
                    RectTransform m = Ui.Rect(win, "measure", 0f, 0f, 1f, 1f);
                    hs[i] = Ui.Row(m, 0f, 0f, inner - 2f * blockPad, i, missing[i], "");
                    m.gameObject.SetActive(false);
                    Object.Destroy(m.gameObject);
                    rows += hs[i];
                }
                float frame = Ui.SecHeadH + 2f * blockPad;
                content = y + frame + rows;

                var starts = new List<int> { 0 };
                float room = limit - y - frame, cap = room;
                if (rows > room)
                {
                    cap = room - Ui.RowH;
                    float used = -Ui.RowGap;
                    for (int i = 0; i < hs.Length; i++)
                    {
                        if (used + hs[i] > cap && i > starts[starts.Count - 1]) { starts.Add(i); used = -Ui.RowGap; }
                        used += hs[i];
                    }
                }
                if (cap >= hs[0] - Ui.RowGap)
                    PackBlock(win, x0, y, inner, Loc.T("nightrun.board.missing_title"), (ix, iy, iw) =>
                    {
                        int pages = starts.Count, now = _packMissPage % pages;
                        int to = now + 1 < pages ? starts[now + 1] : missing.Count;
                        float end = iy;
                        for (int i = starts[now]; i < to; i++) end = Ui.Row(win, ix, end, iw, i, missing[i], "");
                        if (pages <= 1) return end - Ui.RowGap;

                        string label = Loc.T("nightrun.route.care_page", now + 1, pages);
                        float bw = Mathf.Max(96f, Ui.TextW(label, 14f) + 24f), bh = Ui.RowH - 4f;
                        Ui.Button(win, ix + iw - bw, iy + cap + 4f, bw, bh, label, 14f, () =>
                            ModHelper.Delay(NightRunMod.Id, 0.05f, () => { _packMissPage = (now + 1) % pages; StoreShelf.RedrawBar(); }));
                        return iy + cap + Ui.RowH;
                    });
            }
            need = content + cut + gap + btnH + inGap + goH + pad;
            Ui.Button(win, x0, back, inner, btnH, Loc.T("nightrun.pack.back"), 15f, () =>
                ModHelper.Delay(NightRunMod.Id, 0.05f, () => CloseShelf("整备点了返回", true)));
            Ui.Button(win, x0, go, inner, goH, Loc.T("nightrun.board.go"), 18f, () =>
                ModHelper.Delay(NightRunMod.Id, 0.05f, () => ProbeLog.Try("整备：出发", DepartFromPack)));
            return win;
        }




        internal static string DevPackOverflow()
        {
            RectTransform win = _packWin;
            if (win == null) return "整备那一列没画";
            float h = win.sizeDelta.y, top = -win.anchoredPosition.y;
            float back = h - 12f - 46f - 6f - 34f;
            var bad = new List<string>();
            if (top < 0f || top + h > 1080f) bad.Add("列出了屏幕 " + top + "–" + (top + h));
            foreach (RectTransform c in win)
            {
                if (!c.gameObject.activeSelf) continue;
                float y0 = -c.anchoredPosition.y, y1 = y0 + c.sizeDelta.y;
                if (y1 > h + 0.5f) bad.Add(c.name + " 出列 " + y1.ToString("0") + "/" + h.ToString("0"));
                else if (y0 < back - 0.5f && y1 > back + 0.5f && y1 - y0 < h - 4f) bad.Add(c.name + " 压返回 " + y0.ToString("0") + "–" + y1.ToString("0"));
            }
            return string.Join("；", bad.ToArray());
        }


        internal static void DevPackBack() { CloseShelf("整备点了返回", true); }
        internal static bool DevPackGo() { DepartFromPack(); return _route != null; }


        internal static bool DevOpenPack()
        {
            LocationCard card = TargetBoard.Selected;
            if (card == null) return false;
            OpenPack(card, TargetBoard.ReadAlert(card, Cfg));
            return StoreShelf.IsOpen;
        }
    }
}
