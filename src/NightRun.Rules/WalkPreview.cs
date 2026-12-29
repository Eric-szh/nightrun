using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class FoeAfterWalk
    {
        public int UnitId;

        public bool Spots;

        public bool Looks;

        public bool GoesFirst;

        public bool Hostile;


        public ShotPreview? YourShot;

        public bool Adjacent;

        public bool CanHit;

        public int ApNeed;

        public bool Zap;


        public bool Reaches, Misses;

        public ShotPreview? HisShot;

        public ShotTaken Taken;

        public bool Shoots;

        public int CoverCut;
    }


    public struct TakenRow
    {

        public int ById;

        public Pos At;

        public int Pct;

        public int ToHp;

        public bool Pool;
    }


    public sealed class WalkPreview
    {
        public readonly ActionQuote Quote;

        public bool Arrives;
        public Pos Stop;

        public int ApLeft, DisengageAp;

        public int Gun;
        public bool CanAttack;

        public readonly List<RehearsedAttack> Taken = new List<RehearsedAttack>();

        public readonly List<TakenRow> TakenRows = new List<TakenRow>();

        public bool MayFall;

        public readonly List<RehearsedAttack> Yours = new List<RehearsedAttack>();

        public Battle.AlertPreview Alert;

        public readonly List<FoeAfterWalk> Foes = new List<FoeAfterWalk>();

        public bool InHood, HoleBites;

        public PoolsState.Pool? InPool;


        public bool Safe;

        public bool AnyGoesFirst;

        public bool AnyFoe, AnyGun;

        internal WalkPreview(ActionQuote quote) { Quote = quote; }


        internal static WalkPreview Of(Battle b, BattleAction a, int gunHand)
        {
            var r = new WalkPreview(b.Quote(a)) { Gun = gunHand, Stop = a.Cell };
            if (!r.Quote.Allowed) return r;
            Battle sim = b.Clone(1UL, true);
            ulong dice = sim.RngSig();
            Unit me = sim.ActorOf(a);
            Pos from = me.Pos;
            ActionDesk.Rehearse(sim, a);

            r.Stop = me.Pos;
            r.Arrives = me.Pos == a.Cell;
            r.ApLeft = me.AP;
            r.DisengageAp = a.Type == ActionType.Move ? r.Quote.DisengageAp : 0;
            foreach (RehearsedAttack x in sim.Rehearsed) (x.ById == me.Id && !(x.Pool && x.Hits.Exists(h => h.OnId == me.Id)) ? r.Yours : r.Taken).Add(x);
            int hp = b.ActorOf(a).Hp, before = 0, worst = 0;
            foreach (RehearsedAttack x in r.Taken)
            {
                List<HitForecast> his = x.Hits.FindAll(h => h.OnId == me.Id);
                double any = HitForecast.AnyOf(his);
                int toHp = 0;
                foreach (HitForecast h in his)
                {
                    if (h.SameBullet) continue;

                    toHp += before < hp ? h.InRow : h.ByPellets != null ? h.ByPellets[h.Most].ToHp : h.Plain.ToHp;
                    before += h.InRow;
                    worst += h.InRowCrit;
                }
                if (any > 0.0) r.TakenRows.Add(new TakenRow { ById = x.ById, At = x.At, Pool = x.Pool, Pct = (int)System.Math.Round(any * 100), ToHp = toHp });
            }
            r.MayFall = worst > 0 && worst >= hp;
            r.Alert = r.Stop == from ? new Battle.AlertPreview() : sim.RehearsedAlert(me);
            r.InHood = sim.Machines.Count > 0 && sim.InHood(r.Stop);
            foreach (Hole h in sim.Holes) if (h.Pending && h.Pos == r.Stop) r.HoleBites = true;

            r.InPool = PoolsState.Under(sim, me, r.Stop);
            bool threatened = r.InPool != null || r.HoleBites || r.Taken.Count > 0;
            foreach (Unit u in sim.Units)
            {
                if (u.IsAlly || u.Down || !b.IsDrawn(u)) continue;
                FoeAfterWalk f = Foe(b, sim, me, u, gunHand);
                r.Foes.Add(f);
                r.AnyGoesFirst |= f.GoesFirst;
                if (!f.Hostile || f.GoesFirst) continue;
                r.AnyFoe = true;
                r.AnyGun |= f.HisShot != null;
                threatened |= f.Reaches || f.Shoots || sim.EliteExtraActs(u) > 0 && !sim.AttackBroken(u);
            }
            r.CanAttack = r.Foes.Exists(f => f.CanHit);
            DevTape.Rehearsed(sim, dice);
            r.Safe = r.AnyFoe && !threatened && !r.AnyGoesFirst;
            return r;
        }


        public static List<BattleAction> AttacksOn(Unit me, int gunHand, int targetId)
        {
            var l = new List<BattleAction>();
            if (gunHand >= 0) { l.Add(BattleAction.Shoot(gunHand, targetId)); return l; }
            bool armed = false;
            for (int h = 0; h < me.Hands.Length; h++)
            {
                l.Add(BattleAction.Melee(h, targetId)); l.Add(BattleAction.LightMelee(h, targetId)); l.Add(BattleAction.Zap(h, targetId));
                armed |= me.Hands[h] != null && me.Hands[h].Weapon != null && me.Hands[h].Weapon.IsMelee;
            }
            if (!armed) { l.Add(BattleAction.Melee(-1, targetId)); l.Add(BattleAction.LightMelee(-1, targetId)); }
            return l;
        }

        private static FoeAfterWalk Foe(Battle b, Battle sim, Unit me, Unit u, int gunHand)
        {
            Unit was = b.Find(u.Id);
            LookWalk look = b.CasingWalkOf(u.Id) == null ? sim.CasingWalkOf(u.Id) : null;
            var f = new FoeAfterWalk
            {
                UnitId = u.Id, Spots = was != null && was.Mood == Mood.Unaware && u.Mood != Mood.Unaware,
                Looks = look != null && look.About != 0,
                GoesFirst = sim.GoesFirst(u), Hostile = u.Mood == Mood.Hostile || u.Pest,
            };
            if (!f.Hostile || f.GoesFirst) return f;
            foreach (BattleAction x in AttacksOn(me, gunHand, u.Id))
            {
                ActionQuote q = sim.Quote(x);
                if (q.Allowed) { f.CanHit = true; f.Zap = x.Type == ActionType.Zap; break; }
                if (q.Why == "ap" && q.Need > 0 && (f.ApNeed == 0 || q.Need < f.ApNeed)) { f.ApNeed = q.Need; f.Zap = x.Type == ActionType.Zap; }
            }
            if (f.CanHit) f.ApNeed = 0;
            if (gunHand < 0) f.Adjacent = sim.CanSee(me.Pos, u.Pos) && sim.Grid.Adjacent(me.Pos, u.Pos);
            else if (f.CanHit || f.ApNeed > 0)
            {
                ShotPreview v = sim.PreviewShotBy(me, gunHand, u);
                if (Battle.ShotReady(v)) f.YourShot = v;
            }
            if (sim.AttackBroken(u)) { f.Misses = sim.IntentHarms(u); return f; }
            if (u.Intent.Card != CardKind.None)
            {
                f.Reaches = sim.CardHitsAt(u, me.Pos);
                f.Misses = !f.Reaches && Battle.IntentAttacks(u.Intent.Kind);
            }
            else if (u.Intent.Kind == IntentKind.Pursue) sim.PursuePreview(u, out f.Reaches);
            else if (u.Intent.Kind == IntentKind.Charge || u.Intent.Kind == IntentKind.Sweep) f.Reaches = sim.IntentCells(u).Contains(me.Pos);
            if (!Battle.GunHasRounds(u)) return f;
            ShotPreview his = sim.PreviewEnemyShot(u, me.Pos);
            f.Taken = sim.TakenShots(u, his);
            f.HisShot = his = f.Taken.Left(his);
            f.Shoots = u.Intent.Ranged && u.Intent.Card == CardKind.None && Battle.ShotReady(his) && (!his.Grenade || his.Chance > 0);
            f.CoverCut = his.Visible ? his.CoverPenalty : 0;
            return f;
        }
    }
}
