using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal abstract class ModalBox : MonoBehaviour, IPointerClickHandler
    {
        private GameObject _holder;
        private CanvasGroup _group;
        private EscapeUIManager _pause;


        protected static T Raise<T>(string layer, float dim, string what, System.Action<T, RectTransform> build) where T : ModalBox
        {
            GameObject holder;
            RectTransform root = Ui.TopLayer(layer, out holder);
            if (root == null) return null;
            Image back = Ui.Box(root, -3000f, -3000f, 1920f + 6000f, 1080f + 6000f, new Color(0f, 0f, 0f, dim), true);
            T box = back.gameObject.AddComponent<T>();
            box._holder = holder;
            box._group = holder.AddComponent<CanvasGroup>();
            box._pause = FindObjectOfType<EscapeUIManager>();
            try { build(box, root); return box; }
            catch (System.Exception e)
            {
                ProbeLog.Line("!! [弹窗] " + what + "搭不出来，不弹：" + e);
                box.Shut();
                return null;
            }
        }

        protected void Shut()
        {
            Gone();
            Destroy(_holder);
        }


        protected abstract void Gone();


        protected static void Paint(RectTransform box, float w, float h)
        {
            Image bg = box.gameObject.AddComponent<Image>();
            bg.color = Ui.SecBg;
            Ui.Frame(box, 0f, 0f, w, h, 2f, Ui.Cyan);
            Ui.Frame(box, 2f, 2f, w - 4f, h - 4f, 2f, Ui.CyanDim);
        }


        public virtual void OnPointerClick(PointerEventData e) { }


        protected abstract void Keys();

        protected virtual void Tick() { }


        private void LateUpdate()
        {
            bool paused = _pause != null && _pause.menuPanel != null && _pause.menuPanel.activeSelf;
            _group.alpha = paused ? 0f : 1f;
            _group.blocksRaycasts = !paused;
            if (paused) return;
            Tick();
            if (!BattleView.RealInputBlocked) Keys();
        }
    }
}
