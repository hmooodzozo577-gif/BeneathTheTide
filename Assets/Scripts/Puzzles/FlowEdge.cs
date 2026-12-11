using System;

namespace BeneathTheTide
{
    /// <summary>A channel between two nodes, optionally controlled by a valve.</summary>
    [Serializable]
    public class FlowEdge
    {
        public string label;
        public FlowNode from;
        public FlowNode to;
        public Valve valve;
        public FlowChannel channel;

        [NonSerialized] public float flow;

        public bool IsOpen => valve == null || valve.IsOpen;
    }
}
