using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Pixel-perfect orthographic camera that follows the explorer with smoothing, stays inside the level bounds
    /// and supports shake. Positions snap to the art pixel grid to avoid shimmering sprites.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        const float InstabilityShake = 0.05f;

        public Transform target;
        public Rect bounds = new Rect(0f, 0f, 100f, 40f);
        public float smoothTime = 0.22f;

        Camera cam;
        Vector2 velocity;
        Vector2 basePosition;
        float shakeAmplitude;
        float shakeTimer;

        public Camera Camera => cam != null ? cam : (cam = GetComponent<Camera>());

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        public void SnapTo(Vector2 position)
        {
            UpdateSize();
            basePosition = ClampToBounds(position);
            velocity = Vector2.zero;
            ApplyPosition(Vector2.zero);
        }

        public void Shake(float amplitude, float seconds)
        {
            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeTimer = Mathf.Max(shakeTimer, seconds);
        }

        void LateUpdate()
        {
            UpdateSize();
            if (target != null)
            {
                Vector2 goal = ClampToBounds(target.position);
                basePosition = Vector2.SmoothDamp(basePosition, goal, ref velocity, smoothTime);
            }

            Vector2 shakeOffset = Vector2.zero;
            float amp = 0f;
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                amp = shakeAmplitude;
                if (shakeTimer <= 0f) shakeAmplitude = 0f;
            }
            if (FlowSink.OverCount > 0) amp = Mathf.Max(amp, InstabilityShake);
            if (amp > 0f) shakeOffset = Random.insideUnitCircle * amp;

            ApplyPosition(shakeOffset);
        }

        void UpdateSize()
        {
            int scale = Mathf.Max(1, Mathf.FloorToInt(Screen.height / (float)GameConstants.ReferenceHeight));
            Camera.orthographicSize = Screen.height / (2f * GameConstants.PixelsPerUnit * scale);
        }

        Vector2 ClampToBounds(Vector2 p)
        {
            float halfH = Camera.orthographicSize;
            float halfW = halfH * Camera.aspect;
            p.x = bounds.width <= halfW * 2f ? bounds.center.x : Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW);
            p.y = bounds.height <= halfH * 2f ? bounds.center.y : Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH);
            return p;
        }

        void ApplyPosition(Vector2 offset)
        {
            Vector2 p = basePosition + offset;
            float ppu = GameConstants.PixelsPerUnit;
            p.x = Mathf.Round(p.x * ppu) / ppu;
            p.y = Mathf.Round(p.y * ppu) / ppu;
            transform.position = new Vector3(p.x, p.y, -10f);
        }
    }
}
