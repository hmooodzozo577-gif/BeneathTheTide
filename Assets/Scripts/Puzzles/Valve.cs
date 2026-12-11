using System.Collections;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>A wheel valve controlling one channel. Its open / closed state is saved with the game.</summary>
    public class Valve : Interactable, IActivatable
    {
        const float TurnSeconds = 0.35f;

        public string valveId;
        /// <summary>Localization key of the valve's name, e.g. "valve.s2_v1".</summary>
        public string labelKey = "valve.s2_v1";
        public FlowNetwork network;
        public SpriteRenderer wheel;
        public Sprite closedSprite;
        public Sprite openSprite;
        public MechanismVisual visual;
        public bool startsPowered = true;
        [Tooltip("Final art: frames of the wheel turning, played when the valve is opened (reversed when closed).")]
        public Sprite[] turnFrames;
        public float turnFps = 16f;

        bool open;
        bool powered;
        Coroutine turning;

        public bool IsOpen => open;
        public bool Powered => powered;
        string FlagId => "valve_" + valveId;
        bool UsesArt => visual != null && visual.useSpriteStates;

        public override string Prompt => Loc.T(open ? "prompt.close_valve" : "prompt.open_valve", Loc.T(labelKey));

        void Awake()
        {
            powered = startsPowered;
        }

        void Start()
        {
            open = GameManager.Instance.Save.HasFlag(FlagId);
            Refresh();
            if (network != null) network.MarkDirty();
        }

        public void Activate(bool instant)
        {
            powered = true;
            Refresh();
            if (!instant)
            {
                AudioManager.Play(Sfx.Activate, 0.7f);
                Vfx.Play("activation_pulse", transform.position, 1f);
            }
        }

        public override void Interact(PlayerInteractor who)
        {
            if (!powered)
            {
                AudioManager.Play(Sfx.Wrong, 0.6f);
                Toast("valve.dead", 3.5f);
                return;
            }
            SetOpen(!open, true);
        }

        public void SetOpen(bool value, bool playEffects)
        {
            open = value;
            var game = GameManager.Instance;
            game.Save.SetFlag(FlagId, open);
            game.SaveNow();
            if (network != null) network.MarkDirty();

            if (!playEffects)
            {
                Refresh();
                return;
            }

            AudioManager.Play(open ? Sfx.ValveOpen : Sfx.ValveClose);
            if (open) Vfx.Play("activation_pulse", transform.position, 1f);
            if (turning != null) StopCoroutine(turning);
            turning = StartCoroutine(Spin());
        }

        void Refresh()
        {
            if (!UsesArt && wheel != null) wheel.sprite = open ? openSprite : closedSprite;
            if (visual == null) return;

            MechanismState s;
            if (!powered) s = UsesArt ? MechanismState.Blocked : MechanismState.Inactive;
            else s = open ? MechanismState.Active : MechanismState.Inactive;
            visual.SetState(s);
        }

        IEnumerator Spin()
        {
            if (UsesArt && wheel != null && turnFrames != null && turnFrames.Length > 0)
            {
                float frameTime = 1f / Mathf.Max(1f, turnFps);
                for (int i = 0; i < turnFrames.Length; i++)
                {
                    int index = open ? i : turnFrames.Length - 1 - i;
                    wheel.sprite = turnFrames[index];
                    yield return new WaitForSeconds(frameTime);
                }
                Refresh();
                turning = null;
                yield break;
            }

            Refresh();
            float t = 0f;
            float start = wheel != null ? wheel.transform.localEulerAngles.z : 0f;
            float direction = open ? -1f : 1f;
            while (t < TurnSeconds)
            {
                t += Time.deltaTime;
                if (wheel != null) wheel.transform.localRotation = Quaternion.Euler(0f, 0f, start + direction * 90f * Mathf.Clamp01(t / TurnSeconds));
                yield return null;
            }
            if (wheel != null) wheel.transform.localRotation = Quaternion.identity;
            turning = null;
        }
    }
}
