using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Slow sway for kelp and hanging chains.</summary>
    public class SwayAnimator : MonoBehaviour
    {
        public float degrees = 4f;
        public float speed = 0.9f;
        public float phase;

        void Start()
        {
            phase += transform.position.x * 0.37f;
        }

        void Update()
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed + phase) * degrees);
        }
    }
}

