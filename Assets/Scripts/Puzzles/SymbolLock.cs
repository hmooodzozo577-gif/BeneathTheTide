using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Data-driven symbol-alignment puzzle: a set of <see cref="SymbolRing"/>s, the symbols they must show and the
    /// targets that wake up when the seal accepts them. Wrong guesses never punish; they only give feedback and,
    /// after a few attempts, a nudge toward the clues. Message fields are localization keys.
    /// </summary>
    public class SymbolLock : Interactable
    {
        public string persistentId;
        public SymbolRing[] rings;
        public SymbolId[] solution;
        public MonoBehaviour[] targets;
        public MechanismVisual visual;
        public string sealPromptKey = "prompt.touch_seal";
        public string solvedKey = "lock.solved.s1";
        public string failKey = "lock.fail";
        public string hintKey = "lock.hint.s1";
        public int attemptsBeforeHint = 3;

        bool solved;
        int failures;

        public bool IsSolved => solved;
        public override string Prompt => solved ? "" : Loc.T(sealPromptKey);

        void Start()
        {
            if (GameManager.Instance.Save.HasFlag(persistentId)) Solve(true);
        }

        public bool MatchesSolution()
        {
            if (rings == null || solution == null || rings.Length != solution.Length) return false;
            for (int i = 0; i < rings.Length; i++)
            {
                if (rings[i].Current != solution[i]) return false;
            }
            return true;
        }

        public override void Interact(PlayerInteractor who)
        {
            if (solved) return;
            if (MatchesSolution())
            {
                Solve(false);
                return;
            }

            failures++;
            AudioManager.Play(Sfx.Wrong, 0.8f);
            foreach (var ring in rings) ring.Reject();
            string message = Loc.T(failKey);
            if (failures >= attemptsBeforeHint) message += "\n" + Loc.T(hintKey);
            if (GameHud.Instance != null) GameHud.Instance.ShowToast(message, 4.5f);
        }

        void Solve(bool instant)
        {
            solved = true;
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i].SetSymbol(solution[i]);
                rings[i].Lock();
            }
            if (visual != null) visual.SetState(MechanismState.Solved);

            if (!instant)
            {
                var game = GameManager.Instance;
                game.Save.SetFlag(persistentId, true);
                game.SaveNow();
                AudioManager.Play(Sfx.Solve);
                Vfx.Play("activation_pulse", transform.position, 1.6f);
                Toast(solvedKey, 4f);
            }
            ActivatableUtil.ActivateAll(targets, instant);
        }
    }
}
