namespace NightRun
{











    internal sealed class TwoHandGhost
    {

        private const float Light = 0.75f, Alpha = 0.65f, Inset = 1f;

        private UnityEngine.UI.Image _image;
        private string _of;


        public string Shown { get { return _image != null && _of != null && _image.enabled && _image.sprite != null ? _of : null; } }



        public void Update(GameSlotInventory slot, MachineryPanel panel, string plain, GameItem gun, string log)
        {
            string label = gun != null ? Rules.Loc.T("nightrun.gear.twohand_label") : plain;
            if (panel != null && panel.label != null && panel.label.GetText() != label)
                panel.SetLabel(label);

            string want = null;
            if (gun != null && slot.childItem == null && !gun.useSpriteFromMod
                && !string.IsNullOrEmpty(gun.spriteAtlasPath) && !string.IsNullOrEmpty(gun.spritePath))
                want = gun.spriteAtlasPath + "|" + gun.spritePath;
            if (want == _of && (want == null || _image != null)) return;
            _of = null;

            if (want == null)
            {
                if (_image != null && _image.enabled)
                {
                    _image.enabled = false;
                    ProbeLog.Line("[装备] " + log + "格收掉双手持握灰图");
                }
                return;
            }
            UnityEngine.Sprite s = RenderHandler.TryLoadFromAtlas(gun.spriteAtlasPath, gun.spritePath);
            if (s == null) { ProbeLog.Line("[装备] 双手持握灰图：原版图集里找不到 " + want); return; }
            if (_image == null) _image = Make(slot, log);
            if (_image == null) return;
            _image.sprite = s;
            _image.color = new UnityEngine.Color(Light, Light, Light, Alpha);
            _image.enabled = true;
            _of = want;
            ProbeLog.Line("[装备] " + log + "格画双手持握灰图 " + want + "（图 " + s.rect.width + "×" + s.rect.height + "，格子 " + slot.widthPixels + "×" + slot.heightPixels + "）");
        }




        private static UnityEngine.UI.Image Make(GameSlotInventory slot, string log)
        {
            if (slot.handler == null) return null;
            float w = slot.widthPixels, h = slot.heightPixels;
            UnityEngine.RectTransform host = null;
            foreach (UnityEngine.UI.Image img in slot.handler.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                UnityEngine.Vector2 d = img.rectTransform.sizeDelta;
                if (UnityEngine.Mathf.Abs(d.x - w) < 0.5f && UnityEngine.Mathf.Abs(d.y - h) < 0.5f) host = img.rectTransform;
            }
            if (host == null) { ProbeLog.Line("[装备] 双手持握灰图：" + log + "格里没找到和格子一样大的底板（格子 " + w + "×" + h + "）"); return null; }
            var go = new UnityEngine.GameObject("nightrun_twohand_ghost", typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(host, false);
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
            rt.offsetMin = new UnityEngine.Vector2(Inset, Inset);
            rt.offsetMax = new UnityEngine.Vector2(-Inset, -Inset);
            var g = go.AddComponent<UnityEngine.UI.Image>();
            g.preserveAspect = true;
            g.raycastTarget = false;
            g.enabled = false;
            ProbeLog.Line("[装备] " + log + "格的灰图挂在 " + host.name + " 下（" + w + "×" + h + "）");
            return g;
        }
    }
}
