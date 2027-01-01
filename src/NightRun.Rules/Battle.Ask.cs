using System;
using System.Collections.Generic;

namespace NightRun.Rules
{







    public sealed partial class Battle
    {



        public bool TakesYourThings(Unit u)
        {
            CardDef c = CurrentCard(u);
            if (c == null) return false;
            if (u.Intent.Kind == IntentKind.Flee) return u.Stolen >= 0 || u.Grabbed != null;
            return (c.Fx & (CardFx.Steal | CardFx.Disarm | CardFx.Pilfer)) != 0;
        }




        public int MyAp { get { return Player.AP; } }

        public int MyKeys(int card) { return Player.Keys != null && card >= 0 && card < Player.Keys.Length ? Player.Keys[card] : 0; }


        public int MyApLack(int cost) { return Math.Max(1, cost - Player.AP); }


        public bool MyApShort(int cost) { return Player.AP < cost; }


        public int MyStaminaLack(int need) { return Math.Max(1, need - Player.Stamina); }


        public int MyStaminaRoom { get { return StaminaCap - Player.Stamina; } }


        public int MySprintMoves { get { return Player.SprintMoves; } }


        public bool SpentAll
        {
            get
            {
                if (!Spent(Player)) return false;
                foreach (Unit u in Units) if (u != Player && u.IsAlly && !Spent(u) && Controls(u)) return false;
                return true;
            }
        }

        private bool Spent(Unit u) { return u.AP <= 0 && MoveReachOf(u) <= 0 && !LockedBoxes.FreeStepLeft(this, u); }


        public int ControlledAp
        {
            get
            {
                int n = 0;
                foreach (Unit u in AllyRules.Controllables(this)) n += u.AP;
                return n;
            }
        }


        public int MoveReachNow { get { return MoveReachOf(Player); } }

        private int MoveReachOf(Unit u)
        {
            int grip = HeldBreakCost(u);
            return u.AP < grip ? 0 : MoveBudget.Of(this, u, u.AP - grip).Reach(EngagedFoesAt(u.Pos).Count > 0, MoveCellsOf(u));
        }



        private bool Controls(Unit u) { return AllyRules.Controllable(this, u); }


        public int HeroMaxHp { get { return Hero.MaxHp; } }
        public int HeroArmorMax { get { return ArmorMaxOf(Hero); } }
        public bool HeroHasNeeds { get { return Hero.Needs != null; } }
        public int HeroKeys(int card) { return Hero.Keys != null && card >= 0 && card < Hero.Keys.Length ? Hero.Keys[card] : 0; }

        public bool MyFights { get { return CanDo(Player, ActionType.Melee); } }


        public Unit MyDoer(ActionType t) { return ActionTraits.Of(t).By == ActBy.Hero ? Hero : Player; }


        public bool MyCan(ActionType t) { return CanDo(MyDoer(t), t); }


        internal bool CanDo(Unit u, ActionType t) { return AllyRules.Does(this, u, t); }





        private bool Act(BattleAction a)
        {
            Unit picked = Player;
            if (a.Type == ActionType.EndTurn || a.Type == ActionType.FoesDecide) Player = Hero;
            try { return ActAs(a); }
            finally { Player = picked; AllyRules.AfterAct(this); }
        }


        internal bool ActFor(BattleAction a)
        {
            bool ok = ActAs(a);
            _undo = null;
            return ok;
        }





        public int ApAfterMoves(Unit u, int moves)
        {


            MoveBudget one;
            FirstWalkAp(u, out one);
            if (moves < 2) return one.Ap;
            int two = one.AfterWalk(false).Ap;
            if (two >= 0 || one.Ap < 0) return two;

            return one.FreeUsable || MoveBudget.Of(this, u, u.AP - HeldBreakCost(u)).FreeUsable ? one.Ap : two;
        }







        public List<Pos> ReachableTwoMoves()
        {
            var list = new List<Pos>();
            Pos me = Player.Pos;
            int m = MoveCellsOf(Player), left = FirstWalkAp(Player, out MoveBudget first);
            MoveBudget now = MoveBudget.Of(this, Player, Player.AP - HeldBreakCost(Player));
            if (left < 0 && !now.FreeUsable) return list;
            var seen = new HashSet<Pos>();


            var best = new int[Grid.Count];
            for (int i = 0; i < best.Length; i++) best[i] = int.MaxValue;
            var asked = new sbyte[Grid.Count];
            Func<Pos, bool> blocked = q =>
            {
                int i = Grid.Index(q);
                if (asked[i] == 0) asked[i] = !(q == me) && _occupied(q) ? (sbyte)-1 : (sbyte)1;
                return asked[i] < 0;
            };
            var found = new List<int>();

            int[] bestFree = null;
            Action<Pos, int, int[]> spread = (c, steps, table) =>
            {
                found.Clear();
                Grid.Spread(c, blocked, steps, table, found);
                found.Sort();
                foreach (int i in found)
                {
                    Pos q = Grid.At(i);
                    if (!(q == me) && seen.Add(q)) list.Add(q);
                }
            };
            Func<int[]> freeTable = () =>
            {
                if (bestFree == null) { bestFree = new int[Grid.Count]; for (int i = 0; i < bestFree.Length; i++) bestFree[i] = int.MaxValue; }
                return bestFree;
            };
            if (left >= 0)
                foreach (Pos c in ReachableCells(m))
                {
                    if (seen.Add(c)) list.Add(c);
                    if (left >= first.Cost(EngagedFoesAt(c).Count > 0)) spread(c, m, best);
                    if (first.FreeUsable) spread(c, Math.Min(first.FreeSteps, m), freeTable());
                }
            if (now.FreeUsable)
            {

                int[] dist = Grid.Flood(me, _occupied, Math.Min(now.FreeSteps, m), null);
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] <= 0) continue;
                    Pos c = Grid.At(i);
                    if (seen.Add(c)) list.Add(c);
                    if (now.Ap >= now.Cost(EngagedFoesAt(c).Count > 0)) spread(c, m, best);
                }
            }
            return list;
        }


        internal int FirstWalkAp(Unit u, out MoveBudget first)
        {
            first = MoveBudget.Of(this, u, u.AP - HeldBreakCost(u)).AfterWalk(EngagedFoesAt(u.Pos).Count > 0);
            return first.Ap;
        }


        internal bool ApCoversAttack(Unit by, int ap)
        {
            int cheapest = HandAp(by, 0);
            for (int h = 1; h < by.Hands.Length; h++) cheapest = Math.Min(cheapest, HandAp(by, h));
            return ap >= cheapest;
        }
        public bool ApCoversAttack(int ap) { return ApCoversAttack(Player, ap); }

        public bool CanStrikeAfterMoves(int moves) { return ApCoversAttack(Player, ApAfterMoves(Player, moves)); }


        internal int MoveCostExtraOf(Unit by) { return MoveCost(by) - Cfg.CostOther; }
        public int MoveCostExtra { get { return MoveCostExtraOf(Player); } }





        public int MoveButtonAp
        {
            get
            {
                ActionPrice p = MoveBudget.Of(this, Player).Price(MoveReachNow, EngagedFoes().Count > 0);
                return HeldBreakCost(Player) + p.Ap + p.DisengageAp;
            }
        }





        public string MoveWhyNow(out int need)
        {
            need = 0;
            if (MoveReachNow > 0) return null;
            int grip = HeldBreakCost(Player);
            if (Player.AP < grip) { need = grip; return "held"; }
            need = MoveCost();
            return "ap";
        }


        public int MyFirstAidCost { get { return FirstAidCost(Hero, Cfg.CostOther); } }

        public int MyNaloxoneCost { get { return FirstAidCost(Hero, Cfg.NaloxoneCost); } }


        public int MyGripCost { get { return HeldBreakCost(Player); } }






        public static int OtherAp(RulesConfig c) { return c.CostOther; }

        public static int EngagedMoveAp(RulesConfig c) { return c.CostOther + Math.Max(0, c.DisengageExtraAp); }

        public static int AttackAp(RulesConfig c) { return c.CostAttack; }

        public static int PistolShotAp(RulesConfig c) { return c.Class(GunKind.Pistol).ShotCost; }

        public static int RifleSingleAp(RulesConfig c) { return c.Class(GunKind.Rifle).SingleCost; }

        public static int BarrelFollowAp(RulesConfig c) { return c.BarrelNextCost; }


        public static int SneakMul(RulesConfig c) { return c.SneakMultiplier; }

        public static int CareTierPct(int permille) { return permille / 10; }


        public int ChoreCost { get { return OtherAp(Cfg); } }

        public int SwipeCost(int card) { return card == KeyCards.GateCard ? 0 : ChoreCost; }

        public int CaptainRushCellsNow { get { return Cfg.CaptainRushCells; } }

        public int ShelfTipStunTurns { get { return Cfg.ShelfTipStun; } }

        public int MyHitCap { get { return Cfg.YourHitMax; } }

        public int AlertIdleDivisor { get { return Math.Max(1, Cfg.AlertIdleEvery); } }

        public int RangedSneakMul { get { return RangedSneakMulOf(Cfg); } }

        public static int RangedSneakMulOf(RulesConfig c) { return c.RangedSneakMultiplier; }

        public int GrenadeDodgeKeepPctNow { get { return Cfg.GrenadeDodgeKeepPct; } }







        internal int IngestCost(Unit by, Dose d)
        {
            int cost = d.Item != ItemKind.Caffeine && PillboxFree(by, d.Item) ? 0 : IngestCostWith(d, Cfg);
            return Priced(by, Stat.Ap, Ways.PayDrug, cost);
        }

        public static int IngestCostWith(Dose d, RulesConfig c)
        {
            return d.Item == ItemKind.Caffeine ? c.CaffeineCost : c.SubstanceCost * (d.Fx.Unappetizing ? c.UnappetizingApMul : 1);
        }
        public int MyIngestCost(Dose d) { return IngestCost(Hero, d); }





        public static ProvisionUse ProvisionUseWith(bool needsOn, bool giftPicked) { return needsOn && !giftPicked ? ProvisionUse.Eat : ProvisionUse.Give; }
        public ProvisionUse MyProvisionUse(bool giftPicked) { return ProvisionUseWith(Hero.Needs != null, giftPicked); }


        public static int ProvisionApWith(ProvisionUse u, FoodFx fx, RulesConfig c) { return u == ProvisionUse.Give ? OtherAp(c) : EatCostWith(fx, c); }

        public int MyProvisionAp(FoodFx fx, bool giftPicked) { return MyProvisionUse(giftPicked) == ProvisionUse.Give ? ChoreCost : EatCost(fx); }




        public string MyMeleeAimHitText { get { return AimHitMulText(Cfg, AimLayersOf(Player)); } }


        public string AimMulText(int layers) { return AimHitMulText(Cfg, layers); }


        public int TwinStrikePenalty { get { return Cfg.TwinStrikeHitPenalty; } }









        public static bool HoldsGun(Unit u) { return u != null && u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.IsGun; }


        public static bool GunHasRounds(Unit u)
        {
            return HoldsGun(u) && (u.Gun.Loaded > 0 || u.SpareMags > 0 || (u.Gun2 != null && u.Gun2.Loaded > 0));
        }


        public static bool ShotReady(ShotPreview v) { return v.Visible && v.Loaded && !v.Jammed; }










        public bool IsStunned(Unit u)
        {
            return u != null && (u.StunTurns > 0 || (u.StunnedRound > 0 && u.StunnedRound == Round) || u.Intent.Kind == IntentKind.Stunned);
        }


        public bool StunReplacesIntent(Unit u) { return u != null && !u.Down && (u.Intent.Kind == IntentKind.Stunned || Dazed(u)); }


        public bool StunOutlastsIntent(Unit u) { return u != null && u.StunTurns > 0 && u.Intent.Kind != IntentKind.Stunned; }


        public static int StunTurnsLeft(Unit u) { return u != null ? u.StunTurns : 0; }







        public List<AimRing> AimRings(ShotPreview v)
        {
            var all = new List<AimRing>();
            for (int i = 0; v.Lines != null && i < v.Lines.Length; i++) all.Add(RingOf(v.Lines[i], v.ShotChances[i]));
            return all;
        }

        private AimRing RingOf(ShotLine L, int chance)
        {
            var o = new AimRing { TargetId = L.Target.Id, Chance = chance, CoverCut = L.CoverCut, FromX = L.OX, FromY = L.OY, Crouch = L.Geo.Crouch, Occ = L.Geo.Occ, Of = this, Line = L };
            double ring;
            RingAt(L, out ring, out o.Side, out o.Up);
            BodyCenter(L.At, out o.X, out o.Y);
            double w = SizeOf(L.Target).Half;
            o.OpenLo = L.Geo.Solved ? L.Geo.OpenLo : -w;
            o.OpenHi = L.Geo.Solved ? L.Geo.OpenHi : w;
            if (L.Real) o.Radius = ring;
            return o;
        }


        public BodySize SizeOf(Unit u) { return BodySize.Now(this, u); }


        public void BodyCenter(Pos at, out double x, out double y) { CoverGeometry.BodyCenter(Cfg, Grid, ClosedDoorAt, at, out x, out y); }


        public double BoxHeightAt(Pos at) { return Grid.InBounds(at) && Grid.Get(at) == Terrain.HalfCover ? Cfg.BoxHeight : 0; }


        public bool CrouchesAt(Pos at) { return CoverGeometry.BoxesBeside(Grid, at).Count > 0; }


        internal void RingAt(ShotLine L, out double ring, out double side, out double up)
        {
            CoverShot g = L.Geo;
            bool solved = g.Solved && (g.Aimed != BodyPart.None || L.P0 >= 1.0);
            ring = solved ? g.Ring : CoverGeometry.RingFor(Cfg, SizeOf(L.Target), Math.Max(1.0, L.P0));
            side = solved ? g.Cx : 0.0;
            up = solved ? g.Cy : SizeOf(L.Target).Stand / 2.0;
        }




        public List<Pos> RouteOf(BattleAction a)
        {
            Unit u = ActorOf(a);
            int steps;
            return PathFrom(u, a.Cell, MoveCellsOf(u), out steps, a.Way);
        }





        public Pos[] DrawWay(Unit u, Pos[] way, Pos to)
        {
            if (to == u.Pos) return new Pos[0];
            int back = Array.IndexOf(way, to);
            var drawn = new List<Pos>(way);
            if (back >= 0) drawn.RemoveRange(back + 1, drawn.Count - back - 1);
            else
            {
                Pos end = way.Length > 0 ? way[way.Length - 1] : u.Pos;
                int[] parent = new int[Grid.Count];
                int[] dist = Grid.Flood(end, q => _occupied(q) || q == u.Pos || drawn.Contains(q), MoveCellsOf(u) - way.Length, parent);
                if (dist[Grid.Index(to)] <= 0) return way;
                drawn.AddRange(Grid.WayBack(parent, end, to));
            }
            return drawn.ToArray();
        }


        public WalkPreview PreviewWalk(Pos dest, int gunHand) { return PreviewWalk(BattleAction.Move(dest), gunHand); }


        public WalkPreview PreviewWalk(BattleAction a, int gunHand) { return WalkPreview.Of(this, a, gunHand); }


        public List<RehearsedAttack> FoeForecast(Unit u) { return FoeRehearsal.Of(this, u); }






        public ShotTaken TakenShots(Unit u, ShotPreview v)
        {
            var r = new ShotTaken();
            if (u == null || !v.HasGun || v.Grenade) return r;
            Unit at = TargetFor(u);
            if (ShieldFor(new TakeAsk(u, at, v.Stand, at.Pos, null, false)) == null && ShieldFor(new TakeAsk(u, at, v.Stand, at.Pos, null, true)) == null) return r;
            double hurt = 0, any = 0;
            int most = 0;
            foreach (RehearsedAttack a in FoeForecast(u))
            {
                List<HitForecast> his = a.Hits.FindAll(h => h.ForId == at.Id && h.Shot >= 0);
                for (int i = 0, end; i < his.Count; i = end)
                {
                    for (end = i + 1; end < his.Count && his[end].Landing != null && his[end].Shot == his[i].Shot && his[end].Pull == his[i].Pull; ) end++;
                    HitForecast own = null, other = null;
                    double mine = 0, theirs = 0;
                    for (int k = i; k < end; k++)
                    {
                        HitForecast h = his[k];
                        double p = h.Landing != null ? 1 - h.Landing[0] : 1;
                        if (h.OnId == at.Id) { own = h; mine = p; continue; }
                        if (other == null || p > 1 - other.Landing[0]) other = h;
                        theirs = Math.Min(1, theirs + p);
                    }
                    bool he = theirs > 0 && theirs >= mine * 0.3, me = mine > 0 && mine >= theirs * 0.1;
                    r.Shared |= he && me;
                    if (he && r.Shots++ == 0)
                    {
                        r.Id = other.OnId;
                        r.CritPermille = other.CritPermille;
                        r.CritComposure = Composure(Find(other.OnId));
                        r.Damage = other.Landing != null ? (int)Math.Round(other.LandingDamage) : other.Plain.Damage;
                    }
                    if (!me) continue;
                    r.Rest++;
                    if (own.Landing == null) continue;
                    any += mine; hurt += own.LandingDamage;
                    most = Math.Max(most, Often(own.Landing));
                }
            }
            if (any > 0) { r.RestPct = Math.Max(1, (int)Math.Round(100 * any / r.Rest)); r.RestDamage = (int)Math.Round(hurt / r.Rest); }
            if (r.Shared && most > 0) r.RestRaw = DamageLine.FoePellets(this, u, u.Gun.Weapon, at, most, stand: v.Stand).Ceil();
            return r;
        }


        private static int Often(double[] pk)
        {
            double sum = pk[0];
            int k = 0;
            while (k < pk.Length - 1 && sum < 0.95 - 1e-12) sum += pk[++k];
            return Math.Max(1, k);
        }


        public bool IsDrawn(Unit u) { return true; }









        public static bool IntentShoots(IntentKind k)
        {
            return k == IntentKind.Reposition || k == IntentKind.Zone || k == IntentKind.Unleash || k == IntentKind.Fire;
        }


        public static bool IntentSwings(IntentKind k)
        {
            return k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Sweep || k == IntentKind.Charge
                || k == IntentKind.WindUp || k == IntentKind.Unleash || k == IntentKind.Zone;
        }


        public static bool IntentAttacksSoon(IntentKind k) { return IntentShoots(k) || IntentSwings(k); }


        public bool IntentFires(Unit u)
        {
            CardDef c = CurrentCard(u);
            return GunHasRounds(u) && (c != null ? c.IsGun && !FoeTargets.UsedUp(u) : u.Intent.Kind == IntentKind.Fire || u.Intent.Kind == IntentKind.Reposition && !IsCaptain(u));
        }


        public bool IntentHarms(Unit u)
        {
            IntentKind k = u.Intent.Kind;
            if (k == IntentKind.Throw) return u.Grenade == (int)ItemKind.Flashbang;
            if (u.Intent.Card == CardKind.MercSmoke) return false;
            return IntentAttacksSoon(k) || k == IntentKind.Snatch || k == IntentKind.TipShelf || u.Intent.Card == CardKind.CaptainReckon;
        }


        public static bool IntentAttacks(IntentKind k)
        {
            return IntentAttacksSoon(k) && k != IntentKind.WindUp && k != IntentKind.Fire;
        }




        public int MyHandCount { get { return Player.Hands.Length; } }


        public HeldItem MyHand(int hand) { return hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null; }


        public int MyGrenades25Of(AmmoKind k) { return UnderRounds.Of(Player.Grenades25By, k); }


        public AmmoKind MyUnderKind(int hand)
        {
            HeldItem h = hand >= 0 && hand < Player.Hands.Length ? Player.Hands[hand] : null;
            return h != null && h.Weapon != null ? h.Weapon.UnderKind : AmmoKind.Standard;
        }


        public bool MyHandBlocked(int hand) { return TwoHands.Blocked(Player.Hands, hand); }


        public int MyTwoHandHolder { get { return TwoHands.Holder(Player.Hands); } }


        public ServiceAsk HandService(int hand)
        {
            HeldItem g = MyHand(hand);
            var s = new ServiceAsk { Kind = HeldItem.ServiceOf(g) };
            if (s.Kind == ServiceKind.None) return s;
            s.Ap = s.Kind == ServiceKind.ClearJam ? ClearJamCost(g.Weapon) : ReloadCostOf(g.Weapon);
            s.Short = MyApShort(s.Ap);
            s.Lack = s.Short ? MyApLack(s.Ap) : 0;
            return s;
        }


        public string AimBlockedBy(int first)
        {
            for (int k = 0; k < Player.Hands.Length; k++)
            {
                HeldItem g = MyHand(k == 0 ? first : 1 - first);
                if (g == null || g.Weapon == null || !g.Weapon.IsGun) continue;
                if (g.Jammed) return "jammed";
                if (g.Loaded <= 0) return "empty";
            }
            return null;
        }


        public static bool JamStatus(Unit u) { return u.Gun != null && u.Gun.Jammed && u.Intent.Kind != IntentKind.ClearJam; }


        public bool MyAnyJammed
        {
            get { foreach (HeldItem h in Player.Hands) if (h != null && h.Jammed) return true; return false; }
        }


        public int MyChargeAp { get { return HeldBreakCost(Player) + CostOf(ActionType.Charge).Ap; } }





        public int MyJamClearCost(int prefer)
        {
            foreach (int i in new[] { prefer, 1 - prefer })
            {
                HeldItem h = i >= 0 && i < Player.Hands.Length ? Player.Hands[i] : null;
                if (h != null && h.Jammed && h.Weapon != null) return ClearJamCost(h.Weapon);
            }
            return 0;
        }


        public int MeleeSneakPct(WeaponSpec w) { return MeleeSneakPctOf(Cfg, w != null ? w.SneakPlusPct : 0); }

        internal static int MeleeSneakPctOf(RulesConfig c, int plusPct) { return c.SneakMultiplier * (100 + plusPct); }





        public ActionQuote? MyThrowStartBlock(ItemKind kind)
        {
            BattleAction a = BattleAction.Throw(kind, Hero.Pos);
            a.ActorId = MyDoer(a.Type).Id;
            ActionQuote q = Quote(a);
            return q.Allowed || q.Why == "target" || q.Why == "far" || q.Why == "sight" || q.Why == "close" ? (ActionQuote?)null : q;
        }


        public List<CellCharge> MyCells { get { return Player.Cells; } }


        public int MySpareRounds(int caliber, AmmoKind kind)
        {
            int have;
            return Player.Ammo.TryGetValue(AmmoKeys.Key(caliber, kind), out have) ? Math.Max(0, have) : 0;
        }


        public bool MyCarriesRounds(int caliber, AmmoKind kind) { return Player.Ammo.ContainsKey(AmmoKeys.Key(caliber, kind)); }


        public int MySpareTotal(int caliber) { return AmmoKeys.Total(Player.Ammo, caliber); }


        public Dictionary<int, int> MyAmmoCopy() { return new Dictionary<int, int>(Player.Ammo); }


        public int MyAmmoAt(int key) { int n; Player.Ammo.TryGetValue(key, out n); return n; }


        public int MyGrenades25 { get { return Player.Grenades25; } }


        public int MyTraps { get { return Player.Traps; } }


        public bool MyLight { get { return Player.UtilityLight; } }


        public WeaponSpec MyUtilityBlade { get { return Player.UtilityBlade; } }




        public int MyArmorDur { get { return ArmorDurOf(Player); } }
        public int MyArmorMax { get { return ArmorMaxOf(Player); } }


        public bool MyArmorFixable
        {
            get { if (Player.Kit == null) return false; foreach (var p in Player.Kit.Pieces) if (p.Fixable) return true; return false; }
        }


        public bool SprintBlockedByReinforced { get { return Player.ArmorWeight == ArmorWeight.Medium; } }


        public ArmorPiece[] ArmorPiecesOf(Unit u) { return u != null && u.Kit != null ? u.Kit.CopyPieces() : new ArmorPiece[0]; }


        public ArmorWeight WeightNow(Unit u) { return u != null ? u.ArmorWeight : ArmorWeight.None; }





        public void EnemyShotArmor(Unit u, ShotPreview v, out int blocked, out int tear)
        {
            blocked = 0; tear = 0;
            Unit t = u != null ? TargetFor(u) : null;
            WeaponSpec w = u != null && u.Gun != null ? u.Gun.Weapon : null;
            if (t == null || (t.Kit == null && !HoldsShield(t)) || w == null || !v.Visible) return;
            if (v.Grenade)
            {
                Pos c = u.Intent.Card == CardKind.GrenadeShot ? v.Aim : t.Pos;
                DamageCalc g = DamageLine.Shell(this, u, t, w, v.GrenadeKind, GrenadeRawOf(v.GrenadeKind, c, t.Pos), false, v.Stand);
                blocked = Math.Max(0, g.Ceil() - AttackMath.ArmorCut(this, g, t, ArmorDefs.GrenadeStrike(GrenadePierces(v.GrenadeKind, c, t.Pos), Cfg), null));
                tear = ArmorDefs.GrenadeStrike(GrenadePierces(v.GrenadeKind, c, t.Pos), Cfg).Tear;
                return;
            }
            ArmorStrike es = EnemyStrike(u, w);
            if (v.Fan != null)
            {
                int n = PelletCount(u, w);
                DamageCalc all = DamageLine.FoePellets(this, u, w, t, n, stand: v.Stand);
                blocked = Math.Max(0, all.Ceil() - PelletArmorCut(all, n, t, es, v.From));
                tear = es.Tear * n;
                return;
            }
            DamageCalc raw = DamageLine.FoeShot(this, u, w, t, w.Shotgun ? ShotgunBand(u, v.From, t.Pos) : v.Distance, 100, HardShotPct(u), stand: v.Stand);
            blocked = Math.Max(0, raw.Ceil() - AttackMath.ArmorCut(this, raw, t, es, v.From));
            tear = es.Tear;
        }





        public int EnemyGrenadeRing(Unit u, ShotPreview v, bool center)
        {
            Unit t = u != null ? TargetFor(u) : null;
            if (t == null || !v.Grenade) return 0;
            Pos c = u.Intent.Card == CardKind.GrenadeShot ? v.Aim : t.Pos;
            Pos at = center ? c : new Pos(c.X + 1, c.Y);
            DamageCalc raw = DamageLine.Shell(this, u, t, u.Gun.Weapon, v.GrenadeKind, GrenadeRawOf(v.GrenadeKind, c, at), false, v.Stand, at);
            int cut = AttackMath.Cut(this, AttackRules.FoeGrenade.Guard, t, raw, ArmorDefs.GrenadeStrike(GrenadePierces(v.GrenadeKind, c, at), Cfg), null, AttackMath.NotPellets).Dmg;
            return AttackMath.Told(this, t, cut, ToldTo.Landed, new HitSource(u, HitFrom.Blast, true, 0));
        }




        public int EnemyGrenadeGuarded(Unit u, ShotPreview v)
        {
            Unit t = u != null ? TargetFor(u) : null;
            if (t == null || !v.Grenade || !GuardReady(t)) return 0;
            Pos c = u.Intent.Card == CardKind.GrenadeShot ? v.Aim : t.Pos;
            DamageCalc raw = DamageLine.Shell(this, u, t, u.Gun.Weapon, v.GrenadeKind, GrenadeRawOf(v.GrenadeKind, c, t.Pos), false, v.Stand);
            return Math.Max(0, AttackMath.Cut(this, AttackRules.FoeGrenade.Guard, t, raw, ArmorDefs.GrenadeStrike(GrenadePierces(v.GrenadeKind, c, t.Pos), Cfg), null, AttackMath.NotPellets).Guarded);
        }





        public int EnemyShotsAll(Unit u, ShotPreview v)
        {
            if (u == null || !v.Visible || v.Grenade || v.Fan != null || v.Shots < 2) return 0;
            int me = TargetFor(u).Id, all = 0;
            bool worse = false;
            foreach (RehearsedAttack a in FoeForecast(u)) foreach (HitForecast h in a.Hits) if (h.OnId == me) { all += h.InRowAll; worse |= h.InRowAll > h.Plain.Damage; }
            return worse ? all : 0;
        }





        public int EnemyShotGuarded(Unit u, ShotPreview v)
        {
            WeaponSpec w = u != null && u.Gun != null ? u.Gun.Weapon : null;
            Unit t = u != null ? TargetFor(u) : null;
            if (w == null || t == null || !v.Visible || v.Grenade || v.Fan != null || !GuardReady(t)) return 0;
            DamageCalc raw = DamageLine.FoeShot(this, u, w, t, w.Shotgun ? ShotgunBand(u, v.Stand, t.Pos) : v.Distance, 100, HardShotPct(u), stand: v.Stand);
            return Math.Max(0, AttackMath.Cut(this, GuardWhen.InDamage, t, raw, EnemyStrike(u, w), v.Stand, AttackMath.NotPellets).Guarded);
        }


        public int EnemyMeleeDamage(Unit u, Unit t, int damageBonus = 0) { return AttackMath.Told(this, t, EnemyMeleeCut(u, t, damageBonus).Dmg, ToldTo.Cut, new HitSource(u, HitFrom.Melee, Sweeping(u), 0)); }


        private int Owned(ref ShotPreview v, Unit u, Unit t, HitFrom from, bool area)
        {
            int cut = v.Damage;
            v.Damage = AttackMath.Told(this, t, cut, ToldTo.Cut, new HitSource(u, from, area, 0));
            v.OwnPart = v.Damage - cut;
            return v.Damage;
        }


        internal bool Sweeping(Unit u)
        {
            CardDef c = CurrentCard(u);
            return c != null ? c.Sweeps : u.Intent.Kind == IntentKind.Sweep;
        }

        internal ArmorCutResult EnemyMeleeCut(Unit u, Unit t, int damageBonus) { return AttackMath.Cut(this, AttackRules.FoeMelee.Guard, t, EnemyMeleeRaw(u, damageBonus, t), MeleeStrikeOf(u), u.Pos, AttackMath.NotPellets); }


        public DamageCalc EnemyMeleeRaw(Unit u, int damageBonus = 0, Unit t = null) { return DamageLine.FoeSwing(this, u, t ?? TargetFor(u), MeleeBase(u) + damageBonus); }


        public void EnemyMeleeArmor(Unit u, int dmgBonus, out int blocked, out int tear)
        {
            blocked = 0; tear = 0;
            Unit t = u != null ? TargetFor(u) : null;
            if (t == null || (t.Kit == null && !HoldsShield(t))) return;
            blocked = Math.Max(0, EnemyMeleeRaw(u, dmgBonus, t).Ceil() - ArmorCut(EnemyMeleeRaw(u, dmgBonus, t), t, MeleeStrikeOf(u), u.Pos));
            tear = MeleeStrikeOf(u).Tear;
        }



        public bool MyWatching { get { return WatchStance.On(Player, Round); } }

        public int MyWatchPenalty { get { return WatchStance.PenaltyNow(Player, Round, Cfg); } }

        public bool MyWatchFree { get { return WatchStance.FreeNow(Player, Round); } }

        public int MyFocusLayers { get { return HandUse.Showing(this, Player); } }
        public int MyFocusHit { get { return HandUse.FocusHit(Player.UtilityHand, MyFocusLayers); } }
        public int MyFocusCrit { get { return HandUse.FocusCrit(Player.UtilityHand, MyFocusLayers); } }

        public bool MySkillUsedUp(ActionType t)
        {
            if (t == ActionType.HandShot) return HandUse.BladeAway(this, Player);
            return t == ActionType.Charge && Player.ChargeUsed;
        }

        public bool MyHandBlade { get { return MyHandShotDamage > 0; } }
        public int MyHandShotDamage { get { return Player.UtilityHand != null ? Player.UtilityHand.ShotDmg : 0; } }
        public bool MyRetaliating { get { return Player.Retaliating; } }
        public bool MyGuarding { get { return Player.Guarding; } }




        public bool MyHasNeeds { get { return Player.Needs != null; } }


        public List<KeyValuePair<string, int>> MyNeedStates()
        {
            return Player.Needs != null ? Player.Needs.States(Cfg) : new List<KeyValuePair<string, int>>();
        }


        public bool MyDrankThisRoom { get { return Player.Intake != null && Player.Intake.RoomBooze > 0; } }


        public int MyBoozeHit { get { return Player.Intake != null ? Player.Intake.BoozeHit(Cfg) : 0; } }




        public int ClearJamCost(WeaponSpec w) { return w.FreeReload ? 0 : Cfg.CostOther; }


        public int UnderReloadCost { get { return Math.Max(0, Cfg.UnderGrenadeReloadCost); } }


        public int ThrowApCost { get { return Throwables.BaseAp(Cfg); } }


        public int TrapSetCost { get { return Cfg.TrapCost; } }
        public int TrapTakeCost { get { return Cfg.TrapTakeCost; } }


        public int FixArmorCost { get { return Cfg.ArmorFixCost; } }


        public int LockOpenCost(bool crowbar) { return (crowbar ? Cfg.LockCrowbarCost : Cfg.LockWireCost) * Cfg.CostOther; }




        public int ShutterPryAp { get { return Cfg.ShutterPryCost * Cfg.CostOther; } }
        public int ShutterSwitchAp { get { return Cfg.ShutterSwitchCost * Cfg.CostOther; } }
        public int AlarmCutAp { get { return AlarmCutApWith(Cfg); } }

        public static int AlarmCutApWith(RulesConfig c) { return c.AlarmCutCost * c.CostOther; }


        public int PopperAp { get { return Popper.Ap(Cfg); } }


        public int CaneAp { get { return CandyCane.Ap(Cfg); } }


        public List<Pos> MyPopperCells(Pos toward) { return Popper.Toward(this, Player.Pos, toward); }


        public int PourAp { get { return Cfg.CostOther; } }


        public int GrenadeShotAp { get { return Cfg.CostAttack; } }


        public int CaffeineApOf(int layers) { return layers * Cfg.CaffeineAp; }


        public static int CritPct(RulesConfig c) { return Math.Max(0, c.CritDamagePct); }
        public static string CritMulText(RulesConfig c) { return (CritPct(c) / 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }
        public string CritMul { get { return CritMulText(Cfg); } }


        public int OverflowBonusPct(WeaponSpec w, int overflow) { return overflow * Weapons.OverflowPct(Cfg, w); }
        public int OverflowPctOf(WeaponSpec w) { return Weapons.OverflowPct(Cfg, w); }


        public int RoundsPctOf(WeaponSpec w, AmmoKind k)
        {
            if (k == AmmoKind.Piercing) return ArmorDefs.PierceShown(w, k, Cfg);
            return k == AmmoKind.NonLethal ? Cfg.NonLethalDamagePct : 0;
        }


        public int CardGrenadeSide { get { return Cfg.CardGrenadeRadius * 2 + 1; } }
        public int CardSprayDeg { get { return Cfg.CardSprayHalf * 2; } }


        public int ConeShownDegOf(WeaponSpec w) { return GunGrowth.ConeShownDeg(Cfg, w); }
        public int BandMinCellsOf(WeaponSpec w) { return Cfg.Class(w.Kind).BandMinCells; }
        public int BandShotsOf(WeaponSpec w, int loaded) { return MgBand.Shots(Cfg, w, loaded / ModeOf(w).RoundsOn(w)); }
        public int KickCapOf(WeaponSpec w) { return KickCells.Cap(Cfg, w); }
        public int KickPerShotOf(WeaponSpec w) { return KickCells.PerShot(Cfg, w); }


        public CareTier CareTierOf(int care) { return Weapons.TierOf(care, Cfg); }


        public int PartTierNeed(int n) { return BodyParts.TierNeed(Cfg, n); }
        public int WoundHitLoss(Unit u) { return BodyParts.HitLoss(Cfg, u); }
        public int WoundDamageCutPct(Unit u) { return 100 - BodyParts.DamageKept(Cfg, u); }
        public int WoundCellLoss(Unit u) { return BodyParts.CellLoss(Cfg, u); }


        public int PowderDazeHitShown { get { return Substances.DazeHit(PowderDazeLevel, Cfg); } }


        public int ThrowRangeOf(ItemKind k) { return Throwables.RangeOf(k, Cfg); }
        public int ThrowApOf(ItemKind k) { return Throwables.ApOf(k, Cfg); }
        public int SmokeRoundsOf(ItemKind k) { ThrowableDef d = Throwables.Of(k); return d != null ? d.SmokeRoundsOf(Cfg) : Cfg.SmokeRounds; }
        public int CasingHandfuls { get { return Abilities.HandfulsPerThrow(Cfg); } }


        public Dictionary<string, int> ReputationOf(Incident inc) { return Economy.Reputation(new[] { inc }, Cfg); }


        public bool FledCountsForRep(Unit u) { return Cfg.FledCountsHalfKnockout && u.Identity != Identity.Target; }


        public int MyApOver { get { return ApOverOf(Player); } }

        public int ApOverOf(Unit u) { return Math.Max(0, u.AP - Cfg.ActionPoints); }


        public int PryThudCells(Pos from) { return HoodRadius(from, Cfg.NoiseRadius(Cfg.PryCrashNoise)); }





        public BreatheCut MyBreatheCut()
        {
            var r = new BreatheCut();
            Needs n = Player.Needs;
            if (n == null || n.Starving || n.Dehydrated) return r;
            int full = BreatheFull(Player), room = Math.Max(0, Math.Min(full, MyStaminaRoom));
            if (BreatheGainNow() >= room) return r;
            r.Any = true;
            r.Hungry = n.Hungry(Cfg);
            r.Thirsty = n.Thirsty(Cfg);
            if ((r.Hungry || r.Thirsty) && Cfg.BreatheGainWeak < full) { r.Weakened = true; r.Weak = Cfg.BreatheGainWeak; }
            if (n.Chewing && Cfg.ZeroChewSlotStaminaLoss > 0) r.ChewLoss = Cfg.ZeroChewSlotStaminaLoss;
            return r;
        }







        public int CardShownDamage(Unit u)
        {
            return CardDamage(u) <= 0 ? 0 : EnemyMeleeRaw(u, u.Intent.Kind == IntentKind.Charge ? Cfg.ChargeDamageBonus : 0).Ceil();
        }


        private static int KickRow(WeaponSpec w, List<StatRow> rows) { return Recoil.Applies(w) ? rows.Cut("kick") : 0; }





        private static int FoeOwnRows(in ShotPreview v)
        {
            int sum = -v.RecoilNow;
            foreach (StatRow r in v.Rows)
                if (r.Row != null && r.Row != "mag" && r.Row != "kick" && r.Row != "wound") sum += r.Value;
            return sum;
        }


        public static int FoeShotLimit(in ShotPreview v) { return v.Rows == null ? 0 : v.FirstPct - (v.Base - v.CoverPenalty - v.RangePenalty + FoeOwnRows(v)); }


        public FoeMeleeParts FoeMelee(Unit u, bool charge)
        {
            int hit = charge ? Cfg.ChargeHitBonus : 0, dmg = charge ? Cfg.ChargeDamageBonus : 0, blocked, tear;
            Unit t = TargetFor(u);
            var m = new FoeMeleeParts
            {
                Rows = new List<StatRow>(), DamageRows = new List<StatRow>(), Base = u.AttackHit, Charge = hit,
                Dodge = (int)Math.Round(DodgeTotal(t, 0)),
                Damage = EnemyMeleeDamage(u, t, dmg), DamageBase = MeleeBase(u) + dmg
            };
            int open = SwingHit(m.Base, new StatAsk(this, Ways.Melee, u, t) { Extra = hit }, m.Rows);
            open += ArmorOwed(t, ref m.Dodge, m.Rows);
            HitOdds odds = EnemyMeleeOdds(u, hit, t);
            m.Chance = odds.P; m.FirstPct = odds.A; m.DodgePct = odds.G;
            m.Limit = m.FirstPct - (open - Math.Min(0, m.Dodge));
            EnemyMeleeArmor(u, dmg, out blocked, out tear);
            m.Blocked = blocked;
            ArmorCutResult cut = EnemyMeleeCut(u, t, dmg);
            m.Guarded = Math.Max(0, cut.Guarded);
            m.OwnPart = m.Damage - cut.Dmg;
            m.Tear = tear;
            DamageLine.FoeSwing(this, u, t, m.DamageBase, rows: m.DamageRows);
            return m;
        }


        public bool StrongGun(WeaponSpec w) { return w != null && w.IsGun && (w.Grenade || Guns.Pool.TierOf(Guns.Pool.ScoreOf(w)) >= 2); }


        public int EnemyBandShotsAt(Unit u, Pos at) { return EnemyBand.Showing(u) ? EnemyBand.ShotsAt(this, u, at) : -1; }


        public WeaponSpec AimedWeaponOf(Unit u) { return u != null && u.Aimed ? WeaponInHand(u, u.AimedHand) : null; }


        public Unit BurrowBeside(Pos at)
        {
            if (Grid.Adjacent(at, Hero.Pos)) return Hero;
            foreach (Unit o in Units) if (o.IsAlly && !o.Down && Grid.Adjacent(at, o.Pos)) return o;
            return Hero;
        }


        public int HeroEquipCost(HeldItem held) { return EquipCost(Hero, held); }
        public bool HeroToolboxFree(HeldItem held) { return ToolboxFree(Hero, held); }

        public int HeroReloadCostIn(int hand)
        {
            HeldItem held = hand >= 0 && hand < Hero.Hands.Length ? Hero.Hands[hand] : null;
            if (held == null || held.Weapon == null || (!held.Weapon.IsGun && held.Weapon.Zap == ZapKind.None)) return -1;
            return ReloadCostOf(held.Weapon);
        }

        public int HeroApLack(int cost) { return Math.Max(1, cost - Hero.AP); }


        public bool AshedOf(Unit u) { return u != null && u.IsAlly && AshedState.Now(u, Round); }


        public bool HobbledOf(Unit u) { return u != null && u.HobbledRound > 0 && u.HobbledRound == Round; }


        public int PinnedState { get { return PinnedStateOf(Player); } }

        public int PinnedStateOf(Unit u) { int r = SuppressedState.ApRoundOf(u); return r == 0 ? 0 : r == Round ? 1 : r == Round + 1 ? 2 : 0; }





        public int EnemyShotShown(Unit u, CardDef c, out int shots)
        {
            shots = 1;
            if (u == null || u.Gun == null || u.Gun.Weapon == null) return 0;
            WeaponSpec w = u.Gun.Weapon;
            ShotPreview v = PreviewEnemyShot(u);
            if (v.Grenade) return v.Chance > 0 ? DamageLine.Shell(this, u, TargetFor(u), w, v.GrenadeKind, GrenadeRawOf(v.GrenadeKind, u.Pos, u.Pos), false, v.Stand).Ceil() : 0;
            shots = Math.Max(1, v.Shots);
            if (u.Intent.Card == CardKind.GunBand) shots = Math.Max(1, Math.Min(EnemyBand.FullShots(Cfg, w), u.Gun.Loaded));
            if (w.Shotgun && u.Intent.Card != CardKind.ShotgunSlug) return DamageLine.FoePellets(this, u, w, TargetFor(u), PelletCount(u, w), stand: v.Stand).Ceil();
            return DamageLine.FoeShot(this, u, w, TargetFor(u), w.Shotgun ? ShotgunBand(u, v.Stand, TargetFor(u).Pos) : v.Distance, 100, HardShotPct(u), stand: v.Stand).Ceil();
        }





        public void ArmorShown(Unit u, int dur, out int fix, out int pct)
        {
            fix = 0; pct = 0;
            if (u == null || u.Kit == null) return;
            bool now = dur == u.Kit.Dur;
            int max = Math.Max(1, u.Kit.Max);
            double f = 0, e = 0;
            foreach (ArmorPiece p in u.Kit.Pieces)
            {
                if (p.Max <= 0) continue;
                double part = now ? (double)Math.Max(0, Math.Min(p.Dur, p.Max)) / p.Max : Math.Min(1.0, (double)dur / max);
                f += p.Prot * part;
                e += p.Eff * part;
            }
            fix = (int)Math.Floor(f + 1e-6);
            pct = (int)Math.Floor(Math.Min(Cfg.ArmorEffCapPermille, e) / 10.0 + 1e-6);
        }


        public bool AlertFullAt(int level) { return level >= Cfg.AlertBarMax; }


        public bool AlertSuspectAtLevel(int level) { return level >= Cfg.AlertSuspectAt; }


        public bool AlertEnteredSuspect(int from, int to) { return !AlertSuspectAtLevel(from) && AlertSuspectAtLevel(to) && !AlertFullAt(to); }


        public bool AlertLeftSuspect(int from, int to) { return AlertSuspectAtLevel(from) && !AlertSuspectAtLevel(to); }




        public BandPlan PreviewBand(int hand, Pos a, Pos b)
        {
            List<Unit> up = StandCaptives();
            try { return MgBand.Plan(this, Player, hand, a, b); }
            finally { SeatCaptives(up); }
        }


        public bool BandWalked { get { return Player.WalkedRound == Round; } }


        internal ShotLine LineAtCell(Hitter h, WeaponSpec w, Unit u) { return LineFor(h.By, h.By.Pos, ShotOrigin(h.By, h.By.Pos, u.Pos), w, u, u.Pos, 0, StatLines.Add(Stat.Hit, AskYourShot(h, w, u, 0, 0))); }





        public string EnemyLogLine(Unit u)
        {
            if (u == null) return "";
            string head = u.Kind + "#" + u.Id + " (" + u.Pos.X + "," + u.Pos.Y + ")";
            if (u.Down) return head + " 倒下";
            string face;
            switch (u.Facing) { case Dir.Right: face = "朝右"; break; case Dir.Down: face = "朝下"; break; case Dir.Left: face = "朝左"; break; default: face = "朝上"; break; }
            string mood;
            switch (u.Mood) { case Mood.Hostile: mood = "敌意"; break; case Mood.Unaware: mood = "未发现"; break; case Mood.Challenging: mood = "喝问"; break; case Mood.Waiting: mood = "等着谈"; break; default: mood = "放行"; break; }
            string sees = "?";
            if (Player != null) { try { sees = Sees(u, Player.Pos, u.Mood == Mood.Hostile) ? "看见你" : "没看见你"; } catch (Exception) { sees = "?"; } }
            Intent it = u.Intent;
            string intent = it.Kind.ToString();
            if (it.Card != CardKind.None) intent += "/" + it.Card;
            if (it.Kind != IntentKind.None && it.Kind != IntentKind.Wait && it.Kind != IntentKind.Stunned)
                intent += " 落脚 (" + it.Dest.X + "," + it.Dest.Y + ")" + (it.TargetId > 0 ? " 目标#" + it.TargetId : "");
            return head + " " + face + " " + mood + " " + sees + " 血 " + u.Hp + "/" + u.MaxHp + (u.StunTurns > 0 ? " 晕" + u.StunTurns : "") + " 意图=" + intent;
        }
    }





    public struct ShotTaken
    {
        public int? Id;
        public int Shots, Rest, Damage, CritPermille, CritComposure;

        public bool Shared;

        public int RestPct, RestDamage;

        public int RestRaw;

        public bool All { get { return Id.HasValue && Rest == 0; } }


        public ShotPreview Left(ShotPreview v)
        {
            if (!Id.HasValue || Rest == 0) return v;
            v.Shots = Rest;
            if (RestPct > 0) { v.Chance = RestPct; v.Damage = v.HpDamage = RestDamage; }
            return v;
        }
    }





    public struct FoeMeleeParts
    {
        public int Chance, FirstPct, DodgePct, Base, Charge, Dodge, Limit;
        public int Damage, DamageBase, Blocked, Guarded, Tear;

        public int OwnPart { get; internal set; }

        public List<StatRow> Rows, DamageRows;
    }


    public struct BreatheCut
    {
        public bool Any, Hungry, Thirsty, Weakened;
        public int Weak, ChewLoss;
    }


    public enum ProvisionUse { Eat, Give }
}
