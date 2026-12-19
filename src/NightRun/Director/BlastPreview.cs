using System.Collections.Generic;
using NightRun.Rules;

namespace NightRunRatDirector {
    // One immutable snapshot shared by DrawAim and HoverInfo. Damage resolution
    // always queries the native battle again, even when no UI is open.
    internal sealed class BlastPreview {
        internal readonly struct Fuse {
            internal readonly Pos Origin;
            internal readonly bool Due;
            readonly Machine source;
            readonly int deadline,radius;

            internal Fuse(Machine m,int round){
                source=m;Origin=m.BlastOrigin;deadline=m.BlastRound;
                radius=MachineSelfDestruct.Radius(m);Due=deadline<=round;
            }
            internal bool Matches(Machine m)=>ReferenceEquals(m,source)&&Origin==m.BlastOrigin&&
                deadline==m.BlastRound&&radius==MachineSelfDestruct.Radius(m);
        }

        internal readonly List<Fuse> Fuses=new List<Fuse>();
        internal readonly Dictionary<Pos,bool> Tiles=new Dictionary<Pos,bool>();
        readonly Dictionary<Pos,string> hints=new Dictionary<Pos,string>();
        readonly Terrain[] terrain;
        readonly List<Pos> closed=new List<Pos>();
        readonly int round,width;

        internal string Hint(Pos p)=>hints.TryGetValue(p,out var hint)?hint:null;

        // Unit positions do not block native thrown blasts. Check the inputs
        // that do, including direct door flips and in-place cover destruction.
        bool SameMap(Battle b){
            var grid=b.Grid;
            if(grid.W!=width||grid.Count!=terrain.Length)return false;
            int next=0;
            foreach(var door in b.Doors)
                if(!door.Open&&(next>=closed.Count||closed[next++]!=door.Pos))return false;
            if(next!=closed.Count)return false;
            for(int i=0;i<terrain.Length;i++)
                if(grid.Get(grid.At(i))!=terrain[i])return false;
            return true;
        }

        internal static BlastPreview Sync(Battle b,Dictionary<int,Machine> states,BlastPreview last){
            bool same=last!=null&&last.round==b.Round;
            int count=0;
            foreach(var u in b.Units){
                if(u.IsAlly||!states.TryGetValue(u.Id,out var m)||!m.Armed)continue;
                if(same&&(count>=last.Fuses.Count||!last.Fuses[count].Matches(m)))same=false;
                count++;
            }
            if(count==0)return null;
            if(same&&count==last.Fuses.Count&&last.SameMap(b))return last;
            return new BlastPreview(b);
        }

        BlastPreview(Battle b){
            round=b.Round;width=b.Grid.W;
            terrain=new Terrain[b.Grid.Count];
            for(int i=0;i<terrain.Length;i++)terrain[i]=b.Grid.Get(b.Grid.At(i));
            foreach(var door in b.Doors)if(!door.Open)closed.Add(door.Pos);
            foreach(var m in MachineSelfDestruct.Pending(b)){
                var fuse=new Fuse(m,round);
                Fuses.Add(fuse);
                var rings=new string[MachineSelfDestruct.Radius(m)+1];
                foreach(var p in MachineSelfDestruct.Cells(b,m)){
                    int ring=Battle.GrenadeRing(fuse.Origin,p);
                    string text=rings[ring]??=Describe(m,fuse.Due,ring);
                    Tiles[p]=fuse.Due||Tiles.TryGetValue(p,out bool other)&&other;
                    hints[p]=hints.TryGetValue(p,out var previous)?previous+"\n"+text:text;
                }
            }
        }

        static string Describe(Machine m,bool due,int ring){
            int radius=MachineSelfDestruct.Radius(m);
            return (due?"<color=#FF756B>":"<color=#FFBD61>")+"<b>"+Frames.Label(m.Kind)+" · "+
                (due?"本回合":"下回合")+"敌方行动结束后自爆</b></color>\n半径 "+radius+
                " 格 · 基础伤害 "+MachineSelfDestruct.Power(m.Kind)+" · 此格减伤前 "+MachineSelfDestruct.Damage(m,ring)+
                (radius==5?"\n0–3 格 200 · 4 格 140 · 5 格 80":radius==7?"\n0–3 格 200 · 4–5 格 140 · 6–7 格 80":"")+
                (ring==0?"\n原地锁定，无法眩晕或拆解。击毁也不会中止自爆。":"");
        }
    }
}
