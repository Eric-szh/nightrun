using UnityEngine;

namespace NightRun
{









    internal sealed class DropAtMouseSlot : GameSlotInventory
    {
        internal DropAtMouseSlot(int width, int height) : base(width, height, false, false) { }

        public override SlotMarker TryInventorySlot(GameItem item, int requestedNum, Vector2 itemGraphicsCenterPosition, GridShape tempShape, TagSystem tempState)
        {
            SlotMarker marker = base.TryInventorySlot(item, requestedNum, new Vector2(float.NaN, float.NaN), tempShape, tempState);
#if !NR_RELEASE
            ProbeLog.Try("装备格落点", () => LogDrop(item, requestedNum, itemGraphicsCenterPosition, tempShape, tempState, marker));
#endif
            return marker;
        }

#if !NR_RELEASE
        private string _lastDrop;


        private void LogDrop(GameItem item, int requestedNum, Vector2 center, GridShape tempShape, TagSystem tempState, SlotMarker now)
        {
            if (item == null || float.IsNaN(center.x) || float.IsInfinity(center.x)) return;
            SlotMarker vanilla = base.TryInventorySlot(item, requestedNum, center, tempShape, tempState);
            Vector2 off = center - (Vector2)Input.mousePosition;
            string line = "原版判法 " + (vanilla != null && vanilla.numTransfer > 0 ? "收" : "不收") + " / 现在 " + (now != null && now.numTransfer > 0 ? "收" : "不收");
            string key = item.uniqueId + "|" + line;
            if (key == _lastDrop) return;
            _lastDrop = key;
            ProbeLog.Line("[装备格落点] " + item.identifier + "：" + line + "；枪身图中心减鼠标（屏幕像素）" + off.x.ToString("0") + "," + off.y.ToString("0")
                + "；鼠标 " + Input.mousePosition.x.ToString("0") + "," + Input.mousePosition.y.ToString("0"));
            ProbeLog.Flush();
        }
#endif
    }
}
