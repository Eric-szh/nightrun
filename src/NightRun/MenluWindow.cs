using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{





    internal static class MenluWindow
    {
        private static GameObject _holder;
        private static RectTransform _win;
        private static GameItem _item;
        private static bool _used;

        private const int SortOrder = 29000;
        private const float Pad = Ui.WinPad, Gap = 4f;
        private const float NameW = 200f, CellW = 76f, CellH = 36f, HeadH = 28f, BtnH = 36f;
        private static readonly float WinW = 2f * Pad + NameW + Schedule.Nights * (CellW + Gap);

        public static bool IsOpen { get { return _holder != null; } }


        internal static readonly List<string> DevTexts = new List<string>();

        public static void Open(GameItem item)
        {
            Close();
            _item = item;
            _used = false;
            Draw();
            if (_holder != null) ProbeLog.Line("[门路] 打开排班窗口");
        }

        public static void Close()
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _win = null;
            _item = null;
        }

        private static void Draw()
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            DevTexts.Clear();
            RectTransform design = Ui.Layer("nightrun_menlu", out _holder);
            if (design == null) return;

            var cv = _holder.AddComponent<Canvas>();
            cv.overrideSorting = true;
            cv.sortingOrder = SortOrder;
            _holder.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            _holder.AddComponent<MenluClickEater>();
            Ui.Box(design, -2000f, -2000f, 5920f, 5080f, new Color(0f, 0f, 0f, 0.45f), true);

            var cards = new List<LocationCard>();
            foreach (LocationCard c in TargetBoard.Cards) if (c.Open) cards.Add(c);
            float winH = Ui.WinTop + HeadH + cards.Count * (CellH + Gap) + 8f + BtnH + Pad;
            _win = Ui.Window(design, "menlu", Mathf.Round((1920f - WinW) / 2f), Mathf.Round((1080f - winH) / 2f), WinW, winH, Loc.T("nightrun.menlu.title"));

            float x0 = Pad + NameW + Gap, y = Ui.WinTop;
            for (int i = 0; i < Schedule.Nights; i++)
                Text(x0 + i * (CellW + Gap), y, CellW, HeadH, TextAlignmentOptions.Center, Ui.Dim, TargetBoard.NightName(i));
            y += HeadH;

            bool went = MenluItem.WentTonight;
            foreach (LocationCard card in cards)
            {
                bool[] open = TargetBoard.Nights(card);
                Ui.Box(_win, Pad, y, NameW, CellH, Ui.SecBg);
                Text(Pad + 10f, y, NameW - 12f, CellH, TextAlignmentOptions.Left, Ui.White, card.Name);
                var said = new List<string>();
                for (int i = 0; i < open.Length; i++)
                {
                    float x = x0 + i * (CellW + Gap);
                    string label = Loc.T(open[i] ? "nightrun.menlu.open" : "nightrun.menlu.closed");
                    bool usable = !open[i] && !_used && !(went && i == 0);
                    if (usable)
                    {
                        string id = card.Id;
                        int night = i;
                        Button(x, y, CellW, CellH, label, () => Use(id, night));
                    }
                    else
                    {
                        Ui.Box(_win, x, y, CellW, CellH, open[i] ? Ui.SecHead : Ui.WinEdge);
                        if (open[i]) Ui.Frame(_win, x, y, CellW, CellH, 2f, Ui.Cyan);
                        Text(x, y, CellW, CellH, TextAlignmentOptions.Center, open[i] ? Ui.White : Ui.Dim, label);
                    }
                    said.Add(label + (usable ? "*" : ""));
                }
                DevTexts.Add(card.Id + "｜" + string.Join(" ", said.ToArray()));
                y += CellH + Gap;
            }
            Button(WinW - Pad - 160f, y + 8f, 160f, BtnH, Loc.T("nightrun.look.close"), Close);
        }

        private static void Text(float x, float y, float w, float h, TextAlignmentOptions align, Color color, string s)
        {
            Ui.Text(_win, x, y, w, h, 14f, align, color, s).enableWordWrapping = false;
        }

        private static void Button(float x, float y, float w, float h, string label, Action onClick)
        {
            Ui.Button(_win, x, y, w, h, label, 14f, () =>
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("排班窗口按钮 " + label, onClick); ProbeLog.Flush(); }));
        }


        internal static bool Use(string siteId, int night)
        {
            if (_holder == null || _used || _item == null || (night == 0 && MenluItem.WentTonight)) return false;
            if (!TargetBoard.OpenNight(siteId, night)) return false;
            _used = true;
            _item.Destroy();
            _item = null;
            ProbeLog.Line("[门路] 用掉一件：" + siteId + " 第 " + night + " 晚（0 是今晚）改成开");
            Draw();
            return true;
        }
    }





    internal sealed class MenluClickEater : MonoBehaviour
    {
        private void Update()
        {
            ItemMouseDoubleClickHandler d = ItemMouseDoubleClickHandler.current;
            if (d != null && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))) d.ConsumePress();
        }
    }
}
