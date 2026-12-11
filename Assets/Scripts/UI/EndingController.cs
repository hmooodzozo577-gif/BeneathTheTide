using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>
    /// The ending sequence. "Restore" brings the city's lights up; "Seal" lets them fade out. Both end on the same
    /// quiet note: the origin of the Resonance stays unexplained. Text comes from the localization table
    /// ("ending.restore.1" ... "ending.seal.4").
    /// </summary>
    public class EndingController : MonoBehaviour
    {
        const float LineSeconds = 5.2f;
        const float LineFade = 0.9f;
        const int LineCount = 4;

        public SpriteRenderer darkCity;
        public SpriteRenderer litCity;
        public SpriteRenderer glowBeam;
        public Camera sceneCamera;

        LocText lineText;
        CanvasGroup lineGroup;
        CanvasGroup endGroup;
        bool finished;
        EndingType ending;

        void Start()
        {
            Time.timeScale = 1f;
            var game = GameManager.Instance;
            ending = game.PendingEnding;
            if (ending == EndingType.None) ending = (EndingType)game.Save.endingReached;
            if (ending == EndingType.None) ending = EndingType.Restore;

            if (sceneCamera != null)
            {
                sceneCamera.orthographic = true;
                sceneCamera.orthographicSize = GameConstants.ReferenceHeight / (2f * GameConstants.PixelsPerUnit);
            }

            BuildUi();
            var lib = AudioLibrary.Instance;
            if (lib != null)
            {
                AudioManager.Instance.PlayAmbience(lib.ambience);
                AudioManager.Instance.PlayMusic(ending == EndingType.Restore ? lib.musicEndingRestore : lib.musicEndingSeal);
            }
            StartCoroutine(Sequence());
        }

        string Prefix => ending == EndingType.Restore ? "ending.restore" : "ending.seal";

        void BuildUi()
        {
            var canvas = UiKit.CreateCanvas("EndingCanvas", 10, transform);

            // the story lines sit on a dark strip over the ground band of the skyline, so they never fight with the lit windows
            var strip = UiKit.CreateImage(canvas.transform, "TextStrip", new Color(0f, 0.02f, 0.04f, 0.72f));
            UiKit.Place(strip.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 150f));
            strip.raycastTarget = false;

            var line = UiKit.CreateDynamicText(canvas.transform, "Line", 32, TextAnchor.MiddleCenter, UiKit.TextColor);
            UiKit.Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(1000f, 130f));
            UiKit.AddOutline(line);
            lineText = line.GetComponent<LocText>();
            lineGroup = line.gameObject.AddComponent<CanvasGroup>();
            lineGroup.alpha = 0f;

            var endRoot = UiKit.CreateRect(canvas.transform, "End");
            UiKit.Stretch(endRoot);
            endGroup = endRoot.gameObject.AddComponent<CanvasGroup>();
            endGroup.alpha = 0f;

            // dim the glowing city behind the closing title so it stays readable
            var shade = UiKit.CreateImage(endRoot, "Shade", new Color(0f, 0.02f, 0.04f, 0.72f));
            UiKit.Stretch(shade.rectTransform);
            shade.raycastTarget = false;

            var title = UiKit.CreateText(endRoot, "Title", GameConstants.GameTitle, 64, TextAnchor.MiddleCenter, UiKit.TextColor);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(1200f, 90f));
            UiKit.AddOutline(title);
            var arabic = UiKit.CreateText(endRoot, "TitleArabic", GameConstants.GameTitleArabic, 54, TextAnchor.MiddleCenter, UiKit.Accent, true);
            UiKit.Place(arabic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1200f, 80f));
            UiKit.AddOutline(arabic);

            var which = UiKit.CreateLocText(endRoot, "Which", Prefix + ".title", 26, TextAnchor.MiddleCenter, UiKit.DimText);
            UiKit.Place(which.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1200f, 40f));
            var press = UiKit.CreateLocText(endRoot, "Press", "ending.press", 22, TextAnchor.MiddleCenter, UiKit.DimText);
            UiKit.Place(press.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1200f, 40f));
        }

        IEnumerator Sequence()
        {
            bool restore = ending == EndingType.Restore;
            SetCity(restore ? 0f : 1f);
            yield return new WaitForSeconds(1.5f);

            for (int i = 0; i < LineCount; i++)
            {
                lineText.SetKey(Prefix + "." + (i + 1));
                float start = (float)i / LineCount;
                float end = (float)(i + 1) / LineCount;

                float t = 0f;
                while (t < LineSeconds)
                {
                    t += Time.deltaTime;
                    lineGroup.alpha = Mathf.Min(Mathf.Clamp01(t / LineFade), Mathf.Clamp01((LineSeconds - t) / LineFade));
                    float progress = Mathf.Lerp(start, end, Mathf.Clamp01(t / LineSeconds));
                    SetCity(restore ? progress : 1f - progress);
                    yield return null;
                }
            }

            lineGroup.alpha = 0f;
            SetCity(restore ? 1f : 0f);
            yield return new WaitForSeconds(0.6f);

            float f = 0f;
            while (f < 1f)
            {
                f += Time.deltaTime / 1.5f;
                endGroup.alpha = Mathf.Clamp01(f);
                yield return null;
            }
            finished = true;
        }

        void SetCity(float lit)
        {
            if (litCity != null)
            {
                var c = litCity.color;
                c.a = Mathf.Clamp01(lit);
                litCity.color = c;
            }
            if (glowBeam != null)
            {
                var c = glowBeam.color;
                c.a = Mathf.Clamp01(lit) * 0.6f;
                glowBeam.color = c;
            }
        }

        void Update()
        {
            if (GameInput.InteractPressed || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return))
            {
                if (finished) GameManager.Instance.ReturnToMenu();
            }
        }
    }
}
