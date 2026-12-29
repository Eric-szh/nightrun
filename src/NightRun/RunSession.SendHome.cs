using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {




        private static class SendHome
        {

            internal static string Lay(RouteNode n, string id)
            {
                if (string.IsNullOrEmpty(id) || n.Done || _trip.Fixed.ContainsKey(n)) return "";
                GameItem item = GameBridge.SpawnById(id);
                if (item == null) { ProbeLog.Line("!! [送回店] #" + n.Id + " 的 " + id + " 生成不了"); return ""; }
                _trip.Fixed[n] = new Fixture(item);
                int put;
                GameItem rest;
                GameBridge.DropKeeping(item, "nightrun.send_home", out put, out rest);
                if (rest != null) RoomGround.Rooms.Put(n.Id, new[] { rest });
                ProbeLog.Line("[送回店] #" + n.Id + " 放了 " + id + "（" + item.name + "）" + (rest != null ? "，地面放不下，先记着" : ""));
                return Loc.T("nightrun.log.send_home", item.name);
            }


            internal static void Earn(RouteNode n)
            {
                Fixture f;
                if (!_trip.Fixed.TryGetValue(n, out f) || _trip.Machines.ContainsKey(f.Item)) return;
                _trip.Machines[f.Item] = f.Item.identifier;
                ProbeLog.Line("[送回店] #" + n.Id + " 做完了，" + f.Item.identifier + " 撤离时送回店里");
            }

            internal static Fixture Of(GameItem item) { return _trip.Fixed.Values.FirstOrDefault(f => f.Item == item); }
        }


        private sealed class Fixture
        {
            internal readonly GameItem Item;
            private readonly Func<GameItem, GameInventory, bool> _take;
            private readonly Func<GameItem, GameItem, bool> _stack;
            private readonly bool _noActivate, _shut;

            internal Fixture(GameItem item)
            {
                Item = item;
                _take = item.mayInventoryRemoveItemFunc;
                _stack = item.mayStackItemFunc;
                _noActivate = item.forceDisableActivate;
                item.mayInventoryRemoveItemFunc = (it, inv) => false;
                item.mayStackItemFunc = (a, b) => false;
                item.forceDisableActivate = true;
                PixelWindow w = item.contentWindow;
                _shut = w != null && !w.isLocked;
                if (_shut) w.Lock();
            }

            internal void Free()
            {
                Item.mayInventoryRemoveItemFunc = _take;
                Item.mayStackItemFunc = _stack;
                Item.forceDisableActivate = _noActivate;
                if (_shut) Item.contentWindow.Unlock();
            }
        }
    }
}
