using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.UtilityDef>;
    using static NightRun.Rules.FieldRead;





    public sealed class UtilityDef : NamedDef
    {
        public readonly string ItemId;

        public Passive Flag { get; private set; }

        internal bool AnyPiercing;

        public int CoverSearch { get; private set; }

        public UtilityFx Fx { get; private set; }

        private UtilityDef(string source, string itemId) : base(source, itemId, "辅助格物品") { ItemId = itemId; }

        private void Give(SlotGive g, bool on) { if (on) Fx = Fx.Or(new UtilityFx(g)); }

        private static readonly FieldTable<UtilityDef> Table = new FieldTable<UtilityDef>(
            Opt("desc", "必填。物品提示框里“放在辅助格里”下面那一行，字表键", "Required. The line under \"in the utility slot\" in the item's tooltip, a localization key", (d, v) => Text(v, s => d.DescKey = s)),
            NumsRow<UtilityDef>(),
            Opt("gives", "现成的效果，一个或一串：long_range 枪的最合适距离更远、no_point_blank 挨着的人不能用枪打、aim_stack 瞄准能叠层、aim_part 开枪能挑部位、steady_burst 连发更稳、aim_holds_hurt 受伤不丢瞄准、pierce 打中人后穿透身后一个、spare_mag 换弹省行动点但命中降低、quiet_steps 走动更不容易被察觉、stamina_up 体力上限更高、half_fed 饱食消耗减半、slot_guard 能格挡、dazzle 能晃眼（和手电一样亮着，别人从更远看见你）、pry 能推撞、free_drugs 用成瘾品不花行动点、more_dependence 依赖涨得更快",
                "Built-in effects, one or a list: long_range better distance for guns, no_point_blank cannot shoot adjacent people, aim_stack aiming stacks, aim_part choose a body part when shooting, steady_burst steadier bursts, aim_holds_hurt keeps aim when hurt, pierce hits one person behind the target, spare_mag cheaper reloads at a hit penalty, quiet_steps harder to notice when moving, stamina_up higher stamina cap, half_fed half food use, slot_guard lets you block, dazzle lets you dazzle (it is lit like the flashlight, so you are seen from further away), pry lets you shove, free_drugs drugs cost no action points, more_dependence dependence grows faster",
                (d, v) => Picks(v, UtilityFx.Words, UtilityFx.Effects, g => d.Give(g, true))),
            Opt("cover_search", "每处掩体几成能搜，写百分数 1 到 100：放着它首次进一间房时，那间房的每处掩体各有这么大的几率可以搜索。放着几件取最大的，不相加",
                "Percent from 1 to 100: while it is in the slot when a room is entered for the first time, each piece of cover there has this chance to be searchable. With several slotted the highest applies, they do not add up",
                (d, v) => Int(v, 1, 100, n => d.CoverSearch = n)),
            Flag("use_from_slot", "写真：放在格子里也能双击用", "true: can still be used with a double click while in the slot", (d, x) => d.Give(SlotGive.UseFromSlot, x)),
            StateRow<UtilityDef>("放着它时，主角身上挂上你登记的这种状态（on 是 unit），加成、时机、按钮照它算；拿出来就摘", "Your own state (on = unit) put on the player while it is in the slot, for your stat lines, moments and buttons to look at; removed when it is taken out"),
            Ours(Opt("code", "存档里记哪一位", "Its bit in saves", (d, v) => Int(v, 1, 1 << 30, n => d.Flag = (Passive)n))),
            Ours(Flag("any_piercing", "是穿甲弹就算它", "Matches any armor-piercing ammo", (d, x) => d.AnyPiercing = x)),
            Ours(Flag("hand", "仿生机械手，数照那一只自己的标签", "Bionic hand; numbers come from the hand itself", (d, x) => d.Give(SlotGive.HandBody, x))));

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static UtilityDef Read(string source, string itemId, Row row)
        {
            var d = new UtilityDef(source, itemId);
            if (!Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What))) return null;
            if (source == GunRegistry.BuiltInSource) return d;
            UtilityDef taken = Array.Find(UtilityDefs.All, x => x.ItemId == itemId && x.Source != source);
            string why = d.DescKey == null ? "desc 没写" : taken != null ? (taken.Source == GunRegistry.BuiltInSource ? "长夜" : taken.Source) + " 已经登过这件物品" : null;
            if (why == null) return d;
            ModRegistry.Say(d.What, why + "，整条不收");
            return null;
        }
    }


    public static class UtilityDefs
    {

        public static UtilityDef[] All { get { return ModRegistry.Cached(RegKinds.SlotItems); } }


        public static UtilityDef Find(string id, bool piercingAmmo = false)
        {
            if (id == null) return null;
            return Array.Find(All, d => d.ItemId == id) ?? (piercingAmmo ? AnyPiercing : null);
        }


        public static UtilityDef AnyPiercing { get { return Array.Find(All, d => d.AnyPiercing); } }


        public static int CoverSearch(SlotSet p)
        {
            int most = 0;
            foreach (UtilityDef d in All) if (p.Holds(d)) most = Math.Max(most, d.CoverSearch);
            return most;
        }





        public static void PutIn(Loadout lo, UtilityDef d, WeaponSpec blade)
        {
            if (blade != null && (lo.UtilityBlade == null || blade.Damage > lo.UtilityBlade.Damage)) lo.UtilityBlade = blade;
            if (d == null) return;
            if (d.Fx.Dazzle) lo.UtilityLight = true;
            if (d.Fx.Pry) lo.UtilityCrowbar = true;
            lo.Passives |= SlotSet.Of(d);
        }


        public static UtilityFx Fx(SlotSet p)
        {
            var fx = new UtilityFx();
            if (p == Passive.None) return fx;
            foreach (UtilityDef d in All) if (p.Holds(d)) fx = fx.Or(d.Fx);
            return fx;
        }


        internal static void Changed(SlotSet was, SlotSet p, Needs needs, StateBag bag)
        {
            if (needs != null) needs.Chewing = Fx(p).HalfFed;
            UtilityDef[] lent = Array.FindAll(All, d => d.State != null);
            UtilityDef[] held = Array.FindAll(lent, p.Holds);
            foreach (UtilityDef d in lent) if (was.Holds(d) && !Array.Exists(held, h => h.Source == d.Source && h.State == d.State)) ModState.TakeBack(bag, d.Source, d.State);
            foreach (UtilityDef d in held) d.Lend(bag, StateOn.Unit);
        }
    }


    public struct SlotSet : IEquatable<SlotSet>
    {
        public readonly Passive Own;

        public readonly string[] Theirs;

        public SlotSet(Passive own, string[] theirs)
        {
            Own = own;
            Theirs = theirs;
        }

        internal static SlotSet Of(UtilityDef d)
        {
            return d == null ? default(SlotSet) : new SlotSet(d.Flag, d.Source == GunRegistry.BuiltInSource ? null : new[] { d.ItemId });
        }

        internal bool Holds(UtilityDef d) { return (Own & d.Flag) != 0 || Theirs != null && Array.IndexOf(Theirs, d.ItemId) >= 0; }


        internal bool Shares(SlotSet o) { return (Own & o.Own) != 0 || Theirs != null && o.Theirs != null && Array.Exists(Theirs, x => Array.IndexOf(o.Theirs, x) >= 0); }

        public static implicit operator SlotSet(Passive own) { return new SlotSet(own, null); }

        public static Passive operator &(SlotSet a, Passive own) { return a.Own & own; }

        public static SlotSet operator |(SlotSet a, SlotSet b)
        {
            if (a.Theirs == null || b.Theirs == null) return new SlotSet(a.Own | b.Own, a.Theirs ?? b.Theirs);
            var both = new SortedSet<string>(a.Theirs, StringComparer.Ordinal);
            both.UnionWith(b.Theirs);
            var ids = new string[both.Count];
            both.CopyTo(ids);
            return new SlotSet(a.Own | b.Own, ids);
        }

        public static bool operator ==(SlotSet a, SlotSet b) { return a.Equals(b); }
        public static bool operator !=(SlotSet a, SlotSet b) { return !a.Equals(b); }
        public bool Equals(SlotSet o) { return Own == o.Own && ToString() == o.ToString(); }
        public override bool Equals(object o) { return o is SlotSet && Equals((SlotSet)o); }
        public override int GetHashCode() { return ToString().GetHashCode(); }
        public override string ToString() { return Theirs == null ? Own.ToString() : (Own == Passive.None ? "" : Own + ", ") + string.Join(", ", Theirs); }
    }


    [Flags]
    public enum SlotGive
    {
        LongRange = 1, NoPointBlank = 1 << 1, AimStack = 1 << 2, AimPart = 1 << 3, SteadyBurst = 1 << 4, AimHoldsHurt = 1 << 5, Pierce = 1 << 6, SpareMag = 1 << 7,
        QuietSteps = 1 << 8, StaminaUp = 1 << 9, HalfFed = 1 << 10, SlotGuard = 1 << 11, Dazzle = 1 << 12, Pry = 1 << 13, PillboxFree = 1 << 14, DependUp = 1 << 15,

        UseFromSlot = 1 << 16, HandBody = 1 << 17,
    }


    public struct UtilityFx
    {

        public static readonly string[] Words = { "long_range", "no_point_blank", "aim_stack", "aim_part", "steady_burst", "aim_holds_hurt", "pierce", "spare_mag",
            "quiet_steps", "stamina_up", "half_fed", "slot_guard", "dazzle", "pry", "free_drugs", "more_dependence" };
        internal static readonly SlotGive[] Effects = Array.ConvertAll(Words, w => (SlotGive)(1 << Array.IndexOf(Words, w)));

        private readonly SlotGive _has;
        public UtilityFx(SlotGive has) { _has = has; }
        public UtilityFx Or(UtilityFx o) { return new UtilityFx(_has | o._has); }
        public bool Has(SlotGive g) { return (_has & g) != 0; }


        public bool HalfFed { get { return Has(SlotGive.HalfFed); } }

        public bool StaminaUp { get { return Has(SlotGive.StaminaUp); } }

        public bool SlotGuard { get { return Has(SlotGive.SlotGuard); } }

        public bool LongRange { get { return Has(SlotGive.LongRange); } }

        public bool NoPointBlank { get { return Has(SlotGive.NoPointBlank); } }

        public bool AimStack { get { return Has(SlotGive.AimStack); } }

        public bool Pierce { get { return Has(SlotGive.Pierce); } }

        public bool SpareMag { get { return Has(SlotGive.SpareMag); } }

        public bool SteadyBurst { get { return Has(SlotGive.SteadyBurst); } }

        public bool AimHoldsHurt { get { return Has(SlotGive.AimHoldsHurt); } }

        public bool QuietSteps { get { return Has(SlotGive.QuietSteps); } }

        public bool PillboxFree { get { return Has(SlotGive.PillboxFree); } }

        public bool DependUp { get { return Has(SlotGive.DependUp); } }

        public bool AimPart { get { return Has(SlotGive.AimPart); } }

        public bool Dazzle { get { return Has(SlotGive.Dazzle); } }

        public bool Pry { get { return Has(SlotGive.Pry); } }

        public bool HandBody { get { return Has(SlotGive.HandBody); } }

        public bool UseFromSlot { get { return Has(SlotGive.UseFromSlot); } }
    }
}
