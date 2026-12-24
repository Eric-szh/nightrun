#if !NR_RELEASE
using UnityEngine;

namespace NightRun
{







    internal static class DevLoadout
    {
        public const string WindowId = "nightrun_dev_loadout";
        private static int _target = 1;
        private static bool _discard;
        private static string _last = "";
        private static int _cat;
        private static Vector2 _pos = new Vector2(-700f, 0f);
        private const int StatusLines = 5;

        private static readonly string[] Cats = { "枪", "近战", "枪配件", "卸配件", "弹药", "辅助格", "护甲", "消耗品", "别的mod" };
        private const int OtherCat = 8;
        private static string _anyId = "";

        public static void Open()
        {
            if (CustomUIManager.Instance == null) return;

            if (!IsOpen) _last = "";
            if (IsOpen)
            {
                CustomUIWindow old = CustomUIManager.Instance.GetWindow(WindowId);
                if (old != null && old.Rect != null) _pos = old.Rect.anchoredPosition;
            }
            Close();
            GameBridge.DevEntry[] list = ListOf(_cat);
            int rows = (list.Length + (_cat == 3 || _cat == 4 ? 1 : 0) + 2) / 3;
            CustomUIBuilder b = CustomUIManager.Window(WindowId, "开发配装", "overlay");
            b.SetSize(470f, 420f + rows * 38f + (_cat == OtherCat ? 80f : 0f));
            string[] st = StatusSplit();
            for (int i = 0; i < StatusLines; i++) b.AddLabel(st[i], "nrl_status" + i);
            b.AddLabel(_last, "nrl_last");
            b.AddLabel("放到：" + RunSession.DevTargets[_target], "nrl_target");
            b.BeginGrid(4, 104f, 30f, 4f);
            for (int t = 0; t < RunSession.DevTargets.Length; t++)
            {
                int pick = t;
                b.AddButton(RunSession.DevTargets[t], () => { _target = pick; Refresh(); }, "nrl_to_" + t);
            }
            b.End();
            b.AddToggle("格子里原来的直接收走", _discard, v => _discard = v, "nrl_discard");
            b.AddSeparator("nrl_sep0", 2);
            b.BeginGrid(4, 104f, 30f, 4f);
            for (int c = 0; c < Cats.Length; c++)
            {
                int pick = c;
                b.AddButton((c == _cat ? "▶" : "") + Cats[c], () => { _cat = pick; ProbeLog.Try("开发配装", Open); }, "nrl_cat_" + c);
            }
            b.End();
            b.AddSeparator("nrl_sep1", 2);
            if (_cat == OtherCat)
            {

                b.AddInput("物品编号，例如 vge_escort", _anyId, v => _anyId = (v ?? "").Trim(), "nrl_any_id", v => _anyId = (v ?? "").Trim());
                b.AddButton("按编号给一件", () => Do(() => _anyId == "" ? "先填物品编号" : RunSession.DevLoadoutPut(_anyId, 1, _target, _discard)), "nrl_any_put");
            }
            b.BeginGrid(3, 140f, 32f, 4f);
            if (_cat == 3) b.AddButton("卸下全部", () => Do(() => RunSession.DevLoadoutStripMod(Hand(), null, _discard)), "nrl_strip_all");
            if (_cat == 4) b.AddButton("特种弹套装",() => Do(RunSession.DevLoadoutSpecialAmmo), "nrl_special_ammo");
            foreach (GameBridge.DevEntry e in list)
            {
                GameBridge.DevEntry pick = e;


                if (_cat == 2) b.AddButton(e.Name, () => Do(() => _target == RunSession.DevToGround || _target == RunSession.DevToPack
                    ? RunSession.DevLoadoutPut(pick.Id, 1, _target, _discard) : RunSession.DevLoadoutFitMod(Hand(), pick.Id)), "nrl_fit_" + e.Id);
                else if (_cat == 3) b.AddButton("卸 " + e.Name, () => Do(() => RunSession.DevLoadoutStripMod(Hand(), pick.Id, _discard)), "nrl_strip_" + e.Id);
                else b.AddButton(e.Name + (e.Units > 1 ? " ×" + e.Units : ""), () => Do(() => RunSession.DevLoadoutPut(pick.Id, pick.Units, _target, _discard)), "nrl_put_" + e.Id);
            }
            b.End();
            b.AddSeparator("nrl_sep2", 2);
            b.BeginGrid(2, 214f, 32f, 4f);
            b.AddButton("清空地面", () => Do(RunSession.DevLoadoutClearGround), "nrl_clear_ground");
            b.AddButton("清空全身", () => Do(RunSession.DevLoadoutClearBody), "nrl_clear_body");
            b.AddButton("恢复默认测试装备", () => Do(RunSession.DevLoadoutDefault), "nrl_default");
            b.AddButton("关闭", Close, "nrl_close");
            b.End();
            b.SetPosition(_pos);
            b.SetDraggable(true);
            CustomUIWindow w = b.Show();

            DevJump.FitWindow(w, "打开时");
            ModHelper.Delay(NightRunMod.Id, 0.1f, () => DevJump.FitWindow(w, "0.1 秒后"));
        }


        private static GameBridge.DevEntry[] ListOf(int c)
        {
            switch (c)
            {
                case 0: return GameBridge.DevGuns;
                case 1: return GameBridge.DevMelee;
                case 2: case 3: return GameBridge.DevMods;
                case 4: return GameBridge.DevAmmo;
                case 5: return GameBridge.DevUtility;
                case 6: return GameBridge.DevArmor;
                case OtherCat: return GameBridge.DevOtherMods;
                default: return GameBridge.DevConsumables;
            }
        }


        private static string[] StatusSplit()
        {
            string[] got = RunSession.DevLoadoutStatus().Split('\n');
            var st = new string[StatusLines];
            for (int i = 0; i < StatusLines; i++) st[i] = i < got.Length ? got[i] : "";
            return st;
        }

        private static int Hand() { return _target == 0 ? 0 : 1; }


        private static void Do(System.Func<string> act)
        {
            string s = null;
            ProbeLog.Try("开发配装", () => s = act());
            _last = s ?? "出错了，见日志";
            Refresh();
        }


        internal static string DevClick(string id, int units, int target, bool discard)
        {
            _target = target;
            _discard = discard;
            Do(() => RunSession.DevLoadoutPut(id, units, target, discard));
            return _last;
        }


        internal static string DevFit(int hand, string modId)
        {
            _target = hand;
            if (_cat != 2) { _cat = 2; if (IsOpen) Open(); }
            Do(() => RunSession.DevLoadoutFitMod(hand, modId));
            return _last;
        }

        internal static string Last { get { return _last; } }

        public static void Refresh()
        {
            if (CustomUIManager.Instance == null || !CustomUIManager.Instance.IsOpen(WindowId)) return;
            CustomUIWindow w = CustomUIManager.Instance.GetWindow(WindowId);
            if (w == null) return;
            string[] st = StatusSplit();
            for (int i = 0; i < StatusLines; i++)
            {
                CustomUIElement el = w.Get("nrl_status" + i);
                if (el != null) el.SetText(st[i]);
            }
            CustomUIElement last = w.Get("nrl_last");
            if (last != null) last.SetText(_last);
            CustomUIElement to = w.Get("nrl_target");
            if (to != null) to.SetText("放到：" + RunSession.DevTargets[_target]);
        }

        public static bool IsOpen { get { return CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(WindowId); } }

        public static void Close()
        {
            if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(WindowId))
                CustomUIManager.Instance.CloseWindow(WindowId);
        }
    }
}
#endif
