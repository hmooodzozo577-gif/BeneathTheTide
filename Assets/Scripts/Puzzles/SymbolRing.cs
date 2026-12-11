using System.Collections;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>A stone ring that cycles through the ancient symbols each time it is used.</summary>
    public class SymbolRing : Interactable
    {
        const float TurnSeconds = 0.28f;

        public Sprite[] symbolSprites;
        [Tooltip("Optional glyph variants (indexed like symbolSprites) shown once the seal has accepted the combination.")]
        public Sprite[] solvedSymbolSprites;
        [Tooltip("Optional glyph variants shown while the seal is refusing the combination.")]
        public Sprite[] unstableSymbolSprites;
        public SymbolId startSymbol = SymbolId.Anchor;
        public SpriteRenderer glyph;
        [Tooltip("Glyph colour once the seal has accepted the combination (used when no solved sprites are given).")]
        public Color solvedColor = Color.white;
        [Tooltip("Glyph colour while the seal is refusing the combination (used when no unstable sprites are given).")]
        public Color unstableColor = Color.white;
        public Transform rotor;
        [Tooltip("Placeholder ring art rotates; the final ring art stays still and only the glyph changes.")]
        public bool rotateBody = true;
        public MechanismVisual visual;

        SymbolId current;
        bool locked;
        Coroutine turning;
        Coroutine flashing;
        float rotorAngle;

        public SymbolId Current => current;
        public bool IsLocked => locked;

        public override string Prompt => locked ? "" : Loc.T("prompt.turn_ring");

        void Awake()
        {
            current = startSymbol;
            ApplyGlyph();
        }

        public override void Interact(PlayerInteractor who)
        {
            if (locked) return;
            current = (SymbolId)(((int)current + 1) % symbolSprites.Length);
            ApplyGlyph();
            AudioManager.Play(Sfx.RingTurn, 0.8f);
            if (turning != null) StopCoroutine(turning);
            turning = StartCoroutine(Turn());
        }

        public void SetSymbol(SymbolId symbol)
        {
            current = symbol;
            ApplyGlyph();
        }

        /// <summary>The seal accepted the combination: rings stop responding and show their solved state.</summary>
        public void Lock()
        {
            locked = true;
            if (visual != null) visual.SetState(MechanismState.Solved);
            ApplyGlyph();
        }

        /// <summary>The seal refused the combination: the ring shows its unstable state for a moment, then settles.</summary>
        public void Reject()
        {
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash());
        }

        void ApplyGlyph(bool unstable = false)
        {
            if (glyph == null || symbolSprites == null) return;
            int i = (int)current;
            if (i >= symbolSprites.Length) return;

            Sprite sprite = symbolSprites[i];
            var variants = unstable ? unstableSymbolSprites : (locked ? solvedSymbolSprites : null);
            if (variants != null && i < variants.Length && variants[i] != null) sprite = variants[i];
            glyph.sprite = sprite;
            glyph.color = unstable ? unstableColor : (locked ? solvedColor : Color.white);
        }

        IEnumerator Turn()
        {
            float from = rotorAngle;
            float to = rotorAngle + 360f / Mathf.Max(1, symbolSprites.Length);
            float t = 0f;
            while (t < TurnSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / TurnSeconds));
                if (rotateBody)
                {
                    rotorAngle = Mathf.Lerp(from, to, k);
                    if (rotor != null) rotor.localRotation = Quaternion.Euler(0f, 0f, rotorAngle);
                }
                if (glyph != null) glyph.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (rotateBody) rotorAngle = to % 360f;
            if (glyph != null) glyph.transform.localScale = Vector3.one;
            turning = null;
        }

        IEnumerator Flash()
        {
            if (visual != null) visual.SetState(MechanismState.Unstable);
            ApplyGlyph(true);
            yield return new WaitForSeconds(0.7f);
            if (visual != null && !locked) visual.SetState(MechanismState.Inactive);
            ApplyGlyph();
            flashing = null;
        }
    }
}
