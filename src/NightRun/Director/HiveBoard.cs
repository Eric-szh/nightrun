using System;
using UnityEngine;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Profile data is read only on the actual board / shop and never from a replay.
    internal struct HiveOptions {
        internal int Percent;
        internal bool Early,Alarm;
        internal const int EarlyPoints=2,AlarmPoints=1,PercentStep=25,MaxLevels=100/PercentStep;
        internal static HiveOptions Default()=>default;
        internal static HiveOptions Full()=>new HiveOptions{Percent=100,Early=true,Alarm=true};
        internal int PercentLevels=>Percent/PercentStep;
        internal int Points=>PercentLevels+(Early?EarlyPoints:0)+(Alarm?AlarmPoints:0);
        internal string Code=>Percent+","+(Early?1:0)+","+(Alarm?1:0);
        static HiveOptions[] profiles;
        const string Key="hive.profiles.08329",Previous="hive.profiles.08328",WithLimit="hive.profiles.08327",Legacy="hive.profiles.083";
        internal static HiveOptions At(int d)=>profiles==null?Default():profiles[d];
        internal static void Clear(){profiles=null;HiveRates.Clear();HiveProgress.Clear();Station.Mode=1;}
        internal static void Load(){
            if(profiles!=null)return;
            profiles=new HiveOptions[3];
            HivePatrol.level=RunDifficulty.Normal;Station.Mode=1;
            try{
                HiveProgress.Load();HiveRates.Load();
                // A saved empty value resets the profile. Only missing keys inherit older formats.
                var data=AiParticipation.Read(Key,null);
                bool old=data==null;
                if(old)data=AiParticipation.Read(Previous,null);
                if(data==null)data=AiParticipation.Read(WithLimit,null);
                bool sharedAlarm=data==null;
                if(sharedAlarm)data=AiParticipation.Read(Legacy,"");
                if(string.IsNullOrEmpty(data))return;
                if(!Decode(data,old)){Director.Warn("据点配置无效，使用默认值");return;}
                // The old shared alarm was on by default. Never opt a player into
                // a scored challenge just because the old settings had been saved.
                for(int d=0;d<3;d++){
                    if(sharedAlarm)profiles[d].Alarm=false;
                    if(StageLocked(d))profiles[d]=Default();
                }
                HivePatrol.level=HiveProgress.Allowed(HivePatrol.level);
                Station.Mode=At((int)HivePatrol.level).Alarm?0:1;
            }catch(Exception e){Director.Warn("读取据点配置 "+e.GetType().Name);}
        }
        static bool StageLocked(int d)=>HiveProgress.Stage==0||HiveProgress.Stage<d;
        internal static bool Decode(string text,bool old){
            var parts=text.Split(',');
            // 26 stored one shared alarm, 27 stored one per difficulty.
            // Since 28 only percentage, early deployment and alarm are stored per tier.
            bool shared=parts.Length==11,hasLimit=shared||parts.Length==13;
            if(parts.Length!=10&&(!old||!hasLimit))return false;
            int[] a=new int[parts.Length];
            for(int i=0;i<a.Length;i++)if(!int.TryParse(parts[i],out a[i])||a[i]<0)return false;
            if(a[0]>2||(shared&&a[1]>1))return false;
            var decoded=new HiveOptions[3];
            int iField=shared?2:1;
            for(int d=0;d<3;d++){
                int pct=a[iField++];
                if(hasLimit)iField++;
                int early=a[iField++],alarm=shared?1-a[1]:a[iField++];
                if(pct>100||pct%(old?5:PercentStep)!=0||early>1||alarm>1)return false;
                // A free legacy baseline never opts the player into a paid tier.
                if(old)pct=pct<=10*(d+1)?0:pct/PercentStep*PercentStep;
                decoded[d]=new HiveOptions{Percent=pct,Early=early==1,Alarm=alarm==1};
            }
            Commit(decoded,(RunDifficulty)a[0]);
            return true;
        }
        internal static string Encode()=>((int)HivePatrol.level)+","+At(0).Code+","+At(1).Code+","+At(2).Code;
        internal static void Commit(HiveOptions[] draft,RunDifficulty level){
            profiles=(HiveOptions[])draft.Clone();
            HivePatrol.level=level;
            Station.Mode=At((int)level).Alarm?0:1;
        }
        internal static bool Save(){
            try{HiveProgress.SaveSelection();HiveRates.Save();ModHelper.SetModData(AiParticipation.ModId,Key,Encode());return true;}
            catch(Exception e){Director.Warn("保存据点配置 "+e.GetType().Name);return false;}
        }
    }

    internal static class HiveBoard {
        internal const string Target="NightRun.TargetBoard";
        static Array original,extended;
        static object card;
        internal static bool Unsaved;
        internal static bool Enabled=>Director.HiveAvailable && !ReferenceEquals(ChallengeBridge.Active,null);
        internal static void Reset(){
            original=extended=null;card=null;Unsaved=false;HiveChallenge.Discard();HiveOptions.Clear();
        }

        internal static void CloseBoard(){
            HiveChallenge.Discard();
            if(!Unsaved && HivePatrol.Departing==null)HiveOptions.Clear();
        }
        // Append after Tonight.DrawSites. Never mutate AllCards, the lottery, or its closed set.
        internal static Array Append(Array source){
            if(source==null||ReferenceEquals(source,extended))return source;
            if(ReferenceEquals(source,original))return extended;
            foreach(var c in source)if(c!=null && ModReflect.Get<string>(c,"Id")==HiveSite.Id)return source;
            var item=HiveSite.Card();
            var result=Array.CreateInstance(item.GetType(),source.Length+1);
            Array.Copy(source,result,source.Length);
            result.SetValue(item,source.Length);
            original=source;extended=result;card=item;
            return result;
        }
        internal static bool Is(object c)=>c!=null && ReferenceEquals(c,card);
        // The native board only has two deck values. Keep the actual card and the
        // lottery unchanged. The appended station follows the upper stop on the map.
        internal static bool Middle(object c)=>Director.HiveAvailable && Is(c);
        // Leave both native labels, tooltips and OpenChallenge callbacks in place.
        internal static Action GuardDeparture(object c,RectTransform win,Action depart){
            return ()=>{
                if(win==null || !Enabled || !Is(c) || !ModReflect.GetStatic<bool>(Target,"IsOpen") ||
                    !ReferenceEquals(c,ModReflect.GetStatic<object>(Target,"Selected")) ||
                    ModReflect.GetStatic<bool>(HiveChallenge.Window,"IsOpen"))return;
                depart();
            };
        }
    }

    // OpenPack can return to the board or go straight to StartRun if the shelf
    // fails to open. Only actual departure owns the settings across Board.Close.
    internal static class HiveDeparture {
        internal static bool Allow(object card,out bool state){
            state=false;
            if(!HiveBoard.Is(card))
                return Director.HiveAvailable || card==null || ModReflect.Get<string>(card,"Id")!=HiveSite.Id;
            if(!HiveBoard.Enabled || HivePatrol.Departing!=null)return false;
            HiveOptions.Load();
            if(!HiveGrants.Start())return false;
            HivePatrol.Departing=card;
            state=true;
            return true;
        }
        internal static void Restore(bool state){
            if(state)HivePatrol.Departing=null;
        }
    }

    internal static class HiveBoardClose {
        internal static void Before()=>HiveBoard.CloseBoard();
    }
    internal static class HiveBoardLeave {
internal static void After(){HiveBoard.CloseBoard();}}
    internal static class HiveBoardTonight {
        internal static bool Allow(object card,ref string newsId,ref TonightKind result){
            if(!HiveBoard.Is(card))return true;
            newsId=null;result=TonightKind.None;return false;
        }
    }
    internal static class HiveEntry {
        [ThreadStatic] internal static object Drawing;
        internal static void Before(object card){
            Drawing=HiveBoard.Is(card)?card:null;

        }
        internal static void Restore()=>Drawing=null;
    }
    internal static class HiveButtons {
        internal static void Before(RectTransform win,ref Action onClick,bool usable,bool primary){
            if(HiveEntry.Drawing!=null && usable && primary)
                onClick=HiveBoard.GuardDeparture(HiveEntry.Drawing,win,onClick);
        }
    }
}
