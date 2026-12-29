using System;
using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        public bool NormalEasyRoom { get { return Difficulty == RunDifficulty.Normal && !Boss && !MercReturnRoom && Cfg.NormalRoomEasyCards; } }




        private bool NormalUsable(Unit u, CardKind k, CardDef c, out bool ok)
        {
            ok = true;
            Pos at;
            switch (k)
            {
                case CardKind.Pounce:
                    ok = PounceLanding(u, c, TargetFor(u).Pos, TargetFor(u).Pos, out at);
                    return true;
                case CardKind.Haymaker:
                    return true;
                case CardKind.Hesitate:
                    return true;
                case CardKind.PinShot:
                    ok = u.Gun != null && u.Gun.Weapon != null && (u.Gun.Loaded > 0 || u.SpareMags > 0 || (u.Gun2 != null && u.Gun2.Loaded > 0))
                         && CanShoot(u, u.Pos, TargetFor(u).Pos);
                    return true;
            }
            return false;
        }




        private bool ApplyNormal(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            var it = new Intent { Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
            switch (k)
            {
                case CardKind.Pounce:
                {
                    s.PinAt = p.Pos;
                    it.Kind = IntentKind.Zone;
                    Pos at;
                    if (PounceLanding(u, c, p.Pos, p.Pos, out at)) it.Dest = at;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    u.Intent = it;
                    if (Grid.InBounds(it.Dest)) claimed.Add(Grid.Index(it.Dest));
                    return true;
                }
                case CardKind.PinShot:
                    s.PinAt = p.Pos;
                    it.Kind = IntentKind.Zone;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    u.Intent = it;
                    if (PlanApproach(u)) { claimed.Add(Grid.Index(u.Intent.Dest)); return true; }

                    if (CanShoot(u, u.Pos, p.Pos) && HoldsLowShot(u, u.Pos)) PlanHold(u);
                    if (Grid.InBounds(u.Intent.Dest)) claimed.Add(Grid.Index(u.Intent.Dest));
                    return true;
                case CardKind.Hesitate:
                    it.Kind = IntentKind.Wait;
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    u.Intent = it;
                    claimed.Add(Grid.Index(u.Pos));
                    return true;
            }
            return false;
        }




        private Unit AllyOn(Pos p) { return Units.Find(a => InPlay(a) && a.Pos == p); }


        private bool ActNormal(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            switch (c.Kind)
            {
                case CardKind.Pounce:
                {
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    Pos pin = s.PinAt, at;
                    p = AllyOn(pin) ?? p;
                    if (PounceLanding(u, c, p.Pos, pin, out at)) EnemyMoveToward(u, at, CardMove(u, c));
                    if (u.Down || IsOver || AttackBroken(u)) return true;
                    if (p.Pos == pin && Grid.Adjacent(u.Pos, p.Pos))
                    {
                        u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                        EnemyAttack(u, p, c.HitBonus, 0);
                        return true;
                    }
                    u.Facing = DirUtil.Toward(u.Pos, pin, u.Facing);
                    Emit(EventType.HardCard, u.Id, 0, (int)CardKind.Pounce, u.Pos, pin);
                    return true;
                }
                case CardKind.PinShot:
                {
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    Pos pin = s.PinAt;
                    p = AllyOn(pin) ?? p;
                    u.Facing = DirUtil.Toward(u.Pos, pin, u.Facing);
                    if (p.Pos != pin || !CanShoot(u, u.Pos, pin)) { Emit(EventType.EnemyShotVoid, u.Id, p.Id, 0, u.Pos, pin); return true; }
                    EnemyShootCard(u, c, c.Opens > 0 ? c.Shots : Math.Max(1, c.Shots), p);
                    return true;
                }
                case CardKind.Hesitate:
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    return true;
            }
            return false;
        }


        private void UnleashHaymaker(Unit u, CardDef c, List<Pos> area)
        {

            List<Unit> inside = AlliesIn(u, area).FindAll(t => Cheb(u.Pos, t.Pos) <= 1);
            if (inside.Count == 0) { BreakWindUp(u, true); return; }
            foreach (Unit t in inside)
            {
                if (u.Down || IsOver) return;
                u.Facing = DirUtil.Toward(u.Pos, t.Pos, u.Facing);
                EnemyAttack(u, t, c.HitBonus, 0);
            }
        }







        public bool PounceLanding(Unit u, CardDef c, Pos playerAt, Pos pin, out Pos at)
        {
            at = u.Pos;
            if (c == null) return false;
            int[] dist = Grid.Flood(u.Pos, this.WallsFor(u, BlockedFor(TargetFor(u), playerAt)), CardMove(u, c), null);
            int best = -1;
            for (int i = 0; i < dist.Length; i++)
            {
                if (dist[i] < 0) continue;
                Pos q = Grid.At(i);
                if (q == pin || !Grid.Adjacent(q, pin)) continue;
                if (best < 0 || dist[i] < dist[best]) best = i;
            }
            if (best < 0) return false;
            at = Grid.At(best);
            return true;
        }


        private List<Pos> PinCells(Unit u)
        {
            if (u.Intent.Card != CardKind.Pounce && u.Intent.Card != CardKind.PinShot) return null;
            Pos pin = u.Cards != null ? u.Cards.PinAt : u.Intent.PlanAt;
            return Grid.InBounds(pin) ? new List<Pos> { pin } : new List<Pos>();
        }


        private List<Pos> HaymakerCells(Pos at)
        {
            var l = new List<Pos>();
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    Pos q = new Pos(at.X + dx, at.Y + dy);
                    if (q != at && Grid.Walkable(q)) l.Add(q);
                }
            return l;
        }


        private bool NormalHitsAt(Unit u, Pos at, out bool hits)
        {
            hits = false;
            CardState s = u.Cards;
            switch (u.Intent.Card)
            {
                case CardKind.Pounce:
                {
                    if (u.Intent.Kind != IntentKind.Zone || s == null) return false;
                    Pos land;
                    hits = at == s.PinAt && PounceLanding(u, CurrentCard(u), at, s.PinAt, out land) && CardSwings(u);
                    return true;
                }
                case CardKind.PinShot:
                    if (u.Intent.Kind != IntentKind.Zone || s == null) return false;
                    hits = at == s.PinAt && CanShoot(u, u.Pos, at, MovedAway(TargetFor(u), at));
                    return true;
                case CardKind.Hesitate:
                    if (u.Intent.Kind != IntentKind.Wait) return false;
                    return true;
            }
            return false;
        }
    }
}
