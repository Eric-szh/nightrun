using System;
using System.Linq;

namespace NightRun
{




    internal sealed class ShopUse
    {
        private readonly string _id, _tag;
        private readonly Action<GameItem> _use;


        public ShopUse(string id, string tag, Action<GameItem> use) { _id = id; _tag = tag; _use = use; }

        private bool May(GameItem it, GameInventory inv, SlotMarker slot) { return true; }
        private bool Can(GameItem it, GameInventory inv, SlotMarker slot) { return !RunSession.Active; }
        private void On(GameItem it, GameInventory inv, SlotMarker slot)
        {
            ProbeLog.Try(_tag + "：双击", () => _use(it));
            ProbeLog.Flush();
        }

        public bool Has(GameItem item)
        {
            Action<GameItem, GameInventory, SlotMarker> f = item != null ? item.onActivateSlotItemFunc : null;
            return f != null && f.GetInvocationList().Any(d => d.Target == this);
        }


        public bool Attach(GameItem item)
        {
            if (item == null || item.identifier != _id || Has(item)) return false;
            item.mayActivateSlotItemFunc = May;
            item.canActivateSlotItemFunc = Can;
            item.onActivateSlotItemFunc = On;
            return true;
        }
    }
}
