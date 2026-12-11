using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// The shared visual language of every mechanism: inactive, active, blocked, unstable and solved.
    /// With the final art (<see cref="useSpriteStates"/>) every state is its own drawn sprite and nothing is tinted
    /// (the palette-locked art must not be recoloured). Without it, the placeholder look is used: tint + glow + shake.
    /// </summary>
    public class MechanismVisual : MonoBehaviour
    {
        public SpriteRenderer body;
        public SpriteRenderer glow;
        public MechanismState startState = MechanismState.Inactive;
        public bool shakeWhenUnstable = true;
        public float shakeAmount = 0.05f;
        [Tooltip("Placeholder look only: tint the body per state. Turn off for solid art that must keep its own colours.")]
        public bool tintBody = true;

        [Header("Final art: one sprite per state")]
        public bool useSpriteStates;
        public Sprite inactiveSprite;
        public Sprite activeSprite;
        public Sprite blockedSprite;
        public Sprite unstableSprite;
        public Sprite solvedSprite;

        static readonly Color InactiveTint = new Color(0.5f, 0.58f, 0.62f, 1f);
        static readonly Color ActiveTint = Color.white;
        static readonly Color UnstableTint = new Color(1f, 0.6f, 0.5f, 1f);
        static readonly Color SolvedTint = new Color(0.85f, 1f, 0.96f, 1f);

        static readonly Color GlowActive = new Color(0.25f, 0.95f, 0.85f, 0.5f);
        static readonly Color GlowUnstable = new Color(1f, 0.35f, 0.2f, 0.7f);
        static readonly Color GlowSolved = new Color(0.55f, 1f, 0.95f, 0.75f);

        MechanismState state;
        Vector3 bodyOrigin;
        bool originCaptured;

        public MechanismState State => state;

        void Awake()
        {
            CaptureOrigin();
            SetState(startState);
        }

        void CaptureOrigin()
        {
            if (originCaptured || body == null) return;
            bodyOrigin = body.transform.localPosition;
            originCaptured = true;
        }

        public void SetState(MechanismState newState)
        {
            CaptureOrigin();
            state = newState;

            if (useSpriteStates)
            {
                if (body != null)
                {
                    var sprite = SpriteFor(newState);
                    if (sprite != null) body.sprite = sprite;
                    body.color = Color.white;
                }
                if (glow != null) glow.enabled = false;
                return;
            }

            if (body != null && tintBody) body.color = TintFor(newState);
            if (glow != null)
            {
                glow.enabled = newState != MechanismState.Inactive && newState != MechanismState.Blocked;
                glow.color = GlowFor(newState);
            }
            if (newState != MechanismState.Unstable && body != null && originCaptured)
                body.transform.localPosition = bodyOrigin;
        }

        Sprite SpriteFor(MechanismState s)
        {
            switch (s)
            {
                case MechanismState.Active: return activeSprite != null ? activeSprite : inactiveSprite;
                case MechanismState.Unstable: return unstableSprite != null ? unstableSprite : inactiveSprite;
                case MechanismState.Solved: return solvedSprite != null ? solvedSprite : (activeSprite != null ? activeSprite : inactiveSprite);
                case MechanismState.Blocked: return blockedSprite != null ? blockedSprite : inactiveSprite;
                default: return inactiveSprite;
            }
        }

        static Color TintFor(MechanismState s)
        {
            switch (s)
            {
                case MechanismState.Active: return ActiveTint;
                case MechanismState.Unstable: return UnstableTint;
                case MechanismState.Solved: return SolvedTint;
                default: return InactiveTint;
            }
        }

        static Color GlowFor(MechanismState s)
        {
            switch (s)
            {
                case MechanismState.Active: return GlowActive;
                case MechanismState.Unstable: return GlowUnstable;
                case MechanismState.Solved: return GlowSolved;
                default: return Color.clear;
            }
        }

        void Update()
        {
            if (useSpriteStates) return;
            if (glow == null || state == MechanismState.Inactive || state == MechanismState.Blocked) return;

            Color baseColor = GlowFor(state);
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * (state == MechanismState.Unstable ? 14f : 2.2f) + transform.position.x);
            float k = state == MechanismState.Solved ? Mathf.Lerp(0.85f, 1f, wave) : Mathf.Lerp(0.55f, 1f, wave);
            glow.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);

            if (state == MechanismState.Unstable && shakeWhenUnstable && body != null)
            {
                Vector2 jitter = Random.insideUnitCircle * shakeAmount;
                body.transform.localPosition = bodyOrigin + new Vector3(jitter.x, jitter.y, 0f);
            }
        }
    }
}
