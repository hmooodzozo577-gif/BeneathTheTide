using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>
    /// Persistent game flow: save data, stage transitions with fades, stage completion and endings.
    /// Created automatically before the first scene loads.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        const float DefaultFade = 0.6f;
        const float StageCompleteHold = 3.2f;

        static GameManager instance;

        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("GameManager");
                    instance = go.AddComponent<GameManager>();
                }
                return instance;
            }
        }

        public SaveData Save { get; private set; }
        public EndingType PendingEnding { get; private set; }
        public bool IsTransitioning { get; private set; }

        CanvasGroup fadeGroup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            var _ = Instance;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            Save = SaveSystem.Load();
            BuildFadeOverlay();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F11)) GameSettings.Fullscreen = !GameSettings.Fullscreen;
            if (Time.timeScale > 0f && SceneManager.GetActiveScene().name.StartsWith("Stage"))
                Save.playSeconds += Time.unscaledDeltaTime;
        }

        void OnApplicationQuit() => SaveNow();

        void BuildFadeOverlay()
        {
            var canvas = UiKit.CreateCanvas("FadeCanvas", 1000, transform);
            var img = UiKit.CreateImage(canvas.transform, "Fade", Color.black);
            UiKit.Stretch(img.rectTransform);
            img.raycastTarget = false;
            fadeGroup = img.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            fadeGroup.interactable = false;
        }

        public void SaveNow() => SaveSystem.Write(Save);

        /// <summary>Replaces the in-memory save (used by "New Game" and by tests).</summary>
        public void ResetSave()
        {
            Save = new SaveData();
            SaveNow();
        }

        public bool HasContinue => SaveSystem.Exists();
        public bool GameCompletedOnce => Save.endingReached != (int)EndingType.None;

        public void NewGame()
        {
            SaveSystem.Delete();
            Save = new SaveData();
            LoadStage(1, false);
        }

        public void Continue()
        {
            if (!SaveSystem.Exists()) { NewGame(); return; }
            Save = SaveSystem.Load();
            LoadStage(Mathf.Clamp(Save.currentStage, 1, GameConstants.StageCount), true);
        }

        public void LoadStage(int stage, bool keepCheckpoint)
        {
            stage = Mathf.Clamp(stage, 1, GameConstants.StageCount);
            if (!keepCheckpoint) Save.checkpointIndex = -1;
            Save.currentStage = stage;
            Save.highestStage = Mathf.Max(Save.highestStage, stage);
            SaveNow();
            Transition(GameConstants.StageScene(stage), DefaultFade);
        }

        public void RestartFromCheckpoint()
        {
            SaveNow();
            Transition(SceneManager.GetActiveScene().name, 0.4f);
        }

        public void ReturnToMenu()
        {
            SaveNow();
            Transition(GameConstants.SceneMenu, DefaultFade);
        }

        public void CompleteStage(int stage)
        {
            if (IsTransitioning) return;
            StartCoroutine(CompleteStageRoutine(stage));
        }

        IEnumerator CompleteStageRoutine(int stage)
        {
            IsTransitioning = true;
            Save.currentStage = Mathf.Min(stage + 1, GameConstants.StageCount);
            Save.highestStage = Mathf.Max(Save.highestStage, Save.currentStage);
            Save.checkpointIndex = -1;
            SaveNow();
            AudioManager.Play(Sfx.StageComplete);
            if (GameHud.Instance != null) GameHud.Instance.ShowStageComplete(stage);
            yield return new WaitForSecondsRealtime(StageCompleteHold);
            IsTransitioning = false;
            Transition(GameConstants.StageScene(Save.currentStage), DefaultFade);
        }

        public void TriggerEnding(EndingType ending)
        {
            if (IsTransitioning) return;
            PendingEnding = ending;
            Save.endingReached = (int)ending;
            Save.currentStage = GameConstants.StageCount;
            SaveNow();
            Transition(GameConstants.SceneEnding, 1.4f);
        }

        /// <summary>Test hook: lets the ending scene be shown directly.</summary>
        public void SetPendingEnding(EndingType ending) => PendingEnding = ending;

        public void Transition(string sceneName, float fadeSeconds)
        {
            if (IsTransitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, fadeSeconds));
        }

        IEnumerator TransitionRoutine(string sceneName, float fadeSeconds)
        {
            IsTransitioning = true;
            yield return Fade(0f, 1f, fadeSeconds);
            Time.timeScale = 1f;
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            IsTransitioning = false;
            yield return Fade(1f, 0f, fadeSeconds);
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            fadeGroup.blocksRaycasts = true;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            fadeGroup.alpha = to;
            fadeGroup.blocksRaycasts = to > 0.5f;
        }
    }
}
