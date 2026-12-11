using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Finds the nearest usable <see cref="Interactable"/>, shows its prompt and triggers it with E / A.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public PlayerAnimator animator;
        public float cooldownSeconds = 0.2f;

        float cooldown;

        public Interactable Current { get; private set; }

        void Update()
        {
            cooldown -= Time.deltaTime;
            if (Time.timeScale <= 0f || PauseMenu.IsPaused)
            {
                SetPrompt(null);
                return;
            }

            Current = FindBest();
            SetPrompt(Current);

            if (GameInput.InteractPressed && Current != null && cooldown <= 0f) Use(Current);
        }

        Interactable FindBest()
        {
            Interactable best = null;
            float bestDistance = float.MaxValue;
            Vector2 p = transform.position;
            var all = Interactable.All;
            for (int i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                if (!candidate.isActiveAndEnabled || string.IsNullOrEmpty(candidate.Prompt)) continue;
                float d = candidate.DistanceTo(p);
                if (d > candidate.interactRadius || d >= bestDistance) continue;
                best = candidate;
                bestDistance = d;
            }
            return best;
        }

        void SetPrompt(Interactable target)
        {
            var hud = GameHud.Instance;
            if (hud == null) return;
            // the inscription panel already shows its own "E next / close" hint
            hud.SetPrompt(target != null && !hud.IsInscriptionOpen ? target.Prompt : "");
        }

        /// <summary>Uses a specific interactable if it is in range. Returns true when the interaction happened.</summary>
        public bool TryInteractWith(Interactable target)
        {
            if (target == null || !target.isActiveAndEnabled) return false;
            if (target.DistanceTo(transform.position) > target.interactRadius) return false;
            Use(target);
            return true;
        }

        void Use(Interactable target)
        {
            cooldown = cooldownSeconds;
            if (animator != null) animator.PlayInteract();
            target.Interact(this);
        }
    }
}
