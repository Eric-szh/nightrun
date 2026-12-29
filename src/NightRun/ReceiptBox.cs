using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{




    internal sealed class ReceiptBox : ModalBox
    {
        private const float Width = 760f, Pad = 28f, Size = 22f, RowGap = 10f, ButtonW = 240f, ButtonH = 56f;


        internal static string Said = "";

        private static ReceiptBox _now;

        public static bool IsOpen { get { return _now != null; } }
        internal static void Drop() { if (IsOpen) _now.Shut(); }
        protected override void Gone() { _now = null; }

        internal static void Open(ReceiptDef d)
        {
            _now = Raise<ReceiptBox>("nightrun_receipt", 0.45f, d.Source + " 的交差单子", (box, root) => box.Build(root, d.Receipt));
        }

        private void Build(RectTransform root, JobReceipt r)
        {
            string title = Loc.T("nightrun.job.done", ModText.Of(r.Source, r.Job));
            var rows = new List<string>(r.Got);
            if (r.Money > 0) rows.Add(Loc.T("nightrun.log.earned", r.Money));
            foreach (AllyText t in r.Lines) rows.Add(ModText.Of(r.Source, t));
            Said = title + "\n" + string.Join("\n", rows.ToArray());
            ProbeLog.Line("[单子] 弹出：" + Said.Replace("\n", " / "));

            RectTransform box = Ui.Rect(root, "receipt", 0f, 0f, Width, 100f);
            DialogBox.Name(box, title, Pad - 16f, Pad - 14f);
            float y = Pad + DialogBox.PlateH + 22f;
            foreach (string row in rows)
            {
                TextMeshProUGUI t = Ui.Text(box, Pad, y, Width - 2f * Pad, 30f, Size, TextAlignmentOptions.TopLeft, Ui.Ink, row);
                float h = Ui.WrapH(t, row, Width - 2f * Pad);
                t.rectTransform.sizeDelta = new Vector2(Width - 2f * Pad, h);
                y += h + RowGap;
            }
            y += 18f;
            UiButton ok = Ui.Button(box, (Width - ButtonW) / 2f, y, ButtonW, ButtonH, Loc.T("nightrun.run.confirm"), 21f, Close);
            float tall = Mathf.Ceil(y + ButtonH + Pad);
            box.sizeDelta = new Vector2(Width, tall);
            box.anchoredPosition = new Vector2(Mathf.Round((1920f - Width) / 2f), -Mathf.Round((1080f - tall) / 2f));
            Paint(box, Width, tall);
        }

        private void Close()
        {
            Shut();
            AskQueue.Next();
        }

        protected override void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Close();
        }
    }
}
