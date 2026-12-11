using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>Panels shared by the main menu and the pause menu. All labels are localization keys.</summary>
    public static class UiPanels
    {
        public static RectTransform CreateColumn(Transform parent, string columnName, float width, float spacing = 14f)
        {
            var rt = UiKit.CreateRect(parent, columnName);
            UiKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 600f));
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleCenter;
            v.spacing = spacing;
            v.childControlWidth = false;
            v.childControlHeight = false;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Volume sliders, language switch and Back. Returns the first selectable for keyboard focus.</summary>
        public static Selectable BuildSettings(Transform parent, UnityAction onBack)
        {
            var column = CreateColumn(parent, "SettingsColumn", 560f, 16f);
            var title = UiKit.CreateLocText(column, "Title", "settings.title", 40, TextAnchor.MiddleCenter, UiKit.Accent);
            title.rectTransform.sizeDelta = new Vector2(500f, 60f);

            var first = AddVolumeRow(column, "settings.master", GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            AddVolumeRow(column, "settings.music", GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            AddVolumeRow(column, "settings.sfx", GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);

            UiKit.CreateButton(column, "settings.language", Loc.Toggle, 420f, 50f);
            UiKit.CreateButton(column, "settings.fullscreen", () => GameSettings.Fullscreen = !GameSettings.Fullscreen, 420f, 50f);
            UiKit.CreateButton(column, "menu.back", onBack, 260f, 50f);
            return first;
        }

        static Slider AddVolumeRow(Transform column, string labelKey, float value, UnityAction<float> onChange)
        {
            var text = UiKit.CreateLocText(column, "Label_" + labelKey, labelKey, 24, TextAnchor.MiddleLeft, UiKit.TextColor);
            text.rectTransform.sizeDelta = new Vector2(420f, 34f);
            return UiKit.CreateSlider(column, value, onChange, 420f);
        }

        public static Selectable BuildControls(Transform parent, UnityAction onBack)
        {
            var column = CreateColumn(parent, "ControlsColumn", 940f, 18f);
            var title = UiKit.CreateLocText(column, "Title", "controls.title", 40, TextAnchor.MiddleCenter, UiKit.Accent);
            title.rectTransform.sizeDelta = new Vector2(800f, 60f);

            var body = UiKit.CreateLocText(column, "Body", "controls.body", 24, TextAnchor.UpperLeft, UiKit.TextColor);
            body.rectTransform.sizeDelta = new Vector2(860f, 160f);
            body.lineSpacing = 1.35f;

            var tip = UiKit.CreateLocText(column, "Tip", "controls.tip", 20, TextAnchor.MiddleCenter, UiKit.DimText);
            tip.rectTransform.sizeDelta = new Vector2(860f, 60f);

            return UiKit.CreateButton(column, "menu.back", onBack, 260f, 50f);
        }
    }
}
