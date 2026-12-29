using UnityEngine;

namespace NightRun
{
    internal static partial class GameBridge
    {

        internal static EscapeUIManager PauseMenu { get { return StoreUIManager.Instance != null ? StoreUIManager.Instance.escapeUIManager : null; } }


        internal static bool PauseMenuOpen()
        {
            EscapeUIManager esc = PauseMenu;
            return esc != null && esc.menuPanel != null && esc.menuPanel.activeSelf;
        }


        internal static bool VanillaModalOpen()
        {
            GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
            return (g != null && g.panel != null && g.panel.activeInHierarchy) || PauseMenuOpen();
        }
    }
}
