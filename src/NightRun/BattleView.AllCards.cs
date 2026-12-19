using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class BattleView
    {
        private static RectTransform _allCards;
        // Card boxes and movement tips share the same board coordinates.
        private static readonly List<Rect> _allCardRects = new List<Rect>();
        private static string _allCardsSig;
        private static int _allCardsFrame;


        internal static int DevAllCardsCount, DevAllCardsOverlaps;
        internal static bool AllCardsOn { get { return _allCards != null; } }
        internal static bool DevAllCardsPassClicks
        {
            get
            {
                if (_allCards == null) return false;
                foreach (Graphic g in _allCards.GetComponentsInChildren<Graphic>(true)) if (g.raycastTarget) return false;
                return true;
            }
        }


        internal static void DevAllCards() { DropAllCards(); ShowAllCards(true); }

        private static string AllCardsSig() { return _b.Round + "/" + _b.Events.Count + "/" + _b.Player.Pos.X + "," + _b.Player.Pos.Y; }

        private static void ShowAllCards(bool force = false)
        {
            DropAllCards();
            if (_b == null || _b.IsOver || _playing || _holder == null || _panFree == null) return;
            if (_b.Objective == RoomObjective.Sneak) return;
            if (!force && (RealInputBlocked || !ModSettings.IntentCards)) return;
            Pos me = _b.Player.Pos;
            var list = new List<Unit>();
            foreach (Unit u in _b.Units)
                if (!u.IsAlly && !u.Down && u.Mood != Mood.Pacified && u.Mood != Mood.Waiting && u.Intent.Kind != IntentKind.None && _b.CurrentCard(u) != null)
                    list.Add(u);
            if (list.Count == 0) return;
            list.Sort((a, b) =>
            {
                int c = IntroDist(a.Pos, me).CompareTo(IntroDist(b.Pos, me));
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            _allCards = Ui.Rect(_panFree, "all_cards", 0f, 0f, CanvasW, CanvasH);
            _allCards.SetSiblingIndex(0);

            var bodies = new List<Rect>();
            float headRoom = Mathf.Round(_cell * PeopleHead);
            foreach (Unit v in _b.Units)
                if (!v.Down) bodies.Add(new Rect(_ox + v.Pos.X * _cell, _oy + v.Pos.Y * _cell - headRoom, _cell, _cell + headRoom));
            var placed = _allCardRects;
            string tip = DevStatusTip;
            foreach (Unit u in list)
            {
                RectTransform one = Ui.Rect(_allCards, "card", 0f, 0f, CanvasW, CanvasH);
                float left = _ox + u.Pos.X * _cell, cx = left + _cell / 2f;
                float top = _oy + u.Pos.Y * _cell - headRoom;
                float foot = _oy + (u.Pos.Y + 1) * _cell + 6f;
                Rect r;
                CardBox(one, u, _b.CurrentCard(u), cx, top, false, 0f, out r);
                Rect at = PlaceCard(r, left, cx, top, foot, placed, bodies);
                one.anchoredPosition = new Vector2(at.x - r.x, -(at.y - r.y));
                placed.Add(at);
            }
            DevStatusTip = tip;
            foreach (Graphic g in _allCards.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            _allCardsSig = AllCardsSig();
            _allCardsFrame = Time.frameCount;
            DevAllCardsCount = placed.Count;
            DevAllCardsOverlaps = 0;
            for (int i = 0; i < placed.Count; i++)
                for (int j = i + 1; j < placed.Count; j++)
                    if (placed[i].Overlaps(placed[j])) DevAllCardsOverlaps++;
            ProbeLog.Line("[意图卡] 摆出 " + placed.Count + " 张，互相压着 " + DevAllCardsOverlaps + " 对");
        }




        private static Rect PlaceCard(Rect r, float left, float cx, float top, float foot, List<Rect> placed, List<Rect> bodies)
        {
            if (NRD.DirectorHost.Native)
            {
                Rect outcome = default;
                if (!NRD.CardPlacement.Allow(r, left, cx, top, foot, placed, bodies, _b, _cell, _px, _py, AreaH, ref outcome)) return outcome;
            }
            float w = r.width, h = r.height;
            float minX = VLeft + 2f, maxX = Mathf.Max(minX, VLeft + AreaW - w - 2f);
            float minY = VTop + 2f, maxY = Mathf.Max(minY, VBar - h - 2f);
            var tries = new List<Vector2>
            {
                new Vector2(cx - w / 2f, top - h - 4f),
                new Vector2(cx - w / 2f, foot),
                new Vector2(left - w - 4f, top),
                new Vector2(left + _cell + 4f, top),
            };
            for (float y = minY; y <= maxY; y += h / 2f)
                for (float x = minX; x <= maxX; x += w / 3f)
                    tries.Add(new Vector2(x, y));
            Rect best = r;
            float bestScore = float.MaxValue;
            foreach (Vector2 t in tries)
            {
                var c = new Rect(Mathf.Clamp(t.x, minX, maxX), Mathf.Clamp(t.y, minY, maxY), w, h);
                float score = Vector2.Distance(c.center, new Vector2(cx, top));
                foreach (Rect p in placed) score += CoverArea(c, p) * 10f;
                foreach (Rect b in bodies) score += CoverArea(c, b);
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private static float CoverArea(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }


        internal static void AllCardsTick()
        {
            if (_allCards == null) return;
            if (_b == null || _b.IsOver || _playing || _holder == null || AllCardsSig() != _allCardsSig) { DropAllCards(); return; }
            if (!RealInputBlocked && Time.frameCount > _allCardsFrame && Input.GetMouseButtonDown(0)) DropAllCards();
        }

        private static void DropAllCards()
        {
            if (_allCards != null) UnityEngine.Object.Destroy(_allCards.gameObject);
            _allCards = null;
            _allCardRects.Clear();
        }
    }
}
