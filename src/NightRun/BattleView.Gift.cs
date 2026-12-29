using NightRun.Rules;

namespace NightRun
{

    internal static partial class BattleView
    {

        internal static bool MayOpenGift(GameItem gift)
        {
            if (!PlayScreen.Fighting || RefuseWhilePlaying("nightrun.battle.busy_use", "礼物")) return false;
            HeroFirst();
            CloseMenu();
            ClearPending();
            ActionQuote q = PlayScreen.Asked.Quote(Mine(Opening(gift)));
            if (!q.Allowed) GiftHint(WhyText.Plain(q.Why, q.Need));
            return q.Allowed;
        }


        internal static bool PayGift(GameItem gift) { return Do(Opening(gift), ""); }


        private static BattleAction Opening(GameItem gift) { return BattleAction.OpenGift(ItemPlaces.Is(PlaceRules.DoubleUse, gift) ? 1 : 0); }

        internal static void GiftHint(string text)
        {
            _hint = text;
            Refresh(false);
        }
    }
}
