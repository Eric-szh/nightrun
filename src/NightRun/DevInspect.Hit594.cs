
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


        private static string H848Cells(GameItem target, out int wrong)
        {
            wrong = 0;
            var el = target as GameItemElement;
            if (el == null || el.background == null) { wrong = 1; return "不是画出来的物品"; }
            RectTransform rt = el.background.rectTransform;
            var shape = new GridShapeBuilder(target.modifiedShape);
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            var rows = new System.Text.StringBuilder();
            int w = shape.width, h = shape.height;
            for (int cy = 0; cy < h; cy++)
            {
                for (int cx = 0; cx < w; cx++)
                {
                    bool want = shape.GetLocal(cx, cy) != 0;
                    int n = 0, self = 0;
                    for (int j = 0; j < 3; j++)
                        for (int i = 0; i < 3; i++)
                        {
                            Rect r = rt.rect;
                            var local = new Vector3(r.xMin + r.width * (cx + 0.2f + 0.3f * i) / w, r.yMax - r.height * (cy + 0.2f + 0.3f * j) / h, 0f);
                            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(local));
                            GameItemElement hit = null;
                            try { hit = RenderHandler.RaycastElement<GameItemElement>(p, null); } catch (Exception) { }
                            n++;
                            if (hit == el) self++;
                        }
                    if (self != (want ? n : 0)) wrong++;
                    rows.Append(self == n ? '#' : self == 0 ? '.' : '?');
                }
                rows.Append('/');
            }
            return w + "×" + h + "，占 " + ModShapes.Cells(target.modifiedShape) + " 格，不对的格 " + wrong + "；" + rows;
        }

        private static void AddHit594Steps()
        {
            _room = "hit594";
            GameItem knife = null, cleaver = null, sniper = null, bandage = null;
            Vector2 gap = Vector2.zero;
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
            MCheck("h848-spawn", "地面放一把子午线狙击步枪", () =>
            {
                if (knife != null) knife.Destroy();
                if (cleaver != null) cleaver.Destroy();
                sniper = GameBridge.DevSpawnFound(Rules.OwnGuns.Sniper);
                return (sniper != null ? "对" : "不对") + "：大狙 " + (sniper != null);
            }, 1.5f);
            MCheck("h848-cells", "大狙占到的格子点得中它，外接矩形里的空格点不中它", () =>
            {
                if (sniper == null) return "不对：没有大狙";
                int wrong;
                string s = H848Cells(sniper, out wrong);
                return (wrong == 0 ? "对" : "不对") + "：" + s;
            });
            MCheck("h848-bandage", "大狙枪管底下的空格里放一卷绷带", () =>
            {
                if (sniper == null) return "不对：没有大狙";
                EmporiumEntry e = EmporiumEntry.Instance;
                var shape = new GridShapeBuilder(sniper.modifiedShape);
                int cx = shape.width - 1, cy = shape.height - 1;
                if (shape.GetLocal(cx, cy) != 0) return "不对：右下角那格不是空的";
                var el = (GameItemElement)sniper;
                RectTransform rt = el.background.rectTransform;
                Rect r = rt.rect;
                Canvas cv = rt.GetComponentInParent<Canvas>();
                Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
                gap = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(
                    r.xMin + r.width * (cx + 0.5f) / shape.width, r.yMax - r.height * (cy + 0.5f) / shape.height, 0f)));
                bandage = ModHelper.SpawnItem("bandage");
                if (bandage == null) return "不对：造不出绷带";
                GridShape at = new GridShapeBuilder(bandage.modifiedShape).SetTransform(sniper.modifiedShape.minX + cx, sniper.modifiedShape.minY + cy, false, 0);
                bool put = HomeReturn.TryPlaceAt(bandage, e.afterhourInventory, at, 1, "[848]");
                return (put ? "对" : "不对") + "：绷带放进空格 " + put;
            }, 1.5f);
            MCheck("h848-pick", "指着那一格认出的是绷带", () =>
            {
                if (bandage == null) return "不对：没有绷带";
                GameItemElement hit = null;
                try { hit = RenderHandler.RaycastElement<GameItemElement>(gap, null); } catch (Exception) { }
                return (hit == bandage as GameItemElement ? "对" : "不对") + "：认出的是 " + (hit != null ? ((GameItem)hit).identifier : "空");
            });
        }
    }
}
#endif
