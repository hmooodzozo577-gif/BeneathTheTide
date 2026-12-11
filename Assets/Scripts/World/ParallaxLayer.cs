using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Background layer that follows the camera by a fraction, giving depth. 1 = locked to the camera (infinitely far),
    /// 0 = fixed in the world. Position is computed from the layer's authored origin, so teleports never desync it.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        public Vector2 follow = new Vector2(0.5f, 0f);

        Transform cam;
        Vector3 origin;

        void Start()
        {
            origin = transform.position;
        }

        void LateUpdate()
        {
            if (cam == null)
            {
                var main = Camera.main;
                if (main == null) return;
                cam = main.transform;
            }

            float ppu = GameConstants.PixelsPerUnit;
            float x = origin.x + (cam.position.x - origin.x) * follow.x;
            float y = origin.y + (cam.position.y - origin.y) * follow.y;
            transform.position = new Vector3(Mathf.Round(x * ppu) / ppu, Mathf.Round(y * ppu) / ppu, origin.z);
        }
    }
}
