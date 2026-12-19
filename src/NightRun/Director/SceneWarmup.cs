using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    // Never resolve a game delegate during Harmony installation. The route is
    // already visible and the mod registered when the first Update runs.
    internal static class SceneWarmup
    {
        static int next;
        static bool pending, completed;

        internal static void After(Route route){
            bool district=Director.HiveAvailable && route?.SiteId==HiveSite.Id && HiveStrip.Playback==0 && Practice.Current==null;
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
                    case 4: AttackRefresh.PrepareMarks();break;
                    case 5: ResponseLog.PrepareLog();break;
                    case 6: Director.PrepareToast();break;
                    case 7: PatientOutline.PrepareScale();break;
                    case 8: PatientOutline.PrepareMark();break;
                    case 9: PatientOutline.PrepareOutline();break;
                    case 10:
                        if(CustomUIManager.Instance.GetSprite("nightrun:nr_body",true)!=null)PatientOutline.WarmBody();
                        break;
                    case 11: Director.PrepareRescue(false);break;
                    case 12: Director.PrepareRescue(true);break;
                    case 13: DistrictArt.PrepareOutline();break;
                    case 14: DistrictArt.WarmProp("cover",108);break;
                    case 15: DistrictArt.WarmProp("crate",111);break;
                    case 16: DistrictArt.WarmProp("crate_target",111);break;
                    case 17: HiveLog.PrepareLine();break;
                    case 18: DistrictZoom.Bind();break;
                    case 19: if(Director.Layout353 && TipMeasure.Supported())TipMeasure.Bind();break;
                    // Badge measures visible characters after stripping markup.
                    // Prime its constant expression outside the first shot.
                    case 20: if(Director.Layout353)System.Text.RegularExpressions.Regex.Replace("<b>1</b>","<[^>]*>","");break;
                }
            }catch(Exception){ /* Lazy binding remains available on entry. */ }
            if(task==20){
                completed=true;pending=false;
            }
        }
    }
}
