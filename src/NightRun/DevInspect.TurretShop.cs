#if !NR_RELEASE

using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{

    internal static partial class DevInspect
    {
        private static void AddTurretShopSteps()
        {
            _room = "turretshop";
            _rpMade.Clear();
            KeepAfterLeave = true;
            MCheck("ts-night", "夜行途中：废金属拖到炮塔上不收、不扣", () =>
            {
                GameItem t = RpMake(TurretLoot.Shelf, true), scrap = RpMake(TurretRepair.ScrapId, true);
                if (!RunSession.Active || t == null || scrap == null) return "不对：不在夜行里，或造不出来";
                TurretItem.SetTag(t, TurretItem.HpTag, 5);
                bool can = new TurretRepair.BodyRule().Can(scrap, t);
                bool ok = !can && new TurretRepair.BodyRule().Refusal(scrap, t) == Loc.T("nightrun.tip.drag_repair_shop", DragRules.Name(t));
                RpCleanup();
                return (ok ? "对" : "不对") + "：收 " + can;
            });
            _steps.Add(new Step
            {
                Slug = "ts-home", Name = "回店（不截图）", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) RunSession.DevHomeDirect(); return true; }
            });

            MCheck("ts-loot", "夜里开出来的炮塔：3×3、里面正好一件连发枪、生命是满的；十件零件都造得出、有名字、有价", () =>
            {
                var r = new List<string>();
                GameItem t = GameBridge.DevLoot(TurretLoot.Shelf);
                if (t == null) return "不对：造不出炮塔";
                _rpMade.Add(t);
                List<string> inside = TurretItem.Parts(t).Select(kv => kv.Value.identifier).ToList();
                bool ok = inside.Count == 1 && inside[0] == TurretLoot.Inside && TurretItem.HpOf(t) == TurretParts.Hp && TurretItem.Parts(t).All(kv => GeneralHelper.IsItemOwned(kv.Value) == GeneralHelper.IsItemOwned(t));
                foreach (TurretPartDef d in TurretParts.All)
                {
                    GameItem p = RpMake(d.Id, true);
                    if (p != null && !p.name.StartsWith("nightrun.") && p.unitValue == d.Price) continue;
                    ok = false;
                    r.Add(d.Id + (p == null ? " 造不出" : " 名字 " + p.name + "、价 " + p.unitValue));
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：里面是 " + string.Join("、", inside.ToArray()) + "；" + string.Join("；", r.ToArray());
            });

            MCheck("ts-body", "店里：炮塔生命 5 拖废金属 → 25、少一块；满的不收；0 而且没有普通电子元件不收、什么都不扣；有的话 → 20、两样各少一个", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                foreach (GameItem it in new List<GameItem>(EmporiumEntry.Instance.GetAllOwnedItems())) if (it != null && it.identifier == MyArm.Common) it.Destroy();
                GameItem t = RpMake(TurretLoot.Shelf, true), scrap = RpMake(TurretRepair.ScrapId, true);
                if (t == null || scrap == null) return "不对：造不出来";
                GraphUtils.EmporiumTryAdd(t);
                GraphUtils.EmporiumTryAdd(scrap);
                scrap.SetUnitCount(3);
                var r = new List<string>();
                bool ok = true;
                TurretItem.SetTag(t, TurretItem.HpTag, 5);
                ok &= TsTip(t, "nightrun.turret.repair_hint", r);
                MyArm.DevSounds.Clear();
                DevDrop(scrap, t);
                ok &= TsWant(r, "修一次响几声棘轮", MyArm.DevSounds.Count(x => x == "ratchet"), 1);
                ok &= TsWant(r, "生命 5 修一次", TurretItem.HpOf(t), 25) & TsWant(r, "剩几块", scrap.unitCount, 2);
                TurretItem.SetTag(t, TurretItem.HpTag, TurretParts.Hp);
                ok &= TsTip(t, "nightrun.tip.armor_repaired", r);
                DevDrop(scrap, t);
                ok &= TsWant(r, "满的不扣", scrap.unitCount, 2);
                TurretItem.SetTag(t, TurretItem.HpTag, 0);
                ok &= TsTip(t, "nightrun.turret.repair_broken", r);
                DevDrop(scrap, t);
                ok &= TsWant(r, "没元件不修", TurretItem.HpOf(t), 0) & TsWant(r, "没元件不扣", scrap.unitCount, 2);

                GameItem baton = RpMake("stun_baton", true), used = RpMake(MyArm.Common, true);
                GraphUtils.EmporiumTryAdd(baton);
                bool on = Put(baton, 0, used);
                DevDrop(scrap, t);
                ok &= on & TsWant(r, "警棍上的不拆（装上了 " + on + "）", TurretItem.HpOf(t), 0) & TsWant(r, "不扣", scrap.unitCount, 2);
                baton.Destroy();
                _rpMade.Remove(baton);
                _rpMade.Remove(used);
                GameItem part = RpMake(MyArm.Common, true);
                GraphUtils.EmporiumTryAdd(part);
                DevDrop(scrap, t);
                _rpMade.Remove(part);
                ok &= TsWant(r, "有元件修好", TurretItem.HpOf(t), 20) & TsWant(r, "剩几块", scrap.unitCount, 1) & TsWant(r, "元件剩几个", MyArm.Owned(MyArm.Common), 0);
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });

            MCheck("ts-armor", "店里：耐久剩 30 的钢板、衬层拖上金属锭 → 修满、满耐久少 1 点、锭用掉；满的不收", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                var r = new List<string>();
                bool ok = true;
                foreach (string id in new[] { TurretLoot.Plate, TurretLoot.Lining })
                {
                    GameItem p = RpMake(id, true), ing = RpMake(IngotRepair.IngotId, true);
                    if (p == null || ing == null) return "不对：造不出来";
                    GraphUtils.EmporiumTryAdd(p);
                    GraphUtils.EmporiumTryAdd(ing);
                    ing.SetUnitCount(2);
                    TurretItem.SetTag(p, TurretItem.DurTag, 30);
                    ok &= TsTip(p, "nightrun.tip.armor_ingot_hint", r);
                    MyArm.DevSounds.Clear();
                    DevDrop(ing, p);
                    ok &= TsWant(r, "修一次响几声棘轮", MyArm.DevSounds.Count(x => x == "ratchet"), 1);
                    ok &= TsWant(r, id + " 修后耐久", TurretItem.Read(p).Now, TurretItem.PartOf(p).DurAt(0) - 1) & TsWant(r, "锭剩几块", ing.unitCount, 1);
                    ok &= TsTip(p, "nightrun.tip.armor_repaired", r);
                    DevDrop(ing, p);
                    ok &= TsWant(r, "满的不扣", ing.unitCount, 1);
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });

            MCheck("ts-sound", "炮塔、鼠群用的声音，声音表里都有", () =>
            {
                AudioManager am = AudioManager.Exists ? AudioManager.Instance : null;
                if (am == null || am.audioDirectory == null) return "不对：没有声音表";
                string[] missing = TurretSfx.DevAll().Where(id => !am.audioDirectory.HasAudioClip(id)).ToArray();
                var turret = new Unit { Kind = "nightrun:turret" };
                var other = new Unit { Kind = "nightrun:dog" };
                foreach (EventType e in new[] { EventType.AllyPlaced, EventType.AllyTaken, EventType.UnitDown })
                    if (TurretSfx.IdOf(new BattleEvent { Type = e }, turret) == null || TurretSfx.IdOf(new BattleEvent { Type = e }, other) != null) return "不对：" + e + " 没认出炮塔，或把别的友方也算上了";
                if (!TurretSfx.Metal(turret) || TurretSfx.Metal(other)) return "不对：打中它的那一声认错了";
                return missing.Length == 0 ? "对：" + TurretSfx.DevAll().Count + " 个都在，场上的炮塔认得出" : "不对：没有 " + string.Join("、", missing);
            });
            AddTurretTipSteps();
        }


        private static void AddTurretTipSteps()
        {
            GameItem now = null;
            Action<string, string, Func<GameItem>, string[]> tip = (slug, name, make, keys) => TuTipStep(slug, "提示框：" + name, "整张：字都在框里、没压行、没出屏，说明没写死的键名",
                () => { if (DeadItems.IsDead(now)) now = null; return now ?? (now = make()); }, () => keys.Select(k => Loc.T(k)).ToArray());
            Action<string> drop = slug => MCheck(slug + "-end", "收起提示框，扔掉这一件", () => { bool ok; DevTip(null, out ok); if (now != null) now.Destroy(); now = null; return ok ? "对" : "不对"; });
            foreach (TurretPartDef d in TurretParts.All)
            {
                TurretPartDef def = d;
                string slug = "ts-tip-" + d.Kind.ToString().ToLowerInvariant();
                var keys = new List<string> { "nightrun.turret." + (d.Nodes != null && d.Nodes.Length > 0 ? "up_graph" : "up_small") };
                if (d.Kind == TurretPartKind.Plate || d.Kind == TurretPartKind.Lining) keys.Add("nightrun.tip.armor_ingot_hint");
                tip(slug, d.Id, () => TuGive(def.Id), keys.ToArray());
                drop(slug);
            }
            tip("ts-tip-spare", "升了识别的激光炮：说明里没有“包括你”", () => { GameItem p = TuGive(TurretParts.Of(TurretPartKind.Laser).Id); if (p != null) TurretItem.SetTag(p, TurretItem.NodesTag, "3010"); return p; },
                new[] { "nightrun.turret.up_graph" });
            MCheck("ts-tip-spare-desc", "说明换成了不伤到你的那一句", () => now != null && now.shortDescription == Loc.T("nightrun.item.tp_laser_desc_spare", TurretParts.LaserRange) ? "对" : "不对：" + (now != null ? now.shortDescription : "没有这件"));
            drop("ts-tip-spare");
            Func<int, GameItem> body = hp => { GameItem t = TuGive(TurretLoot.Shelf); if (t != null) TurretItem.SetTag(t, TurretItem.HpTag, hp); return t; };
            tip("ts-tip-hurt", "受伤的炮塔", () => body(30), new[] { "nightrun.turret.open_parts", "nightrun.turret.repair_hint" });
            drop("ts-tip-hurt");
            tip("ts-tip-broken", "打坏的炮塔", () => body(0), new[] { "nightrun.turret.open_parts", "nightrun.turret.repair_broken" });
            drop("ts-tip-broken");
            tip("ts-tip-rat", "活老鼠", () => RpRat(5, 400, 100), new[] { "nightrun.ratpack_item.rat_hint" });
            drop("ts-tip-rat");
            tip("ts-tip-pack", "鼠群", () =>
            {
                GameItem a = RpRat(5, 400, 100);
                RpDrop(RpRat(5, 400, 100), a);
                RpDrop(RpRat(5, 400, 100), RatPackItem.PackOf(a));
                return RatPackItem.PackOf(a);
            }, new[] { "nightrun.ratpack_item.open_hint", "nightrun.ratpack_item.add_hint" });
            drop("ts-tip-pack");
            MCheck("ts-tip-done", "关掉库存", () => { StoreShelf.Close("测试"); return "对"; });
        }

        private static bool TsWant(List<string> r, string what, int got, int want)
        {
            r.Add(what + " " + got + (got == want ? "" : "（该 " + want + "）"));
            return got == want;
        }

        private static bool TsTip(GameItem it, string key, List<string> r, params object[] args)
        {
            bool has = GameBridge.DevTooltipText(it).Contains(Loc.T(key, args));
            if (!has) r.Add(it.identifier + " 提示框没有“" + Loc.T(key, args) + "”");
            return has;
        }
    }
}
#endif
