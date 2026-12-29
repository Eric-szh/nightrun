using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class FoeCard
    {

        public enum Use { Melee, Gun, Shotgun }

        public readonly string Name, Zh, En;
        public readonly CardKind Kind;
        public readonly Use For;

        internal readonly DeckKind From;

        public int? MoveBy, DamageBy;
        internal CardDef Basis;


        internal FoeCard(string id, CardKind kind) { Name = id; Kind = kind; Zh = En = id; }
        internal FoeCard(CardKind kind, Use use, DeckKind from, string zh, string en) { Name = kind == CardKind.Walk ? FoeOrder.Walk : CardTables.IdOf(kind); Kind = kind; For = use; From = from; Zh = zh; En = en; }
    }






    public static class FoeCards
    {

        public const int FirstDeck = 1000;
        internal const int Offset = 1000;
        public const int MostOfOne = 20, MostCards = 60;

        public static readonly FoeCard[] All = Build(
            M(CardKind.Pursue, DeckKind.ThiefPipe, "追过来打一下", "Chase you and hit once"),
            M(CardKind.Rush, DeckKind.ThiefPipe, "多走几步，打得轻", "Moves further, hits lighter"),
            M(CardKind.Slash, DeckKind.ThiefPipe, "打中必流血", "Always causes bleeding"),
            M(CardKind.Sweep, DeckKind.ThiefPipe, "贴着你时扫面前三格", "When next to you, sweeps the three cells in front"),
            M(CardKind.Snatch, DeckKind.ThiefPipe, "走到你身边摸走一件东西，下回合起逃跑", "Steals one item from you, then flees"),
            M(CardKind.Stab, DeckKind.ThiefPipe, "大招：蓄一回合，走一步捅一刀，必流血", "Ultimate: winds up a turn, steps in and stabs, always bleeds"),
            M(CardKind.LockOn, DeckKind.ThiefPipe, "必中：走得很远，躲不开", "Cannot be dodged by moving; covers a long distance"),
            M(CardKind.Pounce, DeckKind.ThiefPipe, "扑你亮牌时站的那一格，挪开就落空", "Pounces on the cell you stand on when shown; moving away dodges it"),
            M(CardKind.Haymaker, DeckKind.ThiefPipe, "大招：蓄一回合，打身边一圈", "Ultimate: winds up a turn, then hits everything around"),
            M(CardKind.ThiefTrip, DeckKind.ThiefPipe, "打中绊你，下一回合冲刺没有免费移动", "On hit, your next sprint gives no free move"),
            M(CardKind.ThiefAsh, DeckKind.ThiefPipe, "撒灰：迷了眼，下一回合你打人容易偏", "Throws ash: you hit less often next turn"),
            M(CardKind.ThiefDisarm, DeckKind.ThiefPipe, "夺走你手上一把武器，下回合起逃跑", "Takes a weapon out of your hands, then flees"),
            M(CardKind.ThiefHamstring, DeckKind.ThiefPipe, "大招：割筋，必流血，下一回合你走得慢", "Ultimate: always bleeds and slows you next turn"),
            M(CardKind.RatDart, DeckKind.Rat, "窜过来咬一小口", "Darts in for a small bite"),
            M(CardKind.RatBite, DeckKind.Rat, "扑咬", "Bites"),
            M(CardKind.RatTear, DeckKind.Rat, "撕咬，必流血", "Tearing bite, always bleeds"),
            M(CardKind.RatAnkle, DeckKind.Rat, "咬脚，下一回合你走得慢", "Bites the ankle and slows you next turn"),
            M(CardKind.RatCharge, DeckKind.Rat, "同一行或同一列时直线冲过来，撞上另加冲撞的伤害", "Charges in a straight line along your row or column; ramming adds extra damage"),
            M(CardKind.RatFlank, DeckKind.Rat, "咬，先挑能和同伴夹住你的格子", "Bites, preferring a cell that pins you between two of them"),
            M(CardKind.MeatRam, DeckKind.MeatRat, "撞开你一格", "Rams you back one cell"),
            M(CardKind.MeatGnaw, DeckKind.MeatRat, "啃住，打得重，必流血", "Heavy bite, always bleeds"),
            M(CardKind.MeatCharge, DeckKind.MeatRat, "直线冲过来，撞上另加冲撞的伤害", "Charges in a straight line; ramming adds extra damage"),
            M(CardKind.MeatCrush, DeckKind.MeatRat, "大招：蓄一回合，扑压一大片", "Ultimate: winds up a turn, then crushes a wide area"),
            M(CardKind.ScavSwing, DeckKind.Scav, "抡一下", "Swings once"),
            M(CardKind.ScavPry, DeckKind.Scav, "把你撬开一格，撞上东西更疼", "Pries you back one cell; worse if you hit something"),
            M(CardKind.ScavGuard, DeckKind.Scav, "护着身子打，下次行动前挨打轻", "Guards while attacking; takes less damage until his next action"),
            M(CardKind.ScavJunk, DeckKind.Scav, "朝你扔一片废料", "Throws junk over an area"),
            M(CardKind.ScavTrap, DeckKind.Scav, "在你旁边放捕鼠夹", "Sets rat traps near you"),
            M(CardKind.ScavPilfer, DeckKind.Scav, "打中顺走一件吃的或医疗品", "On hit, takes a food or medical item"),
            M(CardKind.CartelPress, DeckKind.CartelMelee, "压上来打", "Presses in and hits"),
            M(CardKind.CartelSmash, DeckKind.CartelMelee, "走得少，打得重", "Short move, heavy hit"),
            M(CardKind.CartelSweep, DeckKind.CartelMelee, "贴着你时重重扫面前三格", "When next to you, a heavy sweep over three cells"),
            M(CardKind.CartelDrug, DeckKind.CartelMelee, "大招：嗑药硬顶，蓄力起不怕疼，放时打一大片", "Ultimate: numbs his own pain, then hits a wide area"),
            M(CardKind.MercGrab, DeckKind.MercMelee, "打中扣住你，要花 1 点行动力挣开", "On hit, holds you; breaking free costs 1 AP"),
            M(CardKind.MercCripple, DeckKind.MercMelee, "砸腿，护甲挡不掉的疼", "Smashes your leg; the pain ignores armor"),
            M(CardKind.Hesitate, DeckKind.ThiefPipe, "这回合不动", "Does nothing this turn"),

            G(CardKind.SeekFire, DeckKind.Gunman, "走到打得到你的地方开枪", "Moves to a firing position and shoots"),
            G(CardKind.RunFire, DeckKind.Gunman, "多走几步再开枪，不太准", "Moves further, shoots less accurately"),
            G(CardKind.SteadyFire, DeckKind.Gunman, "少走几步再开枪，更准", "Moves less, shoots more accurately"),
            G(CardKind.Volley, DeckKind.Gunman, "站定朝你亮牌时站的一片连打两发", "Stands still and fires twice at the area you stood in when shown"),
            G(CardKind.Spray, DeckKind.Gunman, "大招：蓄一回合，乱射一片", "Ultimate: winds up a turn, then sprays an area"),
            G(CardKind.DoubleTap, DeckKind.PistolGunman, "走过去，分开开两次", "Moves in and fires two separate times"),
            G(CardKind.RunGun, DeckKind.PistolGunman, "开一枪，换一格再开一枪（换的这一格总会走）", "Fires, steps one cell (always), fires again"),
            G(CardKind.PinShot, DeckKind.PistolGunman, "只打你亮牌时站的那一格", "Shoots only the cell you stood on when shown"),
            G(CardKind.GunSuppress, DeckKind.Gunman, "压制：下一回合还在他视线里就少 1 点行动力", "Suppresses: lose 1 AP next turn if still in his sight"),
            G(CardKind.GunHeadshot, DeckKind.Gunman, "大招：蓄一回合，瞄头打一发重的", "Ultimate: winds up a turn, then one heavy aimed shot"),
            G(CardKind.GunFlash, DeckKind.Gunman, "扔闪光弹", "Throws a flashbang"),
            G(CardKind.MercGuard, DeckKind.MercRifle, "守一条线，你走进去就挨一枪", "Guards a line; you get shot when you step into it"),
            G(CardKind.MercBackShot, DeckKind.MercRifle, "边退边打", "Shoots while backing away"),
            G(CardKind.MercClear, DeckKind.MercRifle, "大招：蓄一回合，把一条道打光子弹", "Ultimate: winds up a turn, then empties the magazine down a lane"),
            G(CardKind.MercWatch, DeckKind.MercRifle, "架枪：你在红区里走动、开枪就挨一枪", "Overwatch: you get shot when you move or shoot inside the red area"),
            G(CardKind.MercAim, DeckKind.MercSniper, "大招：蓄一回合，瞄准你打一发", "Ultimate: winds up a turn, then one shot aimed at you"),
            G(CardKind.Hesitate, DeckKind.Gunman, "这回合不动", "Does nothing this turn"),

            S(CardKind.ShotgunClose, DeckKind.Shotgun, "走近了开枪", "Closes in and shoots"),
            S(CardKind.ShotgunRush, DeckKind.Shotgun, "冲上来开枪，不太准", "Rushes in, shoots less accurately"),
            S(CardKind.ShotgunBlast, DeckKind.Shotgun, "站定朝你轰一片扇形", "Stands still and blasts a cone"),
            S(CardKind.ShotgunDouble, DeckKind.Shotgun, "大招：蓄一回合，连轰两枪", "Ultimate: winds up a turn, then two blasts"),
            S(CardKind.ShotgunBreach, DeckKind.Shotgun, "轰掩体", "Blasts through cover"),
            S(CardKind.ShotgunSlug, DeckKind.Shotgun, "大招：蓄一回合，打一发独头弹", "Ultimate: winds up a turn, then one slug"),
            S(CardKind.Hesitate, DeckKind.Shotgun, "这回合不动", "Does nothing this turn"));





        public static readonly FoeCard[] Others =
        {

            O(CardKind.RatScreech, "尖叫：下一回合别的老鼠多走几步", "Screeches: other rats move further next turn"),
            O(CardKind.RatBurrow, "钻地，从你旁边冒出来咬", "Burrows and comes up next to you to bite"),
            O(CardKind.RatSwarm, "大招：蓄一回合，房里的老鼠一起冲", "Ultimate: winds up a turn, then every rat in the room charges"),
            O(CardKind.MeatCall, "叫洞里的老鼠出来", "Calls rats out of the holes"),
            O(CardKind.ScavTruce, "讲和：这回合不打，等你给吃的或喝的", "Offers a truce: does not attack, waits for food or water"),
            O(CardKind.ScavCall, "叫人", "Calls for help"),
            O(CardKind.CaptainReckon, "闸门队长的专属卡：这回合不当场回应，轮到他按你做的事数开枪", "Gate Captain only: no counters this turn, fires once per thing you did"),
            O(CardKind.CartelRally, "打，同时招呼同伙：下一回合他们多走一格", "Hits and rallies: his people move one cell further next turn"),
            O(CardKind.CartelShutter, "去关卷帘门", "Goes to close a shutter"),
            O(CardKind.CartelGunDrug, "大招：嗑药硬顶，下一回合看得见你就开枪", "Ultimate: numbs his own pain, shoots next turn if he sees you"),
            O(CardKind.CartelPowder, "撒药粉", "Throws drug powder"),
            O(CardKind.CartelInject, "走到同伙身边给他打一针，让他不怕疼", "Walks to one of his people and injects him, numbing his pain"),
            O(CardKind.CartelWeld, "去把卷帘门焊死", "Goes to weld a shutter closed"),
            O(CardKind.CartelBinge, "大招：蓄一回合，全房的同伙一起嗑药", "Ultimate: winds up a turn, everyone on his side takes drugs"),
            O(CardKind.CartelLever, "账房头目拉闸：下一回合卷帘门全部翻转", "Ledger boss pulls the lever: every shutter flips next turn"),
            O(CardKind.CartelOpen, "账房头目叫人开一扇卷帘门", "Ledger boss has a shutter opened"),
            O(CardKind.CartelPush, "账房头目督战：手下多走几步", "Ledger boss urges his people on: they move further"),
            O(CardKind.GunCross, "开枪，先挑能和同伙夹住你的格子", "Shoots, preferring a cell that catches you in a crossfire"),
            O(CardKind.GunBand, "封锁射击：对着一条线扫", "Suppressive fire along a line"),
            O(CardKind.MercGuardTwo, "守两条线，你走进哪条就挨一枪", "Guards two lines; you get shot when you step into either"),
            O(CardKind.MercRelocate, "狙击手换个地方，不打", "Sniper changes position, does not shoot"),
            O(CardKind.MercGrabHard, "打中扣死你，要花 2 点行动力挣开", "On hit, holds you hard; breaking free costs 2 AP"),
            O(CardKind.MercSmoke, "扔一颗烟，跟着往前走", "Throws smoke and advances behind it"),
            O(CardKind.UseItem, "用身上带的消耗品", "Uses the consumable he carries"),
            O(CardKind.Flee, "往门口逃", "Flees towards the door"),
            O(CardKind.Walk, "走位：只走不打，不占牌（只有指挥敌人的模组选得到）", "Repositions without attacking; not in the pile, only a commander can pick it"),
        };

        private static FoeCard O(CardKind k, string zh, string en) { return new FoeCard(k, FoeCard.Use.Melee, DeckKind.None, zh, en); }


        public static string NameOf(CardKind k)
        {
            ModCard m = ModCards.Of(k);
            if (m != null) return m.Id;
            foreach (FoeCard[] l in new[] { All, Others }) foreach (FoeCard f in l) if (f.Kind == k) return f.Name;
            return null;
        }


        public static CardKind KindOf(string name)
        {
            foreach (FoeCard[] l in new[] { All, Others }) foreach (FoeCard f in l) if (f.Name == name) return f.Kind;
            ModCard m = ModCards.ById(name);
            return m != null ? m.Kind : CardKind.None;
        }

        private static FoeCard M(CardKind k, DeckKind from, string zh, string en) { return new FoeCard(k, FoeCard.Use.Melee, from, zh, en); }
        private static FoeCard G(CardKind k, DeckKind from, string zh, string en) { return new FoeCard(k, FoeCard.Use.Gun, from, zh, en); }
        private static FoeCard S(CardKind k, DeckKind from, string zh, string en) { return new FoeCard(k, FoeCard.Use.Shotgun, from, zh, en); }


        private static FoeCard[] Build(params FoeCard[] rows)
        {
            DeckDef[] decks = CardTables.Default();
            var swaps = CardTables.HardSwaps();
            swaps.AddRange(CardTables.NormalSwaps());
            foreach (FoeCard f in rows)
            {
                DeckDef d = Array.Find(decks, x => x.Deck == f.From);
                CardDef c = Array.Find(d.Cards, x => x.Kind == f.Kind);
                if (c == null) { CardTables.Swap s = swaps.Find(x => x.Deck == f.From && x.New.Kind == f.Kind); c = s != null ? s.New : null; }
                if (c == null && f.Kind == CardKind.LockOn) c = CardTables.Special(f.Kind, Placements.Default, d);
                if (c == null) throw new InvalidOperationException("意图卡 " + f.Name + " 在 " + f.From + " 那一副里找不到");
                f.Basis = c;
                if (c.Move > 0) f.MoveBy = c.Move - d.BaseMove;
                if (!c.IsGun && c.Damage > 0) f.DamageBy = c.Damage - d.BaseDamage;
            }
            return rows;
        }

        public static FoeCard Of(string name, FoeCard.Use use)
        {
            foreach (FoeCard f in All) if (f.For == use && f.Name == name) return f;
            ModCard m = use == FoeCard.Use.Melee ? ModCards.ById(name) : null;
            return m != null ? m.Row : null;
        }


        internal static CardDef Card(FoeCard f, int count, int move, int damage, int hit)
        {
            CardDef c = f.Basis.Clone();
            c.Count = count;
            c.DamageAbs = false;
            c.Move = f.MoveBy != null ? Math.Max(1, Offset + f.MoveBy.Value + move) : 0;
            c.Damage = f.DamageBy != null ? Math.Max(1, Offset + f.DamageBy.Value + damage) : 0;
            c.HitBonus += hit;
            return c;
        }


        internal static CardKind BaseOf(FoeCard.Use use) { return use == FoeCard.Use.Melee ? CardKind.Pursue : use == FoeCard.Use.Gun ? CardKind.SeekFire : CardKind.ShotgunClose; }


        internal static DeckDef Deck(DeckKind id, FoeCard.Use use, List<CardDef> cards)
        {
            CardKind basis = BaseOf(use);
            if (!cards.Exists(c => c.Kind == basis)) cards.Add(Card(Of(CardTables.IdOf(basis), use), 0, 0, 0, 0));
            return new DeckDef
            {
                Deck = id, Aim = use == FoeCard.Use.Melee ? DeckAim.Melee : use == FoeCard.Use.Gun ? DeckAim.Gun : DeckAim.Shotgun,
                Base = basis, BaseMove = Offset, BaseDamage = Offset, Cards = cards.ToArray()
            };
        }


        internal static CardDef Fit(CardDef c, DeckDef from, DeckDef to = null)
        {
            if (c == null) return null;
            int move = to != null ? to.BaseMove : Offset, damage = to != null ? to.BaseDamage : Offset;
            c = c.Clone();
            if (c.Move > 0) c.Move += move - (from != null && from.BaseMove > 0 ? from.BaseMove : 3);
            if (c.Damage > 0 && !c.DamageAbs) c.Damage += damage - (from != null ? from.BaseDamage : 0);
            return c;
        }
    }
}
