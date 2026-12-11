using UnityEngine;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>Builds and drives the main menu: continue, new game, settings, controls, quit.</summary>
    public class MainMenuController : MonoBehaviour
    {
        GameObject mainPanel;
        GameObject settingsPanel;
        GameObject controlsPanel;
        Selectable mainFirst;
        Selectable settingsFirst;
        Selectable controlsFirst;
        Button newGameButton;
        bool confirmingNewGame;

        void Start()
        {
            Time.timeScale = 1f;
            UiKit.EnsureEventSystem();
            Build();

            var lib = AudioLibrary.Instance;
            if (lib != null)
            {
                AudioManager.Instance.PlayAmbience(lib.ambience);
                AudioManager.Instance.PlayMusic(lib.musicMenu);
            }
        }

        void Build()
        {
            var canvas = UiKit.CreateCanvas("MenuCanvas", 10, transform);

            mainPanel = Panel(canvas.transform, "Main");
            var skin = UiSkin.Instance;
            if (skin != null && skin.logoEnglish != null)
            {
                // the supplied logo's Arabic line is misspelled, so only its English lettering is used
                var logo = UiKit.CreateImage(mainPanel.transform, "TitleLogo", Color.white);
                logo.sprite = skin.logoEnglish;
                logo.preserveAspect = true;
                UiKit.Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(980f, 67f));
            }
            else
            {
                var title = UiKit.CreateText(mainPanel.transform, "Title", GameConstants.GameTitle, 76, TextAnchor.MiddleCenter, UiKit.TextColor);
                UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 100f));
                UiKit.AddOutline(title);
            }
            var arabic = UiKit.CreateText(mainPanel.transform, "TitleArabic", GameConstants.GameTitleArabic, 64, TextAnchor.MiddleCenter, UiKit.Accent, true);
            UiKit.Place(arabic.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1200f, 90f));
            UiKit.AddOutline(arabic);

            var column = UiPanels.CreateColumn(mainPanel.transform, "Buttons", 420f, 14f);
            column.anchoredPosition = new Vector2(0f, -80f);

            var game = GameManager.Instance;
            if (game.HasContinue)
            {
                string labelKey = game.GameCompletedOnce ? "menu.continue_heart" : "menu.continue";
                mainFirst = UiKit.CreateButton(column, labelKey, () => game.Continue(), 440f);
            }
            newGameButton = UiKit.CreateButton(column, "menu.new_game", OnNewGame, 440f);
            if (mainFirst == null) mainFirst = newGameButton;
            UiKit.CreateButton(column, "menu.settings", () => Show(settingsPanel, settingsFirst), 440f);
            UiKit.CreateButton(column, "menu.controls", () => Show(controlsPanel, controlsFirst), 440f);
            UiKit.CreateButton(column, "menu.language", Loc.Toggle, 440f);
            UiKit.CreateButton(column, "menu.quit", Quit, 440f);

            settingsPanel = Panel(canvas.transform, "Settings");
            settingsFirst = UiPanels.BuildSettings(settingsPanel.transform, () => Show(mainPanel, mainFirst));
            controlsPanel = Panel(canvas.transform, "Controls");
            controlsFirst = UiPanels.BuildControls(controlsPanel.transform, () => Show(mainPanel, mainFirst));

            Show(mainPanel, mainFirst);
        }

        static GameObject Panel(Transform parent, string panelName)
        {
            var rt = UiKit.CreateRect(parent, panelName);
            UiKit.Stretch(rt);
            return rt.gameObject;
        }

        void Show(GameObject panel, Selectable focus)
        {
            confirmingNewGame = false;
            if (newGameButton != null) newGameButton.GetComponentInChildren<LocText>().SetKey("menu.new_game");
            mainPanel.SetActive(panel == mainPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            controlsPanel.SetActive(panel == controlsPanel);
            UiKit.Select(focus);
        }

        void OnNewGame()
        {
            var game = GameManager.Instance;
            if (game.HasContinue && !confirmingNewGame)
            {
                confirmingNewGame = true;
                newGameButton.GetComponentInChildren<LocText>().SetKey("menu.new_game_confirm");
                return;
            }
            game.NewGame();
        }

        void Quit()
        {
            GameManager.Instance.SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
