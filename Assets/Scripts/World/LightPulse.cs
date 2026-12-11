using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Soft pulsing of a glow sprite (alpha and scale).</summary>
    public class LightPulse : MonoBehaviour
    {
        public SpriteRenderer target;
        public float minAlpha = 0.45f;
        public float maxAlpha = 0.85f;
        public float speed = 1.2f;
        public float scaleVariation = 0.06f;

        Vector3 baseScale;
        Color baseColor;

        void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            if (target != null) baseColor = target.color;
        }

        void Update()
        {
            if (target == null) return;
            float t = 0.5f + 0.5f * Mathf.Sin(Time.time * speed + transform.position.x);
            var c = baseColor;
            c.a = baseColor.a * Mathf.Lerp(minAlpha, maxAlpha, t);
            target.color = c;
            transform.localScale = baseScale * (1f + (t - 0.5f) * scaleVariation);
        }
    }
}

