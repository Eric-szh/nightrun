using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    internal sealed class HiveNews {
        internal readonly int Code;
        internal readonly string Id,Name,Tip;
        HiveNews(int code,string id,string title,string name,string text){
            Code=code;Id=id;Name=name;Tip=text+"\n起因：报纸上的“"+title+"”";
        }
        internal static readonly HiveNews None=new HiveNews(0,"","","","");
        internal static readonly HiveNews[] All={
            None,
            new HiveNews(1,"stationWideBlackout","谁把灯关了？","摸黑干活","全站停电，改造体也看不远了。今晚改造体的察觉范围减少 1 格。"),
            new HiveNews(2,"seedShortage","营养果种子遭劫！","以为你是小偷","种子被抢后，改造体还在四处找人。今晚每间屋子头一次进去时，改造体就已经在搜索了。"),
            new HiveNews(3,"rev_mobilization_secret","武器需求增加","忙着赶工","收枪的人开价很高，分拣站也在赶工。今晚每个战斗房间多 1 名校准者。"),
            new HiveNews(4,"powerShortage","下层区电力不足","电不够用","下层区供电不足。今晚改造体每次少走 1 格，至少能走 1 格。"),
            new HiveNews(5,"medicalSuppliesShortage","发现假冒医疗用品！","查验药品","有人在查假药。今晚医材冷库里多了 2 名守卫，没另作调派时都是裂爪。")
        };
        internal static HiveNews Pick(HashSet<string> ids){
            if(ids!=null)foreach(var n in All)if(n.Code!=0&&ids.Contains(n.Id))return n;
            return None;
        }
        static Func<HashSet<string>> read;
        internal static HiveNews Today(){
            if(!Director.HiveAvailable)return None;
            try {
                read??=ModReflect.StaticMethod<Func<HashSet<string>>>(typeof(Battle).Assembly.GetType(HiveBoard.Target),"TodayNews");
                return Pick(read());
            }catch(Exception e){if(!warned){warned=true;Director.Warn("读取据点新闻失败 "+e.GetType().Name);}return None;}
        }
        static bool warned;
        static readonly ConditionalWeakTable<Route,HiveNews> Routes=new ConditionalWeakTable<Route,HiveNews>();
        static readonly ConditionalWeakTable<RoomSetup,HiveNews> Setups=new ConditionalWeakTable<RoomSetup,HiveNews>();
        static readonly ConditionalWeakTable<Battle,HiveNews> Rooms=new ConditionalWeakTable<Battle,HiveNews>();
        internal static HiveNews For(Route r)=>Routes.GetValue(r,_=>HiveBoard.Enabled?Today():None);
        internal static HiveNews For(Battle b)=>Rooms.TryGetValue(b,out var n)?n:None;
        internal static void Prepare(Route r,RoomSetup rs)=>Setups.GetValue(rs,_=>For(r));
        internal static void Attach(Battle b,RoomSetup rs){
            if(rs!=null&&Setups.TryGetValue(rs,out var n))Rooms.GetValue(b,_=>n);
        }
        internal static void Copy(Battle b,Battle c){if(Rooms.TryGetValue(b,out var n))Rooms.GetValue(c,_=>n);}
        internal static void Codec(RecVisitor v,RoomSetup rs){
            if(v.Reading){
                var a=v.IA("NRD08440",null);
                Setups.Remove(rs);
                if(a!=null&&a.Length==1&&a[0]>0&&a[0]<All.Length)Setups.Add(rs,All[a[0]]);
            }else if(Setups.TryGetValue(rs,out var n)&&n.Code!=0)v.IA("NRD08440",new[]{n.Code});
        }
        internal int Extra(int room)=>room<0||room>=7?0:Code==3?1:Code==5&&room==3?2:0;
        internal string Hint(int room)=>Extra(room)==0?"":Code==3?"\n今晚另有 1 名校准者":"\n今晚增派 2 名守卫（计入挑战替换）";
    }
    // Scope the label to InfoRows. Never pass a fabricated TonightKind to NightRun.
    [HarmonyPatch("NightRun.TargetBoard","InfoRows")]
    internal static class NewsRow {
        [ThreadStatic] internal static HiveNews Current;
        static bool Prepare()=> !DirectorHost.UseLegacy && (NightRunApi.Board==null);
        // Both hidden measurement and visible rendering read the site row before
        // drawing Tonight. Bind to this specific config and preserve any existing row.
        internal static void EnsureLoot(RulesConfig cfg){
            cfg.EnsureSite(HiveSite.Id,new RulesConfig.SiteLootRow());
        }
        static void Prefix(object __4,RulesConfig __6,out HiveNews __state){
            __state=Current;
            Current=HiveNews.None;
            if(__4==null||!HiveBoard.Is(__4))return;
            EnsureLoot(__6);
            Current=HiveNews.Today();
        }
        static void Finalizer(HiveNews __state)=>Current=__state;
    }
    [HarmonyPatch("NightRun.TargetBoard","TonightName")]
    internal static class NewsLabel {
        static bool Prepare()=> !DirectorHost.UseLegacy && (NightRunApi.Board==null);
        static void Postfix(ref string __result){if(NewsRow.Current?.Code>0)__result=NewsRow.Current.Name;}
    }
    [HarmonyPatch("NightRun.TargetBoard","TonightTip")]
    internal static class NewsTip {
        static bool Prepare()=> !DirectorHost.UseLegacy && (NightRunApi.Board==null);
        static void Postfix(string __1,ref string __result){
            if(__1==HiveSite.Id&&NewsRow.Current?.Code>0)__result=NewsRow.Current.Tip;
        }
    }
}

