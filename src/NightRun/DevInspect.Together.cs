#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private const int TgSample = 24;
        private static readonly List<GameItem> _tgPicked = new List<GameItem>();
        private static GameItem _tgBag, _tgGun;
        private static List<int> _tgBagUids = new List<int>();
        private static float _tgBagScale = -1f;

        private static void AddTogetherSteps(bool back)
        {
            KeepAfterLeave = true;
            _tgPicked.Clear();
            _tgBag = _tgGun = null;
            _tgBagUids = new List<int>();

            MCheck("tg-mods", "名单上的 mod 都装上了、没有装载错误", TgMods);
            MCheck("tg-text", "原版的字和别的 mod 物品的名字、提示框取得出来", TgText);
            TgScreen("tg-board", "目标板：长夜的按钮没被别的窗口盖住、没出屏幕", () => true);
            MCheck("tg-bag-scale", "外出窗口的缩放" + (back ? "和读档前一样" : "记下来"), () => TgBagScale(back), 1f);


            string[] sites = back ? new[] { Sites.CartelId, Sites.ScavId, Sites.DenId, Sites.RatId }
                                  : new[] { Sites.ScavId, Sites.DenId, Sites.RatId };
            TgGo("tg-route", "目标板选地点出发，到路线图", TillRoute, () =>
            {
                RunSession.DevFateSeed(1418);
                foreach (string id in sites) if (RunSession.DevGo(id)) { _index.AppendLine("    去的地点：" + id); return true; }
                return Fail("哪个地点都出发不了");
            });
            TgGo("tg-room", "按路线图进第一间能进的房", TillRoom, () =>
            {
                for (int i = 0; i < 64; i++) if (RunSession.DevEnterNode(i)) return true;
                return Fail("路线图上哪间都进不去");
            });
            MCheck("tg-room-leave", "丢下这间房", () =>
            {
                RunSession.DevAbandonRoom();
                return RunSession.Current == null || RunSession.Active ? "对：还在夜行里" : "不对：这一趟没了";
            });
            TillLast(TillLooped);

            if (!back)
            {
                MCheck("tg-pick", "别的 mod 的物品从地面捡进背包", TgPick, 2f);
                MCheck("tg-fit", "给枪装上配件再卸下", TgFit, 1f);
            }

            _steps.Add(new Step
            {
                Slug = "tg-summary", Name = "结束这一趟到结算窗口", Shot = false,
                Stage = () => { RunSession.DevFinish(); return SummaryView.DevBack != null || Fail("结算窗口没开"); }
            });
            TillLast(TillSummary);
            _steps.Add(new Step
            {
                Slug = "tg-back", Name = "结算窗口点'返回店铺'", Shot = false,
                Stage = () => { if (SummaryView.DevBack == null) return Fail("没有返回店铺"); SummaryView.DevBack(); return true; }
            });
            TillLast(TillHomeOrAsk);
            _steps.Add(new Step
            {
                Slug = "tg-confirm", Name = "地面上有东西时确认框点'离开'", Shot = false,
                Stage = () => { if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed(); return true; }
            });
            TillLast(TillHome);
            MCheck("tg-shop", "回到店里：背包和里面的东西一件不少、名字照常", TgShop, 1f);
        }


        private static void TgGo(string slug, string name, Till till, Func<bool> stage)
        {
            _steps.Add(new Step { Slug = slug + "-go", Name = name, Shot = false, Stage = stage });
            TillLast(till);
            TgScreen(slug, name, () => true);
        }


        private static void TgScreen(string slug, string name, Func<bool> stage, float pause = 0.5f)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Pause = pause,
                Look = "长夜的窗口和按钮完整露着，没有别的窗口整块盖住，没出屏幕",
                Stage = stage,
                Check = TgCover,
            });
        }





        private static string TgCover()
        {
            EventSystem es = EventSystem.current;
            RectTransform host = Ui.Host();
            if (es == null || host == null) return "不对：没有 EventSystem 或长夜的界面根";
            var bad = new List<string>();
            var part = new List<string>();
            int total = 0;
            var hits = new List<RaycastResult>();
            var corners = new Vector3[4];
            foreach (Transform window in host)
            {
                if (!window.gameObject.activeInHierarchy) continue;
                int n = 0, covered = 0;
                string by = "";
                foreach (MonoBehaviour m in window.GetComponentsInChildren<MonoBehaviour>(false))
                {
                    if (!(m is IPointerClickHandler) || !m.enabled) continue;
                    var rt = m.transform as RectTransform;
                    if (rt == null || rt.rect.width < 2f || rt.rect.height < 2f) continue;
                    rt.GetWorldCorners(corners);
                    Canvas c = rt.GetComponentInParent<Canvas>();
                    Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
                    Vector2 mid = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * 0.5f);
                    n++;
                    if (mid.x < 0f || mid.y < 0f || mid.x > Screen.width || mid.y > Screen.height)
                    { bad.Add(window.name + " 的 " + m.name + " 出了屏幕（" + mid.x.ToString("0") + "," + mid.y.ToString("0") + "）"); continue; }
                    hits.Clear();
                    es.RaycastAll(new PointerEventData(es) { position = mid }, hits);
                    if (hits.Count == 0 || hits[0].gameObject == null) continue;
                    Transform top = hits[0].gameObject.transform;
                    if (top.IsChildOf(m.transform) || m.transform.IsChildOf(top)) continue;
                    if (top.IsChildOf(window)) continue;
                    covered++;
                    by = DevLayoutExport.DevPath(top, 3);
                }
                total += n;
                if (n > 0 && covered == n) bad.Add(window.name + " 整块被盖住（" + n + " 个按钮，上面是 " + by + "）");
                else if (covered > 0) part.Add(window.name + " " + covered + "/" + n + " 个被 " + by + " 盖住");
            }
            string note = part.Count > 0 ? "；部分盖住（看截图）：" + string.Join("、", part.ToArray()) : "";
            if (total == 0) return "对：这个画面上没有长夜的按钮可量";
            return bad.Count == 0 ? "对：" + total + " 个按钮没有整块被盖、没出屏" + note : "不对：" + string.Join("；", bad.ToArray()) + note;
        }

        private static string TgMods()
        {
            var bad = new List<string>();
            int running = 0;
            foreach (LoadedMod m in ModLoader.Mods)
            {
                if (m == null || m.Manifest == null) continue;
                bool enabled = ModLoader.IsModEnabled(m.Manifest.ID);
                string err = (m.LoadError ?? "").Replace("\r", " ").Replace("\n", " ").Replace("|", "/");

                ProbeLog.Line("[together] mod|" + m.Manifest.ID + "|" + (enabled ? "1" : "0") + "|" + (m.IsEnabled ? "1" : "0") + "|" + m.Manifest.ModVersion + "|" + err);
                if (m.IsEnabled) running++;
                if (enabled && !m.IsEnabled) bad.Add(m.Manifest.ID + " 启用了没在跑（批准记录过期或装载失败）" + (err != "" ? "：" + err : ""));
                else if (enabled && err != "") bad.Add(m.Manifest.ID + " 装载错误：" + err);
            }
            ProbeLog.Flush();
            return bad.Count == 0 ? "对：在跑 " + running + " 个，没有装载错误" : "不对：" + string.Join("；", bad.ToArray());
        }

        private static bool TgRawText(string s)
        {
            return string.IsNullOrEmpty(s) || s.Contains("No translation found") || s.Contains("□") || s.Contains("�");
        }


        private static bool TgIsFacility(string id)
        {
            if (!id.StartsWith("yexiaoyang.", StringComparison.Ordinal)) return false;
            string[] tails = { ".Stockpile", ".StorageGroup", ".SharedModules", ".OutputStore", ".NutrientStore", ".MachineOutputStore", ".MachineInputStore", ".IrrigationTank", ".InputStore", ".FermentationBay", ".Facilities" };
            foreach (string t in tails) if (id.EndsWith(t, StringComparison.Ordinal)) return true;
            return false;
        }

        private static List<string> TgModIds()
        {
            var ids = DirectoryMaster.GetIdentifierList<GameItem>("ModItemDirectory")
                .Where(i => !string.IsNullOrEmpty(i) && !i.StartsWith(NightRunMod.Id + ".", StringComparison.Ordinal) && !TgIsFacility(i)).ToList();
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }


        private static List<string> TgSampleIds()
        {
            List<string> ids = TgModIds();
            var res = new List<string>();
            for (int i = 0; i < ids.Count && res.Count < TgSample; i += Math.Max(1, ids.Count / TgSample)) res.Add(ids[i]);
            return res;
        }

        private static string TgText()
        {
            var bad = new List<string>();
            string water = GameText.Mechanic("mech_condition_pure_water");
            if (TgRawText(water)) bad.Add("原版的字 mech_condition_pure_water 取出来是 '" + water + "'");
            int seen = 0;
            foreach (string id in TgSampleIds())
            {
                GameItem it = null;
                try
                {
                    it = ModHelper.SpawnItem(id);
                    if (it == null) continue;
                    seen++;
                    if (TgRawText(it.name)) bad.Add(id + " 名字是 '" + it.name + "'");
                    var el = it as GameItemElement;
                    RichText tip = el != null ? el.GetTooltip() : null;
                    if (tip != null && tip.nakedText != null && tip.nakedText.Contains("No translation found")) bad.Add(id + " 提示框里有没取到的字");
                }
                catch (Exception e) { bad.Add(id + " 取名字或提示框出错：" + e.GetType().Name + ": " + e.Message); }
                finally { if (it != null) ProbeLog.Try("销毁抽样的 " + id, () => GraphUtils.DestroyIfUnplaced(it, "nightrun.dev")); }
            }
            return bad.Count == 0 ? "对：原版的字取到了；别的 mod 的物品共 " + TgModIds().Count + " 个，抽 " + seen + " 个名字和提示框都取得到"
                : "不对：" + string.Join("；", bad.ToArray());
        }

        private static string TgBagScale(bool back)
        {
            PixelWindow bag = BagDock.Bag;
            if (bag == null) return "不对：没有外出窗口";
            float s = bag.rectTransform.localScale.x;
            if (!back || _tgBagScale < 0f) { _tgBagScale = s; return "对：缩放 " + s.ToString("0.###"); }
            return (Mathf.Abs(s - _tgBagScale) < 0.001f ? "对" : "不对") + "：缩放 " + s.ToString("0.###") + "，读档前 " + _tgBagScale.ToString("0.###");
        }


        private static string TgPick()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || !RunSession.Active) return "不对：没在夜行地点";
            _tgBag = e.afterhourPocketSlotInvBackpack.childItem;
            if (_tgBag == null)
            {
                _tgBag = ModHelper.SpawnItem("backpack_large");
                if (_tgBag == null) return "不对：backpack_large 生成失败";
                e.afterhourPocketSlotInvBackpack.TryAcceptAll(_tgBag);
                if (e.afterhourPocketSlotInvBackpack.childItem != _tgBag) return "不对：大背包放不进背包槽";
            }

            _tgGun = TgIntoBag("handmade_pistol");
            if (_tgGun == null) return "不对：巢火放不进背包";
            var refused = new List<string>();
            var errors = new List<string>();
            foreach (string id in TgSampleIds())
            {
                try
                {
                    GameItem it = TgIntoBag(id);
                    if (it != null) _tgPicked.Add(it); else refused.Add(id);
                }
                catch (Exception ex) { errors.Add(id + "：" + ex.GetType().Name + ": " + ex.Message); }
            }
            RunSession.DevReloadCarried();
            _tgBagUids = _tgBag.FindAllChildItems().Where(x => x != null).Select(x => x.uniqueId).ToList();
            string note = "；没进包 " + refused.Count + " 个" + (refused.Count > 0 ? "（" + string.Join("、", refused.ToArray()) + "）" : "");
            if (errors.Count > 0) return "不对：" + string.Join("；", errors.ToArray()) + note;
            return (_tgPicked.Count > 0 || TgModIds().Count == 0 ? "对" : "不对") + "：进包 " + _tgPicked.Count + " 件，包里连里面的共 " + _tgBagUids.Count + " 件" + note;
        }

        private static GameItem TgIntoBag(string id)
        {
            GameItem it = GameBridge.SpawnById(id);
            if (it == null) return null;
            if (!GameBridge.DevToGround(it, _tgPicked.Concat(new[] { _tgGun }).Where(x => x != null).ToArray())) { it.Destroy(); return null; }
            if (GeneralHelper.MayPlayerInsertInto(_tgBag)) GraphUtils.TryAcceptAll(_tgBag, it, -1);
            if (_tgBag.FindAllChildItems().Contains(it)) return it;
            it.Destroy();
            return null;
        }


        private static string TgFit()
        {
            if (_tgGun == null) return "不对：上一步没有枪";
            var mods = new List<string> { "rds" };
            foreach (string id in TgModIds())
            {
                if (mods.Count >= 9) break;
                GameItem probe = null;
                try { probe = ModHelper.SpawnItem(id); if (probe != null && probe.IsTag("WEAPON_MOD_TAG")) mods.Add(id); }
                catch (Exception) { }
                finally { if (probe != null) ProbeLog.Try("销毁 " + id, () => GraphUtils.DestroyIfUnplaced(probe, "nightrun.dev")); }
            }
            var bad = new List<string>();
            var skipped = new List<string>();
            int done = 0;
            foreach (string id in mods)
            {
                string why;
                if (!GameBridge.DevFitMod(_tgGun, id, out why)) { skipped.Add(id + "（" + why + "）"); continue; }
                GameItem part = _tgGun.FindAllChildItems().FirstOrDefault(x => x != null && x.identifier == id);
                if (part == null || TgRawText(part.name)) bad.Add(id + " 装上后名字是 '" + (part != null ? part.name : "没有") + "'");
                if (!GameBridge.DevStripMod(_tgGun, id, true, out why)) bad.Add(id + " 卸不下：" + why);
                else done++;
            }
            if (TgRawText(_tgGun.name)) bad.Add("枪名是 '" + _tgGun.name + "'");
            _tgBagUids = _tgBag.FindAllChildItems().Where(x => x != null).Select(x => x.uniqueId).ToList();
            string note = "；原版不让装 " + skipped.Count + " 个" + (skipped.Count > 0 ? "：" + string.Join("、", skipped.ToArray()) : "");
            return bad.Count == 0 && done > 0 ? "对：装卸了 " + done + " 个" + note : "不对：" + (done == 0 ? "一个都没装上；" : "") + string.Join("；", bad.ToArray()) + note;
        }

        private static string TgShop()
        {
            if (RunSession.Active) return "不对：还在夜行里";
            if (_tgBag == null) return "对：回到店里了（这一趟没带东西清点）";
            var now = _tgBag.FindAllChildItems().Where(x => x != null).ToList();
            var lost = _tgBagUids.Except(now.Select(x => x.uniqueId)).ToList();
            var raw = now.Where(x => TgRawText(x.name)).Select(x => x.identifier).ToList();
            var bad = new List<string>();
            if (!HlKept(_tgBag)) bad.Add("背包不在店里也不在背包槽：" + HlWhere(_tgBag));
            if (lost.Count > 0) bad.Add("包里少了 " + lost.Count + " 件");
            if (raw.Count > 0) bad.Add("名字变方框：" + string.Join("、", raw.ToArray()));
            return bad.Count == 0 ? "对：背包在 " + HlWhere(_tgBag) + "，里面 " + now.Count + " 件（出门时 " + _tgBagUids.Count + "）" : "不对：" + string.Join("；", bad.ToArray());
        }
    }
}
#endif
