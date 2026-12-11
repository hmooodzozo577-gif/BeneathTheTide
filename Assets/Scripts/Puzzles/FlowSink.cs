using UnityEngine;

namespace BeneathTheTide
{
    public enum SinkState
    {
        Dry,
        Under,
        Stable,
        Over
    }

    /// <summary>
    /// Something fed by the network (a gate, a conduit). It is satisfied only while its pressure stays inside a
    /// safe range. Too little does nothing; too much makes it unstable (shaking, rumble, currents) but never
    /// harms the player. Latching sinks stay solved once they have held a stable pressure long enough.
    /// </summary>
    public class FlowSink : MonoBehaviour
    {
        const float Tolerance = 0.01f;
        const float OverToastCooldown = 8f;

        static int overCount;
        public static int OverCount => overCount;

        /// <summary>Raised when any sink starts to be over-pressured (the explorer flinches, effects start).</summary>
        public static event System.Action OverStarted;

        public FlowNode node;
        public float minPressure = 1.5f;
        public float maxPressure = 2.5f;
        public bool latch = true;
        public float holdSeconds = 1.2f;
        public string persistentId;
        public MonoBehaviour[] targets;
        public MechanismVisual visual;
        public string overMessageKey = "sink.over.gate";
        [Tooltip("Hint shown when the pressure stays below the safe band for a while (leave empty for none).")]
        public string underMessageKey;
        public float underHintDelay = 4f;

        float underTime;
        float lastUnderToast = -100f;
        float stableTime;
        bool latched;
        bool wasOver;
        float lastOverToast = -100f;
        SpriteAnimator warningFx;

        public SinkState State { get; private set; } = SinkState.Dry;
        public bool IsLatched => latched;
        public bool IsSatisfied => latched || State == SinkState.Stable;

        void Start()
        {
            if (latch && !string.IsNullOrEmpty(persistentId) && GameManager.Instance.Save.HasFlag(persistentId))
            {
                latched = true;
                State = SinkState.Stable;
                if (visual != null) visual.SetState(MechanismState.Solved);
                ActivatableUtil.ActivateAll(targets, true);
            }
        }

        void OnDisable()
        {
            if (wasOver) { overCount = Mathf.Max(0, overCount - 1); wasOver = false; }
            StopWarning();
        }

        void StopWarning()
        {
            if (warningFx != null) Destroy(warningFx.gameObject);
            warningFx = null;
        }

        void Update()
        {
            if (latched) return;

            State = Evaluate(node.Pressure);

            bool over = State == SinkState.Over;
            if (over != wasOver)
            {
                wasOver = over;
                overCount = Mathf.Max(0, overCount + (over ? 1 : -1));
                if (over)
                {
                    OverStarted?.Invoke();
                    if (warningFx == null) warningFx = Vfx.Play("pressure_warning", transform.position, 1.2f);
                }
                else
                {
                    StopWarning();
                }
                if (over && Time.time - lastOverToast > OverToastCooldown)
                {
                    lastOverToast = Time.time;
                    AudioManager.Play(Sfx.Wrong, 0.7f);
                    if (GameHud.Instance != null && !string.IsNullOrEmpty(overMessageKey)) GameHud.Instance.ShowToast(Loc.T(overMessageKey), 3.5f);
                }
            }

            // pressure that stays too low is not an error, but a short hint says what to do about it
            if (State == SinkState.Under && !string.IsNullOrEmpty(underMessageKey))
            {
                underTime += Time.deltaTime;
                if (underTime >= underHintDelay && Time.time - lastUnderToast > 25f && GameHud.Instance != null)
                {
                    lastUnderToast = Time.time;
                    GameHud.Instance.ShowToast(Loc.T(underMessageKey), 4.5f);
                }
            }
            else
            {
                underTime = 0f;
            }

            if (State == SinkState.Stable)
            {
                stableTime += Time.deltaTime;
                if (latch && stableTime >= holdSeconds) Latch();
            }
            else
            {
                stableTime = 0f;
            }

            if (visual != null && !latched) visual.SetState(StateToVisual(State));
        }

        SinkState Evaluate(float pressure)
        {
            if (pressure <= Tolerance) return SinkState.Dry;
            if (pressure < minPressure - Tolerance) return SinkState.Under;
            if (pressure > maxPressure + Tolerance) return SinkState.Over;
            return SinkState.Stable;
        }

        static MechanismState StateToVisual(SinkState s)
        {
            switch (s)
            {
                case SinkState.Stable: return MechanismState.Active;
                case SinkState.Over: return MechanismState.Unstable;
                default: return MechanismState.Inactive;
            }
        }

        void Latch()
        {
            latched = true;
            StopWarning();
            if (wasOver) { overCount = Mathf.Max(0, overCount - 1); wasOver = false; }
            if (visual != null) visual.SetState(MechanismState.Solved);

            var game = GameManager.Instance;
            game.Save.SetFlag(persistentId, true);
            game.SaveNow();
            AudioManager.Play(Sfx.Solve);
            ActivatableUtil.ActivateAll(targets, false);
        }
    }
}
