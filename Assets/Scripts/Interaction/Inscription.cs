using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Short carved text: a tablet, pillar or mural. Multi-page; E advances, walking away closes it.
    /// Text lives in the localization table under "{inscriptionId}.title" and "{inscriptionId}.1" ... ".{pageCount}".
    /// </summary>
    public class Inscription : Interactable
    {
        const float CloseDistanceMargin = 1.2f;

        static Inscription active;

        public string inscriptionId;
        public int pageCount = 1;
        public string promptKey = "prompt.read";
        [Header("Final art: tablet shows its 'read' sprite while open")]
        public SpriteRenderer visual;
        public Sprite idleSprite;
        public Sprite readSprite;

        int page = -1;

        public int PageIndex => page;
        public bool IsOpen => page >= 0;

        public override string Prompt
        {
            get
            {
                if (pageCount <= 0) return "";
                if (page < 0) return Loc.T(promptKey);
                return Loc.T(page < pageCount - 1 ? "prompt.continue" : "prompt.close");
            }
        }

        public override void Interact(PlayerInteractor who)
        {
            if (pageCount <= 0) return;

            if (active != null && active != this) active.Close();
            page++;
            if (page >= pageCount)
            {
                Close();
                return;
            }

            active = this;
            if (visual != null && readSprite != null) visual.sprite = readSprite;
            if (page == 0)
            {
                var game = GameManager.Instance;
                bool first = game.Save.MarkDiscovered(inscriptionId);
                AudioManager.Play(first ? Sfx.Discovery : Sfx.Interact, 0.8f);
                if (first)
                {
                    game.SaveNow();
                    var animator = PlayerController.Instance != null ? PlayerController.Instance.GetComponentInChildren<PlayerAnimator>() : null;
                    if (animator != null) animator.PlayDiscovery();
                }
            }
            else
            {
                AudioManager.Play(Sfx.Interact, 0.6f);
            }

            if (GameHud.Instance != null)
            {
                bool more = page < pageCount - 1;
                string footer = more ? Loc.T("hud.next", page + 1, pageCount) : Loc.T("hud.close");
                GameHud.Instance.ShowInscription(Loc.T(inscriptionId + ".title"), Loc.T(inscriptionId + "." + (page + 1)), footer);
            }
        }

        void Update()
        {
            if (page < 0) return;
            var player = PlayerController.Instance;
            if (player == null) return;
            if (DistanceTo(player.transform.position) > interactRadius + CloseDistanceMargin) Close();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (active == this) Close();
        }

        void Close()
        {
            page = -1;
            if (visual != null && idleSprite != null) visual.sprite = idleSprite;
            if (active == this)
            {
                active = null;
                if (GameHud.Instance != null) GameHud.Instance.HideInscription();
            }
        }
    }
}
