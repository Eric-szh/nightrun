using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{




    internal abstract partial class UpgradeTree
    {
        private const float PickW = 780f, PickRowH = 64f;
        private const int PickRows = 6;


        private bool AskPick(UpgradeGraph.Node n, Step s)
        {
            var want = new Dictionary<string, int>();
            var chosen = new Dictionary<string, List<GameItem>>();
            var auto = new Dictionary<string, int>();
            for (int i = 0; i < s.Needs.Length; i++)
            {
                string id = s.Needs[i].Item;
                int left = s.Needs[i].Count - s.Have[i];
                if (left <= 0) continue;
                GameItem dragged = UpgradeStock.Usable(_dragged, id) ? _dragged : null;
                bool covered = dragged != null && UpgradeStock.Units(dragged, id) >= left;
                if (!covered && UpgradeStock.All(id).Exists(x => x != dragged && UpgradeStock.Special(x)))
                {
                    want[id] = left;
                    chosen[id] = new List<GameItem>();
                    if (dragged != null) chosen[id].Add(dragged);
                }
                else auto[id] = left;
            }
            if (want.Count == 0) return false;
            var picker = new Picker { Tree = this, Node = n, Want = want, Chosen = chosen, Auto = auto };
            picker.Show();
            return true;
        }

        private sealed class Picker
        {
            public UpgradeTree Tree;
            public UpgradeGraph.Node Node;
            public Dictionary<string, int> Want;
            public Dictionary<string, List<GameItem>> Chosen;
            public Dictionary<string, int> Auto;
            private int _page;


            private List<KeyValuePair<string, GameItem>> Rows()
            {
                var rows = new List<KeyValuePair<string, GameItem>>();
                foreach (string id in Want.Keys)
                {
                    List<GameItem> all = UpgradeStock.All(id);
                    Chosen[id].RemoveAll(x => x == Tree._dragged ? !UpgradeStock.Usable(x, id) : !all.Contains(x));
                    foreach (GameItem it in all) if (it != Tree._dragged) rows.Add(new KeyValuePair<string, GameItem>(id, it));
                }
                return rows;
            }

            private int Picked(string id) { return Chosen[id].Sum(x => UpgradeStock.Units(x, id)); }


            private List<KeyValuePair<string, int>> Takes()
            {
                Dictionary<string, int> have = UpgradeStock.Count(Auto.Keys);
                return Auto.Select(a => new KeyValuePair<string, int>(a.Key, Math.Min(a.Value, have[a.Key]))).Where(a => a.Value > 0).ToList();
            }


            private bool OneClick { get { return Want.Count == 1 && Want.Values.First() == 1; } }

            public void Show()
            {
                int total = Rows().Count, shown = Mathf.Min(total, PickRows);
                float height = 50f + shown * (PickRowH + 6f) + Want.Count * 30f + Auto.Count * 24f;
                Tree.Turn(Build, new Vector2(PickW, height), Loc.T("nightrun.pick.title"));
            }

            private void Build(CustomUIBuilder b)
            {
                List<KeyValuePair<string, GameItem>> rows = Rows();
                int pages = Mathf.Max(1, (rows.Count + PickRows - 1) / PickRows);
                _page = Mathf.Clamp(_page, 0, pages - 1);
                string head = null;
                for (int i = _page * PickRows; i < rows.Count && i < (_page + 1) * PickRows; i++)
                {
                    string id = rows[i].Key;
                    if (id != head) b.AddLabel(Loc.T("nightrun.pick.need", UpgradeGraph.NameOf(id), Want[id], Picked(id)), "nrp_need_" + id);
                    head = id;
                    Row(b, id, rows[i].Value, i);
                }
                b.AddSeparator();
                List<KeyValuePair<string, int>> takes = Takes();
                foreach (KeyValuePair<string, int> a in takes) b.AddLabel(Loc.T("nightrun.pick.plain", UpgradeGraph.NameOf(a.Key), a.Value), "nrp_auto_" + a.Key);
                b.BeginRow(8f, TextAnchor.MiddleRight);
                b.AddFlexibleSpace();
                if (pages > 1)
                {
                    b.AddButton(Loc.T("nightrun.pick.prev"), () => Turned(-1), "nrp_prev");
                    if (b.Last != null) b.Last.SetInteractable(_page > 0);
                    b.AddButton(Loc.T("nightrun.pick.next"), () => Turned(1), "nrp_next");
                    if (b.Last != null) b.Last.SetInteractable(_page < pages - 1);
                }
                if (!OneClick || takes.Count > 0)
                {
                    b.AddButton(Loc.T("nightrun.pick.ok"), () => ProbeLog.Try("挑料：确定", Confirm), "nrp_ok");
                    if (b.Last != null) b.Last.SetInteractable(takes.Count > 0 || Chosen.Values.Any(l => l.Count > 0));
                }
                b.AddButton(Loc.T("nightrun.pick.cancel"), () => Tree.Turn(null), "nrp_cancel");
                b.End();
            }

            private void Row(CustomUIBuilder b, string id, GameItem it, int index)
            {
                bool on = Chosen[id].Contains(it);
                b.AddSeparator();
                b.BeginRow(12f, TextAnchor.MiddleLeft);
                UpgradeGraph.FixHeight(b.CurrentContainer.gameObject, PickRowH);
                b.BeginRow(0f, TextAnchor.MiddleCenter);
                UpgradeGraph.FixWidth(b.CurrentContainer.gameObject, 96f);
                UpgradeGraph.ItemImage(b, it, 90f);
                b.End();
                string name = it.unitCount > 1 ? it.name + " ×" + it.unitCount : it.name;
                Cell(b, name + "\n" + Differences(it), 360f, "nrp_what" + index);
                Cell(b, Loc.T("nightrun.pick.value", it.unitValue) + "\n" + Where(it), 150f, "nrp_where" + index);
                b.AddButton(Loc.T(OneClick ? "nightrun.pick.use" : on ? "nightrun.pick.unpick" : "nightrun.pick.pick"), () => ProbeLog.Try("挑料：点一件", () => Click(id, it)), "nrp_pick" + index);
                if (b.Last != null)
                {
                    b.Last.SetFixedWidth(100f);
                    b.Last.SetInteractable(on || Picked(id) < Want[id]);
                }
                b.End();
            }

            private static void Cell(CustomUIBuilder b, string text, float width, string id)
            {
                b.AddLabel(text, id);
                if (b.Last != null) b.Last.SetFixedWidth(width);
            }

            private void Turned(int by) { _page += by; Show(); }

            private void Click(string id, GameItem it)
            {
                if (!Chosen[id].Remove(it)) Chosen[id].Add(it);
                if (OneClick) Confirm(); else Show();
            }

            private void Confirm()
            {
                if (!Tree.Mine(Tree.Item)) { Tree.Close(); return; }
                Rows();
                Tree.Turn(null);
                if (Put(Tree.Item, Tree.Next(Tree.Item, Node), Tree._dragged, Chosen)) Tree.Done(Node);
                Tree.Refresh();
            }
        }


        private static string Differences(GameItem it)
        {
            var lines = new List<string>();
            foreach (string tag in new[] { ModuleEffectHelper.MODULE_EFFECT1_TAG, ModuleEffectHelper.MODULE_EFFECT2_TAG })
            {
                if (!it.IsTag(tag)) continue;
                string effect = it.GetTagReadonly(tag).GetString();
                string name = GameText.Mechanic("mech_" + effect.ToLowerInvariant() + "_name");
                if (effect == ModuleEffectHelper.MODULE_EFFECT_LEARNING_ALGORITHM)
                {
                    int got = 0, max = 0;
                    foreach (string k in new[] { "PERFORMANCE", "EFFICIENCY", "QUALITY" })
                    {
                        if (it.IsTag("LEARNING_ALGO_MAX_" + k + "_INT")) max += it.GetTagReadonly("LEARNING_ALGO_MAX_" + k + "_INT").GetInt();
                        if (it.IsTag("BONUS_PERCENTAGE_" + k + "_INT")) got += it.GetTagReadonly("BONUS_PERCENTAGE_" + k + "_INT").GetInt();
                    }
                    if (max > 0) name = Loc.T("nightrun.pick.learned", name, got * 100 / max);
                }
                lines.Add(name);
            }
            if (OreUse.IsHoned(it)) lines.Add(Loc.T("nightrun.pick.honed"));
            return lines.Count == 0 ? Loc.T("nightrun.pick.none") : string.Join(Loc.T("nightrun.elite.sep"), lines.ToArray());
        }

        private static string Where(GameItem it)
        {
            GameItem box = it.parentInventory != null ? it.parentInventory.GetParentItem() : null;
            if (box != null) return Loc.T("nightrun.pick.in", box.name);
            return Loc.T(it.parentInventory == EmporiumEntry.Instance.invElement ? "nightrun.pick.store" : "nightrun.pick.counter");
        }
    }
}
