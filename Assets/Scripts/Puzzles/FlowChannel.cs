using System.Collections.Generic;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Visual for one pipe: glowing pulses travel along the path from source to sink while water flows.</summary>
    public class FlowChannel : MonoBehaviour
    {
        const float PulseSpacing = 1.6f;
        const float BaseSpeed = 2.2f;

        public Vector2[] path;
        public Sprite pulseSprite;
        public Color pulseColor = new Color(0.35f, 1f, 0.9f, 0.9f);
        [Tooltip("Placeholder pipes animate travelling dots; the final conduit tiles animate themselves (PipeNetworkView).")]
        public bool showPulses = true;
        [Tooltip("The sink at the end of this pipe; while it is over-pressured the pipe shows its unstable look.")]
        public FlowSink endSink;

        readonly List<SpriteRenderer> pulses = new List<SpriteRenderer>();
        float length;
        float offset;
        float flow;

        public float Flow
        {
            get => flow;
            set => flow = value;
        }

        public bool IsFlowing => flow > 0.05f;
        public bool IsUnstable => endSink != null && endSink.State == SinkState.Over;

        void Start()
        {
            if (!showPulses) return;
            length = 0f;
            for (int i = 1; i < path.Length; i++) length += Vector2.Distance(path[i - 1], path[i]);
            int count = Mathf.Max(2, Mathf.RoundToInt(length / PulseSpacing));
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Pulse");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pulseSprite;
                sr.sortingOrder = -15;
                sr.color = pulseColor;
                go.SetActive(false);
                pulses.Add(sr);
            }
        }

        void Update()
        {
            if (!showPulses) return;
            bool flowing = flow > 0.05f && length > 0f;
            float strength = Mathf.Clamp01(flow / 4f);
            offset += Time.deltaTime * BaseSpeed * (0.6f + flow * 0.35f);

            for (int i = 0; i < pulses.Count; i++)
            {
                var pulse = pulses[i];
                if (pulse.gameObject.activeSelf != flowing) pulse.gameObject.SetActive(flowing);
                if (!flowing) continue;

                float d = Mathf.Repeat(offset + i * (length / pulses.Count), length);
                pulse.transform.position = PointAt(d, out Vector2 dir);
                pulse.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                var c = pulseColor;
                c.a = pulseColor.a * Mathf.Lerp(0.5f, 1f, strength);
                pulse.color = c;
            }
        }

        Vector2 PointAt(float distance, out Vector2 direction)
        {
            direction = Vector2.right;
            for (int i = 1; i < path.Length; i++)
            {
                float segment = Vector2.Distance(path[i - 1], path[i]);
                direction = (path[i] - path[i - 1]).normalized;
                if (distance <= segment) return Vector2.Lerp(path[i - 1], path[i], segment > 0f ? distance / segment : 0f);
                distance -= segment;
            }
            return path[path.Length - 1];
        }
    }
}
