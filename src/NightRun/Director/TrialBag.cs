using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NightRunRatDirector {
    // A single room owns its ground and pack. Never swap EmporiumEntry fields or
    // place trial objects in RunSession, even temporarily.
    internal sealed class TrialBag : IDisposable {
        internal const int Width=12,Height=9;
        internal readonly List<InputActionHandler> Inputs=new List<InputActionHandler>();
        internal TrialLoadout Loadout;
        internal bool Exploring;
        GameGridInventory ground=>Exploring?EmporiumEntry.Instance?.afterhourInventory as GameGridInventory:Loadout?.Ground;
        internal bool Open {get;private set;}
        int destroyed;
        string note;
        float until;
        internal string Notice=>note!=null && Time.unscaledTime<until?note:null;
        internal const float WarningSeconds=6f;
        internal bool Warning {get;private set;}

        internal void EnsureGround(){
            if(ground==null)throw new InvalidOperationException("外出地面未就绪");
        }
        internal static int Deposit(GameGridInventory dest,GameItem item,Action<GameItem> discard){
            if(dest==null||item==null||item.parentInventory!=null||item.unitCount<=0)
                throw new InvalidOperationException("落地物品状态无效");
            // Only the remainder is still represented by the unparented source
            // after a partial stack transfer. Never destroy a placed stack.
            int left=GraphUtils.TryAcceptAll(dest,item,-1);
            if(left>0){
                if(item.parentInventory!=null)throw new InvalidOperationException("剩余物品仍在容器内");
                discard(item);
            }
            return left;
        }
        internal void From(GameGridInventory source,GameItem item){
            if(!ReferenceEquals(item.parentInventory,source))return;
            EnsureGround();
            if(!source.Expel(item))throw new InvalidOperationException("无法移出拆出物");
            Drop(item);
        }
        internal void Drop(GameItem item){
            if(item==null||item.parentInventory!=null||item.unitCount<=0)return;
            string name=item.identifier;
            int total=item.unitCount;
            try{
                EnsureGround();
                name=item.GetDisplayName(true);
                int lost=Deposit(ground,item,x=>x.Destroy());
                if(lost>0){
                    destroyed+=lost;
                    Notify("地面空间不足，已销毁 "+name+" × "+lost+
                        (lost<total?"　已落地 × "+(total-lost):"")+"　本局溢出销毁 "+destroyed+" 件",true);
                }else if(!Warning||Notice==null)
                    Notify(name+" × "+total+" 已放到地面",false);
            }catch(Exception ex){
                Debug.LogWarning("[长夜指挥] 拆解落地 "+ex);
                if(item.parentInventory==null){
                    int left=item.unitCount;
                    item.Destroy();
                    destroyed+=left;
                    Notify("落地失败，已销毁 "+name+" × "+left,true);
                }else Notify("物品已移动，请检查地面。",true);
            }
        }
        internal void FailureNotice(string message)=>Notify(message,true);
        internal void Notify(string message,bool alarm){
            note=message;Warning=alarm;until=Time.unscaledTime+(alarm?WarningSeconds:3f);
            if(alarm)Debug.LogWarning("[长夜指挥] "+message);
        }
        GameItem requested;
        internal void RequestFlash(GameItem item){
            if(Open && requested==null)requested=item;
        }
        public void Dispose(){
            requested=null;
            Open=false;
            Loadout?.Dispose();Loadout=null;
        }
    }

    // Intercept only the current trial machine's collector. The store's normal
    // overflow chain would otherwise be able to send salvage to a real inventory.
    [HarmonyPatch(typeof(GraphUtils),"EmporiumTryAdd",new[]{typeof(GraphNodeStorage),typeof(GameItem)})]
    internal static class TrialMachineYield {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(GraphNodeStorage __0,GameItem __1){
            var p=HiveStrip.Context;
            if(p?.Strip.Grid?.IsCollector(__0)!=true)return true;
            p.Bag.Drop(__1);return false;
        }
    }

    public sealed partial class Director {
        static Func<bool> rescuePlaying,rescueIntro;
        internal static void PrepareRescue(bool intro){
            var target=typeof(NightRun.Rules.Battle).Assembly.GetType(Practice.View);
            if(intro)rescueIntro??=ModReflect.StaticMethod<Func<bool>>(target,"get_IntroOn");
            else rescuePlaying??=ModReflect.StaticMethod<Func<bool>>(target,"get_Playing");
        }
        bool RescueBusy(){
            try{
                if(rescuePlaying==null)PrepareRescue(false);
                if(rescueIntro==null)PrepareRescue(true);
                return rescuePlaying()||rescueIntro();
            }catch(Exception){return ViewBusy();}
        }
        string RescueBanner(NightRun.Rules.Battle room,float now,bool blocked){
            if(room==null||!ReferenceEquals(fieldBattle,room)||room.IsOver||HiveStrip.Playback!=0)return null;
            var site=Salvage.For(room);
            if(site?.HasRescueNotice!=true)return null;
            return site.RescueNotice(now,blocked||cardJob!=null||RescueBusy());
        }

        GUIStyle rescueFace;
        GUIContent rescueLabel;
        Rect rescueArea;
        int rescueWidth,rescueHeight;

        // Use the top strip for the rescue text without resizing the standard HUD.
        static Rect FitRescue(GUIStyle style,GUIContent label,int width,int height){
            style.alignment=TextAnchor.MiddleCenter;
            style.fontStyle=FontStyle.Bold;
            style.wordWrap=false;
            // 34 px at 1080p, 42 px at 1440p. Bound ultrawide by screen height.
            float scale=Mathf.Min(width/1920f,height/1080f);
            style.fontSize=Mathf.Clamp(Mathf.RoundToInt(10+24*scale),18,60);
            var size=style.CalcSize(label);
            while(size.x+2*style.fontSize>width&&style.fontSize>10){
                style.fontSize--;
                size=style.CalcSize(label);
            }
            float w=Mathf.Min(width-8,Mathf.Ceil(size.x+1.6f*style.fontSize));
            float h=Mathf.Ceil(Mathf.Max(size.y+8,1.6f*style.fontSize));
            return new Rect(Mathf.Round((width-w)*.5f),Mathf.Round(style.fontSize/7f),w,h);
        }

        Rect RescueArea(string message){
            if(rescueFace!=null&&rescueLabel.text==message&&rescueWidth==Screen.width&&rescueHeight==Screen.height)
                return rescueArea;
            rescueFace??=new GUIStyle(helpFace);
            rescueLabel??=new GUIContent();
            rescueLabel.text=message;
            rescueWidth=Screen.width;
            rescueHeight=Screen.height;
            return rescueArea=FitRescue(rescueFace,rescueLabel,rescueWidth,rescueHeight);
        }

        void DrawBattleNotice(Practice p){
            var bag=p.Bag;
            string message=(p.StorageOpen?bag.Loadout?.Trash.Hint:null)??bag.Notice;
            bool orange=bag.Warning&&bag.Notice!=null;
            bool rescueVisible=false;
            if(Event.current.type==EventType.Repaint){
                // Keep self-destruct warnings and inventory instructions on top.
                var rescue=RescueBanner(p.Room,Time.unscaledTime,message!=null||p.StorageOpen);
                if(rescue!=null){message=rescue;rescueVisible=true;}
            }
            if(message==null && !p.StorageOpen)return;
            var old=GUI.color;int depth=GUI.depth;
            try{
                float s=Math.Min(1.35f,Math.Min(Screen.width/1024f,Screen.height/660f));
                StylePanel(s);
                GUI.color=Color.white;GUI.depth=-1000;
                var r=rescueVisible?RescueArea(message):new Rect((Screen.width-880*s)/2,8*s,880*s,38*s);
                if(message==null && !bag.Open && p.Strip.Open)message=p.Strip.Grid.ProgressHint??p.Strip.Grid.AccessHint;
                if(message==null)message="使用自带工具拆解　压缩材料存入工具，散件落地　Esc 返回战斗";
                Paint(r,new Color(.025f,.06f,.085f,.97f));
                if(!rescueVisible){r.x+=12*s;r.width-=24*s;}
                Caption(r,message,rescueVisible?rescueFace:helpFace,
                    (orange||rescueVisible)?new Color(1f,.64f,.36f):new Color(.62f,.95f,.91f));
            }finally{GUI.color=old;GUI.depth=depth;}
        }
    }
}
