using System.Collections.Generic;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Base class for everything the explorer can use with E. Instances register themselves in a static list.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> all = new List<Interactable>();
        public static IReadOnlyList<Interactable> All => all;

        [Tooltip("How far beyond the object's drawn sprites (world units) the explorer can be and still use it. 0 = touching it.")]
        public float interactRadius = 1.8f;

        SpriteRenderer[] bodyRenderers;

        /// <summary>Text shown after "[E]". An empty prompt means the object currently cannot be targeted.</summary>
        public abstract string Prompt { get; }

        public abstract void Interact(PlayerInteractor who);

        protected virtual void OnEnable()
        {
            bodyRenderers = null;
            all.Add(this);
        }

        protected virtual void OnDisable() => all.Remove(this);

        /// <summary>
        /// Distance from a point to the object's drawn body (0 when the point is inside it), not to its pivot. A tall pillar whose
        /// pivot is on the seabed, or a wide ring, can therefore be used from the side or from above, wherever it is drawn.
        /// Glows, halos and lights are ignored because they are far larger than the object itself.
        /// </summary>
        public float DistanceTo(Vector2 point)
        {
            if (bodyRenderers == null) CollectBody();

            bool any = false;
            Bounds bounds = default;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                var r = bodyRenderers[i];
                if (r == null || !r.enabled || r.sprite == null) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!any) return Vector2.Distance(point, transform.position);

            var probe = new Vector3(point.x, point.y, bounds.center.z);
            return Vector2.Distance(point, bounds.ClosestPoint(probe));
        }

        void CollectBody()
        {
            var list = new List<SpriteRenderer>();
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                string n = r.name;
                if (n.IndexOf("Glow", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Halo", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || n.IndexOf("Light", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                list.Add(r);
            }
            bodyRenderers = list.ToArray();
        }

        /// <summary>Shows a toast for a localization key (plus optional format arguments).</summary>
        protected static void Toast(string key, float seconds = 3.5f)
        {
            if (GameHud.Instance != null) GameHud.Instance.ShowToast(Loc.T(key), seconds);
        }
    }
}
