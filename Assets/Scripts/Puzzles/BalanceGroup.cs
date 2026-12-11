using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// The final system: several conduits must be stable at the same moment. Once they have held for a while the
    /// core chamber opens permanently. Indicators mirror each conduit so the state is readable from the core.
    /// </summary>
    public class BalanceGroup : MonoBehaviour
    {
        public string persistentId;
        public FlowSink[] sinks;
        public MechanismVisual[] indicators;
        public MonoBehaviour[] targets;
        public float holdSeconds = 2.5f;

        float heldFor;
        bool latched;

        /// <summary>True right now when every conduit is inside its safe range.</summary>
        public bool IsBalanced
        {
            get
            {
                if (sinks == null || sinks.Length == 0) return false;
                foreach (var s in sinks)
                {
                    if (s.State != SinkState.Stable) return false;
                }
                return true;
            }
        }

        public bool IsLatched => latched;

        void Start()
        {
            if (GameManager.Instance.Save.HasFlag(persistentId))
            {
                latched = true;
                ActivatableUtil.ActivateAll(targets, true);
            }
        }

        void Update()
        {
            for (int i = 0; i < sinks.Length && i < indicators.Length; i++)
            {
                if (indicators[i] == null) continue;
                var state = sinks[i].State;
                indicators[i].SetState(state == SinkState.Stable ? MechanismState.Solved
                    : state == SinkState.Over ? MechanismState.Unstable : MechanismState.Inactive);
            }

            if (latched) return;

            if (IsBalanced)
            {
                heldFor += Time.deltaTime;
                if (heldFor >= holdSeconds) Latch();
            }
            else
            {
                heldFor = 0f;
            }
        }

        void Latch()
        {
            latched = true;
            var game = GameManager.Instance;
            game.Save.SetFlag(persistentId, true);
            game.SaveNow();
            AudioManager.Play(Sfx.Solve);
            if (GameHud.Instance != null) GameHud.Instance.ShowToast(Loc.T("balance.done"), 4.5f);
            ActivatableUtil.ActivateAll(targets, false);
        }
    }
}
