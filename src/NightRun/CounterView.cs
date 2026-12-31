using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed class CounterView
    {
        private const float Pixel = 1920f / 512f;
        private const float GridY = 488f, HisX = 371.6f, MyX = 963.6f, GridW = 576f, Rim = 4f;
        private const float FaceX = 954.7f, FaceBottom = 500f, FaceMostH = 330f;
        private const float SignY = 637.5f;
        private const float BtnX = 1672f, BagY = 548f, LeaveY = 600f, BtnW = 150f, BtnH = 40f;
        private const float CreditX = 354.7f, CreditY = 716.4f, TabletX = 1592f, TabletY = 668f, BubbleX = 1081f, BubbleY = 338f;

        private const int SmallZoom = 2;

        private GameObject _holder;
        private TextMeshProUGUI _cash;
        private Vector2 _tabletWas, _bubbleWas, _nameWas;
        private int _zoomWas, _shown = int.MinValue;
        private bool _moved;


        internal readonly Vector2 HisAt = new Vector2(HisX - Rim, GridY - Rim), MyAt = new Vector2(MyX - Rim, GridY - Rim);

        internal static CounterView Build(CounterDef d)
        {
            var v = new CounterView();
            RectTransform root = Ui.Layer("nightrun_counter", out v._holder);
            v._holder.transform.SetAsLastSibling();
            Ui.Cover(Ui.Box(root, -3000f, -3000f, 1920f + 6000f, 1080f + 6000f, Color.black));
            Full(root, Picture(d, d.Back, "nr_counter_back"));
            if (d.Look != null) Face(root, DialogBox.Look(d.Source, d.Look));
            Full(root, Picture(d, d.Table, "nr_counter_table"));
            Zone(root, HisX);
            Zone(root, MyX);
            if (d.Trade) Sign(root, HisX, "ui_nego_title_buying");
            Sign(root, MyX, d.Trade ? "ui_nego_title_selling" : "ui_request_turn_item");
            Ui.Box(root, CreditX, CreditY, 135f, 43f, new Color(0.15f, 0.204f, 0.22f));
            Ui.Frame(root, CreditX, CreditY, 135f, 43f, 3f, new Color(0.33f, 0.408f, 0.408f));
            v._cash = Ui.Text(root, CreditX + 6f, CreditY + 2f, 123f, 39f, 24f, TextAlignmentOptions.Center, new Color(0.47f, 0.82f, 0.77f));
            v._cash.enableWordWrapping = false;
            if (BagDock.ButtonShown) Button(root, BagY, "nightrun.battle.btn_bag", () => KeyBinds.Dispatch(KeyBinds.Bag, "按钮"));
            Button(root, LeaveY, "nightrun.battle.btn_leave", Counter.Leave);
            return v;
        }


        private static void Button(RectTransform root, float y, string key, System.Action act)
        {
            string label = Loc.T(key);
            Ui.Button(root, BtnX, y, BtnW, BtnH, label, 18f, () =>
                ModHelper.Delay(NightRunMod.Id, 0.02f, () => { ProbeLog.Try("柜台按钮", act); ProbeLog.Flush(); })).DevName = label;
        }

        private static Sprite Picture(CounterDef d, string own, string usual)
        {
            Sprite s = own != null ? BattleView.ModIcon(d.Source, own) : null;
            if (own != null && s == null) ProbeLog.Line("[柜台] " + d.Source + "：没有叫 " + own + " 的图，用默认的摊位");
            return s ?? Art.Get(usual);
        }

        private static void Full(RectTransform root, Sprite s)
        {
            Ui.Box(root, 0f, 0f, 1920f, 1080f, Color.white).sprite = s;
        }

        private static void Face(RectTransform root, Sprite look)
        {
            if (look == null) return;
            Rect seen = DialogBox.Seen(look);
            float k = Mathf.Min(2f, FaceMostH / seen.height);
            float top = FaceBottom - seen.height * k;
            Ui.Box(root, FaceX - (seen.x + seen.width / 2f) * k, top - (look.rect.height - seen.yMax) * k, look.rect.width * k, look.rect.height * k, Color.white).sprite = look;
        }


        private static void Zone(RectTransform root, float x)
        {
            const float cell = 32f;
            Ui.Box(root, x, GridY, GridW, 4 * cell, new Color(0.055f, 0.04f, 0.07f, 0.27f));
            var line = new Color(1f, 0.96f, 0.86f, 0.047f);
            for (int i = 1; i < 18; i++) Ui.Box(root, x + i * cell, GridY, 2f, 4 * cell, line);
            for (int j = 1; j < 4; j++) Ui.Box(root, x, GridY + j * cell, GridW, 2f, line);
        }

        private static void Sign(RectTransform root, float x, string key)
        {
            Sprite s = Art.Get("nr_counter_sign");
            float w = s.rect.width * Pixel, h = s.rect.height * Pixel;
            Image board = Ui.Box(root, Mathf.Round(x + (GridW - w) / 2f), SignY, w, h, Color.white);
            board.sprite = s;
            TextMeshProUGUI t = Ui.Text(board.transform, 12f, 11f * Pixel - 20f, w - 24f, 40f, 30f, TextAlignmentOptions.Center, new Color(0.925f, 0.87f, 0.73f), GameText.UI(key));
            t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 30f; t.enableWordWrapping = false;
        }





        internal void Tick()
        {
            if (!NegociationUIManager.Instance.IsOpen) NegociationUIManager.Instance.OpenUI();
            int now = PlayerStore.Instance.GetCash();
            if (now == _shown) return;
            _shown = now;
            _cash.text = now + GeneralHelper.CreditIcon(false);
        }


        private static Button Cross { get { return NegociationUIManager.Instance.uiObject.GetComponent<TabletFrame>().closeButton; } }


        internal void Settle()
        {
            _moved = true;
            StoreUI zoom = NegociationUIManager.Instance.uiObject.GetComponent<StoreUI>();
            if (!PlayerStore.Instance.storeUIZoomLevels.TryGetValue(zoom.identifier, out _zoomWas)) _zoomWas = 1;
            Zoom(zoom, SmallZoom);
            Cross.gameObject.SetActive(false);
            var tablet = (RectTransform)NegociationUIManager.Instance.uiObject.transform;
            var bubble = (RectTransform)DialogUIManager.Instance.clientBubble.transform;
            _tabletWas = tablet.anchoredPosition;
            _bubbleWas = bubble.anchoredPosition;
            var name = (RectTransform)DialogUIManager.Instance.clientNameBubble.transform;
            _nameWas = name.anchoredPosition;
            Put(tablet, TabletX, TabletY);
            name.anchoredPosition += Put(bubble, BubbleX, BubbleY);
        }


        private static void Zoom(StoreUI ui, int level)
        {
            PlayerStore.Instance.storeUIZoomLevels[ui.identifier] = (level + 1) % 3 + 1;
            ui.ToggleZoom();
        }


        private Vector2 Put(RectTransform t, float x, float y)
        {
            var design = (RectTransform)_holder.transform.Find("design");
            Vector2 by = WindowArea.PointIn(t, design, new Vector2(x, y)).Value - WindowArea.PointIn(t, t, Vector2.zero).Value;
            t.anchoredPosition += by;
            return by;
        }


        internal void GiveBack()
        {
            if (!_moved) return;
            ((RectTransform)NegociationUIManager.Instance.uiObject.transform).anchoredPosition = _tabletWas;
            ((RectTransform)DialogUIManager.Instance.clientBubble.transform).anchoredPosition = _bubbleWas;
            ((RectTransform)DialogUIManager.Instance.clientNameBubble.transform).anchoredPosition = _nameWas;
            Zoom(NegociationUIManager.Instance.uiObject.GetComponent<StoreUI>(), _zoomWas);
            Cross.gameObject.SetActive(true);
        }


        internal void Drop() { Object.Destroy(_holder); }
    }
}
