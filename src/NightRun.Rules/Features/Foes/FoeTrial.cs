using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class FoeTrial
    {
        private static readonly RunDifficulty[] Difficulties = { RunDifficulty.Normal, RunDifficulty.Expert, RunDifficulty.Master };
        private const int CardRounds = 4, DeckRounds = 8;

        internal static IEnumerable<string> Run(AuthorFoe foe, RulesConfig c, List<string> bad)
        {
            foreach (FoeDeck deck in new[] { foe.Deck, foe.GunDeck })
            {
                if (deck == null || deck.Own == null) continue;
                CardDef[] all = deck.Own.Cards;
                foreach (CardDef one in all)
                {
                    if (one.Count == 0) continue;
                    deck.Own.Cards = Array.FindAll(all, x => x == one || x.Kind == deck.Own.Base);
                    ModCard theirs = ModCards.Of(one.Kind);
                    try
                    {
                        foreach (bool near in theirs != null ? new[] { true, false } : new[] { one.Mode == CardMode.Sweep })
                            if (bad.Count == 0) Fight(foe, c, RunDifficulty.Normal, near, CardRounds, deck == foe.Deck && foe.GunDeck != null, bad, "单出 " + (theirs != null ? theirs.Id : CardTables.IdOf(one.Kind)));
                    }
                    finally { deck.Own.Cards = all; }
                    yield return CardTables.IdOf(one.Kind);
                    if (bad.Count > 0) yield break;
                }
            }
            foreach (RunDifficulty d in Difficulties)
                foreach (bool near in new[] { true, false })
                {
                    Fight(foe, c, d, near, DeckRounds, false, bad, "难度 " + d);
                    yield return "难度 " + d;
                    if (bad.Count > 0) yield break;
                }
            Fight(foe, c, RunDifficulty.Normal, false, DeckRounds, true, bad, "打空子弹");
            yield return "打空子弹";
        }


        private static void Fight(AuthorFoe foe, RulesConfig c, RunDifficulty d, bool near, int rounds, bool dry, List<string> bad, string at)
        {
            int round = 0;
            try
            {
                ModFoes.Trying(foe, () =>
                {
                    string ch = foe.Ch.ToString();
                    var map = near ? new[] { "...........", "...........", "....P" + ch + ".....", "...........", "...h......." } : new[] { "...........", "...........", "..P...." + ch + "...", "...........", "...h......." };
                    var b = new Battle(new RoomSetup { Map = map, Loadout = new Loadout(), Difficulty = d }, c, 1164 + (ulong)rounds, GunBook.Trial(c));
                    Unit u = b.Units.Find(x => !x.IsAlly);
                    if (u == null) throw new InvalidOperationException("布局里没有造出他来");
                    if (!u.Pest) u.Mood = Mood.Hostile;
                    if (dry && u.Gun != null) { u.Gun.Loaded = 0; u.SpareMags = 0; }
                    for (round = 1; round <= rounds && !b.IsOver && !u.Down; round++)
                    {
                        b.Player.Hp = b.Player.MaxHp;
                        b.Player.Pain = 0;
                        if (round == rounds - 1) u.Hp = Math.Max(1, u.MaxHp / 2);
                        b.IntentCells(u);
                        b.Apply(BattleAction.EndTurn());
                    }
                    if (!u.Down) b.LoseHp(u, u.MaxHp + 1000, HpLoss.Bleed);
                    b.ItemDrops();
                    b.PlateDrops();
                    Economy.Reputation(b.Incidents(), c);
                });
            }
            catch (Exception e) { bad.Add("试打（" + at + (near ? "，贴着你" : "，隔几格") + "）第 " + round + " 回合出错：" + e.GetType().Name + " " + e.Message); }
        }
    }
}
