using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal sealed partial class PonderView : ModalBox
    {
        private const float Dim = 0.96f, Scale = 1.5f;
        private const int Order = 950;
        private static readonly Rect Track = new Rect(410f, 688f, 460f, 8f);

        private static PonderView _open;
        internal static bool IsOpen { get { return _open != null; } }

        private List<PonderDef> _list;
        private int _at;
        private RectTransform _root, _stage, _toc, _rimRoot;
        private UiButton _title;
        private bool _ranBefore;
        private PonderFilm _film;
        private PonderScene _scene;
        private PonderPaint _paint, _rim;
        private UiButton _pause, _prev, _next, _again;
        private float _t;
        private bool _run = true;


        internal static void Open(List<PonderDef> list, int at, string why)
        {
            if (_open != null) return;
            ProbeLog.Line("[思索] 打开：" + why + "，" + list.Count + " 段，从 " + list[at].Id + " 起");
            _open = Raise<PonderView>("nightrun_ponder", Dim, "思索", (box, root) =>
            {
                box._list = new List<PonderDef>(list);
                box.Build(root);
                box.Go(at);
            });
            ProbeLog.Flush();
        }

        internal static void Close() { if (_open != null) _open.Shut(); }

        protected override void Gone() { _open = null; }

#if !NR_RELEASE
        internal static float DevTime { get { return _open._t; } set { _open._t = value; _open._run = false; } }
        internal static bool DevRunning { get { return _open._run; } }
        internal static PonderFilm DevFilm { get { return _open._film; } }
        internal static string DevId { get { return _open._list[_open._at].Id; } }
#endif

        private void Build(RectTransform root)
        {
            var own = root.gameObject.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = Order;
            own.additionalShaderChannels = root.parent.GetComponentInParent<Canvas>().additionalShaderChannels;
            root.gameObject.AddComponent<GraphicRaycaster>();
            Ui.Box(root, 0f, 0f, 560f * Scale, 134f * Scale, Color.black);
            _root = Ui.Rect(root, "ponder", 0f, 0f, PonderPaint.W, PonderPaint.H);
            _root.localScale = new Vector3(Scale, Scale, 1f);
            _rimRoot = Ui.Rect(_root, "rim", 0f, 0f, PonderPaint.W, PonderPaint.H);
            _rim = new PonderPaint(_rimRoot);
            Image bar = Ui.Box(_root, Track.x, Track.y - 10f, Track.width, 28f, Color.clear, true);
            bar.gameObject.AddComponent<PonderTrack>().Seek = Seek;
            _pause = Key(410f, 84f, "nightrun.ponder.pause", Pause);
            _prev = Key(502f, 84f, "nightrun.ponder.prev", () => Go(_at - 1));
            Key(594f, 92f, "nightrun.ponder.close", Shut);
            _next = Key(694f, 84f, "nightrun.ponder.next", () => Go(_at + 1));
            _again = Key(786f, 84f, "nightrun.ponder.replay", Replay);
        }

        private UiButton Key(float x, float w, string key, Action click)
        {
            UiButton b = Ui.Button(_root, x, 636f, w, 38f, Loc.T(key), 17f, click);
            b.Label.enableAutoSizing = true;
            b.Label.fontSizeMin = 10f;
            b.Label.fontSizeMax = 17f;
            return b;
        }




        private void Go(int i)
        {
            if (i < 0 || i >= _list.Count) return;
            Fold();
            PonderShow show = PonderStage.Run(_list[i], RunSession.Config);
            if (show.Problem != null)
            {
                _list.RemoveAt(i);
                if (_list.Count == 0) Shut(); else Go(Math.Min(i, _list.Count - 1));
                return;
            }
            _at = i;
            Title();
            Side();
            if (_stage != null) Destroy(_stage.gameObject);
            _stage = Ui.Rect(_root, "stage", 0f, 0f, PonderPaint.W, PonderPaint.H);
            _stage.SetAsFirstSibling();
            _film = new PonderFilm(show);
            _paint = new PonderPaint(_stage);
            _scene = new PonderScene(_film, _paint);
            _t = -_scene.Lead;
            _run = true;
        }



        private static float PlateW(Sprite icon) { return Mathf.Clamp(56f * icon.rect.width / icon.rect.height, 56f, 128f) + 8f; }


        private void Title()
        {
            if (_title != null) Destroy(_title.gameObject);
            PonderDef d = _list[_at];
            float w = 6f + PlateW(Icon(d)) + 14f + Mathf.Max(Ui.TextW(Loc.T(d.Title), 23f), Ui.TextW(Loc.T("nightrun.ponder.word"), 16f) + 16f) + 14f;
            _title = Ui.Button(_root, 34f, 30f, Mathf.Ceil(w), 76f, "", 17f, OpenIndex);
            _title.Rest = Color.clear;
            _title.DevName = "思索目录";
            _title.Apply();
            _title.transform.SetSiblingIndex(_rimRoot.GetSiblingIndex());
        }

        private bool Ended { get { return _t >= _film.Length; } }

        private void Replay() { _t = 0f; _run = true; }
        private void Pause() { if (!Ended) _run = !_run; }


        private void Seek(float share)
        {
            float t = share * _film.Length, near = 10f / Track.width * _film.Length;
            float tick = _film.Ticks.Find(k => Mathf.Abs(k - t) <= near);
            _t = tick > 0f ? tick : t;
            _run = true;
        }

        protected override void Keys()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (_toc != null || _trail.Count > 0) Back(); else Shut(); return; }
            if (Input.GetKeyDown(KeyCode.Backspace)) { Back(); return; }
            if (_toc != null) return;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) Go(_at - 1);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) Go(_at + 1);
            else if (Input.GetKeyDown(KeyCode.S)) Replay();
            else if (Input.GetKeyDown(KeyCode.Space)) Pause();
        }



        protected override void Tick()
        {
            if (_run)
            {
                float was = _t;
                _t = Mathf.Min(_film.Length, _t + Mathf.Min(0.1f, Time.unscaledDeltaTime));
                foreach (KeyValuePair<float, Action> s in _film.Sounds) if (s.Key >= was && s.Key < _t) s.Value();
            }
            _paint.Begin();
            _scene.Draw(_t);
            _paint.End();
            Rim();
        }

        private void Rim()
        {
            _rim.Begin();
            Sprite icon = Icon(_list[_at]);
            float plate = PlateW(icon), x = 40f + plate + 14f;
            _rim.Plate(new Rect(40f, 36f, plate, 64f), Ui.Panel, Ui.Cyan);
            _rim.Picture(new Rect(44f, 40f, plate - 8f, 56f), icon, Color.white);
            _rim.Text(new Rect(x, 38f, 300f, 26f), 16f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.ponder.word"));
            _rim.Picture(new Rect(x + 40f, 43f, 16f, 16f), Art.Get("nr_icon_face_d"), Ui.Dim);
            _rim.Text(new Rect(x, 62f, 420f, 36f), 23f, TextAlignmentOptions.Left, Ui.Ink, Loc.T(_list[_at].Title));
            if (_list.Count > 1) _rim.Text(new Rect(1100f, 38f, 140f, 28f), 18f, TextAlignmentOptions.Right, Ui.Dim, (_at + 1) + " / " + _list.Count);
            _rim.Plate(new Rect(Track.x - 1f, Track.y - 1f, Track.width + 2f, Track.height + 2f), Ui.PanelDark, Ui.CyanDim, 1f);
            _rim.Box(Track.x, Track.y, Track.width * Mathf.Max(0f, _t) / _film.Length, Track.height, Ui.Cyan);
            foreach (float k in _film.Ticks) _rim.Box(Track.x + Track.width * k / _film.Length - 1f, Track.y - 3f, 3f, 14f, _t >= k ? Ui.Cyan : Ui.Dim);
            bool more = _at + 1 < _list.Count, flash = Ended && more && Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;
            if (Ended && more) _rim.Text(new Rect(890f, 638f, 360f, 34f), 17f, TextAlignmentOptions.Left, Ui.Warn, Loc.T("nightrun.ponder.coming", Loc.T(_list[_at + 1].Title)));
            _rim.End();
            Look(_pause, Loc.T(_run || Ended ? "nightrun.ponder.pause" : "nightrun.ponder.resume"), !Ended, false);
            Look(_prev, null, _at > 0, false);
            Look(_next, null, more, flash);
            Look(_again, null, true, false);
        }


        private static Sprite Icon(PonderDef d)
        {
            return Icon(d.Icon ?? Array.Find(d.On, on => on.StartsWith("item:"))?.Substring("item:".Length));
        }

        private static Sprite Icon(string name)
        {
            if (name != null && name.StartsWith("nr_icon_")) return Art.Get(name);
            return ItemPicture(name) ?? ItemPicture(Handbook.Id);
        }

        private static readonly Dictionary<string, Sprite> _pictures = new Dictionary<string, Sprite>();


        private static Sprite ItemPicture(string item)
        {
            Sprite s;
            if (item == null) return null;
            if (_pictures.TryGetValue(item, out s)) return s;
            Sprite whole = BattleView.FlyIcon(item);
            Pix p = whole != null ? HeldDownscale.SpritePixels(whole) : null;
            return _pictures[item] = p != null ? Bright(p).ToSprite(false) : whole;
        }

        private static Pix Bright(Pix p)
        {
            int left = p.W, top = p.H, right = 0, bottom = 0;
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++)
                    if (p.Get(x, y).a > 0) { left = Math.Min(left, x); top = Math.Min(top, y); right = Math.Max(right, x); bottom = Math.Max(bottom, y); }
            if (right < left) return p;
            var o = new Pix(right - left + 1, bottom - top + 1);
            for (int y = 0; y < o.H; y++)
                for (int x = 0; x < o.W; x++)
                {
                    Color32 c = p.Get(left + x, top + y);
                    o.Set(x, y, new Color32(Lift(c.r), Lift(c.g), Lift(c.b), c.a));
                }
            return o;
        }

        private static byte Lift(byte v) { return (byte)Mathf.RoundToInt(255f * Mathf.Pow(v / 255f, 0.6f)); }

        private static void Look(UiButton b, string label, bool usable, bool primary)
        {
            if (b.Usable != usable || b.Primary != primary || label != null && b.Label.text != label) b.Set(label, usable, primary);
        }
    }


    internal sealed class PonderTrack : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        internal Action<float> Seek;
        public void OnPointerDown(PointerEventData e) { To(e); }
        public void OnDrag(PointerEventData e) { To(e); }

        private void To(PointerEventData e)
        {
            if (BattleView.BlockClick("进度条")) return;
            var rt = (RectTransform)transform;
            Vector2 at;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out at)) Seek(Mathf.Clamp01((at.x - rt.rect.x) / rt.rect.width));
        }
    }
}
