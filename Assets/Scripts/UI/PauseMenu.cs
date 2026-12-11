using UnityEngine;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>Esc / Start pauses the game: resume, restart from checkpoint, settings, controls, main menu.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        GameObject root;
        GameObject mainPanel;
        GameObject settingsPanel;
        GameObject controlsPanel;
        Selectable mainFirst;
        Selectable settingsFirst;
        Selectable controlsFirst;

        void Start()
        {
            UiKit.EnsureEventSystem();
            Build();
            root.SetActive(false);
            IsPaused = false;
        }

        void OnDestroy()
        {
            if (IsPaused) { IsPaused = false; Time.timeScale = 1f; }
        }

        void Build()
        {
            var canvas = UiKit.CreateCanvas("PauseCanvas", 50, transform);
            root = canvas.gameObject;

            var dim = UiKit.CreateImage(canvas.transform, "Dim", new Color(0f, 0.02f, 0.05f, 0.82f));
            UiKit.Stretch(dim.rectTransform);

            mainPanel = BuildPanel(canvas.transform, "MainPanel");
            var column = UiPanels.CreateColumn(mainPanel.transform, "Column", 460f, 14f);
            var title = UiKit.CreateLocText(column, "Title", "pause.title", 44, TextAnchor.MiddleCenter, UiKit.Accent);
            title.rectTransform.sizeDelta = new Vector2(400f, 70f);
            mainFirst = UiKit.CreateButton(column, "pause.resume", Resume, 420f);
            UiKit.CreateButton(column, "pause.restart", RestartFromCheckpoint, 420f);
            UiKit.CreateButton(column, "menu.settings", () => Show(settingsPanel, settingsFirst), 420f);
            UiKit.CreateButton(column, "menu.controls", () => Show(controlsPanel, controlsFirst), 420f);
            UiKit.CreateButton(column, "pause.menu", ToMenu, 420f);

            settingsPanel = BuildPanel(canvas.transform, "SettingsPanel");
            settingsFirst = UiPanels.BuildSettings(settingsPanel.transform, () => Show(mainPanel, mainFirst));

            controlsPanel = BuildPanel(canvas.transform, "ControlsPanel");
            controlsFirst = UiPanels.BuildControls(controlsPanel.transform, () => Show(mainPanel, mainFirst));

            settingsPanel.SetActive(false);
            controlsPanel.SetActive(false);
        }

        static GameObject BuildPanel(Transform parent, string panelName)
        {
            var rt = UiKit.CreateRect(parent, panelName);
            UiKit.Stretch(rt);
            return rt.gameObject;
        }

        void Show(GameObject panel, Selectable focus)
        {
            mainPanel.SetActive(panel == mainPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            controlsPanel.SetActive(panel == controlsPanel);
            UiKit.Select(focus);
        }

        void Update()
        {
            if (!GameInput.PausePressed) return;
            if (GameManager.Instance.IsTransitioning) return;

            if (!IsPaused) Pause();
            else if (!mainPanel.activeSelf) Show(mainPanel, mainFirst);
            else Resume();
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            root.SetActive(true);
            Show(mainPanel, mainFirst);
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            root.SetActive(false);
        }

        void RestartFromCheckpoint()
        {
            Resume();
            GameManager.Instance.RestartFromCheckpoint();
        }

        void ToMenu()
        {
            Resume();
            GameManager.Instance.ReturnToMenu();
        }
    }
}
