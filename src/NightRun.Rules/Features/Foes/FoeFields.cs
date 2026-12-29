using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    public sealed class FoeField
    {
        public string Name, Zh, En;
        public bool Must;
        internal Action<FoeDraft, object> Read;
    }


    internal sealed class FoeDraft
    {
        public readonly AuthorFoe Foe = new AuthorFoe();
        public readonly List<string> Bad = new List<string>(), Notes = new List<string>();
        public Func<string, bool> ItemExists;
        public GunBook Guns;

        public object Deck, GunDeck;

        public WeaponSpec GunSpec;

        public void Drop(string field, string why) { Notes.Add(field + "：" + why + "。这一栏不算，照抄的那种人的来"); }
        public bool Known(string id) { return !string.IsNullOrEmpty(id) && (ItemExists == null || ItemExists(id)); }
    }





    public static class FoeFields
    {
        private const int MostHp = 100000, MostMove = 20, MostDamage = 1000;

        public static readonly FoeField[] All =
        {
            Must("source", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v) => { }),
            Must("like", "照哪一种现成的敌人抄，没写的栏全跟它", "Which existing enemy to copy; every field you leave out follows it", (d, v) =>
            {
                MapFoe f = MapFoes.Named(v as string);
                if (f == null || !f.Copy) d.Bad.Add("like：只收 " + string.Join("、", MapFoes.CopyNames()) + "，给的是 " + SiteFields.Show(v)); else d.Foe.Like = f;
            }),
            Opt("name", "名字，字表键；不写用照抄的那种人的", "Name, a localization key; defaults to the copied enemy's", (d, v) => Text(d, "name", v, s => d.Foe.NameKey = s)),
            Opt("desc", "指着他时名字下面那一行，字表键；不写没有", "The line under the name when you point at him, a localization key; none if left out", (d, v) => Text(d, "desc", v, s => d.Foe.DescKey = s)),
            Opt("picture", "战场上的图，写成 \"模组 id:图名\"，放在你模组的 Textures/Items 里；不写照抄的那种人的样子", "Battle picture as \"mod_id:picture\", from Textures/Items in your mod; looks like the copied enemy if left out", (d, v) => Text(d, "picture", v, s => d.Foe.Picture = s)),
            Num("hp", "普通难度的生命，1 到 100000", "HP on normal, 1 to 100000", 1, MostHp, (f, n) => f.Hp = n),
            Num("hp_expert", "专家难度的生命；不写照 hp", "HP on expert; defaults to hp", 1, MostHp, (f, n) => f.HpExpert = n),
            Num("hp_master", "大师难度的生命；不写照专家", "HP on master; defaults to the expert value", 1, MostHp, (f, n) => f.HpMaster = n),
            Num("move", "一回合走几格，0 到 20", "Cells he moves in a turn, 0 to 20", 0, MostMove, (f, n) => f.Move = n),
            Num("damage", "近战一下打多少，0 到 1000；拿枪的打空子弹以后用枪托，伤害是长夜定的，不看这一栏", "Melee damage, 0 to 1000; gunmen out of ammo use the rifle butt with The Long Night's own damage instead", 0, MostDamage, (f, n) => f.Damage = n),
            Num("hit", "近战命中，百分数", "Melee hit chance, in percent", 0, 100, (f, n) => f.Hit = n),
            Num("bleed", "近战打中流血的几率，百分数", "Chance that a melee hit causes bleeding, in percent", 0, 100, (f, n) => f.Bleed = n),
            Opt("attack", "近战算哪一类：unarmed 空手、blunt 钝器（这两种把你打昏）、blade 利器、heavy_blade 重利器（这两种把你打得流血）", "Kind of melee attack: unarmed, blunt (these knock you out), blade, heavy_blade (these make you bleed)", (d, v) =>
                Pick(d, "attack", v, x => d.Foe.Attack = x, new[] { "unarmed", "blunt", "blade", "heavy_blade" }, new[] { WeaponClass.Unarmed, WeaponClass.Blunt, WeaponClass.Blade, WeaponClass.HeavyBlade })),
            Opt("weapon", "手里近战武器的物品 id，画在手上、写进说明框；交了自己的图就不画", "Item id of the melee weapon in his hand, drawn and shown in the tooltip; not drawn when you supply a picture", (d, v) =>
                Text(d, "weapon", v, s => { if (d.Known(s)) d.Foe.Weapon = s; else d.Drop("weapon", "没有 " + s + " 这件东西"); })),
            Opt("gun", "手里枪的物品 id：原版的枪，或用 register_gun 登过、写了 pool_base 的；吃电池的不行", "Item id of his gun: a vanilla gun, or one registered with register_gun and a pool_base; battery-powered guns are refused", (d, v) => Text(d, "gun", v, s => d.Foe.Gun = s)),
            Opt("gun_mods", "枪上装的配件，物品 id 一串；装不上的那一件不算", "Attachments on the gun, a list of item ids; ones that do not fit are skipped", (d, v) => Texts(d, "gun_mods", v, x => d.Foe.GunMods = x)),
            Opt("armor", "穿哪块护甲板：light、standard、special、heavy、old", "Armor plate: light, standard, special, heavy or old", (d, v) =>
                Pick(d, "armor", v, x => d.Foe.Armor = x, new[] { "light", "standard", "special", "heavy", "old" }, new[] { ArmorDefs.PlateLight, ArmorDefs.PlateStandard, ArmorDefs.PlateSpecial, ArmorDefs.PlateHeavy, ArmorDefs.PlateOld })),
            Opt("identity", "target 正当目标、bystander 无关的人、faction 派系的人；声望照它算", "target (fair game), bystander or faction; reputation follows it", (d, v) =>
                Pick(d, "identity", v, x => d.Foe.Identity = x, new[] { "target", "bystander", "faction" }, new[] { Identity.Target, Identity.Bystander, Identity.Faction })),
            Opt("faction", "identity 写 faction 时算哪一派：lower、upper、security、black_market、revolution", "Which faction, when identity is faction: lower, upper, security, black_market, revolution", (d, v) =>
                Pick(d, "faction", v, x => d.Foe.Faction = x, SiteFields.FactionIds, SiteFields.FactionIds)),
            Flag("rep", "写 false：打伤、打死他都不动声望；写 true：照 identity 算", "false: hurting or killing him never changes reputation; true: follows identity", (f, b) => f.Rep = b),
            Opt("attitude", "看见你以后：hostile 直接动手、territorial 先喝问；neutral 不敌对（试用）：不找你，对他动手，这间房里 neutral 的一起翻脸", "What he does on seeing you: hostile attacks, territorial challenges first; neutral (trial) leaves you alone, and attacking one turns every neutral enemy in the room hostile", (d, v) =>
                Pick(d, "attitude", v, x => d.Foe.Attitude = x, new[] { "hostile", "territorial", "neutral" }, new[] { Attitude.Hostile, Attitude.Territorial, Attitude.Neutral })),
            Flag("awake", "写 true：你一进门他就冲你来；写 false：开局没发现你", "true: he comes for you as soon as you enter; false: he starts unaware", (f, b) => f.Awake = b),
            Flag("feels_pain", "写 false：不会疼", "false: he feels no pain", (f, b) => f.FeelsPain = b),
            Flag("firm", "写 true：不投降，不因为受伤、落单逃跑", "true: never surrenders, never flees from wounds or being alone", (f, b) => f.Firm = b),
            Flag("mute", "写 true：发现你、受伤都不出声叫同伙", "true: never calls out to others", (f, b) => f.Mute = b),
            Opt("pack", "试用。哪一窝，随便起个名：同一窝的一只翻脸，整窝翻脸", "Trial. Name of the pack he belongs to, any text: when one turns hostile, the whole pack does", (d, v) => Text(d, "pack", v, s => d.Foe.Pack = s)),
            Num("guard", "试用。守着一圈，0 到 20 格，地上描出来：你和友方不进圈、不在这间房里动手，就不理你；没打跑它们，这间不算清场", "Trial. Watches over a circle this many cells in radius, 0 to 20, outlined on the floor: leaves you alone until you or an ally steps inside or attacks anyone in the room; the room is not cleared until they are dealt with", 0, 20, (f, n) => f.Guard = n),
            Num("rout_pct", "试用。这一窝倒下百分之几，剩下的就往门口跑，算打通；1 到 100，要写 pack 或 guard", "Trial. Percent of the pack that must fall before the rest run for the door and the room counts as cleared; 1 to 100, requires pack or guard", 1, 100, (f, n) => f.RoutPct = n),
            Opt("head", "试用。没翻脸时头上的记号，写法同 picture；只有 neutral 和写了 guard 的会用", "Trial. Mark over his head until he turns hostile, written like picture; only for neutral enemies and ones with guard", (d, v) => Text(d, "head", v, s => d.Foe.Head = s)),
            Opt("carries", "试用。揣着什么：一件东西的物品 id，倒下、投降就掉在地上，离开房间时进缴获；写一个数是钱，掉的时候叫时机 dropped，给不给由你的函数定；跑出门就没了", "Trial. What he carries: an item id, dropped when he goes down or surrenders and added to Spoils when you leave the room; or a number for money, which calls the dropped moment so your function decides what to give. Gone if he gets out of the door", ReadCarries),
            Flag("runs_when_alerted", "试用。写 true：一翻脸就往门口跑，不打人，不去按报警器", "Trial. true: runs for the door as soon as he turns hostile, without fighting or going for the alarm", (f, b) => f.RunsWhenAlerted = b),
            Opt("drops", "倒下后身上搜出什么：物品 id → 百分之几", "What is found on him afterwards: item id to percent chance", ReadDrops),
            Opt("deck", "近战用的意图卡：一种敌人的名字（照他那样打），或一张表（卡名 → 几张）", "Melee intent cards: an enemy name (fights like him), or a table (card name to count)", (d, v) => d.Deck = v),
            Opt("gun_deck", "拿着枪、还有子弹时用的意图卡，写法一样；写成一张表的要同时写 gun", "Intent cards while he has a gun and ammo, same format; a table also requires gun", (d, v) => d.GunDeck = v),
        };

        private static FoeField Must(string name, string zh, string en, Action<FoeDraft, object> read) { return new FoeField { Name = name, Zh = zh, En = en, Must = true, Read = read }; }
        private static FoeField Opt(string name, string zh, string en, Action<FoeDraft, object> read) { return new FoeField { Name = name, Zh = zh, En = en, Read = read }; }
        private static FoeField Num(string name, string zh, string en, int min, int max, Action<AuthorFoe, int> put) { return Opt(name, zh, en, (d, v) => { int n; if (Int(d, name, v, min, max, out n)) put(d.Foe, n); }); }
        private static FoeField Flag(string name, string zh, string en, Action<AuthorFoe, bool> put) { return Opt(name, zh, en, (d, v) => { if (v is bool) put(d.Foe, (bool)v); else d.Drop(name, "要 true 或 false，给的是 " + SiteFields.Show(v)); }); }


        public static Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>();
            foreach (FoeField f in All) d[f.Name] = (f.Must ? "（必填）" : "") + f.Zh + " | " + (f.Must ? "(required) " : "") + f.En;
            foreach (MapFoe f in MapFoes.Own) if (f.Open) d["like:" + f.Name] = f.Zh + (f.Copy ? "" : "，不能照着抄") + " | " + f.En + (f.Copy ? "" : ", cannot be copied");
            foreach (FoeCard c in FoeCards.All)
            {
                var sb = new StringBuilder(c.Zh);
                var en = new StringBuilder(c.En);
                if (c.MoveBy != null) { sb.Append("；走 ").Append(Signed(c.MoveBy.Value)); en.Append("; move ").Append(Signed(c.MoveBy.Value)); }
                if (c.DamageBy != null) { sb.Append("；伤害 ").Append(Signed(c.DamageBy.Value)); en.Append("; damage ").Append(Signed(c.DamageBy.Value)); }
                d[(c.For == FoeCard.Use.Melee ? "card:" : c.For == FoeCard.Use.Gun ? "gun_card:" : "shotgun_card:") + c.Name] = sb + " | " + en;
            }
            foreach (FoeCard c in FoeCards.Others) d["other_card:" + c.Name] = c.Zh + " | " + c.En;
            return d;
        }

        private static string Signed(int n) { return n >= 0 ? "+" + n : n.ToString(); }




        internal static AuthorFoe Read(string id, Dictionary<string, object> row, Func<string, bool> itemExists, RulesConfig c, List<string> bad, List<string> notes)
        {
            var d = new FoeDraft { ItemExists = itemExists, Guns = GunBook.For(c) };
            AuthorFoe f = d.Foe;
            f.Id = id;
            foreach (string k in row.Keys) if (Array.Find(All, x => x.Name == k) == null) d.Notes.Add(k + "：没有这一栏，不管它");
            foreach (FoeField x in All)
            {
                object v;
                if (row.TryGetValue(x.Name, out v) && v != null) x.Read(d, v);
                else if (x.Must) d.Bad.Add(x.Name + "：必填，没写");
            }
            object src;
            f.Source = row.TryGetValue("source", out src) ? src as string : null;
            if (d.Bad.Count == 0) Finish(d);
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            if (d.Bad.Count > 0) return null;
            f.Bind(ModFoes.CharFor(id));
            var sb = new StringBuilder();
            SiteFields.Print(sb, row);
            if (d.GunSpec != null) sb.Append('\n').Append(d.GunSpec.Id).Append(' ').Append(GunScores.Of(d.GunSpec, d.Guns.Table, c)).Append(' ').Append(d.GunSpec.Magazine).Append(' ').Append(d.GunSpec.Caliber);
            if (f.Deck != null && f.Deck.Own != null) foreach (CardDef x in f.Deck.Own.Cards) { ModCard m = ModCards.Of(x.Kind); if (m != null) sb.Append('\n').Append(m.Print); }
            f.Print = sb.ToString();
            return f;
        }

        private static void ReadCarries(FoeDraft d, object v)
        {
            int? n = ModRegistry.Whole(v);
            if (n > 0) d.Foe.CarriesMoney = n.Value;
            else if (d.Known(v as string)) d.Foe.CarriesItem = (string)v;
            else d.Drop("carries", "要一件东西的物品 id，或大于 0 的整数，给的是 " + SiteFields.Show(v));
        }


        private static void Finish(FoeDraft d)
        {
            AuthorFoe f = d.Foe;
            bool pest = f.Like.Def.Pest;
            if (f.Identity == Identity.Faction && f.Faction == null && f.Like.Faction == null) { d.Drop("identity", "写了 faction 就要在 faction 里写哪一派"); f.Identity = null; }
            if (f.Faction != null && f.Identity == null && f.Like.Faction != null) f.Identity = Identity.Faction;
            if (f.Faction != null && f.Identity != Identity.Faction) { d.Drop("faction", "identity 不是 faction"); f.Faction = null; }
            if (pest)
            {
                if (f.Gun != null) { d.Drop("gun", "照老鼠抄的不能拿枪"); f.Gun = null; }
                if (f.Identity != null || f.Attitude != null || f.Awake != null) { d.Notes.Add("identity、attitude、awake：照老鼠抄的是害虫，不分身份、不喝问，写了没用"); f.Identity = null; f.Attitude = null; f.Awake = null; }
            }
            if (f.RoutPct != null && f.Pack == null && f.Guard == null) { d.Drop("rout_pct", "没写 pack，也没写 guard"); f.RoutPct = null; }
            if (f.Gun != null) ReadGun(d);
            else if (f.GunMods != null) { d.Drop("gun_mods", "没写 gun"); f.GunMods = null; }
            f.Deck = ReadDeck(d, d.Deck, "deck", 0);
            f.GunDeck = ReadDeck(d, d.GunDeck, "gun_deck", 1);
        }

        private static void ReadGun(FoeDraft d)
        {
            AuthorFoe f = d.Foe;
            if (f.GunMods != null)
            {
                var fits = new List<string>();
                foreach (string m in f.GunMods) if (GunMods.Find(m) != null) fits.Add(m); else d.Notes.Add("gun_mods：长夜不认得配件 " + m + "，这一件不算");
                f.GunMods = fits.ToArray();
            }
            WeaponSpec w = d.Guns.Spec(f.Gun, f.GunMods);
            string why = w == null ? "长夜不知道这把枪的底子；原版的枪可以，别的要先用 register_gun 登记、写 pool_base"
                : w.EatsCells ? "吃电池，敌人没有电池"
                : w.Grenade ? "榴弹发射器还不能给敌人"
                : GunScores.Of(w, d.Guns.Table, d.Guns.Cfg) <= 0 ? "这把枪打不出去" : null;
            if (why == null) { d.GunSpec = w; return; }
            d.Drop("gun", f.Gun + " " + why);
            f.Gun = null;
            f.GunMods = null;
        }

        private static void ReadDrops(FoeDraft d, object v)
        {
            var rows = v as IDictionary;
            if (rows == null) { d.Drop("drops", "要一张表（物品 id → 百分之几），给的是 " + SiteFields.Show(v)); return; }
            var list = new List<FoeDrop>();
            foreach (DictionaryEntry e in rows)
            {
                string id = e.Key as string;
                int n;
                if (!d.Known(id)) { d.Notes.Add("drops：没有 " + SiteFields.Show(e.Key) + " 这样东西，划掉"); continue; }
                if (Int(d, "drops." + id, e.Value, 1, 100, out n)) list.Add(new FoeDrop { ItemId = id, Pct = n });
            }
            list.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            d.Foe.Drops = list.ToArray();
        }


        private static FoeDeck ReadDeck(FoeDraft d, object v, string field, int gun)
        {
            if (v == null) return null;
            var s = v as string;
            if (s != null)
            {
                MapFoe like = MapFoes.Named(s);
                if (like == null) { d.Drop(field, "没有叫 " + s + " 的敌人；能写的是 " + string.Join("、", MapFoes.Names())); return null; }
                if (gun == 1 && like.Def.Pest) { d.Drop(field, s + " 不拿枪"); return null; }
                return new FoeDeck { Like = like.Def };
            }
            var rows = v as Dictionary<string, object>;
            if (rows == null) { d.Drop(field, "要一种敌人的名字，或一张表（卡名 → 几张），给的是 " + SiteFields.Show(v)); return null; }
            if (gun == 1 && d.GunSpec == null) { d.Drop(field, "自己配的要同时写一把能用的 gun"); return null; }
            FoeCard.Use use = gun == 0 ? FoeCard.Use.Melee : d.GunSpec.Shotgun ? FoeCard.Use.Shotgun : FoeCard.Use.Gun;
            var deck = new FoeDeck();
            var cards = new List<CardDef>();
            int sum = 0;
            foreach (KeyValuePair<string, object> kv in rows)
            {
                string at = field + "." + kv.Key;
                FoeCard f = FoeCards.Of(kv.Key, use);
                if (f == null && gun == 0 && kv.Key.IndexOf('.') >= 0) { d.Notes.Add(at + "：没有收下这张卡，丢掉这一张"); continue; }
                if (f == null)
                {
                    bool other = Array.Exists(FoeCards.All, x => x.Name == kv.Key);
                    d.Drop(field, gun == 1 && ModCards.ById(kv.Key) != null ? kv.Key + " 是登记的新卡，只能写在 deck 里" : other ? kv.Key + (use == FoeCard.Use.Melee ? " 是开枪的卡，写在 gun_deck 里" : use == FoeCard.Use.Gun ? " 不是这把枪能用的卡" : " 不是拿霰弹枪能用的卡") : "没有叫 " + kv.Key + " 的卡");
                    return null;
                }
                int count = 1, move = 0, damage = 0, hit = 0;
                var row = kv.Value as Dictionary<string, object>;
                if (row == null) { if (!Int(d, at, kv.Value, 1, FoeCards.MostOfOne, out count)) return null; }
                else
                    foreach (KeyValuePair<string, object> x in row)
                        switch (x.Key)
                        {
                            case "count": if (!Int(d, at + ".count", x.Value, 1, FoeCards.MostOfOne, out count)) count = 1; break;
                            case "move_add": if (f.MoveBy == null) d.Notes.Add(at + ".move_add：这张卡不走路，不看它"); else Int(d, at + ".move_add", x.Value, -MostMove, MostMove, out move); break;
                            case "damage_add": if (f.DamageBy == null) d.Notes.Add(at + ".damage_add：这张卡没有近战伤害，不看它"); else Int(d, at + ".damage_add", x.Value, -MostDamage, MostDamage, out damage); break;
                            case "hit_add": if (!f.Basis.IsGun) d.Notes.Add(at + ".hit_add：只有开枪的卡认，不看它"); else Int(d, at + ".hit_add", x.Value, -100, 100, out hit); break;
                            case "name": Text(d, at + ".name", x.Value, t => deck.Names[f.Kind] = t); break;
                            default: d.Notes.Add(at + "." + x.Key + "：没有这一项，不管它"); break;
                        }
                sum += count;
                cards.Add(FoeCards.Card(f, count, move, damage, hit));
            }
            if (sum == 0 || sum > FoeCards.MostCards) { d.Drop(field, "一副要 1 到 " + FoeCards.MostCards + " 张，现在是 " + sum); return null; }
            cards.Sort((a, b) => a.Kind.CompareTo(b.Kind));
            deck.Own = FoeCards.Deck((DeckKind)(FoeCards.FirstDeck + (ModFoes.CharFor(d.Foe.Id) - ModFoes.FirstChar) * 2 + gun), use, cards);
            return deck;
        }



        private static void Text(FoeDraft d, string field, object v, Action<string> put)
        {
            var s = v as string;
            if (s == null || s.Trim().Length == 0) d.Drop(field, "要一个不空的字符串，给的是 " + SiteFields.Show(v)); else put(s);
        }

        private static void Texts(FoeDraft d, string field, object v, Action<string[]> put)
        {
            var all = v is string || v is IDictionary ? null : v as IEnumerable;
            var list = new List<string>();
            if (all != null) foreach (object o in all) { if (!(o is string)) { all = null; break; } list.Add((string)o); }
            if (all == null) d.Drop(field, "要一串字符串，给的是 " + SiteFields.Show(v)); else put(list.ToArray());
        }

        private static bool Int(FoeDraft d, string field, object v, int min, int max, out int n)
        {
            n = 0;
            if (!(v is int) && !(v is long)) { d.Drop(field, "要整数，给的是 " + SiteFields.Show(v)); return false; }
            long x = v is int ? (int)v : (long)v;
            if (x < min || x > max) { d.Drop(field, "要 " + min + " 到 " + max + "，给的是 " + x); return false; }
            n = (int)x;
            return true;
        }

        private static void Pick<T>(FoeDraft d, string field, object v, Action<T> put, string[] names, T[] values)
        {
            int i = v is string ? Array.IndexOf(names, (string)v) : -1;
            if (i < 0) d.Drop(field, "只收 " + string.Join("、", names) + "，给的是 " + SiteFields.Show(v)); else put(values[i]);
        }
    }
}
