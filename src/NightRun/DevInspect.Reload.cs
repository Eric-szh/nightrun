#if !NR_RELEASE
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static string R8(string s) { ProbeLog.Line("[reload838] " + s); return s; }

        private static GameItem R8Spawn(string id) { return GameBridge.DevSpawnLoose(id); }


        private static GameItem R8Machine(string id)
        {
            GameItem m = R8Spawn(id);
            if (m == null) return null;
            string where;
            HomeReturn.SendToStore(m, x => x.parentInventory == null, false, out where);
            GameItem battery = R8Spawn("energy_credit_ext");
            if (battery != null)
            {
                GraphUtils.TryAcceptAll(m, battery, -1);
                if (battery.parentInventory == null) battery.Destroy();
            }
            return m;
        }

        private static bool R8Put(GameItem m, string id, StringBuilder bad)
        {
            GameItem it = R8Spawn(id);
            if (it == null) { bad.Append(" 生成不出 " + id); return false; }
            GraphUtils.TryAcceptAll(m, it, -1);
            if (it.parentInventory == null) { bad.Append(" 放不进 " + id); it.Destroy(); return false; }
            return true;
        }

        private static List<GameItem> R8Inside(GameItem m, string id)
        {
            var list = new List<GameItem>();
            foreach (GameItem it in GraphUtils.FindAllChildrenType<GameItem>(m)) if (it != null && it != m && it.identifier == id) list.Add(it);
            return list;
        }

        private static string R8Ids(GameItem m)
        {
            var sb = new StringBuilder();
            foreach (GameItem it in GraphUtils.FindAllChildrenType<GameItem>(m)) if (it != null && it != m) sb.Append(" " + it.identifier);
            return sb.ToString();
        }

        private static void R8Night(GameItem m) { m.onCycleEndSlotItemFunc(m, m.parentInventory, default(SlotMarker)); }


        private static int R8Run(GameItem m, string want)
        {
            for (int night = 1; night <= 40; night++)
            {
                R8Night(m);
                if (R8Inside(m, want).Count > 0) return night;
            }
            return -1;
        }

        private static void R8Unlock(string id) { PlayerStore.Instance.networkUpgrade[id].Unlock(); }

        private static string R8Stock()
        {
            var count = new Dictionary<string, int>();
            foreach (string id in StoreClientListSpec.GetReloadingStockIds()) { int n; count.TryGetValue(id, out n); count[id] = n + 1; }
            var sb = new StringBuilder("枪证 " + StoreClientListSpec.GetGunPermitLevel() + "：");
            foreach (var p in count) sb.Append(" " + p.Key + "×" + p.Value);
            return sb.ToString();
        }

        private static GameItem _r8Shown;
        private static StoreClient _r8Client;


        private static void R8Show(string slug, string name, string machine, int nights, params string[] parts)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Shot = true, Pause = 3f,
                Stage = () =>
                {
                    if (TargetBoard.IsOpen) TargetBoard.Close();
                    if (_r8Shown != null) { _r8Shown.contentWindow.Hide(); _r8Shown.Destroy(); }
                    GameItem m = R8Machine(machine);
                    var bad = new StringBuilder();
                    foreach (string id in parts) R8Put(m, id, bad);
                    for (int i = 0; i < nights; i++) R8Night(m);
                    m.contentWindow.Show();
                    m.contentWindow.ToFront();
                    _r8Shown = m;
                    R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + slug + " 里面" + R8Ids(m));
                    return true;
                }
            });
        }

        private static void AddReload838Steps()
        {
            _room = "reload838";
            KeepAfterLeave = true;

            MCheck("r8-wash", "复装机洗三种旧弹壳（12 号、.45、7.62）成干净弹壳", () =>
            {
                var bad = new StringBuilder(); var seen = new StringBuilder();
                string[,] rows = { { Abilities.UsedCasing12, "casing_box_12" }, { Abilities.UsedCasing45, Abilities.CasingBox45 }, { Abilities.UsedCasing762, Abilities.CasingBox762 } };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    GameItem press = R8Machine("ammo_press");
                    if (press == null) return "不对：复装机生成不出";
                    if (R8Put(press, rows[i, 0], bad))
                    {
                        int n = R8Run(press, rows[i, 1]);
                        if (n < 0) bad.Append(" " + rows[i, 0] + " 40 夜没洗出 " + rows[i, 1] + "（里面：" + R8Ids(press) + "）");
                        else seen.Append(" " + rows[i, 0] + "→" + rows[i, 1] + " " + n + " 夜");
                    }
                    press.Destroy();
                }
                return R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + seen);
            });

            MCheck("r8-press", "复装机配弹头、弹壳、底火、火药压出 .45、7.62 各三种和 12 号", () =>
            {
                var bad = new StringBuilder(); var seen = new StringBuilder();
                string[,] rows = {
                    { ModItems.Projectile45, Abilities.CasingBox45, ModItems.Ammo45 }, { ModItems.Projectile45Ap, Abilities.CasingBox45, ModItems.Ammo45P }, { ModItems.Projectile45Nl, Abilities.CasingBox45, ModItems.Ammo45Nl },
                    { ModItems.Projectile762, Abilities.CasingBox762, OwnGuns.Ammo762 }, { ModItems.Projectile762Ap, Abilities.CasingBox762, OwnGuns.Ammo762P }, { ModItems.Projectile762Nl, Abilities.CasingBox762, OwnGuns.Ammo762Nl },
                    { "projectile_12", "casing_box_12", "shotgun_ammo" } };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    GameItem press = R8Machine("ammo_press");
                    bool ok = R8Put(press, rows[i, 0], bad) & R8Put(press, rows[i, 1], bad) & R8Put(press, "primer", bad) & R8Put(press, "gun_powder", bad);
                    if (ok)
                    {
                        int n = R8Run(press, rows[i, 2]);
                        if (n < 0) bad.Append(" " + rows[i, 2] + " 40 夜没压出（里面：" + R8Ids(press) + "）");
                        else seen.Append(" " + rows[i, 2] + " " + n + " 夜");
                    }
                    press.Destroy();
                }
                return R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + seen);
            });

            MCheck("r8-print", "打印机放长夜 8 张芯片和料，打出弹头和干净弹壳", () =>
            {
                var bad = new StringBuilder(); var seen = new StringBuilder();
                var chips = new List<string>(ModItems.Chips45); chips.AddRange(ModItems.Chips762);
                foreach (string chipId in chips)
                {
                    GameItem printer = R8Machine("printer");
                    GameItem chip = R8Spawn(chipId);
                    if (printer == null || chip == null) { bad.Append(" 生成不出 printer / " + chipId); continue; }
                    bool ap = chipId == ModItems.Chip45Ap || chipId == ModItems.Chip762Ap;
                    if (ap || chipId == ModItems.Chip45 || chipId == ModItems.Chip762) R8Put(printer, "printer_module_metal", bad);
                    if (ap) R8Put(printer, "printer_module_cnc", bad);
                    string name = chip.name;
                    long price = chip.unitValue;
                    var needs = MachineProgressHelper.GetAdditionalRequiredItems(chip);
                    GraphUtils.TryAcceptAll(printer, chip, -1);
                    if (chip.parentInventory == null) { bad.Append(" 打印机不收 " + chipId); chip.Destroy(); printer.Destroy(); continue; }
                    foreach (var need in needs)
                        for (int k = 0; k < need.Item2; k++) R8Put(printer, need.Item1, bad);
                    string want = chipId.Replace("printer_chip_", "").Replace("casing_", "casing_box_");
                    int n = R8Run(printer, want);
                    if (n < 0) bad.Append(" " + chipId + " 40 夜没打出 " + want + "（里面：" + R8Ids(printer) + "）");
                    else
                    {
                        int units = 0;
                        foreach (GameItem it in R8Inside(printer, want)) units += AmmoPressHelper.GetUsesLeft(it);
                        seen.Append(" [" + name + " 标价 " + price + "] " + n + " 夜 " + units + " 个");
                    }
                    printer.Destroy();
                }
                return R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + seen);
            });

            MCheck("r8-recycle", "回收机：长夜的子弹和旧弹壳认得出、拆出零件", () =>
            {
                var bad = new StringBuilder(); var seen = new StringBuilder();
                string[] ids = { ModItems.Ammo45, ModItems.Ammo45P, ModItems.Ammo45Nl, OwnGuns.Ammo762, OwnGuns.Ammo762P, OwnGuns.Ammo762Nl, Abilities.UsedCasing12, Abilities.UsedCasing45, Abilities.UsedCasing762 };
                foreach (string id in ids)
                {
                    GameItem it = R8Spawn(id);
                    RecyclerHelper.Recipe rec = it != null ? RecyclerHelper.FindRecipe(it) : null;
                    if (rec == null) { bad.Append(" " + id + " 回收机不认"); if (it != null) it.Destroy(); continue; }
                    seen.Append(" " + id + "(值 " + it.unitValue + ")=");
                    foreach (var y in rec.yields) seen.Append(y.Item1 + " " + y.Item2 + "~" + y.Item3 + ";");
                    GameItem machine = R8Machine("recycler");
                    GraphUtils.TryAcceptAll(machine, it, -1);
                    if (it.parentInventory == null) { bad.Append(" 回收机不收 " + id); it.Destroy(); machine.Destroy(); continue; }
                    R8Night(machine);
                    bool gone = R8Inside(machine, id).Count == 0;
                    int got = 0;
                    foreach (var y in rec.yields) got += RecyclerHelper.GetProgress(machine, y.Item1) + R8Inside(machine, y.Item1).Count;
                    if (!gone || got <= 0) bad.Append(" " + id + " 过一夜没拆（gone=" + gone + " 进度+产物=" + got + "，里面：" + R8Ids(machine) + "）");
                    else seen.Append("[拆了]");
                    machine.Destroy();
                }
                return R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + seen);
            });

            MCheck("r8-stock", "开复装、枪证 II、III 下退休枪匠的上货清单", () =>
            {
                R8Unlock("AMMO_RELOADING"); R8Unlock("GUN_PERMIT_I"); R8Unlock("GUN_PERMIT_II");
                string two = R8Stock();
                R8Unlock("GUN_PERMIT_III");
                string three = R8Stock();
                var bad = new StringBuilder();
                var want = new List<string> { Abilities.CasingBox45 }; want.AddRange(ModItems.Chips45);
                if (ModSettings.OwnGuns) { want.Add(Abilities.CasingBox762); want.AddRange(ModItems.Chips762); }
                foreach (string id in want) { if (two.IndexOf(" " + id + "×") < 0) bad.Append(" II 缺 " + id); if (three.IndexOf(" " + id + "×") < 0) bad.Append(" III 缺 " + id); }
                return R8((bad.Length == 0 ? "对" : "不对：" + bad) + "：" + two + " ‖ " + three);
            });

            R8Show("r8-wash-shot", "复装机：旧 .45 弹壳洗过之后", "ammo_press", 3, Abilities.UsedCasing45);
            R8Show("r8-press-shot", "复装机：压出 7.62", "ammo_press", 2, ModItems.Projectile762, Abilities.CasingBox762, "primer", "gun_powder");
            R8Show("r8-print-shot", "打印机：.45 弹头芯片打完", "printer", 1, "printer_module_metal", ModItems.Chip45, "scrap_metal", "scrap_metal", "scrap_metal");
            R8Show("r8-recycle-shot", "回收机：放进旧 7.62 弹壳和 .45 子弹，还没过夜", "recycler", 0, Abilities.UsedCasing762, ModItems.Ammo45);
            R8Show("r8-recycled-shot", "回收机：过一夜之后", "recycler", 1, Abilities.UsedCasing762, ModItems.Ammo45);

            _steps.Add(new Step
            {
                Slug = "r8-home", Name = "关掉机器窗口回到柜台（原版回店流程；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (_r8Shown != null) { _r8Shown.contentWindow.Hide(); _r8Shown.Destroy(); _r8Shown = null; }
                    ModHelper.ReturnFromAfterhour(false);
                    return true;
                }
            });
            _steps.Add(new Step
            {
                Slug = "r8-shelf", Name = "退休枪匠的货上桌（枪证 III，原版这位顾客对话结束的同一个回调；不截图）", Shot = false, Pause = 2f,
                Stage = () =>
                {

                    _r8Client = StoreClientListSpec.CreateRetiredGunsmith();
                    StockPageHelper.BeginStockingAhead();
                    _r8Client.mainDialogue.ExecuteEndAction();
                    StockPageHelper.EndStockingAhead();
                    StockPageHelper.AdoptPages(_r8Client);
                    return true;
                }
            });
            MCheck("r8-shelf-check", "这位顾客的货（柜台加后面几页）里有长夜的弹壳、弹头和芯片", () =>
            {
                var names = new List<string>();
                foreach (GameItem it in EmporiumEntry.Instance.frontInvinvElement.childItems) names.Add(it.identifier);
                int front = names.Count;
                foreach (GameItem it in StockPageHelper.GetHeldItems(_r8Client)) names.Add(it.identifier);
                int mine = 0;
                foreach (string n in names) if (n.StartsWith("nightrun.")) mine++;
                return R8((mine > 0 ? "对" : "不对") + "：共 " + names.Count + " 件（第一页 " + front + "，页数 " + StockPageHelper.GetPageCount(_r8Client) + "），长夜的 " + mine + " 件：" + string.Join(" ", names.FindAll(n => n.StartsWith("nightrun.")).ToArray()));
            });
        }
    }
}
#endif
