using System;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>A named frame sequence for the explorer (frames, speed, loop flag).</summary>
    [Serializable]
    public class AnimClip
    {
        public Sprite[] frames;
        public float fps = 10f;
        public bool loop = true;

        public bool HasFrames => frames != null && frames.Length > 0;
        public float Duration => HasFrames ? frames.Length / Mathf.Max(0.01f, fps) : 0f;

        public Sprite FrameAt(float time, bool reversed = false)
        {
            if (!HasFrames) return null;
            int index = (int)(time * Mathf.Max(0.01f, fps));
            index = loop ? index % frames.Length : Mathf.Clamp(index, 0, frames.Length - 1);
            return frames[reversed ? frames.Length - 1 - index : index];
        }
    }

    /// <summary>
    /// Frame animation for the explorer: idle float, horizontal / upward / downward swimming, turning through the front
    /// view, interaction, inspecting an inscription (while its panel is open), discovery and the startle flinch used when
    /// a gate becomes unstable. Missing clips fall back to the nearest available one, so placeholder art still works.
    /// The art faces right; facing left uses flipX.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        const float StartleCooldown = 2.5f;

        public SpriteRenderer body;
        public PlayerController controller;
        public AnimClip idle;
        public AnimClip swimHorizontal;
        public AnimClip swimUp;
        public AnimClip swimDown;
        public AnimClip turn;
        public AnimClip interact;
        public AnimClip inspect;
        public AnimClip discovery;
        public AnimClip startle;

        public float maxTiltDegrees = 18f;
        public float tiltSmoothing = 10f;

        int facing = 1;
        bool turning;
        int turnTarget = 1;
        float turnClock;
        AnimClip oneShot;
        float oneShotClock;
        AnimClip lastClip;
        float loopClock;
        float tilt;
        float strokeSoundTimer;
        float lastStartle = -100f;

        public int FacingSign => facing;

        void OnEnable() => FlowSink.OverStarted += PlayStartle;

        void OnDisable() => FlowSink.OverStarted -= PlayStartle;

        public void PlayInteract() => PlayOneShot(interact);

        public void PlayDiscovery() => PlayOneShot(discovery);

        public void PlayStartle()
        {
            if (Time.time - lastStartle < StartleCooldown) return;
            lastStartle = Time.time;
            PlayOneShot(startle);
        }

        void PlayOneShot(AnimClip clip)
        {
            if (clip == null || !clip.HasFrames) return;
            oneShot = clip;
            oneShotClock = 0f;
        }

        void Update()
        {
            if (body == null || controller == null) return;
            float dt = Time.deltaTime;
            Vector2 move = controller.MoveInput;
            bool hasInput = move.sqrMagnitude > 0.01f;

            UpdateFacing(move, dt);

            if (oneShot != null)
            {
                oneShotClock += dt;
                if (oneShotClock >= oneShot.Duration) oneShot = null;
            }

            Sprite frame;
            bool flip = facing < 0;
            AnimClip clip = null;

            if (turning)
            {
                // the turn clip goes right -> left; play it backwards when turning to the right
                frame = turn.FrameAt(turnClock, turnTarget > 0);
                flip = false;
            }
            else if (oneShot != null)
            {
                frame = oneShot.FrameAt(oneShotClock);
            }
            else
            {
                clip = ChooseClip(move, hasInput);
                if (clip != lastClip) { lastClip = clip; loopClock = 0f; }
                loopClock += dt;
                frame = clip != null ? clip.FrameAt(loopClock) : null;
            }

            if (frame != null) body.sprite = frame;
            body.flipX = flip;

            float targetTilt = hasInput && clip == swimHorizontal ? Mathf.Clamp(move.y, -1f, 1f) * maxTiltDegrees * facing : 0f;
            tilt = Mathf.Lerp(tilt, targetTilt, 1f - Mathf.Exp(-tiltSmoothing * dt));
            body.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

            strokeSoundTimer -= dt;
            if (hasInput && controller.Velocity.magnitude > 1.2f && strokeSoundTimer <= 0f)
            {
                AudioManager.Play(Sfx.Swim, 0.35f, 0.08f);
                strokeSoundTimer = 0.55f;
            }
        }

        void UpdateFacing(Vector2 move, float dt)
        {
            bool steering = Mathf.Abs(move.x) > 0.1f;
            int desired = steering ? (move.x > 0f ? 1 : -1) : facing;

            if (!turning && desired != facing)
            {
                if (turn != null && turn.HasFrames)
                {
                    turning = true;
                    turnTarget = desired;
                    turnClock = 0f;
                }
                else
                {
                    facing = desired;
                }
            }
            else if (turning && steering && desired != turnTarget)
            {
                turnTarget = desired;
                turnClock = 0f;
            }

            if (!turning) return;
            turnClock += dt;
            if (turnClock >= turn.Duration)
            {
                turning = false;
                facing = turnTarget;
            }
        }

        AnimClip ChooseClip(Vector2 move, bool hasInput)
        {
            if (hasInput)
            {
                bool vertical = Mathf.Abs(move.y) > Mathf.Abs(move.x) * 1.15f;
                if (vertical)
                {
                    var c = move.y > 0f ? swimUp : swimDown;
                    if (c != null && c.HasFrames) return c;
                }
                return Fallback(swimHorizontal, idle);
            }

            if (GameHud.Instance != null && GameHud.Instance.IsInscriptionOpen && inspect != null && inspect.HasFrames) return inspect;
            return Fallback(idle, swimHorizontal);
        }

        static AnimClip Fallback(AnimClip preferred, AnimClip other)
        {
            if (preferred != null && preferred.HasFrames) return preferred;
            return other;
        }
    }
}
