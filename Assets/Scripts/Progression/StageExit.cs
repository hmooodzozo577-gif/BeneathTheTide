using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Trigger volume at the end of a stage. Entering it completes the stage and loads the next one.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class StageExit : MonoBehaviour
    {
        public int stage = 1;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            GameManager.Instance.CompleteStage(stage);
        }
    }
}
