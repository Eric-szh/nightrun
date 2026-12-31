using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{




    internal static class PonderHold
    {
        private const float HoldTime = 0.5f;
        private const int BarLength = 24;

        private static GameObject _ticker;
        private static object _at;
        private static List<PonderDef> _list;
        private static float _held;

        internal static void Boot()
        {
            if (_ticker != null) return;
            _ticker = new GameObject("nightrun_ponder_hold");
            UnityEngine.Object.DontDestroyOnLoad(_ticker);
            _ticker.AddComponent<PonderTicker>();
        }



        private static object Pointing()
        {
            UiButton b = UiButton.Pointed;
            if (b != null && b.isActiveAndEnabled && b.Ponder != null) return b;
            object item = KeyBinds.Held(KeyBinds.Ponder) && !UIDragHandler.isDraggingAnyUI ? DragWatch.UnderCursor(null) : null;
            return item ?? BattleView.HoverTags;
        }

        private static void Turn(object now)
        {
            if (ReferenceEquals(now, _at)) return;
            _at = now;
            _held = 0f;
            _list = now == null ? null : Ponders.For(TagsOf(now));
        }

        private static string[] TagsOf(object at)
        {
            var b = at as UiButton;
            return b != null ? b.Ponder() : at as string[] ?? TagsOf((GameItem)at);
        }


        internal static string[] TagsOf(GameItem item)
        {
            var l = new List<string> { "item:" + item.identifier };
            WeaponSpec gun = GameBridge.GunSpec(item, RunSession.Config);
            WeaponClass cls;
            int ammo;
            if (gun != null) return GunTags(gun);
            if (GearWindow.IsArmorItem(item)) l.Add("kind:armor");
            else if (GameBridge.TryMeleeClass(item, out cls)) l.Add("kind:melee");
            else if (GameBridge.AmmoKeyOf(item, out ammo)) { l.Add("ammo:" + ModStats.RoundNames[(int)AmmoKeys.Kind(ammo)]); l.Add("kind:ammo"); }
            return l.ToArray();
        }


        internal static string[] HandTags(HeldItem held)
        {
            WeaponSpec w = held != null ? held.Weapon : null;
            if (w != null && held.Jammed) return new[] { "button:unjam" }.Concat(GunTags(w)).ToArray();
            return w == null ? new string[0] : w.IsGun ? GunTags(w) : new[] { "item:" + w.Id, "kind:melee" };
        }

        private static string[] GunTags(WeaponSpec w)
        {
            return new[] { "item:" + w.Id, "gun_class:" + GunClassDef.Names[(int)w.Kind], "kind:gun" };
        }



        internal static bool Offers(string[] tags) { return ModSettings.PonderHint && Ponders.For(tags).Count > 0; }
        internal static bool Offers(List<PonderDef> list) { return ModSettings.PonderHint && list.Count > 0; }

        internal static string Hint { get { return Loc.T("nightrun.ponder.hint", KeyBinds.Name(KeyBinds.Ponder)); } }

        private static GameItem _tipItem;
        private static bool _tipHas;


        internal static bool Filling { get { return _held > 0f; } }


        internal static void Tip(RichTextBuilder b, GameItem item)
        {
            if (!ReferenceEquals(item, _tipItem)) { _tipItem = item; _tipHas = Ponders.For(TagsOf(item)).Count > 0; }
            if (!_tipHas || !ModSettings.PonderHint) return;
            b.AddLine(Hint, color: RenderHandler.ColorPalette.Gray);
            if (_held > 0f && ReferenceEquals(item, _at)) b.AddProgressBar(_held / HoldTime, BarLength, RenderHandler.ColorPalette.White, RenderHandler.ColorPalette.Gray).NextLine();
        }

        private static GameObject _plate;
        private static UiButton _plateFor;
        private static HoldBar _plateBar;

        private static void Plate()
        {
            var b = _at as UiButton;
            if (b != null && (_list.Count == 0 || !ModSettings.PonderHint || PonderView.IsOpen)) b = null;
            if (!ReferenceEquals(b, _plateFor) || b != null && _plate == null)
            {
                if (_plate != null) UnityEngine.Object.Destroy(_plate);
                _plate = null;
                _plateFor = b;
                if (b != null) MakePlate(b);
            }
            if (_plate != null) _plateBar.Set(_held / HoldTime);
        }

        private static void MakePlate(UiButton b)
        {
            RectTransform root = Ui.TopLayer("nightrun_ponder_hint", out _plate);
            const float size = 16f, h = 34f;
            float w = Mathf.Ceil(Ui.TextW(Hint, size)) + 24f;
            var rt = (RectTransform)b.transform;
            Vector3 at = root.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
            float x = SideCol.SlabLeft - 32f - w, y = 540f - at.y - h / 2f;
            float barTop;
            if (BattleView.BarTopScreenY(out barTop)) y = Mathf.Min(y, 540f - root.InverseTransformPoint(new Vector3(0f, barTop, 0f)).y - h - 4f);
            Ui.Box(root, x, y, w, h, Ui.PanelDark);
            Ui.Frame(root, x, y, w, h, 2f, Ui.CyanDim);
            Ui.Text(root, x, y, w, h - 4f, size, TextAlignmentOptions.Center, Ui.Dim, Hint).enableWordWrapping = false;
            _plateBar = new HoldBar(root, x, y + h, w);
        }




        private static bool Free
        {
            get
            {
                return !PonderView.IsOpen && !KeyBindHelper.SuppressHotkeys && !StoreUIManager.IsAnyTyping() && !BattleView.RealInputBlocked && !BattleView.Playing && !AskQueue.IsOpen && !GameBridge.VanillaModalOpen()
                    && !DragWatch.Dragging();
            }
        }

        internal static void Tick()
        {
            Turn(Pointing());
            bool own = _at != null && _list.Count > 0;
            string card = own ? null : BattleView.PonderCard;
            List<PonderDef> cards = card != null && KeyBinds.Held(KeyBinds.Ponder) ? Learn.PondersOf(card) : null;
            if ((own || cards != null && cards.Count > 0) && Free && KeyBinds.Held(KeyBinds.Ponder)) _held += Time.unscaledDeltaTime;
            else _held = 0f;
            BattleView.CardPonderBar(own ? 0f : _held / HoldTime);
            if (_held >= HoldTime)
            {
                _held = 0f;
                if (own)
                {
                    PonderView.Open(_list, 0, "指着" + string.Join("、", TagsOf(_at)));
                }
                else PonderView.Open(cards, 0, "情境卡 " + card);
            }
            Plate();
            BattleView.PonderBar(own && _at is string[] ? _held / HoldTime : 0f);
        }
    }


    internal struct HoldBar
    {
        private readonly RectTransform _rt;
        private readonly float _w;


        public HoldBar(RectTransform parent, float x, float bottom, float w)
        {
            _rt = Ui.Box(parent, x, bottom - 4f, 0f, 4f, Ui.Cyan).rectTransform;
            _w = w;
        }


        public void Set(float fill) { if (_rt != null) _rt.sizeDelta = new Vector2(_w * Mathf.Clamp01(fill), 4f); }
    }

    internal sealed class PonderTicker : MonoBehaviour
    {
        private void Update() { ProbeLog.Try("思索：按住", PonderHold.Tick); }
    }
}
