using UnityEngine;

namespace NightRun
{





    internal static class DevPanel
    {
        public const string PanelId = "nightrun_dev_panel";

        public static void Schedule()
        {
            ModHelper.Delay(NightRunMod.Id, 3f, () => ProbeLog.Try("开开发面板", Open));
        }





        internal static void RefreshIfOpen()
        {
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("刷新开发面板", () =>
            {
                if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(PanelId)) Open();
                else _stale = true;
            }));
        }

        private static bool _stale;


        internal static void RefreshIfStale()
        {
            if (!_stale) return;
            _stale = false;
            ModHelper.Delay(NightRunMod.Id, 1f, () => ProbeLog.Try("刷新开发面板", () =>
            {
                if (CustomUIManager.Instance != null) Open();
            }));
        }


        private static void MoveRight()
        {
            CustomUIWindow w = CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(PanelId) : null;
            RectTransform rt = w != null ? w.Rect : null;
            if (rt == null) return;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            float dx = (Screen.width - c[0].x) - c[2].x;
            if (dx <= 1f) return;
            float s = rt.parent != null ? rt.parent.lossyScale.x : 1f;
            rt.anchoredPosition += new Vector2(dx / (s > 0f ? s : 1f), 0f);
            ProbeLog.Line("[固定窗口] 开发面板挪到右边：x " + c[0].x.ToString("0") + " → " + (c[0].x + dx).ToString("0"));
        }

        public static void Open()
        {
            if (CustomUIManager.Instance == null) return;
            if (CustomUIManager.Instance.IsOpen(PanelId)) CustomUIManager.Instance.CloseWindow(PanelId);
            CustomUIBuilder b = CustomUIManager.Window(PanelId, "夜行（开发）", "overlay");
            b.SetSize(320f, 1010f);

            if (DevWindowOnly.On) ModHelper.Delay(NightRunMod.Id, 0.1f, () => ProbeLog.Try("开发面板挪到右边", MoveRight));
            b.AddLabel("开发用。用\"强行前往\"测完后直接退出游戏，不要睡觉存档。", "nrd_note");
            b.AddButton("强行前往夜行", ForceTravel, "nrd_go");

            b.AddButton("伤势清零", () => { ProbeLog.Try("开发清伤势", Aftermath.DevClearWounds); ProbeLog.Flush(); }, "nrd_heal");

            b.AddButton("导师上门", () => { ProbeLog.Try("开发导师上门", Mentor.DevVisit); ProbeLog.Flush(); }, "nrd_mentor");
#if !NR_RELEASE


            b.AddButton("遣散当前顾客", () => { ProbeLog.Try("遣散顾客", () => DevCmds.DismissCustomers()); ProbeLog.Flush(); }, "nrd_dismiss");
            b.AddInput("物品编号，例如 vge_shell_10_metal", _giveId, v => _giveId = (v ?? "").Trim(), "nrd_give_id", v => _giveId = (v ?? "").Trim());
            b.AddButton("按编号给一件（放后柜台）", () => { ProbeLog.Try("店里给东西", GiveToCounter); ProbeLog.Flush(); }, "nrd_give");
#endif

            b.AddButton("直接进房间…", () => ProbeLog.Try("直接进房间", DevJump.FromShop), "nrd_jump");
            b.AddButton("界面巡检：拾荒客营地", () => ProbeLog.Try("巡检", () => DevInspect.FromShop("scav")), "nrd_inspect_scav");
            b.AddButton("界面巡检：鼠患储藏区", () => ProbeLog.Try("巡检", () => DevInspect.FromShop("rat")), "nrd_inspect_rat");
            b.AddButton("界面巡检：贼窝", () => ProbeLog.Try("巡检", () => DevInspect.FromShop("den")), "nrd_inspect_den");
            b.AddButton("界面巡检：全部", () => ProbeLog.Try("巡检", () => DevInspect.FromShop("all")), "nrd_inspect_all");

            b.AddToggle("下一趟贼窝：背包必出（要有资格）", RunSession.DevForceDenBackpack, v => { RunSession.DevForceDenBackpack = v; ProbeLog.Line("[开发] 下一趟贼窝背包必出：" + (v ? "开" : "关")); }, "nrd_den_backpack");

            b.AddToggle("下一趟贼窝：挎包必出（不问资格）", RunSession.DevForceDenSatchel, v => { RunSession.DevForceDenSatchel = v; ProbeLog.Line("[开发] 下一趟贼窝挎包必出（跳过资格）：" + (v ? "开" : "关")); }, "nrd_den_satchel");
            b.AddToggle("下一趟贼窝：战斗物资各一件", RunSession.DevDenSupplies, v => { RunSession.DevDenSupplies = v; ProbeLog.Line("[开发] 下一趟贼窝战斗物资各一件：" + (v ? "开" : "关")); }, "nrd_den_supplies");
            b.AddButton("重新打开战斗窗口", () => ProbeLog.Try("重开战斗窗口", RunSession.ReopenWindow), "nrd_reopen");
            b.AddButton("自动打完这间房", () => ProbeLog.Try("自动打", () => DevAuto.Start(true)), "nrd_auto");
            b.AddButton("自动走完全程", () => ProbeLog.Try("自动走", () => DevAuto.Start(false)), "nrd_auto_all");
            b.AddButton("界面样式对照", () => ProbeLog.Try("样式对照", DevGallery.Open), "nrd_gallery");
            b.AddButton("打开王尔德人脉面板（看原版界面）", () => ProbeLog.Try("人脉面板", ModHelper.OpenWildNetwork), "nrd_wild");
            b.AddButton("返回店里", () => ProbeLog.Try("返回", () => ModHelper.ReturnFromAfterhour(true)), "nrd_back");
            b.AddButton("关掉这个面板", () => CustomUIManager.Instance.CloseWindow(PanelId), "nrd_close");
            b.SetPosition(new Vector2(-700f, 0f));
            b.SetDraggable(true);
            b.Show();
        }

#if !NR_RELEASE
        private static string _giveId = "";

        private static void GiveToCounter()
        {
            if (_giveId == "") { ProbeLog.Line("[开发] 店里给东西：先填物品编号"); return; }
            GameItem item = ModHelper.SpawnItem(_giveId);
            if (item == null) { ProbeLog.Line("[开发] 店里给东西：" + _giveId + " 生成失败（SpawnItem 返回 null）"); return; }
            ModHelper.MoveItemToBackCounter(item);
            ProbeLog.Line("[开发] 店里给东西：" + _giveId + " 放到后柜台");
        }
#endif

        internal static void ForceTravel()
        {
            ProbeLog.Try("强行出行", () =>
            {
                AfterhourLocation loc = AfterhourLocation.Get(NightRunMod.LocationId);
                if (loc == null || MapUIManager.Instance == null)
                {
                    ProbeLog.Line("强行出行失败：地点=" + (loc != null) + " 地图=" + (MapUIManager.Instance != null));
                    return;
                }
                MapUIManager.Instance.Travel(loc);
                ProbeLog.Line("已调用 MapUIManager.Travel");
            });
            ProbeLog.Flush();
        }
    }
}
