using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.EliteAffixDef>;
    using static NightRun.Rules.FieldRead;


    public sealed class AffixTrip
    {

        public readonly string[] Allies;
        public AffixTrip(string[] allies = null) { Allies = allies ?? new string[0]; }


        public static readonly AffixTrip Bare = new AffixTrip();
    }





    public sealed class EliteAffixDef : NamedDef
    {

        private uint _gives;

        public bool Gunner { get; internal set; }
        public bool Melee { get; internal set; }

        internal bool NeedsAlly;

        public bool Grudge { get; internal set; }

        public bool Gives(EliteAffix a) { return (_gives & 1u << (int)a) != 0; }


        internal bool FitsTrip(AffixTrip trip) { return !NeedsAlly || trip.Allies.Length > 0; }

        private EliteAffixDef(string source, string name) : base(source, name, "精锐词条") { Gunner = Melee = true; }

        private static readonly FieldTable<EliteAffixDef> Table = new FieldTable<EliteAffixDef>(
            NameRow<EliteAffixDef>("词条的名字，写在他头上的小标里", "Name of the affix, shown on the mark over his head"),
            DescRow<EliteAffixDef>("指着小标时的说明", "Description shown when you point at the mark"),
            NumsRow<EliteAffixDef>(),
            Opt("gives", "现成的效果，一个或一串：shield 正面少挨、pierce_cover 开枪无视半掩体、retaliate 挨近战还手、swift 多走几格、frenzy 手下倒下就多出手、overwatch 手下不投降、cover 手下替他挡枪、last_stand 血少了多出手、wrecker 先打友方",
                "Built-in effects, one or a list: shield less damage from the front, pierce_cover ignores half cover when shooting, retaliate hits back in melee, swift moves further, frenzy acts more when his people fall, overwatch his people never surrender, cover his people take bullets for him, last_stand acts more at low health, wrecker goes for your allies first",
                (d, v) => Picks(v, EliteAffixes.Words, EliteAffixes.Effects, a => d._gives |= 1u << (int)a)),
            Flag("gun", "拿枪的精锐抽不抽得到，不写是抽得到", "Whether elites with guns can draw it, default true", (d, x) => d.Gunner = x),
            Flag("melee", "拿刀棍的精锐抽不抽得到，不写是抽得到", "Whether melee elites can draw it, default true", (d, x) => d.Melee = x),
            Flag("needs_ally", "写真：主角出发时带了能放出去的友方，这一趟才抽得到", "true: only drawn on trips where the player brought something that can be deployed as an ally", (d, x) => d.NeedsAlly = x),
            Flag("grudge", "写真：开局特质“旧仇”的仇家也抽得到；不写是假", "true: the enemy from the Old Grudge trait can draw it as well; default false", (d, x) => d.Grudge = x),
            StateRow<EliteAffixDef>("他身上挂上你登记的这种状态（on 是 unit），加成、时机照它算；倒下也不摘", "Your own state (on = unit) put on him, for your stat lines and moments to look at; it stays when he goes down"));

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static EliteAffixDef Read(string source, string name, Row row)
        {
            var d = new EliteAffixDef(source, name);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }





    public static class EliteAffixes
    {

        public static readonly string[] Words = { "shield", "pierce_cover", "retaliate", "swift", "frenzy", "overwatch", "cover", "last_stand", "wrecker" };
        internal static readonly EliteAffix[] Effects = Array.ConvertAll(Words, w => (EliteAffix)(Array.IndexOf(Words, w) + 1));


        public static string Own(EliteAffix a) { return a > 0 && (int)a <= Words.Length ? Words[(int)a - 1] : null; }

        public static int NumberOf(string affix) { return Array.IndexOf(Words, affix) + 1; }


        public static EliteAffixDef[] All { get { return ModRegistry.Cached(RegKinds.Affixes); } }


        public static EliteAffixDef Of(string key)
        {
            if (key != null) foreach (EliteAffixDef d in All) if (d.Key == key) return d;
            return null;
        }


        internal static EliteAffixDef Named(string source, string name) { return Of(source + ":" + name) ?? Of(name); }


        internal static EliteAffixDef[] Pool(bool gunner, ICollection<string> taken, AffixTrip trip)
        {
            return Array.FindAll(All, d => (taken == null || !taken.Contains(d.Key)) && (gunner ? d.Gunner : d.Melee) && d.FitsTrip(trip));
        }
    }
}
