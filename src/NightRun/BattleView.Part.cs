using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{








    internal class PartCardHit : MonoBehaviour { }

    internal static partial class BattleView
    {
        private const string PartRow = "\u0004";
        private const float PartRowH = 34f, PartGap = 6f, PartFontSize = 15f;


        internal static string DevPartButtons { get; private set; }


        private static float PartButtonW
        {
            get
            {
                float w = 40f;
                foreach (BodyPartDef d in BodyParts.All) w = Mathf.Max(w, Mathf.Ceil(Ui.TextW(Loc.T(d.NameKey), PartFontSize)) + 18f);
                return w;
            }
        }

        private static float PartRowW { get { return BodyParts.All.Length * (PartButtonW + PartGap) - PartGap + 20f; } }


        private static bool PartCardUp()
        {
            Unit t = PendingTarget() ?? MenuAttackTarget();
            int gun = GunHand();
            return t != null && !t.IsAlly && gun >= 0 && _trapMode == 0 && _b.CanAimPart(gun, t);
        }


        private static void PartRows(List<string> rows, Unit t, int gun)
        {
            if (!_b.CanAimPart(gun, t)) return;
            BodyPart part = _b.MyAimPart;
            rows.Add(Rule);
            if (part != BodyPart.None)
            {
                string gold = "<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Warn) + ">";
                foreach (string line in GameBridge.BodyPartText(part, _b.Cfg).Split('；', ';', '\n'))
                    rows.Add(gold + line.Trim() + "</color>");
                rows.Add(gold + Loc.T("nightrun.part.row_tiers", _b.PartTierNeed(1), _b.PartTierNeed(2), _b.PartTierNeed(3)) + "</color>");
            }
            rows.Add(PartRow);
        }


        private static string PartHitRow(ShotPreview v, Unit t)
        {
            if (v.Part == BodyPart.None) return null;
            return Head + Shown.T("nightrun.part.row_hit", Loc.T(BodyParts.Of(v.Part).NameKey), Shown.A(ShownItem.HitRow, v.PartChance, tag: "part", on: t.Id), Shown.A(ShownItem.Damage, v.PartDamage, tag: "part", on: t.Id));
        }

        private static void PartButtons(float x, float y)
        {
            DevPartButtons = _b.MyAimPart.ToString();
            float bw = PartButtonW;
            for (int i = 0; i < BodyParts.All.Length; i++)
            {
                BodyPartDef d = BodyParts.All[i];
                UiButton btn = Ui.Button(_boxLayer, x + i * (bw + PartGap), y + 4f, bw, PartRowH - 8f, Loc.T(d.NameKey), PartFontSize, () => SetPart(d.Part));
                if (d.Part == _b.MyAimPart) { btn.Bg.color = Ui.Cyan; btn.Label.color = Ui.Panel; }
                btn.gameObject.AddComponent<PartCardHit>();
                btn.Ponder = () => new[] { "button:part" };
            }
        }


        private static void SetPart(BodyPart part)
        {
            if (_b == null || _b.IsOver || _playing || !RecApply(BattleAction.SetPart(part))) return;
            Refresh(false);
        }


        private static void CyclePart()
        {
            int i = 0;
            while (i < BodyParts.All.Length && BodyParts.All[i].Part != _b.MyAimPart) i++;
            SetPart(BodyParts.All[(i + 1) % BodyParts.All.Length].Part);
        }
    }
}
