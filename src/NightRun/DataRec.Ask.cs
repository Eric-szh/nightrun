using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightRun.Rules;

namespace NightRun
{







    internal static class DataAsk
    {

        internal const string UploadModId = "nightrun.upload";

        internal const ulong UploadWorkshopId = 3848951672;

        internal const string AskedFile = "datarec_asked.txt";
        internal const string OffFile = "datarec_off.txt";

#if !NR_RELEASE

        internal static ulong? DevWorkshopId;

        internal static bool? DevUploadRunning;

        internal static Action<ulong> DevOpenPage;
#endif

        internal static ulong WorkshopId
        {
            get
            {
#if !NR_RELEASE
                if (DevWorkshopId.HasValue) return DevWorkshopId.Value;
#endif
                return UploadWorkshopId;
            }
        }

        private static PaperUI _paper;
        public static bool IsOpen { get { return _paper != null && _paper.IsAlive && _paper.IsVisible; } }
        internal static PaperUI DevPaper { get { return _paper; } }


        private const float PaperW = 314f, PaperH = 402f, Left = 40f, Right = 24f;
        private const float BodyW = PaperW - Left - Right;
        private const float TitleY = 22f, BodyY = 46f, BtnH = 16f, BtnY = PaperH - 44f;

        internal static bool UploadRunning()
        {
#if !NR_RELEASE
            if (DevUploadRunning.HasValue) return DevUploadRunning.Value;
#endif
            bool on = false;
            ProbeLog.Try("数据收集：小 mod 在不在跑", () => on = ModHelper.IsModRunning(UploadModId));
            return on;
        }

        internal static string ReadAsked()
        {
            string s = null;
            ProbeLog.Try("数据收集：读弹过没有", () => s = ModHelper.ReadModDataFileText(NightRunMod.Id, AskedFile));
            return (s ?? "").Trim();
        }

        internal static void WriteAsked(string v)
        {
            ProbeLog.Try("数据收集：记下弹过", () => ModHelper.WriteModDataFileText(NightRunMod.Id, AskedFile, v ?? ""));
        }

        internal static bool TestMachine()
        {
            string off = null;
            ProbeLog.Try("数据收集：看测试开关", () => off = ModHelper.ReadModDataFileText(NightRunMod.Id, OffFile));
            return !string.IsNullOrEmpty(off);
        }


        internal static string WhyNot()
        {
            if (ReadAsked().Length > 0) return "asked";
            if (WorkshopId == 0) return "no_workshop_id";
            if (UploadRunning()) return "upload_running";
            if (TestMachine()) return "test_machine";
            if (NightRunMod.Dev && DevAutoTest.Active && DevInspect.CurrentSuite != "datafile") return "autotest";
            return null;
        }


        internal static void AfterTrip(string why)
        {
            string no = WhyNot();
            if (no != null) { ProbeLog.Line("[数据收集] 不弹（" + no + "，" + why + "）"); return; }
            WaitNotice(why, 0);
        }

        private static void WaitNotice(string why, int tries)
        {
            if (UpdateNotice.IsOpen)
            {
                if (tries == 0) ProbeLog.Line("[数据收集] 更新公告开着，等它关了再弹（" + why + "）");
                if (tries > 3600) return;
                ModHelper.Delay(NightRunMod.Id, 1f, () => ProbeLog.Try("数据收集：等公告关", () => WaitNotice(why, tries + 1)));
                return;
            }
            ModHelper.Delay(NightRunMod.Id, 1.5f, () => ProbeLog.Try("数据收集：弹出", () =>
            {
                if (UpdateNotice.IsOpen) { WaitNotice(why, tries + 1); return; }
                string no = WhyNot();
                if (no != null) { ProbeLog.Line("[数据收集] 到点了不弹（" + no + "）"); return; }
                if (Open(why)) WriteAsked("shown " + UpdateNotice.ModVersion);
            }));
        }




        internal static List<string> Lines()
        {
            var list = new List<string>();
            for (int i = 1; i < 20; i++)
            {
                string key = "nightrun.datarec." + i;
                string s = Loc.T(key);
                if (string.IsNullOrEmpty(s) || s == key) break;
                list.Add(s);
            }
            return list;
        }

        public static bool Open(string why)
        {
            Close();
            if (CustomUIManager.Instance == null || !CustomUIManager.HasLayer(PaperUI.LAYER))
            {
                ProbeLog.Line("!! 数据收集：没有纸面那一层（不在店里的场景），不开");
                return false;
            }
            PaperUI p = PaperUI.Create("nightrun.datarec_ask", "notebook_manual", 0f, 0f, NightRunMod.Id);
            p.SetChrome(true, true, false, false);
            p.AddPage("ask");
            p.AddText(0f, TitleY, PaperW, 18f, Loc.T("nightrun.datarec.title"), "title", "title", "center");
            p.AddFlow(Left, BodyY, BodyW, BtnY - BodyY - 6f, "body", 4f, "left");
            foreach (string line in Lines()) p.AddFlowText("body", line, "body");

            float gap = 10f, w1 = 128f, w2 = 56f;
            float x1 = Left + (BodyW - w1 - w2 - gap) / 2f, x2 = x1 + w1 + gap;
            p.AddButton(x1, BtnY, w1, BtnH, Loc.T("nightrun.datarec.open"), () => Choose("workshop"), "btn_workshop");
            p.AddButton(x2, BtnY, w2, BtnH, Loc.T("nightrun.datarec.close"), () => Choose("close"), "btn_close");
            Box(p, x1, BtnY, w1, BtnH, "box_w");
            Box(p, x2, BtnY, w2, BtnH, "box_c");
            p.Show();
            ProbeLog.Try("数据收集：换上原版的图", () => Skin(p));
            _paper = p;
            ProbeLog.Line("[数据收集] 打开（" + why + "），工坊编号 " + WorkshopId);
            ProbeLog.Flush();
            return p.IsVisible;
        }

        private static void Box(PaperUI p, float x, float y, float w, float h, string id)
        {
            p.AddLine(x, y, x + w, y, 1f, "", "none", id + "_t");
            p.AddLine(x, y + h, x + w, y + h, 1f, "", "none", id + "_b");
            p.AddLine(x, y, x, y + h, 1f, "", "none", id + "_l");
            p.AddLine(x + w, y, x + w, y + h, 1f, "", "none", id + "_r");
        }


        internal static void Choose(string which)
        {
            WriteAsked("shown " + UpdateNotice.ModVersion + " " + which);
            if (which == "workshop")
            {
                ulong id = WorkshopId;
                bool done = false;
#if !NR_RELEASE
                if (DevOpenPage != null) { DevOpenPage(id); done = true; }
#endif
                if (!done && id != 0) ProbeLog.Try("数据收集：打开工坊页", () => ModWorkshop.OpenItemPage(id));
                ProbeLog.Line("[数据收集] 打开工坊页 " + id);
            }
            else ProbeLog.Line("[数据收集] 关闭");
            Close();
            ProbeLog.Flush();
        }

        public static void Close()
        {
            PaperUI p = _paper;
            _paper = null;
            if (p != null && p.IsAlive) ProbeLog.Try("数据收集：关上", p.Close);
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
            Put(p.Root != null ? p.Root.GetComponent<Image>() : null, have, "notebook_manual", missing);
            CustomUIElement close = p.Get("close"), zoom = p.Get("zoom");
            Put(close != null ? close.image : null, have, "paper_buttons_close1", missing);
            Put(zoom != null ? zoom.image : null, have, "paper_buttons_screen_0", missing);
            Nudge(close, -6f, 10f);
            Nudge(zoom, -6f, 10f);
            if (p.Root != null)
                foreach (Button b in p.Root.GetComponentsInChildren<Button>(true))
                {
                    if (b.gameObject.name.IndexOf("btn_", StringComparison.Ordinal) < 0) continue;
                    Image im = b.targetGraphic as Image;
                    if (im != null) im.color = new Color(1f, 1f, 1f, 0f);
                    TMPro.TMP_Text label = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                    if (label != null) label.color = Ink;
                }

            p.Closed += closed => { if (_paper == closed) _paper = null; };
            ProbeLog.Line("[数据收集] 换图：" + (missing.Count == 0 ? "纸、关闭、放大都换上了" : "没换上 " + string.Join("、", missing.ToArray())));
        }

        private static readonly Color Ink = new Color(0.13f, 0.11f, 0.10f, 1f);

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
    }
}
