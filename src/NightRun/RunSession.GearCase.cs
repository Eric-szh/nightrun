using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static partial class RunSession
    {
        private static string _caseNote = "";


        internal static string DevCaseNote { get { return _caseNote; } }


        private static readonly List<GameItem> _caseWorn = new List<GameItem>();


        private static void EquipFromCase()
        {
            _caseNote = "";
            _caseWorn.Clear();
            GearCase.Prune();
            GameItem box = GearCase.InStore();
            GearCase.Parts p = GearCase.Of(box);
            if (p == null) return;
            int page = GearCase.Page(box);
            var left = new List<string>();
            var order = new List<int> { 0, 1, 2, 3, 4, 5 };
            string moved = SplitTwoHands(p, page, order);
            foreach (int i in order)
            {
                GameItem it = p.Slot[page, i].childItem;
                if (it == null) continue;
                StoreShelf.TakeOut(it);
                if (GearWindow.PutInSlot(i, it)) { _caseWorn.Add(it); continue; }
                if (!StoreShelf.IsOpen) StoreShelf.PutBack(it);
                left.Add(it.name);
            }
            foreach (GameItem it in new List<GameItem>(p.Med[page].childItems))
            {
                if (it == null) continue;
                string where;
                if (GameBridge.PlaceOnBody(it, -1, out where)) _caseWorn.Add(it);
                else left.Add(it.name);
            }
            SyncShelfCarried("装备箱");
            if (left.Count > 0) _caseNote = Loc.T("nightrun.gearcase.left", string.Join("、", left.ToArray()));
            if (moved != null) _caseNote = _caseNote.Length > 0 ? moved + "\n" + _caseNote : moved;
            ProbeLog.Line("[装备箱] 第 " + (page + 1) + " 页上身 " + _caseWorn.Count + " 件，留在箱里 " + left.Count + " 件" + (left.Count > 0 ? "：" + string.Join("、", left.ToArray()) : ""));
        }





        private static string SplitTwoHands(GearCase.Parts p, int page, List<int> order)
        {
            GameItem l = p.Slot[page, 0].childItem, r = p.Slot[page, 1].childItem;
            if (l == null || r == null) return null;
            int keep = GameBridge.NeedsTwoHands(l, Cfg) ? 0 : GameBridge.NeedsTwoHands(r, Cfg) ? 1 : -1;
            if (keep < 0) return null;
            if (keep == 1) { order[0] = 1; order[1] = 0; }
            GameSlotInventory from = p.Slot[page, 1 - keep];
            GameItem gun = p.Slot[page, keep].childItem, other = from.childItem;
            string name = HomeReturn.NameOf(other), where;
            HomeReturn.Kind kind = HomeReturn.SendToStore(other, x => x.parentInventory == (GameInventory)from, false, out where);
            ProbeLog.Line("[装备箱] 第 " + (page + 1) + " 页双手武器 " + gun.identifier + " 和 " + other.identifier + " 同页：" + kind + " " + where);
            if (kind == HomeReturn.Kind.Lost) return null;
            return Loc.T("nightrun.gearcase.twohand_moved", name, gun.name, where);
        }


        internal static int DevCaseDrops(bool force)
        {
            PlanCaseDrop(force);
            int n = 0;
            if (_route != null)
                foreach (RouteNode room in _route.Nodes)
                    if (room.Boxes != null)
                        foreach (List<BoxItem> box in room.Boxes)
                            foreach (BoxItem b in box) if (b.Id == GearCase.Id) n++;
            return n;
        }


        internal static void PickCasePage(int page)
        {
            if (_route != null || !Active) return;
            GameItem box = GearCase.InStore();
            if (box == null) return;
            foreach (GameItem it in new List<GameItem>(_caseWorn))
            {
                if (it == null || !GameBridge.OnBody(it)) continue;
                GameItem x = it;
                string where;
                ProbeLog.Try("装备箱：换页放回 " + x.identifier, () => { if (HomeReturn.TryOrigin(x, out where) && !StoreShelf.IsOpen) StoreShelf.PutBack(x); });
            }
            SyncShelfCarried("装备箱换页");
            GearCase.SetPage(box, page);
            EquipFromCase();
            StoreShelf.RedrawBar();
            ProbeLog.Flush();
        }





        private const int CaseDropPct = 12;

        private static void PlanCaseDrop(bool force = false)
        {
            if (_route == null || EmporiumEntry.Instance == null) return;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllOwnedItems()) if (GearCase.Is(it)) return;
            foreach (GameItem it in HomeReturn.CarriedNow()) if (GearCase.Is(it)) return;
            if (!force && UnityEngine.Random.Range(0, 100) >= CaseDropPct) return;
            var spots = new List<RouteNode>();
            foreach (RouteNode n in _route.Nodes) if (n.Boxes != null && n.Boxes.Count > 0) spots.Add(n);
            if (spots.Count == 0) return;
            RouteNode room = spots[UnityEngine.Random.Range(0, spots.Count)];
            int box = UnityEngine.Random.Range(0, room.Boxes.Count);
            room.Boxes[box].Insert(0, new BoxItem { Id = GearCase.Id, Tier = 2 });
            ProbeLog.Line("[装备箱] 这一趟 #" + room.Id + " 箱子" + box + " 里有一只夜行装备箱");
        }
    }
}
