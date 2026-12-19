using System;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    // Never resolve a game delegate during Harmony installation. The route is
    // already visible and the mod registered when the first Update runs.
    [HarmonyPatch("NightRun.RunSession","ShowRoute",MethodType.Normal)]
    internal static class SceneWarmup
    {
        static int next;
        static bool pending, completed;
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"ShowRoute")!=null);
        static void Postfix(Route ____route){
            bool district=Director.HiveAvailable && ____route?.SiteId==HiveSite.Id && HiveStrip.Playback==0 && Practice.Current==null;
            RoomParts.Route(district);
            pending=!completed && district;
        }
        internal static void Cancel(){pending=false;RoomParts.Cancel();}
        internal static void Tick(Battle visible){
            if(!pending || visible!=null){
                RoomParts.Tick(visible);
                return;
            }
            if(visible!=null || !Director.HiveAvailable || HiveStrip.Playback!=0 ||
                Practice.Current!=null || CustomUIManager.Instance==null)return;
            // At most one task per frame. Missing or skipped work always has
            // a lazy path, including when the player opens a room immediately.
            int task=next++;
            try{
                switch(task){
                    case 0: _=DistrictArt.Sprites;break;
                    case 1: case 2: case 3: HiveStrip.PrepareSession(task-1);break;
                    case 4: UnitBars.PrepareScale();break;
                    case 5: UnitBars.PrepareTemp();break;
                    case 6: AttackRefresh.PrepareMarks();break;
                    case 7: ResponseLog.PrepareLog();break;
                    case 8: Director.PrepareToast();break;
                    case 9: PatientOutline.PrepareScale();break;
                    case 10: PatientOutline.PrepareMark();break;
                    case 11: PatientOutline.PrepareOutline();break;
                    case 12:
                        if(CustomUIManager.Instance.GetSprite("nightrun:nr_body",true)!=null)PatientOutline.WarmBody();
                        break;
                    case 13: Director.PrepareRescue(false);break;
                    case 14: Director.PrepareRescue(true);break;
                    case 15: DistrictArt.PrepareOutline();break;
                    case 16: DistrictArt.WarmProp("cover",108);break;
                    case 17: DistrictArt.WarmProp("crate",111);break;
                    case 18: DistrictArt.WarmProp("crate_target",111);break;
                    case 19: HiveLog.PrepareLine();break;
                    case 20: PlayerGauge.PrepareSet();break;
                    case 21: PlayerGauge.PrepareDraw();break;
                    case 22: RangeDrawing.PrepareBox();break;
                    case 23: RoomParts.PrepareRect();break;
                    case 24: DistrictZoom.Bind();break;
                    case 25: if(Director.Layout353 && TipMeasure.Supported())TipMeasure.Bind();break;
                    // Badge measures visible characters after stripping markup.
                    // Prime its constant expression outside the first shot.
                    case 26: if(Director.Layout353)System.Text.RegularExpressions.Regex.Replace("<b>1</b>","<[^>]*>","");break;
                }
            }catch(Exception){ /* Lazy binding remains available on entry. */ }
            if(task==26){
                completed=true;pending=false;
            }
        }
    }
}
