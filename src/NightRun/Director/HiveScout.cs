using System;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Native scouting preserves the per-slot id, condition, units, and grade.
    // Version and difficulty protect the cache from crossing difficulty profiles.
    internal static class HiveScoutWrite {
        internal const string WithChips="NRD31:",PrefixText="NRD30:",BeforeKit="NRD29:",Previous="NRD28:",Prior="NRD27:",Earlier="NRD26:",Old="NRD15:";
        internal static string Signature(Route route,HiveScore score,HiveOptions profile)=>Check(HiveAlert.CacheKey(route)+profile.Code+"|" +
            Challenge.Encode(route.Challenge)+"|"+score.Cap+"|"+score.Total+"|"+score.Paid);
        internal static System.Collections.Generic.IEnumerable<BoxItem> Items(Route route)=>
            route.Nodes.Where(n=>n.Boxes!=null).SelectMany(n=>n.Boxes).SelectMany(b=>b);
        internal static string Check(string body){
            using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(body)));
        }
        internal static void After(Route route,ref string result){
            if(route?.SiteId!=HiveSite.Id||!HiveLoot.Trips.TryGetValue(route,out var t))return;
            string body=t.Key+":"+t.Rates.Mask+":"+t.Rates.V+":"+t.Rates.C+":"+t.Jackpots+":"+result;
            bool chips=!t.Legacy&&(t.ChipMask!=0||t.LiveAdopted);
            if(!t.Legacy){
                string bits=string.Concat(Items(route).Select(x=>x.ChallengeKind==2?"1":"0"));
                if(chips)bits=(t.ChipMask|(t.LiveAdopted?4:0))+"."+bits;
                body=Signature(route,t.Score,t.Rates.Profile)+":"+t.KitState+"."+bits+":"+body;
            }
            result=(t.Legacy?Old:chips?WithChips:PrefixText)+Check(body)+":"+body;
        }
    }
    internal static class HiveScoutRead {
        internal static bool Allow(Route route,ref string s,ref bool result,out HiveLoot.Trip state){
            state=null;
            if(route?.SiteId!=HiveSite.Id||string.IsNullOrEmpty(s))return true;
            if(HiveLoot.Trips.TryGetValue(route,out var existing)){result=true;return false;}
            bool old=s.StartsWith(HiveScoutWrite.Old,StringComparison.Ordinal);
            bool previous=s.StartsWith(HiveScoutWrite.Previous,StringComparison.Ordinal)||
                s.StartsWith(HiveScoutWrite.Prior,StringComparison.Ordinal)||
                s.StartsWith(HiveScoutWrite.Earlier,StringComparison.Ordinal);
            bool preKit=s.StartsWith(HiveScoutWrite.BeforeKit,StringComparison.Ordinal);
            bool chips=s.StartsWith(HiveScoutWrite.WithChips,StringComparison.Ordinal);
            if(!old&&!previous&&!preKit&&!chips&&!s.StartsWith(HiveScoutWrite.PrefixText,StringComparison.Ordinal))return true;
            var meta=s.Split(new[]{':'},old?3:5);
            if(meta.Length!=(old?3:5)||meta[1]!=HiveScoutWrite.Check(s.Substring(meta[0].Length+meta[1].Length+2))){
                result=false;return false;
            }
            var x=("::"+meta[old?2:4]).Split(new[]{':'},8);
            int d=(int)route.Difficulty;
            if(x.Length!=8||
               !x[2].StartsWith(d+".",StringComparison.Ordinal)||!ulong.TryParse(x[2].Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out var seed)||
               !int.TryParse(x[3],out int mask)||mask<0||mask>31||!int.TryParse(x[4],out int v)||v<25||v>300||
               !int.TryParse(x[5],out int c)||c<25||c>300||!int.TryParse(x[6],out int n)||n<0||n>d+1){
                result=false;return false;
            }
            var opt=HiveRates.ForRoute(route);
            // Pre-29 stocks are already paid. Keep all remaining items and bonus tags,
            // but retired challenge bits belong only to recorded battle setups.
            if(old||previous)
                opt=new HiveRates(opt.Mask,v,c){Native=previous}.WithProfile(opt.Profile);
            else if(opt.V!=v||opt.C!=c||opt.Mask!=mask){result=false;return false;}
            var score=HiveScore.Of(route,opt,HiveProgress.Config);
            if(!old&&!previous&&HiveScoutWrite.Signature(route,score,opt.Profile)!=meta[2]){result=false;return false;}
            int kit=0;
            string bits=old?null:meta[3];
            if(!old&&!previous&&!preKit){
                if(bits.Length<2||bits[1]!='.'||bits[0]<'0'||bits[0]>'4'){result=false;return false;}
                kit=bits[0]-'0';bits=bits.Substring(2);
            }
            int flags=0;
            if(chips){
                if(bits.Length<2||bits[1]!='.'){result=false;return false;}
                flags=bits[0]-'0';bits=bits.Substring(2);
                if(flags!=1&&(d!=2||(flags!=4&&flags!=5&&flags!=7))){result=false;return false;}
            }
            state=new HiveLoot.Trip(d,opt,seed){Jackpots=n,ChipMask=flags&3,LiveAdopted=(flags&4)!=0,Legacy=old,Score=score,Supplemented=true,BonusSlots=bits,KitState=kit};
            s=x[7];return true;
        }
        internal static void After(Route route,HiveLoot.Trip state,ref bool result){
            if(!result||route?.SiteId!=HiveSite.Id||HiveLoot.Trips.TryGetValue(route,out _))return;
            var rules=HiveLoot.Tables[(int)route.Difficulty];
            int seen=0;
            foreach(var node in route.Nodes){
                if(node.Boxes==null)continue;
                if(state==null)HiveLoot.Legacy.GetValue(node,_=>new object());
                foreach(var box in node.Boxes){
                    // Migrate only an unclaimed old Master L15 roll. Never rewrite player property.
                    if(state!=null&&rules.Level==2&&node.Id==6&&node.Boxes.Count>1&&ReferenceEquals(box,node.Boxes[1]))
                        foreach(var e in box)if(!e.Foreign&&e.Kept==null&&e.Id=="turbo_booster_hypertech")e.Id=HiveSupplies.Electronic;
                    bool center=node.Id==6&&node.Boxes.Count>1&&ReferenceEquals(box,node.Boxes[1]);
                    if(state==null)box.RemoveAll(item=>!item.Foreign&&
                        (rules.Banned.Contains(item.Id)||item.Id?.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)==true));
                    else if(box.Any(item=>!item.Foreign&&(rules.Banned.Contains(item.Id)||string.IsNullOrEmpty(item.Id)||
                        item.Id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)&&(!center||!HiveChipSettlement.Keep(state,item,ref seen))))){result=false;return;}
                }
                if(state!=null)state.Stock[node.Id]=node.Boxes;
            }
            if(state?.BonusSlots!=null){
                var items=HiveScoutWrite.Items(route).ToArray();
                string bits=state.BonusSlots;
                if(bits.Length!=items.Length||bits.Any(ch=>ch!='0'&&ch!='1')){result=false;return;}
                for(int i=0;i<bits.Length;i++)if(bits[i]=='1'){
                    if(items[i].Id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)){result=false;return;}
                    items[i].ChallengeKind=2;
                    state.Added++;
                }
            }
            if(state!=null)HiveLoot.Bind(route,state);
        }
    }
}