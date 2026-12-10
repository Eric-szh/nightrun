using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal sealed class HandOption
    {
        public GameItem Item;
        public string Name;
        public string Detail;
        public HeldItem Held;

        public int CareAtStart = 1000;

        public GameItem CellItem;

        public int CellShots;
        public bool IsGun { get { return Held != null && Held.Weapon != null && Held.Weapon.IsGun; } }
    }

    internal sealed class Carried
    {

        public readonly List<HandOption> Options = new List<HandOption>();
        public int Left = -1;
        public int Right = -1;

        public GameItem LastUsed;


        public void ApplyHands(Rules.Loadout lo)
        {
            foreach (HandOption o in Options) if (o.Held != null) o.Held.ClearRecoil();
            lo.Left = Left < 0 ? null : Options[Left].Held;
            lo.Right = Right < 0 ? null : Options[Right].Held;
            LeftName = Left < 0 ? Loc.T("nightrun.tip.hand_empty") : Options[Left].Name;
            RightName = Right < 0 ? Loc.T("nightrun.tip.hand_empty") : Options[Right].Name;
        }


        public int OptionOf(GameItem item)
        {
            if (item == null) return -1;
            for (int i = 0; i < Options.Count; i++) if (Options[i].Item == item) return i;
            return -1;
        }





        public bool Forget(GameItem item)
        {
            int at = OptionOf(item);
            if (at < 0 || at == Left || at == Right) return false;
            Options.RemoveAt(at);
            if (Left > at) Left--;
            if (Right > at) Right--;
            return true;
        }


        public int HandHolding(GameItem item)
        {
            if (item == null) return -1;
            if (Left >= 0 && Options[Left].Item == item) return 0;
            if (Right >= 0 && Options[Right].Item == item) return 1;
            return -1;
        }


        public void StoreHands(Rules.Loadout lo)
        {
            if (Left >= 0 && lo.Left != null) Options[Left].Held = lo.Left;
            if (Right >= 0 && lo.Right != null) Options[Right].Held = lo.Right;
        }


        public Rules.Loadout Loadout = new Rules.Loadout();

        public string LeftName = Loc.T("nightrun.tip.hand_empty");
        public string RightName = Loc.T("nightrun.tip.hand_empty");
        public readonly Dictionary<ItemKind, List<GameItem>> ItemStacks = new Dictionary<ItemKind, List<GameItem>>();
        public readonly Dictionary<int, List<GameItem>> AmmoStacks = new Dictionary<int, List<GameItem>>();
        public readonly int[] ItemsAtStart = new int[ItemKinds.Count];
        public readonly Dictionary<int, int> AmmoAtStart = new Dictionary<int, int>();

        public readonly Dictionary<int, string> AmmoIds = new Dictionary<int, string>();




        public readonly List<GameItem> CellPool = new List<GameItem>();

        public RulesConfig Cfg;
    }
}
