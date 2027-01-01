using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal sealed class FigureLies : MonoBehaviour
    {
        private FigureLook _look; private MotionDef _fall; private bool _left; private Vector2 _foot; private float _unit;

        internal void Set(FigureLook look, MotionDef fall, bool left, Vector2 foot, float unit) { _look = look; _fall = fall; _left = left; _foot = foot; _unit = unit; }


        internal void Turned(float yaw, out Sprite sprite, out Rect box)
        {
            var view = new FigureView(Heading - yaw);
            FigureCel c = Lying(view);
            sprite = c.Sprite;
            box = FigureActor.Box(c, view.Flip, _foot, _unit, 0f);
        }


        internal void WarmTurn(Queue<Action> jobs, float lo, float hi)
        {
            foreach (FigureView v in FigureView.Between(Heading - hi, Heading - lo)) { FigureView view = v; jobs.Enqueue(() => Lying(view)); }
        }

        private double Heading { get { return _left ? 180 : 0; } }
        private FigureCel Lying(FigureView view) { return _look.Cel(_fall, _fall.Frames - 1, view, -1, null); }
    }





    internal sealed class FigureActor : MonoBehaviour
    {
        private FigureLook _look;

        private MotionDef _motion;
        private float _clock, _walk;

        private float _slow = 1f;

        private bool _turned, _stay;
        private double _angle;
        private Dir _dir;
        private int _hand = -1, _frame;
        private FigureItem _held;
        private Action _flash;
        private Vector2 _was;
        private FigurePosture _posture;

        private double? _point;
        private bool _lowered;

        private Image _body, _rim;
        private FigureCel _drawn;
        private bool _flipped;

        private Vector2 _foot;
        private float _unit;

        internal FigureLook Look { get { return _look; } }


        internal static float Breath(int id) { return id * 7 % 24 * MotionDef.FrameTime; }

        internal static FigureActor On(RectTransform obj, int id)
        {
            FigureActor a = obj.gameObject.AddComponent<FigureActor>();
            a._clock = Breath(id);
            return a;
        }


        internal void Show(FigureLook look, Dir dir, Image body, Image rim, Vector2 foot, float unit, FigurePosture posture)
        {
            if (_look != null && _look.Parts.Bones != look.Parts.Bones) Rest();
            _look = look; _body = body; _rim = rim; _foot = foot; _unit = unit; _posture = posture; _drawn = null;
            if (dir != _dir && Mathf.Abs(Mathf.DeltaAngle((float)_angle, (float)FigureView.Of(dir))) > 67.5f) _turned = false;
            _dir = dir;
            Paint();
        }


        internal void Play(MotionDef m, double? angle = null, int hand = -1, FigureItem held = null, Action flash = null, bool stay = false, float slow = 1f, float walk = 0f)
        {
            if (m == null) return;
            _slow = slow;
            _motion = m; _clock = 0f; _walk = walk; _frame = 0; _hand = hand; _held = held; _flash = flash; _stay = stay;
            if (angle != null) { _angle = angle.Value; _turned = walk <= 0f; }
            Paint();
            Flash(0);
        }


        internal void Walk(float seconds, Vector2 v)
        {
            MotionDef m = _look.Walk;
            if (m == null) return;
            Play(m, FigureView.Of(v), walk: seconds);
            _was = ((RectTransform)transform).anchoredPosition;
        }

        internal void Point(double? angle) { if (angle != _point) { _point = angle; Paint(); } }

        internal void Lower(bool lowered) { if (lowered != _lowered) { _lowered = lowered; _drawn = null; Paint(); } }

        private bool Idle { get { return _motion == null || _motion.Adds; } }

#if !NR_RELEASE

        internal void DevStill() { Rest(); _turned = false; _drawn = null; Paint(); }
#endif

        internal void Rest() { _slow = 1f; _motion = null; _held = null; _flash = null; _hand = -1; _clock = 0f; _walk = 0f; _stay = false; }


        internal void Warm(Queue<Action> jobs, MotionDef m, double? angle, int hand, float yaw, bool? crouch = null)
        {
            FigureLook look = _look; FigurePosture posture = PostureIn(crouch);
            var view = new FigureView((angle ?? Faces) - yaw);
            if (m == look.Fire) jobs.Enqueue(() => look.Cel(m, 0, view, hand, null, _posture, true));
            Frames(jobs, m, view, hand, posture);
            if (m == look.Fire || posture.Hurt) return;
            posture.Hurt = true;
            Frames(jobs, m, view, hand, posture);
        }

        private void Frames(Queue<Action> jobs, MotionDef m, FigureView view, int hand, FigurePosture posture)
        {
            FigureLook look = _look;
            for (int i = 0; i < m.Frames; i++) { int frame = i; jobs.Enqueue(() => look.Cel(m, frame, view, hand, null, posture)); }
        }


        internal void WarmTurn(Queue<Action> jobs, float lo, float hi, bool? crouch)
        {
            FigureLook look = _look; FigurePosture posture = PostureIn(crouch);
            bool point = Points, rim = _rim != null;
            foreach (FigureView v in FigureView.Between(Heading - hi, Heading - lo))
                for (int i = 0; i < look.Stand.Frames; i++)
                {
                    FigureView view = v; int frame = i;
                    jobs.Enqueue(() => { FigureCel c = look.Cel(look.Stand, frame, view, -1, null, posture, point); if (rim) c.Rimmed(); });
                }
        }


        private bool Points { get { return Idle && _point != null; } }

        private double Faces { get { return _turned || Walks ? _angle : FigureView.Of(_dir); } }

        private double Heading { get { return Points ? _point.Value : Faces; } }


        internal Vector2? Muzzle(MotionDef m, double angle, int hand)
        {
            var view = new FigureView(angle);
            return MuzzleOf(_look, m, view, hand, _posture, Foot(view), _unit);
        }


        internal static Vector2? MuzzleOf(FigureLook look, MotionDef m, FigureView view, int hand, FigurePosture posture, Vector2 foot, float unit)
        {
            FigureShot s = look.Cel(m, 0, view, hand, null, posture, true).Shot;
            double[] at = look.Second(hand) && s.Muzzle2 != null ? s.Muzzle2 : s.Muzzle;
            if (at == null) return null;
            return foot + new Vector2((float)(view.Flip ? -at[0] : at[0]), (float)at[1] - Figure.Ground) * unit;
        }


        private Vector2 Foot(FigureView view)
        {
            if (_walk > 0f) return _foot;
            Vector2 tucked = Tucked(_foot, _unit, view, _posture);
            return _stay ? Vector2.Lerp(_foot, tucked, _look.PostureLeft(_motion, _frame)) : tucked;
        }


        internal static Vector2 Tucked(Vector2 foot, float unit, FigureView view, FigurePosture posture)
        {
            int dx, dy;
            posture.Offset(view.Facing == Facings.Side, out dx, out dy);
            return foot + new Vector2(dx, dy) * unit;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * BattleView.Speed;
            _clock += dt / _slow;
            if (_walk > 0f)
            {
                Vector2 now = ((RectTransform)transform).anchoredPosition, d = now - _was;
                _was = now;
                if (d.sqrMagnitude > 0.01f) _angle = FigureView.Of(new Vector2(d.x, -d.y));

                Motion mover = GetComponent<Motion>();
                if (mover != null && mover.WalkLeft > 0f) _walk = mover.WalkLeft;
                else if ((_walk -= dt) <= 0f) Rest();
            }
            else if (_motion != null && !_stay && _clock >= _motion.Seconds) Rest();
            int was = _frame, at = (_motion ?? _look.Stand).FrameAt(_clock);
            Paint();
            if (_motion != null) for (int f = was + 1; f <= at; f++) Flash(f);
        }

        private void Flash(int frame) { if (_flash != null && Array.IndexOf(_motion.Flash, frame) >= 0) _flash(); }

        private void Paint()
        {
            _frame = (_motion ?? _look.Stand).FrameAt(_clock);
            FigureView view;
            FigureCel c = Seen(0f, null, out view);
            if (_body == null || c == _drawn && view.Flip == _flipped) return;
            _drawn = c; _flipped = view.Flip;
            Place(c, view.Flip, Foot(view), _unit, _body, _rim);
        }


        private FigureCel Seen(float yaw, bool? crouch, out FigureView view)
        {
            view = new FigureView(Heading - yaw);
            return _look.Cel(_motion ?? _look.Stand, _frame, view, _hand, _held, PostureIn(crouch), Points);
        }


        private FigurePosture PostureIn(bool? crouch)
        {
            FigurePosture p = crouch == null ? _posture : _look.In3D(_posture, crouch.Value);
            p.Lowered = _lowered;
            return p;
        }

        internal bool Walks { get { return _walk > 0f; } }

        internal Vector2 Tuck { get { return Foot(new FigureView(Heading)) - _foot; } }


        internal bool Turned(Graphic image, float yaw, bool? crouch, out Sprite sprite, out Rect box)
        {
            sprite = null; box = default(Rect);
            if (image != _body && image != _rim) return false;
            FigureView view;
            FigureCel c = Seen(yaw, crouch, out view);
            sprite = image == _rim ? c.Rim : c.Sprite;
            box = Box(c, view.Flip, _foot, _unit, image == _rim ? _unit : 0f);
            return true;
        }


        internal static Rect Box(FigureCel c, bool flip, Vector2 foot, float unit, float edge)
        {
            float mid, top;
            Spot(c, flip, foot, unit, out mid, out top);
            float w = (c.Shot.Pix.W * unit + 2f * edge) * (flip ? -1f : 1f);
            return new Rect(mid - w / 2f, top - edge, w, c.Shot.Pix.H * unit + 2f * edge);
        }

        private static void Spot(FigureCel c, bool flip, Vector2 foot, float unit, out float mid, out float top)
        {
            mid = foot.x + (c.Shot.X + c.Shot.Pix.W / 2f) * unit * (flip ? -1f : 1f);
            top = foot.y + (c.Shot.Y - Figure.Ground) * unit;
        }


        internal static void Place(FigureCel c, bool flip, Vector2 foot, float unit, Image body, Image rim)
        {
            Pix p = c.Shot.Pix;
            float mid, top;
            Spot(c, flip, foot, unit, out mid, out top);
            Put(body, c.Sprite, mid, top, p.W * unit, p.H * unit, flip);
            if (rim != null) Put(rim, c.Rim, mid, top - unit, (p.W + 2) * unit, (p.H + 2) * unit, flip);
        }

        private static void Put(Image img, Sprite s, float mid, float top, float w, float h, bool flip)
        {
            img.sprite = s;
            RectTransform rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(mid, -top);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
        }
    }
}
