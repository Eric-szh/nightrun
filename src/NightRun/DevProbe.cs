#if !NR_RELEASE
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightRun
{








    internal class DevProbe : MonoBehaviour
    {
        private static GameObject _go;
        private bool _confirmOpen, _inTransit;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        public static void Begin()
        {
            End();
            if (!NightRunMod.Dev) return;
            _go = new GameObject("nightrun_dev_probe");
            _go.AddComponent<DevProbe>();
            ProbeLog.Line("[探针] 已挂上");
        }

        public static void End()
        {
            if (_go != null) Destroy(_go);
            _go = null;
        }

        private void Update()
        {
            ProbeLog.Try("探针", Look);
        }

        private void Look()
        {
            GenericConfirmationUIManager confirm = GenericConfirmationUIManager.Instance;
            bool open = confirm != null && confirm.panel != null && confirm.panel.activeInHierarchy;
            if (open != _confirmOpen)
            {
                _confirmOpen = open;
                if (open)
                {
                    Canvas c = confirm.panel.GetComponentInParent<Canvas>(true);
                    ProbeLog.Line("[探针] 确认框打开了：\"" + (confirm.bodyTMP != null ? confirm.bodyTMP.text : "") + "\"，在 " + Where(c)
                        + "，面板自己 activeSelf=" + confirm.panel.activeSelf);
                }
                else ProbeLog.Line("[探针] 确认框关了");
                ProbeLog.Flush();
            }
            else if (confirm != null && confirm.panel != null && confirm.panel.activeSelf && !confirm.panel.activeInHierarchy && Time.frameCount % 120 == 0)
            {

                ProbeLog.Line("[探针] 确认框面板 activeSelf=真，但父物体有关着的，实际没显示。父链：" + Chain(confirm.panel.transform));
                ProbeLog.Flush();
            }

            MapUIManager map = MapUIManager.Instance;
            bool transit = map != null && map.IsInTransit;
            if (transit != _inTransit)
            {
                _inTransit = transit;
                ProbeLog.Line("[探针] 原版" + (transit ? "进入" : "结束") + "了转场（正在出行或回店）");
                ProbeLog.Flush();
            }

            for (int button = 0; button < 2; button++)
            {
                if (!Input.GetMouseButtonDown(button)) continue;
                var sb = new System.Text.StringBuilder();
                sb.Append("[探针] ").Append(button == 0 ? "左键" : "右键").Append("按下 屏幕坐标 ").Append((Vector2)Input.mousePosition).Append("。光标下（从上到下）：");
                EventSystem es = EventSystem.current;
                if (es == null) sb.Append("没有 EventSystem");
                else
                {
                    var data = new PointerEventData(es) { position = Input.mousePosition };
                    _hits.Clear();
                    es.RaycastAll(data, _hits);
                    if (_hits.Count == 0) sb.Append("什么都没有");
                    for (int i = 0; i < _hits.Count && i < 6; i++)
                    {
                        GameObject g = _hits[i].gameObject;
                        Canvas c = g != null ? g.GetComponentInParent<Canvas>() : null;
                        sb.Append("\n        ").Append(i + 1).Append(". ").Append(g != null ? Chain(g.transform) : "空").Append("　在 ").Append(Where(c));
                    }
                }
                ProbeLog.Line(sb.ToString());
                ProbeLog.Flush();
            }
        }

        private static string Where(Canvas c)
        {
            if (c == null) return "没有画布";
            Canvas r = c.rootCanvas;
            return r.name + "（排序 " + r.sortingOrder + (c != r ? "；子画布 " + c.name + " 排序 " + c.sortingOrder + (c.overrideSorting ? " 独立排序" : "") : "") + "）";
        }


        private static string Chain(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; i < 5 && t != null; i++, t = t.parent)
                parts.Add(t.name + (t.gameObject.activeSelf ? "" : "[关]"));
            return string.Join(" < ", parts.ToArray());
        }
    }
}
#endif
