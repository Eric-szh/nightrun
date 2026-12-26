using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static class TurretItem
    {

        public const string HpTag = "nightrun.turret_hp";

        public const string LevelTag = "nightrun.tp_level", NodesTag = "nightrun.tp_nodes", DurTag = "nightrun.tp_dur";

        public const string LostTag = "nightrun.tp_lost";

        public static bool Is(GameItem item) { return item != null && item.identifier == TurretParts.TurretId; }

        public static TurretPartDef PartOf(GameItem item) { return item != null && item.identifier != null && item.identifier.StartsWith("nightrun.tp_", StringComparison.Ordinal) ? TurretParts.Of(item.identifier) : null; }


        public static string TextOf(string id)
        {
            if (id == TurretParts.TurretId) return "nightrun.item.turret";
            TurretPartDef d = TurretParts.Of(id);
            return d != null ? d.Text : null;
        }




        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(TurretParts.TurretId);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, "nightrun_turret");
            item.name = Loc.T("nightrun.item.turret_name");
            item.shortDescription = Loc.T("nightrun.item.turret_desc");
            item.flavorText = Loc.T("nightrun.item.turret_flavor");
            item.unitValue = TurretParts.TurretPrice;
            SetTypes(item);
            AudioHelper.InitArmour(item);
            AddWindow(item);
            DragRules.Attach(item);
            return item;
        }


        private static string PartDesc(TurretPart p)
        {
            bool spare = p.Def.Kind == TurretPartKind.Laser && p.Gain(2) > 0;
            return Loc.T(p.Def.Text + (spare ? "_desc_spare" : "_desc"), TurretParts.LaserRange);
        }

        public static GameItem MakePart(TurretPartDef d)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(d.Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, d.Sprite);
            item.name = Loc.T(d.Text + "_name");
            item.shortDescription = PartDesc(new TurretPart { Def = d });
            item.unitValue = d.Price;
            SetTypes(item);
            DragRules.Attach(item);
            return item;
        }





        internal static string[] TypesOf(string id)
        {
            if (id == TurretParts.TurretId) return new[] { "TOOL", "MODDABLE" };
            TurretPartDef d = TurretParts.Of(id);
            if (d == null) return null;
            switch (d.Kind)
            {
                case TurretPartKind.Gun:
                case TurretPartKind.Laser: return new[] { "WEAPON", "MODULE" };
                case TurretPartKind.Speaker:
                case TurretPartKind.Marker: return new[] { "TOOL", "MODULE" };
                default: return d.IsArmor ? new[] { "ARMOR", "MODULE" } : new[] { "MODULE" };
            }
        }

        private static void SetTypes(GameItem item) { foreach (string t in TypesOf(item.identifier)) item.SetGameItemType(t); }





        public static bool Stock(GameItem turret, GameItem part)
        {
            GameGridInventory board = Board(turret);
            return board != null && PartOf(part) != null && board.childItems.Count == 0 && board.UncheckedAccept(part) && part.parentInventory == board;
        }


        private static void AddWindow(GameItem item)
        {
            if (item.contentWindow != null) return;
            PixelWindow built = null;
            try
            {
                var board = new GameGridInventory(TurretParts.GridW, TurretParts.GridH);
                var slot = new GameSlotInventory();
                built = MachineHelper.CreateMachineryWindow(true, new[] { MachineHelper.Panel(Loc.T("nightrun.turret.parts"), board, "nightrun_turret_parts", true), MachineHelper.PowerPanel(slot) });
                built.SetTitle(item.name);
                item.SetContentWindow(built);
                board.mayInventoryAddItemFunc = (it, inv) => PartOf(it) != null && GeneralHelper.IsItemOwned(it) && Shop(inv, true);
                board.mayInventoryRemoveItemFunc = (it, inv) => Shop(inv, false);
                slot.mayInventoryAddItemFunc = (it, inv) => GameBridge.IsCellItem(it) && GeneralHelper.IsItemOwned(it) && CellFree;
                slot.mayInventoryRemoveItemFunc = (it, inv) => CellFree;
                slot.maxSlotAddItemFunc = (it, inv, at) => 1;
                slot.SetBackgroundFadeSprite("Items/items_tool", "battery100", 0.5f, 0.5f);
                slot.onSlotAddItemFunc += (it, inv, at) => { if (AudioManager.Instance != null) AudioManager.Instance.Play3("battery_insert"); };
                slot.onSlotRemoveItemFunc += (it, inv, at) => { if (AudioManager.Instance != null) AudioManager.Instance.Play3("battery_removed"); };
            }
            catch (Exception e)
            {
                try
                {
                    if (built != null && item.contentWindow == built) item.SetContentWindow(null);
                    if (built != null) built.Destroy();
                }
                catch (Exception) { }
                ProbeLog.Line("!! [炮塔] 建零件盘出错，这一件没有格子：" + e.GetType().Name + ": " + e.Message);
            }
        }


        private static bool Shop(GameInventory inv, bool adding)
        {
            if (!KnifeSlots.Night) return true;
            if (adding ? !UnityEngine.Input.GetMouseButton(0) : UnityEngine.Input.GetMouseButtonDown(0)) Toast.Bad(Loc.T("nightrun.turret.parts_shop"));
            return false;
        }


        private static bool CellFree { get { return !RunSession.Fighting || RunSession.GearOpenInRoom || GameBridge.SwappingCell; } }




        internal static GameGridInventory Board(GameItem turret)
        {
            if (!Is(turret) || turret.contentWindow == null) return null;
            List<GameGridInventory> l = GraphUtils.FindAllChildrenType<GameGridInventory>(turret.contentWindow);
            return l != null && l.Count > 0 ? l[0] : null;
        }


        internal static List<KeyValuePair<TurretPart, GameItem>> Parts(GameItem turret)
        {
            var l = new List<KeyValuePair<TurretPart, GameItem>>();
            GameGridInventory board = Board(turret);
            if (board == null) return l;
            foreach (GameItem it in board.childItems)
            {
                TurretPart p = Read(it);
                if (p != null) l.Add(new KeyValuePair<TurretPart, GameItem>(p, it));
            }
            return l;
        }

        internal static TurretBuild BuildOf(GameItem turret)
        {
            var l = new List<TurretPart>();
            foreach (KeyValuePair<TurretPart, GameItem> kv in Parts(turret)) l.Add(kv.Key);
            return TurretBuild.Of(l);
        }

        internal static TurretPart Read(GameItem it)
        {
            TurretPartDef d = PartOf(it);
            if (d == null) return null;
            var p = new TurretPart { Def = d, Cells = CellsOf(it.modifiedShape ?? it.shape), Level = Math.Min(d.MaxLevel, MyArm.Level(it, LevelTag)), Dur = it.IsTag(DurTag) ? MyArm.Level(it, DurTag) : -1, Lost = MyArm.Level(it, LostTag) };
            string nodes = MyArm.Str(it, NodesTag) ?? "";
            for (int i = 0; i < p.Nodes.Length && i < nodes.Length; i++) p.Nodes[i] = Math.Max(0, nodes[i] - '0');
            return p;
        }

        private static Pos[] CellsOf(GridShape s)
        {
            var l = new List<Pos>();
            for (int y = 0; s != null && y < s.globalHeight; y++)
                for (int x = 0; x < s.globalWidth; x++)
                    if (s.Get(s.minX + x, s.minY + y) != 0) l.Add(new Pos(s.minX + x, s.minY + y));
            return l.ToArray();
        }

        public static int HpOf(GameItem turret) { return turret.IsTag(HpTag) ? Math.Max(0, Math.Min(TurretParts.Hp, MyArm.Level(turret, HpTag))) : TurretParts.Hp; }


        internal static void SetTag(GameItem item, string tag, int value)
        {
            item.ModifyTag(tag, t => t.Enable().SetInt(value), true);
            item.SyncModifiedState();
        }

        internal static void SetTag(GameItem item, string tag, string value)
        {
            item.ModifyTag(tag, t => t.Enable().SetString(value), true);
            item.SyncModifiedState();
        }




        internal static void Hook()
        {
            TurretBuild.FromItem = x =>
            {
                var item = (GameItem)x;
                RulesConfig cfg = RunSession.Config;
                GameItem cell = GameBridge.CellIn(item);
                int energy = cell != null ? GameBridge.ChargeOf(cell, cfg).Energy : 0;
                return new Dictionary<string, object> { { "hp", HpOf(item) }, { "states", new Dictionary<string, object> { { TurretBuild.StateName, BuildOf(item).StateOf(energy * 10, cfg) } } } };
            };
            TurretBuild.ToItem = (x, hp, dur) =>
            {
                var item = (GameItem)x;
                if (hp != HpOf(item)) SetTag(item, HpTag, hp);

                List<TurretPart> armor = BuildOf(item).Armor;
                foreach (KeyValuePair<TurretPart, GameItem> kv in Parts(item))
                {
                    int i = armor.FindIndex(p => p.Def == kv.Key.Def && p.Cells[0] == kv.Key.Cells[0]);
                    if (i >= 0 && i < dur.Length && dur[i] != kv.Key.Now) SetTag(kv.Value, DurTag, dur[i]);
                }
            };
        }




        internal static void Tip(TipSink b, GameItem item)
        {
            if (Is(item)) TurretTip(b, item);
            else if (PartOf(item) != null) { item.shortDescription = PartDesc(Read(item)); PartTip(b, Read(item)); TurretUpgrade.Tip(b, item); }
            TurretRepair.Tip(b, item);
        }

        private static void TurretTip(TipSink b, GameItem item)
        {
            RulesConfig cfg = RunSession.Config;
            TurretBuild t = BuildOf(item);
            Unit u = AllyGear.OnField(item);
            int hp = u != null ? Math.Max(0, u.Hp) : HpOf(item), prot, eff;
            if (u != null && u.Kit != null) RunSession.Current.ArmorShown(u, u.Kit.Dur, out prot, out eff);
            else t.ArmorShown(cfg, out prot, out eff);
            b.AddLine(Loc.T("nightrun.turret.item_head", hp, TurretParts.Hp));
            GameBridge.TipLine(b, Loc.T("nightrun.turret.tip_gain", t.ApGain, t.ApMax), true);
            if (hp == 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.item_broken"), true);
            GameItem cell = GameBridge.CellIn(item);
            GameBridge.TipLine(b, cell != null ? Loc.T("nightrun.turret.item_cell", GameBridge.ChargeOf(cell, cfg).Energy) : Loc.T("nightrun.turret.item_no_cell"), true);
            foreach (TurretArm a in t.Arms)
            {
                GameBridge.TipLine(b, Loc.T("nightrun.turret.item_arm", ArmName(a.Part.Def), ArmLine(a)), true);
                NodeLines(b, a.Part);
            }
            if (prot > 0 || eff > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.item_armor", prot, eff), true);
            b.AddLine(Loc.T("nightrun.turret.open_parts"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }

        private static string ArmName(TurretPartDef d) { return Loc.T("nightrun.turret." + d.Arm); }


        private static string ArmLine(TurretArm a)
        {
            switch (a.Part.Def.Kind)
            {
                case TurretPartKind.Gun: return Loc.T("nightrun.turret.arm_gun", a.Ap, TurretBuild.ShotsOf(a), TurretBuild.DamageOf(a, RunSession.Config), TurretBuild.GunReach);
                case TurretPartKind.Laser: return Loc.T("nightrun.turret.arm_laser", a.Ap, TurretBuild.LaserDamageOf(a), TurretParts.LaserRange);
                case TurretPartKind.Speaker: return Loc.T("nightrun.turret.arm_speaker", a.Ap, TurretBuild.CallRangeOf(a), TurretBuild.CallRoundsOf(a));
                default: return Loc.T("nightrun.turret.arm_marker", a.Ap, TurretBuild.MarkRangeOf(a), TurretBuild.MarksOf(a), TurretBuild.MarkHitOf(a));
            }
        }


        private static void NodeLines(TipSink b, TurretPart p)
        {
            var done = new List<string>();
            for (int i = 0; p.Def.Nodes != null && i < p.Def.Nodes.Length; i++)
                if (p.NodeLevel(i) > 0) done.Add("<nobr>" + Loc.T(p.Def.Nodes[i].Text) + " " + p.NodeLevel(i) + "/" + p.Def.Nodes[i].Max + "</nobr>");
            for (int i = 0; i < done.Count; i += 2)
                GameBridge.TipLine(b, Loc.T("nightrun.turret.nodes", string.Join(Loc.T("nightrun.arm.join"), done.GetRange(i, Math.Min(2, done.Count - i)).ToArray())), true);
        }


        private static int Worn(TurretPart p, int full)
        {
            return new ArmorPiece { Dur = p.Now, Max = p.Max }.ByDur(full);
        }

        private static void PartTip(TipSink b, TurretPart p)
        {
            TurretPartDef d = p.Def;
            TurretArm alone = d.IsWeapon ? TurretBuild.Of(new[] { p }).Arms[0] : null;
            switch (d.Kind)
            {
                case TurretPartKind.Gun:
                case TurretPartKind.Laser:
                case TurretPartKind.Speaker:
                case TurretPartKind.Marker:
                    b.AddLine(Loc.T("nightrun.turret.part_arm", ArmLine(alone)));
                    NodeLines(b, p);
                    break;
                case TurretPartKind.Plate:
                case TurretPartKind.Lining: b.AddLine(Loc.T("nightrun.turret.part_armor", Worn(p, d.Prot), Worn(p, d.Eff), p.Now, p.Max, Worn(p, d.Temp))); break;
                case TurretPartKind.Capacitor: b.AddLine(Loc.T("nightrun.turret.part_capacitor", TurretParts.CapacitorAp + TurretParts.CapacitorPerLevel * p.Level)); break;
                case TurretPartKind.Charger:
                    b.AddLine(Loc.T("nightrun.turret.part_charger", TurretParts.ChargerAp));
                    if (p.Level > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.part_charger_save", TurretParts.ChargerSavePct * p.Level), true);
                    break;
                case TurretPartKind.Saver: b.AddLine(Loc.T("nightrun.turret.part_saver", TurretParts.SaverAp, TurretParts.LeastAp)); break;
                case TurretPartKind.Booster:
                    b.AddLine(Loc.T("nightrun.turret.part_booster"));
                    GameBridge.TipLine(b, Loc.T("nightrun.turret.boost_gun", TurretParts.BoostShots), true);
                    GameBridge.TipLine(b, Loc.T("nightrun.turret.boost_laser", TurretParts.BoostLaserPct), true);
                    GameBridge.TipLine(b, Loc.T("nightrun.turret.boost_speaker", TurretParts.BoostCallRange), true);
                    GameBridge.TipLine(b, Loc.T("nightrun.turret.boost_marker", TurretParts.BoostMarks), true);
                    break;
            }
            if ((d.Kind == TurretPartKind.Saver || d.Kind == TurretPartKind.Booster) && p.Level > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.part_slant"), true);
            if (d.MaxLevel > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.part_level", p.Level, d.MaxLevel), true);
        }
    }
}
