using System;
using NightRun.Rules;

namespace NightRun
{





    internal static class TurretRepair
    {
        public const string ScrapId = "scrap_metal";
        public const int HpPerScrap = 20;

        public const int LostPerMend = 1;

        private static bool InShop { get { return !RunSession.Active && !RunSession.Fighting; } }


        internal sealed class BodyRule : DragRule
        {
            public override string Tag { get { return "修炮塔"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == ScrapId; }
            public override bool IsTarget(GameItem target) { return TurretItem.Is(target); }
            public override bool Can(GameItem dragged, GameItem target) { return InShop && Hurt(target) && !NoElectronic(target); }
            public override bool Do(GameItem dragged, GameItem target) { return Can(dragged, target) && Mend(dragged, target); }
            public override bool Kept(GameItem target) { return TurretItem.HpOf(target) > 0; }

            public override string Why(GameItem dragged, GameItem target)
            {
                return "生命 " + TurretItem.HpOf(target) + "/" + TurretParts.Hp + (InShop ? "" : "，不在店里") + (NoElectronic(target) ? "，没有普通电子元件" : "");
            }

            public override string Refusal(GameItem dragged, GameItem target)
            {
                return NotNow(target) ?? (!Hurt(target) ? Loc.T("nightrun.tip.drag_repair_full", DragRules.Name(target))
                    : NoElectronic(target) ? Loc.T("nightrun.turret.repair_need") : null);
            }
        }


        internal sealed class ArmorRule : DragRule
        {
            public override string Tag { get { return "修炮塔装甲"; } }
            public override bool IsDragged(GameItem dragged) { return dragged.identifier == IngotRepair.IngotId; }
            public override bool IsTarget(GameItem target) { return IsArmor(target); }
            public override bool Can(GameItem dragged, GameItem target) { return InShop && Worn(target); }
            public override bool Do(GameItem dragged, GameItem target) { return Can(dragged, target) && MendArmor(dragged, target); }
            public override bool Kept(GameItem target) { return !Worn(target); }
            public override string Why(GameItem dragged, GameItem target) { return "耐久 " + DurText(target) + (InShop ? "" : "，不在店里"); }
            public override string Refusal(GameItem dragged, GameItem target)
            {
                return NotNow(target) ?? (!Worn(target) ? Loc.T("nightrun.tip.drag_repair_full", DragRules.Name(target)) : null);
            }
        }


        private static string NotNow(GameItem target)
        {
            if (RunSession.Fighting) return Loc.T("nightrun.tip.drag_repair_fighting", DragRules.Name(target));
            return RunSession.Active ? Loc.T("nightrun.tip.drag_repair_shop", DragRules.Name(target)) : null;
        }



        private static bool Hurt(GameItem turret) { return TurretItem.HpOf(turret) < TurretParts.Hp; }
        private static bool NoElectronic(GameItem turret) { return TurretItem.HpOf(turret) == 0 && Electronic() == null; }

        private static bool Mend(GameItem scrap, GameItem turret)
        {
            int was = TurretItem.HpOf(turret);
            if (was == 0)
            {
                GameItem part = Electronic();
                if (part == null) return false;
                UseOne(part);
            }
            UseOne(scrap);
            int now = Math.Min(TurretParts.Hp, was + HpPerScrap);
            TurretItem.SetTag(turret, TurretItem.HpTag, now);
            MyArm.Ratchet();
            ProbeLog.Line("[炮塔] 废金属修：生命 " + was + " → " + now + (was == 0 ? "，另用掉一个普通电子元件" : ""));
            return true;
        }


        private static GameItem Electronic()
        {
            return ItemPlaces.Ask(PlaceRules.PartsInStore).First(it => it.identifier == MyArm.Common && ItemPlaces.Why(PlaceRules.ShockSlotFree, it) != PlaceNo.Mounted);
        }

        private static void UseOne(GameItem stack)
        {
            int have = Math.Max(1, stack.unitCount);
            if (have > 1) stack.SetUnitCount(have - 1);
            else stack.Destroy();
        }



        private static bool IsArmor(GameItem item)
        {
            TurretPartDef d = TurretItem.PartOf(item);
            return d != null && (d.Kind == TurretPartKind.Plate || d.Kind == TurretPartKind.Lining);
        }


        private static bool Worn(GameItem part) { TurretPart p = TurretItem.Read(part); return p.Now < p.Max && p.Max > 1; }

        private static string DurText(GameItem part) { TurretPart p = TurretItem.Read(part); return p.Now + "/" + p.Max; }

        private static bool MendArmor(GameItem ingot, GameItem part)
        {
            string was = DurText(part);
            UseOne(ingot);
            TurretItem.SetTag(part, TurretItem.LostTag, MyArm.Level(part, TurretItem.LostTag) + LostPerMend);
            TurretItem.SetTag(part, TurretItem.DurTag, -1);
            MyArm.Ratchet();
            ProbeLog.Line("[炮塔] 金属锭修 " + part.identifier + "：耐久 " + was + " → " + DurText(part));
            return true;
        }




        internal static void Tip(TipSink b, GameItem item)
        {
            bool body = TurretItem.Is(item);
            if (!InShop || (!body && !IsArmor(item))) return;
            DragRules.Attach(item);

            GameBridge.TipLine(b, body ? Loc.T("nightrun.turret.repair_scrap", HpPerScrap) : Loc.T("nightrun.turret.repair_armor", LostPerMend), true);
            b.AddLine(Loc.T(!body ? "nightrun.tip.armor_ingot_hint" : TurretItem.HpOf(item) == 0 ? "nightrun.turret.repair_broken" : "nightrun.turret.repair_hint"),
                color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
            if (body ? !Hurt(item) : !Worn(item)) b.AddLine(Loc.T("nightrun.tip.armor_repaired"), color: RenderHandler.ColorPalette.Cyan, keep: true);
        }
    }
}
