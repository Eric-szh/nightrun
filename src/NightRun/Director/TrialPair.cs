using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector {
    // The native ground, equipment, toolbox and machine all keep their own
    // controls and docking parents. Do not grant pointer input to the store.
    internal sealed class TrialPair {
        PixelWindow floor,main,drop,pack,tools;
        readonly List<GraphicRaycaster> paused=new List<GraphicRaycaster>();
        readonly List<PixelWindow> windows=new List<PixelWindow>();
        GameObject shade;
        bool wasHovering,hoverSet;
        bool packUp,toolsUp;
        bool restoreSelector,restoreMenu,restoreButtons,restoreMulti;
        TrialLoadout owner;
        int width,height;
        internal bool Visible=>floor!=null && main!=null && floor.IsVisible() && main.IsVisible();
        void EnableWindow(PixelWindow w){
            if(w==null||windows.Contains(w))return;
            windows.Add(w);
            var root=w.rectTransform.gameObject;
            if(root.GetComponent<Canvas>()==null)root.AddComponent<Canvas>();
            var ray=root.GetComponent<GraphicRaycaster>();
            if(ray==null)ray=root.AddComponent<GraphicRaycaster>();
            ray.enabled=true;
            for(var parent=w.rectTransform.parent;parent!=null;parent=parent.parent){
                var r=parent.GetComponent<GraphicRaycaster>();
                if(r!=null&&r.enabled){paused.Add(r);r.enabled=false;}
            }
        }
        internal void Show(TrialLoadout kit,PixelWindow second,bool dismantling=false){
            owner=kit;floor=kit.Floor;main=second;drop=dismantling?kit.Trash.Window:null;
            var menu=ItemContextHandler.current;
            var select=ItemSelectHandler.current;
            // The native selection holds references to its original inventories.
            // Clear them before admitting input on a different desktop.
            var multi=ItemMultiSelectHandler.current;
            if(multi!=null){
                if(!multi.enabled)restoreMulti=multi.Enable();
                else multi.UpdateReset();
            }
            var buttons=SelectableElementHandler.current;
            if(buttons!=null){
                if(!buttons.enabled)restoreButtons=buttons.Enable();
                else buttons.UpdateReset(); // drop any press inherited from the store
            }
            if(menu!=null && !menu.enabled)restoreMenu=menu.Enable();
            if(select!=null){
                if(!select.enabled)restoreSelector=select.Enable();
                if(select.IsEquipped)select.Cancel();
            }
            pack=kit.Pack.contentWindow;tools=kit.Toolbox.contentWindow;
            var ui=StoreUIManager.Instance;
            if(ui!=null){wasHovering=ui.hoveringStoreUI;hoverSet=true;ui.hoveringStoreUI=false;}
            floor.Show();main.Show();
            EnableWindow(floor);EnableWindow(main);
            shade=new GameObject("TrialInventoryShade",typeof(RectTransform),typeof(Image));
            var r=(RectTransform)shade.transform;
            r.SetParent(floor.rectTransform.parent,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            var dim=shade.GetComponent<Image>();
            dim.color=new Color(.025f,.045f,.06f,drop==null ? .27f : .91f);dim.raycastTarget=false;
            floor.ToFront(true);main.ToFront(true);
            var trash=kit.Trash.Window;
            trash.Show();EnableWindow(trash);trash.ToFront(true);
            if(drop!=null){
                tools.SetTitle(kit.Toolbox.GetDisplayName(true));tools.Show();tools.ToFront(true);
            }
            width=0;packUp=false;toolsUp=false;
            KeepAboveShade();
            kit.ResumeTool();
        }
        static float W(PixelWindow w)=>w.widthPixels*Math.Abs(w.rectTransform.lossyScale.x);
        static float H(PixelWindow w)=>w.heightPixels*Math.Abs(w.rectTransform.lossyScale.y);
        // Coordinates below are screen pixels relative to the center of the dock.
        static void Position(PixelWindow w,float x,float y){
            w.Center();
            var rt=w.rectTransform;
            float k=Math.Max(.001f,Math.Abs(rt.parent.lossyScale.x));
            rt.anchoredPosition+=new Vector2(x/k,y/k);
            w.FixBounds();
        }
        void Place(){
            float gap=8;
            if(drop==null){
                var trash=owner.Trash.Window;
                Position(trash,-Screen.width*.5f+W(trash)*.5f+gap,Screen.height*.5f-H(trash)*.5f-48);
                float y=-(Screen.height-Math.Max(H(floor),H(main)))*.5f+gap;
                if(W(floor)+W(main)+gap<Screen.width){
                    Position(floor,-(W(main)+gap)*.5f,y);
                    Position(main,(W(floor)+gap)*.5f,y);
                }else{
                    Position(floor,0,y);
                    Position(main,0,y+(H(floor)+H(main))*.5f+gap);
                }
            }else{
                float y=-(Screen.height-H(floor))*.5f+gap;
                Position(floor,0,y);
                float top=(H(floor)-gap)*.5f;
                Position(main,-(W(drop)+gap)*.5f,top);
                Position(drop,(W(main)+gap)*.5f,top);
            }
        }
        // Discover only the three issued tools. Reparented floating windows
        // are siblings of the toolbox and do not inherit its raycaster.
        void SyncCompressors(){
            foreach(var tool in owner.Compressors){
                var storage=tool.contentWindow;
                if(storage!=null && storage.IsVisible() && !windows.Contains(storage)){
                    EnableWindow(storage);
                }
            }
        }
        internal void KeepAboveShade(){
            if(shade==null)return;
            bool resize=width!=Screen.width||height!=Screen.height;
            if(resize){width=Screen.width;height=Screen.height;Place();}
            bool opened=pack.IsVisible();
            if(opened && (!packUp||resize)){
                EnableWindow(pack);
                if(resize)Position(pack,-Screen.width*.30f,Screen.height*.18f);
            }
            packUp=opened;
            opened=tools.IsVisible();
            if(opened && (!toolsUp||resize)){
                EnableWindow(tools);
                if(resize)Position(tools,Screen.width*.5f-W(tools)*.5f-12,Screen.height*.5f-H(tools)*.5f-48);
            }
            toolsUp=opened;
            SyncCompressors();
            // Never restack the shade over a newly opened toolbox or context menu.
            var r=shade.transform;
            foreach(var w in windows){
                var rt=w.rectTransform;
                if(w.IsVisible()&&rt.parent==r.parent&&rt.GetSiblingIndex()<r.GetSiblingIndex())
                    rt.SetAsLastSibling();
            }
        }
        internal void Hide(){
            if(floor==null)return;
            try{
                if(StripGrid.Dragging)StripGrid.CancelDrag();
                ItemMultiSelectHandler.current?.UpdateReset();
                if(ItemContextHandler.current!=null)ItemContextHandler.current.Stop(false);
                if(ItemSelectHandler.current!=null){
                    owner.RememberTool(ItemSelectHandler.current.GetEquippedItem());
                    ItemSelectHandler.current.UpdateReset();
                }
                owner.Trash.Reset();
                foreach(var tool in owner.Compressors)
                    if(tool.contentWindow?.IsVisible()==true)tool.contentWindow.Hide();
                foreach(var w in windows)if(w.IsVisible())w.Hide();
                if(pack!=null && pack.IsVisible())pack.Hide();
                if(tools!=null && tools.IsVisible())tools.Hide();
            }finally{
                if(restoreMulti && ItemMultiSelectHandler.current!=null)ItemMultiSelectHandler.current.Disable();
                restoreMulti=false;
                var buttons=SelectableElementHandler.current;
                if(buttons!=null){
                    if(restoreButtons)buttons.Disable();
                    else buttons.UpdateReset();
                }
                restoreButtons=false;
                if(restoreSelector && ItemSelectHandler.current!=null)ItemSelectHandler.current.Disable();
                if(restoreMenu && ItemContextHandler.current!=null)ItemContextHandler.current.Disable();
                restoreSelector=restoreMenu=false;owner=null;
                if(hoverSet && StoreUIManager.Instance!=null)StoreUIManager.Instance.hoveringStoreUI=wasHovering;
                hoverSet=false;
                if(shade!=null){shade.SetActive(false);UnityEngine.Object.Destroy(shade);shade=null;}
                foreach(var ray in paused)if(ray!=null)ray.enabled=true;
                paused.Clear();windows.Clear();floor=null;main=null;drop=null;pack=null;tools=null;
            }
        }
    }
}
