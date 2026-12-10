
using System.Collections.Generic;
using System.Linq;
using System;
using NightRun.Rules;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

#if !NR_RELEASE
namespace NightRun
{

    internal static partial class DevInspect
    {
        private static string H594Hits(GameItem target, out int self, out int total)
        {
            self = 0; total = 0;
            var el = target as GameItemElement;
            if (el == null || el.background == null) return "不是画出来的物品";
            RectTransform rt = el.background.rectTransform;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            const int nx = 40, ny = 16;
            var rows = new System.Text.StringBuilder();
            for (int j = ny - 1; j >= 0; j--)
            {
                for (int i = 0; i < nx; i++)
                {
                    var p = new Vector2(Mathf.Lerp(a.x, b.x, (i + 0.5f) / nx), Mathf.Lerp(a.y, b.y, (j + 0.5f) / ny));
                    GameItemElement hit = null;
                    try { hit = RenderHandler.RaycastElement<GameItemElement>(p, null); } catch (Exception) { }
                    total++;
                    if (hit == el) { self++; rows.Append('#'); } else rows.Append(hit != null ? 'x' : '.');
                }
                rows.Append('/');
            }
            Image img = el.background.image;
            return "格子 " + (int)a.x + "," + (int)a.y + "–" + (int)b.x + "," + (int)b.y + "，认出自己 " + self + "/" + total
                + "，透明阈值 " + (img != null ? img.alphaHitTestMinimumThreshold.ToString() : "无") + "，形状 " + ModShapes.Cells(target.shape) + " 格；" + rows;
        }

        private static void AddHit594Steps()
        {
            _room = "hit594";
            GameItem knife = null, cleaver = null;
            MCheck("h594-spawn", "地面放一把拦路刀和一把原版切肉刀，等 1.5 秒排版", () =>
            {
                if (!RunSession.Active || RunSession.Fighting) return "不对：开跑时不在路线图上";
                string tog = "";
                if (!GearWindow.DevShown) BagDock.Toggle(out tog);
                knife = GameBridge.DevSpawnFound(ModItems.WaylayKnife);
                cleaver = GameBridge.DevSpawnFound("kitchen_cleaver");
                return (knife != null ? "对" : "不对") + "：拦路刀 " + (knife != null) + "，切肉刀 " + (cleaver != null);
            }, 1.5f);
            MCheck("h594-hit", "密集取点：拦路刀的格子里八成以上的点要认出它（占的格子是满的）", () =>
            {
                if (knife == null) return "不对：没有拦路刀";
                int s, t, s2 = 0, t2 = 0;
                string h = H594Hits(knife, out s, out t);
                string h2 = cleaver != null ? H594Hits(cleaver, out s2, out t2) : "没有切肉刀";
                return (s * 10 >= t * 8 ? "对" : "不对") + "：拦路刀 " + h + " | 对照切肉刀 " + h2;
            });
        }
    }
}
#endif
