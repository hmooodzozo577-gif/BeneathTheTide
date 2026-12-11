using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Solves the water network. The rule the player learns: pressure leaving a node is divided equally among all
    /// open outgoing valves. Recalculated whenever a valve or power state changes.
    /// </summary>
    public class FlowNetwork : MonoBehaviour
    {
        const int MaxDepth = 32;

        public FlowNode[] nodes;
        public FlowEdge[] edges;

        bool dirty = true;

        public void MarkDirty() => dirty = true;

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            Recalculate();
        }

        public void Recalculate()
        {
            foreach (var n in nodes) n.Pressure = 0f;
            foreach (var e in edges) e.flow = 0f;

            foreach (var n in nodes)
            {
                if (n.kind == FlowNodeKind.Source && n.Powered) Propagate(n, n.sourcePressure, 0);
            }

            foreach (var e in edges)
            {
                if (e.channel != null) e.channel.Flow = e.flow;
            }
        }

        void Propagate(FlowNode node, float pressure, int depth)
        {
            if (depth > MaxDepth) return;
            node.Pressure += pressure;

            int open = 0;
            foreach (var e in edges)
            {
                if (e.from == node && e.IsOpen) open++;
            }
            if (open == 0) return;

            float share = pressure / open;
            foreach (var e in edges)
            {
                if (e.from != node || !e.IsOpen) continue;
                e.flow += share;
                Propagate(e.to, share, depth + 1);
            }
        }
    }
}
