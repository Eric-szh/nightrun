using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum Stat
    {

        Hit,

        Dodge,

        Ap, Stamina,

        Cells,

        Kick,

        MaxHp, MaxStamina,

        Damage,

        Taken,

        PainPct,

        Shots,

        Crit,

        Again,

        Wear,

        Boxes,

        AlertGain,

        StaminaGain
    }


    public enum Seg { Add, Mul, Late }





    public enum Side { Both, You, Foe, Ally, Ours, All }


    [Flags]
    public enum Ways : long
    {

        None = 0,
        Gun = 1,

        Melee = 2,

        Zap = 4,

        HandShot = 8,



        MyWalk = 16,

        MyCharge = 32,

        CardWalk = 64,

        FoeWalk = 128,


        PayShot = 1 << 8,

        PayMelee = 1 << 9,
        PaySkill = 1 << 10,
        PayReload = 1 << 11,
        PayAim = 1 << 12,

        PayEquip = 1 << 13,
        PayDrug = 1 << 14,
        PayFood = 1 << 15,

        PayMedic = 1 << 16,

        PayLeave = 1 << 17,

        PayBreak = 1 << 18,



        SecondBlade = 1 << 19,

        Thorn = 1 << 20,

        Shell = 1 << 21,


        AlertNear = 1 << 22,

        AlertPry = 1 << 23,

        AlertMiss = 1 << 24,

        AlertLure = 1 << 25,
        AlertSmoke = 1 << 26,
        AlertMissing = 1 << 27,
        AlertClock = 1 << 28,

        AlertMod = 1 << 29,


        RegainRoom = 1 << 30,
        RegainBreathe = 1L << 31,



        MyStep = 1L << 32
    }


    public readonly struct StatVal
    {
        public readonly int Num, Den;
        public StatVal(int num, int den) { Num = num; Den = den; }
        public static implicit operator StatVal(int v) { return new StatVal(v, 1); }

        public static StatVal Pct(int pct) { return new StatVal(pct, 100); }
        public static readonly StatVal Same = new StatVal(1, 1);
    }


    public struct PctList
    {
        private int _a, _b, _c, _d;
        private List<int> _more;
        public int Count { get; private set; }

        public readonly int this[int i]
        {
            get { return i == 0 ? _a : i == 1 ? _b : i == 2 ? _c : i == 3 ? _d : _more[i - 4]; }
        }

        public void Add(int pct)
        {
            switch (Count)
            {
                case 0: _a = pct; break;
                case 1: _b = pct; break;
                case 2: _c = pct; break;
                case 3: _d = pct; break;
                default: if (_more == null) _more = new List<int>(); _more.Add(pct); break;
            }
            Count++;
        }


        public readonly int Each(int v)
        {
            for (int i = 0; i < Count; i++) v = Guards.Most((long)v * this[i] / 100, "百分数连乘封顶");
            return v;
        }
    }


    public struct HitFacts
    {

        public int Layers, Overflow;
        public AmmoKind Rounds;

        public int Pellets;

        public int SneakTimes;

        public bool Sneak;

        public int CritPct, PartPct;

        public int ActPct;

        public bool Dodged;

        public bool ArmSpared;

        public static HitFacts Plain { get { return new HitFacts { SneakTimes = 1, CritPct = 100, PartPct = 100, ActPct = 100 }; } }
    }


    public struct StatAsk
    {
        public Battle B;

        public RulesConfig Cfg;

        public Unit By;

        public Unit Vs;
        public Ways Way;

        public WeaponSpec W;

        public int Hand;

        public Pos Stand, At;

        public int Shot, Pull;

        public int Caffeine;

        public int Extra;

        public ActionType Act;

        public CardDef Card;

        public int Now;

        public Loadout Lo;

        public string Mode;
        public int Loaded, Per;

        public bool Foe;

        public HitFacts Hit;


        public readonly Intake Intake { get { return By != null ? By.Intake : Lo != null ? Lo.Intake : null; } }
        public readonly UtilityFx Util { get { return By != null ? UtilityDefs.Fx(By.Passives) : Lo != null ? UtilityDefs.Fx(Lo.Passives) : new UtilityFx(); } }

        public StatAsk(Battle b, Ways way, Unit by, Unit vs)
        {
            B = b; Cfg = b.Cfg; By = by; Vs = vs; Way = way;
            W = null; Hand = -1; Stand = At = default(Pos); Shot = Pull = Caffeine = Extra = Now = 0;
            Mode = null; Loaded = Per = 0; Act = default(ActionType); Card = null; Lo = null; Foe = false; Hit = default(HitFacts);
        }


        public StatAsk(Battle b, RulesConfig c, Loadout lo) : this() { B = b; Cfg = c; Lo = lo; Hand = -1; }
    }

    public delegate StatVal StatFn(in StatAsk q);
    public delegate string StatRowFn(in StatAsk q);


    public sealed class StatLine
    {
        public readonly string Id;
        public readonly Stat Stat;
        public readonly Seg Seg;
        public readonly Ways Ways;
        public readonly Side Side;

        public readonly string Row;

        public readonly string Source;

        public readonly StatFn Of;

        public readonly StatRowFn RowFor;

        public StatLine(string id, Stat stat, Seg seg, Ways ways, Side side, string row, StatFn of, string source = StatLines.OwnSource, StatRowFn rowFor = null)
        {
            Id = id; Stat = stat; Seg = seg; Ways = ways; Side = side; Row = row; Of = of; Source = source; RowFor = rowFor;
        }
    }


    public struct StatRow
    {
        public string Id, Row, Source;
        public int Value;
    }






    public sealed class StatLines
    {
        public const string OwnSource = "nightrun";

        public const string OwnArmorRow = "nightrun.battle.hit_own_armor", TheirArmorRow = "nightrun.battle.hit_their_armor";


        private static readonly int Stats = Enum.GetValues(typeof(Stat)).Length;
        private static readonly int Segs = Enum.GetValues(typeof(Seg)).Length;
        private static readonly int WayCount = Enum.GetValues(typeof(Ways)).Length;
        private static readonly StatLine[] None = new StatLine[0];

        private const Ways Swings = Ways.Melee | Ways.Zap | Ways.HandShot, Any = Ways.Gun | Swings;

        public static readonly StatLines Own = new StatLines(

            Hit("pain", Any, Side.All, "pain", (in StatAsk q) => -q.B.PainHitPenalty(q.By)),
            Hit("caffeine", Any, Side.You, "caffeine", (in StatAsk q) => -q.Caffeine),
            Hit("ash", Any, Side.Ours, "ash", (in StatAsk q) => -q.B.AshPenalty(q.By)),
            Hit("needs", Any, Side.You, "needs", (in StatAsk q) => -q.B.NeedsHitPenalty(q.By)),
            Hit("daze", Any, Side.Ours, "daze", (in StatAsk q) => -q.B.DazeHitPenalty(q.By)),

            Hit("dazzle.on", Any, Side.Ours, "dazzle", (in StatAsk q) => q.Vs != null && !q.Vs.IsAlly && DazzledState.Now(q.Vs) ? q.Cfg.DazzleYourHitBonus : 0),
            Hit("dazzle.off", Ways.Gun | Ways.Melee, Side.Foe, "dazzle", (in StatAsk q) => DazzledState.Now(q.By) ? -q.Cfg.DazzleHitPenalty : 0),
            Hit("fear", Ways.Gun | Ways.Melee, Side.Foe, "nightrun.battle.et_fear", (in StatAsk q) => -q.B.FearPenalty(q.By)),

            Hit("luck.you", Any, Side.You, "luck", (in StatAsk q) => q.B.LuckHitOf(q.By)),
            Hit("luck.them", Ways.Gun | Ways.Melee, Side.Foe, "luck.them", (in StatAsk q) => q.Vs != null && q.Vs.IsAlly ? -q.B.LuckHitOf(q.Vs) : 0),
            Hit("smoke", Ways.Gun | Ways.Zap | Ways.HandShot, Side.Ours, "smoke", (in StatAsk q) => q.B.SmokeHitOf(q.By)),
            Hit("hand.gun", Ways.Gun, Side.You, "hand", (in StatAsk q) => HandUse.GunHit(q.B, q.By, q.Vs)),
            Hit("hand.melee", Ways.Melee, Side.You, "hand", (in StatAsk q) => q.By.UtilityHand != null ? q.By.UtilityHand.Hit : 0),
            Hit("blade", Ways.Melee, Side.Ours, "blade", (in StatAsk q) => q.W == null ? 0
                : q.W.MeleeHitMod + (q.W.DrawFirstHit > 0 && q.By.QuickDrawRound == q.B.Round ? q.W.DrawFirstHit : 0)),
            Hit("aim.melee", Ways.Melee, Side.You, "aim", (in StatAsk q) => q.B.MeleeAimHit(q.By, q.Hand)),
            Hit("part", Ways.Gun, Side.You, "part", (in StatAsk q) => q.W == null || q.Vs == null ? 0 : -BodyParts.Aimed(q.B, q.By, q.W, q.Vs).HitCost(q.Cfg)),
            Hit("mag", Ways.Gun, Side.All, "mag", (in StatAsk q) => -q.B.SpareMagPenalty(q.By, q.W)),
            Hit("kick", Ways.Gun, Side.All, "kick", (in StatAsk q) => q.W == null ? 0 : -q.B.RecoilHit(q.By, q.W, q.Shot, q.Pull)),
            Hit("act", Ways.Gun | Ways.Melee, Side.All, null, (in StatAsk q) => q.Extra),
            Hit("wound", Ways.Gun | Ways.Melee, Side.Foe, "wound", (in StatAsk q) => -BodyParts.HitLoss(q.Cfg, q.By)),
            Hit("card", Ways.Gun, Side.Foe, "card", (in StatAsk q) => q.B.CardOwnHit(q.By)),
            Hit("nudka", Ways.Gun | Ways.Melee, Side.Foe, "card", (in StatAsk q) => -q.B.NudkaHitCut(q.By)),
            Hit("fierce", Ways.Gun | Ways.Melee, Side.Foe, "fierce", (in StatAsk q) => q.Vs != null && q.Vs.IsAlly ? q.B.EnemyHitBonus : 0),

            Hit("armor.mine", Any, Side.Ours, OwnArmorRow, (in StatAsk q) => Battle.ArmorHit(q.By)),
            Hit("armor.foe", Ways.Gun | Ways.Melee, Side.Foe, "nightrun.battle.et_their_armor", (in StatAsk q) => Battle.ArmorHit(q.By)),
            Hit("nightblind.hand", Ways.HandShot, Side.You, "nightblind", (in StatAsk q) => -q.B.NightBlindAt(q.By, q.Stand, q.At)),
            new StatLine("nightblind", Stat.Hit, Seg.Late, Ways.Gun, Side.You, "nightblind", (in StatAsk q) => -q.B.NightBlindAt(q.By, q.Stand, q.At)),


            new StatLine("dodge.ally", Stat.Dodge, Seg.Add, Ways.None, Side.Ally, null, (in StatAsk q) => AllyRules.DodgeOf(q.B, q.By)),
            new StatLine("dodge.blade", Stat.Dodge, Seg.Add, Ways.None, Side.All, "blade", (in StatAsk q) => Battle.BladeDodge(q.By)),


            new StatLine("hand.crit", Stat.Crit, Seg.Add, Ways.Gun, Side.You, "hand", (in StatAsk q) => HandUse.GunCrit(q.B, q.By, q.Vs)),



            new StatLine("watch.free.ap", Stat.Ap, Seg.Add, Ways.PaySkill, Side.You, "hand", (in StatAsk q) => FreeWatchAsk(q) ? -99 : 0),
            new StatLine("watch.free.st", Stat.Stamina, Seg.Add, Ways.PaySkill, Side.You, "hand", (in StatAsk q) => FreeWatchAsk(q) ? -q.Cfg.WatchStamina : 0),
            new StatLine("gel", Stat.Stamina, Seg.Add, Ways.PaySkill, Side.You, "gel", (in StatAsk q) => -q.B.GelsFor(q.By, q.Act, q.Hand) * q.Cfg.GripGelStamina),


            Walk("shield", Ways.MyWalk, "shield", (in StatAsk q) => Battle.HoldsShield(q.By) ? Math.Max(1, q.Now - q.Cfg.ShieldMoveCut) - q.Now : 0),

            Walk("hobble", Ways.MyWalk, "hobble", (in StatAsk q) => q.By.HobbledRound > 0 && q.By.HobbledRound == q.B.Round ? Math.Max(1, q.Now - q.Cfg.CardHobbleCells) - q.Now : 0),
            Walk("dream", Ways.MyWalk | Ways.MyCharge | Ways.MyStep, "dream", (in StatAsk q) => q.B.DreamMoveBonus(q.By)),
            Walk("rally", Ways.CardWalk, "rally", (in StatAsk q) => q.B.RallyBonus(q.By, q.Card)),
            Walk("push", Ways.CardWalk, "push", (in StatAsk q) => q.Card.Mode != CardMode.Flee ? q.B.LedgerPushBonus(q.By) : 0),
            Walk("energy", Ways.CardWalk, "energy", (in StatAsk q) => q.B.EnergyBonus(q.By, q.Card)),
            Walk("swift", Ways.CardWalk, "swift", (in StatAsk q) => q.B.EliteSwiftBonus(q.By)),
            Walk("suppress", Ways.CardWalk | Ways.FoeWalk, "suppress", (in StatAsk q) => q.B.SuppressCut(q.By, q.Now)),
            Walk("wound.leg", Ways.CardWalk | Ways.FoeWalk, "wound", (in StatAsk q) => -BodyParts.CellLoss(q.Cfg, q.By)),


            new StatLine("stock", Stat.Kick, Seg.Mul, Ways.None, Side.You, "stock", (in StatAsk q) => q.Pull > 1 && q.Util.SteadyBurst ? StatVal.Pct(q.Cfg.StockBurstPct) : StatVal.Same),
            new StatLine("laser.kick", Stat.Kick, Seg.Mul, Ways.None, Side.All, "laser", (in StatAsk q) => q.Pull > 1 && q.W != null && q.W.PartFx.KickMore ? StatVal.Pct(100 + q.Cfg.LaserSightKickPct) : StatVal.Same),


            new StatLine("steroid", Stat.MaxHp, Seg.Add, Ways.None, Side.You, "steroid", (in StatAsk q) => { Intake i = q.Intake; return i != null && i.SteroidRooms > 0 ? q.Cfg.SteroidMaxHp : 0; }),
            new StatLine("energy.slot", Stat.MaxStamina, Seg.Add, Ways.None, Side.All, "energy", (in StatAsk q) => q.Util.StaminaUp ? q.Cfg.EnergySlotStaminaMax : 0),


            Dmg("booze", Seg.Add, Ways.Melee, Side.You, "booze", (in StatAsk q) => q.B.BoozeMelee(q.By, q.W)),
            Dmg("ram", Seg.Add, Ways.Melee, Side.Ours, "ram", (in StatAsk q) => q.B.RamBonus(q.W, q.By)),
            Dmg("aim", Seg.Mul, Ways.Gun | Ways.Melee, Side.You, "aim", (in StatAsk q) => Battle.AimTimes(q.Cfg, q.Hit.Layers)),
            Dmg("overflow", Seg.Mul, Ways.Gun, Side.Ours, "overflow", (in StatAsk q) => Battle.OverflowTimes(q.Cfg, q.W, q.Hit.Overflow)),
            Dmg("overpen", Seg.Mul, Ways.Gun, Side.Ours, "overpen", (in StatAsk q) => q.Hit.Pellets > 0 ? StatVal.Same : new StatVal(q.B.OverPenSixths(q.By, q.W, q.Vs), 6)),
            Dmg("rounds", Seg.Mul, Ways.Gun, Side.Ours, "ammo", (in StatAsk q) => StatVal.Pct(q.B.AmmoDamagePct(q.Hit.Rounds))),
            Dmg("sneak", Seg.Mul, Ways.Gun, Side.Ours, "sneak", (in StatAsk q) => new StatVal(q.Hit.SneakTimes, 1)),
            Dmg("sneak.melee", Seg.Mul, Ways.Melee, Side.Ours, "sneak", (in StatAsk q) => q.Hit.Sneak ? StatVal.Pct(Battle.MeleeSneakPctOf(q.Cfg, q.W.SneakPlusPct)) : StatVal.Same),
            Dmg("sneak.hand", Seg.Mul, Ways.HandShot, Side.Ours, "sneak", (in StatAsk q) => q.Hit.Sneak ? new StatVal(Battle.SneakMul(q.Cfg), 1) : StatVal.Same),
            Dmg("swing", Seg.Mul, Ways.Gun | Ways.Melee, Side.Ours, "act", (in StatAsk q) => StatVal.Pct(q.Hit.ActPct)),
            Dmg("hand", Seg.Mul, Ways.Melee | Ways.SecondBlade, Side.You, "hand", (in StatAsk q) => q.By.UtilityHand != null && q.By.UtilityHand.MeleePct > 0 ? StatVal.Pct(100 + q.By.UtilityHand.MeleePct) : StatVal.Same),
            Dmg("dodged", Seg.Mul, Ways.Shell, Side.All, "dodged", (in StatAsk q) => q.Hit.Dodged ? StatVal.Pct(q.Cfg.GrenadeDodgeKeepPct) : StatVal.Same),
            Dmg("foe.pct", Seg.Mul, Ways.Gun | Ways.Melee | Ways.Shell, Side.Foe, "fierce", (in StatAsk q) => StatVal.Pct(q.B.EnemyDamagePct)),
            Dmg("foe.arm", Seg.Mul, Ways.Gun | Ways.Melee, Side.Foe, "wound", (in StatAsk q) => q.Hit.ArmSpared ? StatVal.Same : StatVal.Pct(BodyParts.DamageKept(q.Cfg, q.By))),
            new StatLine("foe.wrecker", Stat.Damage, Seg.Mul, Ways.Gun | Ways.Melee | Ways.Shell, Side.Foe, "nightrun.elite.affix.9", WreckerAffix.Hurts, rowFor: WreckerAffix.Row),
            Dmg("foe.card", Seg.Mul, Ways.Gun, Side.Foe, "hard", (in StatAsk q) => StatVal.Pct(q.Hit.ActPct)),
            Dmg("crit", Seg.Mul, Ways.Gun | Ways.Melee | Ways.Zap | Ways.HandShot, Side.All, "crit", (in StatAsk q) => StatVal.Pct(q.Hit.CritPct * q.Hit.PartPct / 100)),


            new StatLine("brace", Stat.Taken, Seg.Add, Ways.None, Side.Foe, "card", (in StatAsk q) => q.B.IsShielded(q.By) ? -q.Cfg.CardGuardCut : 0),
            new StatLine("numb", Stat.Taken, Seg.Add, Ways.None, Side.Foe, "card", (in StatAsk q) => q.B.IsNumb(q.By) ? -q.Cfg.CardNumbCut : 0),
            new StatLine("front", Stat.Taken, Seg.Mul, Ways.None, Side.All, "shield", (in StatAsk q) => q.Vs != null && Battle.HasAffix(q.By, EliteAffix.Shield) && Battle.InFront(q.By, q.Vs.Pos)
                ? StatVal.Pct(q.Cfg.EliteShieldFrontPct) : StatVal.Same),
            new StatLine("oxy", Stat.Taken, Seg.Late, Ways.None, Side.You, "numb", (in StatAsk q) => q.By.Intake != null ? -q.By.Intake.NumbCut(q.Cfg) : 0),


            new StatLine("hand.port", Stat.PainPct, Seg.Mul, Ways.None, Side.All, "hand", (in StatAsk q) => q.By.UtilityHand != null ? StatVal.Pct(100 + q.By.UtilityHand.PainPct) : StatVal.Same),
            new StatLine("veteran", Stat.PainPct, Seg.Mul, Ways.None, Side.All, "veteran", (in StatAsk q) => { Func<RulesConfig, int> pct = FoeTiers.Of(q.By).PainPct; return pct == null ? StatVal.Same : StatVal.Pct(pct(q.Cfg)); }));

        private static bool FreeWatchAsk(in StatAsk q) { return q.B != null && (q.Act == ActionType.Watch || q.Act == ActionType.Snipe) && WatchStance.FreeNow(q.By, q.B.Round); }

        private static StatLine Hit(string id, Ways ways, Side side, string row, StatFn of) { return new StatLine(id, Stat.Hit, Seg.Add, ways, side, row, of); }
        private static StatLine Dmg(string id, Seg seg, Ways ways, Side side, string row, StatFn of) { return new StatLine(id, Stat.Damage, seg, ways, side, row, of); }
        private static StatLine Walk(string id, Ways ways, string row, StatFn of) { return new StatLine(id, Stat.Cells, Seg.Add, ways, Side.All, row, of); }


        public static StatLines Now { get { return ModRegistry.Now.Lines; } }

        public readonly StatLine[] All;

        private readonly StatLine[][] _piles;

        public StatLines(params StatLine[] all)
        {
            All = all;

            foreach (Ways w in Enum.GetValues(typeof(Ways)))
                if (((long)w & ((long)w - 1)) != 0 || (long)w < 0 || (long)w >= 1L << (WayCount - 1)) throw new InvalidOperationException("Ways 的编号不是一位一个连着排：" + (long)w);
            for (int i = 0; i < all.Length; i++)
                for (int k = 0; k < i; k++)
                    if (all[k].Id == all[i].Id && all[k].Stat == all[i].Stat) throw new InvalidOperationException("加成清单里有两行都叫 " + all[i].Id);
            _piles = new StatLine[Stats * Segs * WayCount * 3][];
            for (int i = 0; i < _piles.Length; i++) _piles[i] = None;
            foreach (StatLine l in all)
                for (int w = 0; w < WayCount; w++)
                {
                    if (w == 0 ? l.Ways != Ways.None : ((long)l.Ways & (1L << (w - 1))) == 0) continue;
                    if (l.Side != Side.Foe && l.Side != Side.Ally) Put(At((int)l.Stat, (int)l.Seg, w, 0), l);
                    if (l.Side == Side.Foe || l.Side == Side.Both || l.Side == Side.All) Put(At((int)l.Stat, (int)l.Seg, w, 1), l);
                    if (l.Side == Side.Ally || l.Side == Side.Ours || l.Side == Side.All) Put(At((int)l.Stat, (int)l.Seg, w, 2), l);
                }
        }


        internal bool Has(Stat s) { foreach (StatLine l in All) if (l.Stat == s) return true; return false; }

        private void Put(int at, StatLine l)
        {
            StatLine[] had = _piles[at], now = new StatLine[had.Length + 1];
            had.CopyTo(now, 0);
            now[had.Length] = l;
            _piles[at] = now;
        }

        private static int At(int stat, int seg, int way, int who) { return ((stat * Segs + seg) * WayCount + way) * 3 + who; }

        private static StatLine[] Pile(Stat s, Seg g, in StatAsk q)
        {
            int way = 0;
            for (long bit = (long)q.Way; bit > 0; bit >>= 1) way++;
            StatLines t = q.B != null ? q.B.Lines : Now;
            return t._piles[At((int)s, (int)g, way, q.By == null ? (q.Foe ? 1 : 0) : !q.By.IsAlly ? 1 : AllyRules.IsFriend(q.By) ? 2 : 0)];
        }


        public static int Add(Stat s, in StatAsk q, List<StatRow> rows = null) { return Sum(Pile(s, Seg.Add, q), q, rows); }


        public static int Add(Stat s, in StatAsk q, out int others)
        {
            StatLine[] pile = Pile(s, Seg.Add, q);
            int own = others = 0;
            for (int i = 0; i < pile.Length; i++) if (pile[i].Source == OwnSource) own += pile[i].Of(q).Num; else others += pile[i].Of(q).Num;
            return own;
        }


        public static int Late(Stat s, in StatAsk q, List<StatRow> rows = null) { return Sum(Pile(s, Seg.Late, q), q, rows); }


        public static int From(Stat s, StatAsk q, int from, List<StatRow> rows = null)
        {
            StatLine[] pile = Pile(s, Seg.Add, q);
            q.Now = from;
            for (int i = 0; i < pile.Length; i++)
            {
                int v = pile[i].Of(q).Num;
                q.Now += v;
                if (rows != null && v != 0) rows.Add(RowOf(pile[i], v, q));
            }
            return q.Now;
        }


        public static int Pcts(Stat s, in StatAsk q, ref PctList into)
        {
            StatLine[] pile = Pile(s, Seg.Mul, q);
            int n = 0;
            for (int i = 0; i < pile.Length; i++)
            {
                StatVal v = pile[i].Of(q);
                if (v.Num == v.Den) continue;
                into.Add(v.Den == 100 ? v.Num : v.Num * 100 / v.Den);
                n++;
            }
            return n;
        }


        public static DamageCalc Mul(Stat s, in StatAsk q, DamageCalc v, List<StatRow> rows = null)
        {
            StatLine[] pile = Pile(s, Seg.Mul, q);
            for (int i = 0; i < pile.Length; i++)
            {
                StatVal m = pile[i].Of(q);
                if (m.Num == m.Den) continue;
                int was = rows != null ? v.Ceil() : 0;
                v = v.Mul(m.Num, m.Den);
                if (rows != null && v.Ceil() != was) rows.Add(RowOf(pile[i], v.Ceil() - was, q));
            }
            return v;
        }




        public static long Gain(Stat s, StatAsk q, int amount, long unit)
        {
            q.Now = amount;
            long v = Math.Max(0, (long)amount + Add(s, q)) * unit;
            StatLine[] pile = Pile(s, Seg.Mul, q);
            for (int i = 0; i < pile.Length; i++)
            {
                StatVal m = pile[i].Of(q);
                v = Math.Min(v * m.Num / m.Den, GainMost * unit);
            }
            return v;
        }
        private const long GainMost = 100000;

        public const long GainUnit = 360000;


        public static int One(string id, Stat s, in StatAsk q)
        {
            foreach (StatLine l in Pile(s, Seg.Add, q)) if (l.Id == id) return l.Of(q).Num;
            foreach (StatLine l in Pile(s, Seg.Late, q)) if (l.Id == id) return l.Of(q).Num;
            return 0;
        }


        public string Listing()
        {
            var o = new System.Text.StringBuilder();
            for (int i = 0; i < All.Length; i++)
            {
                StatLine l = All[i];
                o.Append(i + 1).Append('\t').Append(l.Stat).Append('\t').Append(l.Seg).Append('\t').Append(l.Id).Append('\t').Append(l.Ways).Append('\t')
                    .Append(l.Side).Append('\t').Append(l.Row ?? "-").Append('\t').Append(l.Source).Append('\n');
            }
            return o.ToString();
        }

        private static int Sum(StatLine[] pile, in StatAsk q, List<StatRow> rows)
        {
            int sum = 0;
            for (int i = 0; i < pile.Length; i++)
            {
                int v = pile[i].Of(q).Num;
                sum += v;
                if (rows != null && v != 0) rows.Add(RowOf(pile[i], v, q));
            }
            return sum;
        }

        private static StatRow RowOf(StatLine l, int v, in StatAsk q) { return new StatRow { Id = l.Id, Row = l.RowFor != null ? l.RowFor(q) : l.Row, Source = l.Source, Value = v }; }
    }

    public static class StatRows
    {

        public static int Of(this List<StatRow> rows, string id, string id2 = null)
        {
            int sum = 0;
            if (rows != null) for (int i = 0; i < rows.Count; i++) if (rows[i].Id == id || (id2 != null && rows[i].Id == id2)) sum += rows[i].Value;
            return sum;
        }


        public static int Cut(this List<StatRow> rows, string id, string id2 = null) { return -Of(rows, id, id2); }
    }





    public sealed class RowTake
    {
        private readonly List<StatRow> _rows;

        public RowTake(List<StatRow> rows) { _rows = rows != null ? new List<StatRow>(rows) : new List<StatRow>(); }


        public int Take(string row)
        {
            int sum = 0;
            for (int i = _rows.Count - 1; i >= 0; i--)
            {
                if (_rows[i].Row != row) continue;
                sum += _rows[i].Value;
                _rows.RemoveAt(i);
            }
            return sum;
        }


        public List<KeyValuePair<string, int>> Rest()
        {
            var left = new List<KeyValuePair<string, int>>();
            while (_rows.Count > 0)
            {
                string row = _rows[0].Row;
                int n = Take(row);
                if (row != null && n != 0) left.Add(new KeyValuePair<string, int>(row, n));
            }
            return left;
        }
    }
}
