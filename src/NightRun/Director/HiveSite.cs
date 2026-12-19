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
        internal const string Id = Sites.HiveId;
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
        internal static readonly SiteDef Site = HiveDistrict.Site;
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

        internal static NightRun.LocationCard Card() => new NightRun.LocationCard {
            Id=Id, Built=true, Sweep=true, Tier=TravelTier, Rooms=HiveDistrict.Stops.Length,
            LootTables=new[]{"thieves_den"}, Picture=CardPicture(),
            WhoText=()=>"裂爪、寻迹者、校准者、破障者",
            DangersText=()=>"中枢启动后，敌人分批增援",
            LootText=()=>"需指挥芯片开启中枢，获取中枢物资",
            StoryText=()=>"废弃的分拣站里，母机还在调度改造体。趁它们眩晕或短路后拆解，能取出零件。"
        };
    }

    internal static class HiveSetup {
        internal static void Configure(Route __0,RouteNode __1,RoomSetup __result) {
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
        static bool Prepare() => !DirectorHost.UseLegacy;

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
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Unit __0,Battle ____b,ref string __result) {
            if(____b!=null && HiveStrip.Owns(____b) && HiveStrip.Context.Looks!=null && ClawLooks.Eligible(__0))
                __result=Salvage.For(____b)?.Chassis==__0.Id?"改造体·残损巡守":Frames.NameOf(____b,__0);
            else if(__0!=null && Salvage.For(____b)?.Chassis==__0.Id)__result="改造体·残损巡守";
            else if(HiveSite.Actor(____b,__0) && !HiveCommand.HasActors(____b)) __result="改造体·"+__0.Id.ToString("00");
        }
    }
}
