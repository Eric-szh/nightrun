#if !NR_RELEASE
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{











    internal static partial class DevInspect
    {
        internal static string Video(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string what = r.P(0) ?? "";
            Battle b = RunSession.Current;
            switch (what)
            {
                case "rat":
                    return VideoRat(r, out ok);
                case "bleed":
                {
                    if (b == null) return "不在房间里";
                    Unit u = DevConsole.FindEnemy(b, r.P(1) ?? "");
                    if (u == null || u.Down) return "找不到站着的敌人 " + r.P(1);
                    b.DevStartBleed(u);
                    BattleView.DevRedraw();
                    ok = true;
                    return "敌人 " + u.Id + " 在流血";
                }
                case "fear":
                {
                    if (b == null) return "不在房间里";
                    Unit u = DevConsole.FindEnemy(b, r.P(1) ?? "");
                    if (u == null || u.Down) return "找不到站着的敌人 " + r.P(1);
                    if (!b.DevScare(u)) return "吓不着（还在怕，或刚缓过来）";
                    BattleView.DevRedraw();
                    ok = true;
                    return "敌人 " + u.Id + " 恐惧";
                }
                case "seed":
                {
                    ulong seed;
                    if (!ulong.TryParse(r.P(1) ?? "", out seed)) return "用法：video seed <数>";
                    RunSession.DevFateSeed(seed);
                    ok = true;
                    return "下一趟照种子 " + seed + " 掷";
                }
                case "lock":
                {
                    if (b == null || !LockWindow.IsOpen) return "拆解盘没开着";
                    LockedBox x = b.LockedBoxOf(LockWindow.Box);
                    LockBoard d = x.Board(b.KindOf(x), x.Layer);
                    int[] path = d.ShortestPath(x.Off(x.Layer));
                    if (path == null) return "开不了";
                    ok = true;
                    return "第 " + x.Layer + " 层拆 " + path.Length + " 下（行动点 " + b.Hero.AP + "）：\n" + string.Join("\n", path.Select(i => d.Parts[i].Kind + " " + VideoAt("nightrun_lock_part_" + i)).ToArray());
                }
                case "offer":
                {
                    BarterOffer o = PlayerStore.Instance.currentClientInstance.GetClientBlueprint().barterOffer;
                    ok = true;
                    return "认=" + o.IsBarterAcceptable() + " 回=" + o.GetItemPlacedResponse();
                }
                case "parts":
                {
                    _tuNote = "";
                    _tuItem = DevConsole.FindById(TurretParts.TurretId);
                    if (_tuItem == null) return "没有便携式炮塔（先 spawn）";
                    bool made = TuPart(TurretLoot.Laser, 0, 0) && TuPart(TurretLoot.Marker, 2, 0) && TuPart(TurretLoot.Gun, 0, 2);
                    GameItem cell = TuGive(EnergyCells.Ids[0]);
                    if (cell != null) GraphUtils.TryAcceptAll(TuSlot(_tuItem), cell, -1);
                    ok = made && cell != null && cell.parentInventory == TuSlot(_tuItem);
                    return (ok ? "装好了：" : "没装齐" + _tuNote + "：") + TuText(_tuItem);
                }
                case "chips":
                {
                    _tuItem = DevConsole.FindById(TurretParts.TurretId);
                    if (_tuItem == null) return "没有便携式炮塔（先 spawn、video parts）";
                    var part = TurretItem.Parts(_tuItem).FirstOrDefault(p => p.Key.Def.Id == TurretLoot.Laser);
                    if (part.Value == null) return "炮塔里没有激光炮";
                    GameItem chip = TuChips();
                    if (chip == null) return "没有料" + _tuNote;
                    string got = DevDrop(chip, part.Value);
                    ok = got == "做了";
                    return got + "：" + TurretPartGraph.It.DevState();
                }
                case "unaware":
                    if (b == null) return "不在房间里";
                    Unnoticed(b, Attitude.Hostile);
                    BattleView.DevReset();
                    BattleView.DevRedraw();
                    ok = true;
                    return "都没发现你，面朝左";
                default:
                    return "video rat [n= g= traits= prion=1 into=pack]|bleed <人编号>|unaware|seed <数>|lock|offer|parts|chips";
            }
        }





        private static string VideoRat(ConsoleRequest r, out bool ok)
        {
            ok = false;
            if (EmporiumEntry.Instance == null) return "不在游戏里";
            string into = r.Get("into");
            if (into != null && into != "pack") return "into 只认 pack，收到 " + into;
            if (into == null && RunSession.Active) return "夜行里要写 into=pack";
            GameItem pack = into == null ? null : DevConsole.FindById(RatPackItem.Id);
            if (into != null && pack == null) return "没有鼠群（先 spawn " + RatPackItem.Id + " where=backpack）";
            string[] traits = (r.Get("traits") ?? "").Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries).Select(t => NightRunMod.Id + ":" + t.Trim()).ToArray();
            foreach (string t in traits)
                if (!ModRegistry.Now.Traits.Any(d => d.Id == t)) return "没有这种特性：" + t;
            int n = r.Int("n", 1), g = r.Int("g", 400);
            var made = new System.Collections.Generic.List<string>();
            for (int i = 0; i < n; i++)
            {
                GameItem rat = DevConsole.MakeRat(g);
                RatTraits.Set(rat, traits);
                if (r.Flag("prion", false)) HusbandryHelper.OnGetPrionDisease(rat);
                if (pack == null) ModHelper.MoveItemToInventory(rat);
                if (pack == null ? rat.parentInventory == null : !DevConsole.IntoPack(rat, pack)) return "第 " + (i + 1) + " 只老鼠放不进" + (pack == null ? "库存" : "鼠群");
                made.Add(rat.uniqueId.ToString());
            }
            if (RunSession.Active) AllyGear.Pull("控制台给鼠群");
            ok = true;
            return "造了 " + n + " 只（" + g + " 克" + (traits.Length > 0 ? "，" + string.Join("、", traits) : "") + "）放进" + (pack == null ? "库存" : "鼠群 " + pack.uniqueId) + "，编号 " + string.Join(",", made.ToArray());
        }


        private static string VideoAt(string name)
        {
            UnityEngine.GameObject g = UnityEngine.GameObject.Find(name);
            if (g == null) return "?";
            var r = (UnityEngine.RectTransform)g.transform;
            UnityEngine.Canvas c = g.GetComponentInParent<UnityEngine.Canvas>().rootCanvas;
            UnityEngine.Vector2 p = UnityEngine.RectTransformUtility.WorldToScreenPoint(WindowArea.CamOf(c), r.TransformPoint(r.rect.center));
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            return "%" + (p.x / UnityEngine.Screen.width).ToString("0.000", inv) + "," + (1f - p.y / UnityEngine.Screen.height).ToString("0.000", inv);
        }
    }
}
#endif
