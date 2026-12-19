using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class BossPressure
    {
        readonly Unit boss;
        readonly BattleMemory memory;
        readonly int soldiers;
        readonly bool cautious, force, advance;
        readonly string mode;
        readonly LedgerActionSet set;
        readonly CardOffer preferred;
        readonly int baseline;
        internal string Label => $"头目{boss.Id} · {mode} · 连续 {memory.NoAttack} 轮未进攻，同区 {memory.SameRoom} 轮，原地 {memory.Stationary} 轮 · 士兵 {soldiers}";
        internal object Describe() => new {
            unit_id=boss.Id, mode, soldiers, protect_low_hp=cautious, prioritize_contact=advance,
            require_progress=force, suggested_card=preferred?.Id,
            suggested_action=set?.Options.OrderByDescending(x=>x.Score).FirstOrDefault()?.Id,
            forecast="next_path/later_path: path lengths under projected doors, -1 blocked. Contact estimates use base movement and fixed other units. Prefer covered progress, avoid returning to the last cell."
        };
        internal static BossPressure Evaluate(Battle b, TacticalBoard board)
        {
            var u=b.LedgerBoss;
            var m=BattleMemory.Get(b);
            if (u==null || m==null || u.Down || u.Surrendered || u.Escaped) return null;
            return new BossPressure(b,u,m,board);
        }
        static int Rank(CardKind c) => c switch {
            CardKind.RunFire or CardKind.SeekFire or CardKind.RunGun or CardKind.ShotgunRush or
            CardKind.CartelPress or CardKind.LockOn or CardKind.CartelGunDrug or CardKind.CartelDrug => 3,
            CardKind.GunCross or CardKind.GunSuppress or CardKind.Pursue or CardKind.ShotgunClose => 2,
            CardKind.SteadyFire or CardKind.Volley or CardKind.DoubleTap or CardKind.PinShot or
            CardKind.GunHeadshot or CardKind.CartelSweep or CardKind.CartelSmash => 1,
            _ => 0
        };
        BossPressure(Battle b, Unit u, BattleMemory m, TacticalBoard board)
        {
            boss=u; memory=m;
            soldiers=b.Units.Count(x=>!x.LedgerBoss && !x.IsAlly && !x.Down && !x.Surrendered &&
                !x.Escaped && x.Mood==Mood.Hostile && Battle.IsCartel(x.Kind));
            cautious=u.Hp*100 <= 35*u.MaxHp;
            force=!cautious && (m.NoAttack>=4 || (m.NoAttack>=2 && (m.SameRoom>=3 || m.Stationary>=3)));
            advance=!cautious && (m.NoAttack>=2 || soldiers<=2);
            mode=cautious ? "低血量保全" : force ? "主动脱困" : soldiers<=2 ? "头目参战" : advance ? "主动接近" : "常规指挥";
            if (advance)
                preferred=board.Offers.Where(o=>o.Actor.Id==u.Id && Rank(o.Kind)>0)
                    .OrderByDescending(o=>Rank(o.Kind)).FirstOrDefault();
            set=board.Actions.FirstOrDefault(a=>a.Actor==u.Id);
            if (set==null) return;
            var next=Forecast(b,1);
            var later=Forecast(b,2);
            var grid=b.Grid;
            var target=b.Player.Pos;
            int budget=Math.Max(0,b.MoveOf(u));
            int[] Paths(Battle copy) => grid.Flood(target,p=>p!=target && p!=u.Pos && copy.IsOccupied(p),grid.Count,null);
            var first=Paths(next);
            var second=Paths(later);
            // When neither turn offers an end-to-end route, follow the actual
            // corridors toward future openings instead of steering into a wall.
            var openPaths=grid.Flood(target,p=>false,grid.Count,null);
            int Cost(int n,Pos p)
            {
                if (n>=0) return n;
                int distance=openPaths[grid.Index(p)];
                return 8+(distance>=0 ? distance : grid.W+grid.H);
            }
            int Value(Pos p) => -3*Cost(first[grid.Index(p)],p)-2*Cost(second[grid.Index(p)],p);
            baseline=Value(u.Pos);
            var cache=new Dictionary<Pos,bool>();
            bool Contact(Battle copy,Pos at)
            {
                var actor=copy.Find(u.Id);
                actor.Pos=at;
                return actor.Gun?.Weapon != null ? copy.CanShoot(actor,at,target,null) : grid.Adjacent(at,target);
            }
            IEnumerable<Pos> Reach(Battle copy,Pos from)
            {
                copy.Find(u.Id).Pos=from;
                var path=grid.Flood(from,p=>p!=from && copy.IsOccupied(p),budget,null);
                for (int i=0;i<path.Length;i++)
                    if(path[i]>=0 && path[i]<=budget) yield return grid.At(i);
            }
            bool Second(Pos p)
            {
                if (!cache.TryGetValue(p,out var can))
                    cache[p]=can=Reach(later,p).Any(x=>Contact(later,x));
                return can;
            }
            foreach (var o in set.Options)
            {
                var at=o.At;
                o.NextDistance=first[grid.Index(at)];
                o.LaterDistance=second[grid.Index(at)];
                var reachable=Reach(next,at).ToArray();
                o.NextContact=reachable.Any(p=>Contact(next,p));
                o.LaterContact=reachable.Any(Second);
                o.Score=Value(at)+(o.Contact ? 100 : 0)+(o.NextContact.Value ? 30 : 0)+
                    (o.LaterContact.Value ? 12 : 0)+(o.Cover ? (cautious ? 75 : 4) : 0)-
                    (at==u.Pos && !o.Contact ? 10 : 0)-(at==m.Previous && !o.Contact ? 7 : 0);
            }
        }
        static Battle Forecast(Battle b,int offset)
        {
            var copy=b.Clone(b.Rng.State);
            copy.Grid=TacticalBoard.CopyGrid(b.Grid);
            for (int i=0;i<b.Doors.Count;i++)
            {
                var d=b.Doors[i];
                var projected=copy.Doors[i];
                if (ReferenceEquals(d,projected)) throw new InvalidOperationException("Shared forecast door");
                if (!d.Beat || d.Pried || b.LedgerOpen) continue;
                var shutter = new LedgerSelection.ShutterForecast(b, d, b.PendingFlipRound);
                // The route estimate assumes other units stay put.
                projected.Open = shutter.Busy || shutter.Enemy(b.Round + offset);
            }
            return copy;
        }
        // Never invent missing orders, alter announced cards or override a valid attack.
        // The recording serializes these final IDs, not the policy or its inputs.
        internal void Apply(ModelCardOrders o)
        {
            if (!advance) return;
            var changes=new List<string>();
            if (force && set!=null && o.Actions.TryGetValue(boss.Id,out var a) && !a.First.Contact)
            {
                var occupied=new HashSet<Pos>(o.Actions.Where(x=>x.Key!=boss.Id).Select(x=>x.Value.First.At));
                var best=set.Options.Where(x=>!occupied.Contains(x.At) && x.At!=set.From &&
                    x.Target==a.First.Target && (x.At!=memory.Previous || x.NextContact==true))
                    .OrderByDescending(x=>x.Score).FirstOrDefault();
                if (best!=null && best.Score>a.First.Score &&
                    (best.Score>baseline || best.NextContact==true) &&
                    (a.First.At==set.From || a.First.At==memory.Previous || best.Score-a.First.Score>=5))
                {
                    changes.Add($"脱困 {a.First.Label} → {best.Label}");
                    a.Backup=a.First;
                    a.First=best;
                }
            }
            if ((force || soldiers<=2) && preferred!=null && o.Cards.TryGetValue(boss.Id,out var card) &&
                (card==CardKind.CartelLever || card==CardKind.CartelBinge || card==CardKind.Hesitate ||
                 card==CardKind.CartelInject || card==CardKind.CartelRally || card==CardKind.CartelPush ||
                 (force && Rank(card)==1 && Rank(preferred.Kind)>=3 && set?.Options.Any(x=>x.Contact)!=true)))
            {
                changes.Add($"{LedgerSelection.Name(card)} → {LedgerSelection.Name(preferred.Kind)}");
                o.Cards[boss.Id]=preferred.Kind;
                if (card!=CardKind.CartelBinge) o.BackupCards[boss.Id]=card;
                else if (o.BackupCards.TryGetValue(boss.Id,out var backup) && backup==preferred.Kind)
                    o.BackupCards.Remove(boss.Id);
            }
            if (changes.Count>0) o.Adjustment=string.Join("，",changes);
        }
    }
}
