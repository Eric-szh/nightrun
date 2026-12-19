using System;
using System.Collections;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // NightRun 0.3.5.2 adds PlateDrops. Keep combat-only machine armour out of
    // capture without touching original enemies, their rolls or remaining durability.
    // Older builds lack even the PlateDrop type, so avoid a static reference to it.
    [HarmonyPatch(typeof(Battle),"PlateDrops")]
    internal static class MachinePlateDrops {
        static bool Prepare()=> !DirectorHost.UseLegacy && (NightRunApi.Plates == null);
        static void Postfix(Battle __instance,IList __result){
            if(!Machines.Active(__instance))return;
            for(int i=__result.Count-1;i>=0;i--){
                int id=ModReflect.Get<int>(__result[i],"UnitId");
                if(Machines.Of(__instance,__instance.Find(id))!=null)__result.RemoveAt(i);
            }
        }
    }

    internal static class MachinePlates {
        internal const int HeavyPenalty=1;
        // Rows are Normal / Expert / Master. Columns follow Frames.Kind.
        static readonly string[,] Models={
            {ArmorDefs.PlateLight,ArmorDefs.PlateLight,ArmorDefs.PlateLight,ArmorDefs.PlateStandard},
            {ArmorDefs.PlateLight,ArmorDefs.PlateLight,ArmorDefs.PlateStandard,ArmorDefs.PlateSpecial},
            {ArmorDefs.PlateStandard,ArmorDefs.PlateLight,ArmorDefs.PlateSpecial,ArmorDefs.PlateHeavy}
        };
        internal static string Description(RunDifficulty difficulty){
            string Name(int kind){
                switch(Models[(int)difficulty,kind]){
                    case ArmorDefs.PlateLight:return "轻型";
                    case ArmorDefs.PlateStandard:return "标准";
                    case ArmorDefs.PlateSpecial:return "特种";
                    default:return "重型（移动 -"+HeavyPenalty+" 格）";
                }
            }
            return "含增援，每台一块。裂爪"+Name(Frames.Claw)+"、寻迹者"+Name(Frames.Tracker)+
                "、校准者"+Name(Frames.Calibrator)+"、破障者"+Name(Frames.Breaker);
        }
        internal static void Equip(Battle b,Unit u,int kind){
            // A kit belongs to the combat unit. Never mint an inventory item or a drop.
            var plate=ArmorDefs.New(Models[(int)b.Difficulty,kind],b.Cfg);
            u.Kit=ArmorKit.Of(new[]{plate});
            u.Kit.FillTemp();
            u.ArmorWeight=u.Kit.Weight(b.Cfg);
        }
        // Unit snapshots already include the native kit. RoomMemory recreates enemies
        // from scratch, so persist only the two mutable values in the existing post.
        internal static int[] Capture(Unit u){
            var pieces=u.Kit?.Pieces;
            return pieces!=null&&pieces.Length==1&&pieces[0].Plate?
                new[]{pieces[0].Dur,pieces[0].Temp}:null;
        }
        internal static void Restore(Unit u,int[] wear){
            if(wear==null||wear.Length!=2||u.Kit==null||u.Kit.Pieces.Length!=1)return;
            var plate=u.Kit.Pieces[0];
            if(!plate.Plate)return;
            plate.Dur=Math.Max(0,Math.Min(wear[0],plate.Max));
            plate.Temp=Math.Max(0,Math.Min(wear[1],plate.TempHp));
        }
    }
}
