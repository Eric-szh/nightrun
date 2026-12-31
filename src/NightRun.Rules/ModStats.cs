using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NightRun.Rules
{

    public static class ModRow
    {
        internal static string Of(string source, string key, bool showSource) { return (showSource ? "@" : "@!") + source + "|" + key; }


        public static bool Read(string row, out string source, out string key, out bool showSource)
        {
            source = key = null;
            showSource = false;
            if (string.IsNullOrEmpty(row) || row[0] != '@') return false;
            showSource = row[1] != '!';
            int from = showSource ? 1 : 2, cut = row.IndexOf('|');
            source = row.Substring(from, cut - from);
            key = row.Substring(cut + 1);
            return true;
        }
    }


    internal static class ModStats
    {

        private sealed class Port
        {
            internal string Name, Zh, En;
            internal Stat Stat;
            internal Seg[] Segs;

            internal Ways Ways;

            internal bool Items;

            internal int Most;

            internal string[] Keys;
        }

        private const Ways Swings = Ways.Gun | Ways.Melee | Ways.Zap | Ways.HandShot;
        private const Ways Pays = Ways.PayShot | Ways.PayMelee | Ways.PaySkill | Ways.PayReload | Ways.PayAim | Ways.PayEquip | Ways.PayDrug | Ways.PayFood | Ways.PayMedic | Ways.PayLeave | Ways.PayBreak;
        private const Ways AlertWays = Ways.AlertNear | Ways.AlertPry | Ways.AlertMiss | Ways.AlertLure | Ways.AlertSmoke | Ways.AlertMissing | Ways.AlertClock | Ways.AlertMod;
        private static readonly Seg[] AddOnly = { Seg.Add }, MulOnly = { Seg.Mul };
        private const int MostTimes = 1000000;

        private static readonly Port[] Ports =
        {
            new Port { Name = "hit", Stat = Stat.Hit, Segs = new[] { Seg.Add, Seg.Late }, Ways = Swings, Items = true, Most = 100, Keys = new[] { "way", "item", "distance", "shot" },
                Zh = "命中，百分点；who 是出手的人。late 是距离衰减算完以后再加", En = "Hit chance in points; who is the attacker. late is added after range falloff" },
            new Port { Name = "dodge", Stat = Stat.Dodge, Segs = AddOnly, Most = 100, Keys = new string[0], Zh = "常驻闪避，百分点；who 是挨打的人", En = "Constant dodge in points; who is the one being hit" },
            new Port { Name = "ap", Stat = Stat.Ap, Segs = AddOnly, Ways = Pays, Items = true, Most = 99, Keys = new[] { "way", "item", "act" }, Zh = "花几点行动点，加减；本来不花的不问", En = "AP cost, plus or minus; not asked when it is already free" },
            new Port { Name = "stamina", Stat = Stat.Stamina, Segs = AddOnly, Ways = Pays, Items = true, Most = 99, Keys = new[] { "way", "item", "act" }, Zh = "花几点体力，加减；本来不花的不问", En = "Stamina cost, plus or minus; not asked when it is already free" },
            new Port { Name = "cells", Stat = Stat.Cells, Segs = AddOnly, Ways = Ways.MyWalk | Ways.MyCharge | Ways.CardWalk | Ways.FoeWalk, Most = 99, Keys = new[] { "way", "now" }, Zh = "一次走几格，加减", En = "Cells per move, plus or minus" },
            new Port { Name = "kick", Stat = Stat.Kick, Segs = MulOnly, Items = true, Keys = new[] { "item", "pull" }, Zh = "每发的后坐力，乘", En = "Recoil per shot, multiplier" },
            new Port { Name = "max_hp", Stat = Stat.MaxHp, Segs = AddOnly, Most = 999, Keys = new string[0], Zh = "生命上限，只管我方；进房、用药时才重算", En = "Max HP, your side only; recomputed on entering a room or taking meds" },
            new Port { Name = "max_stamina", Stat = Stat.MaxStamina, Segs = AddOnly, Most = 999, Keys = new string[0], Zh = "体力上限，只管我方", En = "Max stamina, your side only" },
            new Port { Name = "damage", Stat = Stat.Damage, Segs = new[] { Seg.Add, Seg.Mul, Seg.Late }, Ways = Swings | Ways.SecondBlade | Ways.Thorn | Ways.Shell, Items = true, Most = 999,
                Keys = new[] { "way", "item", "distance", "aim_layers", "overflow", "rounds", "pellets", "sneak", "crit_pct", "part_pct", "dodged" },
                Zh = "一下伤害，护甲以前；who 是出手的人。add 会被瞄准、暴击一起放大，late 不会", En = "Damage before armor; who is the attacker. add is scaled by aim and crits, late is not" },
            new Port { Name = "taken", Stat = Stat.Taken, Segs = new[] { Seg.Add, Seg.Mul, Seg.Late }, Most = 999, Keys = new string[0], Zh = "挨一下多挨几点（少挨填负数），护甲以后；who 是挨打的人", En = "Damage taken after armor (negative = less); who is the one being hit" },
            new Port { Name = "pain_pct", Stat = Stat.PainPct, Segs = MulOnly, Keys = new string[0], Zh = "挨一下涨的疼，乘；who 是挨打的人", En = "Pain gained per hit, multiplier; who is the one being hit" },

            new Port { Name = "shots", Stat = Stat.Shots, Segs = AddOnly, Items = true, Most = GunFields.MaxShots, Keys = new[] { "item", "hand", "mode", "loaded", "per" }, Zh = "一下打几发，加减；只管我方一颗颗子弹的枪，至少 1 发、不超过弹匣里剩的。开火函数自己定发数的不看它", En = "Shots per action, plus or minus; your bullet guns only, at least 1 and never more than what is loaded. A fire function that picks its own count ignores it" },
            new Port { Name = "crit", Stat = Stat.Crit, Segs = AddOnly, Ways = Swings, Items = true, Most = 1000, Keys = new[] { "way", "item", "distance" }, Zh = "暴击率，千分点；who 是出手的人。不会被暴击的人照旧不会", En = "Crit chance in tenths of a percent; who is the attacker. Targets immune to crits stay immune" },
            new Port { Name = "again", Stat = Stat.Again, Segs = AddOnly, Items = true, Most = 100, Keys = new[] { "item", "hand", "mode", "distance" }, Zh = "打完一下，不花行动点再开一下的几率，百分点；只管我方，最多多开一下", En = "Chance in points to fire again for free after a shot action; your side only, one extra action at most" },
            new Port { Name = "wear", Stat = Stat.Wear, Segs = MulOnly, Items = true, Keys = new[] { "item" }, Zh = "开枪掉的保养，乘", En = "Condition lost by firing, multiplier" },
            new Port { Name = "through_cover", Stat = Stat.Boxes, Segs = AddOnly, Ways = Ways.Gun, Items = true, Most = 1, Keys = new[] { "way", "item", "distance" },
                Zh = "开枪时箱子挡不挡：大于 0 就不挡，墙照挡；who 是开枪的人，vs 是挨打的人【试用】", En = "Whether boxes block the shot: above 0 they do not, walls still do; who is the shooter, vs the target. On trial" },
            new Port { Name = "alert_gain", Stat = Stat.AlertGain, Segs = new[] { Seg.Add, Seg.Mul }, Ways = AlertWays, Most = 20, Keys = new[] { "way", "amount" }, Zh = "警觉条涨几格；who 是惹出这一下的人。乘不尽的零头攒着，够一格再涨", En = "Cells the alert bar rises; who is the one causing it. Fractions are kept until they make a whole cell" },
            new Port { Name = "stamina_gain", Stat = Stat.StaminaGain, Segs = new[] { Seg.Add, Seg.Mul }, Ways = Ways.RegainRoom | Ways.RegainBreathe, Most = 999, Keys = new[] { "way", "amount" }, Zh = "进房、调息回几点体力，排在饥饿口渴打折前面", En = "Stamina regained on entering a room or by Breathe, before the hunger and thirst cuts" },
        };

        private static readonly Dictionary<string, string> KeyText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "who", "问的是谁的数：id、ours、kind、x、y、hp、max_hp、pain、down、states（自己登记的状态 → 变量）；房间之间没有 id 和位置 | Whose number it is; between rooms there is no id or position" },
            { "vs", "对面那个人，同 who；没有就没有这个键。taken 只在你们打的时候有，pain_pct 没有 | The other person, same keys as who; absent when there is none. taken has it only when your side hits, pain_pct never" },
            { "round", "第几回合；房间之间没有这个键 | Round number; absent between rooms" },
            { "room", "房间身上自己登记的状态 → 变量 | Your own room states and their fields" },
            { "way", "什么场合，写法同 ways | The situation, same names as ways" },
            { "item", "手上那一件的物品 id，没有是空串 | Item id in hand, empty when none" },
            { "gun", "主角的哪一把枪：id、no（这一件的编号）、states（自己登记的、挂在它上面的状态 → 变量）；不是主角的枪就没有这个键 | Which gun of the hero: id, no (number of this very item) and states (your own states on it); absent when it is not a gun of the hero" },
            { "distance", "离他几格；只有 again 和 gun、hand_shot、shell 有，不知道打谁时也没有这个键 | Tiles to the target; only for again and for gun, hand_shot and shell, and absent when the target is unknown" },
            { "shot", "连发第几发，从 0 数；late 段没有这个键 | Which shot of the burst, from 0; absent in late" },
            { "pull", "这一下打几发 | Shots in this pull" },
            { "hand", "哪只手：0 左、1 右，不在手上是 -1 | Which hand: 0 left, 1 right, -1 when not in hand" },
            { "mode", "射击模式的 id | Fire mode id" },
            { "loaded", "弹匣里剩几颗 | Rounds left in the magazine" },
            { "per", "每发扣几颗 | Rounds spent per shot" },
            { "act", "哪个技能的名字，不是技能是空串 | Skill name, empty otherwise" },
            { "now", "算到这一条之前是几格 | Tiles before this line" },
            { "amount", "本来涨几格、回几点（加减、乘之前） | The base number, before any add or mul" },
            { "aim_layers", "瞄了几层 | Aim layers" },
            { "overflow", "命中溢出几点 | Overflowing hit points" },
            { "rounds", "弹种的名字 | Ammo kind name" },
            { "pellets", "打中几颗铅弹，不是霰弹是 0 | Pellets landed, 0 when not a shotgun" },
            { "sneak", "是不是偷袭 | Sneak attack" },
            { "crit_pct", "暴击乘百分之几，没暴击是 100 | Crit percent, 100 without a crit" },
            { "part_pct", "打中的部位乘百分之几 | Body part percent" },
            { "dodged", "炸到时闪开了 | Dodged the blast" },
        };

        private static readonly string[] SegNames = { "add", "mul", "late" };
        private static readonly string[] SideNames = { "both", "you", "foe", "ally", "ours", "all" };

        private static readonly string[] Reports = { "own", "none", "aim", "overflow", "overpen", "ammo", "sneak", "part", "hard", "crit" };


        internal static Dictionary<string, string> Fields(string stat)
        {
            var d = new Dictionary<string, string>();
            Port p = Array.Find(Ports, x => x.Name == stat && Trials.Open(Trials.Stats, x.Name, null));
            if (p == null)
            {
                foreach (Port x in Ports) if (Trials.Open(Trials.Stats, x.Name, null)) d[x.Name] = x.Zh + " | " + x.En;
                return d;
            }
            foreach (string k in new[] { "who", "vs", "round", "room" }) d[k] = KeyText[k];
            foreach (string k in p.Keys) d[k] = KeyText[k];
            if (p.Items) d["gun"] = KeyText["gun"];
            d["(seg)"] = string.Join(", ", Array.ConvertAll(p.Segs, s => SegNames[(int)s]));
            if (p.Ways != Ways.None) d["(ways)"] = string.Join(", ", WayNames(p.Ways).ToArray());
            d["(items)"] = p.Items ? "true" : "false";
            return d;
        }



        private static readonly Dictionary<string, Ways> WayOf = NameWays();
        private static Dictionary<string, Ways> NameWays()
        {
            var d = new Dictionary<string, Ways>(StringComparer.Ordinal);
            foreach (Ways w in Enum.GetValues(typeof(Ways))) if (w != Ways.None) d[Snake(w.ToString())] = w;
            return d;
        }


        internal static readonly string[] RoundNames = Array.ConvertAll(Enum.GetNames(typeof(AmmoKind)), Snake);

        internal static string Snake(string name)
        {
            var o = new StringBuilder();
            foreach (char c in name) { if (char.IsUpper(c) && o.Length > 0) o.Append('_'); o.Append(char.ToLowerInvariant(c)); }
            return o.ToString();
        }

        private static List<string> WayNames(Ways ways)
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, Ways> kv in WayOf) if ((ways & kv.Value) != 0) l.Add(kv.Key);
            return l;
        }



        internal static StatLine Make(string source, string name, string stat, Dictionary<string, object> options, object value)
        {
            string what = source + " 的 " + name;
            Action<string> say = why => ModRegistry.Say(what, why);
            Port p = Array.Find(Ports, x => x.Name == stat && Trials.Open(Trials.Stats, x.Name, source));
            if (p == null && Array.Exists(Ports, x => x.Name == stat)) { say(Trials.Why(stat) + "，不收"); return null; }
            if (p == null) { say("没有 " + (stat ?? "null") + " 这个数，只有 " + string.Join("、", Array.ConvertAll(Array.FindAll(Ports, x => Trials.Open(Trials.Stats, x.Name, source)), x => x.Name)) + "，不收"); return null; }
            var f = new Filter { Port = p, Source = source, What = what, Seg = p.Segs[0] };
            Side side = Side.Both;
            Ways ways = p.Ways;
            string row = "", report = "own";
            bool show = true;
            foreach (KeyValuePair<string, object> kv in options ?? new Dictionary<string, object>())
            {
                var s = kv.Value as string;
                var many = kv.Value as string[];
                switch (kv.Key)
                {
                    case "seg":
                        int at = Array.IndexOf(SegNames, s);
                        if (at < 0 || Array.IndexOf(p.Segs, (Seg)at) < 0) { say("seg 在 " + stat + " 上只收 " + string.Join("、", Array.ConvertAll(p.Segs, x => SegNames[(int)x])) + "，不收"); return null; }
                        f.Seg = (Seg)at;
                        break;
                    case "side":
                        at = Array.IndexOf(SideNames, s);
                        if (at < 0) { say("side 只收 " + string.Join("、", SideNames) + "，不收"); return null; }
                        side = (Side)at;
                        break;
                    case "ways":
                        ways = Ways.None;
                        foreach (string w in many ?? new string[0])
                        {
                            Ways one;
                            if (w != null && WayOf.TryGetValue(w, out one) && (p.Ways & one) != 0) ways |= one;
                            else say("ways 在 " + stat + " 上没有 " + (w ?? "null") + "，丢掉");
                        }
                        if (ways == Ways.None) { say("ways 一种都不剩，不收"); return null; }
                        break;
                    case "items":
                        if (many == null || !p.Items) { say(p.Items ? "items 要字符串数组，不收" : stat + " 不看手上拿着什么，没有 items，不收"); return null; }
                        f.Items = new HashSet<string>(many, StringComparer.Ordinal);
                        break;
                    case "state":
                        if (!f.State.Read(kv.Value)) { say("state 要状态名，或 [状态名, 变量, 等于几]，不收"); return null; }
                        break;
                    case "row":
                        if (string.IsNullOrEmpty(s)) say("row 要一个字表键，当没写"); else row = s;
                        break;
                    case "report":
                        if (p.Stat != Stat.Damage || Array.IndexOf(Reports, s) < 0) say("report 只有 damage 有，只收 " + string.Join("、", Reports) + "，当没写"); else report = s;
                        break;
                    case "show_source":
                        if (kv.Value is bool) show = (bool)kv.Value; else say("show_source 要 true 或 false，当没写");
                        break;
                    default: say("没有 " + kv.Key + " 这一项，不看它"); break;
                }
            }
            StatFn of = f.Of(value, say);
            if (of == null) return null;
            return new StatLine(source + ":" + name, p.Stat, f.Seg, ways, side, report == "own" ? ModRow.Of(source, row, show) : null, of, source);
        }


        internal struct StateNeed
        {
            internal string Name, Var;
            internal int Is;

            internal bool Read(object v)
            {
                Name = v as string;
                if (Name != null) return Name != "";
                var a = v as object[];
                if (a == null || a.Length != 3) return false;
                Name = a[0] as string; Var = a[1] as string;
                int? n = ModRegistry.Whole(a[2]);
                Is = n ?? 0;
                return !string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(Var) && n != null;
            }


            internal readonly bool Met(ModBook book, string source, StateBag bag)
            {
                if (Name == null) return true;
                ModState s = bag != null ? bag.Find(ModStateDef.Key(source, Name)) : null;
                if (s == null || Var == null) return s != null;
                int? n = s.Get(Var);
                if (n == null) { ModStateDef d = book.StateOf(source, Name); n = d != null ? d.StartOf(Var) : null; }
                return n == Is;
            }
        }


        private sealed class Filter
        {
            internal Port Port;
            internal string Source, What;
            internal Seg Seg;
            internal HashSet<string> Items;
            internal StateNeed State;
            private Func<Dictionary<string, object>, Dictionary<string, object>> _ask;

            private StatVal None { get { return Seg == Seg.Mul ? StatVal.Same : 0; } }

            private bool Pass(in StatAsk q)
            {
                if (Items != null && !Holds(q)) return false;
                if (State.Name == null) return true;
                ModBook book = BookOf(q);
                ModStateDef d = book.StateOf(Source, State.Name);
                return State.Met(book, Source, d != null ? d.BagIn(q.B, BagOf(q), HeroBag(q), q.W != null ? q.W.No : 0) : null);
            }


            private bool Holds(in StatAsk q)
            {
                if (q.W != null) return Has(q.W);
                if (q.By == null) return false;
                HeldItem[] hands = q.By.Hands;
                if (!q.By.IsAlly || hands == null) return Has(q.By.Gun) || Has(q.By.Gun2);
                if (q.Hand >= 0 && q.Hand < hands.Length) return Has(hands[q.Hand]);
                foreach (HeldItem h in hands) if (Has(h)) return true;
                return false;
            }
            private bool Has(HeldItem h) { return h != null && h.Weapon != null && Has(h.Weapon); }
            private bool Has(WeaponSpec w) { return w.Id != null && Items.Contains(w.Id); }

            internal StatFn Of(object value, Action<string> say)
            {
                _ask = value as Func<Dictionary<string, object>, Dictionary<string, object>>;
                if (_ask != null) return Ask;
                StatVal v;
                if (!Fixed(value, say, out v)) return null;
                if (Items == null && State.Name == null) return (in StatAsk q) => v;
                return (in StatAsk q) => Pass(q) ? v : None;
            }

            private bool Fixed(object value, Action<string> say, out StatVal v)
            {
                v = None;
                int? n = ModRegistry.Whole(value);
                if (n != null) { v = Seg == Seg.Mul ? StatVal.Pct(ModRegistry.Keep(n.Value, 0, MostTimes, "值", say)) : ModRegistry.Keep(n.Value, -Port.Most, Port.Most, "值", say); return true; }
                var ints = value as int[];
                if (ints == null || ints.Length != 2 || Seg != Seg.Mul) { say("值要一个整数、[分子, 分母]（只有乘段收）或一个函数，不收"); return false; }
                v = new StatVal(ModRegistry.Keep(ints[0], 0, MostTimes, "分子", say), ModRegistry.Keep(ints[1], 1, MostTimes, "分母", say));
                return true;
            }


            private StatVal Ask(in StatAsk q)
            {
                if ((q.B != null && q.B.Guns.IsOff(this)) || !Pass(q)) return None;
                Dictionary<string, object> r;
                AuthorCalls.Enter();
                try { r = _ask(Facts(q)); }
                catch (Exception e)
                {
                    if (q.B != null) q.B.Guns.Failed(this, What, e);
                    else ModRegistry.Say(What, "出错，这一次不算：" + e.GetType().Name + " " + e.Message);
                    return None;
                }
                finally { AuthorCalls.Leave(); }
                return r != null ? Answer(r) : None;
            }

            private StatVal Answer(Dictionary<string, object> r)
            {
                int? value = null, pct = null, num = null, den = null;
                foreach (KeyValuePair<string, object> kv in r)
                {
                    int? n = ModRegistry.Whole(kv.Value);
                    if (n == null) { ModRegistry.Say(What, "返回的 " + kv.Key + " 不是整数，不收这一键"); continue; }
                    if (Seg != Seg.Mul && kv.Key == "value") value = n;
                    else if (Seg == Seg.Mul && kv.Key == "pct") pct = n;
                    else if (Seg == Seg.Mul && kv.Key == "num") num = n;
                    else if (Seg == Seg.Mul && kv.Key == "den") den = n;
                    else ModRegistry.Say(What, "返回的 " + kv.Key + " 不认识（" + SegNames[(int)Seg] + " 段只收 " + (Seg == Seg.Mul ? "pct，或 num 和 den" : "value") + "），不收这一键");
                }
                Action<string> say = why => ModRegistry.Say(What, "返回的" + why);
                if (value != null) return ModRegistry.Keep(value.Value, -Port.Most, Port.Most, " value", say);
                if (pct != null) return StatVal.Pct(ModRegistry.Keep(pct.Value, 0, MostTimes, " pct", say));
                if (num != null) return new StatVal(ModRegistry.Keep(num.Value, 0, MostTimes, " num", say), ModRegistry.Keep(den ?? 1, 1, MostTimes, " den", say));
                return None;
            }




            private Dictionary<string, object> Facts(in StatAsk q)
            {
                ModBook book = BookOf(q);
                var d = new Dictionary<string, object>(12);
                if (q.By != null) d["who"] = ModFacts.Person(book, Source, q.By);
                else if (q.Lo != null) d["who"] = new Dictionary<string, object>(4) { { "ours", true }, { "hero", true }, { "pain", q.Lo.Pain }, { "states", ModFacts.States(book, Source, q.Lo.States) } };
                else d["who"] = new Dictionary<string, object>(2) { { "ours", !q.Foe }, { "hero", !q.Foe } };
                if (q.Vs != null) d["vs"] = ModFacts.Person(book, Source, q.Vs);
                if (q.B != null) ModFacts.Room(d, q.B, Source);
                if (Port.Items && q.W != null && q.W.No != 0) d["gun"] = ModFacts.Gun(book, Source, HeroBag(q), GunRef.Of(q.W));
                foreach (string k in Port.Keys)
                    switch (k)
                    {
                        case "way": d[k] = Snake(q.Way.ToString()); break;
                        case "item": d[k] = q.W != null ? q.W.Id ?? "" : ""; break;
                        case "distance":

                            if (q.B == null || q.By == null || q.Vs == null || (q.Way != Ways.None && (q.Way & (Ways.Gun | Ways.HandShot | Ways.Shell)) == 0)) break;
                            d[k] = q.B.Grid.RangeCells(q.Stand, q.At);
                            Put(d["who"], q.Stand);
                            Put(d["vs"], q.At);
                            break;
                        case "shot": if (Seg != Seg.Late) d[k] = q.Shot; break;
                        case "pull": d[k] = q.Pull; break;
                        case "hand": d[k] = q.Hand; break;
                        case "mode": d[k] = q.Mode ?? ""; break;
                        case "loaded": d[k] = q.Loaded; break;
                        case "per": d[k] = q.Per; break;
                        case "act": d[k] = (q.Way == Ways.PaySkill || q.Way == Ways.PayMelee) && q.Act != ActionType.Move ? Snake(q.Act.ToString()) : ""; break;
                        case "now":
                        case "amount": d[k] = q.Now; break;
                        case "aim_layers": d[k] = q.Hit.Layers; break;
                        case "overflow": d[k] = q.Hit.Overflow; break;
                        case "rounds": d[k] = Snake(q.Hit.Rounds.ToString()); break;
                        case "pellets": d[k] = q.Hit.Pellets; break;
                        case "sneak": d[k] = q.Hit.Sneak || q.Hit.SneakTimes > 1; break;
                        case "crit_pct": d[k] = q.Hit.CritPct; break;
                        case "part_pct": d[k] = q.Hit.PartPct; break;
                        case "dodged": d[k] = q.Hit.Dodged; break;
                    }
                return d;
            }

            private static void Put(object person, Pos at)
            {
                var p = (Dictionary<string, object>)person;
                p["x"] = at.X;
                p["y"] = at.Y;
            }

            private static ModBook BookOf(in StatAsk q) { return q.B != null ? q.B.Guns.Mods : ModRegistry.Now; }
            private static StateBag HeroBag(in StatAsk q) { return q.Lo != null ? q.Lo.States : q.B != null ? q.B.Hero.States : null; }
            private static StateBag BagOf(in StatAsk q) { return q.By != null ? q.By.States : q.Lo != null ? q.Lo.States : null; }
        }
    }


    internal static class ModFacts
    {

        internal static Dictionary<string, object> Room(Dictionary<string, object> d, Battle b, string source)
        {
            d["round"] = b.Round;
            d["room"] = States(b.Guns.Mods, source, b.States);
            return Ponder(d, b, source);
        }


        internal static void Fire(Dictionary<string, object> ctx, Battle b, FireModeDef d, int gun)
        {
            if (gun != 0) Mark((Dictionary<string, object>)ctx["gun"], b.Guns.Mods, d.Source, b.Hero.States, gun);
            Ponder(ctx, b, d.Source);
        }

        internal static Dictionary<string, object> Ponder(Dictionary<string, object> d, Battle b, string source)
        {
            d["ponder"] = b.Guns.Ponder;
            return d;
        }


        internal static Dictionary<string, object> Person(ModBook book, string source, Unit u, bool live = true)
        {
            var d = new Dictionary<string, object>(12)
            {
                { "id", u.Id }, { "ours", u.IsAlly }, { "hero", u.Id == Battle.HeroId }, { "kind", AllyRules.KindFor(source, u) }, { "x", u.Pos.X }, { "y", u.Pos.Y }, { "max_hp", u.MaxHp }, { "down", u.Down },
                { "states", States(book, source, u.States) },
            };
            if (live) { d["hp"] = u.Hp; d["pain"] = u.Pain; }
            PinnedState pin = u.State<PinnedState>();
            if (pin != null && Trials.Open(Trials.Keys, "held_by", source)) d["held_by"] = pin.By.ToArray();
            if (pin != null && Trials.Open(Trials.Keys, "held", source)) d["held"] = pin.Left;
            if (live && Trials.Open(Trials.Keys, "bleeding", source)) d["bleeding"] = BleedState.Now(u.States) ? 1 : 0;
            if (Trials.Open(Trials.Keys, "hostile", source)) d["hostile"] = !u.IsAlly && u.Mood == Mood.Hostile ? 1 : 0;
            if (Trials.Open(Trials.Keys, "has_gun", source)) d["has_gun"] = HasGun(u) ? 1 : 0;
            if (live && u.IsAlly && u.Kit != null && Trials.Open(Trials.Keys, "armor_dur", source)) d["armor_dur"] = Array.ConvertAll(u.Kit.Pieces, p => p.Dur);
            return d;
        }


        internal static IEnumerable<WeaponSpec> Held(Unit u)
        {
            foreach (HeldItem h in u.IsAlly ? u.Hands ?? new HeldItem[0] : new[] { u.Gun, u.Gun2 }) if (h != null && h.Weapon != null) yield return h.Weapon;
        }

        internal static bool HasGun(Unit u) { return u.IsAlly ? Held(u).Any(w => w.IsGun) : Battle.HoldsGun(u); }


        internal static Dictionary<string, object> Leaving(ModBook book, string source, Unit u)
        {
            Dictionary<string, object> d = Person(book, source, u);
            d["hp"] = Math.Max(0, u.Hp);
            return d;
        }


        internal static Dictionary<string, object> Hero(string source, Battle b, bool live = true)
        {
            Dictionary<string, object> d = Person(b.Guns.Mods, source, b.Hero, live);
            var guns = new List<Dictionary<string, object>>(2);
            for (int i = 0; i < b.Hero.Hands.Length; i++)
            {
                HeldItem h = b.Hero.Hands[i];
                if (h == null || h.Weapon == null || h.Weapon.No == 0) continue;
                Dictionary<string, object> g = Gun(b.Guns.Mods, source, b.Hero.States, GunRef.Of(h.Weapon));
                g["hand"] = i; g["loaded"] = h.Loaded; g["mode"] = b.ModeOf(h.Weapon).Id;
                guns.Add(g);
            }
            d["guns"] = guns.ToArray();
            d["masked"] = b.Masked;
            if (Trials.Open(Trials.Keys, "spare_cells", source)) d["spare_cells"] = Spare(b);
            return d;
        }


        internal static Dictionary<string, object> Gun(ModBook book, string source, StateBag hero, GunRef gun)
        {
            var d = new Dictionary<string, object>(6) { { "id", gun.Id ?? "" } };
            Mark(d, book, source, hero, gun.No);
            return d;
        }


        internal static void Mark(Dictionary<string, object> d, ModBook book, string source, StateBag hero, int no)
        {
            StateBag on = GunStatesState.Of(hero, no);
            d["no"] = no;
            d["states"] = on != null ? States(book, source, on) : new Dictionary<string, object>();
        }

        internal static int Spare(Battle b) { return b.Hero.Cells != null ? b.Hero.Cells.Count : 0; }


        internal static Dictionary<string, object> States(ModBook book, string source, StateBag bag)
        {
            var r = new Dictionary<string, object>();
            for (int i = 0; i < bag.Count; i++)
            {
                ModStateDef d = book.DefOf(bag[i]);
                if (d != null && d.Source == source) r[d.Name] = ModState.Read(bag, d);
            }
            return r;
        }
    }
}
