using System;
using System.Collections.Generic;

namespace NightRunRatDirector
{
    // A reservation is local to one live interaction. Preview and replay never spend inventory.
    internal sealed class KeycardPayment
    {
        internal const string Command="cmd_keycard";
        private GameItem card;
        private string charge;
        private bool settled;
        internal int Cards {get;private set;}
        internal int Charges {get;private set;}
        internal string Stock=>Cards>0 ? Cards+" 张"+(Charges>0?" + "+Charges+" 次":"") : Charges+" 次";

        private KeycardPayment() {}

        internal static KeycardPayment Select(IEnumerable<GameItem> items,string requested,Func<GameItem,bool> available)
        {
            if(items==null) return null;
            Read(items,requested,available,out var result,out _);
            return result;
        }

        // One pass over the equipped items and one charge parse per card. No
        // reservation survives a hover or a menu click. Debit reads live items.
        internal static void Read(IEnumerable<GameItem> items,string requested,Func<GameItem,bool> available,
            out KeycardPayment department,out KeycardPayment command)
        {
            var first=new KeycardPayment();
            var other=new KeycardPayment();
            string key=HackedKeycardHelper.GetKeycardLockId(requested);
            string cmd=HackedKeycardHelper.GetKeycardLockId(Command);
            foreach(var item in items) {
                if(item==null||item.unitCount<=0) continue;
                if(HackedKeycardHelper.IsHackedKeycard(item)){
                    var balance=HackedKeycardHelper.GetAllCharges(item);
                    int a=0,b=0;
                    if(!string.IsNullOrEmpty(key))balance.TryGetValue(key,out a);
                    if(!string.IsNullOrEmpty(cmd))balance.TryGetValue(cmd,out b);
                    if((a>0||b>0)&&available(item)){
                        if(a>0)first.Add(item,key,a);
                        if(b>0)other.Add(item,cmd,b);
                    }
                }else if(item.identifier==requested&&!string.IsNullOrEmpty(key)){
                    if(available(item))first.Add(item,null,item.unitCount);
                }else if(item.identifier==Command && !string.IsNullOrEmpty(cmd) && available(item)){
                    other.Add(item,null,item.unitCount);
                }
            }
            department=first.card==null?null:first;
            command=other.card==null?null:other;
        }
        void Add(GameItem item,string lockId,int amount){
            // Count all sources but always spend a single-use card first.
            if(card==null || (lockId==null && Cards==0)){card=item;charge=lockId;}
            if(lockId==null)Cards+=amount;else Charges+=amount;
        }

        // Capture the selected stack before the last physical card is destroyed.
        // A failed or repeated commit never writes a debit.
        internal bool Pay(NightRun.Rules.Battle b,out int remaining){
            if(settled){remaining=-1;return false;}
            int uid=card.uniqueId,count=card.unitCount;
            string id=card.identifier;
            if(!Commit(out remaining))return false;
            HiveLog.Write(b,charge==null?
                $"[刷卡] 当场扣掉一张 {id}（uniqueId {uid}，原有 {count} 张）":
                $"[刷卡] 破解卡扣一次 {charge}（uniqueId {uid}，原有 {remaining+1} 次，剩 {remaining} 次）");
            return true;
        }

        // A department request cannot spend a command charge. Use the game's own
        // per-lock balance and validation so writing and absorbing cards keep working.
        internal bool Commit(out int remaining)
        {
            remaining=-1;
            if(settled) return false;
            settled=true;
            if(charge==null) {
                if(HackedKeycardHelper.IsHackedKeycard(card)) return false;
                if(card.unitCount>1)card.SetUnitCount(card.unitCount-1);
                else card.Destroy();
                return true;
            }
            int before=HackedKeycardHelper.GetCharges(card,charge);
            if(before<=0) return false;
            HackedKeycardHelper.AddCharges(card,charge,-1);
            card.Validate();
            remaining=HackedKeycardHelper.GetCharges(card,charge);
            return remaining==before-1;
        }
    }
}
