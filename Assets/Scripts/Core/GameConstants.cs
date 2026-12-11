namespace BeneathTheTide
{
    /// <summary>Project-wide constants. Scene names must match the scenes created by the editor builder.</summary>
    public static class GameConstants
    {
        public const string GameTitle = "Beneath the Tide";
        public const string GameTitleArabic = "مدينة تحت المد";

        public const float PixelsPerUnit = 16f;
        /// <summary>Vertical resolution (in art pixels) the pixel-perfect camera targets.</summary>
        public const int ReferenceHeight = 270;

        public const string SceneMenu = "MainMenu";
        public const string SceneEnding = "Ending";
        public const int StageCount = 3;

        public static string StageScene(int stage) => "Stage" + stage;
    }

    public enum EndingType
    {
        None = 0,
        Restore = 1,
        Seal = 2
    }

    public enum SymbolId
    {
        Wave = 0,
        Spiral = 1,
        Eye = 2,
        Anchor = 3,
        Star = 4
    }

    public enum MechanismState
    {
        Inactive,
        Active,
        Unstable,
        Solved,
        /// <summary>Something physical is in the way (e.g. a dead valve that has not been woken yet).</summary>
        Blocked
    }

    /// <summary>Anything a puzzle can switch on (gates, powered valves, sources, reveals).</summary>
    public interface IActivatable
    {
        void Activate(bool instant);
    }

    public static class ActivatableUtil
    {
        public static void ActivateAll(UnityEngine.MonoBehaviour[] targets, bool instant)
        {
            if (targets == null) return;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] is IActivatable a) a.Activate(instant);
            }
        }
    }
}
