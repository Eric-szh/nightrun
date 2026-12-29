using NightRun.Rules;

namespace NightRun
{




    internal static partial class GameBridge
    {
        private const string GiftTag = "XMAS_GIFT_TAG";


        internal static bool IsGift(GameItem it) { return it != null && it.IsTag(GiftTag); }






        internal static void HookGift(GameItem item)
        {
            if (!IsGift(item)) return;
            if (HookTwice(item, it => RunSession.OnRoute ? ItemPlaces.Is(PlaceRules.DoubleUse, it) : RunSession.StillOut ? true : (bool?)null, it => ProbeLog.Try("双击礼物", () =>
            {
                if (RunSession.OnRoute) RunSession.OpenGift(it); else Toast.Bad(Loc.T("nightrun.log.gift_home"));
            })))
                ProbeLog.Line("[礼物] " + item.identifier + "（uniqueId " + item.uniqueId + "）接上双击");
        }


        internal static bool HasToy(string id) { return ItemPlaces.Ask(PlaceRules.ToyHeld).First(x => x.identifier == id) != null; }


        internal static bool PutToy(GameItem toy) { return PutOnBody(toy, left => left <= 0 && toy.parentInventory != null) != BodySpot.None || PlaceOnGround(toy); }


        internal static void CopyHeat(GameItem from, GameItem to)
        {
            if (!StolenHelper.IsStolenItem(from) || StolenHelper.IsStolenItem(to)) return;
            StolenHelper.InitStolenItem(to, StolenHelper.GetFoundChance(from));
            StolenHelper.SetHeat(to, StolenHelper.GetFoundChance(from));
        }
    }
}
