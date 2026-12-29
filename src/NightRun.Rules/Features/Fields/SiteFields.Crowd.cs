using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {


        public static readonly SiteSection Grunts = Sec("grunts", "莽夫", "Brutes",
            Flag("come", "Grunts.Come", "来不来，不写是真", "Whether they come, default true", (d, x) => d.Def.Grunts.Come = x),
            Flag("guns", "Grunts.Guns", "里面有没有拿枪的，不写是假", "Whether some of them carry guns, default false", (d, x) => d.Def.Grunts.Guns = x),
            Must("hp_melee", "Grunts.HpMelee", "拿刀棍的多少血", "HP of the ones with melee weapons", (d, v, at) => Num(d, v, at, 1, int.MaxValue, (x, now) => d.Def.Grunts.HpMelee = x)),
            Opt("hp_gun", "Grunts.HpGun", "拿枪的多少血，不写和拿刀棍的一样", "HP of the ones with guns, same as hp_melee if left out", (d, v, at) => Num(d, v, at, 1, int.MaxValue, (x, now) => d.Def.Grunts.HpGun = x)));

        private static void ReadGrunts(SiteDraft d, object v, string at)
        {
            SiteGrunts g = d.Def.Grunts = new SiteGrunts { Come = true, Guns = false };
            Inside(d, v, at, Grunts);
            if (!g.HpGun.IsSet) g.HpGun = g.HpMelee;
        }



        private static AuthorField<SiteDraft> AmbushWho(string name, string to, string zh, string en, Action<SiteAmbush, string> put)
        {
            return Opt(name, "Ambush." + to, zh, en, (d, v, at) => { string chars = FoeChars(d, v, at, true); if (chars != null) put(d.Def.Ambush, chars); });
        }

        public static readonly SiteSection Ambush = Sec("ambush", "截击", "Ambushes",
            Must("rooms", "Ambush.Rooms", "过道，一条一个字典，截住时抽一条", "Corridors, one dictionary each; one is drawn when you are stopped", ReadCorridors),
            AmbushWho("sneak", "Sneak", "潜行那一类摆谁：敌人的名字，或一串；第几个人用第几个名字，多出来的用第一个。不写就不出这一类，四类至少写一类", "Who is there in a sneak ambush: an enemy name or a list, one name per person, extra people use the first. This kind never happens if left out; write at least one of the four", (a, x) => a.Sneak = x),
            AmbushWho("fight", "Fight", "开打那一类摆谁，写法一样", "Who is there in a fight, same format", (a, x) => a.Fight = x),
            AmbushWho("question", "Question", "盘问那一类摆谁，写法一样；写会先喝问的人，他们收东西放行", "Who is there when you are questioned, same format; use people who challenge you first, since they take something and let you pass", (a, x) => a.Question = x),
            AmbushWho("pass", "Pass", "过路那一类摆谁，只来一个", "Who is there when someone just passes by, one person only", (a, x) => a.Pass = x),
            Opt("fight_count", "Ambush.FightMin Ambush.FightMax", "开打来几个人，[最少, 最多]，最多 20；不写照长夜的。过道里标的格不够就少来几个", "How many people in a fight, [least, most], at most 20; The Long Night's numbers if left out. Fewer come if the corridor marks fewer cells", (d, v, at) => Span(d, v, at, 1, 20, (lo, hi) => { d.Def.Ambush.FightMin = lo; d.Def.Ambush.FightMax = hi; })),
            Flag("surprise", "Ambush.FightIsAmbush", "开打那一类算不算埋伏（一进去他们就知道你来了），不写是真", "Whether a fight is an ambush (they know you are there from the start), default true", (d, x) => d.Def.Ambush.FightIsAmbush = x),
            Opt("text", "Ambush.TextKey", "截住时写哪句，字表键；不写照哪一类写通用的", "The line shown when you are stopped, a localization key; a general line for each kind if left out", (d, v, at) => Text(d, v, at, x => d.Def.Ambush.TextKey = x)),
            Ours(Opt("show_as", "Ambush.ShowAs", "开发目录里摆成哪一类", "How the developer catalogue shows it", (d, v, at) => Pick<AmbushKind>(d, v, at, x => d.Def.Ambush.ShowAs = x, "sneak", "fight", "question", "pass"))));

        public static readonly SiteSection AmbushRoom = Sec("ambush.rooms", "一条过道", "One corridor",
            Must("map", "Ambush.Rooms", "一行一个字符串，写法同布局；P、E 各一个，人不画在里面", "One string per row, same as a layout; exactly one P and one E, no people in it", (d, v, at) => Texts(d, v, at, x => d.Corridor.Map = Translate(d, x, at))),
            Opt("sneak", "Ambush.Rooms", "潜行的人从哪走到哪：[x, y, 到 x, 到 y] 一串，一人一条", "Where the people of a sneak ambush walk: a list of [x, y, to x, to y], one each", (d, v, at) => Ints(d, v, at, 4, x => d.Corridor.Sneak = x)),
            Opt("fight", "Ambush.Rooms", "开打的人站哪：[x, y] 一串", "Where the people of a fight stand: a list of [x, y]", (d, v, at) => Ints(d, v, at, 2, x => d.Corridor.Fight = x)),
            Opt("talk", "Ambush.Rooms", "盘问的人站哪：[x, y] 一串，离 P 三四格才一进门就看见你", "Where the people who question you stand: a list of [x, y], three or four cells from P so that they see you at once", (d, v, at) => Ints(d, v, at, 2, x => d.Corridor.Talk = x)),
            Opt("pass", "Ambush.Rooms", "过路的人站哪：[x, y]", "Where the passer-by stands: [x, y]", (d, v, at) => Pair(d, v, at, x => d.Corridor.Pass = x)),
            Ours(Opt("slug", "Ambush.Rooms", "截图的文件名", "File name of screenshots", (d, v, at) => Text(d, v, at, x => d.Corridor.Slug = x))),
            Ours(Opt("name", "Ambush.Rooms", "开发目录里的名字", "Name in the developer catalogue", (d, v, at) => Text(d, v, at, x => d.Corridor.Name = x))));


        internal static readonly KeyValuePair<string, string>[] AmbushNames =
        {
            new KeyValuePair<string, string>("sneak", "sneak"), new KeyValuePair<string, string>("fight", "fight"),
            new KeyValuePair<string, string>("question", "talk"), new KeyValuePair<string, string>("pass", "pass"),
        };

        private static void ReadAmbush(SiteDraft d, object v, string at)
        {
            SiteAmbush a = d.Def.Ambush = SiteAmbush.None();
            a.ShowAs = null;
            Inside(d, v, at, Ambush);
            bool any = false;
            for (int k = 0; k < 4; k++)
            {
                if (a.Chars((AmbushKind)k) == "") continue;
                any = true;
                a.ShowAs = a.ShowAs ?? (AmbushKind)k;
                for (int i = 0; i < a.Rooms.Length; i++)
                    if (Corridors.Slots(a.Rooms[i], (AmbushKind)k) == 0) d.Fail(at + ".rooms[" + i + "]." + AmbushNames[k].Value + "：写了 " + AmbushNames[k].Key + "，每条过道都要标他们在哪");
            }
            if (!any) d.Fail(at + "：sneak、fight、question、pass 至少写一类");
        }

        private static void ReadCorridors(SiteDraft d, object v, string at)
        {
            var list = new List<CorridorDef>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.Corridor = new CorridorDef { Slug = (d.Def.Id + "-corridor-" + (list.Count + 1)).Replace('.', '-'), Name = "过道 " + (list.Count + 1) };
                d.LayoutGround.Clear();
                d.LayoutBoxes = new List<LayoutBox>();
                AmbushRoom.Read(d, r.Value, r.Key + ".");
                if (d.LayoutGround.Count + d.LayoutBoxes.Count > 0) d.Fail(r.Key + ".map：过道里不能摆地上的东西、上锁的箱子");
                if (d.Corridor.Map != null) list.Add(d.Corridor);
            }
            if (list.Count == 0) d.Fail(at + "：至少一条过道");
            d.Def.Ambush.Rooms = list.ToArray();
        }



        public static readonly SiteSection Budget = Sec("budget", "按威胁值预算摆人", "People placed by a threat budget",
            Must("base", "Budget.Base", "地点底数；每间房的预算 = 底数 × 房间有多深 × 难度", "Base number of the site; the budget of a room is the base times how deep the room is times difficulty", (d, v, at) => Num(d, v, at, 1, 100000, (x, now) => d.Def.Budget.Base = x)),
            Opt("on", "Budget.On", "开不开：1 开（不写就是），0 关", "1 turns it on (default), 0 off", (d, v, at) => Num(d, v, at, 0, 1, (x, now) => d.Def.Budget.On = x)),
            Flag("hiding", "Budget.Hiding", "普通房里拿枪的蹲掩体、绕得到他身后，核心房给潜行留一条路；不写是假", "In ordinary rooms gunmen take cover and can be flanked, and the core room keeps a way through for sneaking; default false", (d, x) => d.Def.Budget.Hiding = x),
            Opt("room", "Budget.Room", "普通房能抽到谁，一个字典，见下；不写照手摆。写了 extra_from_holes 的地点不看名单，只算几只老鼠", "Who can be drawn in ordinary rooms, a dictionary, see below; placed as drawn if left out. Sites with extra_from_holes ignore the cast and only count rats", (d, v, at) => d.Def.Budget.Room = ReadCast(d, v, at, false)),
            Opt("boss", "Budget.Boss", "难关房能抽到谁，写法一样", "Who can be drawn in the boss room, same format", (d, v, at) => d.Def.Budget.Boss = ReadCast(d, v, at, true)));

        public static readonly SiteSection Cast = Sec("budget.room", "一份名单，budget.boss 的写法一样", "One cast; budget.boss takes the same",
            Must("kinds", "Budget.Room", "能抽到的人，一种一个字典", "Who can be drawn, one dictionary each", ReadKinds),
            Opt("also_drawn", "Budget.Room", "布局里还有哪几种人也一起换掉：敌人的名字，或一串", "Other people in the layout that are replaced as well: an enemy name or a list", (d, v, at) => d.Cast.AlsoDrawn = FoeChars(d, v, at, true, d.CastBoss) ?? ""),
            Opt("fixed", "Budget.Room", "布局里固定不动、也算进预算的头目：camp_boss；不写的头目照样站着，不算钱", "The boss who stays where the layout puts them and counts towards the budget: camp_boss; a boss not written here stays as well but is not counted", (d, v, at) =>
            {
                MapFoe f = FoeOf(d, v, at);
                if (f == null) return;
                if (f.BossOnly && !d.CastBoss) d.Fail(at + "：" + f.Name + " 只许放在难关房");
                d.Cast.FixedChar = f.Ch.ToString();
                d.Cast.FixedKey = RoomBudget.KeyOf(f.Ch);
                if (!RoomBudget.Costs.Has(d.Cast.FixedKey)) d.Fail(at + "：标价表里没有 " + v);
            }),
            Opt("gun_body", "Budget.Room", "拿枪的是谁：thief_gun、cartel_gun；不写照 kinds 里写了 gun 的那一种", "Who carries the guns: thief_gun or cartel_gun; taken from the kind with gun if left out", (d, v, at) => Word(d, v, at, x => d.Cast.GunBody = x, ThreatCost.ThiefGun, ThreatCost.CartelGun)),
            Opt("gun_user", "Budget.Room", "枪从谁的枪池里抽：other、merc、cartel；不写照 gun_body", "Whose gun pool the guns come from: other, merc or cartel; follows gun_body if left out", (d, v, at) => Pick<GunUser>(d, v, at, x => d.Cast.GunUser = x, "other", "merc", "cartel")),
            Opt("gun_tiers", "Budget.Room", "枪从第几档抽到第几档，[从, 到]，0 到 3；不写是 [0, 1]", "Gun tiers to draw from, [from, to], 0 to 3; default [0, 1]", (d, v, at) => Span(d, v, at, 0, 3, (lo, hi) => { d.Cast.GunFromTier = lo; d.Cast.GunToTier = hi; })));

        public static readonly SiteSection Kind = Sec("budget.room.kinds", "名单里的一种人", "One kind in a cast",
            Must("foe", "Budget.Room", "敌人的名字，或你登记的敌人 id", "An enemy name, or the id of an enemy you registered", (d, v, at) => d.KindFoe = FoeOf(d, v, at)),
            Must("weight", "Budget.Room", "权重，越大越常抽到；0 就不抽", "Weight, higher is drawn more often; 0 is never drawn", (d, v, at) => Num(d, v, at, 0, MostWeight, (x, now) => d.KindWeight = x)),
            Flag("gun", "Budget.Room", "枪照 gun_tiers 抽，只有 thief_gun、cartel_gun 能写；不写是假", "The gun is drawn from gun_tiers; only for thief_gun and cartel_gun; default false", (d, x) => d.KindGun = x),
            Opt("holds", "Budget.Room", "手上拿哪样，只有 camp_crew 要写：pipe_weapon、crowbar、hatchet", "What they hold, only for camp_crew: pipe_weapon, crowbar or hatchet", (d, v, at) => Word(d, v, at, x => d.KindHolds = x, Enemies.RaiderWeapons)),
            Opt("cost", "Budget.Room", "这一个人算多少预算；标价表里有的不用写，你自己登的敌人要写；写了 gun 的不能写，照抽到的枪算；只收整数", "How much budget one of them takes; not needed for enemies The Long Night has priced, required for your own; not with gun, where the drawn gun sets it; whole numbers only", (d, v, at) => Int(d, v, at, 1, 100000, x => d.KindCost = x)));

        private static void ReadBudget(SiteDraft d, object v, string at)
        {
            d.Def.Budget = SiteBudget.Off();
            d.Def.Budget.On = 1;
            d.HasBudget = true;
            Inside(d, v, at, Budget);
        }

        private static BudgetCast ReadCast(SiteDraft d, object v, string at, bool boss)
        {
            d.CastBoss = boss;
            BudgetCast c = d.Cast = new BudgetCast { Kinds = new BudgetKind[0], AlsoDrawn = "", FixedChar = "", FixedKey = "", GunFromTier = 0, GunToTier = 1 };
            Inside(d, v, at, Cast);
            foreach (BudgetKind k in c.Kinds)
            {
                if (!k.Gun) continue;
                c.GunBody = c.GunBody ?? k.Key;
                if (c.GunBody != k.Key) d.Fail(at + "：拿枪的只能是一种，写了 " + c.GunBody + "，又有 " + k.Key);
            }
            c.GunBody = c.GunBody ?? ThreatCost.ThiefGun;
            c.GunUser = c.GunUser ?? (c.GunBody == ThreatCost.CartelGun ? GunUser.Cartel : GunUser.Other);
            return c;
        }

        private static void ReadKinds(SiteDraft d, object v, string at)
        {
            var list = new List<BudgetKind>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                d.KindFoe = null; d.KindWeight = 0; d.KindGun = false; d.KindHolds = null; d.KindCost = 0;
                Kind.Read(d, r.Value, r.Key + ".");
                MapFoe f = d.KindFoe;
                if (f == null) continue;
                string key = RoomBudget.KeyOf(f.Ch, d.KindHolds);
                if (d.KindGun && !RoomBudget.DrawsGun(f.Ch)) d.Fail(r.Key + ".gun：只有 thief_gun、cartel_gun 能写");
                if (d.KindGun && d.KindCost > 0) d.Fail(r.Key + ".cost：写了 gun 的照抽到的枪算，不能写");
                if (f.Def != null && f.Def.Pest) d.Fail(r.Key + ".foe：老鼠不从名单里抽，地点写 extra_from_holes 就按只数算");
                if (f.BossOnly && !d.CastBoss) d.Fail(r.Key + ".foe：" + f.Name + " 只许放在难关房");
                if (f.Ch == 'b' ? d.KindHolds == null : d.KindHolds != null) d.Fail(r.Key + ".holds：camp_crew 要写，别的敌人不能写");
                if (!d.KindGun && d.KindCost == 0 && !RoomBudget.Costs.Has(key)) d.Fail(r.Key + ".cost：标价表里没有 " + f.Name + "，要写一个数");
                list.Add(new BudgetKind(key ?? f.Name, f.Ch, d.KindWeight, d.KindGun, d.KindHolds, d.KindCost));
            }
            if (list.Count == 0) d.Fail(at + "：至少一种");
            d.Cast.Kinds = list.ToArray();
        }
    }
}
