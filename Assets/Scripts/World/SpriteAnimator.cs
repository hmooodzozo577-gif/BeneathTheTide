using System;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Plays a looping or one-shot frame sequence on a SpriteRenderer (flora sway, lantern flame, currents, effects).
    /// Frames come from the art package's sprite sheets; the animator itself never tints or scales anything.
    /// </summary>
    public class SpriteAnimator : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
        public bool playOnEnable = true;
        public bool destroyOnFinish;
        [Tooltip("Random start offset (in frames) so repeated props do not move in lockstep.")]
        public bool randomizePhase;

        float clock;
        bool playing;

        public bool IsPlaying => playing;
        public event Action Finished;

        void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
        }

        void OnEnable()
        {
            if (randomizePhase && frames != null && frames.Length > 0) clock = UnityEngine.Random.Range(0f, frames.Length);
            playing = playOnEnable;
            Apply();
        }

        public void Play(Sprite[] newFrames, float newFps, bool newLoop)
        {
            frames = newFrames;
            fps = newFps;
            loop = newLoop;
            clock = 0f;
            playing = frames != null && frames.Length > 0;
            Apply();
        }

        public void Stop(Sprite finalFrame = null)
        {
            playing = false;
            if (finalFrame != null && target != null) target.sprite = finalFrame;
        }

        void Update()
        {
            if (!playing || frames == null || frames.Length == 0) return;
            clock += Time.deltaTime * Mathf.Max(0.01f, fps);

            if (!loop && clock >= frames.Length)
            {
                playing = false;
                if (target != null) target.sprite = frames[frames.Length - 1];
                Finished?.Invoke();
                if (destroyOnFinish) Destroy(gameObject);
                return;
            }
            Apply();
        }

        void Apply()
        {
            if (target == null || frames == null || frames.Length == 0) return;
            int index = Mathf.Clamp((int)clock % Mathf.Max(1, frames.Length), 0, frames.Length - 1);
            if (!loop && clock >= frames.Length) index = frames.Length - 1;
            target.sprite = frames[index];
        }
    }
}
