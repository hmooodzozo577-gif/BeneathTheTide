using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// The interface art from the package (9-slice panels and buttons, title lockup), filled by the editor builder and
    /// loaded from Resources/UiSkin. When it is missing the UI falls back to flat colours, so nothing depends on it.
    /// </summary>
    public class UiSkin : ScriptableObject
    {
        [Header("Title")]
        public Sprite logoEnglish;

        [Header("Panels (9-slice)")]
        public Sprite panelDark;
        public Sprite panelInscription;
        public Sprite panelAlert;

        [Header("Buttons (9-slice)")]
        public Sprite buttonNormal;
        public Sprite buttonHover;
        public Sprite buttonSelected;
        public Sprite buttonPressed;
        public Sprite buttonDisabled;

        [Header("Misc")]
        public Sprite stageDivider;

        /// <summary>Canvas pixels per art pixel for sliced UI sprites (about 4 screen pixels at 1080p with the 1280x720 scaler).</summary>
        public const float SlicedPixelScale = 2.34f;

        static UiSkin instance;
        static bool searched;

        public static UiSkin Instance
        {
            get
            {
                if (!searched)
                {
                    instance = Resources.Load<UiSkin>("UiSkin");
                    searched = true;
                }
                return instance;
            }
        }

        public bool HasButtons => buttonNormal != null;
    }
}
