using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{

    internal enum ShoulderMode { Off, Full, Quick, Auto }





    internal static partial class BattleView
    {
        private const double HeavyLoss = 50.0;
        private const int QuickMost = 6;

        private static int _quickRow;


        internal static void StrikesAnew() { _quickRow = 0; }


        internal static void DevHeavyNext() { _quickRow = QuickMost; }


        private struct MovePick { internal StrikeMove Move; internal string Why; }

        private static MovePick PickMove(StrikeAsk ask)
        {
            switch (ModSettings.Shoulder)
            {
                case ShoulderMode.Full: return new MovePick { Move = StrikeMove.Full, Why = "设置" };
                case ShoulderMode.Quick: return new MovePick { Move = StrikeMove.Quick, Why = "设置" };
            }
            string why = ask.Rooms != null ? null : HeavyWhy(ask);
            return new MovePick { Move = why != null ? StrikeMove.Full : StrikeMove.Quick, Why = why ?? "自动" };
        }


        private static string HeavyWhy(StrikeAsk ask)
        {
            IEnumerable<int> aimed = ask.ByHand.Count > 0 ? ask.ByHand.Select(h => h.Value) : new[] { ask.Him };
            if (aimed.Any(id => _b.HoldsFirm(_b.Find(id)))) return "精锐或头目";
            double loss = MeanLoss(ask);
            if (loss >= HeavyLoss) return "平均掉血 " + loss.ToString("0.#");
            return _quickRow >= QuickMost ? "连着 " + _quickRow + " 次快速" : null;
        }


        private static double MeanLoss(StrikeAsk ask)
        {
            List<int> who = ask.Who();
            List<HitForecast> his = (_actPick != null ? _actFore.Hits : _hpHits).Where(h => !h.SameBullet && (who.Contains(h.OnId) || who.Contains(h.ForId))).ToList();
            Dictionary<int, double> pellets = _actPick != null ? _actFore.PelletLost : _hpPellets;
            return his.Select(h => h.OnId).Concat(his.Where(h => h.ByPellets != null).Select(h => h.ForId)).Distinct()
                .Sum(id => Math.Min(_b.Find(id).Hp, MeanLossOn(id, his.Where(h => h.OnId == id), pellets)));
        }


        private static void Struck(MovePick pick)
        {
            _quickRow = pick.Move == StrikeMove.Full ? 0 : _quickRow + 1;
            ProbeLog.Line("[越肩] 出手：" + (pick.Move == StrikeMove.Full ? "完整" : "快速") + "（" + pick.Why + "），连着快速 " + _quickRow + " 次");
        }
    }
}
