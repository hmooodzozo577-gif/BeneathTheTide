using UnityEngine;

namespace BeneathTheTide
{
    public enum ResonanceState
    {
        Dim,
        Unstable,
        Stable,
        Renewed
    }

    /// <summary>
    /// The Resonance itself: an animated standing wave with four looks (dim, unstable, stable, renewed). In the city's
    /// heart it follows the real state of the system: dim while the Heart is unpowered, unstable while it is powered but
    /// the conduits are not balanced, stable when they are. The ending scene forces Renewed (ending A) or Dim (ending B).
    /// </summary>
    public class ResonanceView : MonoBehaviour
    {
        public SpriteAnimator animator;
        public Sprite[] dimFrames;
        public Sprite[] unstableFrames;
        public Sprite[] stableFrames;
        public Sprite[] renewedFrames;
        public float fps = 8f;

        [Header("Live state (stage 3). Leave empty to control it with SetState.")]
        public FlowNode source;
        public BalanceGroup balance;

        ResonanceState state = ResonanceState.Dim;
        bool applied;

        public ResonanceState State => state;

        void Start()
        {
            Apply(Evaluate(), true);
        }

        public void SetState(ResonanceState newState) => Apply(newState, false);

        ResonanceState Evaluate()
        {
            if (source == null) return state;
            if (!source.Powered) return ResonanceState.Dim;
            if (balance != null && balance.IsBalanced) return ResonanceState.Stable;
            return ResonanceState.Unstable;
        }

        void Update()
        {
            if (source == null) return;
            Apply(Evaluate(), false);
        }

        void Apply(ResonanceState newState, bool force)
        {
            if (applied && !force && newState == state) return;
            applied = true;
            state = newState;
            if (animator == null) return;

            Sprite[] frames;
            switch (newState)
            {
                case ResonanceState.Unstable: frames = unstableFrames; break;
                case ResonanceState.Stable: frames = stableFrames; break;
                case ResonanceState.Renewed: frames = renewedFrames; break;
                default: frames = dimFrames; break;
            }
            if (frames != null && frames.Length > 0) animator.Play(frames, fps, true);
        }
    }
}
