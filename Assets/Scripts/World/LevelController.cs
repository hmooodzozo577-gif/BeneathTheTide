using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// One per stage scene. Places the explorer at the stage start or last checkpoint, starts the stage audio,
    /// shows the title card and handles "restart from checkpoint".
    /// </summary>
    public class LevelController : MonoBehaviour
    {
        public static LevelController Instance { get; private set; }

        public int stage = 1;
        /// <summary>Localization key of the stage subtitle, e.g. "stage.1.subtitle".</summary>
        public string subtitleKey;
        public PlayerController player;
        public CameraRig cameraRig;
        public Transform playerStart;
        public Checkpoint[] checkpoints;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var game = GameManager.Instance;
            Vector2 spawn = playerStart != null ? (Vector2)playerStart.position : Vector2.zero;
            int cp = game.Save.checkpointIndex;
            if (cp >= 0 && checkpoints != null)
            {
                foreach (var c in checkpoints)
                {
                    if (c != null && c.index == cp) { spawn = c.SpawnPosition; break; }
                }
            }

            if (player != null) player.TeleportTo(spawn);
            if (cameraRig != null)
            {
                cameraRig.target = player != null ? player.transform : null;
                cameraRig.SnapTo(spawn);
            }

            var lib = AudioLibrary.Instance;
            if (lib != null)
            {
                AudioManager.Instance.PlayAmbience(lib.ambience);
                AudioManager.Instance.PlayMusic(stage - 1 < lib.musicStage.Length ? lib.musicStage[stage - 1] : null);
            }

            if (GameHud.Instance != null) GameHud.Instance.ShowStageCard(stage, Loc.T(subtitleKey));
        }

        void Update()
        {
            if (!GameInput.RestartPressed || PauseMenu.IsPaused) return;
            var game = GameManager.Instance;
            if (game.IsTransitioning) return;
            if (GameHud.Instance != null) GameHud.Instance.ShowToast(Loc.T("hud.restarting"), 1.2f);
            game.RestartFromCheckpoint();
        }
    }
}
