using System;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Native scouting preserves the per-slot id, condition, units, and grade.
    // Version and difficulty protect the cache from crossing difficulty profiles.
    [HarmonyPatch(typeof(Scouting),nameof(Scouting.Encode))]
    internal static class HiveScoutWrite {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal const string WithChips="NRD31:",PrefixText="NRD30:",BeforeKit="NRD29:",Previous="NRD28:",Prior="NRD27:",Earlier="NRD26:",Old="NRD15:";
        internal static string Signature(Route route,HiveScore score,HiveOptions profile)=>Check(HiveAlert.CacheKey(route)+profile.Code+"|" +
            Challenge.Encode(route.Challenge)+"|"+score.Cap+"|"+score.Total+"|"+score.Paid);
        internal static System.Collections.Generic.IEnumerable<BoxItem> Items(Route route)=>
            route.Nodes.Where(n=>n.Boxes!=null).SelectMany(n=>n.Boxes).SelectMany(b=>b);
        internal static string Check(string body){
            using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(body)));
        }
        static void Postfix(Route __0,ref string __result){
            if(__0?.SiteId!=HiveSite.Id||!HiveLoot.Trips.TryGetValue(__0,out var t))return;
            string body=t.Key+":"+t.Rates.Mask+":"+t.Rates.V+":"+t.Rates.C+":"+t.Jackpots+":"+__result;
            bool chips=!t.Legacy&&(t.ChipMask!=0||t.LiveAdopted);
            if(!t.Legacy){
                string bits=string.Concat(Items(__0).Select(x=>x.ChallengeKind==2?"1":"0"));
                if(chips)bits=(t.ChipMask|(t.LiveAdopted?4:0))+"."+bits;
                body=Signature(__0,t.Score,t.Rates.Profile)+":"+t.KitState+"."+bits+":"+body;
            }
            __result=(t.Legacy?Old:chips?WithChips:PrefixText)+Check(body)+":"+body;
        }
    }
    [HarmonyPatch(typeof(Scouting),nameof(Scouting.Decode))]
    internal static class HiveScoutRead {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Route __0,ref string __1,ref bool __result,out HiveLoot.Trip __state){
            __state=null;
            if(__0?.SiteId!=HiveSite.Id||string.IsNullOrEmpty(__1))return true;
            if(HiveLoot.Trips.TryGetValue(__0,out var existing)){__result=true;return false;}
            bool old=__1.StartsWith(HiveScoutWrite.Old,StringComparison.Ordinal);
            bool previous=__1.StartsWith(HiveScoutWrite.Previous,StringComparison.Ordinal)||
                __1.StartsWith(HiveScoutWrite.Prior,StringComparison.Ordinal)||
                __1.StartsWith(HiveScoutWrite.Earlier,StringComparison.Ordinal);
            bool preKit=__1.StartsWith(HiveScoutWrite.BeforeKit,StringComparison.Ordinal);
            bool chips=__1.StartsWith(HiveScoutWrite.WithChips,StringComparison.Ordinal);
            if(!old&&!previous&&!preKit&&!chips&&!__1.StartsWith(HiveScoutWrite.PrefixText,StringComparison.Ordinal))return true;
            var meta=__1.Split(new[]{':'},old?3:5);
            if(meta.Length!=(old?3:5)||meta[1]!=HiveScoutWrite.Check(__1.Substring(meta[0].Length+meta[1].Length+2))){
                __result=false;return false;
            }
            var x=("::"+meta[old?2:4]).Split(new[]{':'},8);
            int d=(int)__0.Difficulty;
            if(x.Length!=8||
               !x[2].StartsWith(d+".",StringComparison.Ordinal)||!ulong.TryParse(x[2].Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out var seed)||
               !int.TryParse(x[3],out int mask)||mask<0||mask>31||!int.TryParse(x[4],out int v)||v<25||v>300||
               !int.TryParse(x[5],out int c)||c<25||c>300||!int.TryParse(x[6],out int n)||n<0||n>d+1){
                __result=false;return false;
            }
            var opt=HiveRates.ForRoute(__0);
            // Pre-29 stocks are already paid. Keep all remaining items and bonus tags,
            // but retired challenge bits belong only to recorded battle setups.
            if(old||previous)
                opt=new HiveRates(opt.Mask,v,c){Native=previous}.WithProfile(opt.Profile);
            else if(opt.V!=v||opt.C!=c||opt.Mask!=mask){__result=false;return false;}
            var score=HiveScore.Of(__0,opt,HiveProgress.Config);
            if(!old&&!previous&&HiveScoutWrite.Signature(__0,score,opt.Profile)!=meta[2]){__result=false;return false;}
            int kit=0;
            string bits=old?null:meta[3];
            if(!old&&!previous&&!preKit){
                if(bits.Length<2||bits[1]!='.'||bits[0]<'0'||bits[0]>'4'){__result=false;return false;}
                kit=bits[0]-'0';bits=bits.Substring(2);
            }
            int flags=0;
            if(chips){
                if(bits.Length<2||bits[1]!='.'){__result=false;return false;}
                flags=bits[0]-'0';bits=bits.Substring(2);
                if(flags!=1&&(d!=2||(flags!=4&&flags!=5&&flags!=7))){__result=false;return false;}
            }
            __state=new HiveLoot.Trip(d,opt,seed){Jackpots=n,ChipMask=flags&3,LiveAdopted=(flags&4)!=0,Legacy=old,Score=score,Supplemented=true,BonusSlots=bits,KitState=kit};
            __1=x[7];return true;
        }
        static void Postfix(Route __0,HiveLoot.Trip __state,ref bool __result){
            if(!__result||__0?.SiteId!=HiveSite.Id||HiveLoot.Trips.TryGetValue(__0,out _))return;
            var rules=HiveLoot.Tables[(int)__0.Difficulty];
            int seen=0;
            foreach(var node in __0.Nodes){
                if(node.Boxes==null)continue;
                if(__state==null)HiveLoot.Legacy.GetValue(node,_=>new object());
                foreach(var box in node.Boxes){
                    // Migrate only an unclaimed old Master L15 roll. Never rewrite player property.
                    if(__state!=null&&rules.Level==2&&node.Id==6&&node.Boxes.Count>1&&ReferenceEquals(box,node.Boxes[1]))
                        foreach(var e in box)if(!e.Foreign&&e.Kept==null&&e.Id=="turbo_booster_hypertech")e.Id=HiveSupplies.Electronic;
                    bool center=node.Id==6&&node.Boxes.Count>1&&ReferenceEquals(box,node.Boxes[1]);
                    if(__state==null)box.RemoveAll(item=>!item.Foreign&&
                        (rules.Banned.Contains(item.Id)||item.Id?.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)==true));
                    else if(box.Any(item=>!item.Foreign&&(rules.Banned.Contains(item.Id)||string.IsNullOrEmpty(item.Id)||
                        item.Id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)&&(!center||!HiveChipSettlement.Keep(__state,item,ref seen))))){__result=false;return;}
                }
                if(__state!=null)__state.Stock[node.Id]=node.Boxes;
            }
            if(__state?.BonusSlots!=null){
                var items=HiveScoutWrite.Items(__0).ToArray();
                string bits=__state.BonusSlots;
                if(bits.Length!=items.Length||bits.Any(ch=>ch!='0'&&ch!='1')){__result=false;return;}
                for(int i=0;i<bits.Length;i++)if(bits[i]=='1'){
                    if(items[i].Id.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)){__result=false;return;}
                    items[i].ChallengeKind=2;
                    __state.Added++;
                }
            }
            if(__state!=null)HiveLoot.Bind(__0,__state);
        }
    }
}