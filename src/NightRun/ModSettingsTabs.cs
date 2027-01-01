using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    [HarmonyPatch(typeof(ModConfigWindow), "Open")]
    internal static class ModSettingsTabs
    {
        private const float TabWidth = 110f;


        internal static int Page;

        private static void Postfix(LoadedMod mod, CustomUIWindow __result)
        {
            if (__result == null || mod.Manifest.ID != NightRunMod.Id) return;
            ProbeLog.Try("模组设置：分页", () => Arrange(__result));
        }

        private static void Arrange(CustomUIWindow w)
        {

            var rows = new List<GameObject>[ModSettings.Pages.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = new List<GameObject>();
            var all = new HashSet<Transform>();
            Transform list = null;
            foreach (ConfigEntry e in ModConfig.For(NightRunMod.Id).Entries)
            {
                Transform row = w.Get("label_" + e.Key).Rect.parent;
                list = row.parent;
                all.Add(row);
                rows[Array.FindIndex(ModSettings.Pages, p => p.Section == e.Section)].Add(row.gameObject);
            }
            Transform scrollRoot = list;
            while (scrollRoot.parent != w.ContentRoot) scrollRoot = scrollRoot.parent;
            ScrollRect scroll = scrollRoot.GetComponentInChildren<ScrollRect>(true);

            var b = new CustomUIBuilder(CustomUIManager.Instance, w, w.ContentRoot);
            b.UseMetaPrefabs(w.useMetaPrefabs);
            b.BeginRow(4f, TextAnchor.MiddleLeft);
            Transform bar = b.CurrentContainer;
            var tabs = new CustomUIElement[rows.Length];
            Action<int> show = page =>
            {
                Page = page;
                for (int i = 0; i < rows.Length; i++)
                {
                    tabs[i].SetInteractable(i != page);
                    foreach (GameObject r in rows[i]) r.SetActive(i == page);
                }
                CustomUIBuilder.RebuildLayout(scroll.content);
                scroll.verticalNormalizedPosition = 1f;
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int page = i;
                b.AddButton(Loc.T(ModSettings.Pages[i].TextKey), () => show(page), "tab_" + i);
                tabs[i] = b.Last.SetFixedWidth(TabWidth);

                tabs[i].text.fontSizeMax = tabs[i].text.fontSize;
                tabs[i].text.enableAutoSizing = true;
                tabs[i].text.enableWordWrapping = false;
            }
            b.End();
            bar.SetSiblingIndex(0);


            foreach (ConfigEntry e in ModConfig.For(NightRunMod.Id).Entries)
            {
                if (e.Choices == null) continue;
                CustomUIElement box = w.Get(e.Key);
                int at = box.GetIndex();
                box.SetOptions(ModSettings.ChoiceText(e)).SetIndex(at);
            }

            foreach (Transform t in list) if (!all.Contains(t)) t.gameObject.SetActive(false);
            show(Page);
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 模组设置分页补丁装不上（ModConfigWindow.Open），设置照原版一长条列: " + ex.Message);
            return null;
        }
    }
}
