using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{





    internal static partial class BattleView
    {

        internal static int GhostStyle = 3;


        internal static int DevGhosts;

        private struct GhostLook
        {
            public readonly float Step, Life, Alpha;
            public readonly int Count;
            public readonly Color Tint;
            public GhostLook(float step, int count, float life, float alpha, Color tint) { Step = step; Count = count; Life = life; Alpha = alpha; Tint = tint; }
        }

        private static readonly GhostLook[] GhostLooks =
        {
            new GhostLook(0.28f, 1, 0.34f, 0.60f, Color.white),
            new GhostLook(0.44f, 2, 0.46f, 0.75f, Color.white),
            new GhostLook(0.60f, 3, 0.60f, 0.90f, new Color(0.55f, 0.75f, 1f, 1f)),
        };


        private static void MissFloat(BattleEvent e) { MissFloat(e, FxBody(e.From), true); }

        private static void MissFloat(BattleEvent e, FxPoint from, bool grouped)
        {
            if (e.Outcome == (int)ShotOutcome.Dodge) FxDodge(e.TargetId, from);
            HitWord w = HitWord.Miss(e);
            if (_strike != null) _strike.Say(PosOf(w.Who), w.Text, w.Tint, 1f, e, () => FxSay(w));
            else if (grouped) LandFloat(w.Who, w.Text, w.Tint);
            else FxSay(w);
        }


        private static void DodgeGhost(int unitId, Vector2 from, Vector2? way = null)
        {
            if (GhostStyle < 1 || GhostStyle > GhostLooks.Length || _b == null) return;
            RectTransform body;
            if (!_uObj.TryGetValue(unitId, out body) || body == null || !body.gameObject.activeInHierarchy) return;
            if (body.GetComponent<DodgeStep>() != null) return;
            GhostLook look = GhostLooks[GhostStyle - 1];
            Vector2 full = (way ?? new Vector2(1f, 0f)) * (GhostStep(way != null ? 0f : Chest(PosOf(unitId)).x - from.x) * _cell);


            for (int i = 0; i < look.Count; i++)
            {
                RectTransform ghost = CopyPictures(body);
                if (ghost == null) return;
                ghost.anchoredPosition = body.anchoredPosition + full * GhostBack(i);
                _uKeep.Add(ghost);
                GhostFade.Begin(ghost, i);
            }
            DodgeStep.Begin(body, full, look.Life);
            DevGhosts++;
        }


        internal static float GhostStep(float away) { return (away < -1f ? -1f : 1f) * GhostLooks[GhostStyle - 1].Step; }

        internal static int GhostCount { get { return GhostLooks[GhostStyle - 1].Count; } }
        internal static float GhostLife { get { return GhostLooks[GhostStyle - 1].Life; } }
        internal static Color GhostTint { get { return GhostLooks[GhostStyle - 1].Tint; } }
        internal static float GhostBack(int i) { return i / (float)GhostCount; }
        internal static float GhostAlpha(int i, float t) { GhostLook g = GhostLooks[GhostStyle - 1]; return g.Alpha * (i + 1) / g.Count * Mathf.Clamp01((1f - t / g.Life) / 0.5f); }


        private static RectTransform CopyPictures(RectTransform body)
        {
            var pictures = new List<Transform>();
            foreach (Transform kid in body)
            {
                if (!kid.gameObject.activeSelf) continue;
                Image img = kid.GetComponentInChildren<Image>();
                if (img != null && img.sprite != null) pictures.Add(kid);
            }
            if (pictures.Count == 0) return null;
            RectTransform holder = Ui.Rect(body.parent, "ghost", 0f, 0f, CanvasW, CanvasH);
            holder.SetSiblingIndex(body.GetSiblingIndex());
            foreach (Transform p in pictures) Object.Instantiate(p.gameObject, holder, false);
            return holder;
        }

#if !NR_RELEASE
        internal static void DevDodge(int unitId, Pos shooter) { DodgeGhost(unitId, Chest(shooter)); }
#endif

        internal static void ForgetGhost(Transform ghost) { _uKeep.Remove(ghost); }
    }


    internal class GhostFade : MonoBehaviour
    {
        private CanvasGroup _cg;
        private float _t;
        private int _i;

        public static void Begin(RectTransform rt, int i)
        {
            foreach (Image img in rt.GetComponentsInChildren<Image>())
            {
                img.color *= BattleView.GhostTint;
                img.raycastTarget = false;
            }
            GhostFade g = rt.gameObject.AddComponent<GhostFade>();
            g._cg = rt.gameObject.AddComponent<CanvasGroup>();
            g._cg.blocksRaycasts = false;
            g._i = i;
            g._cg.alpha = BattleView.GhostAlpha(i, 0f);
        }

        private void Update()
        {
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            if (_cg != null) _cg.alpha = BattleView.GhostAlpha(_i, _t);
            if (_t >= BattleView.GhostLife) Destroy(gameObject);
        }

        private void OnDestroy() { BattleView.ForgetGhost(transform); }
    }


    internal class DodgeStep : MonoBehaviour
    {
        private RectTransform _rt;
        private Vector2 _full;
        private float _t, _life;

        public static void Begin(RectTransform rt, Vector2 full, float life)
        {
            DodgeStep d = rt.gameObject.AddComponent<DodgeStep>();
            d._rt = rt;
            d._full = full;
            d._life = life;
        }

        private void Update()
        {
            if (_rt == null || GetComponent<Motion>() != null || GetComponent<PeekSlide>() != null) { Destroy(this); return; }
            _t += Time.unscaledDeltaTime * BattleView.Speed;
            float k = _t / _life;
            if (k >= 1f) { _rt.anchoredPosition = Vector2.zero; Destroy(this); return; }
            _rt.anchoredPosition = _full * Out(k);
        }


        internal static float Out(float k) { return k < 0.2f ? k / 0.2f : k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f; }
    }
}
