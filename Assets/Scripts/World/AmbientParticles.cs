using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Bubbles or drifting motes filling an area of the level.</summary>
    public class AmbientParticles : MonoBehaviour
    {
        public Material material;
        public Vector2 area = new Vector2(20f, 2f);
        public float ratePerSecond = 3f;
        public Color color = new Color(0.7f, 0.95f, 1f, 0.55f);
        [Tooltip("Number of equally wide bubble images in the material's texture (1 = a single image).")]
        public int sheetColumns = 1;

        void Start()
        {
            var ps = ParticleSetup.Create(gameObject, material, -5);
            ParticleSetup.ConfigureBubbles(ps, area, ratePerSecond, 0f, true, color, sheetColumns);
        }
    }
}

