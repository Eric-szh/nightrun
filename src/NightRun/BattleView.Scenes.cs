using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{




    internal static partial class BattleView
    {
        private const float DoorOpens = 0.15f, WalkFrom = 0.1f, WalkFor = 0.35f, NameFrom = 0.1f, EnterFor = 1f;
        private const float LastFallFor = 0.4f, ClearedHold = 0.9f;


        private static float _enterT = -1f;
        private static RectTransform _enterDoor, _enterClip;
        private static RectTransform _leafA, _leafB;
        private static Vector2 _leafWay, _enterFrom;
        private static bool _enterNamed;


        private static bool StartEntrance()
        {
            if (!FeelOn || _playing || _b.IsOver || FastNow || ModSettings.SkipReveal || RealInputBlocked) return false;
            ProbeLog.Line("[开场] 进房：" + _title);
            _enterT = 0f;
            _enterNamed = false;
            _enterFrom = Vector2.zero;
            _leafA = _leafB = null;

            if (!_b.Corridor && _b.Hero.Pos == _b.Entry)
            {
                Pos at = _b.Entry;
                Vector2 outward = at.X == 0 ? Vector2.left : at.X == _b.Grid.W - 1 ? Vector2.right : at.Y == 0 ? Vector2.up : Vector2.down;
                _enterFrom = outward * _cell;
                EntryDoorUp(at, outward);
            }
            EntranceApply();
            return true;
        }


        private static void EntryDoorUp(Pos at, Vector2 outward)
        {
            SiteDef site = SceneSite;
            string[] door = site != null ? site.EntryDoorIn(RunSession.ZoneNow) : new[] { "slide" };
            if (door[0] == "none") return;
            bool side = outward.x != 0f;
            string key = door.Length == 2 ? door[side ? 0 : 1] : side ? "nr_door_side" : "nr_door";
            Sprite art = Art.Get(key);
            if (art == null) return;

            Rect leaf = side ? new Rect(48f / 144f, 15f / 144f, 54f / 144f, 114f / 144f) : new Rect(22f / 144f, 64f / 210f, 100f / 144f, 102f / 210f);
            float w = _cell, h = _cell * art.rect.height / art.rect.width;
            float x = _ox + at.X * _cell + outward.x * _cell * (1f - leaf.width) / 2f;
            float y = side ? _oy + at.Y * _cell - _cell * 0.45f : _oy + at.Y * _cell + _cell - h + outward.y * -_cell * 0.5f;
            _enterDoor = Ui.Rect(_fxLayer, "entry_door", x, y, w, h);
            var area = new Rect(leaf.x * w, leaf.y * h, leaf.width * w, leaf.height * h);
            Vector2 half = side ? new Vector2(area.width, area.height / 2f) : new Vector2(area.width / 2f, area.height);
            _leafWay = side ? new Vector2(0f, half.y) : new Vector2(-half.x, 0f);
            _leafA = DoorLeafUp(art, new Rect(area.x, area.y, half.x, half.y), w, h);
            _leafB = DoorLeafUp(art, new Rect(area.x + (side ? 0f : half.x), area.y + (side ? half.y : 0f), half.x, half.y), w, h);
        }


        private static RectTransform DoorLeafUp(Sprite art, Rect clip, float w, float h)
        {
            RectTransform box = Ui.Rect(_enterDoor, "leaf", clip.x, clip.y, clip.width, clip.height);
            box.gameObject.AddComponent<RectMask2D>();
            Image img = Ui.Box(box, -clip.x, -clip.y, w, h, WallTopTintLight * Ambient);
            img.sprite = art;
            img.raycastTarget = false;
            return img.rectTransform;
        }


        private static void EntranceApply()
        {
            if (_leafA != null)
            {

                float open = Mathf.Clamp01(_enterT / DoorOpens);
                RectTransform a = _leafA, b = _leafB;
                Vector2 rest = -((RectTransform)a.parent).anchoredPosition;
                a.anchoredPosition = rest + _leafWay * open;
                b.anchoredPosition = -((RectTransform)b.parent).anchoredPosition - _leafWay * open;
                if (open >= 1f) { UnityEngine.Object.Destroy(_enterDoor.gameObject); _leafA = _leafB = null; }
            }
            float u = Mathf.Clamp01((_enterT - WalkFrom) / WalkFor);
            RectTransform obj, over;
            if (_enterFrom != Vector2.zero && _uObj.TryGetValue(Battle.HeroId, out obj) && obj != null)
            {
                if (u < 1f) ClipAtRoom(obj);
                obj.anchoredPosition = _enterFrom * (1f - u);
                if (_uOver.TryGetValue(Battle.HeroId, out over) && over != null) Show(over, u >= 1f);
            }

            Show(_rangeLayer, u >= 1f);
            Show(_squadMarks, u >= 1f);
        }


        private static CanvasGroup Show(RectTransform r, bool shown)
        {
            if (r == null) return null;
            CanvasGroup g = r.GetComponent<CanvasGroup>();
            if (g == null) g = r.gameObject.AddComponent<CanvasGroup>();
            g.alpha = shown ? 1f : 0f;
            return g;
        }


        private static void ClipAtRoom(RectTransform obj)
        {
            if (_enterClip != null) return;
            float x = _ox, y = _oy - _cell * 2f;
            _enterClip = Ui.Rect(obj.parent, "entry_clip", x, y, _b.Grid.W * _cell, (_b.Grid.H + 2) * _cell);
            _enterClip.gameObject.AddComponent<RectMask2D>();
            _enterClip.SetSiblingIndex(obj.GetSiblingIndex());
            Ui.Rect(_enterClip, "back", -x, -y, CanvasW, CanvasH);
            obj.SetParent(_enterClip.GetChild(0), false);
        }

        private static void Unclip()
        {
            if (_enterClip == null) return;
            RectTransform obj;
            if (_uObj.TryGetValue(Battle.HeroId, out obj) && obj != null && obj.parent.parent == _enterClip)
            {
                obj.SetParent(_enterClip.parent, false);
                obj.SetSiblingIndex(_enterClip.GetSiblingIndex());
            }
            UnityEngine.Object.Destroy(_enterClip.gameObject);
            _enterClip = null;
        }


        private static void ScenesTick()
        {
            PushTick(Time.unscaledDeltaTime * Speed);
            if (_enterT < 0f) return;
            float was = _enterT;
            _enterT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (was < WalkFrom && _enterT >= WalkFrom)
            {
                FigureActor a = ActorOf(Battle.HeroId);
                if (a != null && _enterFrom != Vector2.zero) a.Walk(WalkFor * Speed, new Vector2(-_enterFrom.x, -_enterFrom.y));
            }
            if (!_enterNamed && _enterT >= NameFrom) { _enterNamed = true; WideBanner(_title, EnterFor - NameFrom - 0.35f); }
            if (_enterT >= EnterFor) { EndEntrance(); return; }
            EntranceApply();
        }


        private static void EndEntrance()
        {
            bool early = _enterT < EnterFor;
            DropEntrance();
            if (early) DropWideBanner();
            AfterEntrance();
        }


        private static void DropEntrance()
        {
            if (_enterT < 0f) return;
            _enterT = WalkFrom + WalkFor;
            EntranceApply();
            _enterT = -1f;
            Unclip();
            if (_enterDoor != null) UnityEngine.Object.Destroy(_enterDoor.gameObject);
            _leafA = _leafB = null;
        }

        private static void AfterEntrance()
        {
            StartIntro();
            if (!_playing && !_b.IsOver && !_introOn) Banner(true);
        }




        private static float _clearedUntil;


        private static bool LastFall(int index)
        {
            if (IsAllyId(_queue[index].UnitId)) return false;
            for (int i = index + 1; i < _queue.Count; i++)
            {
                if (_queue[i].Type == EventType.Cleared) return true;
                EventType t = _queue[i].Type;
                if ((t == EventType.UnitDown || t == EventType.Surrendered || t == EventType.Fled) && !IsAllyId(_queue[i].UnitId)) return false;
            }
            return false;
        }

        private static bool IsAllyId(int id) { Unit u = _b.Find(id); return u != null && u.IsAlly; }

        private static void ClearedBanner()
        {
            if (FastNow) return;
            _clearedUntil = Time.unscaledTime + BannerFx.In + ClearedHold;
            WideBanner(Loc.T("nightrun.battle.banner_cleared"), ClearedHold);
        }


        private static void DropFinale(bool redraw)
        {
            _clearedUntil = 0f;
            DropPush(redraw);
            DropWideBanner();
        }
    }
}
