using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Restrained bubble trail from the explorer's tank: a few drifting bubbles when idle, more when swimming.</summary>
    public class BubbleTrail : MonoBehaviour
    {
        public Material material;
        public PlayerAnimator animator;
        public Vector2 tankOffset = new Vector2(-0.55f, 0.3f);
        public Color color = new Color(0.7f, 1f, 1f, 0.75f);
        public int sheetColumns = 1;

        void Start()
        {
            var ps = ParticleSetup.Create(gameObject, material, 14);
            ParticleSetup.ConfigureBubbles(ps, new Vector2(0.15f, 0.15f), 0.9f, 2.2f, false, color, sheetColumns);
        }

        void LateUpdate()
        {
            int facing = animator != null ? animator.FacingSign : 1;
            transform.localPosition = new Vector3(tankOffset.x * facing, tankOffset.y, 0f);
        }
    }
}
