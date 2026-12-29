using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.AllyItemDef>;
    using static NightRun.Rules.FieldRead;


    [Flags]
    public enum PackFrom { None = 0, Utility = 1, Backpack = 2, Pocket = 4 }


    public sealed class AllyItemDef
    {
        public readonly string Source, Item;
        internal string What { get { return Source + " 的物品 " + Item; } }


        public string Kind { get; internal set; }
        public PackFrom From { get; internal set; }

        public bool Kept { get; internal set; }

        public bool Weapon { get; internal set; }

        public bool Cell { get; internal set; }

        internal Func<Row, Row> Read;
        internal Action<Row> Write;
        internal AllyValue Ready, Leave, Refund;
        internal Func<Row, Row> Merge;

        internal AllyItemDef(string source, string item) { Source = source; Item = item; From = PackFrom.Utility | PackFrom.Backpack | PackFrom.Pocket; }
    }


    internal static class AllyItemFields
    {
        private static readonly string[] Places = { "utility", "backpack", "pocket" };

        private static readonly FieldTable<AllyItemDef> Table = new FieldTable<AllyItemDef>(
            Must("ally", "变成哪一种友方：register_ally 登记的名字", "The ally it becomes: a name from register_ally", (d, v) =>
            {
                var s = v as string;
                if (string.IsNullOrEmpty(s)) return "要一个友方的登记名";
                d.Kind = AllyDef.Full(d.Source, s);
                return null;
            }),
            Opt("from", "从哪里放得出去：utility 辅助格、backpack 背包、pocket 口袋，一个或一串；不写是都行。写了 utility 的，辅助格收它", "Where it can be deployed from: utility, backpack, pocket, or a list; all by default. With utility, the utility slots accept it", (d, v) =>
            {
                string[] l = v is string ? new[] { (string)v } : v as string[];
                PackFrom from = PackFrom.None;
                if (l != null) foreach (string s in l) from |= Array.IndexOf(Places, s) >= 0 ? (PackFrom)(1 << Array.IndexOf(Places, s)) : (PackFrom)8;
                if (from == PackFrom.None || (from & (PackFrom)8) != 0) return "只收 " + string.Join("、", Places) + "，或一串这样的";
                d.From = from;
                return null;
            }),
            Fn<Func<Row, Row>>("read", "一个函数，收 item（那件物品）、upgrades（升级树上每格几级，没有树是空表），交回 hp、states（状态名 → 变量表）、armor（写法同 register_ally）；没交回的照那种友方登记的。只许看、不许改",
                "Function given item (the game item) and upgrades (level of each upgrade in its tree); return hp, states (state name to variables) and armor (as in register_ally). Anything missing uses the ally's own values. Read-only",
                AskRow, (d, f) => d.Read = f),
            Fn<Action<Row>>("write", "一个函数，把打完剩下的写回物品：收 item、hp、states、armor_dur（各件护甲剩的耐久）。不写就只在这一趟里记着，回店照没用过算",
                "Function that writes what is left back to the item: gets item, hp, states and armor_dur (durability of each armor piece). Without it the values only last for the trip",
                Act, (d, f) => d.Write = f),
            Opt("ready", "现在能不能放：一个函数，交回 null 或 true 是能，false 是不能，交回字表键或 [字表键, 数…] 是不能、这句是原因。收 item（no、id、hp、states、energy、energy_max、upgrades）、hero、round、room。生命是 0 的总是不能",
                "Function: null or true if it can be deployed, false if not, or a localization key (or [key, numbers...]) for the reason. Gets item (no, id, hp, states, energy, energy_max, upgrades), hero, round, room. Never deployable at 0 HP",
                (d, v) => Value("ready", v, x => x is bool ? x : AllyFields.Line(x), true, "要一个函数" + OrAsk, x => d.Ready = x)),
            Opt("leave", "没清场你就走时：stay 留在那间房（不写是它）、follow 跟着走；能写成函数，收 who 它自己、item、hero、distance 离你几格、down 倒没倒、holding 正拖着敌人没有、round、room。写死 follow 的，倒了就留下；过道里总是跟着",
                "If you leave before the room is clear: stay (default) or follow. May be a function of who (itself), item, hero, distance, down, round, room. A fixed follow stays behind when down. In corridors it always comes along",
                (d, v) => Value("leave", v, x => (x as string) == "follow" ? AllyLeave.Follow : (x as string) == "stay" ? (object)AllyLeave.Stay : null, false, "要stay、follow" + OrAsk, x => d.Leave = x)),
            Opt("extract", "你撤离时它还在别的房间：lose 丢掉（不写是它）、keep 照样带回", "If you extract while it is in another room: lose (default) or keep",
                (d, v) => Pick(v, new[] { "lose", "keep" }, new[] { false, true }, x => d.Kept = x)),
            Opt("refund", "收回格子时往里面的电池退几千焦（看板 1369）：一个函数，收 item（同 ready，另有 ap：收回时剩几点行动点）、hero、round、room，交回 energy（几千焦，不超过满电）、states（写法同 read）。只有收回了叫；留在别的房间的不叫。不写就不退",
                "Energy to put back into the cell when it returns to its slot: a function given item (as in ready, plus ap: action points left), hero, round, room; return energy (kJ, capped at full) and states (as in read). Not called while it stays in another room. Nothing is returned if omitted",
                (d, v) => Value("refund", v, x => SiteFields.Copy(x) as Row, true, "要一个函数" + OrAsk, x => d.Refund = x)),
            Fn<Func<Row, Row>>("merge", "一个函数，写了才能用 place 的 part_of 从场上那个里分出别的单位：分出去的并回来时叫，收 main（主的）、part（分出去的），写法同别处的人；交回主的合好以后的 hp、states（写法同 read）。核心管什么时候并：分出去的收回、下场时，主的收回、下场、清场、你离开或倒下以前",
                "Function that enables place with part_of: called when a split-off unit rejoins; given main and part (each written like any unit), return the merged hp and states (as in read) for main. The mod decides when: when the part is taken back or gone, and before main is taken back or gone, the room is cleared, or you leave or fall",
                AskRow, (d, f) => d.Merge = f),
            Flag("weapon", "写 true：挑战“轻装”出发前算一件武器", "true: counts as a weapon for the Light challenge", (d, b) => d.Weapon = b),
            Flag("cell", "写 true：里面插着的能量电池算它的电。ctx 的 drain 用电，swap_cell 换一块", "true: the energy cell inside powers it. ctx drain spends energy, swap_cell replaces the cell", (d, b) => d.Cell = b));


        internal static Dictionary<string, string> Help() { return Table.Help(); }


        internal static AllyItemDef Read(string source, string item, Row row)
        {
            var d = new AllyItemDef(source, item);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }
}
