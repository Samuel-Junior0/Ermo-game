using UnityEngine;
using UnityEngine.InputSystem;

namespace Ermo
{
    // A camera-style pause screen over the live image. Esc/F1 still toggle
    // it; the menu shares MenuSkin's 4:3 frame and survives the additive
    // Balneário transition because it lives on the player rig.
    public sealed class PauseMenu : MonoBehaviour
    {
        private FirstPersonWalker walker;
        private bool optionsOpen;

        public static PauseMenu Attach(GameObject host, FirstPersonWalker player, string phase = null)
        {
            if (host == null || player == null) return null;
            var menu = host.GetComponent<PauseMenu>();
            if (menu == null) menu = host.AddComponent<PauseMenu>();
            menu.walker = player;
            return menu;
        }

        private void Awake()
        {
            if (walker == null) walker = GetComponentInParent<FirstPersonWalker>();
        }

        private void Update()
        {
            if (walker == null) walker = GetComponentInParent<FirstPersonWalker>();
            if (walker == null || Keyboard.current == null) return;
            var keyboard = Keyboard.current;
            if (!keyboard.escapeKey.wasPressedThisFrame && !keyboard.f1Key.wasPressedThisFrame) return;

            if (optionsOpen) { optionsOpen = false; return; }
            walker.MenuOpen = !walker.MenuOpen;
            FirstPersonWalker.LockCursor(!walker.MenuOpen);
            if (!walker.MenuOpen) optionsOpen = false;
        }

        private void OnGUI()
        {
            if (walker == null || (!walker.MenuOpen && !optionsOpen)) return;

            MenuSkin.Begin(optionsOpen ? .92f : .80f);
            if (optionsOpen)
            {
                if (MenuSkin.DrawOptions()) optionsOpen = false;
            }
            else
            {
                MenuSkin.Title("Pausa");
                const float x = 56f, width = 340f, height = 42f, gap = 6f;
                float y = 180f;

                if (MenuSkin.Nav(new Rect(x, y, width, height), "Continuar"))
                    CloseMenu();
                y += height + gap;

                if (MenuSkin.Nav(new Rect(x, y, width, height), "Opções"))
                    optionsOpen = true;

                MenuSkin.Credit();
            }
            MenuSkin.End();
        }

        private void CloseMenu()
        {
            optionsOpen = false;
            if (walker == null) return;
            walker.MenuOpen = false;
            FirstPersonWalker.LockCursor(true);
        }
    }
}
