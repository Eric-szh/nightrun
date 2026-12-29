using System;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{
    internal static partial class ModApi
    {




        private static void ExposeSites()
        {
            SiteApi.Log = ProbeLog.Line;
            SiteApi.Config = () => RunSession.Config;
            SiteApi.Busy = () => RunSession.OnRoute || TargetBoard.IsOpen || SummaryView.IsOpen;
            SiteApi.ModName = EnabledModName;

            SiteApi.ItemExists = id => SiteLoot.Prices.ContainsKey(id) || DirectoryMaster.Has<GameItem>(id);
            SiteApi.Changed = SitesChanged;
            foreach (string name in SiteApi.Names) ModHelper.Expose(Id, name, (Delegate)SiteApi.Lookup(name));
            SiteTicker.Boot();
        }


        private static string EnabledModName(string id)
        {
            if (ModLoader.Mods == null) return null;
            foreach (LoadedMod m in ModLoader.Mods)
                if (m != null && m.Manifest != null && m.Manifest.ID == id)
                    return !m.IsEnabled ? null : string.IsNullOrEmpty(m.Manifest.Name) ? id : m.Manifest.Name;
            return null;
        }


        private static void SitesChanged()
        {
            GoneGoods.Check();
            ProbeLog.Try("地点名单换了：目标板", TargetBoard.SitesChanged);
            ProbeLog.Try("地点名单换了：踩点先看", RunSession.ScoutForget);
            ProbeLog.Try("地点名单换了：平息风声", WildCalm.Register);
            ProbeLog.Line("[地点登记] 名单换了，现在 " + Sites.All.Length + " 个地点");
            ProbeLog.Flush();
        }


        internal static void DropSites(Exception e = null)
        {
            if (e != null) ProbeLog.Line("!! [地点登记] 收的时候出错，别的模组的地点先都不上目标板，下次读档再收：" + e);
            SiteApi.GiveUp();
            SitesChanged();
        }


        internal static void CloseSites()
        {
            if (!SiteApi.Pending) return;
            try { SiteApi.Finish(); } catch (Exception e) { DropSites(e); }
        }
    }


    internal sealed class SiteTicker : MonoBehaviour
    {
        private static GameObject _go;
        private static bool _enter, _asked;
        private static bool _loaded;
        private static float _spent;
        private static int _steps;
#if !NR_RELEASE

        internal static void DevEnter(bool asked = true) { _enter = true; _asked = asked; }
        internal static int DevSteps { get { return _steps; } }
#endif

        internal static void Boot()
        {
            if (_go != null) return;
            _go = new GameObject("nightrun_site_api");
            DontDestroyOnLoad(_go);
            _go.AddComponent<SiteTicker>();
            ModHook.OnModItemDirectoryInit += dir => _asked = true;
            ModHook.OnGameLoadedLate += () => _enter = true;
            ModHook.OnNewGameStarted += scenario => _enter = true;
        }

        private void Update()
        {
            _loaded |= _enter;
            if (!_loaded || !_enter && !SiteApi.Pending) return;
            float t = Time.realtimeSinceStartup;
            try
            {
                if (_enter) { _enter = false; _spent = 0f; _steps = 0; SiteApi.Enter(_asked); _asked = false; }
                bool more = SiteApi.Pump();
                _spent += Time.realtimeSinceStartup - t;
                _steps++;
                if (!more && !SiteApi.Pending && _steps > 1) ProbeLog.Line("[地点登记] 收完，" + _steps + " 步，一共 " + (_spent * 1000f).ToString("0") + " 毫秒");
            }
            catch (Exception e)
            {
                ModApi.DropSites(e);
            }
        }
    }
}
