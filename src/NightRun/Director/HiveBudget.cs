using System;
using System.Linq;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Apply once after native challenge additions, before binding and condition rolls.
    // Scout decoding binds the settled stock directly and never re-enters this pass.
    internal static class HiveBudget {
        internal struct Result {
            internal int Before,After,CoreBefore,CoreAfter;
        }
        sealed class Pick {
            internal HiveLoot.Chest Chest;
            internal List<BoxItem> Box;
            internal BoxItem Item;
            internal int Price;
        }
        static readonly Dictionary<string,int> Prices=PricesById();
        static Dictionary<string,int> PricesById(){
            var result=new Dictionary<string,int>();
            foreach(var t in HiveLoot.Tables)
                foreach(var b in t.Boxes)
                    foreach(var e in b.Groups.SelectMany(g=>g))
                        foreach(var id in e.Ids)result[id]=e.Price;
            return result;
        }
        static bool Protected(BoxItem x)=>x.Tier>=3||x.Id.EndsWith("_keycard",StringComparison.Ordinal)||
            x.Id==CoreDefense.Module||HiveSupplies.Exclusive(x.Id)||x.Id.Contains(".chip.")||x.Foreign||x.Kept!=null;
        internal static Result Apply(HiveLoot.Trip t,int cut,RulesConfig cfg){
            var regular=new List<Pick>();var core=new List<Pick>();
            foreach(var b in t.Rules.Boxes){
                var box=t.Stock[b.Node][b.Slot];
                bool floor=b.Floor>0;
                foreach(var x in box){
                    // Guaranteed cards and modules precede the first supply roll.
                    if(x.Id.EndsWith("_keycard",StringComparison.Ordinal)||x.Id==CoreDefense.Module)continue;
                    if(floor){floor=false;continue;}
                    if(Protected(x)||!Prices.TryGetValue(x.Id,out int price)||price<=0)continue;
                    (b.Node==6?core:regular).Add(new Pick{Chest=b,Box=box,Item=x,Price=price});
                }
            }
            var result=new Result{Before=regular.Sum(p=>p.Price),CoreBefore=core.Sum(p=>p.Price)};
            var rng=new Rng(t.Seed^0x850C119395DA29ABUL);
            result.After=Reduce(regular,result.Before,cut,rng,t,cfg);
            result.CoreAfter=Reduce(core,result.CoreBefore,cut/2,rng,t,cfg);
            return result;
        }
        static int Reduce(List<Pick> picks,int total,int pct,Rng rng,HiveLoot.Trip t,RulesConfig cfg){
            if(pct<=0||total==0)return total;
            int target=(total*(100-pct)+50)/100, value=total;
            for(int i=picks.Count-1;i>0;i--){
                int j=rng.Next(i+1);var x=picks[i];picks[i]=picks[j];picks[j]=x;
            }
            foreach(var p in picks){
                if(value<=target)break;
                int aim=Math.Max(p.Price-(value-target),p.Price*(100-pct)/100);
                int distance=p.Price-aim;
                HiveLoot.Entry best=null;
                // Keep the grade, pool, bonus tag and per-key duplicate limit intact.
                foreach(var e in p.Chest.Groups[p.Item.Tier]){
                    if(e.Price<=0||e.Price>=p.Price||e.BaseOnly||e.Ids.Length!=1||
                        Math.Abs(e.Price-aim)>=distance||HiveSupplies.Exclusive(e.Key))continue;
                    if(p.Item.ChallengeKind==2&&t.Score.Paid<cfg.ChallengeOddityFromPoints&&Challenge.IsOddity(e.Key))continue;
                    if(p.Box.Count(x=>x.Id==e.Key)>=2)continue;
                    best=e;distance=Math.Abs(e.Price-aim);
                }
                if(best==null)continue;
                p.Item.Id=best.Key; value-=p.Price-best.Price;p.Price=best.Price;
            }
            // Remove only optional rolls. Prefer fuller containers and the closest remaining reduction.
            while(value>target){
                int gap=value-target;Pick best=null;
                foreach(var p in picks){
                    if(Math.Abs(gap-p.Price)>=gap)continue;
                    if(best==null||p.Box.Count>best.Box.Count||
                        (p.Box.Count==best.Box.Count&&Math.Abs(gap-p.Price)<Math.Abs(gap-best.Price)))best=p;
                }
                if(best==null)break;
                best.Box.Remove(best.Item);picks.Remove(best);value-=best.Price;
                if(best.Item.ChallengeKind==2)t.Added--;
            }
            return value;
        }
    }
}
