using UnityEngine;
using UnityEngine.UI;

namespace BeneathTheTide
{
    /// <summary>
    /// Minimal in-game HUD: interaction prompt, short toasts, inscription panel, stage title / completion cards
    /// and a fading controls hint. There is deliberately no oxygen bar or other gauge.
    /// All text arrives already localized (callers use Loc.T) and is laid out for Arabic when needed by LocText.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        const float CardFadeIn = 0.8f;
        const float CardHold = 2.6f;
        const float CardFadeOut = 1.4f;
        const float ControlsHintSeconds = 12f;

        public static GameHud Instance { get; private set; }

        public Sprite vignetteSprite;

        Text promptText;
        LocText promptLoc;
        Text toastText;
        LocText toastLoc;
        float toastTimer;
        float toastDuration;

        GameObject inscriptionPanel;
        LocText inscriptionTitle;
        LocText inscriptionBody;
        LocText inscriptionFooter;

        CanvasGroup cardGroup;
        LocText cardTitle;
        LocText cardOther;
        LocText cardSubtitle;
        float cardTimer = -1f;

        CanvasGroup completeGroup;
        LocText completeTitle;
        LocText completeOther;
        float completeTimer = -1f;

        Text controlsHint;
        float hintTimer;

        public bool IsInscriptionOpen => inscriptionPanel != null && inscriptionPanel.activeSelf;

        void Awake()
        {
            Instance = this;
            Build();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            var canvas = UiKit.CreateCanvas("HudCanvas", 10, transform);

            if (vignetteSprite != null)
            {
                var vig = UiKit.CreateImage(canvas.transform, "Vignette", new Color(1f, 1f, 1f, 0.9f));
                vig.sprite = vignetteSprite;
                UiKit.Stretch(vig.rectTransform);
                vig.raycastTarget = false;
            }

            promptText = UiKit.CreateDynamicText(canvas.transform, "Prompt", 26, TextAnchor.MiddleCenter, UiKit.TextColor);
            UiKit.Place(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(900f, 44f));
            UiKit.AddOutline(promptText);
            promptLoc = promptText.GetComponent<LocText>();

            toastText = UiKit.CreateDynamicText(canvas.transform, "Toast", 24, TextAnchor.MiddleCenter, UiKit.Accent);
            UiKit.Place(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1000f, 90f));
            UiKit.AddOutline(toastText);
            toastLoc = toastText.GetComponent<LocText>();

            BuildInscriptionPanel(canvas.transform);
            BuildCards(canvas.transform);

            controlsHint = UiKit.CreateLocText(canvas.transform, "ControlsHint", "hud.hint", 18, TextAnchor.LowerLeft, UiKit.DimText);
            // full-width strip so the hint sits bottom-left in English and bottom-right in Arabic
            UiKit.Place(controlsHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-48f, 30f));
            UiKit.AddOutline(controlsHint);
            hintTimer = ControlsHintSeconds;
        }

        void BuildInscriptionPanel(Transform parent)
        {
            var panel = UiKit.CreateImage(parent, "InscriptionPanel", UiKit.PanelColor);
            var skin = UiSkin.Instance;
            bool skinned = skin != null && skin.panelInscription != null;
            if (skinned)
            {
                UiKit.ApplySliced(panel, skin.panelInscription);
                panel.color = Color.white;
            }
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(940f, 210f));
            inscriptionPanel = panel.gameObject;

            if (!skinned)
            {
                var edge = UiKit.CreateImage(panel.transform, "Edge", UiKit.Accent);
                UiKit.Place(edge.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f));
            }

            var title = UiKit.CreateDynamicText(panel.transform, "Title", 24, TextAnchor.UpperLeft, UiKit.Accent);
            UiKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-48f, 34f));
            inscriptionTitle = title.GetComponent<LocText>();

            var body = UiKit.CreateDynamicText(panel.transform, "Body", 22, TextAnchor.UpperLeft, UiKit.TextColor);
            UiKit.Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(-48f, 118f));
            inscriptionBody = body.GetComponent<LocText>();

            var footer = UiKit.CreateDynamicText(panel.transform, "Footer", 17, TextAnchor.LowerRight, UiKit.DimText);
            UiKit.Place(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-48f, 26f));
            inscriptionFooter = footer.GetComponent<LocText>();

            inscriptionPanel.SetActive(false);
        }

        void BuildCards(Transform parent)
        {
            cardGroup = CreateCard(parent, "StageCard", out cardTitle, out cardOther, out cardSubtitle, true);
            cardGroup.alpha = 0f;

            completeGroup = CreateCard(parent, "StageCompleteCard", out completeTitle, out completeOther, out var sub, false);
            sub.SetLiteral("");
            completeGroup.alpha = 0f;
        }

        CanvasGroup CreateCard(Transform parent, string cardName, out LocText title, out LocText other, out LocText subtitle, bool transparentBackdrop)
        {
            var root = UiKit.CreateImage(parent, cardName, transparentBackdrop ? new Color(0f, 0.02f, 0.05f, 0f) : new Color(0f, 0.02f, 0.05f, 0.7f));
            UiKit.Stretch(root.rectTransform);
            root.raycastTarget = false;
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var titleText = UiKit.CreateDynamicText(root.transform, "Title", 56, TextAnchor.MiddleCenter, UiKit.TextColor);
            UiKit.Place(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1100f, 80f));
            UiKit.AddOutline(titleText);
            title = titleText.GetComponent<LocText>();

            var otherText = UiKit.CreateDynamicText(root.transform, "OtherLanguage", 46, TextAnchor.MiddleCenter, UiKit.Accent);
            UiKit.Place(otherText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1100f, 70f));
            UiKit.AddOutline(otherText);
            other = otherText.GetComponent<LocText>();

            var subText = UiKit.CreateDynamicText(root.transform, "Subtitle", 24, TextAnchor.MiddleCenter, UiKit.DimText);
            UiKit.Place(subText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1100f, 40f));
            UiKit.AddOutline(subText);
            subtitle = subText.GetComponent<LocText>();
            return group;
        }

        // ---- public API ----------------------------------------------------------------------------------------

        static Language Other => Loc.IsArabic ? Language.English : Language.Arabic;

        /// <summary>Shows "[E]  text" for the nearest interactable; an empty string hides it.</summary>
        public void SetPrompt(string localizedPrompt)
        {
            if (promptLoc == null) return;
            promptLoc.SetLiteral(string.IsNullOrEmpty(localizedPrompt) ? "" : "[E / Enter]  " + localizedPrompt);
        }

        public void ShowToast(string localizedMessage, float seconds = 3.5f)
        {
            toastLoc.SetLiteral(localizedMessage);
            toastDuration = seconds;
            toastTimer = seconds;
        }

        public void ShowInscription(string title, string body, string footer)
        {
            inscriptionTitle.SetLiteral(title);
            inscriptionBody.SetLiteral(body);
            inscriptionFooter.SetLiteral(footer);
            inscriptionPanel.SetActive(true);
        }

        public void HideInscription()
        {
            if (inscriptionPanel != null) inscriptionPanel.SetActive(false);
        }

        /// <summary>Stage title in the current language, the same name in the other language below it, then the subtitle.</summary>
        public void ShowStageCard(int stage, string localizedSubtitle)
        {
            cardTitle.SetLiteral(Loc.T("stage." + stage + ".name"));
            cardOther.SetLiteral(Loc.Get("stage." + stage + ".name", Other));
            cardSubtitle.SetLiteral(localizedSubtitle);
            cardTimer = 0f;
        }

        public void ShowStageComplete(int stage)
        {
            completeTitle.SetLiteral(Loc.T("hud.stage_complete", stage));
            completeOther.SetLiteral(Loc.Get("stage." + stage + ".name", Loc.Current));
            completeTimer = 0f;
        }

        // ---- animation -----------------------------------------------------------------------------------------

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                float a = Mathf.Clamp01(Mathf.Min(toastTimer, toastDuration - toastTimer) * 3f);
                toastText.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, a);
                if (toastTimer <= 0f) toastLoc.SetLiteral("");
            }

            if (cardTimer >= 0f)
            {
                cardTimer += dt;
                cardGroup.alpha = CardAlpha(cardTimer);
                if (cardTimer > CardFadeIn + CardHold + CardFadeOut) { cardTimer = -1f; cardGroup.alpha = 0f; }
            }

            if (completeTimer >= 0f)
            {
                completeTimer += dt;
                completeGroup.alpha = Mathf.Clamp01(completeTimer / 0.8f);
            }

            if (hintTimer > 0f)
            {
                hintTimer -= dt;
                var c = UiKit.DimText;
                controlsHint.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(hintTimer / 2f));
            }
        }

        static float CardAlpha(float t)
        {
            if (t < CardFadeIn) return t / CardFadeIn;
            if (t < CardFadeIn + CardHold) return 1f;
            return 1f - (t - CardFadeIn - CardHold) / CardFadeOut;
        }
    }
}
