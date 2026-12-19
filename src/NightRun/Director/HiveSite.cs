using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    // Only the new site has this layout. Never replace an entry in Sites.All or AllCards.
    internal static class HiveSite
    {
        internal const string Id = "local.rat_director.hive09";
        internal const string Name = "改造体据点";
        // Only the board uses the two-skull rating. NeedsOn and StartNeeds read the travel tier.
        internal const int TravelTier = 1, BoardSkulls = 2;
        // 0.7.0 recording compatibility only. No new route references this map.
        internal static readonly string[] Map = {
            "############",
            "#...h...t.C#",
            "#.#...##...#",
            "#.h.....h..#",
            "P...##..t..E",
            "#.h.....h..#",
            "#...##...#.#",
            "#.C...t....#",
            "############"
        };
        internal static readonly SiteDef Site = HiveDistrict.Build();
        private static readonly ConditionalWeakTable<Battle,object> Rooms=new ConditionalWeakTable<Battle,object>();
        internal static bool Is(Battle b) => b!=null && (Rooms.TryGetValue(b,out _) || HiveCommand.HasActors(b));
        internal static bool Actor(Battle b,Unit u) => Is(b) && u!=null && !u.IsAlly && u.Def==EnemyDefs.Thief;
        internal static void Register(Battle b,RoomSetup setup)
        {
            HiveCommand.Register(b,setup);
            if(setup.SiteId!=Id || setup.Map==null || !setup.Map.SequenceEqual(Map)) return;
            Rooms.GetValue(b,_=>new object());
            // One short encounter with three opponents active immediately. Preserve difficulty ratios.
            b.EnemyDamagePct=(b.EnemyDamagePct*80+50)/100;
            // Native body, deck, animation and brain. Worn chassis trades durability for immunity to pain.
            foreach(var u in b.Units.Where(u=>Actor(b,u))) {
                u.FeelsPain=false;
                u.MaxHp=Math.Max(1,(u.MaxHp*56+50)/100);
                u.Hp=Math.Min(u.MaxHp,u.Hp);
            }
        }

        // Art.Get looks in its cache before adding the base mod's "nightrun:" prefix.
        static string CardPicture()
        {
            const string key="nrd_card_hive";
            try {
                var sprite=DistrictArt.Load(key,518,294);
                var cache=ModReflect.GetStatic<Dictionary<string,Sprite>>("NightRun.Art","Cache");
                cache[key]=sprite;
                return key;
            } catch(Exception e) {
                Director.Warn("改造体据点沿用旧配图 "+e.Message);
                return "nr_card_den";
            }
        }

        internal static object Card()
        {
            object card=ModReflect.New("NightRun.LocationCard");
            void Set(string k,object v)=>ModReflect.Set(card,k,v);
            Set("Id",Id); Set("Built",true); Set("Sweep",true); Set("Tier",TravelTier); Set("Rooms",HiveDistrict.Stops.Length);
            Set("LootTables",new[]{"thieves_den"});
            Set("Picture",CardPicture());
            Set("WhoText",(Func<string>)(()=>"裂爪、寻迹者、校准者、破障者"));
            Set("DangersText",(Func<string>)(()=>"中枢启动后，敌人分批增援"));
            Set("LootText",(Func<string>)(()=>"需指挥芯片开启中枢，获取中枢物资"));
            if(ModReflect.Has(card,"StoryText"))
                Set("StoryText",(Func<string>)(()=>"废弃的分拣站里，母机还在调度改造体。趁它们眩晕或短路后拆解，能取出零件。"));
            else
                Set("SuggestText",(Func<string>)(()=>"眩晕或短路后拆解"));
            return card;
        }
    }

    [HarmonyPatch(typeof(Sites),nameof(Sites.ById))]
    internal static class HiveLookup {
        static void Postfix(string __0,ref SiteDef __result) {
            if(Director.HiveAvailable && __0==HiveSite.Id) __result=HiveSite.Site;
        }
    }
    [HarmonyPatch(typeof(Sites),nameof(Sites.NameOf))]
    internal static class HiveLabel {
        static void Postfix(string __0,ref string __result) {
            if(__0==HiveSite.Id) __result=HiveSite.Name;
        }
    }
    [HarmonyPatch("NightRun.TargetBoard","ById",MethodType.Normal)]
    internal static class HiveCardLookup {
        static void Postfix(string __0,ref object __result) {
            if(Director.HiveAvailable && __0==HiveSite.Id) __result=HiveSite.Card();
        }
    }
    [HarmonyPatch("NightRun.RunSession","RoomSetupFor",MethodType.Normal)]
    internal static class HiveSetup {
        static void Postfix(Route __0,RouteNode __1,RoomSetup __result) {
            if(Director.HiveAvailable && __0?.SiteId==HiveSite.Id && __result!=null) { HiveNews.Prepare(__0,__result);
                if(__1?.Layout?.Corridor==true){
                    __result.SiteId=HiveSite.Id;
                    HiveModifiers.Prepare(__0,__result);
                    return;
                }
                HiveDistrict.Prepare(__1,__result,HiveNews.For(__0).Extra(__1.Id)+HiveAlert.Extra(__0,__1)); Station.Setup(__0,__1,__result); Frames.Prepare(__0,__1,__result); }
        }
    }
    [HarmonyPatch(typeof(Battle),MethodType.Constructor,new Type[]{typeof(RoomSetup),typeof(RulesConfig),typeof(ulong)})]
    internal static class HiveSpawn {
        // The reception station is on alert from the first round, including native replay reconstruction.
        [ThreadStatic] internal static RoomSetup Building;
        static void Prefix(RoomSetup __0,out RoomSetup __state) {
            __state=Building;
            Building=Director.HiveAvailable && __0?.SiteId==HiveSite.Id ? __0 : null;
            if(Building!=null && __0.Map!=null && __0.Map.SequenceEqual(HiveSite.Map))
                __0.SiteAlerted=true;
        }
        static void Finalizer(RoomSetup __state)=>Building=__state;
        static void Postfix(Battle __instance,RoomSetup __0,ulong __2) {
            if(!Director.HiveAvailable || __0?.SiteId!=HiveSite.Id)return;
            HiveSite.Register(__instance,__0);
            HiveModifiers.Attach(__instance,__0);
            Station.Register(__instance,__0,__2);
            if(!Frames.Corridor(__instance,__0,__2))Frames.Attach(__instance,__0);
        }
    }
    [HarmonyPatch("NightRun.BattleView","KindName",MethodType.Normal)]
    internal static class HiveName {
        static void Postfix(Unit __0,Battle ____b,ref string __result) {
            if(____b!=null && HiveStrip.Owns(____b) && HiveStrip.Context.Looks!=null && ClawLooks.Eligible(__0))
                __result=Salvage.For(____b)?.Chassis==__0.Id?"改造体·残损巡守":Frames.NameOf(____b,__0);
            else if(__0!=null && Salvage.For(____b)?.Chassis==__0.Id)__result="改造体·残损巡守";
            else if(HiveSite.Actor(____b,__0) && !HiveCommand.HasActors(____b)) __result="改造体·"+__0.Id.ToString("00");
        }
    }
}
