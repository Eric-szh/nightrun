using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightRunRatDirector {
    // Each unit keeps one native machine, including its actual component and cache rolls.
    // Opening, prying, wiring, tamper effects and cache rolls belong to the game.
    internal sealed class StripGrid : IDisposable {
        internal int Model;
        internal string Snapshot;
        internal string SizeName=>Recovery.Size(Model)==2?"大型":Recovery.Size(Model)==1?"中型":"小型";
        [Serializable] sealed class SavedPanel {public List<SaveItemNode> nodes;}
        internal string Save(){
            if(machine==null||!opened)return Snapshot;
            try{
                var nodes=SaveManager.EncodeNodes(machine);
                if(nodes==null||nodes.Count==0)throw new InvalidOperationException("空面板");
                foreach(var n in nodes)n.tempLink=null;
                var data=JsonUtility.ToJson(new SavedPanel{nodes=nodes});
                if(string.IsNullOrEmpty(data)||data.Length<20)throw new InvalidOperationException("面板未写入");
                return Snapshot=data;
            }catch(Exception e){
                Director.Warn("拆解进度无法归档，保留本趟原面板 "+e.GetType().Name);
                return Snapshot="!";
            }
        }
        internal static GameItem Create(int model){
            switch(Recovery.Size(model)){
                case 2:return RuinedMachineHelper.CreateLargeRuinedMachine();
                case 1:return RuinedMachineHelper.CreateMediumRuinedMachine();
                default:return RuinedMachineHelper.CreateSmallRuinedMachine();
            }
        }
        GameItem Restore(){
            if(string.IsNullOrEmpty(Snapshot))return Create(Model);
            if(Snapshot=="!")throw new InvalidOperationException("上次面板未保存，禁止重抽");
            var saved=JsonUtility.FromJson<SavedPanel>(Snapshot);
            if(saved?.nodes==null||saved.nodes.Count==0)throw new InvalidOperationException("面板记录不完整");
            var restored=SaveManager.DecodeNodes(saved.nodes);
            if(restored!=null&&restored.IsTag("RUINED_MACHINE_POPULATED_TAG")&&restored.IsTag("RUINED_MACHINE_V2_TAG")&&
               restored.GetTagReadonly("RUINED_MACHINE_SIZE_INT").GetInt()==Recovery.Size(Model))return restored;
            restored?.Destroy();
            throw new InvalidOperationException("面板记录不匹配");
        }
        GameItem machine;
        GameGridInventory outer,inner,tools,catcher;
        PixelWindow box;
        internal PixelWindow Window=>machine.contentWindow;
        readonly TrialPair pair=new TrialPair();

        GameGridInventory cache;
        internal string Section(GameInventory inv)=>inv==null?null:
            inv==cache?"第三层":inv==inner?"内层":inv==outer?"外层":null;
        bool opened,dirty;
        internal string TrashAtCommit;
        static string SingleLine(string text)=>(text??"未知").Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
        internal static string TrashSnapshot(Practice p){
            try{
                var slot=p.Exploring
                    ? ModReflect.GetStatic<GameSlotInventory>("NightRun.TrashWindow","Slot")
                    : p.Bag.Loadout?.Trash.Slot;
                if(slot==null)return "销毁槽=未创建";
                var item=slot.childItem;
                if(item==null)return "销毁槽=空 数量=0";
                string line="销毁槽=有物品 名称="+SingleLine(item.GetDisplayName(true))+
                    " ID="+SingleLine(item.identifier)+" 数量="+item.unitCount;
                if(item.IsTag("COMPACTED_MATERIAL_TAG"))
                    line+=" 包内数量="+MaterialCompactorHelper.GetCount(item);
                return line;
            }catch(Exception ex){
                // Diagnostics must not block a kill or report an unreadable slot as empty.
                return "销毁槽=读取失败 原因="+ex.GetType().Name;
            }
        }
        internal void Report(Practice p,NightRun.Rules.Unit u,string stage){
            if(!opened||u==null)return;
            if(p.Exploring&&stage!="第三层余量"){
                string action=stage=="打开"?"开始拆解":stage=="已完成"?"拆解完成":
                    stage=="防拆失败"?"防拆失败，已触发自毁":"暂停拆解，进度已保留";
                HiveLog.Write(p.Room,"[战斗] "+Frames.Label(Model)+u.Id+" "+action+"。");
            }
        }
        string ReportLine(Practice p,NightRun.Rules.Unit u,string stage){
            var m=Machines.Of(p.Room,u);
            string source=m?.Shorted==true?"短路瘫痪":"站立眩晕";
            string gear=m?.Rolled==true?(m.Kept?"保留":"未保留"):"未判定";
            return "[长夜指挥][拆解] "+(p.Exploring?"正式":"试战")+" 第"+p.Room.Round+"回合 "+
                Frames.Label(Model)+u.Id+" "+ResponseLog.Cell(u.Pos)+" "+SizeName+"机 "+source+
                " 操作="+stage+" 装备="+gear+" 备弹="+u.SpareMags+" 累计击倒="+p.Room.Stats.Kills+
                " 机体="+u.Body+" "+ProgressLog()+
                (stage=="已完成"?" "+(TrashAtCommit??"销毁槽=未采样"):"");
        }
        bool live;
        PixelWindow openedTools;
        CanvasGroup board;
        bool originalRay,originalInput,addedGroup;
        internal bool Visible=>live ? machine?.contentWindow?.IsVisible()==true && box?.IsVisible()==true : pair.Visible;
        internal bool ContainsPart(GameItem item){
            var slot=item?.parentInventory;
            return slot!=null && (ReferenceEquals(slot,outer)||ReferenceEquals(slot,inner));
        }
        internal bool IsCollector(GraphNodeStorage node)=>catcher!=null && ReferenceEquals(node,catcher);
        internal bool HandLoot(GameItem item)=>item?.parentInventory!=null &&
            (ContainsPart(item)||ReferenceEquals(item.parentInventory,cache));
        internal void KeepAboveShade(){if(!live)pair.KeepAboveShade();}
        void Added(GameItem item,GameInventory inventory,SlotMarker slot){dirty=true;}
        GameItem reader;
        bool checkedInner,wasLocked;
        internal string AccessHint{get;private set;}
        // Native card targeting requires ownership of the reader as well as the card.
        // Only inspect the temporary inner grid once it has actually been populated.
        internal string TrackReader(TrialBag bag){
            if(bag.Exploring || bag.Loadout==null || !machine.IsTag("RUINED_MACHINE_REVEALED_TAG"))return null;
            if(!checkedInner){
                checkedInner=true;
                foreach(var part in inner.childItems){
                    if(!RuinedMachineHelper.IsLockedSwiper(part))continue;
                    reader=part;
                    if(!GeneralHelper.IsItemOwned(reader))GeneralHelper.SetItemOwned(reader,true);
                    wasLocked=true;
                    AccessHint=HackedKeycardHelper.GetCharges(bag.Loadout.Access,TrialLoadout.Command)>0
                        ?"选中右侧口袋的门禁卡，点击内层刷卡器　解锁后拆除固定件，再撬开小盖板"
                        :"试战门禁卡的指挥权限已用完　新开一局试战可重新领取";
                    return "发现刷卡锁 "+LockHelper.GetLock(reader);
                }
            }
            if(reader==null)return null;
            if(machine.IsTag("RUINED_CACHE_REVEALED_TAG")){
                AccessHint=null;reader=null;
                return "第三层已打开";
            }
            if(!wasLocked || RuinedMachineHelper.IsLockedSwiper(reader))return null;
            wasLocked=false;
            int left=HackedKeycardHelper.GetCharges(bag.Loadout.Access,TrialLoadout.Command);
            AccessHint="已解锁，门禁卡剩余 "+left+" 次　拆除剩余固定件，再撬开内层小盖板进入第三层";
            return "已解锁，指挥权限剩余 "+left;
        }
        internal void Collect(TrialBag bag){
            if(machine==null)return;
            var access=TrackReader(bag);
            if(dirty){
                dirty=false;
                if(tools!=null)foreach(var i in tools.childItems)bag.From(tools,i);
                foreach(var i in catcher.childItems)if(!ReferenceEquals(i,machine))bag.From(catcher,i);
            }
        }
        void Build(){
            machine=Restore();
            GeneralHelper.SetItemOwned(machine,true);
            // Nonzero means the machine has already claimed a lesson. A negative
            // value selects no lesson, leaving the game's normal layout roll intact.
            machine.ModifyTag("RUINED_INTRO_STEP_INT",v=>v.SetInt(-1),false);
            foreach(var grid in GraphUtils.FindAllChildrenType<GameGridInventory>(machine,null,null)){
                if(grid.identifier=="rm_external_grid")outer=grid;
                if(grid.identifier=="rm_internal_grid")inner=grid;
                if(grid.identifier=="rm_cache_grid")cache=grid;
            }
            if(outer==null || inner==null || cache==null)throw new InvalidOperationException("缺少"+SizeName+"机网格");
            // GetYieldInventory routes by machine.parentInventory. Never parent the
            // trial machine to a player's bag, shop inventory or visible tool tray.
            catcher=new GameGridInventory(24,24);
            catcher.handler.gameObject.SetActive(false);
            if(!catcher.UncheckedAccept(machine))throw new InvalidOperationException("试战回收区不可用");
            // Only real runs use the auto-forward tray. Trial hand loot must
            // not enter the automatic overflow path through a manual drag.
            if(HiveStrip.Live!=null){
                var tray=DirectoryUtils.CreateGridWindow(6,5);
                box=tray.Item1;tools=tray.Item2;
                box.SetTitle("拆出物 · 自动送至地面");
                tools.onSlotAddItemEndFunc+=Added;
            }
            catcher.onSlotAddItemEndFunc+=Added;
        }
        internal static bool PlaceTool(GameGridInventory tray,GameItem tool){
            if(tray==null || tool==null || tool.unitCount<=0 || tool.parentInventory!=null)return false;
            // GraphUtils.TryAcceptAll returns the remaining count (0 = fully transferred).
            int left=GraphUtils.TryAcceptAll(tray,tool,-1);
            return left==0 && ReferenceEquals(tool.parentInventory,tray);
        }
        // Vanilla GetAutoPartRank returns 4 for a locked reader and -1 after
        // unlock. The unlocked fixture stays in the grid without a removal tag.
        internal static bool Counts(bool component,bool removed,bool armour,bool reader,bool locked)
            =>!component || !(removed||armour||(reader&&!locked));
        static bool CountsPart(GameItem part){
            bool reader=part.IsTag("RUINED_CARD_SWIPER_TAG");
            return Counts(part.IsTag("RUINED_COMPONENT_TAG"),RuinedMachineHelper.IsRemoved(part),
                part.IsTag("RUINED_REINFORCED_PANEL_TAG"),reader,reader&&RuinedMachineHelper.IsLockedSwiper(part));
        }
        static bool Empty(GameGridInventory grid){
            foreach(var part in grid.childItems)if(CountsPart(part))return false;
            return true;
        }
        static int Remaining(GameGridInventory grid,out GameItem first){
            first=null;int n=0;
            foreach(var part in grid.childItems)if(CountsPart(part)){
                if(n++==0)first=part;
            }
            return n;
        }
        string ProgressLog(){
            int a=Remaining(outer,out var x),b=Remaining(inner,out var y);
            bool open=machine.IsTag("RUINED_CACHE_REVEALED_TAG");
            var loot=open?cache.childItems:null;
            var first=x??y??(loot!=null && loot.Count>0?loot[0]:null);
            return "外层剩余="+a+" 内层剩余="+b+" 第三层="+(open?loot.Count.ToString():"未打开")+
                " 首个待处理="+(first?.identifier??"无");
        }
        internal string ProgressHint{get;private set;}
        int lastOuter=-1,lastInner=-1,lastCache=-1;
        GameItem lastPart;
        // Only report cache changes after the native drag has settled.
        internal bool UpdateProgress(){
            if(machine==null||!machine.IsTag("RUINED_CACHE_REVEALED_TAG"))return false;
            int a=Remaining(outer,out var x),b=Remaining(inner,out var y),c=cache.childItems.Count;
            var part=x??y;
            bool changed=c!=lastCache;
            if(!changed&&a==lastOuter&&b==lastInner&&ReferenceEquals(part,lastPart))return false;
            lastOuter=a;lastInner=b;lastCache=c;lastPart=part;
            string counts="外层剩 "+a+" 件，内层剩 "+b+" 件，第三层剩 "+c+" 件";
            if(part==null)ProgressHint=c==0?null:counts+(live?"　请取完第三层物品，Esc 可保留进度":"　取完第三层物品，放不下可拖入销毁槽");
            else{
                string name=part.name;
                if(string.IsNullOrEmpty(name))name=part.IsTag("RUINED_COMPONENT_TAG")?"部件":"物品";
                ProgressHint=counts+"　请检查"+(x!=null?"外层":"内层")+"的「"+name+"」";
            }
            return changed;
        }
        // Machines without a third layer have an empty cache. Never sweep it on commit.
        internal static bool Cleared(bool populated,bool revealed,bool outside,bool inside,bool cacheEmpty)
            =>populated&&revealed&&outside&&inside&&cacheEmpty;
        internal bool AllRemoved=>Cleared(machine.IsTag("RUINED_MACHINE_POPULATED_TAG"),
            machine.IsTag("RUINED_MACHINE_REVEALED_TAG"),Empty(outer),Empty(inner),cache.childItems.Count==0);

        internal void Show(){
            if(machine==null){
                try{Build();}catch{DisposeBuilt();outer=inner=cache=null;throw;}
            }
            Window.SetTitle(machine.GetDisplayName(true));
            if(HiveStrip.Live!=null)ShowLive();
            else pair.Show(Practice.Current.Bag.Loadout,Window,true);
            if(!machine.IsTag("RUINED_MACHINE_POPULATED_TAG"))
                throw new InvalidOperationException("原版"+SizeName+"机尚未初始化");
            if(!opened){
                opened=true;
            }
        }
        // Keep NightRun's own ground, pocket slots, tool selection and gear dock.
        void ShowLive(){
            live=true;
            var holder=ModReflect.GetStatic<GameObject>(NightRunTypes.View,"_holder");
            if(holder!=null){
                board=holder.GetComponent<CanvasGroup>();
                addedGroup=board==null;
                if(addedGroup)board=holder.AddComponent<CanvasGroup>();
                originalRay=board.blocksRaycasts;originalInput=board.interactable;
                board.blocksRaycasts=false;board.interactable=false;
            }
            Window.Show();box.Show();
            Window.Center();box.Center();
            var rt=Window.rectTransform;
            float scale=Math.Max(.001f,Math.Abs(rt.parent.lossyScale.x));
            float y=Screen.height*.09f/scale;
            rt.anchoredPosition+=new Vector2(-(box.widthPixels+8)*.5f,y);
            box.rectTransform.anchoredPosition+=new Vector2((Window.widthPixels+8)*.5f,y);
            Window.FixBounds();box.FixBounds();
            Window.ToFront(true);box.ToFront(true);
            foreach(var i in EmporiumEntry.Instance.GetAllAfterhourOwnedItems()){
                if(i==null||i.identifier!="toolbox"||i.contentWindow==null||GeneralHelper.IsItemLocked(i))continue;
                if(!i.contentWindow.IsVisible()){
                    openedTools=i.contentWindow;
                    openedTools.SetTitle(i.GetDisplayName(true));openedTools.Show();
                    openedTools.Center();
                    openedTools.rectTransform.anchoredPosition+=new Vector2(Screen.width*.36f/scale,Screen.height*.30f/scale);
                    openedTools.FixBounds();
                }
                i.contentWindow.ToFront(true);break;
            }
        }
        internal void Hide(){
            if(!live){if(machine!=null)pair.Hide();return;}
            HideLive();
        }
        void HideLive(){
            live=false;
            try{
                if(Dragging)CancelDrag();
                if(ItemContextHandler.current!=null)ItemContextHandler.current.Stop(false);
                if(ItemSelectHandler.current!=null)ItemSelectHandler.current.UpdateReset();
                if(Window.IsVisible())Window.Hide();
                if(box.IsVisible())box.Hide();
                if(openedTools!=null && openedTools.IsVisible())openedTools.Hide();
            }finally{
                openedTools=null;
                if(board!=null){
                    board.blocksRaycasts=originalRay;board.interactable=originalInput;
                    if(addedGroup)UnityEngine.Object.Destroy(board);
                }
                board=null;
            }
        }
        static bool GroupDragging=>ItemMultiSelectHandler.current!=null && ItemMultiSelectHandler.current.IsGroupDragging;
        internal static bool Dragging=>GroupDragging || (ItemMouseDragHandler.current!=null && ItemMouseDragHandler.current.IsDraggingItem);
        internal static void CancelDrag(){
            if(GroupDragging)ItemMultiSelectHandler.current.Cancel();
            else ItemMouseDragHandler.current?.Cancel();
        }
        public void Dispose(){
            if(machine==null&&catcher==null&&tools==null)return;
            DisposeBuilt();
        }
        void DisposeBuilt(){
            Hide();
            if(tools!=null)tools.onSlotAddItemEndFunc-=Added;
            if(catcher!=null)catcher.onSlotAddItemEndFunc-=Added;
            if(tools!=null)foreach(var i in tools.childItems)i.Destroy();
            box?.Destroy();box=null;tools=null;
            lastPart=null;lastOuter=lastInner=lastCache=-1;ProgressHint=null;
            reader=null;checkedInner=wasLocked=false;AccessHint=null;
            machine?.Destroy();machine=null;
            if(catcher!=null){
                foreach(var i in catcher.childItems)i.Destroy();
                if(catcher.handler!=null)UnityEngine.Object.Destroy(catcher.handler.gameObject);
                catcher=null;
            }
        }
    }
}
