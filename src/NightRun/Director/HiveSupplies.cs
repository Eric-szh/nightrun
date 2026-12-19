using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using Newtonsoft.Json.Linq;

namespace NightRunRatDirector {
    // No consumption of the original box, challenge, or L15 random streams.
    internal static class HiveSupplies {
        internal const string Electronic="hypertech_electronic", Battery="energy_credit_hyp";
        static readonly JToken Kit=HiveLoot.Data["maintenance"];
        internal static readonly string[] Entrances=Kit["entrances"].Values<string>().ToArray();
        static readonly string[] Tools=Kit["basic"].Values<string>().ToArray(), Upgrades=Kit["upgrades"].Values<string>().ToArray();
        static readonly int[] Weld=Kit["welderBp"].Values<int>().ToArray(), Extract=Kit["extractorBp"].Values<int>().ToArray(), Upgrade=Kit["upgradeBp"].Values<int>().ToArray();
        static readonly int[][] Weights=Kit["weights"].Select(a=>a.Values<int>().ToArray()).ToArray();
        internal sealed class Choice {
            internal string Id;
            internal int Bp,Grade;
        }
        internal static Choice[] LocalChoices(HiveLoot.Chest b,int d,HashSet<string> banned){
            var rows=HiveLoot.Data["regional"].Where(x=>(string)x["uid"]==b.Uid&&(int)x["bp"][d]>0)
                .Select(x=>new Choice{Id=(string)x["id"],Bp=(int)x["bp"][d]}).ToArray();
            foreach(var c in rows){
                var price=HiveLoot.Data["catalog"][c.Id]?["baseValue"];
                if(price==null||b.Gate||banned.Contains(c.Id)||c.Id==Battery||c.Id==Electronic&&(d!=2||b.Uid!="relay-S13"))
                    throw new InvalidOperationException("区域奖励表无效 "+b.Uid+" "+c.Id);
                c.Grade=(int)price>=250?2:1;
            }
            return rows;
        }
        internal static void Regional(HiveLoot.Trip trip,HiveLoot.Chest b,List<BoxItem> list){
            if(b.Local.Length==0)return;
            var rng=new Rng(trip.Seed^0x89ED21B5A46BD30FUL^((ulong)b.Node<<32)^(ulong)(b.Slot+1));
            int sum=0;
            foreach(var x in b.Local)sum+=x.Bp;
            // Millionths preserve fractional basis points at 5% slider steps.
            if(rng.Next(1000000)>=Math.Min(900000,sum*trip.Rates.V))return;
            int pick=rng.Next(sum);
            foreach(var x in b.Local)if((pick-=x.Bp)<0){
                list.Add(new BoxItem{Id=x.Id,Tier=x.Grade});return;
            }
        }
        internal static bool Exclusive(string id)=>id==Electronic||id==Battery;
        internal static bool Permitted(int d,string uid,string id)=>d==2&&
            ((uid=="heart-L15"&&Exclusive(id))||(uid=="relay-S13"&&id==Electronic));

        // Resolve at the first real search, after entry selection, bad luck and nightly pruning.
        // KitState: 0 spent/legacy, 1 ready, 2..4 waiting for a different box after entrance 0..2.
        internal static void Open(HiveLoot.Trip t,int entry,HiveLoot.Chest b,List<BoxItem> list){
            if(t.KitState==0||t.Legacy||b.Gate)return;
            BoxItem Find(string id)=>list.FirstOrDefault(x=>x.Id==id&&!x.Foreign&&x.Kept==null);
            void Add(string id,int tier){
                var item=Find(id);
                if(item==null)list.Add(new BoxItem{Id=id,Tier=tier});
                else {item.ChallengeKind=0;item.Filler=false;}
            }
            if(t.KitState>1){
                if(b.Uid==Entrances[t.KitState-2])return;
                if(Find(Upgrades[2])==null)Add(Tools[2],1);
                t.KitState=0;
                return;
            }
            if(entry<0||entry>=Entrances.Length||b.Uid!=Entrances[entry])return;
            var rng=new Rng(t.Seed^0x93B107DD1FE0672FUL^(ulong)entry);
            int d=t.Rules.Level;
            bool welder=rng.Next(10000)<Weld[d]||Find(Tools[2])!=null;
            bool extractor=rng.Next(10000)<Extract[d];
            bool upgrade=rng.Next(1000000)<Upgrade[d]*t.Rates.V;
            int count=welder?3:2,chosen=-1;
            if(upgrade){
                var weights=Weights[d];int sum=0;
                for(int i=0;i<count;i++)sum+=weights[i];
                int roll=rng.Next(sum);
                for(int i=0;i<count;i++)if((roll-=weights[i])<0){chosen=i;break;}
            }
            for(int i=0;i<count;i++){
                if(i!=chosen){Add(Tools[i],1);continue;}
                var tool=Find(Tools[i]);
                if(tool!=null)list.Remove(tool);
                Add(Upgrades[i],2);
            }
            if(extractor)Add("module_extractor",2);
            t.KitState=welder?0:2+entry;
        }
    }
}
