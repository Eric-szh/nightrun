using System.Collections.Generic;
using System.Text;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static partial class BattleView
    {

#if NR_RELEASE
        internal static bool DevAuditStatic = false;
#else
        internal static bool DevAuditStatic = true;
#endif

        internal static int DevAudits, DevAuditMiss;


        private static void AuditCompare(List<string> before)
        {
            List<string> now = StaticPrint();
            DevAudits++;
            for (int i = 0; i < now.Count && i < before.Count; i++)
            {
                bool cell = i < _cellSig.Length;
                if (cell && _cellSigNow[i] != _cellSig[i]) continue;
                if (!cell && HoodSig() != _hoodSig) continue;
                if (before[i] == now[i]) continue;
                DevAuditMiss++;
                ProbeLog.Line("!! [重画] 墙门这段指纹没变、画出来却变了（GlobalSig/CellSigs 漏了东西，看板 272）：第 " + i + " 格，留着的 " + before[i] + "；重画的 " + now[i]);
                break;
            }
        }


        private static List<string> StaticPrint()
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            for (int i = 0; i < _objS.Count; i++)
            {
                sb.Length = 0;
                sb.Append(i).Append(':');
                PrintKids(_objS[i], sb);
                sb.Append('|');
                PrintKids(_topS[i], sb);
                list.Add(sb.ToString());
            }
            if (_hoodLayer != null) { sb.Length = 0; sb.Append("罩:"); PrintKids(_hoodLayer, sb); list.Add(sb.ToString()); }
            return list;
        }







        private static readonly Dictionary<int, RectTransform> _uObj = new Dictionary<int, RectTransform>(), _uOver = new Dictionary<int, RectTransform>();
        private static readonly HashSet<Transform> _uKeep = new HashSet<Transform>();
        private static readonly HashSet<int> _uUsed = new HashSet<int>();
        private static object _uBattle;

        internal static int DevUnitBoxesMade, DevUnitBoxesReused;


        private static void UnitBoxesBegin()
        {
            if (!ReferenceEquals(_uBattle, PlayScreen.Truth))
            {
                foreach (RectTransform r in _uObj.Values) if (r != null) Object.Destroy(r.gameObject);
                foreach (RectTransform r in _uOver.Values) if (r != null) Object.Destroy(r.gameObject);
                _uObj.Clear(); _uOver.Clear(); _uKeep.Clear();
                _uBattle = PlayScreen.Truth;
                DevUnitBoxesMade = DevUnitBoxesReused = 0;
            }
            _uUsed.Clear();
        }


        private static void UnitBoxesEnd()
        {
            HideUnused(_uObj);
            HideUnused(_uOver);
        }

        private static void HideUnused(Dictionary<int, RectTransform> map)
        {
            foreach (KeyValuePair<int, RectTransform> kv in map)
            {
                RectTransform r = kv.Value;
                if (r == null || _uUsed.Contains(kv.Key) || !r.gameObject.activeSelf) continue;
                StopMotions(r);
                r.anchoredPosition = Vector2.zero;
                r.gameObject.SetActive(false);
            }
        }

        private static void StopMotions(RectTransform r)
        {
            foreach (Motion m in r.GetComponents<Motion>()) Object.Destroy(m);
            foreach (PeekSlide p in r.GetComponents<PeekSlide>()) Object.Destroy(p);
            foreach (Flash f in r.GetComponents<Flash>()) f.Restore();
            foreach (DodgeStep d in r.GetComponents<DodgeStep>()) Object.Destroy(d);
            FigureActor a = r.GetComponent<FigureActor>();
            if (a != null) a.Rest();
            UnFeel(r);
        }


        private static RectTransform UnitBox(Dictionary<int, RectTransform> map, int id, RectTransform layer)
        {
            _uUsed.Add(id);
            RectTransform rt;
            if (!map.TryGetValue(id, out rt) || rt == null)
            {
                rt = Ui.Rect(layer, "unit", 0f, 0f, CanvasW, CanvasH);
                map[id] = rt;
                _uKeep.Add(rt);
                DevUnitBoxesMade++;
                return rt;
            }
            DevUnitBoxesReused++;
            if (rt.parent != layer) rt.SetParent(layer, false);
            rt.SetAsLastSibling();
            if (!rt.gameObject.activeSelf) rt.gameObject.SetActive(true);
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                GameObject go = rt.GetChild(i).gameObject;
                go.SetActive(false);
                Object.Destroy(go);
            }
            return rt;
        }


        private static void ClearKeepUnits(RectTransform layer)
        {
            for (int i = layer.childCount - 1; i >= 0; i--)
            {
                Transform t = layer.GetChild(i);
                if (_uKeep.Contains(t)) continue;
                t.gameObject.SetActive(false);
                Object.Destroy(t.gameObject);
            }
        }


        private static RectTransform AnimBox(Dictionary<int, RectTransform> map, int id, RectTransform layer)
        {
            RectTransform rt;
            if (map.TryGetValue(id, out rt) && rt != null) return rt;
            if (!ReferenceEquals(_uBattle, PlayScreen.Truth)) UnitBoxesBegin();
            rt = Ui.Rect(layer, "unit", 0f, 0f, CanvasW, CanvasH);
            map[id] = rt;
            _uKeep.Add(rt);
            DevUnitBoxesMade++;
            return rt;
        }





        private static void BeatAnims()
        {
            if (_b == null || _objectLayer == null || _topLayer == null) return;
            foreach (Unit u in _b.Units)
            {
                int id = u.Id;
                if (id != _peekId && id != _beatMoveId && id != _beatLungeId && id != _beatShakeId && id != _beatGnawId) continue;
                RectTransform obj = AnimBox(_uObj, id, _objectLayer), over = AnimBox(_uOver, id, _topLayer);
                if (id == _peekId && id != _beatMoveId && id != _beatShakeId)
                {

                    PeekSlide.Begin(obj, id);
                    PeekSlide.Begin(over, id);
                }
                else if (id == _beatMoveId)
                {
                    Pos end = u.Pos;
                    var from = new Vector2((_beatMoveFrom.X - end.X) * _cell, -(_beatMoveFrom.Y - end.Y) * _cell);

                    Vector2[] way = null;
                    if (_beatMovePath != null && _beatMovePath.Count == _beatMoveCells + 1 && _beatMovePath[_beatMovePath.Count - 1] == end)
                    {
                        List<Pos> run = StraightenWalk(id, _beatMovePath);
                        way = new Vector2[run.Count];
                        for (int i = 0; i < way.Length; i++)
                            way[i] = new Vector2((run[i].X - end.X) * _cell, -(run[i].Y - end.Y) * _cell);
                    }
                    if (u.IsAlly) DevLastWalk = way != null ? _beatMovePath : null;
                    if (u.IsAlly) DevLastRun = way != null ? StraightenWalk(id, _beatMovePath) : null;
                    FigureActor walker = _beatWalks ? ActorOf(id) : null;
                    float walk = _beatWalks ? Pace.Walk(u, _beatMoveCells) : Pace.Slide(_beatMoveCells);
                    Motion.Begin(obj, from, _beatMoveCells, walk, walker != null ? 0f : _cell * 0.10f, Vector2.zero, 0f, way);
                    if (walker != null) { Vector2 step = way != null ? way[1] - way[0] : -from; walker.Walk(walk, new Vector2(step.x, -step.y)); }
                    Motion.Begin(over, from, _beatMoveCells, walk, 0f, Vector2.zero, 0f, way);
                }
                else if (id == _beatLungeId)
                {
                    Pos me = PosOf(id);
                    var lunge = new Vector2(System.Math.Sign(_beatLungeAt.X - me.X), -System.Math.Sign(_beatLungeAt.Y - me.Y)) * (_cell * LungeStep);
                    if (lunge != Vector2.zero) Motion.Begin(obj, Vector2.zero, 0, 0f, 0f, lunge, 0f);
                }
                else if (id == _beatShakeId)
                {

                    if (_beatKnock != Vector2.zero) DodgeStep.Begin(obj, _beatKnock, KnockTime);
                    else Motion.Begin(obj, Vector2.zero, 0, 0f, 0f, Vector2.zero, _cell * ShakeStep);
                    Flash.Begin(obj, id == _beatCritId ? ShotArt.CritWhite : 0f);
                }
                else if (id == _beatGnawId)
                    Motion.Gnaw(obj, Mathf.Max(2f, Mathf.Round(_cell * 0.05f)));
            }
            _beatCritId = -1;
        }

        internal const float KnockTime = 0.3f;

        internal const float KnockStep = 0.22f, ShakeStep = 0.09f, LungeStep = 0.30f;
        private static Vector2 _beatKnock;
        private static void KnockBack(int id, Pos from)
        {
            Pos me = PosOf(id);
            _beatKnock = new Vector2(System.Math.Sign(me.X - from.X), -System.Math.Sign(me.Y - from.Y)) * (_cell * KnockStep);
        }





        private static bool _rebuildDue;
        private static int _drawnVersion;

        internal static int DevRebuildsAsked, DevRebuildsDone;


        internal static Vector2 HeadOffset(int id)
        {
            RectTransform over;
            return _uOver.TryGetValue(id, out over) && over != null && over.gameObject.activeSelf ? over.anchoredPosition : Vector2.zero;
        }


        internal static bool Peeking(int id) { return _peekId >= 0 && _peekId == id; }

        internal static void RebuildSoon() { _rebuildDue = true; DevRebuildsAsked++; }

        private static bool _tintsDue;

        private static void PrintKids(Transform t, StringBuilder sb)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (!c.gameObject.activeSelf) continue;
                var rt = c as RectTransform;
                sb.Append('[').Append(c.name);
                if (rt != null) sb.Append(' ').Append(rt.anchoredPosition.x.ToString("0.#")).Append(',').Append(rt.anchoredPosition.y.ToString("0.#"))
                                  .Append(' ').Append(rt.sizeDelta.x.ToString("0.#")).Append('x').Append(rt.sizeDelta.y.ToString("0.#"));
                Image img = c.GetComponent<Image>();
                if (img != null) sb.Append(' ').Append(img.sprite != null ? img.sprite.name : "-").Append(' ').Append(ColorUtility.ToHtmlStringRGBA(img.color));
                TextMeshProUGUI tx = c.GetComponent<TextMeshProUGUI>();
                if (tx != null) sb.Append(" \"").Append(tx.text).Append("\" ").Append(ColorUtility.ToHtmlStringRGBA(tx.color));
                if (c.childCount > 0) PrintKids(c, sb);
                sb.Append(']');
            }
        }
    }
}
