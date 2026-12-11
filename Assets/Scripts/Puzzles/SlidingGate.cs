using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// A stone slab that slides open when activated. Gates only ever open, so the player cannot be trapped by one.
    /// The slab carries a kinematic Rigidbody2D so the explorer collides with it correctly while it moves.
    /// </summary>
    public class SlidingGate : MonoBehaviour, IActivatable
    {
        public Rigidbody2D slab;
        public Vector2 openOffset = new Vector2(0f, 12f);
        public float openSeconds = 3.2f;
        public MechanismVisual visual;
        public float shakeAmplitude = 0.08f;

        Vector2 closedPosition;
        float progress;
        float target;

        public bool IsOpen => target >= 1f && progress >= 1f;
        public bool IsOpening => target >= 1f && progress < 1f;

        void Awake()
        {
            closedPosition = slab != null ? slab.position : (Vector2)transform.position;
            if (slab != null) slab.bodyType = RigidbodyType2D.Kinematic;
        }

        public void Activate(bool instant)
        {
            if (target >= 1f) return;
            target = 1f;
            if (visual != null) visual.SetState(MechanismState.Solved);

            if (instant)
            {
                progress = 1f;
                Apply();
                return;
            }

            AudioManager.Play(Sfx.GateOpen);
            if (slab != null)
            {
                Vfx.Play("dust_puff", slab.position, 1.5f);
                Vfx.Play("debris_chips", slab.position, 1.2f);
            }
            var rig = Camera.main != null ? Camera.main.GetComponent<CameraRig>() : null;
            if (rig != null) rig.Shake(shakeAmplitude, openSeconds * 0.7f);
        }

        void FixedUpdate()
        {
            if (progress >= target) return;
            progress = Mathf.MoveTowards(progress, target, Time.fixedDeltaTime / Mathf.Max(0.1f, openSeconds));
            Apply();
        }

        void Apply()
        {
            if (slab == null) return;
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            Vector2 p = closedPosition + openOffset * eased;
            slab.position = p;
            slab.transform.position = p;
        }
    }
}
