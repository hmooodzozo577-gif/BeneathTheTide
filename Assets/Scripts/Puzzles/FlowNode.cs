using UnityEngine;

namespace BeneathTheTide
{
    public enum FlowNodeKind
    {
        Source,
        Junction,
        Sink
    }

    /// <summary>
    /// A point in the water network. Sources inject pressure, junctions pass it on, sinks receive it. At every node
    /// the incoming pressure is shared equally between the outgoing channels whose valves are open.
    /// </summary>
    public class FlowNode : MonoBehaviour, IActivatable
    {
        public FlowNodeKind kind = FlowNodeKind.Junction;
        public float sourcePressure = 4f;
        public bool startsPowered = true;
        public FlowNetwork network;
        public MechanismVisual visual;

        public bool Powered { get; private set; }
        public float Pressure { get; set; }

        void Awake()
        {
            Powered = kind != FlowNodeKind.Source || startsPowered;
        }

        void Start()
        {
            RefreshVisual();
        }

        public void Activate(bool instant)
        {
            if (Powered) return;
            Powered = true;
            RefreshVisual();
            if (network != null) network.MarkDirty();
            if (!instant) AudioManager.Play(Sfx.Activate);
        }

        void RefreshVisual()
        {
            if (visual == null || kind != FlowNodeKind.Source) return;
            visual.SetState(Powered ? MechanismState.Active : MechanismState.Inactive);
        }
    }
}
