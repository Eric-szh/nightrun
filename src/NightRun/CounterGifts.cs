using System;
using Il = NightRun.Rules;

namespace NightRun
{





    internal static class CounterGifts
    {
        private static readonly Gift[] All =
        {
            new Gift("头巾", it => it.identifier == Il.Repute.HeadscarfId, () => Mentor.ForgetGiven(Mentor.Scarf)),
            new Gift("担保函", it => it.identifier == Guarantee.Id, () => Mentor.ForgetGiven(Mentor.GuaranteeBit)),
            new Gift("公告册子", it => it.identifier == UpdateNotice.BookId, UpdateNotice.ForgetBook),
            new Gift("老伙计的左轮", it => it.IsTag(MindPerks.GiftGun), MindPerks.ForgetGun),
            new Gift("老伙计的子弹", it => it.IsTag(MindPerks.GiftAmmo) && GameBridge.AmmoRounds(it) >= GameBridge.PerItemOf(it), MindPerks.ForgetAmmo),
        };

        private sealed class Gift
        {
            public readonly string Name;
            public readonly Func<GameItem, bool> Is;
            public readonly Action Forget;
            public Gift(string name, Func<GameItem, bool> match, Action forget) { Name = name; Is = match; Forget = forget; }
        }


        public static void OnCounterClearing()
        {
            ProbeLog.Try("柜台要清了", () =>
            {
                foreach (GameItem it in EmporiumEntry.Instance.frontInvinvElement.childItems)
                    foreach (Gift g in All)
                    {
                        if (!g.Is(it) || !GeneralHelper.IsItemOwned(it)) continue;
                        g.Forget();
                        ProbeLog.Line("[柜台] " + g.Name + " 没拿走，原版这就清掉，记回没给过");
                    }
            });
        }
    }
}
