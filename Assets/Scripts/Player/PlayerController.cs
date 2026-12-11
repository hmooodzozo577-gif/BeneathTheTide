using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Free four-direction swimming. Velocity eases toward the input direction (acceleration) and glides to a stop
    /// (deceleration) so movement feels like water rather than ground. Currents add to the velocity.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Swimming feel")]
        public float maxSpeed = 4.6f;
        public float acceleration = 15f;
        public float deceleration = 6.5f;
        [Tooltip("Gentle vertical drift while idle, in units/second amplitude.")]
        public float idleBobSpeed = 0.18f;
        [Tooltip("Upper bound for the combined swim + current speed.")]
        public float maxTotalSpeed = 8f;

        Rigidbody2D body;
        Vector2 moveInput;
        Vector2 pendingCurrent;
        float bobClock;

        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public Vector2 MoveInput => moveInput;
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;

        void Awake()
        {
            Instance = this;
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            moveInput = Time.timeScale > 0f && !PauseMenu.IsPaused ? GameInput.Move : Vector2.zero;
        }

        void FixedUpdate()
        {
            Vector2 target = moveInput * maxSpeed + pendingCurrent;
            pendingCurrent = Vector2.zero;
            bool hasInput = moveInput.sqrMagnitude > 0.01f;
            if (!hasInput)
            {
                bobClock += Time.fixedDeltaTime;
                target.y += Mathf.Sin(bobClock * 1.6f) * idleBobSpeed;
            }

            float rate = hasInput ? acceleration : deceleration;
            Vector2 v = Vector2.MoveTowards(body.linearVelocity, target, rate * Time.fixedDeltaTime);
            if (v.magnitude > maxTotalSpeed) v = v.normalized * maxTotalSpeed;
            body.linearVelocity = v;
        }

        /// <summary>
        /// Called by current zones every physics step while the player is inside them. The flow velocity is added to
        /// the swim target, so swimming against a current is slower but always possible.
        /// </summary>
        public void AddCurrent(Vector2 flowVelocity)
        {
            pendingCurrent += flowVelocity;
        }

        public void TeleportTo(Vector2 position)
        {
            body.position = position;
            body.linearVelocity = Vector2.zero;
            transform.position = position;
            pendingCurrent = Vector2.zero;
        }
    }
}
