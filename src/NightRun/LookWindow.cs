using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NightRun.Rules;

namespace NightRun
{












    internal static class LookWindow
    {
        private static GameObject _holder;
        private static Action _onClosed;
        private static int _page;
        private static bool _marking, _copied;
        private static string _texFor;
        private static Texture2D _srcTex;
        private static RectTransform _win, _cropLayer;
        private static float _k = 1f;

        private static float _imgX, _imgY, _imgS;
        private static int _srcW, _srcH;
        private static UploadSet _set;
        private static string _file;

        private const float Pad = Ui.WinPad, Gap = 8f;
        private const float WinW = 1100f, LeftW = 734f, RightW = WinW - Pad * 2f - Gap - LeftW;
        private const float ModeY = Ui.WinTop, ModeH = 34f;
        private const float SecY = ModeY + ModeH + Gap, SecH = 504f;
        private const float BtnY = SecY + SecH + Gap, BtnH = 36f;
        private const float WinH = BtnY + BtnH + Pad;
        private const float ListW = 220f, CropX = Pad + 8f + ListW + 12f, CropW = Pad + LeftW - 8f - CropX, CropH = 360f;
        private const int PageSize = 9;

        public static bool IsOpen { get { return _holder != null; } }


        internal static readonly List<string> DevTexts = new List<string>();

        public static bool Open(Action onClosed)
        {
            Close(false);
            _onClosed = onClosed;
            _page = 0;
            _marking = false;
            _copied = false;
            Looks.ClearUploadCache();
            Draw();
            if (_holder == null) { _onClosed = null; return false; }
            ProbeLog.Line("[外观] 打开外观窗口：现在 " + Looks.Current.ToJson() + "；部件" + (Looks.KitReady ? "齐了" : "不齐（" + Looks.Kit.Missing + "）"));
            return true;
        }


        public static void Close(bool notify)
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _win = null; _cropLayer = null;
            if (_srcTex != null) UnityEngine.Object.Destroy(_srcTex);
            _srcTex = null; _texFor = null;
            Action done = _onClosed;
            _onClosed = null;
            if (notify && done != null) ProbeLog.Try("外观窗口关上之后", done);
        }


        internal static RectTransform DevWin { get { return _holder != null ? _win : null; } }


        internal static void Follow()
        {
            if (_holder == null || _win == null) return;
            float wx, wy;
            TargetBoard.PlaceAbove((RectTransform)_win.parent, WinW, WinH, out wx, out wy, out _k);
            TargetBoard.Move(_win, wx, wy, _k);
        }


        private static void Redraw()
        {
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => { if (_holder != null) ProbeLog.Try("重画外观窗口", Draw); });
        }

        private static void Draw()
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            DevTexts.Clear();
            RectTransform design = Ui.Layer("nightrun_look", out _holder);
            if (design == null) return;
            float wx, wy;
            TargetBoard.PlaceAbove(design, WinW, WinH, out wx, out wy, out _k);
            _win = Ui.Window(design, "look", wx, wy, WinW, WinH, Loc.T("nightrun.look.title"));
            _win.localScale = new Vector3(_k, _k, 1f);

            LookChoice c = Looks.Current;
            bool made = c.Mode != Looks.ModeUpload;
            bool kit = Looks.KitReady;
            Button(Pad, ModeY, 150f, ModeH, Loc.T("nightrun.look.mode_made"), made, kit, () =>
            {
                if (!Looks.KitReady) return;
                LookChoice n = Looks.Current.Clone(); n.Mode = Looks.ModeMade; Looks.Save(n); Redraw();
            });
            Button(Pad + 158f, ModeY, 150f, ModeH, Loc.T("nightrun.look.mode_upload"), !made, true, () =>
            {
                LookChoice n = Looks.Current.Clone(); n.Mode = Looks.ModeUpload; Looks.Save(n); Redraw();
            });

            float lx = Pad, rx = Pad + LeftW + Gap;
            if (made) ProbeLog.Try("外观窗口：定制", () => DrawMade(lx, c));
            else ProbeLog.Try("外观窗口：图片", () => DrawUpload(lx, c));
            ProbeLog.Try("外观窗口：预览", () => DrawPreview(rx));
            Button(WinW - Pad - 200f, BtnY, 200f, BtnH, Loc.T("nightrun.look.close"), false, true, () => Close(true));
        }

        private static UiButton Button(float x, float y, float w, float h, string label, bool primary, bool usable, Action onClick)
        {
            UiButton b = Ui.Button(_win, x, y, w, h, label, 15f, () =>
            {
                if (onClick == null) return;
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("外观窗口按钮 " + label, onClick); ProbeLog.Flush(); });
            });
            b.Usable = usable;
            b.Primary = primary && usable;
            b.Apply();
            DevTexts.Add("按钮 " + label + (usable ? "" : "（暗）") + (primary ? "（选中）" : ""));
            return b;
        }

        private static void Note(float x, float y, float w, string text, Color color)
        {
            Ui.Note(_win, x, y, w, text, color);
            DevTexts.Add("字 " + text);
        }



        private static void DrawMade(float x, LookChoice c)
        {
            float y = Ui.Section(_win, x, SecY, LeftW, SecH, Loc.T("nightrun.look.mode_made"));
            float ix = x + 8f, iw = LeftW - 16f;
            LookKit k = Looks.Kit;
            if (k.Missing != null)
            {
                Note(ix, y, iw, Loc.T("nightrun.look.kit_missing", k.Missing), Ui.Dim);
                return;
            }
            bool woman = c.Body == "f";
            List<LookDef> all = new FigureBook().Looks, hairs = Looks.Defs(all, true, woman), outfits = Looks.Defs(all, false, woman);
            int hair = Mathf.Max(0, hairs.IndexOf(Looks.PickDef(all, true, woman, c.Hair))), outfit = Mathf.Max(0, outfits.IndexOf(Looks.PickDef(all, false, woman, c.Outfit)));
            y = PickRow(ix, y, iw, 0, Loc.T("nightrun.look.row_body"), Loc.T(woman ? "nightrun.look.body_f" : "nightrun.look.body_m"), woman ? 1 : 0, 2, (n, i) => n.Body = i == 1 ? "f" : "m");
            y = PickRow(ix, y, iw, 1, Loc.T("nightrun.look.row_skin"), null, c.Skin, k.Board.Skin.Count, (n, i) => n.Skin = i);
            y = PickRow(ix, y, iw, 2, Loc.T("nightrun.look.row_hair"), null, hair, hairs.Count, (n, i) => n.Hair = hairs[i].Id);
            y = PickRow(ix, y, iw, 3, Loc.T("nightrun.look.row_hair_color"), null, c.HairColor, k.Board.Hair.Count, (n, i) => n.HairColor = i);
            y = PickRow(ix, y, iw, 4, Loc.T("nightrun.look.row_outfit"), null, outfit, outfits.Count, (n, i) => n.Outfit = outfits[i].Id);
            y = PickRow(ix, y, iw, 5, Loc.T("nightrun.look.row_shirt"), null, c.Shirt, k.Board.Cloth.Count, (n, i) => n.Shirt = i);
            y = PickRow(ix, y, iw, 6, Loc.T("nightrun.look.row_pants"), null, c.Pants, k.Board.Cloth.Count, (n, i) => n.Pants = i);
            y += 8f;
            Button(ix, y, 220f, 34f, Loc.T("nightrun.look.reset"), false, true, () =>
            {
                var n = new LookChoice { Mode = Looks.ModeMade, Upload = Looks.Current.Upload };
                Looks.Save(n);
                Redraw();
            });
        }


        private static float PickRow(float x, float y, float w, int row, string name, string value, int now, int count, Action<LookChoice, int> set)
        {
            Ui.RowBg(_win, x, y, w, row);
            TextMeshProUGUI t = Ui.Text(_win, x + 10f, y, 240f, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Left, Ui.White, name);
            t.enableWordWrapping = false;
            int cur = count <= 0 ? 0 : Mathf.Clamp(now, 0, count - 1);
            string shown = value ?? Loc.T("nightrun.look.pick_value", cur + 1, Mathf.Max(1, count));
            const float bw = 40f, vw = 150f;
            float bx = x + w - 4f - bw - vw - bw;
            Button(bx, y + 2f, bw, Ui.RowH - 4f, "<", false, count > 1, () => Step(set, cur, count, -1));
            TextMeshProUGUI v = Ui.Text(_win, bx + bw, y, vw, Ui.RowH, Ui.RowSize, TextAlignmentOptions.Center, Ui.White, shown);
            v.enableWordWrapping = false;
            Button(bx + bw + vw, y + 2f, bw, Ui.RowH - 4f, ">", false, count > 1, () => Step(set, cur, count, 1));
            DevTexts.Add("行 " + name + "｜" + shown);
            return y + Ui.RowH + Ui.RowGap;
        }

        private static void Step(Action<LookChoice, int> set, int cur, int count, int d)
        {
            if (count <= 1) return;
            LookChoice n = Looks.Current.Clone();
            n.Mode = Looks.ModeMade;
            set(n, ((cur + d) % count + count) % count);
            Looks.Save(n);
            Redraw();
        }



        private static void DrawUpload(float x, LookChoice c)
        {
            float y = Ui.Section(_win, x, SecY, LeftW, SecH, Loc.T("nightrun.look.mode_upload"));
            float ix = x + 8f, iw = LeftW - 16f;
            string path = Looks.TokenFolderPath();
            const float copyW = 110f;
            float noteBottom = Ui.Note(_win, ix, y + 2f, iw - copyW - 8f, Loc.T("nightrun.look.folder", path), Ui.White);
            DevTexts.Add("路径 " + path);
            Button(ix + iw - copyW, y, copyW, 32f, _copied ? Loc.T("nightrun.look.copied") : Loc.T("nightrun.look.copy"), false, true, () =>
            {
                GUIUtility.systemCopyBuffer = path;
                _copied = true;
                ProbeLog.Line("[外观] 复制了路径 " + path);
                Redraw();
            });
            _copied = false;
            y = Mathf.Max(noteBottom, y + 32f) + 10f;


            List<string> files = Looks.UploadFiles();
            float listTop = y;
            if (files.Count == 0) Note(ix, y, ListW, Loc.T("nightrun.look.no_files"), Ui.Dim);
            int pages = Mathf.Max(1, (files.Count + PageSize - 1) / PageSize);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            for (int i = _page * PageSize; i < files.Count && i < (_page + 1) * PageSize; i++)
            {
                string f = files[i];
                bool on = f == c.Upload;
                Button(ix, y, ListW, 32f, Short(f), on, true, () =>
                {
                    LookChoice n = Looks.Current.Clone(); n.Mode = Looks.ModeUpload; n.Upload = f; Looks.Save(n);
                    _marking = false;
                    Redraw();
                });
                y += 32f + Ui.RowGap;
            }
            if (pages > 1)
            {
                float py = listTop + PageSize * (32f + Ui.RowGap);
                Button(ix, py, 40f, 32f, "<", false, _page > 0, () => { _page--; Redraw(); });
                Ui.Text(_win, ix + 40f, py, ListW - 80f, 32f, 15f, TextAlignmentOptions.Center, Ui.White, Loc.T("nightrun.look.pick_value", _page + 1, pages)).enableWordWrapping = false;
                Button(ix + ListW - 40f, py, 40f, 32f, ">", false, _page < pages - 1, () => { _page++; Redraw(); });
            }


            float cy = listTop;
            Ui.Box(_win, CropX, cy, CropW, CropH, Ui.PanelDark);
            _file = files.Contains(c.Upload) ? c.Upload : null;
            Pix src = _file != null ? Looks.Source(_file) : null;
            _set = src != null ? Looks.SetOf(_file).Clone() : null;
            if (_file != null && src == null) Note(CropX + 8f, cy + 8f, CropW - 16f, Loc.T("nightrun.look.unreadable"), Ui.Bad);
            if (src != null)
            {
                if (_texFor != _file || _srcTex == null)
                {
                    if (_srcTex != null) UnityEngine.Object.Destroy(_srcTex);
                    _srcTex = src.ToTexture(true);
                    _texFor = _file;
                }
                _srcW = src.W; _srcH = src.H;
                _imgS = Mathf.Min(CropW / src.W, CropH / src.H);
                float dw = src.W * _imgS, dh = src.H * _imgS;
                _imgX = CropX + (CropW - dw) / 2f; _imgY = cy + (CropH - dh) / 2f;
                RawImage img = Ui.Rect(_win, "source", _imgX, _imgY, dw, dh).gameObject.AddComponent<RawImage>();
                img.texture = _srcTex;
                img.raycastTarget = false;
                Image hit = Ui.Box(_win, CropX, cy, CropW, CropH, new Color(1f, 1f, 1f, 0f), true);
                hit.gameObject.AddComponent<CropPad>();
                _cropLayer = Ui.Rect(_win, "crop", 0f, 0f, WinW, WinH);
                DrawCrop();
            }


            float by = cy + CropH + 8f, bx = CropX;
            bool has = _set != null;
            Button(bx, by, 104f, 32f, Loc.T("nightrun.look.mark_hands"), _marking, has, () => { _marking = !_marking; Redraw(); });
            bx += 104f + 6f;
            Button(bx, by, 104f, 32f, Loc.T("nightrun.look.clear_hands"), false, has && _set.Hands.Count > 0, () =>
            {
                if (_set == null) return;
                _set.Hands.Clear(); Looks.SaveSet(_file, _set); Redraw();
            });
            bx += 104f + 6f;
            Button(bx, by, 104f, 32f, Loc.T("nightrun.look.remove_bg"), has && _set.RemoveBg, has, () =>
            {
                if (_set == null) return;
                _set.RemoveBg = !_set.RemoveBg; Looks.SaveSet(_file, _set); Redraw();
            });
            bx += 104f + 6f;
            bool tolOn = has && _set.RemoveBg;
            Button(bx, by, 34f, 32f, "-", false, tolOn && _set.Tol > Looks.TolMin, () => Tol(-Looks.TolStep));
            Ui.Text(_win, bx + 34f, by, CropX + CropW - bx - 68f, 32f, 15f, TextAlignmentOptions.Center, tolOn ? Ui.White : Ui.Dim,
                Loc.T("nightrun.look.tol", has ? _set.Tol : Looks.TolDefault)).enableWordWrapping = false;
            Button(CropX + CropW - 34f, by, 34f, 32f, "+", false, tolOn && _set.Tol < Looks.TolMax, () => Tol(Looks.TolStep));
        }

        private static string Short(string f)
        {
            return f.Length <= 22 ? f : f.Substring(0, 10) + "…" + f.Substring(f.Length - 10);
        }

        private static void Tol(int d)
        {
            if (_set == null) return;
            _set.Tol = Mathf.Clamp(_set.Tol + d, Looks.TolMin, Looks.TolMax);
            Looks.SaveSet(_file, _set);
            Redraw();
        }


        private static void DrawCrop()
        {
            if (_cropLayer == null || _set == null) return;
            for (int i = _cropLayer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_cropLayer.GetChild(i).gameObject);
            float x, y, w, h;
            _set.PixelRect(_srcW, _srcH, out x, out y, out w, out h);
            float fx = _imgX + x * _imgS, fy = _imgY + y * _imgS, fw = w * _imgS, fh = h * _imgS;

            Color shade = new Color(0f, 0f, 0f, 0.45f);
            float ix = _imgX, iy = _imgY, iw = _srcW * _imgS, ih = _srcH * _imgS;
            Ui.Box(_cropLayer, ix, iy, iw, fy - iy, shade);
            Ui.Box(_cropLayer, ix, fy + fh, iw, iy + ih - fy - fh, shade);
            Ui.Box(_cropLayer, ix, fy, fx - ix, fh, shade);
            Ui.Box(_cropLayer, fx + fw, fy, ix + iw - fx - fw, fh, shade);
            Ui.Frame(_cropLayer, fx, fy, fw, fh, 2f, Ui.Cyan);
            Ui.Box(_cropLayer, fx + fw - HandleSize, fy + fh - HandleSize, HandleSize, HandleSize, Ui.Cyan);
            for (int i = 0; i < _set.Hands.Count; i++)
            {
                Vector2 p = _set.Hands[i];
                float hx = fx + p.x * fw, hy = fy + p.y * fh;
                Color col = i == 0 ? Ui.Warn : Ui.Accent;
                Ui.Box(_cropLayer, hx - 6f, hy - 1.5f, 12f, 3f, col);
                Ui.Box(_cropLayer, hx - 1.5f, hy - 6f, 3f, 12f, col);
            }
        }

        private const float HandleSize = 14f;


        private static int _drag;
        private static Vector2 _grab;


        internal static void PadDown(Vector2 local)
        {
            if (_set == null) return;
            float sx = (local.x - _imgX) / _imgS, sy = (local.y - _imgY) / _imgS;
            float x, y, w, h;
            _set.PixelRect(_srcW, _srcH, out x, out y, out w, out h);
            if (_marking)
            {
                if (sx < x || sy < y || sx > x + w || sy > y + h) return;
                if (_set.Hands.Count >= 2) _set.Hands.Clear();
                _set.Hands.Add(new Vector2(Mathf.Clamp01((sx - x) / w), Mathf.Clamp01((sy - y) / h)));
                Looks.SaveSet(_file, _set);
                ProbeLog.Line("[外观] " + _file + " 记了第 " + _set.Hands.Count + " 只手");
                _drag = 0;
                Redraw();
                return;
            }
            float fx = _imgX + (x + w) * _imgS, fy = _imgY + (y + h) * _imgS;
            if (local.x >= fx - HandleSize - 6f && local.x <= fx + 6f && local.y >= fy - HandleSize - 6f && local.y <= fy + 6f) { _drag = 2; return; }
            _drag = 1;
            if (sx >= x && sy >= y && sx <= x + w && sy <= y + h) _grab = new Vector2(sx - x, sy - y);
            else _grab = new Vector2(w / 2f, h / 2f);
            PadDrag(local);
        }

        internal static void PadDrag(Vector2 local)
        {
            if (_set == null || _drag == 0) return;
            float sx = (local.x - _imgX) / _imgS, sy = (local.y - _imgY) / _imgS;
            float x, y, w, h;
            _set.PixelRect(_srcW, _srcH, out x, out y, out w, out h);
            if (_drag == 1) _set.SetPixelRect(_srcW, _srcH, sx - _grab.x, sy - _grab.y, w);
            else _set.SetPixelRect(_srcW, _srcH, x, y, Mathf.Max(sx - x, (sy - y) * Looks.Aspect));
            DrawCrop();
        }

        internal static void PadUp()
        {
            if (_set == null || _drag == 0) return;
            _drag = 0;
            Looks.SaveSet(_file, _set);
            Redraw();
        }


        internal static bool ToLocal(PointerEventData e, out Vector2 local)
        {
            local = Vector2.zero;
            Vector2 lp;
            if (_win == null || e == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_win, e.position, e.pressEventCamera, out lp)) return false;
            local = new Vector2(lp.x, -lp.y);
            return true;
        }



        private static void DrawPreview(float x)
        {
            float y = Ui.Section(_win, x, SecY, RightW, SecH, Loc.T("nightrun.look.preview"));
            HeldItem[] hands = RunSession.HandsHeld();
            LookToken t = null;
            FigureLook figure = null;
            ProbeLog.Try("外观窗口拼预览", () =>
            {
                figure = BattleView.HeroFigure(hands, RunSession.HandItem, RunSession.HandLook);
                if (figure == null) t = Looks.TokenFor(hands, RunSession.HandItem, RunSession.HandLook, false);
            });

            const float big = 144f, small = 48f;
            float bigH = big * 1.6f;
            Ui.Box(_win, x + 8f, y, RightW - 16f, bigH, Ui.MapBg);
            float bx = x + (RightW - big) / 2f, byy = y + bigH - big - 8f;

            Action<float, float, float> man = (px, py, cell) => BattleView.ShadedStand(_win, px, py, cell, () =>
            {
                if (figure != null) BattleView.HeroStand(_win, figure, px, py, cell);
                else if (t != null) DrawToken(_win, t, px, py, cell, false, Color.white);
                else DrawFallback(px, py, cell);
            });
            man(bx, byy, big);
            y += bigH + 12f;
            float sx = x + (RightW - small) / 2f;
            Ui.Box(_win, sx - small, y, small * 3f, small + 24f, Ui.MapBg);
            Ui.Box(_win, sx, y + 20f, small, small, Ui.SecHead);
            man(sx, y + 20f, small);
            DevTexts.Add(figure != null ? "预览 会动的" : "预览 " + (t == null ? "nr_player（" + (Looks.Current.Mode == Looks.ModeUpload ? "图片读不出或没选" : "部件不齐") + "）" : (t.Made ? "定制" : "图片") + " " + t.Sprite.rect.width + "×" + t.Sprite.rect.height + "，叠层 " + t.Overlays.Count));
        }


        private static void DrawFallback(float px, float py, float cell)
        {
            Sprite s = Art.Get("nr_player");
            if (s == null) return;
            float w = cell, h = w * s.rect.height / s.rect.width;
            Ui.Box(_win, px, py + cell - h, w, h, Color.white).sprite = s;
        }





        internal static void DrawToken(RectTransform layer, LookToken t, float px, float py, float cell, bool flip, Color col)
        {
            float w = cell * t.WidthCells;
            float h = w * t.Sprite.rect.height / t.Sprite.rect.width;
            float x0 = px + (cell - w) / 2f, y0 = py + cell - h;
            Image img = Ui.Box(layer, x0, y0, w, h, col);
            img.sprite = t.Sprite;
            if (flip)
            {
                RectTransform rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(x0 + w / 2f, -y0);
                rt.localScale = new Vector3(-1f, 1f, 1f);
            }
            foreach (LookOverlay o in t.Overlays) Overlay(layer, o, x0, y0, w, h, cell, flip, col);
        }


        private static void Overlay(RectTransform layer, LookOverlay o, float x0, float y0, float w, float h, float cell, bool flip, Color col)
        {
            if (o == null || o.Sprite == null || o.Sprite.rect.width < 1f) return;
            float ow = o.WidthArt * cell / Looks.W, oh = ow * o.Sprite.rect.height / o.Sprite.rect.width;
            float cx = x0 + (flip ? 1f - o.U : o.U) * w, cy = y0 + o.V * h;
            RectTransform rt = Ui.Rect(layer, o.Gun ? "gun" : "held", 0f, 0f, ow, oh);
            rt.pivot = o.Pivot;
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.localRotation = Quaternion.Euler(0f, 0f, flip ? -o.Angle : o.Angle);
            if (flip) rt.localScale = new Vector3(-1f, 1f, 1f);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = o.Sprite;
            img.color = col;
            img.raycastTarget = false;
        }
    }


    internal class CropPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public void OnInitializePotentialDrag(PointerEventData e) { if (e != null) e.useDragThreshold = false; }

        public void OnPointerDown(PointerEventData e)
        {
            if (BattleView.RealInputBlocked || e.button != PointerEventData.InputButton.Left) return;
            Vector2 p;
            if (LookWindow.ToLocal(e, out p)) ProbeLog.Try("外观裁剪按下", () => LookWindow.PadDown(p));
        }

        public void OnDrag(PointerEventData e)
        {
            if (BattleView.RealInputBlocked || e.button != PointerEventData.InputButton.Left) return;
            Vector2 p;
            if (LookWindow.ToLocal(e, out p)) ProbeLog.Try("外观裁剪拖动", () => LookWindow.PadDrag(p));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (BattleView.RealInputBlocked || e.button != PointerEventData.InputButton.Left) return;
            ProbeLog.Try("外观裁剪松开", LookWindow.PadUp);
        }
    }
}
