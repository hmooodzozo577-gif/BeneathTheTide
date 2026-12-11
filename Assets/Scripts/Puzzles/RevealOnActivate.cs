using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Fades scenery in when a puzzle is solved (the first glimpse of the distant central structure).</summary>
    public class RevealOnActivate : MonoBehaviour, IActivatable
    {
        public SpriteRenderer[] renderers;
        public float fadeSeconds = 4f;
        public string toastKey;

        float progress;
        bool revealing;

        void Awake()
        {
            SetAlpha(0f);
        }

        public void Activate(bool instant)
        {
            if (revealing) return;
            revealing = true;
            if (instant) { progress = 1f; SetAlpha(1f); return; }
            if (GameHud.Instance != null && !string.IsNullOrEmpty(toastKey)) GameHud.Instance.ShowToast(Loc.T(toastKey), 5f);
        }

        void Update()
        {
            if (!revealing || progress >= 1f) return;
            progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime / Mathf.Max(0.1f, fadeSeconds));
            SetAlpha(progress);
        }

        void SetAlpha(float a)
        {
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var c = r.color;
                c.a = a;
                r.color = c;
            }
        }
    }
}
