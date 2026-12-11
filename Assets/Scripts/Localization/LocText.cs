using UnityEngine;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>
    /// Keeps a uGUI Text in sync with the current language. Arabic content is shaped, ordered right-to-left, wrapped to
    /// the text's width, drawn with an Arabic-capable font and right-aligned. English content is left untouched.
    /// The language is detected from the content, so a bilingual line (e.g. a title) can mix both.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class LocText : MonoBehaviour
    {
        const float WrapMargin = 0.96f;

        Text text;
        TextAnchor baseAnchor;
        string key;
        object[] args;
        string literal;
        bool dirty = true;
        float lastWidth = -1f;

        public static LocText Attach(Text target, string key, params object[] args)
        {
            var loc = target.GetComponent<LocText>() ?? target.gameObject.AddComponent<LocText>();
            loc.SetKey(key, args);
            return loc;
        }

        public static LocText AttachLiteral(Text target, string content)
        {
            var loc = target.GetComponent<LocText>() ?? target.gameObject.AddComponent<LocText>();
            loc.SetLiteral(content);
            return loc;
        }

        void Awake()
        {
            text = GetComponent<Text>();
            baseAnchor = text.alignment;
        }

        void OnEnable()
        {
            Loc.Changed += MarkDirty;
            dirty = true;
        }

        void OnDisable()
        {
            Loc.Changed -= MarkDirty;
        }

        void MarkDirty() => dirty = true;

        public void SetKey(string newKey, params object[] newArgs)
        {
            key = newKey;
            args = newArgs;
            literal = null;
            dirty = true;
        }

        /// <summary>Shows already-composed text (it is still shaped and wrapped when it contains Arabic).</summary>
        public void SetLiteral(string content)
        {
            if (key == null && literal == content) return;
            key = null;
            literal = content ?? "";
            dirty = true;
        }

        void LateUpdate()
        {
            if (text == null) return;
            if (dirty || Mathf.Abs(text.rectTransform.rect.width - lastWidth) > 0.5f) Refresh();
        }

        public void Refresh()
        {
            if (text == null) { text = GetComponent<Text>(); baseAnchor = text.alignment; }
            dirty = false;

            string logical = key != null ? Loc.T(key, args) : literal ?? "";
            float width = text.rectTransform.rect.width;
            lastWidth = width;

            if (RtlText.ContainsArabic(logical))
            {
                var font = UiKit.Arabic;
                text.font = font;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.alignment = Mirror(baseAnchor);
                text.text = RtlText.Layout(logical, font, text.fontSize, width > 1f ? width * WrapMargin : 0f);
            }
            else
            {
                text.font = UiKit.Latin;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.alignment = baseAnchor;
                text.text = logical;
            }
        }

        static TextAnchor Mirror(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }
    }
}
