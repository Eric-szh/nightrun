using System;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector {
    // TerminalMenu handles the three wall cells. Keep L09 available for movement.
    internal sealed class ChipConsole {
        readonly Battle room;
        readonly CoreDefense core;
        readonly Image screen;
        readonly Sprite idle,online;
        readonly RectTransform pad;
        RectTransform tip;
        TextMeshProUGUI message;
        float nextCheck,confirmedUntil;
        bool hasChip,wasActive,failed;
        string previous;
        internal ChipConsole(Battle b,RectTransform floor,RectTransform objects,float ox,float oy,float size){
            room=b;core=CoreDefense.For(b);
            idle=DistrictArt.Load("hive_c_terminal_idle",432,210);
            online=DistrictArt.Load("hive_c_terminal_online",432,210);
            float x=NorthPlan.Center.X*size,y=NorthPlan.Center.Y*size;
            wasActive=core.Elapsed>=0;
            var shell=DistrictArt.Rect(floor,"Terminal",x-size,y-1.45f*size,3*size,1.45f*size);
            screen=DistrictArt.Picture(shell,wasActive?online:idle,Color.white);
            pad=DistrictArt.Rect(floor,"Socket",x,y,size,size);
            DistrictArt.Picture(pad,DistrictArt.Load("hive_socket",144,144),Color.white);
            pad.gameObject.SetActive(!wasActive);
            try{
                tip=DistrictArt.Rect(objects.parent,"Director.ChipHint",ox+x-1.1f*size,oy+y-1.98f*size,3.2f*size,.48f*size);
                tip.SetSiblingIndex(objects.GetSiblingIndex()+1);
                DistrictArt.Picture(tip,null,new Color(.07f,.08f,.11f,.96f));
                message=(TextMeshProUGUI)ModReflect.CallStatic("NightRun.Ui","Text",tip,
                    0f,0f,3.2f*size,.48f*size,.24f*size,TextAlignmentOptions.Center,Color.white,"");
                message.raycastTarget=false;
                message.enableWordWrapping=false;
                tip.gameObject.SetActive(false);
            }catch(Exception e){DisableHint(e);}
        }
        void DisableHint(Exception e){
            failed=true;Close();
            Director.Warn("终端浮签不可用，沿用战场提示 "+e.Message);
        }
        internal void Close(){DistrictArt.Remove(tip);tip=null;}
        internal static string Prompt(bool started,bool confirm,bool standing,bool enough,bool chip){
            if(started)return confirm?"中枢已启动":null;
            if(!standing)return null;
            if(!enough)return "行动点不足";
            return chip?"左键点击终端装入芯片":"缺少指挥芯片";
        }
        internal void Refresh(bool busy){
            if(screen==null)return;
            bool active=core.Elapsed>=0;
            if(active!=wasActive){
                screen.sprite=active?online:idle;
                pad.gameObject.SetActive(!active);
                wasActive=active;
                confirmedUntil=active?Time.unscaledTime+1.8f:0f;
            }
            if(failed||tip==null)return;
            try{
                var p=room.Player;
                bool at=!busy&&!room.IsOver&&p!=null&&!p.Down&&p.Pos==NorthPlan.Center;
                bool test=Practice.Is(room);
                bool live=HiveStrip.Live?.Room==room;
                bool enough=at&&p.AP>=room.Cfg.CostOther;
                if(at&&!active&&enough&&(test||live)){
                    if(test)hasChip=Practice.Current.Modules>0;
                    else if(Time.unscaledTime>=nextCheck){
                        nextCheck=Time.unscaledTime+.5f;
                        hasChip=AccessCard.FindModule()!=null;
                    }
                }else nextCheck=0;
                var line=Prompt(active,at&&Time.unscaledTime<confirmedUntil,at&&(test||live),enough,hasChip);
                if(line==previous)return;
                previous=line;
                tip.gameObject.SetActive(line!=null);
                if(line!=null){
                    message.text=line;
                    message.color=active?new Color(.48f,1f,.65f):!enough||!hasChip?
                        new Color(1f,.55f,.48f):new Color(1f,.82f,.32f);
                }
            }catch(Exception e){DisableHint(e);}
        }
    }
}
