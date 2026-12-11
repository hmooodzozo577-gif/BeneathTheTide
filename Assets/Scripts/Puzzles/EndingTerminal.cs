using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// The final decision. Restoring needs the three conduits in balance (the system running); sealing needs every
    /// conduit valve closed (the source isolated). Both use the rules learned earlier, neither is a free button.
    /// </summary>
    public class EndingTerminal : Interactable
    {
        public EndingType ending = EndingType.Restore;
        public BalanceGroup balance;
        public Valve[] conduitValves;
        public MechanismVisual visual;

        public override string Prompt => Loc.T(ending == EndingType.Restore ? "prompt.restore" : "prompt.seal");

        public bool ConditionMet()
        {
            if (ending == EndingType.Restore) return balance != null && balance.IsBalanced;
            if (conduitValves == null) return false;
            foreach (var v in conduitValves)
            {
                if (v.IsOpen) return false;
            }
            return true;
        }

        public override void Interact(PlayerInteractor who)
        {
            if (!ConditionMet())
            {
                AudioManager.Play(Sfx.Wrong, 0.8f);
                Toast(ending == EndingType.Restore ? "ending.restore_blocked" : "ending.seal_blocked", 5f);
                if (visual != null) visual.SetState(MechanismState.Unstable);
                return;
            }

            if (visual != null) visual.SetState(MechanismState.Solved);
            AudioManager.Play(Sfx.Activate);
            GameManager.Instance.TriggerEnding(ending);
        }
    }
}
