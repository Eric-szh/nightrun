using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.ChallengeDef>;
    using static NightRun.Rules.FieldRead;





    public sealed class ChallengeDef : PlacedDef
    {

        public int Points { get; internal set; }

        public int MaxLevel { get; internal set; }

        public bool NeedsLookout { get; internal set; }


        internal SiteNum More, ToGun, Armored, HpPct, DamagePct, Hit, Move, HealCutPct, WoundPct;
        internal bool Wary, EnemyFirst, Firepower;

        public bool BarsInsurance { get; internal set; }

        internal bool LightHands;



        public RunDifficulty Rank { get; internal set; }

        public int ExpertLevel { get; internal set; }
        public int MasterLevel { get; internal set; }

        public bool PackCalmOnly { get; internal set; }

        internal string CalmDesc, FirepowerDesc;

        public bool IsDifficulty { get { return Rank != RunDifficulty.Normal; } }


        public string[] Sites
        {
            get { return Restricted ? Array.ConvertAll(Array.FindAll(NightRun.Rules.Sites.All, s => At(s.Id)), s => s.Id) : null; }
        }

        protected override bool NamedBy(SiteDef s) { return Array.IndexOf(s.Challenges, Key) >= 0; }

        private ChallengeDef(string source, string name) : base(source, name, "挑战")
        {
            MaxLevel = 1;
            More = ToGun = Armored = HpPct = DamagePct = Hit = Move = HealCutPct = WoundPct = 0;
        }

        private static readonly FieldTable<ChallengeDef> Table = new FieldTable<ChallengeDef>(
            NameRow<ChallengeDef>("挑战窗口里的名字", "Name in the challenge window"),
            DescRow<ChallengeDef>("挑战窗口里的说明，一行", "One-line description in the challenge window"),
            NumsRow<ChallengeDef>(),
            Must("points", "一级几点，1 到 5；点数越高补给越多，上限也跟着变高", "Points per level, 1 to 5; more points mean more supplies and a higher cap", (d, v) => Int(v, 1, 5, x => d.Points = x)),
            Key("levels", "分几级，1 到 5，不写是 1；下面的数都是每级多少", "Number of levels, 1 to 5, default 1; the numbers below are per level", (d, v) => Int(v, 1, 5, x => d.MaxLevel = x)),
            SitesRow<ChallengeDef>("challenges"),
            Flag("need_lookout", "里面的人平时不敌对的地点，要先勾“有人放风”才能选", "Where people are not hostile by default, the lookout challenge has to be picked first", (d, x) => d.NeedsLookout = x),
            Each("more", "整个地点多几个人；多出来的从鼠洞来的地点是多几只老鼠", "More people in the whole location; more rats where extras come out of holes", 20, (d, x) => d.More = x),
            Each("to_gun", "几个拿刀棍的换成拿枪的", "How many melee people carry a gun instead", 20, (d, x) => d.ToGun = x),
            Each("armored", "几个人穿护甲板", "How many people wear armor plates", 20, (d, x) => d.Armored = x),
            Each("hp_pct", "敌人生命多百分之几", "Extra enemy health in percent", 200, (d, x) => d.HpPct = x),
            Each("damage_pct", "敌人伤害多百分之几", "Extra enemy damage in percent", 200, (d, x) => d.DamagePct = x),
            Each("hit", "敌人命中加几个百分点", "Percentage points added to enemy hit chance", 50, (d, x) => d.Hit = x),
            Each("move", "敌人每回合多走几格", "Extra cells enemies move each turn", 5, (d, x) => d.Move = x),
            Each("heal_cut_pct", "你用医疗品少回百分之几；合起来有上限", "Percent less healing from your medical items; the total is capped", 100, (d, x) => d.HealCutPct = x),
            Each("wound_pct", "出发时你少百分之几的最大生命，至少留 1 点", "Percent of your maximum health missing at the start; at least 1 point is left", 100, (d, x) => d.WoundPct = x),
            Flag("wary", "里面的人一开局就提防着，这一趟没有交易", "Everyone inside is wary from the start, and nobody trades on this trip", (d, x) => d.Wary = x),
            Flag("enemy_first", "敌人进入战斗时立即额外行动一次", "Enemies act once more as soon as they enter combat", (d, x) => d.EnemyFirst = x),
            Flag("firepower", "每级持枪敌人的枪好半档，合起来最多两级", "Guns of armed enemies are half a tier better per level, two levels at most in total", (d, x) => d.Firepower = x),
            Flag("no_insurance", "这一趟不能投保", "No insurance for this trip", (d, x) => d.BarsInsurance = x),
            Flag("light", "两只手合起来只拿一把武器，这一趟不能换", "One weapon in both hands together, not to be changed during the trip", (d, x) => d.LightHands = x),
            StateRow<ChallengeDef>("每间房挂上你登记的这种状态（on 是 room），加成、时机、按钮照它算；状态有 level 这个变量的，写进勾了几级", "Your own state (on = room) put on every room, for your stat lines, moments and buttons to look at; if it has a level variable, the picked level is written there"),
            Ours(Opt("rank", "难度两行：expert、master", "The two difficulty rows: expert, master", (d, v) => Pick(v, new[] { "expert", "master" }, new[] { RunDifficulty.Expert, RunDifficulty.Master }, x => d.Rank = x))),
            Ours(Opt("expert_level", "专家意图锁到几级", "Level locked by expert difficulty", (d, v) => Int(v, 0, 5, x => d.ExpertLevel = x))),
            Ours(Opt("master_level", "大师意图锁到几级", "Level locked by master difficulty", (d, v) => Int(v, 0, 5, x => d.MasterLevel = x))),
            Ours(Flag("pack_calm_only", "难度只在平静的地点锁它", "Difficulty locks it only where people are calm", (d, x) => d.PackCalmOnly = x)),
            Ours(Opt("calm_desc", "平静的地点换用的说明，字表键", "Description used where people are calm, a localization key", (d, v) => Text(v, s => d.CalmDesc = s))),
            Ours(Opt("firepower_desc", "火力升级一起生效时换用的说明，字表键", "Description used while firepower is in effect as well, a localization key", (d, v) => Text(v, s => d.FirepowerDesc = s))));

        private static AuthorField<ChallengeDef> Each(string name, string zh, string en, int max, Action<ChallengeDef, SiteNum> put) { return NumRow(name, "每级" + zh, en + ", per level", 0, max, put); }

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static ChallengeDef Read(string source, string name, Row row)
        {
            var d = new ChallengeDef(source, name);
            if (name.IndexOf(',') >= 0) { ModRegistry.Say(d.What, "名字里不能有逗号，不收"); return null; }
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }
}
