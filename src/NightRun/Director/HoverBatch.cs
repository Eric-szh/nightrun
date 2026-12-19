using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Both 0.3.3.1 and 0.3.4 handlers are known to do exactly three things:
    // check RealInputBlocked, update the coordinates, then Refresh(false).
    [HarmonyPatch("NightRun.BattleView", "OnCellHover", MethodType.Normal)]
    internal static class CellHoverPatch
    {
        // Since 0.3.4.1 native FlushHover owns the end-of-frame refresh.
        internal static bool LegacyRefresh() => ModLoader.Mods.Exists(m => m.Manifest?.ID == "nightrun"
            && m.IsEnabled && m.Manifest.ModVersion is "0.3.3.1" or "0.3.4");

        static bool Prepare() => !DirectorHost.UseLegacy && (LegacyRefresh());
        [HarmonyPriority(Priority.Last)]
        static bool Prefix(Battle ____b, int __0, int __1, bool __2, ref int ____hoverX, ref int ____hoverY)
        {
            var d = ChallengeBridge.Active;
            return ReferenceEquals(d, null) || d.UseNativeHover(____b, __0, __1, __2, ref ____hoverX, ref ____hoverY);
        }
    }

    // A real action, icon, mode change or playback refresh already paints
    // the latest coordinates. Never suppress or downgrade such a refresh.
    [HarmonyPatch("NightRun.BattleView", "Refresh", MethodType.Normal)]
    internal static class HoverInvalidation
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (CellHoverPatch.LegacyRefresh());
        static void Prefix() => ChallengeBridge.Active?.DiscardPendingHover();
    }

    internal sealed class HoverBatch
    {
        private Func<bool> blocked;
        private Action<bool> refresh;
        private bool disabled, pending;
        private int paintedX, paintedY;

        internal void Cancel() => pending = false;

        internal bool UseNative(int x, int y, bool enter, ref int hx, ref int hy)
        {
            if (disabled) return true;
            try
            {
                if (refresh == null)
                {
                    blocked = ModReflect.StaticMethod<Func<bool>>(NightRunTypes.View, "get_RealInputBlocked");
                    refresh = ModReflect.StaticMethod<Action<bool>>(NightRunTypes.View, "Refresh");
                    if (refresh == null || blocked == null) throw new MissingMethodException();
                }
                if (blocked()) return false;
            }
            catch (Exception e)
            {
                Disable(e);
                return true;
            }

            // Preserve the native input state immediately for same-frame clicks.
            if (!enter && (x != hx || y != hy)) return false;
            if (!enter) { x = -1; y = -1; }
            if (hx == x && hy == y) return false;
            if (!pending) { paintedX = hx; paintedY = hy; }
            hx = x;
            hy = y;
            // Reuse the preview still on screen when the cursor came back.
            // DrawAim clears its layers, so never skip DrawMovePreview itself.
            pending = x != paintedX || y != paintedY;
            return false;
        }

        internal void Flush()
        {
            if (!pending) return;
            pending = false;
            try { refresh(false); }
            catch (Exception e) { Disable(e); }
        }

        private void Disable(Exception e)
        {
            pending = false;
            disabled = true;
            Director.Warn("悬停刷新合并已停用，恢复长夜原有处理。"+e.GetType().Name);
        }
    }

    public sealed partial class Director
    {
        private HoverBatch hoverBatch;

        internal bool UseNativeHover(Battle current, int x, int y, bool enter, ref int hx, ref int hy)
        {
            if (!initialized || current == null || !ReferenceEquals(openBattle, current)) return true;
            return (hoverBatch ??= new HoverBatch()).UseNative(x, y, enter, ref hx, ref hy);
        }

        internal void DiscardPendingHover() => hoverBatch?.Cancel();

        private void LateUpdate(){
            HiveFlash.Tick();
            hoverBatch?.Flush();
        }
    }
}
