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
            Dictionary<string, Sprite> have;
            string said = PaperBook.Dress(p, "btn_", Ink, out have);

            p.Closed += closed => { if (_paper == closed) _paper = null; };
            ProbeLog.Line("[数据收集] " + said);
        }

        private static readonly Color Ink = new Color(0.13f, 0.11f, 0.10f, 1f);
    }
}
