using System.Collections.Generic;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// A stream of water that pushes the explorer. It can be always on, pulse on a timer (a malfunctioning machine)
    /// or flow only while a sink is over-pressured (an unstable corridor). Never harmful; strong swimming beats it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CurrentZone : MonoBehaviour
    {
        const float WarnSeconds = 0.9f;

        public Vector2 flowVelocity = new Vector2(-3.2f, 0f);
        public bool alwaysOn;
        public FlowSink drivenBySink;
        public bool pulsing;
        public float pulseOnSeconds = 2f;
        public float pulseOffSeconds = 3.5f;
        public float pulseStartOffset;
        public Sprite dashSprite;
        [Tooltip("Final art: animated streak frames (replaces the single dash sprite).")]
        public Sprite[] dashFrames;
        public float dashFps = 10f;
        public Color dashColor = new Color(0.6f, 0.95f, 1f, 0.7f);

        BoxCollider2D area;
        readonly List<Transform> dashes = new List<Transform>();
        readonly List<SpriteRenderer> dashRenderers = new List<SpriteRenderer>();
        float clock;

        public bool IsActive
        {
            get
            {
                if (alwaysOn) return true;
                if (pulsing) return PulsePhase(out _);
                return drivenBySink != null && drivenBySink.State == SinkState.Over;
            }
        }

        bool PulsePhase(out float timeLeftInPhase)
        {
            float period = pulseOnSeconds + pulseOffSeconds;
            float t = Mathf.Repeat(clock + pulseStartOffset, period);
            bool on = t < pulseOnSeconds;
            timeLeftInPhase = on ? pulseOnSeconds - t : period - t;
            return on;
        }

        void Awake()
        {
            area = GetComponent<BoxCollider2D>();
            area.isTrigger = true;
        }

        void Start()
        {
            if (dashSprite == null && (dashFrames == null || dashFrames.Length == 0)) return;
            int count = Mathf.Clamp(Mathf.RoundToInt(area.size.x * area.size.y / 6f), 4, 28);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Dash");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dashFrames != null && dashFrames.Length > 0 ? dashFrames[0] : dashSprite;
                sr.sortingOrder = 22;
                if (dashFrames != null && dashFrames.Length > 0)
                {
                    var anim = go.AddComponent<SpriteAnimator>();
                    anim.target = sr;
                    anim.randomizePhase = true;
                    anim.Play(dashFrames, dashFps, true);
                }
                sr.color = Color.clear;
                go.transform.localPosition = RandomLocal();
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(flowVelocity.y, flowVelocity.x) * Mathf.Rad2Deg);
                dashes.Add(go.transform);
                dashRenderers.Add(sr);
            }
        }

        Vector3 RandomLocal()
        {
            Vector2 half = area.size / 2f;
            return new Vector3(Random.Range(-half.x, half.x) + area.offset.x, Random.Range(-half.y, half.y) + area.offset.y, 0f);
        }

        void Update()
        {
            clock += Time.deltaTime;
            bool active = IsActive;
            float warn = 0f;
            if (pulsing && !active)
            {
                PulsePhase(out float left);
                if (left < WarnSeconds) warn = 0.35f + 0.25f * Mathf.Sin(Time.time * 18f);
            }

            Vector2 dir = flowVelocity.normalized;
            float speed = flowVelocity.magnitude * 1.2f;
            Vector2 half = area.size / 2f;

            for (int i = 0; i < dashes.Count; i++)
            {
                var sr = dashRenderers[i];
                float alpha = active ? dashColor.a : warn * dashColor.a;
                sr.color = new Color(dashColor.r, dashColor.g, dashColor.b, alpha);
                if (alpha <= 0f) continue;

                var t = dashes[i];
                t.position += (Vector3)(dir * speed * Time.deltaTime);
                Vector3 local = transform.InverseTransformPoint(t.position);
                if (Mathf.Abs(local.x - area.offset.x) > half.x || Mathf.Abs(local.y - area.offset.y) > half.y)
                {
                    Vector3 respawn = RandomLocal();
                    // Re-enter from the upstream edge so the streaks read as one continuous stream.
                    if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)) respawn.x = area.offset.x - Mathf.Sign(dir.x) * half.x;
                    else respawn.y = area.offset.y - Mathf.Sign(dir.y) * half.y;
                    t.localPosition = respawn;
                }
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!IsActive) return;
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null) player.AddCurrent(flowVelocity);
        }
    }
}

