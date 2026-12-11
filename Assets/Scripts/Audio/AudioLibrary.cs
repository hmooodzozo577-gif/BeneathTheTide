using UnityEngine;

namespace BeneathTheTide
{
    public enum Sfx
    {
        Swim,
        Interact,
        RingTurn,
        MechMove,
        Activate,
        Solve,
        Wrong,
        GateOpen,
        Checkpoint,
        UiClick,
        StageComplete,
        Discovery,
        ValveOpen,
        ValveClose,
        Bubble
    }

    /// <summary>
    /// Every clip the game uses, in one asset (Resources/AudioLibrary). The editor builder fills it with the
    /// generated placeholder audio; assign final clips here to replace them without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Beneath the Tide/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Loops")]
        public AudioClip ambience;
        public AudioClip rumble;
        public AudioClip musicMenu;
        public AudioClip[] musicStage = new AudioClip[3];
        public AudioClip musicEndingRestore;
        public AudioClip musicEndingSeal;

        [Header("One shots")]
        public AudioClip swim;
        public AudioClip interact;
        public AudioClip ringTurn;
        public AudioClip mechMove;
        public AudioClip activate;
        public AudioClip solve;
        public AudioClip wrong;
        public AudioClip gateOpen;
        public AudioClip checkpoint;
        public AudioClip uiClick;
        public AudioClip stageComplete;
        public AudioClip discovery;
        public AudioClip valveOpen;
        public AudioClip valveClose;
        public AudioClip bubble;

        static AudioLibrary instance;

        public static AudioLibrary Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<AudioLibrary>("AudioLibrary");
                return instance;
            }
        }

        public AudioClip Get(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Swim: return swim;
                case Sfx.Interact: return interact;
                case Sfx.RingTurn: return ringTurn;
                case Sfx.MechMove: return mechMove;
                case Sfx.Activate: return activate;
                case Sfx.Solve: return solve;
                case Sfx.Wrong: return wrong;
                case Sfx.GateOpen: return gateOpen;
                case Sfx.Checkpoint: return checkpoint;
                case Sfx.UiClick: return uiClick;
                case Sfx.StageComplete: return stageComplete;
                case Sfx.Discovery: return discovery;
                case Sfx.ValveOpen: return valveOpen;
                case Sfx.ValveClose: return valveClose;
                case Sfx.Bubble: return bubble;
                default: return null;
            }
        }
    }
}
