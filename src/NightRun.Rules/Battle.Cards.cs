using System;
using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        private bool _rushBase;


        private static readonly DeckDef[] DefaultDecks = CardTables.Default();




        private static readonly List<CardTables.Swap> HardSwapList = CardTables.HardSwaps();

        private static readonly List<CardTables.Swap> NormalSwapList = CardTables.NormalSwaps();

        private DeckDef[] _hardDecks, _hardFrom;
        private RunDifficulty _hardFor;
        private bool _hardBoss;





        public DeckDef DeckDefOf(DeckKind k)
        {
            if ((int)k >= FoeCards.FirstDeck) return ModFoes.Deck(k);
            if (Cfg.Decks == null) return null;
            DeckDef[] decks = Cfg.Decks;
            for (int i = 0; i < decks.Length; i++) if (decks[i].Deck == k && decks[i].SameOnAll) return decks[i];
            bool easy = NormalEasyRoom;
            if (Difficulty != RunDifficulty.Normal || easy)
            {
                if (_hardDecks == null || _hardFrom != Cfg.Decks || _hardFor != Difficulty || _hardBoss != !easy)
                {
                    _hardDecks = new DeckDef[Cfg.Decks.Length];
                    for (int i = 0; i < Cfg.Decks.Length; i++) _hardDecks[i] = CardTables.ForDifficulty(Cfg.Decks[i], Difficulty, HardSwapList, !easy, NormalSwapList);
                    _hardFrom = Cfg.Decks;
                    _hardFor = Difficulty;
                    _hardBoss = !easy;
                }
                decks = _hardDecks;
            }
            for (int i = 0; i < decks.Length; i++) if (decks[i].Deck == k) return decks[i];
            return null;
        }

        private static bool HasAmmoLeft(Unit u) { return u.Gun != null && (u.Gun.Loaded > 0 || u.SpareMags > 0 || (u.Gun2 != null && u.Gun2.Loaded > 0)); }


        public static bool IsCartel(string kind) { return EnemyDefs.Of(kind).IsCartel; }





        public DeckKind DeckFor(Unit u, out bool butt)
        {


            EnemyDef d = u.Def;
            bool gun = u.Gun != null && u.Gun.Weapon != null;
            bool ammo = gun && HasAmmoLeft(u);
            butt = gun && !ammo && !d.Pest && !d.Carrier;
            DeckKind own;
            if (d.Theirs != null && d.Theirs.OwnDeck(ammo, ref d, out own)) return own;
            FoeTier tier = FoeTiers.Of(u);
            DeckKind simple = gun && ammo && !u.Gun.Weapon.Shotgun ? tier.GunDeck : tier.MeleeDeck;
            if (simple != DeckKind.None) return simple;
            if (d.Family == EnemyFamily.Merc) return MercDeckFor(u, gun, ammo);
            if (ammo && !d.Pest && !d.Carrier && u.Gun.Weapon.Kind == GunKind.Mg && !u.Gun.Weapon.Shotgun && !u.Gun.Weapon.Grenade) return d.IsCartel ? DeckKind.CartelMg : DeckKind.MgGunman;
            DeckKind k = d.DeckFor(gun, ammo, gun && u.Gun.Weapon.Shotgun);

            if (ammo && !u.Gun.Weapon.Grenade && Cfg.Class(u.Gun.Weapon.Kind).EnemyRepeats)
            {
                DeckDef host = DeckDefOf(k);
                if (host != null && host.RepeatDeck != DeckKind.None) k = host.RepeatDeck;
            }
            return k;
        }


        public int DeckBaseMove(DeckKind k)
        {
            DeckDef d = DeckDefOf(k);
            return d != null && d.BaseMove > 0 ? d.BaseMove : 3;
        }


        public int DeckBaseDamage(DeckKind k)
        {
            DeckDef d = DeckDefOf(k);
            return d != null ? d.BaseDamage : 0;
        }





        public CardState CardsOf(Unit u)
        {
            bool butt;
            DeckKind k = DeckFor(u, out butt);
            CardState s = u.Cards;
            if (s == null) { s = new CardState { Deck = k, Butt = butt }; u.Cards = s; }
            else if (s.Deck != k || s.Butt != butt) { s.Deck = k; s.Butt = butt; s.Pile.Clear(); s.Drawn = 0; s.DrawnRound = 0; }
            return s;
        }


        private List<int> FullDeck(Unit u, CardState s)
        {
            var list = new List<int>();
            DeckDef d = DeckDefOf(s.Deck);
            if (d != null)
            {
                foreach (CardDef c in d.Cards) for (int i = 0; i < c.Count; i++) list.Add((int)c.Kind);
                int locks = !Boss && !MercReturnRoom && Difficulty == RunDifficulty.Normal && Cfg.NormalRoomLockCount >= 0 ? Cfg.NormalRoomLockCount : Cfg.CardLockCount;
                if (d.AddsLocks) for (int i = 0; i < locks; i++) list.Add((int)CardKind.LockOn);
            }
            if (u != null && u.LedgerBoss) for (int i = 0; i < Cfg.LedgerLeverCards; i++) list.Add((int)CardKind.CartelLever);
            if (u != null && u.LedgerBoss && Difficulty != RunDifficulty.Normal)
            {
                for (int i = 0; i < Cfg.LedgerOpenCards; i++) list.Add((int)CardKind.CartelOpen);
                for (int i = 0; i < Cfg.LedgerPushCards; i++) list.Add((int)CardKind.CartelPush);
            }
            for (int i = 0; i < s.Flees; i++) list.Add((int)CardKind.Flee);
            return list;
        }


        public List<CardKind> DeckList(Unit u)
        {
            var l = new List<CardKind>();
            foreach (int k in FullDeck(u, CardsOf(u))) l.Add((CardKind)k);
            return l;
        }


        public CardDef CardDefOf(DeckKind deck, CardKind k)
        {
            DeckDef d = DeckDefOf(deck);
            bool theirs = (int)deck >= FoeCards.FirstDeck;
            if (theirs && d != null) foreach (CardDef c in d.Cards) if (c.Kind == k) return c;
            if (k == CardKind.Flee || k == CardKind.Butt || k == CardKind.LockOn || k == CardKind.CartelLever || k == CardKind.CartelOpen || k == CardKind.CartelPush || k == CardKind.GrenadeShot || k == CardKind.Relocate || k == CardKind.ShelfTip || k == CardKind.Walk)
            {
                CardDef s = CardTables.Special(k, Cfg, d);
                return theirs && k != CardKind.GrenadeShot && k != CardKind.Walk ? FoeCards.Fit(s, null) : s;
            }
            if (d != null) foreach (CardDef c in d.Cards) if (c.Kind == k) return c;

            if (Cfg.Decks != null) foreach (DeckDef o in Cfg.Decks) foreach (CardDef c in o.Cards) if (c.Kind == k) return theirs ? FoeCards.Fit(c, o) : c;

            foreach (DeckDef o in DefaultDecks) foreach (CardDef c in o.Cards) if (c.Kind == k) return theirs ? FoeCards.Fit(c, o) : c;
            return theirs ? SwapCard(d, k) : null;
        }


        private static CardDef SwapCard(DeckDef d, CardKind k)
        {
            foreach (List<CardTables.Swap> l in new[] { HardSwapList, NormalSwapList })
                foreach (CardTables.Swap w in l)
                    if (w.New != null && w.New.Kind == k) return FoeCards.Fit(w.New, System.Linq.Enumerable.FirstOrDefault(DefaultDecks, o => o.Deck == w.Deck), d);
            return null;
        }


        public CardDef CurrentCard(Unit u)
        {
            if (u == null || u.Intent.Card == CardKind.None) return null;
            DeckKind deck = u.Cards != null ? u.Cards.Deck : DeckKind.None;
            if (u.Cards != null && u.Cards.WindUp == (int)u.Intent.Card && u.Def.Theirs != null)
            {
                CardDef held = u.Def.Theirs.HeldOver(deck, u.Intent.Card);
                if (held != null && held.IsGun) return held;
            }
            CardDef shown = CardDefOf(deck, u.Intent.Card);
            return shown == null && u.Def.Theirs != null ? SwapCard(DeckDefOf(deck), u.Intent.Card) : shown;
        }


        public bool CardSwings(Unit u)
        {
            if (CardDamage(u) > 0) return true;
            CardDef c = CurrentCard(u);
            return c != null && c.Damage > 0;
        }


        public int CardMove(Unit u) { return CardMove(u, CurrentCard(u)); }

        public int CardMove(Unit u, CardDef c)
        {
            if (c == null) return MoveOf(u);
            if (c.Move <= 0) return 0;
            DeckKind deck = u.Cards != null ? u.Cards.Deck : DeckKind.ThiefPipe;
            int cells = u.MoveCells + c.Move - DeckBaseMove(deck);
            return CellsOf(u, Ways.CardWalk, cells, c);
        }


        public int CardDamage(Unit u) { return CardDamage(u, CurrentCard(u)); }

        public int CardDamage(Unit u, CardDef c)
        {
            if (c == null) return u.AttackDamage;
            if (c.Damage <= 0) return 0;
            if (u.Cards != null && u.Cards.Butt) return Cfg.GunmanButtDamage;
            int nudka = NudkaOn(u, c) ? Cfg.UseNudkaDamage : 0;
            if (c.DamageAbs) return c.Damage + nudka;
            DeckKind deck = u.Cards != null ? u.Cards.Deck : DeckKind.ThiefPipe;
            return Math.Max(0, u.AttackDamage + c.Damage - DeckBaseDamage(deck)) + nudka;
        }


        internal int MeleeBase(Unit u)
        {
            CardDef c = CurrentCard(u);

            if (c == null || c.IsGun || c.Damage <= 0) return (u.Cards != null && u.Cards.Butt) ? Cfg.GunmanButtDamage : u.AttackDamage;
            return CardDamage(u, c);
        }


        public int CardHitBonus(Unit u) { return CardOwnHit(u) - NudkaHitCut(u); }


        internal int CardOwnHit(Unit u)
        {
            CardDef c = CurrentCard(u);
            return c == null ? 0 : c.HitBonus;
        }


        public int CardBleed(Unit u)
        {
            CardDef c = CurrentCard(u);
            ModCard m = c != null ? ModCards.Of(c.Kind) : null;
            if (m != null && m.Bleed != null) return m.Bleed.Value;
            return c != null && (c.Fx & CardFx.Bleed) != 0 ? 100 : u.AttackBleedChance;
        }


        public bool CardCone(Unit u, out Pos from, out Pos toward, out int half)
        {
            from = u.Intent.From; toward = u.Intent.PlanAt; half = 0;
            CardDef c = CurrentCard(u);
            if (c == null || !u.Intent.HasPlanAt) return false;
            if (u.Intent.Kind == IntentKind.Unleash) return false;
            if (c.Mode == CardMode.Semi || c.Mode == CardMode.Flee) { half = c.IsGun ? Cfg.CardConeGun : Cfg.CardConeMelee; return c.Mode == CardMode.Semi; }
            if (c.Kind == CardKind.ScavJunk) { half = Cfg.CardConeMelee; return true; }
            return false;
        }


        public static bool InCone(Pos from, Pos toward, Pos c, int halfDeg)
        {
            if (c == from) return true;
            double vx = c.X - from.X, vy = c.Y - from.Y, wx = toward.X - from.X, wy = toward.Y - from.Y;
            double nv = Math.Sqrt(vx * vx + vy * vy), nw = Math.Sqrt(wx * wx + wy * wy);
            if (nw == 0) return true;
            return (vx * wx + vy * wy) / (nv * nw) >= Math.Cos(halfDeg * Math.PI / 180.0) - 1e-9;
        }


        private bool BlockedButYou(Pos q)
        {
            if (ClosedDoorAt(q) || AlarmBlocks(q)) return true;
            Unit o = UnitAt(q);
            return o != null && !o.IsAlly;
        }


        private Func<Pos, bool> BlockedFor(Unit target, Pos playerAt)
        {
            if (playerAt == target.Pos) return _occupied;
            return q =>
            {
                if (q == playerAt || ClosedDoorAt(q) || AlarmBlocks(q)) return true;
                Unit o = UnitAt(q);
                return o != null && o != target;
            };
        }


        private static Unit MovedAway(Unit target, Pos at) { return at == target.Pos ? null : target; }









        public Pos CardLanding(Unit u, Pos playerAt, out bool reaches)
        {
            CardDef c = CurrentCard(u);
            reaches = false;
            if (c == null) return u.Pos;
            int half = CardHalf(c);
            Pos at = LandingCore(u, CardMove(u, c), half, u.Intent.From, u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt, playerAt, out reaches);
            Pos flank;
            if (reaches && c.Kind == CardKind.RatFlank && FlankLanding(u, CardMove(u, c), half, u.Intent.From, u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt, playerAt, out flank)) at = flank;
            FoeOrders.Land(this, u, c, playerAt, ref at, ref reaches);
            int steps = 0;
            Trap trap = TrapOnPath(u, u.Pos, at, CardMove(u, c), ref steps);
            if (trap != null) { reaches = false; return trap.Pos; }
            Trap foeTrap = FoeTrapOnPath(u, u.Pos, at, CardMove(u, c), ref steps);
            if (foeTrap != null) { reaches = false; return foeTrap.Pos; }
            return at;
        }


        private int CardHalf(CardDef c) { return c.Mode != CardMode.Semi && c.Mode != CardMode.Flee ? -1 : c.IsGun ? Cfg.CardConeGun : Cfg.CardConeMelee; }


        internal StopArea CardStops(Unit u, CardDef c, Pos from, Pos toward, Pos playerAt) { return StopCells(u, CardMove(u, c), CardHalf(c), from, toward, playerAt); }


        internal Func<Pos, bool> CardHitsFrom(Unit u, CardDef c, Pos playerAt) { return c.IsGun ? FiresFrom(u, playerAt) : q => Grid.Adjacent(q, playerAt); }


        private Func<Pos, bool> FiresFrom(Unit u, Pos playerAt)
        {
            Unit ign = MovedAway(TargetFor(u), playerAt);
            bool minHit = u.Intent.MinHit;
            string gwhy;
            return q => CanShoot(u, q, playerAt, ign) && PelletsReach(u, q, playerAt) && (!u.Gun.Weapon.Grenade || GrenadeReach(q, playerAt, u.Gun.Rounds, out gwhy)) && (!minHit || EnemyShotChance(u, q, playerAt, 0) >= Cfg.EnemyLowHitPct);
        }





        internal StopArea StopCells(Unit u, int move, int half, Pos from, Pos toward, Pos playerAt)
        {
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(TargetFor(u), playerAt)), move, null);
            EnemyBand.Mask(this, u, dist);
            return new StopArea(Grid, dist, half, from, toward);
        }


        internal Pos LandingCore(Unit u, int move, int half, Pos from, Pos toward, Pos playerAt, out bool reaches)
        {
            StopArea stop = StopCells(u, move, half, from, toward, playerAt);
            int[] dist = stop.Dist;
            int best = -1, bestD = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (!stop.Has(i)) continue;
                Pos c = Grid.At(i);
                if (!Grid.Adjacent(c, playerAt)) continue;
                if (dist[i] < bestD) { best = i; bestD = dist[i]; }
            }
            if (best >= 0)
            {
                Pos flank;
                reaches = true;
                if (FlankCell(u, dist, playerAt, q => half < 0 || InCone(from, toward, q, half), out flank)) return flank;
                return Grid.At(best);
            }


            int[] toYou = PathToYou(u, playerAt);
            int near = -1, nearC = int.MaxValue, nearD = int.MaxValue;
            bool byPath = toYou[Grid.Index(u.Pos)] >= 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (!stop.Has(i)) continue;
                Pos c = Grid.At(i);
                int ch = byPath ? toYou[i] : Cheb(c, playerAt);
                if (ch < 0) continue;
                if (ch < nearC || (ch == nearC && dist[i] < nearD)) { near = i; nearC = ch; nearD = dist[i]; }
            }
            reaches = false;

            CardDef curCard = CurrentCard(u);
            if (Knows(u, FoeHabit.Hide) && !(curCard != null && curCard.IsGun))
            {
                int hid = -1, hidC = int.MaxValue, hidD = int.MaxValue;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (!stop.Has(i)) continue;
                    Pos c = Grid.At(i);
                    if (CanSee(playerAt, c)) continue;
                    int ch = byPath ? toYou[i] : Cheb(c, playerAt);
                    if (ch < 0) continue;
                    if (ch < hidC || (ch == hidC && dist[i] < hidD)) { hid = i; hidC = ch; hidD = dist[i]; }
                }
                if (hid >= 0) return Grid.At(hid);
            }



            int here = byPath ? toYou[Grid.Index(u.Pos)] : -1;
            if (half >= 0 && byPath && here > Grid.Distance(u.Pos, playerAt) && (near < 0 || nearC >= here))
            {
                int alt = -1, altC = here, altD = int.MaxValue;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] <= 0 || toYou[i] < 0) continue;
                    if (Grid.Adjacent(Grid.At(i), playerAt)) continue;
                    if (toYou[i] < altC || (toYou[i] == altC && alt >= 0 && dist[i] < altD)) { alt = i; altC = toYou[i]; altD = dist[i]; }
                }
                if (alt >= 0) return Grid.At(alt);
            }
            return near >= 0 ? Grid.At(near) : u.Pos;
        }






        public List<Pos> CardReach(Unit u)
        {
            var list = new List<Pos>();
            CardDef c = CurrentCard(u);
            if (c == null || u.Intent.Kind == IntentKind.WindUp) return list;
            if (u.Intent.Kind == IntentKind.Unleash) return list;
            if (c.Mode != CardMode.Semi && c.Mode != CardMode.Lock && c.Mode != CardMode.Flee) return list;
            bool cone = c.Mode != CardMode.Lock;
            int half = c.IsGun ? Cfg.CardConeGun : Cfg.CardConeMelee;
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedButYou), CardMove(u, c), null);
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos q = Grid.At(i);
                if (cone &&!InCone(u.Intent.From, u.Intent.PlanAt, q, half)) continue;
                list.Add(q);
            }
            return list;
        }


        public List<Pos> CardThreat(Unit u)
        {
            List<Pos> reach = CardReach(u);
            CardDef c = CurrentCard(u);
            if (c == null || c.IsGun || c.Mode == CardMode.Flee || c.Kind == CardKind.Snatch) return reach;
            return Ring(reach);
        }


        private List<Pos> Ring(List<Pos> cells)
        {
            var seen = new HashSet<int>();
            var list = new List<Pos>();
            foreach (Pos q in cells) if (seen.Add(Grid.Index(q))) list.Add(q);
            foreach (Pos q in cells)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Pos n = new Pos(q.X + dx, q.Y + dy);
                        if (!Grid.Walkable(n) || !seen.Add(Grid.Index(n))) continue;
                        list.Add(n);
                    }
            return list;
        }







        public List<Pos> ZoneCells(Unit u)
        {
            if (u.Intent.Kind != IntentKind.Zone) return new List<Pos>();
            if (u.Intent.Card == CardKind.GrenadeShot) return GrenadeLockCells(u);
            if (u.Intent.Card == CardKind.GunBand) return EnemyBand.Cells(u);
            if (ModCards.Of(u.Intent.Card) != null) return ModCardPlay.Cells(u);
            List<Pos> merc = MercZoneCells(u);
            if (merc != null) return merc;
            List<Pos> pin = PinCells(u);
            if (pin != null) return pin;
            List<Pos> hard = HardZoneCells(u);
            if (hard != null) return hard;
            if (u.Intent.Card == CardKind.ScavJunk) return JunkCells(u.Intent.From, u.Intent.PlanAt);
            if (u.Intent.Card == CardKind.Volley) return Square(u.Intent.PlanAt, Cfg.CardVolleyRadius);
            if (u.Intent.Card == CardKind.ShotgunBlast) return ShotgunFan(u, u.Intent.From, u.Intent.PlanAt);
            if (u.Intent.Card == CardKind.GunFlash || u.Intent.Card == CardKind.CartelPowder) return Square(u.Intent.PlanAt, 1);
            return new List<Pos>();
        }





        public List<Pos> ShotgunFan(Unit u, Pos stand, Pos aim)
        {
            Pos origin = ShotOrigin(u, stand, aim);
            List<Pos> fan = ShotgunCells(stand, origin, aim, u.Gun.Weapon);

            if (fan.Count > 0 && fan[0] == aim && !Grid.LineOfSight(origin, aim, ClosedDoorAt)) fan.RemoveAt(0);
            return fan;
        }

        private List<Pos> JunkCells(Pos from, Pos toward)
        {
            var list = new List<Pos>();
            int r = Cfg.CardJunkMax;
            for (int y = from.Y - r; y <= from.Y + r; y++)
                for (int x = from.X - r; x <= from.X + r; x++)
                {
                    Pos c = new Pos(x, y);
                    if (!Grid.Walkable(c)) continue;
                    int d = Cheb(from, c);
                    if (d < Cfg.CardJunkMin || d > Cfg.CardJunkMax) continue;
                    if (InCone(from, toward, c, Cfg.CardConeMelee)) list.Add(c);
                }
            return list;
        }

        private List<Pos> Square(Pos center, int r)
        {
            var list = new List<Pos>();
            for (int y = center.Y - r; y <= center.Y + r; y++)
                for (int x = center.X - r; x <= center.X + r; x++)
                {
                    Pos c = new Pos(x, y);
                    if (Grid.Walkable(c)) list.Add(c);
                }
            return list;
        }




        public List<Pos> WindUpCells(Unit u)
        {
            if (u.Cards == null || u.Cards.WindUp == 0 || u.Cards.WindUpCells == null) return new List<Pos>();
            return new List<Pos>(u.Cards.WindUpCells);
        }


        internal List<Pos> ComputeWindUp(Unit u, CardDef c, Pos playerAt)
        {
            var list = new List<Pos>();
            List<Pos> mercArea = MercWindUp(u, c, playerAt);
            if (mercArea != null) return mercArea;
            switch (UnleashAs(c))
            {
                case CardKind.ShotgunSlug:
                    list = SlugLine(u.Pos, playerAt);
                    break;
                case CardKind.Stab:
                case CardKind.ThiefHamstring:
                {
                    int r = Cfg.CardStabRings;
                    for (int y = u.Pos.Y - r; y <= u.Pos.Y + r; y++)
                        for (int x = u.Pos.X - r; x <= u.Pos.X + r; x++)
                        {
                            Pos q = new Pos(x, y);
                            if (q != u.Pos && Grid.Walkable(q)) list.Add(q);
                        }
                    break;
                }
                case CardKind.MeatCrush:
                case CardKind.CartelDrug:
                {

                    Unit target = TargetFor(u);
                    int[] dist = Grid.Flood(u.Pos, q => q != playerAt && (ClosedDoorAt(q) || AlarmBlocks(q) || (UnitAt(q) != null && UnitAt(q) != target)), CardMove(u, c), null);
                    var reach = new List<Pos>();
                    for (int i = 0; i < dist.Length; i++) if (dist[i] >= 0) reach.Add(Grid.At(i));
                    list = Ring(reach);
                    break;
                }
                case CardKind.Spray:
                {
                    int r = Cfg.CardSprayCells;
                    for (int y = u.Pos.Y - r; y <= u.Pos.Y + r; y++)
                        for (int x = u.Pos.X - r; x <= u.Pos.X + r; x++)
                        {
                            Pos q = new Pos(x, y);
                            if (q == u.Pos || !Grid.Walkable(q)) continue;
                            if (Grid.RangeCells(u.Pos, q) > r || !InCone(u.Pos, playerAt, q, Cfg.CardSprayHalf)) continue;
                            if (CanSee(u.Pos, q)) list.Add(q);
                        }
                    break;
                }
                case CardKind.ShotgunDouble:
                    list = ShotgunFan(u, u.Pos, playerAt);
                    break;
                case CardKind.Haymaker:
                    list = HaymakerCells(u.Pos);
                    break;
            }
            return list;
        }


        public bool UltimateBusy(Unit except)
        {
            foreach (Unit o in Units)
            {
                if (o == except || o.IsAlly || o.Down || o.Cards == null) continue;
                if (o.Cards.WindUp == (int)CardKind.Haymaker) continue;
                if (o.Cards.WindUp != 0 && o.Cards.WindUpRound >= Round - 1) return true;
            }
            return false;
        }


        internal void BreakWindUp(Unit u, bool missed = false)
        {
            PinRules.Forget(u);
            if (u.Cards == null || u.Cards.WindUp == 0) return;
            Emit(EventType.WindUpBroken, u.Id, missed ? 1 : 0, u.Cards.WindUp, u.Pos, u.Pos);
            u.Cards.WindUp = 0;
            u.Cards.WindUpCells = null;
            Tape?.Retake(this);
        }


        public bool IsNumb(Unit u) { return u != null && u.Cards != null && u.Cards.NumbUntil > 0 && Round <= u.Cards.NumbUntil; }


        public bool IsShielded(Unit u) { return u != null && u.Cards != null && u.Cards.Shielded; }


        public int CardCut(Unit t)
        {
            return t == null || t.IsAlly ? 0 : DefenseSheets.CardCut(this, t);
        }


        public bool Hobbled { get { return Player != null && Player.HobbledRound > 0 && Player.HobbledRound == Round; } }




        public static int ItemPrice(ItemKind k)
        {
            string id;
            switch (k)
            {
                case ItemKind.BasicBandage: id = "bandage_item"; break;
                case ItemKind.HemoBandage: id = "hemostatic_bandage_item"; break;
                case ItemKind.OintmentBandage: id = "topical_bandage_item"; break;
                case ItemKind.SmellingSalts: id = "smelling_salt"; break;
                case ItemKind.Food: id = "cup_noodle"; break;
                case ItemKind.Water: id = SiteLoot.WaterBottle; break;
                case ItemKind.BloodBag: id = "blood_bag"; break;
                case ItemKind.Caffeine: id = "caffeine_pill"; break;
                case ItemKind.RubbingAlcohol: id = "rubbing_alcohol"; break;
                case ItemKind.Salve: id = "salve"; break;
                case ItemKind.SurgeryKit: id = "surgery_tool"; break;
                case ItemKind.Phagimycin: id = "phagimycin_pill"; break;
                case ItemKind.Naloxone: id = "pure_white_injector"; break;
                case ItemKind.BlueBlood: id = "blue_blood_bag"; break;
                case ItemKind.Immunivax: id = "large_purple_injector"; break;
                case ItemKind.RedBeer: id = "red_beer"; break;
                case ItemKind.Nudka: id = "nudka"; break;
                case ItemKind.Cigarettes: id = "packet_red_cigarette"; break;
                case ItemKind.DreamDust: id = "dream_dust"; break;
                case ItemKind.Oxymo: id = "pink_injector"; break;
                case ItemKind.FantaPill: id = "fanta_pill"; break;
                case ItemKind.Nomore: id = "pink_alt_injector"; break;
                case ItemKind.ZeroChew: id = "zerochew"; break;
                case ItemKind.SkinGraft: id = "tilapia_skin_graft"; break;
                case ItemKind.MedicalRoe: id = "graft_tilapia_roe"; break;
                case ItemKind.CommonMedical: id = "common_medical"; break;
                case ItemKind.RestrictedMedical: id = "restricted_medical"; break;
                default: { ThrowableDef t = Throwables.Of(k); id = t != null ? t.ItemId : null; } break;
            }
            int p = id == null ? -1 : SiteLoot.Price(id);
            if (p <= 0) p = ItemKinds.Def(k).Price;
            return p > 0 ? p : 1;
        }


        public System.Func<int, bool> StealFilter;


        public int StealTarget() { return StealTarget(Hero); }


        public int StealTarget(Unit victim)
        {
            int best = -1, bestP = -1;
            if (!AllyRules.Robbable(this, victim)) return best;
            for (int k = 0; k < victim.Items.Length && k < ItemKinds.Count; k++)
            {
                if (IsYou(victim) && StealFilter != null && !StealFilter(k)) continue;
                if (victim.Items[k] <= 0 || k == (int)ItemKind.Junk || k == (int)ItemKind.Casing || ItemKinds.ModThrowSlot((ItemKind)k) >= 0) continue;
                int p = ItemPrice((ItemKind)k);
                if (p > bestP) { best = k; bestP = p; }
            }
            return best;
        }


        public List<KeyValuePair<int, int>> StolenDrops()
        {
            var list = new List<KeyValuePair<int, int>>();
            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Panicked || (u.Down && !u.Escaped)) && u.Stolen >= 0) list.Add(new KeyValuePair<int, int>(u.Id, u.Stolen));
            return list;
        }




        internal Battle PlanningCopy()
        {
            Battle c = Clone(_rng.State);
            c._alert.SetState(_alert.State);
            c._trait.SetState(_trait.State);
            return c;
        }






        internal void PlanCard(Unit u, HashSet<int> claimed)
        {
            if (u.Panicked) { PlanPanic(u, claimed); return; }
            CardState s = CardsOf(u);
            if (FleeEligible(u) && !s.FleeAlone && AloneHostile(u)) { s.FleeAlone = true; AddFlee(u, Cfg.CardFleeOnAlone); }
            if (s.WindUp != 0)
            {
                if (s.WindUpRound == Round - 1) { PlanUnleash(u, s); return; }
                if (s.WindUpRound != Round) { s.WindUp = 0; s.WindUpCells = null; }
                else if (HoldSwarm(u, s)) return;
            }
            if (!u.Grudge && (u.Stolen >= 0 || u.Grabbed != null)) { ApplyCard(u, CardKind.Flee, claimed); return; }
            if (!Rooted(u) && ApplyRoomCard(u, claimed)) return;
            DeckDef d = DeckDefOf(s.Deck);
            CardKind baseCard = d != null ? d.Base : CardKind.Pursue;
            CardKind k;
            if (s.DrawnRound == Round && s.Drawn != 0)
            {
                k = (CardKind)s.Drawn;
                if (k != CardKind.Flee && !Usable(u, k) && !(s.WindUp == (int)k && s.WindUpRound == Round) && !(k == CardKind.GunBand && EnemyBand.LockedThisRound(this, s)) && !ModCardPlay.Locked(this, s, k) && !ReckonDrawn(u)) k = baseCard;
                if (k != CardKind.Flee && !LegsAllow(u, k)) k = baseCard;
            }
            else if (_rushBase) k = baseCard;
            else
            {
                k = Draw(u, s, baseCard, claimed);
                s.Drawn = (int)k;
                s.DrawnRound = Round;
            }
            ApplyCard(u, k, claimed);
        }


        private CardKind Draw(Unit u, CardState s, CardKind baseCard, HashSet<int> claimed)
        {
            if (s.Pile.Count == 0) s.Pile = FullDeck(u, s);
            int at;
            CardKind k = DrawFrom(u, s, out at);
            if (k == CardKind.None)
            {

                s.Pile = FullDeck(u, s);
                k = DrawFrom(u, s, out at);
            }
            bool none = k == CardKind.None || OnlyIdleDrug(u, s, k);
            return FoeOrders.Drawn(this, u, s, none ? baseCard : k, none ? -1 : at, claimed);
        }





        private bool OnlyIdleDrug(Unit u, CardState s, CardKind k)
        {
            CardDef c = CardDefOf(s.Deck, k);
            if (c == null || UnleashAs(c) != CardKind.CartelDrug) return false;
            Pos at = TargetFor(u).Pos;
            if (ComputeWindUp(u, c, at).Contains(at)) return false;
            foreach (int other in FullDeck(u, s))
                if ((CardKind)other != k && CanDraw(u, (CardKind)other)) return false;
            return true;
        }


        private CardKind DrawFrom(Unit u, CardState s, out int at)
        {
            at = -1;
            int n = s.Pile.Count;
            var order = new List<int>(n);
            for (int i = 0; i < n; i++) order.Add(i);
            for (int left = n; left > 0; left--)
            {
                int j = _rng.Next(left);
                int idx = order[j];
                order[j] = order[left - 1];
                CardKind k = (CardKind)s.Pile[idx];
                if (!CanDraw(u, k)) continue;
                s.Pile.RemoveAt(idx);
                at = idx;
                return k;
            }
            return CardKind.None;
        }


        public bool CanDraw(Unit u, CardKind k) { return Usable(u, k) && !Wasted(u, k) && LegsAllow(u, k); }


        private bool LegsAllow(Unit u, CardKind k)
        {
            if (!Rooted(u)) return true;
            CardDef c = CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.None, k);
            return c == null || !c.Walks;
        }





        private bool Wasted(Unit u, CardKind k)
        {
            CardDef c = CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.None, k);
            if (c == null) return false;
            Pos at = TargetFor(u).Pos;
            switch (UnleashAs(c))
            {
                case CardKind.Haymaker: return !HaymakerCells(u.Pos).Contains(at);
                case CardKind.ScavJunk: return !CanSee(u.Pos, at) || !JunkCells(u.Pos, at).Contains(at);
                case CardKind.Spray: return !CanShoot(u, u.Pos, at) || !ComputeWindUp(u, c, at).Contains(at);
                case CardKind.Stab:
                case CardKind.ShotgunDouble:
                case CardKind.MeatCrush: return !ComputeWindUp(u, c, at).Contains(at);
                case CardKind.Hesitate: return !CouldHitThisTurn(u);
            }
            return false;
        }


        private bool CouldHitThisTurn(Unit u)
        {
            Unit p = TargetFor(u);
            Pos at = p.Pos;
            DeckDef def = u.Cards != null ? DeckDefOf(u.Cards.Deck) : null;
            DeckAim aim = def != null ? def.Aim : DeckAim.Melee;
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(p, at)), MoveOf(u), null);
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos q = Grid.At(i);
                if (aim == DeckAim.Shotgun ? ShotgunFan(u, q, at).Contains(at) && PelletsReach(u, q, at) && CanShoot(u, q, at) : aim == DeckAim.Gun ? CanShoot(u, q, at) : Grid.Adjacent(q, at)) return true;
            }
            return false;
        }


        public static int NoTakeRounds = 1;






        public bool Usable(Unit u, CardKind k)
        {
            CardDef c = CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.None, k);
            if (c == null) return false;
            if ((c.Fx & (CardFx.Steal | CardFx.Disarm | CardFx.Pilfer)) != 0 && Round <= NoTakeRounds) return false;
            Unit p = TargetFor(u);
            bool hardOk;
            if (k == CardKind.GunBand) return EnemyBand.Usable(this, u);
            if (k == CardKind.CaptainReckon) return ReckonUsable(u);
            ModCard theirs = ModCards.Of(k);
            if (theirs != null) return ModCardPlay.Usable(this, u, theirs);
            if (MercUsable(u, k, c, out hardOk)) return hardOk;
            if (HardUsable(u, k, c, out hardOk)) return hardOk;
            if (NormalUsable(u, k, c, out hardOk)) return hardOk;
            if (c.IsGun && (u.Gun == null || u.Gun.Weapon == null)) return false;
            switch (c.Mode)
            {
                case CardMode.Sweep: if (!Grid.Adjacent(u.Pos, p.Pos)) return false; break;
                case CardMode.Charge: { Dir dir; if (!ChargeLine(u, out dir)) return false; break; }
                case CardMode.Zone:
                    if (k == CardKind.ScavJunk && JunkCells(u.Pos, p.Pos).Count == 0) return false;

                    if (k == CardKind.ShotgunBlast && (!CanShoot(u, u.Pos, p.Pos) || !ShotgunFan(u, u.Pos, p.Pos).Contains(p.Pos) || !PelletsReach(u, u.Pos, p.Pos))) return false;

                    if (k == CardKind.Volley && !CanShoot(u, u.Pos, p.Pos)) return false;
                    break;
                case CardMode.Ultimate:
                    if (UltimateBusy(u)) return false;
                    if (k == CardKind.Spray && (u.Gun == null || u.Gun.Loaded + u.SpareMags * u.Gun.Weapon.Magazine < Cfg.CardSprayNeed)) return false;
                    if (k == CardKind.ShotgunDouble && (u.Gun == null || u.Gun.Loaded + u.SpareMags * u.Gun.Weapon.Magazine < Math.Max(1, c.Shots))) return false;
                    if (k == CardKind.ShotgunDouble && !PelletsReach(u, u.Pos, p.Pos)) return false;
                    break;
                case CardMode.Still:
                    if (k == CardKind.ScavTruce && p.Items[(int)ItemKind.Food] <= 0 && p.Items[(int)ItemKind.Water] <= 0) return false;
                    if (k == CardKind.CartelShutter && !ShutterUsable(u)) return false;
                    if (k == CardKind.CartelOpen && CommandDoor(u) == null) return false;
                    if (k == CardKind.CartelPush && !PushUsable(u)) return false;
                    if (k == CardKind.CartelLever && !LeverUsable(u)) return false;
                    break;
            }
            if ((c.Fx & CardFx.Steal) != 0)
            {
                if (u.Stolen >= 0 || StealTarget(p) < 0) return false;
                bool reaches;
                LandingCore(u, CardMove(u, c), Cfg.CardConeMelee, u.Pos, p.Pos, p.Pos, out reaches);
                if (!reaches) return false;
            }
            if ((c.Fx & CardFx.Rally) != 0 && !OtherCartel(u)) return false;
            if (!HardGunUsable(u, k, c)) return false;
            return true;
        }




        private bool ShutterUsable(Unit u) { return CartelShutterUsable(u, ShutterMove(u)); }


        private int ShutterMove(Unit u) { return CardMove(u, CardDefOf(u.Cards != null ? u.Cards.Deck : DeckKind.None, CardKind.CartelShutter)); }

        private bool OtherCartel(Unit u)
        {
            foreach (Unit o in Units) if (o != u && !o.IsAlly && !o.Down && !o.Panicked && IsCartel(o.Kind) && o.Mood == Mood.Hostile) return true;
            return false;
        }


        private bool ChargeLine(Unit u, out Dir dir)
        {
            dir = Dir.Right;
            Pos from = u.Pos, to = TargetFor(u).Pos;
            if (ChargeOf(u) <= 0) return false;
            if (from.X != to.X && from.Y != to.Y) return false;
            if (from == to) return false;
            dir = DirUtil.Toward(from, to, Dir.Right);
            Pos v = DirUtil.ToVec(dir);
            int gap = 0;
            for (Pos c = from + v; c != to; c = c + v)
            {
                gap++;
                if (!Grid.Walkable(c) || IsOccupied(c)) return false;
            }
            gap++;
            return gap >= u.ChargeMinDist && gap <= ChargeOf(u);
        }


        private bool FleeEligible(Unit u) { return u != null && !u.IsAlly && !u.Pest && !u.Panicked && !HoldsFirm(u) && !Enemies.IsCarrier(u.Kind); }


        private bool AloneHostile(Unit u)
        {
            foreach (Unit o in Units)
                if (o != u && !o.IsAlly && !o.Down && !o.Pest && !o.Panicked && o.Mood == Mood.Hostile) return false;
            return true;
        }


        private void AddFlee(Unit u, int n)
        {
            if (n <= 0) return;
            CardState s = CardsOf(u);
            if (s.Pile.Count == 0) { s.Flees += n; s.Pile = FullDeck(u, s); }
            else
            {
                s.Flees += n;
                for (int i = 0; i < n; i++) s.Pile.Add((int)CardKind.Flee);
            }
            Emit(EventType.FleeShuffled, u.Id, 0, n, u.Pos, u.Pos);
        }


        private void CardsOnHpLoss(Unit t)
        {
            if (!FleeEligible(t) || t.Down || t.Hp <= 0 || t.Mood != Mood.Hostile) return;
            if (t.Hp * 2 >= t.MaxHp) return;
            CardState s = CardsOf(t);
            if (s.FleeHalf) return;
            s.FleeHalf = true;
            AddFlee(t, Cfg.CardFleeOnHalf);
        }


        internal void ApplyCard(Unit u, CardKind k, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            CardDef c = CardDefOf(s.Deck, k);
            if (FoeOrders.ShowWalk(this, u, k, c, claimed)) return;
            if (k == CardKind.GunBand) { EnemyBand.Apply(this, u, claimed); return; }
            if (k == CardKind.CaptainReckon) { ApplyReckon(u, claimed); return; }
            if (ModCardPlay.Apply(this, u, k, claimed)) return;
            if (ApplyMerc(u, k, c, claimed)) return;
            if (ApplyGrenade(u, k, c, claimed)) return;
            if (ApplyHard(u, k, c, claimed)) return;
            if (ApplyHardGun(u, k, c, claimed)) return;
            if (ApplyNormal(u, k, c, claimed)) return;
            var it = new Intent { Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            switch (c.Mode)
            {
                case CardMode.Semi: it.Kind = c.IsGun ? IntentKind.Reposition : (c.Fx & CardFx.Steal) != 0 ? IntentKind.Snatch : IntentKind.Pursue; break;
                case CardMode.Lock: it.Kind = IntentKind.LockOn; break;
                case CardMode.Sweep:
                    it.Kind = IntentKind.Sweep;
                    it.Dir = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    u.Facing = it.Dir;
                    break;
                case CardMode.Charge:
                {
                    Dir dir;
                    ChargeLine(u, out dir);
                    it.Kind = IntentKind.Charge; it.Dir = dir;
                    break;
                }
                case CardMode.Zone: it.Kind = IntentKind.Zone; break;
                case CardMode.Ultimate:
                    it.Kind = IntentKind.WindUp;
                    s.WindUp = (int)k; s.WindUpRound = Round; s.WindUpAt = p.Pos;
                    u.Intent = it;
                    s.WindUpCells = ComputeWindUp(u, c, p.Pos);
                    if ((c.Fx & CardFx.Numb) != 0) s.NumbUntil = Round + Math.Max(1, Cfg.CardNumbRounds) - 1;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
                case CardMode.Still:
                    it.Kind = k == CardKind.ScavTruce ? IntentKind.Truce : k == CardKind.CartelLever ? IntentKind.Lever
                        : k == CardKind.CartelOpen ? IntentKind.OpenDoor : k == CardKind.CartelPush ? IntentKind.Push : IntentKind.Shutter;
                    if (k == CardKind.CartelOpen) { Door od = CommandDoor(u); if (od != null) { it.Dest = od.Pos; it.TargetId = p.Id; } }
                    break;
                case CardMode.Flee: it.Kind = IntentKind.Flee; break;
            }
            u.Intent = it;
            if (it.Kind == IntentKind.Pursue || it.Kind == IntentKind.LockOn || it.Kind == IntentKind.Snatch)
            {
                bool reaches;
                u.Intent.Dest = CardLanding(u, p.Pos, out reaches);
            }
            else if (it.Kind == IntentKind.Flee) u.Intent.Dest = FleeStep(u);
            else if (it.Kind == IntentKind.Shutter) PlanShutter(u, ShutterMove(u));
            else if (it.Kind == IntentKind.Reposition)
            {
                bool fires;
                u.Intent.Dest = SeekStand(u, p.Pos, out fires);
                if (fires && HoldsLowShot(u, u.Intent.Dest)) { PlanHold(u); }
            }
            else if (it.Kind == IntentKind.Zone && !(k == CardKind.Volley && PlanApproach(u))
                && (k == CardKind.Volley || k == CardKind.ShotgunBlast) && CanShoot(u, u.Pos, p.Pos) && HoldsLowShot(u, u.Pos)) PlanHold(u);
            if (Grid.InBounds(u.Intent.Dest)) claimed.Add(Grid.Index(u.Intent.Dest));
        }


        private void PlanUnleash(Unit u, CardState s)
        {
            u.Intent = new Intent { Kind = IntentKind.Unleash, Card = (CardKind)s.WindUp, From = u.Pos, PlanAt = s.WindUpAt, HasPlanAt = true, TargetId = TargetFor(u).Id, Dest = u.Pos };
        }





        internal bool PelletsReach(Unit u, Pos stand, Pos at)
        {
            WeaponSpec w = u.Gun != null ? u.Gun.Weapon : null;
            if (w == null || !w.Shotgun || u.Intent.Card == CardKind.ShotgunSlug) return true;
            return Grid.RangeCells(ShotOrigin(u, stand, at, MovedAway(TargetFor(u), at)), at) <= w.RangeMax;
        }


        private bool SeesButShort(Unit u, int[] dist, Pos playerAt, Unit ign)
        {
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] >= 0 && ShotSees(u, Grid.At(i), playerAt, ign) && !(CanShoot(u, Grid.At(i), playerAt, ign) && PelletsReach(u, Grid.At(i), playerAt))) return true;
            return false;
        }


        private bool HoldsLowShot(Unit u, Pos stand)
        {
            if (u.Gun == null || u.Gun.Weapon == null || Rooted(u)) return false;
            if (EnemyShotChance(u, stand, TargetFor(u).Pos, 0) >= Cfg.EnemyLowHitPct) return false;
            return _rng.Percent(Cfg.EnemyLowHitHoldPct);
        }





        private void PlanHold(Unit u)
        {
            Intent keep = u.Intent;
            DeckDef d = u.Cards != null ? DeckDefOf(u.Cards.Deck) : null;
            CardKind seek = d != null ? d.Base : CardKind.SeekFire;
            u.Intent = new Intent { Kind = IntentKind.Reposition, Card = seek, From = keep.From, PlanAt = keep.PlanAt, HasPlanAt = true, TargetId = keep.TargetId, MinHit = true };
            bool fires;
            Pos at = TargetFor(u).Pos;
            Pos stand = SeekStand(u, at, out fires);
            if (fires) { u.Intent.Dest = stand; return; }
            PlanButt(u, keep.From, keep.PlanAt, keep.TargetId, at);
        }


        internal void PlanButt(Unit u, Pos from, Pos planAt, int target, Pos at)
        {
            u.Intent = new Intent { Kind = IntentKind.Pursue, Card = CardKind.Butt, From = from, PlanAt = planAt, HasPlanAt = true, TargetId = target };
            bool reaches;
            u.Intent.Dest = CardLanding(u, at, out reaches);
        }










        public Pos SeekStand(Unit u, Pos playerAt, out bool fires)
        {
            CardDef c = CurrentCard(u);
            Pos at = SeekOwn(u, c, playerAt, out fires);
            if (c != null && u.Gun != null && u.Gun.Weapon != null) FoeOrders.Land(this, u, c, playerAt, ref at, ref fires);
            return at;
        }

        private Pos SeekOwn(Unit u, CardDef c, Pos playerAt, out bool fires)
        {
            fires = false;
            if (c == null || u.Gun == null || u.Gun.Weapon == null) return u.Pos;
            int move = CardMove(u, c);
            if (c.Kind == CardKind.MercBackShot) return BackShotStand(u, playerAt, move, out fires);
            Unit ign = MovedAway(TargetFor(u), playerAt);
            Func<Pos, bool> ok = FiresFrom(u, playerAt);
            Pos from = u.Intent.From, toward = u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt;
            int half = Cfg.CardConeGun;
            StopArea stop = StopCells(u, move, half, from, toward, playerAt);
            int[] dist = stop.Dist;
            Pos spot;

            if (PickFiring(u, c, dist, playerAt, q => ok(q) && InOptimalRange(u, q, playerAt), out spot, 0, ok) || PickFiring(u, c, dist, playerAt, ok, out spot))
            {

                if (spot != u.Pos && !MayAdvance(u) && ok(u.Pos) && !AllyOnLine(u, u.Pos, playerAt) && !EnemyBand.MustLeave(this, u, dist)) spot = u.Pos;
                fires = true;
                return spot;
            }

            if (u.Gun.Weapon.Grenade && PickFiring(u, c, dist, playerAt, ok, out spot, 180)) { fires = true; return spot; }


            if (Knows(u, FoeHabit.Hide) && !SeesButShort(u, dist, playerAt, ign) && VeteranHide(u, dist, playerAt, from, toward, half, out spot)) return spot;

            int[] toYou = PathToYou(u, playerAt);
            int pick = -1, pickTo = int.MaxValue, pickSteps = 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (!stop.Has(i) || toYou[i] < 0) continue;
                if (toYou[i] < pickTo || (toYou[i] == pickTo && dist[i] < pickSteps)) { pick = i; pickTo = toYou[i]; pickSteps = dist[i]; }
            }
            int here = toYou[Grid.Index(u.Pos)];
            if (here > Grid.Distance(u.Pos, playerAt) && (pick < 0 || pickTo >= here))
            {

                int alt = -1, altTo = here, altSteps = 0;
                for (int i = 0; i < dist.Length; i++)
                {
                    if (dist[i] <= 0 || toYou[i] < 0) continue;
                    if (toYou[i] < altTo || (toYou[i] == altTo && alt >= 0 && dist[i] < altSteps)) { alt = i; altTo = toYou[i]; altSteps = dist[i]; }
                }
                if (alt >= 0) return Grid.At(alt);
            }
            if (pick >= 0) return Grid.At(pick);
            int near = -1, nearC = int.MaxValue, nearSteps = 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (!stop.Has(i)) continue;
                int ch = Cheb(Grid.At(i), playerAt);
                if (ch < nearC || (ch == nearC && dist[i] < nearSteps)) { near = i; nearC = ch; nearSteps = dist[i]; }
            }
            return near >= 0 ? Grid.At(near) : u.Pos;
        }


        private bool PickFiring(Unit u, CardDef c, int[] dist, Pos playerAt, Func<Pos, bool> ok, out Pos spot, int halfDeg = 0, Func<Pos, bool> okWide = null)
        {
            Pos from = u.Intent.From, toward = u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt;
            int half = halfDeg > 0 ? halfDeg : Cfg.CardConeGun;
            bool minHit = u.Intent.MinHit;
            if (c.Kind == CardKind.GunCross && PickCross(u, dist, from, toward, half, playerAt, ok, out spot)) return true;
            if (c.Kind == CardKind.ShotgunClose || c.Kind == CardKind.ShotgunRush || c.Kind == CardKind.ShotgunBreach)
            {


                if (PickClose(dist, from, toward, half, playerAt, ok, out spot)) return true;
            }
            else if (u.Shields && !NextToAlly(u, u.Pos) && PickSpot(u, dist, from, toward, half, playerAt, q => ok(q) && NextToAlly(u, q), minHit, out spot)) return true;
            spot = u.Pos;
            bool stay = ok(u.Pos) && !EnemyBand.MustLeave(this, u, dist);
            if (Knows(u, FoeHabit.Angle))
            {

                if (PlayerStumbledNow(TargetFor(u)) && PickClose(dist, from, toward, half, playerAt, ok, out spot)) return true;


                Unit tgt = TargetFor(u);
                bool[] threat = PlayerHoldsShortRange(tgt) ? PlayerThreatCells(tgt) : null;
                bool ownThreat = threat != null && threat[Grid.Index(u.Pos)];
                Func<Pos, bool> okV = okWide ?? ok;
                int own = ok(u.Pos) ? YourCoverFrom(u, u.Pos, playerAt) : 0;
                if (c.StepBetween == 0 && stay && (own > 0 || ownThreat))
                {

                    if (PickSpot(u, dist, from, toward, ownThreat ? 180 : half, playerAt, q => okV(q) && (ownThreat ? !threat[Grid.Index(q)] && YourCoverFrom(u, q, playerAt) <= own : YourCoverFrom(u, q, playerAt) < own), minHit, out spot)) return true;
                    spot = u.Pos;
                    return true;
                }
            }
            if (c.StepBetween == 0 && stay && !(AvoidsFriendlyLine(u) && AllyOnLine(u, u.Pos, playerAt))) return true;
            if (PickSpot(u, dist, from, toward, half, playerAt, ok, minHit, out spot)) return true;
            return ok(u.Pos);
        }




        private bool InOptimalRange(Unit u, Pos q, Pos at)
        {
            WeaponSpec w = u.Gun != null ? u.Gun.Weapon : null;
            return w == null || w.Shotgun || w.Grenade || Grid.RangeCells(q, at) <= RangeMaxFor(u, w);
        }





        private bool PlanApproach(Unit u)
        {
            Pos at = TargetFor(u).Pos;
            DeckDef d = u.Cards != null ? DeckDefOf(u.Cards.Deck) : null;
            if (d == null || InOptimalRange(u, u.Pos, at)) return false;
            Intent keep = u.Intent;
            u.Intent = new Intent { Kind = IntentKind.Reposition, Card = d.Base, From = keep.From, PlanAt = keep.PlanAt, HasPlanAt = true, TargetId = keep.TargetId };
            bool fires;
            Pos stand = SeekStand(u, at, out fires);
            if (fires && InOptimalRange(u, stand, at))
            {
                u.Intent.Dest = stand;
                if (HoldsLowShot(u, stand)) PlanHold(u);
                return true;
            }
            u.Intent = keep;
            return false;
        }

        private bool PickSpot(Unit u, int[] dist, Pos from, Pos toward, int half, Pos playerAt, Func<Pos, bool> ok, bool byHit, out Pos spot)
        {
            int best = -1, bestCover = -1, bestSteps = int.MaxValue, bestKey = int.MinValue;
            Unit target = TargetFor(u);
            Unit ign = MovedAway(target, playerAt);

            bool vet = Knows(u, FoeHabit.Angle);
            bool avoidLine = AvoidsFriendlyLine(u);
            bool[] threat = vet && PlayerHoldsShortRange(target) ? PlayerThreatCells(target) : null;
            int bestThreat = int.MaxValue, bestYourCover = int.MaxValue, bestLine = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] <= 0) continue;
                Pos q = Grid.At(i);
                if (!InCone(from, toward, q, half) || !ok(q)) continue;
                int cover = ShotCover(target, playerAt, q, u);
                int key = byHit ? EnemyShotChance(u, q, playerAt, 0) : Grid.RangeCells(q, playerAt);
                int ln = avoidLine && AllyOnLine(u, q, playerAt) ? 1 : 0;
                if (best >= 0 && ln > bestLine) continue;
                bool lineBetter = best < 0 || ln < bestLine;
                if (vet)
                {
                    int th = threat != null && threat[i] ? 1 : 0;
                    int yc = YourCoverFrom(u, q, playerAt);
                    bool better = lineBetter || th < bestThreat || (th == bestThreat && (yc < bestYourCover || (yc == bestYourCover &&
                        (cover > bestCover || (cover == bestCover && (dist[i] < bestSteps || (dist[i] == bestSteps && key > bestKey)))))));
                    if (best < 0 || better) { best = i; bestLine = ln; bestThreat = th; bestYourCover = yc; bestCover = cover; bestSteps = dist[i]; bestKey = key; }
                    continue;
                }
                if (lineBetter || cover > bestCover || (cover == bestCover && (dist[i] < bestSteps || (dist[i] == bestSteps && key > bestKey))))
                {
                    best = i; bestLine = ln; bestCover = cover; bestSteps = dist[i]; bestKey = key;
                }
            }
            spot = best >= 0 ? Grid.At(best) : u.Pos;
            return best >= 0;
        }





        private bool PickClose(int[] dist, Pos from, Pos toward, int half, Pos playerAt, Func<Pos, bool> ok, out Pos spot)
        {
            int best = -1, bestNear = int.MaxValue, bestSteps = int.MaxValue;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos q = Grid.At(i);
                if (!InCone(from, toward, q, half) || !ok(q)) continue;
                int near = Grid.RangeCells(q, playerAt);
                if (near < bestNear || (near == bestNear && dist[i] < bestSteps)) { best = i; bestNear = near; bestSteps = dist[i]; }
            }
            spot = best >= 0 ? Grid.At(best) : default(Pos);
            return best >= 0;
        }




        public Pos FleeStep(Unit u)
        {
            CardDef c = CurrentCard(u) ?? CardTables.Special(CardKind.Flee, Cfg, null);
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, _occupied, WaysOut()), CardMove(u, c), null);
            int[] toEntry = ToDoor(u, Entry);
            int[] toExit = HasExit ? ToDoor(u, Exit) : null;
            int pick = -1, pickTo = int.MaxValue, pickSteps = 0;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                int to = toEntry[i];
                if (toExit != null && toExit[i] >= 0 && (to < 0 || toExit[i] < to)) to = toExit[i];
                if (to < 0) continue;
                if (to < pickTo || (to == pickTo && dist[i] < pickSteps)) { pick = i; pickTo = to; pickSteps = dist[i]; }
            }
            return pick >= 0 ? Grid.At(pick) : u.Pos;
        }

        private int[] ToDoor(Unit u, Pos door) { return Grid.Flood(door, this.WallsFor(u, q => ClosedDoorAt(q) || AlarmBlocks(q), WaysOut()), 9999, null); }


        internal Pos[] WaysOut() { return HasExit ? new[] { Entry, Exit } : new[] { Entry }; }


        public Pos FleeDoor(Unit u)
        {
            if (!HasExit) return Entry;
            int at = Grid.Index(FleeStep(u));
            int toEntry = ToDoor(u, Entry)[at], toExit = ToDoor(u, Exit)[at];
            return toExit >= 0 && (toEntry < 0 || toExit < toEntry) ? Exit : Entry;
        }


        internal void PlanPanic(Unit u, HashSet<int> claimed)
        {
            u.JustBit = false;
            ApplyCard(u, CardKind.Flee, claimed);
        }


        internal void ActPanic(Unit u)
        {
            if (u.Intent.Kind != IntentKind.Flee || WaylayCutNow(u)) return;
            ActCard(u);
        }


        private void Escape(Unit u)
        {
            u.Down = true;
            u.Body = BodyState.Fled;
            u.Escaped = true;
            u.Surrendered = false;
            u.Intent = new Intent();
            if (u.Cards != null) { u.Cards.WindUp = 0; u.Cards.WindUpCells = null; }
            Emit(EventType.Escaped, u.Id, 0, u.Panicked ? -1 : u.Stolen, u.Pos, u.Pos);
            Packs.Scatter(this, u);
            AnnounceClear();
        }




        internal void ActCard(Unit u)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            s.Shielded = false;
            CardDef c = CurrentCard(u);
            if (c == null) return;
            if (AttackBroken(u) && u.Intent.Kind != IntentKind.WindUp && IntentHarms(u) && (u.Intent.Kind == IntentKind.Unleash || !IntentDef.Walks(this, u) && IntentDef.PathOf(this, u).Count == 0)) return;
            ModCard theirs = ModCards.Of(c.Kind);
            if (theirs != null) { ModCardPlay.Act(this, u, theirs, c); return; }
            if (ActReckon(u, c)) return;
            if (ActMerc(u, c)) return;
            if (ActHard(u, c)) return;
            if (ActHardGun(u, c)) return;
            if (ActNormal(u, c)) return;
            if (FoeOrders.DoWalk(this, u, c)) return;
            if (ActRoomCard(u)) return;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                case IntentKind.Snatch:
                {
                    bool reaches;
                    Pos at = CardLanding(u, p.Pos, out reaches);
                    EnemyMoveToward(u, at, CardMove(u, c));
                    if (u.Down || IsOver) break;
                    if (!Grid.Adjacent(u.Pos, p.Pos)) break;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    if (u.Intent.Kind == IntentKind.Snatch) { Steal(u, p); break; }
                    AfterCardHit(u, c, p, EnemyAttack(u, p, c.HitBonus, 0));
                    break;
                }
                case IntentKind.Reposition:
                {
                    bool fires;
                    Pos stand = SeekStand(u, p.Pos, out fires);
                    EnemyMoveToward(u, stand, CardMove(u, c));
                    if (u.Down || IsOver) break;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    if (fires && u.Pos == stand) EnemyShootCard(u, c, 0);
                    break;
                }
                case IntentKind.Sweep:
                    u.Intent.Dir = SweepDir(u);
                    u.Facing = u.Intent.Dir;
                    foreach (Pos q in IntentCells(u))
                    {
                        Unit t = UnitAt(q);
                        if (t != null && t != u && !IsOver) EnemyAttack(u, t, 0, 0);
                    }
                    break;
                case IntentKind.Charge:
                {
                    Unit hit = EnemyRun(u, u.Intent.Dir, ChargeOf(u));
                    if (hit != null && hit.IsAlly) EnemyAttack(u, hit, Cfg.ChargeHitBonus, Cfg.ChargeDamageBonus);
                    break;
                }
                case IntentKind.Zone:
                    ActZone(u, c);
                    break;
                case IntentKind.WindUp:
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
                case IntentKind.Unleash:
                    ActUnleash(u, c);
                    break;
                case IntentKind.Flee:
                {
                    Pos at = FleeStep(u);
                    EnemyMoveToward(u, at, CardMove(u, c));
                    if (!u.Down && !IsOver && !WaylayCutNow(u) && (u.Pos == Entry || (HasExit && u.Pos == Exit))) Escape(u);
                    break;
                }
                case IntentKind.Truce:
                    break;
                case IntentKind.Shutter:
                    ActShutter(u, CardMove(u, c));
                    break;
                case IntentKind.Lever:
                    ActLever(u);
                    break;
                case IntentKind.OpenDoor:
                case IntentKind.Push:
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    break;
            }
            if ((c.Fx & CardFx.Rally) != 0 && !u.Down && !IsOver && !WaylayCutNow(u)) Rally(u);
        }





        private void EnemyShootCard(Unit u, CardDef c, int shots, Unit at = null)
        {
            at = at ?? TargetFor(u);
            for (int i = 0; i < c.OpenCount && !u.Down && !IsOver && InPlay(at); i++)
            {
                if (i > 0 && c.StepBetween > 0) StepToFire(u, at, CellsOf(u, Ways.FoeWalk, c.StepBetween));
                if (u.Down || IsOver) return;
                EnemyShoot(u, shots, false, at);
            }
        }





        private void StepToFire(Unit u, Unit t, int cells)
        {
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(t, t.Pos)), cells, null);
            Pos spot;
            Pos toward = u.Intent.HasPlanAt ? u.Intent.PlanAt : t.Pos;
            Func<Pos, bool> ok = q => q != u.Intent.From && CanShoot(u, q, t.Pos) && PelletsReach(u, q, t.Pos);
            if (PickSpot(u, dist, u.Intent.From, toward, Cfg.CardConeGun, t.Pos, q => ok(q) && InOptimalRange(u, q, t.Pos), false, out spot)
                || !(InOptimalRange(u, u.Pos, t.Pos) && CanShoot(u, u.Pos, t.Pos)) && PickSpot(u, dist, u.Intent.From, toward, Cfg.CardConeGun, t.Pos, ok, false, out spot))
                EnemyMoveToward(u, spot, cells);
        }





        internal void AfterCardHit(Unit u, CardDef c, Unit p, AttackResult r)
        {
            if (!r.MainLanded || IsOver) return;
            if ((c.Fx & CardFx.Guard) != 0) u.Cards.Shielded = true;
            if (!r.Struck) return;
            if ((c.Fx & CardFx.Push) != 0 && !p.Down) PushPlayer(u, p, (c.Fx & CardFx.Crash) != 0);
            if ((c.Fx & CardFx.Hobble) != 0 && !p.Down && OldMarks.Hobble(this, p)) Emit(EventType.Hobbled, u.Id, p.Id, Cfg.CardHobbleCells, u.Pos, p.Pos);
            MercAfterHit(u, c, p);
        }





        private void PushPlayer(Unit u, Unit p, bool crash)
        {
            Pos from = p.Pos, dest;
            Unit bumped;
            bool blocked = PryCrashes(u, p, out dest, out bumped);
            if (!blocked)
            {
                Displace(p, dest, EventType.Pushed, u.Id, p.Id, 0);
                return;
            }
            Emit(EventType.Pushed, u.Id, p.Id, 1, from, dest);
            if (!crash) return;
            ResolveAttack(AttackSpecs.FoeShove(this, u, p, Cfg.PryCrashPain));
            if (bumped != null) ResolveAttack(AttackSpecs.FoeShove(this, u, bumped, Cfg.PryBumpPain));
        }


        private void Steal(Unit u, Unit victim)
        {
            if (u.Stolen >= 0 || HandsStopped(u)) return;
            int k = StealTarget(victim);
            if (k < 0) return;
            victim.Items[k]--;
            u.Stolen = k;
            Emit(EventType.Stole, u.Id, victim.Id, k, u.Pos, victim.Pos);
        }


        private void Rally(Unit u)
        {
            int n = 0;
            foreach (Unit o in Units)
            {
                if (o == u || o.IsAlly || o.Down || o.Panicked || !IsCartel(o.Kind) || o.Mood != Mood.Hostile) continue;
                CardsOf(o).RallyRound = Round + 1;
                n++;
            }
            Emit(EventType.Rallied, u.Id, 0, n, u.Pos, u.Pos);
        }


        private static Pos CardAim(Unit u, CardDef c, Pos at)
        {
            if (c == null) return at;
            return c.Kind == CardKind.ShotgunBlast ? u.Intent.PlanAt : c.Kind == CardKind.ShotgunDouble ? u.Cards.WindUpAt : at;
        }


        internal List<Unit> AlliesIn(Unit u, List<Pos> cells)
        {
            var l = new List<Unit>();
            if (cells == null) return l;
            foreach (Unit a in Units)
            {
                if (!InPlay(a) || !cells.Contains(a.Pos)) continue;
                int d = Grid.Distance(u.Pos, a.Pos), i = l.Count;
                while (i > 0 && Grid.Distance(u.Pos, l[i - 1].Pos) > d) i--;
                l.Insert(i, a);
            }
            return l;
        }


        private void ActZone(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            if (c.Kind == CardKind.GrenadeShot) { ActGrenade(u, c); return; }
            if (c.Kind == CardKind.GunBand) { EnemyBand.Fire(this, u); return; }
            List<Unit> inside = AlliesIn(u, ZoneCells(u));
            if (c.Kind == CardKind.ScavJunk)
            {
                if (inside.Count == 0)
                {
                    u.Facing = DirUtil.Toward(u.Pos, u.Intent.PlanAt, u.Facing);
                    Emit(EventType.Junk, u.Id, p.Id, 0, u.Pos, u.Intent.PlanAt);
                }
                foreach (Unit t in inside)
                {
                    if (u.Down || IsOver) return;
                    u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
                    bool sees = CanSee(u.Pos, t.Pos);
                    Emit(EventType.Junk, u.Id, t.Id, sees ? 1 : 0, u.Pos, t.Pos);
                    if (sees) EnemyAttack(u, t, c.HitBonus, 0);
                }
                return;
            }



            inside.RemoveAll(t => !CanShoot(u, u.Pos, t.Pos) || c.Kind == CardKind.ShotgunBlast && !PelletsReach(u, u.Pos, t.Pos));
            if (inside.Count > 0) p = inside[0];
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            if (inside.Count == 0) { Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, p.Pos); return; }
            if (c.Kind == CardKind.ShotgunBlast) { EnemyBlastAt(u, CardAim(u, c, p.Pos), CardOpens(u, c), inside.Find(IsYou) ?? p); return; }
            int shots = Math.Max(1, CardOpens(u, c));
            foreach (Unit t in inside)
            {
                if (t != p && (u.Down || IsOver || !CanFire(u.Gun) && !CanFire(u.Gun2))) return;
                EnemyShoot(u, shots, false, t);
            }
        }





        internal Pos UnleashLanding(Unit u, CardDef c)
        {
            List<Unit> inside = AlliesIn(u, u.Cards != null ? u.Cards.WindUpCells : null);
            if (c == null || inside.Count == 0) return u.Pos;
            Unit p = inside[0];
            switch (UnleashAs(c))
            {
                case CardKind.Stab:
                case CardKind.ThiefHamstring:
                    if (Grid.Adjacent(u.Pos, p.Pos)) return u.Pos;
                    foreach (Pos st in Grid.Steps)
                    {
                        Pos n = u.Pos + st;
                        if (Grid.Walkable(n) && !IsOccupied(n) && Grid.Adjacent(n, p.Pos)) return n;
                    }
                    return u.Pos;
                case CardKind.MeatCrush:
                case CardKind.CartelDrug:
                    bool reaches;
                    return LandingCore(u, CardMove(u, c), -1, u.Pos, p.Pos, p.Pos, out reaches);
            }
            return u.Pos;
        }


        private void ActUnleash(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            CardState s = u.Cards;
            List<Pos> area = s.WindUpCells ?? new List<Pos>();
            List<Unit> inside = AlliesIn(u, area);
            try
            {
                if (MercUnleash(u, c, area)) return;
                switch (UnleashAs(c))
                {
                    case CardKind.Stab:
                    case CardKind.ThiefHamstring:
                    {
                        if (inside.Count == 0) { BreakWindUp(u, true); return; }
                        EnemyMoveToward(u, UnleashLanding(u, c), 1);
                        foreach (Unit t in inside)
                        {
                            if (u.Down || IsOver) return;
                            if (!Grid.Adjacent(u.Pos, t.Pos)) continue;
                            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
                            AfterCardHit(u, c, t, EnemyAttack(u, t, c.HitBonus, 0));
                        }
                        return;
                    }
                    case CardKind.MeatCrush:
                    case CardKind.CartelDrug:
                    {
                        if (inside.Count == 0) { BreakWindUp(u, true); return; }
                        EnemyMoveToward(u, UnleashLanding(u, c), CardMove(u, c));
                        foreach (Unit t in inside)
                        {
                            if (u.Down || IsOver) return;
                            if (!Grid.Adjacent(u.Pos, t.Pos)) continue;
                            u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
                            EnemyAttack(u, t, c.HitBonus, 0);
                        }
                        return;
                    }
                    case CardKind.Haymaker:
                        UnleashHaymaker(u, c, area);
                        return;
                    case CardKind.Spray:
                        SprayFire(u, c, area);
                        return;
                    case CardKind.ShotgunDouble:

                        EnemyBlastAt(u, CardAim(u, c, p.Pos), CardOpens(u, c), inside.Find(IsYou));
                        return;
                    case CardKind.CartelGunDrug:
                        if (LostAim(u, p)) return;
                        u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                        if (!CanShoot(u, u.Pos, p.Pos) || !PelletsReach(u, u.Pos, p.Pos)) { Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, p.Pos); return; }
                        EnemyShoot(u, Math.Max(1, c.Shots));
                        return;
                }
            }
            finally
            {
                if (s != null) { s.WindUp = 0; s.WindUpCells = null; }
            }
        }





        private void SprayFire(Unit u, CardDef c, List<Pos> area)
        {
            HeldItem g = u.Gun;
            Unit p = TargetFor(u);
            if (AttackStopped(AttackRules.ForFoeCard(c.Kind, g != null ? g.Weapon : null, false), u, p, CanFire(g), u.Pos)) return;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            var targets = new List<Unit>();
            foreach (Unit t in Units)
                if (t != u && !t.Down && area.Contains(t.Pos) && CanSee(u.Pos, t.Pos)) targets.Add(t);
            ResolveAttack(AttackSpecs.FoeSpray(this, u, targets, area.Count > 0 ? area[area.Count / 2] : p.Pos, Math.Max(1, c.Shots)));
        }


        internal HitOdds AllyShotOdds(Unit u, Unit t, int shotIndex)
        {
            WeaponSpec w = u.Gun.Weapon;
            return ShotOddsAt(u, u.Pos, w, t, t.Pos, 0, StatLines.Add(Stat.Hit, AskFoeShot(u, t, w, u.Pos, t.Pos, shotIndex)));
        }







        public bool CardHitsAt(Unit u, Pos at)
        {
            if (u == null || u.Down || u.Intent.Card == CardKind.None || AttackBroken(u)) return false;
            if (u.Intent.Card == CardKind.CaptainReckon) return ReckonHitsAt(u, at);
            if (u.Intent.Card == CardKind.GrenadeShot)
            {
                ShotPreview g = PreviewEnemyShot(u, at);
                return g.Chance > 0 && g.Damage > 0;
            }

            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Grenade && CurrentCard(u) != null && CurrentCard(u).IsGun)
            {
                ShotPreview gv = PreviewEnemyShot(u, at);
                if (gv.Grenade && gv.Damage == 0 && gv.FanCells == null) return false;
            }
            ModCard theirs = ModCards.Of(u.Intent.Card);
            if (theirs != null && theirs.Shaped) return (u.Intent.Kind == IntentKind.Zone || u.Intent.Kind == IntentKind.Unleash) && ModCardPlay.Cells(u).Contains(at);
            bool mercHits;
            if (MercHitsAt(u, at, out mercHits)) return mercHits;
            bool hardHits;
            if (HardHitsAt(u, at, out hardHits)) return hardHits;
            bool hard;
            if (HardGunHitsAt(u, at, out hard)) return hard;
            if (NormalHitsAt(u, at, out hard)) return hard;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                case IntentKind.LockOn:
                {
                    bool reaches;
                    CardLanding(u, at, out reaches);
                    if (!reaches) return false;
                    return CardSwings(u);
                }
                case IntentKind.Reposition:
                {
                    bool fires;
                    SeekStand(u, at, out fires);
                    return fires;
                }
                case IntentKind.Sweep: return Grid.Adjacent(u.Pos, at);
                case IntentKind.Charge: return IntentCells(u).Contains(at);
                case IntentKind.Zone:
                    if (!ZoneCells(u).Contains(at)) return false;
                    if (u.Intent.Card == CardKind.ShotgunBlast && !PelletsReach(u, u.Pos, at)) return false;
                    return u.Intent.Card == CardKind.Volley || u.Intent.Card == CardKind.ShotgunBlast || u.Intent.Card == CardKind.GunBand ? CanShoot(u, u.Pos, at, MovedAway(TargetFor(u), at)) : CanSee(u.Pos, at);
                case IntentKind.Unleash:
                    if (u.Intent.Card == CardKind.CartelGunDrug) return CanShoot(u, u.Pos, at, MovedAway(TargetFor(u), at)) && PelletsReach(u, u.Pos, at);
                    return WindUpCells(u).Contains(at);
            }
            return false;
        }


        public bool CardHitsYou(Unit u) { return u != null && CardHitsAt(u, TargetFor(u).Pos); }
    }
}
