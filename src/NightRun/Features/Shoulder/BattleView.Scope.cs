using NightRun.Rules;
using UnityEngine;

namespace NightRun
{
    internal static partial class BattleView
    {




        private sealed partial class StrikeView
        {
            private const float ScopeTimes = 1.6f, HitStop = 0.1f;
            private const float ScopeRadius = 126f, ScopeFrom = 58f, ScopeTick = 14f;
            private const float KickFor = 0.3f, KickHigh = 14f;
            private static readonly Vector2 ScopeMid = new Vector2(0f, 6f), ScopeMouth = new Vector2(0f, -140f), SlideOff = new Vector2(-150f, -130f);

            private float _zoom, _hitStop;
            private StrikeInk _scope;

            private bool Scoped { get { return _ask.Shoulder && _ask.Rooms == null && _ask.Rings.Count > 0 && _b.MyHand(_ask.Hand).Weapon.Kind == GunKind.Sniper; } }

            private float Opened { get { return !Scoped ? 0f : Ease(_zoom) * (_stage == Stage.Out && !_move.Fades ? Mathf.Clamp01(1f - _t / (OutFor * 0.3f)) : 1f); } }

            private bool Zooming { get { return Scoped && _zoom < 1f; } }

            private bool Kicking { get { return Scoped && _fireAt >= 0f && _fireAt < KickFor; } }


            private void Zoomed(ref Shot3D s)
            {
                float e = Opened;
                if (e <= 0f) return;
                float one;
                On(s, Stands(PosOf(_ask.Rings[0].TargetId)), out one);
                float z = Mathf.Lerp(1f, Mathf.Clamp(96f / one, 1f, ScopeTimes), e);
                Vector2 m = RingMid(s, _ask.Rings[0]) * _scene.Scale, want = Vector2.Lerp(m, ScopeMid * _scene.Scale, e);
                Vector2 grown = (m - s.Shift) * z + s.Shift;
                s.Ppu *= z;
                s.Shift += want - grown;
            }


            private void ZoomStep(float dt)
            {
                if (!Zooming || _stage != Stage.Hold) return;
                _zoom = Mathf.Min(1f, _zoom + dt / _move.PushFor);
                _hold = Hold(0f);
                _paintAge = 0f;
                if (_zoom >= 1f) { _sightAge = 0.27f; Tell(); }
            }

            private void Kick(ref Shot3D h)
            {
                if (Kicking) h.Shift.y += KickHigh * _scene.Scale * Mathf.Sin(Mathf.PI * Mathf.Sqrt(_fireAt / KickFor));
            }


            private Vector2 Mouth() { return Vector2.Lerp(WithGun(_nearShot.Muzzle), ScopeMouth, Opened); }


            private void DrawScope()
            {
                if (_scope != null) _scope.Wipe();
                float shown = Opened;
                if (shown <= 0f) return;
                if (_scope == null)
                {
                    RectTransform rect = Centered("scope");
                    rect.SetSiblingIndex(_fire.rectTransform.GetSiblingIndex() + 1);
                    _scope = rect.gameObject.AddComponent<StrikeInk>();
                    _scope.raycastTarget = false;
                }
                Shade(shown);
                Color dark = Ink, light = White;
                dark.a = 0.8f * shown; light.a = 0.85f * shown;
                foreach (Vector2 way in Four)
                {
                    Vector2 over = new Vector2(-way.y, way.x);
                    _scope.Line(ScopeMid + way * (ScopeFrom - 1f), ScopeMid + way * ScopeRadius, 3f, 3f, dark);
                    for (float at = ScopeFrom; at < ScopeRadius; at += ScopeTick) Notch(way, over, at, at == ScopeFrom ? 6f : 4f, 3f, dark);
                    _scope.Line(ScopeMid + way * ScopeFrom, ScopeMid + way * ScopeRadius, 1f, 1f, light);
                    for (float at = ScopeFrom; at < ScopeRadius; at += ScopeTick) Notch(way, over, at, at == ScopeFrom ? 5f : 3f, 1f, light);
                }
            }

            private void Notch(Vector2 way, Vector2 over, float at, float half, float thick, Color c)
            {
                _scope.Line(ScopeMid + way * at - over * half, ScopeMid + way * at + over * half, thick, thick, c);
            }


            private void Shade(float shown)
            {
                float right = _wide / 2f, high = 135f;
                var turns = new System.Collections.Generic.List<float>();
                for (int i = 0; i <= 120; i++) turns.Add(i * Mathf.PI * 2f / 120f);
                foreach (Vector2 corner in new[] { new Vector2(-right, -high), new Vector2(right, -high), new Vector2(-right, high), new Vector2(right, high) })
                    turns.Add(Mathf.Repeat(Mathf.Atan2(corner.y - ScopeMid.y, corner.x - ScopeMid.x), Mathf.PI * 2f));
                turns.Sort();
                System.Func<Vector2, Vector2> edge = d => ScopeMid + d * Mathf.Min(
                    d.x > 0f ? (right - ScopeMid.x) / d.x : d.x < 0f ? (-right - ScopeMid.x) / d.x : float.MaxValue,
                    d.y > 0f ? (high - ScopeMid.y) / d.y : d.y < 0f ? (-high - ScopeMid.y) / d.y : float.MaxValue);
                Color shade = Ink, rim = Ink, glint = White;
                shade.a = 0.72f * shown; rim.a = shown; glint.a = 0.25f * shown;
                for (int i = 0; i + 1 < turns.Count; i++)
                {
                    Vector2 a = new Vector2(Mathf.Cos(turns[i]), Mathf.Sin(turns[i])), b = new Vector2(Mathf.Cos(turns[i + 1]), Mathf.Sin(turns[i + 1]));
                    _scope.Put(ScopeMid + a * ScopeRadius, ScopeMid + b * ScopeRadius, edge(b), edge(a), shade);
                }
                _scope.Ring(ScopeMid, ScopeRadius, ScopeRadius + 6f, rim);
                _scope.Ring(ScopeMid, ScopeRadius - 1f, ScopeRadius, glint);
            }
        }
    }
}
