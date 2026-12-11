using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Single place that reads input (Unity Input Manager: keyboard + gamepad).
    /// Tests can drive the player through <see cref="OverrideMove"/> without touching hardware.
    /// </summary>
    public static class GameInput
    {
        public static Vector2? OverrideMove;

        public static Vector2 Move
        {
            get
            {
                if (OverrideMove.HasValue) return OverrideMove.Value;
                var v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        // E and Enter both interact (Enter and keypad Enter for players who rest a hand on the right side of the keyboard)
        public static bool InteractPressed => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)
                                              || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0);
        public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
        public static bool RestartPressed => Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton3);
    }
}
