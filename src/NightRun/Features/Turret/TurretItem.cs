using System;
using System.Collections.Generic;
using NightRun.Rules;
using NightRunBuiltIn;

namespace NightRun
{





    internal static class TurretItem
    {

        public const string HpTag = "nightrun.turret_hp";

        public const string LevelTag = "nightrun.tp_level", NodesTag = "nightrun.tp_nodes", DurTag = "nightrun.tp_dur";

        public const string LostTag = "nightrun.tp_lost";

        public static bool Is(GameItem item) { return item != null && item.identifier == TurretParts.TurretId; }
        public static TurretPartDef PartOf(GameItem item) { return item != null ? TurretParts.Of(item.identifier) : null; }

        internal static TurretPartDef[] OwnParts { get { return Array.FindAll(TurretParts.All, d => d.IsOwn); } }


        public static string TextOf(string id)
        {
            if (id == TurretParts.TurretId) return "nightrun.item.turret";
            TurretPartDef d = TurretParts.Of(id);
            return d != null && d.IsOwn ? d.Text : null;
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
            AllyText t = p.Def.DescOf(p);
            return t != null ? Say(p.Def, t) : Loc.T(p.Def.Text + "_desc");
        }


        private static string Say(TurretPartDef d, AllyText t) { return ModText.Of(d.Source, t); }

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
            return d != null ? d.Types : null;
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
                if (RegisteredTree.It.Is(item)) TakeAll.Under(built, new MachineryButton(Loc.T("nightrun.upgrade.open"), () => ProbeLog.Try("炮塔：改造", () => RegisteredTree.It.Open(item, null, true)), 48, 16), "nightrun_turret_tree");
                built.SetTitle(item.name);
                item.SetContentWindow(built);
                board.mayInventoryAddItemFunc = (it, inv) => !_emptying && PartOf(it) != null && GeneralHelper.IsItemOwned(it) && Shop(inv, true);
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




        internal const string BoardTag = "nightrun.turret_board";


        internal static List<BoardPlaced> Placed(GameItem turret) { return BoardPlaced.Read(MyArm.Str(turret, BoardTag)); }


        internal static List<Pos> Cells(GameItem turret) { return BoardKind.Turret.Cells(Placed(turret)); }


        internal static void Attach(GameItem turret, List<BoardPlaced> on)
        {
            Pos was = BoardKind.Turret.Origin(Placed(turret)), now = BoardKind.Turret.Origin(on);
            GameGridInventory board = Board(turret);
            var parts = new List<KeyValuePair<GameItem, GridShape>>();
            if (was != now)
                foreach (GameItem it in new List<GameItem>(board.childItems))
                {
                    GridShape s = it.modifiedShape;
                    parts.Add(new KeyValuePair<GameItem, GridShape>(it, new GridShapeBuilder(s).SetPosition(s.minX + now.X - was.X, s.minY + now.Y - was.Y).Build()));
                    board.Expel(it);
                }
            SetTag(turret, BoardTag, BoardPlaced.Write(on));
            Reshape(turret);
            foreach (KeyValuePair<GameItem, GridShape> p in parts) HomeReturn.TryPlaceAt(p.Key, board, p.Value, p.Key.unitCount, "[炮塔]");
            ProbeLog.Line("[炮塔] 零件盘接着 " + BoardPlaced.Write(on));
        }


        internal static List<GameItem> PartsOn(GameItem turret, BoardPlaced p)
        {
            Pos at = BoardKind.Turret.Origin(Placed(turret));
            var l = new List<GameItem>();
            foreach (KeyValuePair<TurretPart, GameItem> kv in Parts(turret)) if (Array.Exists(kv.Key.Cells, c => Array.IndexOf(p.Cells, new Pos(c.X - at.X, c.Y - at.Y)) >= 0)) l.Add(kv.Value);
            return l;
        }


        internal static void DropLost()
        {
            foreach (GameItem turret in ItemPlaces.Ask(PlaceRules.ArmOwned, "炮塔").Gather())
            {
                if (!Is(turret)) continue;
                List<BoardPlaced> on = Placed(turret), lost = on.FindAll(p => BoardKind.Turret.Piece(p.Id) == null);
                foreach (BoardPlaced p in lost)
                {
                    List<GameItem> off = PartsOn(turret, p);
                    _emptying = true;
                    try { foreach (GameItem it in off) GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, it, -1); }
                    finally { _emptying = false; }
                    int left = PartsOn(turret, p).Count;
                    ProbeLog.Line("[炮塔] 扩展 " + p.Id + " 没有模组登了，退回零件 " + (off.Count - left) + "/" + off.Count + " 件");
                    if (left == 0) on.Remove(p);
                }
                if (lost.Count > 0) Attach(turret, on);
            }
        }
        private static bool _emptying;


        internal static void Reshape(GameItem turret) { Reshape(turret, Cells(turret)); }

        private static void Reshape(GameItem turret, List<Pos> cells)
        {
            GameGridInventory board = Board(turret);
            if (board == null) return;
            int w;
            string shape = BoardKind.Shape(cells, out w);
            board.renderDynamicBackground = false;
            board.ForceRecomputeDynamicBackground();
            board.SetShape(shape, w);
            for (TreeNodeRender n = board.handler; n != null; n = n.parent) if (n.element != null) n.element.Validate();
            if (turret.contentWindow.IsVisible()) turret.contentWindow.FixBounds();
        }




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

        public static int HpOf(GameItem turret) { int max = HpMax(turret); return turret.IsTag(HpTag) ? Math.Max(0, Math.Min(max, MyArm.Level(turret, HpTag))) : max; }

        public static int HpMax(GameItem turret) { return TurretBuild.HpMax(RegisteredTree.MarksOn(turret)); }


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
                CellCharge charge = cell != null ? GameBridge.ChargeOf(cell, cfg) : default(CellCharge);
                return new Dictionary<string, object> { { "hp", HpOf(item) }, { "states", BuildOf(item).StatesOf(RegisteredTree.MarksOn(item), charge.Energy * 10, charge.MaxEnergy * 10, cfg) } };
            };

            TurretBuild.Grow = (x, n) => { var item = (GameItem)x; int hp = MyArm.Level(item, HpTag); if (item.IsTag(HpTag) && hp > 0) SetTag(item, HpTag, hp + n); };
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
            else if (PartOf(item) != null) { if (PartOf(item).IsOwn) item.shortDescription = PartDesc(Read(item)); PartTip(b, Read(item)); TurretUpgrade.Tip(b, item); }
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
            b.AddLine(Loc.T("nightrun.turret.item_head", hp, HpMax(item)));
            foreach (string row in TreeRows(item.identifier, RegisteredTree.MarksOn(item))) GameBridge.TipLine(b, row, true);
            GameBridge.TipLine(b, Loc.T("nightrun.turret.tip_gain", t.ApGain, t.ApMax), true);
            if (t.Walk > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.tip_walk", t.Walk), true);
            if (hp == 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.item_broken"), true);
            GameItem cell = GameBridge.CellIn(item);
            GameBridge.TipLine(b, cell != null ? Loc.T("nightrun.turret.item_cell", GameBridge.ChargeOf(cell, cfg).Energy) : Loc.T("nightrun.turret.item_no_cell"), true);
            foreach (TurretArm a in t.Arms)
            {
                AllyText line = TurretBuild.LineOf(a, cfg);
                if (line != null) GameBridge.TipLine(b, Loc.T("nightrun.turret.item_arm", ModText.Of(a.Part.Def.Source, a.Part.Def.ArmName), Say(a.Part.Def, line)), true);
                NodeLines(b, a.Part);
            }
            if (prot > 0 || eff > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.item_armor", prot, eff), true);
            b.AddLine(Loc.T("nightrun.turret.open_parts"), color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }


        private static void NodeLines(TipSink b, TurretPart p)
        {
            var done = new List<string>();
            for (int i = 0; p.Def.Nodes != null && i < p.Def.Nodes.Length; i++)
                if (p.NodeLevel(i) > 0) done.Add(Loc.T(p.Def.Nodes[i].Text) + " " + p.NodeLevel(i) + "/" + p.Def.Nodes[i].Max);
            foreach (string row in Pairs("nightrun.turret.nodes", done)) GameBridge.TipLine(b, row, true);
        }


        internal static IEnumerable<string> TreeRows(string item, string marks) { return Pairs("nightrun.turret.item_tree", RegisteredTree.Working(item, marks)); }


        private static IEnumerable<string> Pairs(string key, List<string> done)
        {
            for (int i = 0; i < done.Count; i += 2)
                yield return Loc.T(key, string.Join(Loc.T("nightrun.arm.join"), done.GetRange(i, Math.Min(2, done.Count - i)).ConvertAll(x => "<nobr>" + x + "</nobr>").ToArray()));
        }


        private static int Worn(TurretPart p, int full)
        {
            return new ArmorPiece { Dur = p.Now, Max = p.Max }.ByDur(full);
        }

        private static void PartTip(TipSink b, TurretPart p)
        {
            TurretPartDef d = p.Def;
            var rows = new List<string>();
            if (d.IsWeapon)
            {
                AllyText line = TurretBuild.LineOf(TurretBuild.Of(new[] { p }).Arms[0], RunSession.Config);
                if (line != null) rows.Add(Loc.T("nightrun.turret.part_arm", Say(d, line)));
            }
            if (d.IsArmor) rows.Add(Loc.T("nightrun.turret.part_armor", Worn(p, d.Prot), Worn(p, d.Eff), p.Now, p.Max, Worn(p, d.Temp)));
            foreach (AllyText t in d.LinesOf(p.Level)) rows.Add(Say(d, t));
            if (d.NextBoost > 0) foreach (TurretPartDef arm in TurretParts.All) if (arm.BoostLine != null) rows.Add(Say(arm, arm.BoostLine));
            for (int i = 0; i < rows.Count; i++) if (i == 0) b.AddLine(rows[i]); else GameBridge.TipLine(b, rows[i], true);
            NodeLines(b, p);
            if ((d.NextAp > 0 || d.NextBoost > 0) && p.Level > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.part_slant"), true);
            if (d.MaxLevel > 0) GameBridge.TipLine(b, Loc.T("nightrun.turret.part_level", p.Level, d.MaxLevel), true);
        }
    }
}
