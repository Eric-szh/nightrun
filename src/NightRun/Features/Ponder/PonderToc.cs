using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{




    internal sealed partial class PonderView
    {
        private const float Cell = 56f, Gap = 13f;
        private const int Across = 12;


        private readonly List<Action> _trail = new List<Action>();
        private RectTransform _side, _tip;

        private void Back()
        {
            if (_trail.Count == 0) { Fold(); return; }
            Action to = _trail[_trail.Count - 1];
            _trail.RemoveAt(_trail.Count - 1);
            to();
        }

        private void Fold()
        {
            if (_toc == null) return;
            HideTip();
            Destroy(_toc.gameObject);
            _toc = null;
            _side.gameObject.SetActive(true);
            _run = _ranBefore;
        }


        private void Jump(PonderDef d)
        {
            if (d.Id == _list[_at].Id) { Fold(); Side(); return; }
            if (_list.FindIndex(x => x.Id == d.Id) < 0) _list = new List<PonderDef>(Ponders.All);
            Go(_list.FindIndex(x => x.Id == d.Id));
        }

        private void OpenIndex()
        {
            PonderDef from = _list[_at];
            _trail.Add(() => Jump(from));
            Index();
        }


        private void Page(Sprite icon, string title)
        {
            if (_toc == null) { _ranBefore = _run; _run = false; }
            else Destroy(_toc.gameObject);
            HideTip();
            _side.gameObject.SetActive(false);
            _toc = Ui.Rect(_root, "contents", 0f, 0f, PonderPaint.W, PonderPaint.H);
            Ui.Box(_toc, 0f, 0f, PonderPaint.W, PonderPaint.H, Color.black, true);
            Ui.Box(_toc, 40f, 36f, 64f, 64f, Ui.Panel);
            Ui.Frame(_toc, 40f, 36f, 64f, 64f, 2f, Ui.Cyan);
            Picture(_toc, 40f, 36f, 64f, icon);
            Ui.Text(_toc, 118f, 38f, 400f, 26f, 16f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.ponder.word"));
            Ui.Text(_toc, 118f, 62f, 420f, 36f, 23f, TextAlignmentOptions.Left, Ui.Ink, title);
            if (_trail.Count > 0) Ui.Button(_toc, 40f, 660f, 84f, 38f, Loc.T("nightrun.ponder.back"), 17f, Back);
            Ui.Button(_toc, 598f, 660f, 84f, 38f, Loc.T("nightrun.ponder.close"), 17f, Shut);
        }

        private void Index()
        {
            Page(Art.Get("nr_icon_question"), Loc.T("nightrun.ponder.toc"));
            List<Handbook.PonderSection> sections = Handbook.PonderSections(false);
            var chapters = new List<string>();
            foreach (Handbook.PonderSection s in sections) if (!chapters.Contains(s.Chapter)) chapters.Add(s.Chapter);
            float step = Mathf.Min(104f, 530f / chapters.Count), cell = Mathf.Min(Cell, step - 34f);
            for (int r = 0; r < chapters.Count; r++)
            {
                float y = 116f + r * step, w = Ui.TextW(chapters[r], 16f) + 24f;
                Ui.Box(_toc, 373f, y + 11f, 534f, 1f, Ui.CyanDim);
                Ui.Box(_toc, 640f - w / 2f, y, w, 24f, Color.black);
                Ui.Text(_toc, 640f - w / 2f, y, w, 24f, 16f, TextAlignmentOptions.Center, Ui.Dim, chapters[r]);
                List<Handbook.PonderSection> row = sections.FindAll(s => s.Chapter == chapters[r]);
                for (int i = 0; i < row.Count; i++)
                {
                    Handbook.PonderSection s = row[i];
                    Tile(_toc, RowX(row.Count, i), y + 29f, cell, Icon(s.Icon), false, s.Name, s.About, () => { _trail.Add(Index); Category(s.Key); });
                }
            }
        }

        private void Category(string key)
        {
            Handbook.PonderSection s = Handbook.PonderSections(false).Find(x => x.Key == key);
            Page(Icon(s.Icon), s.Name);
            Ui.Text(_toc, 440f, 186f, 400f, 26f, 16f, TextAlignmentOptions.Center, Ui.Dim, Loc.T("nightrun.ponder.entries"));
            float y = 226f;
            for (int i = 0; i < s.Of.Count; i++)
            {
                PonderDef d = s.Of[i];
                int row = i / Across, inRow = Mathf.Min(Across, s.Of.Count - row * Across);
                y = 226f + row * (Cell + Gap);
                Tile(_toc, RowX(inRow, i % Across), y, Cell, Icon(d), false, Loc.T(d.Title), null, () => { _trail.Add(() => Category(key)); Jump(d); });
            }
            if (s.About == null) return;
            Ui.Box(_toc, 400f, y + 120f, 480f, 54f, Ui.Panel);
            Ui.Text(_toc, 410f, y + 120f, 460f, 54f, 17f, TextAlignmentOptions.Center, Ui.Ink, s.About);
        }


        private void Side()
        {
            HideTip();
            if (_side != null) Destroy(_side.gameObject);
            _side = Ui.Rect(_root, "side", 0f, 0f, PonderPaint.W, PonderPaint.H);
            PonderDef d = _list[_at];
            int n = 0;
            foreach (Handbook.PonderSection s in Handbook.PonderSections(false))
            {
                if (!s.Of.Contains(d)) continue;
                string key = s.Key;
                Tile(_side, 40f, 133f + n++ * (Cell + Gap), Cell, Icon(s.Icon), false, s.Name, null, () => { _trail.Add(() => Jump(d)); Category(key); });
            }
            if (_trail.Count > 0) Ui.Button(_side, 40f, 636f, 84f, 38f, Loc.T("nightrun.ponder.back"), 17f, Back);
        }

        private static float RowX(int count, int i) { return 640f - (count * (Cell + Gap) - Gap) / 2f + i * (Cell + Gap); }

        private static void Picture(Transform parent, float x, float y, float size, Sprite pic)
        {
            float fit = Mathf.Min((size - 10f) / pic.rect.width, (size - 10f) / pic.rect.height), w = pic.rect.width * fit, h = pic.rect.height * fit;
            Ui.Box(parent, x + (size - w) / 2f, y + (size - h) / 2f, w, h, Color.white).sprite = pic;
        }


        private void Tile(RectTransform parent, float x, float y, float size, Sprite pic, bool on, string name, string about, Action click)
        {
            UiButton b = Ui.Button(parent, x, y, size, size, "", 17f, click);
            b.DevName = "思索·" + name;
            b.Set(null, true, on);
            Picture(b.transform, 0f, 0f, size, pic);
            b.OnHover = over =>
            {
                HideTip();
                if (!over) return;
                float w = Mathf.Max(Ui.TextW(name, 18f), about == null ? 0f : Ui.TextW(about, 15f)) + 24f, h = about == null ? 32f : 56f;
                _tip = Ui.Rect(parent, "tip", Mathf.Min(x + size * 0.7f, PonderPaint.W - w - 8f), y + size * 0.8f, w, h);
                Ui.Box(_tip, 0f, 0f, w, h, Ui.PanelDark);
                Ui.Frame(_tip, 0f, 0f, w, h, 1f, Ui.Cyan);
                Ui.Text(_tip, 12f, 3f, w - 20f, 26f, 18f, TextAlignmentOptions.Left, Ui.Ink, name);
                if (about != null) Ui.Text(_tip, 12f, 29f, w - 20f, 22f, 15f, TextAlignmentOptions.Left, Ui.Dim, about);
            };
        }

        private void HideTip()
        {
            if (_tip == null) return;
            Destroy(_tip.gameObject);
            _tip = null;
        }
    }
}
