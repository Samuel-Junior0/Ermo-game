using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Ermo
{
    // The front screen: an old camera menu in a 4:3 frame, with the four
    // navigable choices. "Novo jogo" starts the prologue at the station with a
    // fresh run; "Carregar" resumes the last remembered seed directly in the
    // Sítios. Options only changes the graphics preset, which is persisted in
    // PlayerPrefs.
    public sealed class MainMenu : MonoBehaviour
    {
        private enum Page { Root, Options }

        private Page page = Page.Root;
        private bool starting;

        private void Awake()
        {
            Time.timeScale = 1f;
            GraphicsPresets.Load();
        }

        private void Start()
        {
            FirstPersonWalker.LockCursor(false);
        }

        private void OnGUI()
        {
            MenuSkin.Begin(1f);
            MenuSkin.Frame();

            if (page == Page.Root) DrawRoot();
            else if (MenuSkin.DrawOptions()) page = Page.Root;

            MenuSkin.End();
        }

        private void DrawRoot()
        {
            MenuSkin.Title("Ermo");
            MenuSkin.Viewfinder(new Rect(504f, 170f, 440f, 330f));

            const float x = 56f, width = 340f, height = 42f, gap = 6f;
            float y = 180f;

            if (MenuSkin.Nav(new Rect(x, y, width, height), "Novo jogo", !starting))
            {
                GameSession.StartNewGame();
                StartGame(PhaseDestination.PrologoScene);
            }
            y += height + gap;

            if (MenuSkin.Nav(new Rect(x, y, width, height), "Carregar",
                    !starting && GameSession.HasSave))
            {
                GameSession.LoadGame();
                StartGame(PhaseDestination.SitioScene);
            }
            y += height + gap;

            if (MenuSkin.Nav(new Rect(x, y, width, height), "Opções", !starting))
                page = Page.Options;
            y += height + gap;

            if (MenuSkin.Nav(new Rect(x, y, width, height), "Sair", !starting))
                Quit();

            MenuSkin.Credit();
        }

        private void StartGame(string scenePath)
        {
            if (starting) return;
            starting = true;
            PhaseTransition.Go(new PhaseDestination
            {
                scenePath = scenePath,
                useSceneSpawn = true
            }, Color.black);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
