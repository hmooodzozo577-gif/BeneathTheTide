using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>Small helpers that build the minimal, atmospheric UGUI used across menus and the HUD.</summary>
    public static class UiKit
    {
        public static readonly Color PanelColor = new Color(0.02f, 0.07f, 0.11f, 0.88f);
        public static readonly Color Accent = new Color(0.25f, 0.9f, 0.82f, 1f);
        public static readonly Color TextColor = new Color(0.84f, 0.96f, 0.96f, 1f);
        public static readonly Color DimText = new Color(0.55f, 0.72f, 0.74f, 1f);
        public static readonly Color ButtonColor = new Color(0.05f, 0.15f, 0.21f, 0.92f);

        static Font latinFont;
        static Font arabicFont;

        public static Font Latin
        {
            get
            {
                if (latinFont == null) latinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return latinFont;
            }
        }

        /// <summary>An OS font with Arabic presentation forms (Windows ships Segoe UI / Arial / Tahoma).</summary>
        public static Font Arabic
        {
            get
            {
                if (arabicFont == null)
                {
                    arabicFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Tahoma" }, 32);
                    if (arabicFont == null) arabicFont = Latin;
                }
                return arabicFont;
            }
        }

        public static Canvas CreateCanvas(string canvasName, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(canvasName);
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateRect(Transform parent, string rectName)
        {
            var go = new GameObject(rectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        /// <summary>Shows a 9-slice sprite at the art's pixel size (the sprite's border is set by the importer).</summary>
        public static void ApplySliced(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = UiSkin.SlicedPixelScale;
        }

        public static Image CreateImage(Transform parent, string imageName, Color color)
        {
            var rt = CreateRect(parent, imageName);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(Transform parent, string textName, string content, int size, TextAnchor anchor, Color color, bool arabic = false)
        {
            var rt = CreateRect(parent, textName);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = arabic ? Arabic : Latin;
            t.text = arabic ? ArabicShaper.Shape(content) : content;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Text bound to a localization key; it re-renders itself when the language changes.</summary>
        public static Text CreateLocText(Transform parent, string textName, string key, int size, TextAnchor anchor, Color color, params object[] args)
        {
            var t = CreateText(parent, textName, "", size, anchor, color);
            LocText.Attach(t, key, args);
            return t;
        }

        /// <summary>Text for already-composed strings that may contain Arabic (prompts, toasts, inscription pages).</summary>
        public static Text CreateDynamicText(Transform parent, string textName, int size, TextAnchor anchor, Color color)
        {
            var t = CreateText(parent, textName, "", size, anchor, color);
            LocText.AttachLiteral(t, "");
            return t;
        }

        public static void AddOutline(Text t, float alpha = 0.85f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0.03f, 0.06f, alpha);
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        /// <summary>Button whose label is a localization key.</summary>
        public static Button CreateButton(Transform parent, string labelKey, UnityAction onClick, float width = 360f, float height = 54f)
        {
            var img = CreateImage(parent, "Button_" + labelKey, ButtonColor);
            img.rectTransform.sizeDelta = new Vector2(width, height);
            var layout = img.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = height;

            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            var skin = UiSkin.Instance;
            if (skin != null && skin.HasButtons)
            {
                // package button art: one drawn sprite per state, never tinted
                ApplySliced(img, skin.buttonNormal);
                img.color = Color.white;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = skin.buttonHover,
                    selectedSprite = skin.buttonSelected != null ? skin.buttonSelected : skin.buttonHover,
                    pressedSprite = skin.buttonPressed,
                    disabledSprite = skin.buttonDisabled
                };
            }
            else
            {
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.55f, 1f, 0.95f, 1f);
                colors.selectedColor = new Color(0.55f, 1f, 0.95f, 1f);
                colors.pressedColor = new Color(0.3f, 0.7f, 0.65f, 1f);
                colors.fadeDuration = 0.08f;
                button.colors = colors;
            }

            var text = CreateLocText(img.transform, "Label", labelKey, 24, TextAnchor.MiddleCenter, TextColor);
            Stretch(text.rectTransform);

            button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        public static Slider CreateSlider(Transform parent, float value, UnityAction<float> onChange, float width = 320f)
        {
            var root = CreateRect(parent, "Slider");
            root.sizeDelta = new Vector2(width, 26f);
            var layout = root.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = 26f;

            var bg = CreateImage(root, "Background", new Color(0.05f, 0.15f, 0.21f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.3f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.7f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = CreateRect(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(6f, 0f);
            fillArea.offsetMax = new Vector2(-6f, 0f);
            var fill = CreateImage(fillArea, "Fill", Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            var handleArea = CreateRect(root, "Handle Slide Area");
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            var handle = CreateImage(handleArea, "Handle", TextColor);
            handle.rectTransform.anchorMin = Vector2.zero;
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(16f, 0f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = value;
            var colors = slider.colors;
            colors.selectedColor = new Color(0.6f, 1f, 0.95f, 1f);
            colors.highlightedColor = colors.selectedColor;
            slider.colors = colors;
            if (onChange != null) slider.onValueChanged.AddListener(onChange);
            return slider;
        }

        /// <summary>UGUI needs an EventSystem for keyboard / gamepad menu navigation.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        public static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }
}
