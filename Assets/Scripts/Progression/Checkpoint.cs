using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>A beacon. Swimming through it records the respawn point and saves progress.</summary>
    public class Checkpoint : MonoBehaviour
    {
        public int index;
        public Transform spawnPoint;
        public SpriteRenderer crystal;
        public SpriteRenderer glow;
        public Sprite offSprite;
        public Sprite onSprite;
        [Tooltip("Final art: animated frames of the lit beacon (replaces onSprite when set).")]
        public Sprite[] onFrames;
        public float onFps = 6f;

        bool reached;
        SpriteAnimator animator;

        void Start()
        {
            reached = GameManager.Instance.Save.checkpointIndex >= index;
            ApplyVisual();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var save = GameManager.Instance.Save;
            if (reached && save.checkpointIndex >= index) return;

            reached = true;
            if (index > save.checkpointIndex) save.checkpointIndex = index;
            GameManager.Instance.SaveNow();
            ApplyVisual();
            AudioManager.Play(Sfx.Checkpoint);
            Vfx.Play("activation_pulse", transform.position + Vector3.up * 1.2f, 1.2f);
            if (GameHud.Instance != null) GameHud.Instance.ShowToast(Loc.T("hud.checkpoint"), 2.2f);
        }

        void ApplyVisual()
        {
            if (crystal != null)
            {
                if (reached && onFrames != null && onFrames.Length > 0)
                {
                    if (animator == null)
                    {
                        animator = crystal.GetComponent<SpriteAnimator>();
                        if (animator == null) animator = crystal.gameObject.AddComponent<SpriteAnimator>();
                        animator.target = crystal;
                    }
                    animator.Play(onFrames, onFps, true);
                }
                else
                {
                    if (animator != null) animator.Stop();
                    crystal.sprite = reached ? onSprite : offSprite;
                }
            }
            if (glow != null) glow.enabled = reached;
        }

        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
    }
}
