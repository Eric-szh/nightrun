using System;
using System.Collections;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    public static partial class SiteFields
    {

        internal sealed class SpotDraft
        {
            public int[] Who, At, Target, To;
            public Dir Face = Dir.Left, Away = Dir.Left;
            public TraitMask Can;
            public Trait Do = Trait.Look;
            public int[][] Loop, Checks;
            public bool Gun, Melee = true;
            public List<PersonSpot> Also = new List<PersonSpot>();

            public Pos Pos { get { return Of(At ?? Who); } }
            public int[] Patrol { get { return To == null ? null : new[] { Pos.X, Pos.Y, To[0], To[1] }; } }
            public static Pos Of(int[] p) { return new Pos(p[0], p[1]); }
        }

        private static readonly string[] CanNames = { "patrol", "look", "wander", "erratic" };
        private static readonly TraitMask[] CanValues = { TraitMask.Patrol, TraitMask.Look, TraitMask.Wander, TraitMask.Erratic };

        private static AuthorField<SiteDraft> Can(string to, string zh, string en)
        {
            return Opt("can", to, zh, en, (d, v, at) => Several(d, v, at, CanNames, CanValues, x => { foreach (TraitMask m in x) d.Spot.Can |= m; }));
        }
        private static AuthorField<SiteDraft> Who(string to)
        {
            return Must("who", to, "哪一个人：他在 map 上的格，[x, y]", "Which person: their cell on the map, [x, y]", (d, v, at) => Pair(d, v, at, x => d.Spot.Who = x));
        }
        private static AuthorField<SiteDraft> Face(string to)
        {
            return Opt("face", to, "朝哪：left、right、up、down，不写是 left", "Which way they face: left, right, up or down, default left", (d, v, at) => Pick<Dir>(d, v, at, x => d.Spot.Face = x, "left", "right", "up", "down"));
        }
        private static AuthorField<SiteDraft> PatrolTo(string to)
        {
            return Opt("patrol", to, "巡逻走到哪一格，[x, y]；can 里有 patrol 就要写", "The cell the patrol walks to, [x, y]; needed when can has patrol", (d, v, at) => Pair(d, v, at, x => d.Spot.To = x));
        }

        public static readonly SiteSection Spots = Sec("rooms.spots", "一个人能站的几处。拿枪的人只站原位，不换地方", "Places one person can stand. People with guns always keep their original cell",
            Who("RoomLayout.People"),
            Can("RoomLayout.People", "站在原位时能干什么，一串，每趟抽一样：patrol 巡逻（patrols 里要有从这一格起的一条）、look 张望、wander 游荡、erratic 行踪不定（地点写了 erratic_pct 才会抽到）；不写的话，有路线就巡逻，没有就站着", "What they can do in their original cell, a list, one is drawn each trip: patrol (patrols must have a route starting here), look, wander, erratic (only drawn if the site has erratic_pct); left out, they patrol if they have a route and stand still otherwise"),
            Opt("also", "RoomLayout.People", "另外几处，一处一个字典；每趟在原位和这几处里抽一处", "Other places, one dictionary each; every trip draws one of these or the original cell", (d, v, at) =>
            {
                SpotDraft who = d.Spot;
                foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
                {
                    SpotDraft s = ReadSpot(d, SpotAlso, r);
                    if (s.At == null) continue;
                    CheckPatrol(d, s, r.Key);
                    who.Also.Add(new PersonSpot { Pos = s.Pos, Facing = s.Face, Can = s.Can, Patrol = s.Patrol });
                }
                d.Spot = who;
            }));

        public static readonly SiteSection SpotAlso = Sec("rooms.spots.also", "另外一处", "Another place",
            Must("at", "RoomLayout.People", "站哪一格，[x, y]", "The cell, [x, y]", (d, v, at) => Pair(d, v, at, x => d.Spot.At = x)),
            Face("RoomLayout.People"),
            Can("RoomLayout.People", "站在这里能干什么，写法同上", "What they can do here, same format as above"),
            PatrolTo("RoomLayout.People"));

        public static readonly SiteSection Watch = Sec("rooms.watch_sets", "一套里的一个人。拿枪的人只能写 post，站原位", "One person in a set. People with guns can only be post, in their original cell",
            Who("RoomLayout.Chains"),
            Opt("at", "RoomLayout.Chains", "这一套里他站哪一格，[x, y]，不写是原位", "The cell they stand in for this set, [x, y], default their original cell", (d, v, at) => Pair(d, v, at, x => d.Spot.At = x)),
            Must("do", "RoomLayout.Chains", "post 站岗、watch 盯着另一个人、check 走一圈查岗", "post stands guard, watch keeps an eye on someone, check walks a loop and checks on people", (d, v, at) => Pick(d, v, at, x => d.Spot.Do = x, new[] { "post", "watch", "check" }, new[] { Trait.Look, Trait.Watch, Trait.Check })),
            Face("RoomLayout.Chains"),
            Opt("target", "RoomLayout.Chains", "watch 要写：盯谁，他在 map 上的格，也要在这一套里", "Needed for watch: who they watch, that person's cell on the map; must be in this set too", (d, v, at) => Pair(d, v, at, x => d.Spot.Target = x)),
            Opt("away", "RoomLayout.Chains", "watch 转开时朝哪，不写是 left", "Which way watch looks when turned away, default left", (d, v, at) => Pick<Dir>(d, v, at, x => d.Spot.Away = x, "left", "right", "up", "down")),
            Opt("loop", "RoomLayout.Chains", "check 要写：一圈的拐点，一串 [x, y]，首尾相接，相邻两个要横平竖直，自己站的格要在圈上", "Needed for check: corners of the loop, a list of [x, y] joined end to end; neighbours must line up, and their own cell must be on the loop", (d, v, at) => Ints(d, v, at, 2, x => d.Spot.Loop = x)),
            Opt("checks", "RoomLayout.Chains", "check 要写：查谁，一串他们在 map 上的格，也要在这一套里", "Needed for check: who they check on, a list of cells on the map; they must be in this set too", (d, v, at) => Ints(d, v, at, 2, x => d.Spot.Checks = x)));

        public static readonly SiteSection BudgetSpot = Sec("rooms.budget_spots", "按预算摆人时能站的一格", "One cell for people placed by budget",
            Must("at", "RoomLayout.Slots", "哪一格，[x, y]", "The cell, [x, y]", (d, v, at) => Pair(d, v, at, x => d.Spot.At = x)),
            Can("RoomLayout.Slots", "站在这里能干什么，写法同 spots", "What they can do here, same format as spots"),
            Flag("gun", "RoomLayout.Slots", "能不能站拿枪的，不写是假", "Whether someone with a gun can stand here, default false", (d, x) => d.Spot.Gun = x),
            Flag("melee", "RoomLayout.Slots", "能不能站拿刀棍的，不写是真", "Whether someone with a melee weapon can stand here, default true", (d, x) => d.Spot.Melee = x),
            Face("RoomLayout.Slots"),
            PatrolTo("RoomLayout.Slots"));

        private static SpotDraft ReadSpot(SiteDraft d, SiteSection of, KeyValuePair<string, Dictionary<string, object>> r)
        {
            d.Spot = new SpotDraft();
            of.Read(d, r.Value, r.Key + ".");
            return d.Spot;
        }


        private static void CheckPatrol(SiteDraft d, SpotDraft s, string at)
        {
            if ((s.Can & TraitMask.Patrol) != 0 && s.To == null) d.Fail(at + ".patrol：can 里有 patrol，要写走到哪一格");
        }

        private static void ReadPersonSpots(SiteDraft d, object v, string at)
        {
            var list = new List<PersonSlots>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                SpotDraft s = ReadSpot(d, Spots, r);
                if (s.Who == null) continue;
                if (list.Exists(x => x.Origin == s.Pos)) d.Fail(r.Key + ".who：(" + s.Pos.X + "," + s.Pos.Y + ") 这个人写了两遍");
                list.Add(Placements.Who(s.Pos.X, s.Pos.Y, s.Can, s.Also.ToArray()));
            }
            d.LayoutSpots = list.ToArray();
        }

        private static void ReadWatchSets(SiteDraft d, object v, string at)
        {
            var sets = new List<ChainBatch>();
            var all = v is string || v is IDictionary ? null : v as IEnumerable;
            if (all == null) { d.Fail(at + "：要一串，每一套又是一串字典，给的是 " + Show(v)); return; }
            foreach (object one in all)
            {
                var list = new List<ChainMember>();
                foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, one, at + "[" + sets.Count + "]"))
                {
                    SpotDraft s = ReadSpot(d, Watch, r);
                    if (s.Who == null) continue;
                    if (s.Do == Trait.Watch && s.Target == null) { d.Fail(r.Key + ".target：watch 要写盯谁"); continue; }
                    if (s.Do == Trait.Check && (s.Loop == null || s.Checks == null)) { d.Fail(r.Key + "：check 要写 loop 和 checks"); continue; }
                    var m = new ChainMember { Origin = SpotDraft.Of(s.Who), Pos = s.Pos, Facing = s.Face, Trait = s.Do };
                    if (s.Do == Trait.Watch) { m.Watch = SpotDraft.Of(s.Target); m.Away = s.Away; }
                    if (s.Do == Trait.Check)
                    {
                        var loop = new List<int>();
                        foreach (int[] p in s.Loop) loop.AddRange(p);
                        m.Loop = loop.ToArray();
                        m.Checks = Array.ConvertAll(s.Checks, SpotDraft.Of);
                    }
                    list.Add(m);
                }
                sets.Add(new ChainBatch(list.ToArray()));
            }
            d.LayoutChains = sets.ToArray();
        }


        private static void ReadSwitches(SiteDraft d, object v, string at)
        {
            var list = new List<int[]>();
            var all = v is string || v is int[] ? null : v as IEnumerable;
            if (all != null) foreach (object o in all) list.Add(o as int[]);
            if (all == null || list.Exists(x => x == null || x.Length < 4 || x.Length % 2 != 0)) d.Fail(at + "：要一串 int[]，每个是开关的 x、y，再跟它管的卷帘门的 x、y，给的是 " + Show(v));
            else d.LayoutSwitches = list.ConvertAll(x => (int[])x.Clone()).ToArray();
        }

        private static void ReadBudgetSpots(SiteDraft d, object v, string at)
        {
            var list = new List<BudgetSlot>();
            foreach (KeyValuePair<string, Dictionary<string, object>> r in Rows(d, v, at))
            {
                SpotDraft s = ReadSpot(d, BudgetSpot, r);
                if (s.At == null) continue;
                CheckPatrol(d, s, r.Key);
                list.Add(new BudgetSlot { Pos = s.Pos, Facing = s.Face, Can = s.Can, Patrol = s.Patrol, Gun = s.Gun, Melee = s.Melee });
            }
            d.LayoutBudget = list.ToArray();
        }






        private static void HangSpots(SiteDraft d, RoomLayout l, string at)
        {
            Func<Pos, char> on = p => p.Y >= 0 && p.Y < l.Map.Length && p.X >= 0 && p.X < l.Map[p.Y].Length ? l.Map[p.Y][p.X] : ' ';
            Func<Pos, bool> person = p => MapFoes.At(on(p)) != null, floor = p => on(p) == '.' || person(p);
            Action<Pos, string> stand = (p, where) => { if (!floor(p)) d.Fail(at + "." + where + "：(" + p.X + "," + p.Y + ") 不是空地，站不了人"); };
            Action<Pos, string> known = (p, where) => { if (!person(p)) d.Fail(at + "." + where + "：(" + p.X + "," + p.Y + ") 上没有人"); };
            int bad = d.Bad.Count;

            for (int i = 0; i < d.LayoutSpots.Length; i++)
            {
                PersonSlots who = d.LayoutSpots[i];
                string where = "spots[" + i + "]";
                known(who.Origin, where + ".who");
                bool route = Array.Exists(l.Patrols ?? new int[0][], r => r[0] == who.Origin.X && r[1] == who.Origin.Y);
                if (route && who.Spots[0].Can == TraitMask.None) who.Spots[0].Can = TraitMask.Patrol;
                if ((who.Spots[0].Can & TraitMask.Patrol) != 0 && !route)
                    d.Fail(at + "." + where + ".can：写了 patrol，patrols 里要有从 (" + who.Origin.X + "," + who.Origin.Y + ") 起的一条");
                for (int k = 1; k < who.Spots.Length; k++)
                {
                    PersonSpot s = who.Spots[k];
                    stand(s.Pos, where + ".also[" + (k - 1) + "].at");
                    if (s.Patrol != null) stand(new Pos(s.Patrol[2], s.Patrol[3]), where + ".also[" + (k - 1) + "].patrol");
                }
            }
            for (int i = 0; i < d.LayoutChains.Length; i++)
                foreach (ChainMember m in d.LayoutChains[i].Members)
                {
                    ChainBatch set = d.LayoutChains[i];
                    string where = "watch_sets[" + i + "]";
                    if (!Array.Exists(d.LayoutSpots, x => x.Origin == m.Origin)) d.Fail(at + "." + where + "：(" + m.Origin.X + "," + m.Origin.Y + ") 这个人要先写进 spots");
                    stand(m.Pos, where + ".at");
                    if (m.Trait == Trait.Watch && (set.Of(m.Watch) == null || m.Watch == m.Origin)) d.Fail(at + "." + where + ".target：(" + m.Watch.X + "," + m.Watch.Y + ") 不在这一套里，或者是他自己");
                    if (m.Trait != Trait.Check) continue;
                    foreach (Pos p in m.Checks) if (set.Of(p) == null || p == m.Origin) d.Fail(at + "." + where + ".checks：(" + p.X + "," + p.Y + ") 不在这一套里，或者是他自己");
                    Pos[] loop = ChainBatch.LoopCells(m.Loop);
                    if (loop == null) { d.Fail(at + "." + where + ".loop：至少两个拐点，相邻两个要横平竖直"); continue; }
                    foreach (Pos p in loop) stand(p, where + ".loop");
                    if (Array.IndexOf(loop, m.Pos) < 0) d.Fail(at + "." + where + ".loop：他站的 (" + m.Pos.X + "," + m.Pos.Y + ") 不在圈上");
                }
            foreach (int[] r in d.LayoutSwitches ?? new int[0][])
                for (int k = 0; k < r.Length; k += 2)
                {
                    char want = k == 0 ? Cartel.SwitchChar : Cartel.ShutterChar;
                    if (on(new Pos(r[k], r[k + 1])) != want) d.Fail(at + ".switches：(" + r[k] + "," + r[k + 1] + ") 上不是" + (k == 0 ? "开关 S" : "卷帘门 Z"));
                }
            foreach (BudgetSlot s in d.LayoutBudget ?? new BudgetSlot[0])
            {
                stand(s.Pos, "budget_spots.at");
                if (Array.Exists(l.PeopleAt ?? new PeopleSpots[0], x => Array.IndexOf(x.At, s.Pos) >= 0)) d.Fail(at + ".budget_spots：(" + s.Pos.X + "," + s.Pos.Y + ") 已经写给 people_at 了");
                if (s.Patrol != null) stand(new Pos(s.Patrol[2], s.Patrol[3]), "budget_spots.patrol");
            }
            if (d.Bad.Count > bad) return;

            l.Switches = d.LayoutSwitches;
            if (d.LayoutChains.Length > 0) l.WithChains(d.LayoutChains);
            PersonSlots[] people = d.LayoutSpots;
            if (people.Length > 0) l.With(people);
            if (d.LayoutBudget != null) l.Budget(d.LayoutBudget);
        }
    }
}
