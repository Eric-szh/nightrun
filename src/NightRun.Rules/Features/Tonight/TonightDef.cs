using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.TonightDef>;
    using static NightRun.Rules.FieldRead;


    public struct TonightKind : IEquatable<TonightKind>
    {
        private readonly string _key;
        private TonightKind(string key) { _key = key; }

        public static readonly TonightKind None = default(TonightKind);

        public static readonly TonightKind Crowded = new TonightKind("crowded"), Sparse = new TonightKind("sparse"), Armed = new TonightKind("armed");

        public static readonly TonightKind Blackout = new TonightKind("blackout"), LowerBlackout = new TonightKind("lower_blackout"), MobJustice = new TonightKind("mob_justice"),
            NewGuns = new TonightKind("new_guns"), GunBuyers = new TonightKind("gun_buyers"), Pickpockets = new TonightKind("pickpockets"), Barter = new TonightKind("barter"),
            Relief = new TonightKind("relief"), FreshTrash = new TonightKind("fresh_trash");

        public static readonly TonightKind Packed = new TonightKind("packed"), Testing = new TonightKind("testing");

        internal static TonightKind Named(string key) { return new TonightKind(key); }


        public string Key { get { return _key ?? "none"; } }
        public bool Equals(TonightKind o) { return _key == o._key; }
        public override bool Equals(object o) { return o is TonightKind && Equals((TonightKind)o); }
        public override int GetHashCode() { return _key != null ? _key.GetHashCode() : 0; }
        public static bool operator ==(TonightKind a, TonightKind b) { return a.Equals(b); }
        public static bool operator !=(TonightKind a, TonightKind b) { return !a.Equals(b); }
        public override string ToString() { return Key; }
    }


    public sealed class TonightDef : PlacedDef
    {
        public readonly TonightKind Kind;

        public string[] News { get; internal set; }


        internal SiteNum More, Fewer, ToGun, ToPipe, DoorGuards;

        internal bool Thieves, ComeBack;

        internal bool Dark, Wary, Barter, High;

        internal bool EmptyBox, PackGoods;

        public string[] Goods { get; internal set; }

        private TonightDef(string source, string name) : base(source, name, "今晚情况")
        {
            Kind = TonightKind.Named(Key);
            More = Fewer = ToGun = ToPipe = DoorGuards = 0;
        }

        protected override bool NamedBy(SiteDef s) { return Array.IndexOf(s.Tonights, Kind) >= 0; }

        private const int MostPeople = 20;

        private static readonly FieldTable<TonightDef> Table = new FieldTable<TonightDef>(
            NameRow<TonightDef>("目标板上的名字", "Name on the objective board"),
            DescRow<TonightDef>("目标板上的说明", "Description on the objective board"),
            NumsRow<TonightDef>(),
            SitesRow<TonightDef>("tonight"),
            Key("news", "接哪几条原版报纸事件：事件 ID，一个或一串；那天有就从接得上的里抽，不抽通用的。不写是通用的，和“人满为患”一起抽",
                "Vanilla news event IDs it goes with, one or a list; on such a day the draw is among the matching ones, not the general ones. General if left out",
                (d, v) => { d.News = Names(v); return d.News != null ? null : "要事件 ID，或一串这样的"; }),
            Count("more", "多几个人；多出来的从鼠洞来的地点是多几只老鼠", "How many more people; more rats where extras come out of holes", (d, x) => d.More = x),
            Count("fewer", "少几个人", "How many fewer people", (d, x) => d.Fewer = x),
            Opt("fewer_who", "少的是谁：any（不写就是）、thieves 小偷", "Who is missing: any (default) or thieves", (d, v) => Pick(v, new[] { "any", "thieves" }, new[] { false, true }, x => d.Thieves = x)),
            Flag("come_back", "少的那几个过几回合带着货回来；回来的都是拿铅管的小偷，配 fewer_who 写 thieves 用", "The missing ones return a few turns in, carrying goods; whoever returns is a thief with a pipe, so use it with fewer_who = thieves", (d, x) => d.ComeBack = x),
            Count("door_guards", "入口旁那间有箱子的房多几个人；人从鼠洞来的地点也是多人，不是老鼠", "How many more people in the room with containers next to the entrance; people, not rats, even where extras come out of holes", (d, x) => d.DoorGuards = x),
            Count("to_gun", "几个拿刀棍的换成拿枪的", "How many melee people carry a gun instead", (d, x) => d.ToGun = x),
            Count("to_pipe", "几个拿手枪的小偷换成拿铅管的，别的人不换", "How many thieves with pistols carry a pipe instead; nobody else changes", (d, x) => d.ToPipe = x),
            Flag("dark", "停电", "Blackout", (d, x) => d.Dark = x),
            Flag("wary", "里面的人一开局就提防着", "Everyone inside is wary from the start", (d, x) => d.Wary = x),
            Flag("barter", "等着谈的人都肯拿东西换吃喝", "People waiting to talk trade goods for food and drink", (d, x) => d.Barter = x),
            Flag("high", "卡特尔的守卫嗑了药：看得近，血多；别的人不变", "Cartel guards are high: shorter sight, more health; nobody else changes", (d, x) => d.High = x),
            Flag("empty_box", "有一只箱子是空的", "One container is empty", (d, x) => d.EmptyBox = x),
            Opt("goods", "核心房的箱子多一件，从这里抽：物品 ID，一个或一串", "One more item in the core room's container, drawn from these item IDs, one or a list", (d, v) => { d.Goods = Names(v); return d.Goods != null ? null : "要物品 ID，或一串这样的"; }),
            Flag("pack_goods", "一部分货搬到入口旁那间的箱子里", "Part of the goods is moved to the container next to the entrance", (d, x) => d.PackGoods = x),
            StateRow<TonightDef>("每间房挂上你登记的这种状态（on 是 room），加成、时机、按钮照它算；难关房不挂", "Your own state (on = room) put on every room except the boss room, for your stat lines, moments and buttons to look at"));

        private static AuthorField<TonightDef> Count(string name, string zh, string en, Action<TonightDef, SiteNum> put)
        {
            return NumRow(name, "整个地点" + zh, en + ", for the whole location", 0, MostPeople, put);
        }

        internal static Dictionary<string, string> Help() { return Table.Help(); }

        internal static TonightDef Read(string source, string name, Row row)
        {
            var d = new TonightDef(source, name);
            return Table.Read(d, row ?? new Row(), FieldLog.Say(source, d.What)) ? d : null;
        }
    }
}
