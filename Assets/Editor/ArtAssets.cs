using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeneathTheTide.EditorTools
{
    /// <summary>Creates the two Resources assets that carry package art to runtime code: the effect library and the UI skin.</summary>
    public static class ArtAssets
    {
        public static void BuildAll()
        {
            Directory.CreateDirectory(Path.GetFullPath("Assets/Resources"));
            BuildVfxLibrary();
            BuildUiSkin();
            AssetDatabase.SaveAssets();
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static void AddEffect(List<VfxEntry> list, string id, string file, string prefix, float fps, bool loop, int order = 22)
        {
            var frames = ArtDb.Frames("VFX/" + file + ".png", prefix);
            if (frames.Length == 0) return;
            list.Add(new VfxEntry { id = id, frames = frames, fps = fps, loop = loop, sortingOrder = order });
        }

        static void BuildVfxLibrary()
        {
            var library = LoadOrCreate<VfxLibrary>("Assets/Resources/VfxLibrary.asset");
            var entries = new List<VfxEntry>();
            if (ArtDb.Available)
            {
                // frame rates and loop flags are the ones in the package sidecars
                AddEffect(entries, "activation_pulse", "activation_pulse", "activation_pulse_", 14f, false);
                AddEffect(entries, "dust_puff", "dust_puff", "dust_puff_", 12f, false);
                AddEffect(entries, "debris_chips", "debris_chips", "debris_chips_", 12f, false);
                AddEffect(entries, "pressure_warning", "pressure_warning", "pressure_warning_", 10f, true);
                AddEffect(entries, "rotation_arc", "rotation_arc", "rotation_arc_", 14f, false);
                AddEffect(entries, "crack_flicker", "crack_flicker", "crack_flicker_", 8f, true);
                AddEffect(entries, "shake_lines", "shake_lines", "shake_lines_", 16f, true);
                AddEffect(entries, "bubble_pop", "bubble_pop", "bubble_pop_", 14f, false);
            }
            library.entries = entries.ToArray();
            EditorUtility.SetDirty(library);
        }

        static void BuildUiSkin()
        {
            var skin = LoadOrCreate<UiSkin>("Assets/Resources/UiSkin.asset");
            if (ArtDb.Available)
            {
                skin.logoEnglish = ArtDb.Slice("UI/title_logo.png", "title_logo_en");
                skin.panelDark = ArtDb.Single("UI/Panels/panel_dark_9s.png");
                skin.panelInscription = ArtDb.Single("UI/Panels/panel_inscription_9s.png");
                skin.panelAlert = ArtDb.Single("UI/Panels/panel_alert_9s.png");
                skin.buttonNormal = ArtDb.Single("UI/Buttons/button_normal_9s.png");
                skin.buttonHover = ArtDb.Single("UI/Buttons/button_hover_9s.png");
                skin.buttonSelected = ArtDb.Single("UI/Buttons/button_selected_9s.png");
                skin.buttonPressed = ArtDb.Single("UI/Buttons/button_pressed_9s.png");
                skin.buttonDisabled = ArtDb.Single("UI/Buttons/button_disabled_9s.png");
                skin.stageDivider = ArtDb.Single("UI/Controls/stage_divider.png");
            }
            EditorUtility.SetDirty(skin);
        }
    }
}
