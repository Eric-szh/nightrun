using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static class HandBlock
    {
        internal const string AmmoIcon = "nr_icon_ammo_s";
        internal const float ReloadIconW = 26f, AmmoIconW = 34f;
        internal static string ReloadIcon(bool jammed) { return jammed ? "nr_icon_reload_jam_s" : "nr_icon_reload_s"; }


        internal const float KickRowH = 20f, KickWordSize = 14f;
        internal static readonly Color KickUsed = new Color(0.94f, 0.69f, 0.47f), KickNext = new Color(1f, 0.93f, 0.78f), KickBack = new Color(0.12f, 0.11f, 0.16f);

        private const float BarW = 130f, BarH = 13f;
        private const float BarFull = 50f;


        internal static float IconX(float w) { return w - BattleView.HandBtnW; }

        internal static float ModeX(float w, bool icons = true) { return (icons ? IconX(w) - 2f : w) - BattleView.HandModeW; }


        internal static List<AmmoKind> AmmoListed(HeldItem held, Func<AmmoKind, bool> carries)
        {
            var list = new List<AmmoKind>();
            for (int k = 0; k < AmmoKeys.Count; k++)
                if (carries((AmmoKind)k) || (AmmoKind)k == held.Rounds) list.Add((AmmoKind)k);
            return list;
        }

        internal static string AmmoRow(AmmoKind kind, int have) { return Loc.T("nightrun.battle.ammo_row_label", AmmoKeys.Name(kind), have); }


        internal static string Text(string name, HeldItem held, Func<int, int> spare, List<CellCharge> cells, bool jammed)
        {
            if (held.Weapon.Zap != ZapKind.None || held.Weapon.IsGun && held.Weapon.Cell) return BattleView.CellHandText(name, held, cells);
            return held.Weapon.IsGun ? GunText(name, held, spare(held.Weapon.Caliber), jammed) : Loc.T("nightrun.battle.hand_melee", name, held.Weapon.Damage);
        }





        private static string GunText(string name, HeldItem gun, int spare, bool jammed)
        {
            return Loc.T(jammed ? "nightrun.battle.hand_gun_jammed" : "nightrun.battle.hand_gun", name, gun.Loaded, gun.Weapon.Magazine, BattleView.AmmoShort(gun.Rounds), spare);
        }


        internal static void SetHeight(UiButton block, float top, float height)
        {
            RectTransform rt = (RectTransform)block.transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -top);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            Image[] f = block.Frame;
            f[1].rectTransform.anchoredPosition = new Vector2(0f, -(height - 2f));
            for (int i = 2; i < 4; i++) f[i].rectTransform.sizeDelta = new Vector2(2f, height - 4f);
        }


        private static RectTransform KickRow(UiButton block, float handW, out float width, out float left)
        {
            width = handW - BattleView.HandWordW - 8f;
            RectTransform row = Ui.Rect(block.transform, "kick", BattleView.HandWordW, BattleView.HandRowH, width, KickRowH);
            string word = Loc.T("nightrun.battle.kick_word");
            TextMeshProUGUI lab = Ui.Text(row, 0f, 0f, width, KickRowH - 2f, KickWordSize, TextAlignmentOptions.Left, block.Label.color, word);
            lab.enableWordWrapping = false;
            left = Mathf.Ceil(lab.GetPreferredValues(word, 1000f, 0f).x) + 8f;
            return row;
        }


        private const float MinCellStep = 8f;





        internal static RectTransform CellsRow(UiButton block, float handW, int cap, int now, int add)
        {
            const float cell = 14f, cellStep = 18f;
            int n = Mathf.Max(cap, now + add);
            float width, left;
            RectTransform row = KickRow(block, handW, out width, out left);
            float step = Mathf.Min(cellStep, Mathf.Floor((width - left) / n)), size = Mathf.Min(cell, step - 2f);
            if (step < MinCellStep) { CellsBar(row, block.Label.color, width, left, cap, now, add); return row; }
            row.sizeDelta = new Vector2(left + (n - 1) * step + size, row.sizeDelta.y);
            for (int i = 0; i < n; i++)
            {
                float x = left + i * step, y = Mathf.Round((KickRowH - 2f - size) / 2f);
                Ui.Box(row, x, y, size, size, KickBack);
                if (i < now + add) Ui.Box(row, x + 2f, y + 2f, size - 4f, size - 4f, i < now ? KickUsed : i >= cap ? Ui.Bad : KickNext);
                else Ui.Frame(row, x + 2f, y + 2f, size - 4f, size - 4f, 2f, KickEmpty);
            }
            return row;
        }

        private static readonly Color KickEmpty = new Color(0.55f, 0.60f, 0.72f);


        private static void CellsBar(RectTransform row, Color ink, float width, float left, int cap, int now, int add)
        {
            float bar, y;
            NumberBar(row, ink, width, left, (now + add) + "/" + cap, cap + "/" + cap, out bar, out y);
            Share(row, left, y, bar, Mathf.Min(1f, (now + add) / (float)cap), now + add > cap ? Ui.Bad : KickNext);
            Share(row, left, y, bar, Mathf.Min(1f, now / (float)cap), KickUsed);
        }





        private static void NumberBar(RectTransform row, Color ink, float width, float left, string text, string longest, out float bar, out float y)
        {
            TextMeshProUGUI num = Ui.Text(row, 0f, 0f, width, KickRowH - 2f, KickWordSize, TextAlignmentOptions.Left, ink, text);
            num.enableWordWrapping = false;
            float numW = Mathf.Ceil(num.GetPreferredValues(longest, 1000f, 0f).x);
            bar = Mathf.Min(BarW, width - left - 6f - numW);
            num.rectTransform.anchoredPosition = new Vector2(left + bar + 6f, 0f);
            y = Mathf.Round((KickRowH - 2f - BarH) / 2f);
            Ui.Box(row, left, y, bar, BarH, KickBack);
        }





        internal static RectTransform RecoilRow(UiButton block, float handW, RecoilPreview r, bool aim, out string text)
        {
            float width, left;
            RectTransform row = KickRow(block, handW, out width, out left);

            aim = aim && r.After >= 0;
            text = r.Now > 0 ? "-" + r.Now + "%" : "0%";
            if (aim) text = Loc.T("nightrun.battle.recoil_next", text, r.After > 0 ? "-" + r.After + "%" : "0%");
            float bar, y;
            NumberBar(row, block.Label.color, width, left, text, Loc.T("nightrun.battle.recoil_next", "-99%", "-99%"), out bar, out y);
            if (aim) Fill(row, left, y, bar, r.After, KickNext);
            Fill(row, left, y, bar, r.Now, KickUsed);
            return row;
        }

        private static void Fill(RectTransform row, float left, float y, float bar, int points, Color color)
        {
            Share(row, left, y, bar, Mathf.Min(1f, points / BarFull), color);
        }


        private static void Share(RectTransform row, float left, float y, float bar, float share, Color color)
        {
            if (share <= 0f) return;
            Ui.Box(row, left + 2f, y + 2f, Mathf.Max(2f, Mathf.Round((bar - 4f) * share)), BarH - 4f, color);
        }
    }
}
