using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {

        private static AuthorField<SiteDraft>[] Draws(Func<string, string> to)
        {
            return new[]
            {
                Opt("junk", to("Table"), "垃圾档，不写没有；分了块也都用这一份", "Junk, default none; zones with their own loot share it", (d, v, at) => d.Now.Junk = Weights(d, v, at)),
                Opt("junk_pct", to("Junk"), "抽到垃圾档的百分比，从常货的几率里扣，不能比它大；不写是 0。要同时写 junk", "Percent chance of junk, taken out of the common tier's odds and never larger than them; default 0. Needs junk as well", (d, v, at) =>
                {
                    if (ConfigName(v) != null) Num(d, v, at, 0, 10000, (x, now) => { d.Now.JunkOdds = now; d.Now.Into.Junk = x; });
                    else Int(d, v, at, 0, 100, x => { d.Now.JunkOdds = x * 100; d.Now.Into.Junk = x * 100; });
                }),
                Opt("tier_basis", to("TierBasis"), "四档的几率，四个数加起来 10000，不写是 6000、3000、900、100", "Odds of the four tiers, four numbers adding up to 10000, default 6000, 3000, 900, 100", (d, v, at) => Numbers(d, v, at, 4, (x, put) => { d.Now.Basis = x; d.Now.Into.TierBasis = put; })),
                Opt("per_box", to("PerBox"), "普通箱、目标箱、核心房目标箱各出几件，不写是 3、4、4；每样最多 50", "Items per container, per target container, per target container in the core room, default 3, 4, 4; each at most 50", (d, v, at) => Numbers(d, v, at, 3, (x, put) => { if (Math.Max(x[0], Math.Max(x[1], x[2])) > MostItems) d.Fail(at + "：每样最多 " + MostItems); else d.Now.Into.PerBox = put; })),
            };
        }


        private static AuthorField<SiteDraft>[] Odds(Func<string, string> to)
        {
            return Join(Draws(to), new[]
            {
                Opt("core_hot", to("CoreHot"), "核心房保底几件抢手货，不写是 1；最多 50", "Guaranteed hot items in the core room, default 1; at most 50", (d, v, at) => Num(d, v, at, 0, MostItems, (x, now) => d.Now.Into.CoreHot = x)),
                Opt("boss_hot", to("BossHot"), "难关房保底几件抢手货，不写是 1；最多 50", "Guaranteed hot items in the boss room, default 1; at most 50", (d, v, at) => Num(d, v, at, 0, MostItems, (x, now) => d.Now.Into.BossHot = x)),
                Opt("normal_tier_pct", to("NormalTierPct"), "普通房好货的几率打几折，百分数，不写是 75；最多 100", "Odds of better tiers in ordinary rooms, in percent, default 75; at most 100", (d, v, at) => Num(d, v, at, 0, 100, (x, now) => d.Now.Into.NormalTierPct = x)),
                Opt("boss_box_less", to("BossBoxLess"), "难关房每箱少几件，不写是 0；最多 50", "Items fewer per container in the boss room, default 0; at most 50", (d, v, at) => Num(d, v, at, 0, MostItems, (x, now) => d.Now.Into.BossBoxLess = x)),
            });
        }


        private static T Usual<T>(T g) where T : GoodsRow
        {
            g.TierBasis = new[] { 6000, 3000, 900, 100 }; g.PerBox = new[] { 3, 4, 4 };
            g.Junk = 0; g.CoreHot = 1; g.BossHot = 1; g.NormalTierPct = 75; g.BossBoxLess = 0;
            return g;
        }


        private static void CheckOdds(SiteDraft d, SiteDraft.Goods g)
        {
            long sum = 0;
            foreach (int n in g.Basis) sum += n;
            if (sum != 10000 && sum + g.JunkOdds != 10000) d.Fail(g.At + ".tier_basis：四个数加起来要是 10000（或者再加上垃圾正好 10000），现在是 " + sum);
            else if (sum == 10000 && g.JunkOdds > g.Basis[0]) d.Fail(g.At + ".junk_pct：垃圾从常货的几率里扣，最多 " + g.Basis[0] / 100 + "（tier_basis 的第一个数除以 100）");
        }




        private static void FullName(SiteDraft d, object v, string at, Action<string> put)
        {
            Text(d, v, at, x =>
            {
                if (d.Own || x.StartsWith(d.Source + ".", StringComparison.Ordinal) && Plain(x.Substring(d.Source.Length + 1), true)) put(x);
                else d.Fail(at + "：要写成 \"" + d.Source + ".名字\"，名字只用小写字母、数字、_、-，给的是 " + Show(x));
            });
        }

        public static readonly SiteSection BoxKind = Sec("box_kinds", "一种箱子", "One kind of container",
            Must("id", "BoxKinds", "\"你的模组id.名字\"，布局的 box_kinds、主题的 item_box 写它；两个地点不能重名", "\"your_mod_id.name\", used by box_kinds on a layout and item_box on a theme; two sites cannot share one", (d, v, at) => FullName(d, v, at, x => d.Box.Id = x)),
            Must("name", "BoxKinds", "叫什么，字表键：指着箱子、打开箱子时写", "Its name, a localization key: shown when you point at it or open it", (d, v, at) => Text(d, v, at, x => d.Box.NameKey = x)),
            Opt("picture", "BoxKinds", "图名，搜过以后用后面加 _open 的那张；先找你模组里的，再找长夜的。没有图就画普通箱子", "Picture name; the one with _open added is used once searched. Looks in your mod first, then in The Long Night. Drawn as an ordinary container if there is none", (d, v, at) => Text(d, v, at, x => d.Box.Picture = x)),
            Flag("standing", "BoxKinds", "一直空着也摆在房里，抽货时不往里放；不写是假：没分到货的箱子不摆", "Stays in the room even though no loot is put in it; default false: containers that get no loot are not placed", (d, x) => d.Box.Standing = x));

        private static void ReadBoxKinds(SiteDraft d, object v, string at)
        {
            var list = new List<BoxKindDef>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.Box = new BoxKindDef();
                BoxKind.Read(d, r.Value, r.Key + ".");
                if (list.Exists(x => x.Id == d.Box.Id)) d.Fail(r.Key + ".id：" + d.Box.Id + " 写了两遍");
                list.Add(d.Box);
            }
            d.Def.BoxKinds = list.ToArray();
        }



        private static readonly string[] ThemeLooks = { "upper_lobby", "upper_med_out", "upper_med", "upper_sec_out", "upper_sec", "upper_eng_out", "upper_eng", "upper_ser_out", "upper_ser" };

        public static readonly SiteSection ThemeGoods = Sec("themes.loot", "主题房的货。哪一档在 tier_basis 里是 0，那一档可以不写", "Loot of a themed room. A tier whose number in tier_basis is 0 can be left out",
            Join(Join(Tiers("Themes", Opt), Odds(x => "Themes")),
            Opt("room_hot", "Themes", "这一间保底几件抢手货，不写是 0；放保底目标箱的那一间、难关房照 core_hot、boss_hot", "Guaranteed hot items in this room, default 0; the room with the guaranteed target container and the boss room use core_hot and boss_hot", (d, v, at) => Num(d, v, at, 0, MostItems, (x, now) => ((ThemeLoot)d.Now.Into).RoomHot = x))));

        public static readonly SiteSection VaultGoods = Sec("themes.vault.loot", "隔间的货。哪一档在 tier_basis 里是 0，那一档可以不写", "Loot of the vault. A tier whose number in tier_basis is 0 can be left out",
            Join(Tiers("Themes", Opt), Draws(x => "Themes")));

        public static readonly SiteSection Vault = Sec("themes.vault", "主题房里的隔间：其中一种箱子另抽一份好货", "The vault of a themed room: one kind of container with its own, better loot",
            Must("box", "Themes", "哪种箱子是隔间的，box_kinds 里的 id", "Which kind of container belongs to the vault, an id from box_kinds", (d, v, at) => Text(d, v, at, x => d.Theme.VaultKind = x)),
            Ours(Opt("table", "Themes", "货表的内部名字", "Internal name of the loot table", (d, v, at) => Text(d, v, at, x => d.TableName = x))),
            Must("loot", "Themes", "隔间的货，一个字典，见下", "Loot of the vault, a dictionary, see below", (d, v, at) => ReadGoods(d, v, at, d.Theme.Vault, ".vault", VaultGoods)));

        public static readonly SiteSection Theme = Sec("themes", "一种主题房", "One room theme",
            Must("id", "Themes", "\"你的模组id.名字\"，站上的 theme 写它；两个地点不能重名", "\"your_mod_id.name\", used by theme on a station; two sites cannot share one", (d, v, at) => FullName(d, v, at, x => d.Theme.Id = x)),
            Must("name", "Themes", "叫什么，字表键：指着路线图上的卡片时写", "Its name, a localization key: shown when you point at the card on the route map", (d, v, at) => Text(d, v, at, x => d.Theme.NameKey = x)),
            Opt("look", "Themes", "卡片底色，地点的 look 写了 upper 的还换地板、墙、灯光、摆设：" + string.Join("、", ThemeLooks) + "；不写就照地点的", "Colour of the card and, with look = upper on the site, floor, walls, light and decorations: " + string.Join(", ", ThemeLooks) + "; as the rest of the site if left out", (d, v, at) => Word(d, v, at, x => d.Theme.Look = x, ThemeLooks)),
            Ours(Opt("table", "Themes", "货表的内部名字", "Internal name of the loot table", (d, v, at) => Text(d, v, at, x => d.TableName = x))),
            Must("loot", "Themes", "这种房间的箱子出什么货，一个字典，见下", "What containers in these rooms hold, a dictionary, see below", (d, v, at) => ReadGoods(d, v, at, d.Theme.Loot, "", ThemeGoods)),
            Opt("item_box", "Themes", "物品 id → 进哪种箱子（box_kinds 里的 id）；没写的、这间没有那种箱子的，放进东西最多的那只", "Item id to the kind of container it goes in, an id from box_kinds; anything not listed, or whose kind is not in the room, goes in the fullest container", ReadItemBox),
            Opt("vault", "Themes", "隔间，一个字典，见下；不写没有", "A vault, a dictionary, see below; none if left out", (d, v, at) => { d.Theme.Vault = Usual(new ThemeLoot { RoomHot = 0 }); Inside(d, v, at, Vault); }),
            Opt("rules", "Themes", "这里特别的规矩，一串：cold 冷、shelf_tip 货架 F 推得倒", "Special rules here, a list: cold, or shelf_tip (shelves, F, can be pushed over)", (d, v, at) => { string[] all = { RoomRuleIds.Cold, RoomRuleIds.ShelfTip }; Several(d, v, at, all, all, x => d.Theme.Rules = x); }),
            Opt("carry", "Themes", "里面的雇佣兵身上带哪一类消耗品：lobby、med、sec、eng、ser；不写不带", "Which consumables the mercenaries in it carry: lobby, med, sec, eng or ser; none if left out", (d, v, at) => Pick(d, v, at, x => d.Theme.MercZone = x, new[] { "lobby", "med", "sec", "eng", "ser" }, new[] { MercZones.Lobby, MercZones.Med, MercZones.Sec, MercZones.Eng, MercZones.Ser })),
            Opt("card", "Themes", "布局里的刷卡门 d 收哪个部门的卡：sec（不写就是）、med、eng、ser；指挥卡都能开", "Which department's card opens the card door (d) in the layout: sec (default), med, eng or ser; a command card opens any", (d, v, at) => Pick(d, v, at, x => d.Theme.CardDept = x, new[] { "sec", "med", "eng", "ser" }, new[] { 1, 2, 3, 4 })));

        private static void ReadThemes(SiteDraft d, object v, string at)
        {
            var list = new List<RoomTheme>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.Theme = new RoomTheme { Loot = Usual(new ThemeLoot { RoomHot = 0 }) };
                Theme.Read(d, r.Value, r.Key + ".");
                if (list.Exists(x => x.Id == d.Theme.Id)) d.Fail(r.Key + ".id：" + d.Theme.Id + " 写了两遍");
                list.Add(d.Theme);
            }
            d.Def.Themes = list.ToArray();
        }


        private static void ReadGoods(SiteDraft d, object v, string at, ThemeLoot into, string tail, SiteSection of)
        {
            d.Now = new SiteDraft.Goods { At = at, Into = into, Id = d.TableName ?? "theme:" + d.Theme.Id + tail, MaySkip = true };
            d.TableName = null;
            d.ThemeGoods.Add(d.Now);
            Inside(d, v, at, of);
            d.Now = d.SiteGoods;
        }

        private static void ReadItemBox(SiteDraft d, object v, string at)
        {
            Dictionary<string, object> rows = Row(d, v, at);
            if (rows == null) return;
            foreach (KeyValuePair<string, object> kv in rows) if (Known(d, kv.Key, at)) Text(d, kv.Value, at + "." + kv.Key, x => d.Theme.ItemKind[kv.Key] = x);
        }


        private static void CheckThemes(SiteDraft d)
        {
            SiteDef s = d.Def;
            Action<string, string> kind = (id, at) => { if (!Array.Exists(s.BoxKinds, x => x.Id == id)) d.Fail(at + "：box_kinds 里没有 " + Show(id)); };
            for (int i = 0; i < s.Themes.Length; i++)
            {
                RoomTheme t = s.Themes[i];
                foreach (KeyValuePair<string, string> e in t.ItemKind)
                {
                    string at = "themes[" + i + "].item_box." + e.Key;
                    kind(e.Value, at);
                    if (e.Value == t.VaultKind) d.Fail(at + "：隔间的箱子只放 vault.loot 抽的");
                    else if (Array.Exists(s.BoxKinds, x => x.Id == e.Value && x.Standing)) d.Fail(at + "：" + e.Value + " 写了 standing，抽货时不往里放");
                }
                if (t.VaultKind != null) kind(t.VaultKind, "themes[" + i + "].vault.box");
            }
            if (s.Loot.Themed == true && s.Themes.Length == 0) d.Fail("loot.by_theme：要写 themes");
            foreach (LayoutGroup g in s.Groups)
                for (int i = 0; i < g.Layouts.Length; i++)
                {
                    string[] kinds = g.Layouts[i].BoxKinds;
                    if (kinds == null) continue;
                    string at = "rooms." + g.Key + "[" + i + "].box_kinds";
                    int boxes = BoxLoot.Marks(g.Layouts[i]).Count;
                    if (kinds.Length != boxes) d.Fail(at + "：图上有 " + boxes + " 只箱子，写了 " + kinds.Length + " 个");
                    foreach (string k in kinds) kind(k, at);
                }
            for (int m = 0; m < s.Maps.Length; m++)
                for (int i = 0; i < (s.Maps[m].Stations ?? new StationDef[0]).Length; i++)
                {
                    StationDef st = s.Maps[m].Stations[i];
                    string at = "maps[" + m + "].stations[" + i + "].theme";
                    bool fights = RoomKinds.Fights(st.Options[0].Kind);
                    if (st.Theme != null && !fights) d.Fail(at + "：休整房、不打仗的一站没有箱子，不写这一栏");
                    else if (st.Theme != null && !Array.Exists(s.Themes, x => x.Id == st.Theme)) d.Fail(at + "：themes 里没有 " + Show(st.Theme));
                    else if (st.Theme == null && fights)
                    {
                        if (s.Loot.Themed == true) d.Fail(at + "：loot 写了 by_theme，每间打仗的站都要写");
                        foreach (string key in st.GroupKeys())
                        {
                            LayoutGroup g = Array.Find(s.Groups, x => x.Key == key);
                            if (g != null && Array.Exists(g.Layouts, x => x.BoxKinds != null)) d.Fail(at + "：rooms." + key + " 的布局写了 box_kinds，用它的站要写主题");
                        }
                    }
                }
        }
    }
}
