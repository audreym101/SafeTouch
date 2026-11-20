using SafeTouch.Core;
using UnityEngine;

namespace SafeTouch.UI
{
    /// <summary>
    /// One screen in the app. UIManager builds every screen once at start-up
    /// and shows one menu at a time (plus the feedback panel on top).
    /// </summary>
    public abstract class UIScreen
    {
        protected UIManager ui;
        protected GameManager game;
        public RectTransform Root { get; private set; }

        /// <summary>The title label in the top bar made by StandardColumn.</summary>
        protected UnityEngine.UI.Text TitleText { get; private set; }

        public abstract string Name { get; }

        /// <summary>3D screens are see-through so Keza's world shows behind them.</summary>
        public virtual bool ShowsCamera { get { return false; } }

        /// <summary>
        /// True while the 3D world is really showing behind this screen. A see-through screen
        /// with no guide on the playground yet says false, so the full-screen background fills
        /// the notch and tablet margins instead of black.
        /// </summary>
        public virtual bool CameraVisibleNow { get { return ShowsCamera; } }

        public void Build(UIManager owner, GameManager gameManager, RectTransform parent)
        {
            ui = owner;
            game = gameManager;
            var bg = UIFactory.Panel(parent, "Screen " + Name, ShowsCamera ? Theme.Clear : Theme.Sky, false);
            Root = (RectTransform)bg.transform;
            UIFactory.Stretch(Root);
            bg.raycastTarget = !ShowsCamera;
            if (!ShowsCamera) Decor.Background(Root, Name);   // sun, clouds, hills and stars behind the content
            BuildContent(Root);
        }

        protected abstract void BuildContent(RectTransform root);

        /// <summary>Refresh text and state each time the screen appears.</summary>
        public virtual void OnShow() { }

        /// <summary>Called when another screen takes this one's place (e.g. to close the microphone).</summary>
        public virtual void OnHide() { }

        System.Action backAction;

        /// <summary>
        /// The phone's back button: exactly what this screen's own back arrow does (which may tidy up first,
        /// e.g. the parent's login is not skipped). False when the screen has no way back (the splash screen,
        /// the certificate), and then nothing happens.
        /// </summary>
        public bool GoBack()
        {
            if (backAction == null) return false;
            backAction();
            return true;
        }

        /// <summary>
        /// A padded column filling the screen, with an exit / back button at
        /// the top so every screen has an easy way out (NFR6).
        /// </summary>
        protected RectTransform StandardColumn(RectTransform root, string title, System.Action onBack)
        {
            var col = UIFactory.Rect(root, "Column");
            UIFactory.Stretch(col);
            UIFactory.Column(col, Theme.Gap, (int)Theme.Gutter);

            backAction = onBack;
            if (onBack != null || title != null)
            {
                var bar = UIFactory.Row(col, "Top bar", Theme.Gap, Theme.TouchTarget);
                bar.childForceExpandWidth = false;
                if (onBack != null)
                {
                    var back = UIFactory.Button(bar.transform, "<", Theme.Card, Theme.Ink, onBack);
                    var le = back.GetComponent<UnityEngine.UI.LayoutElement>();
                    le.flexibleWidth = 0f;
                    le.minWidth = Theme.TouchTarget;
                    le.preferredWidth = Theme.TouchTarget;
                }
                TitleText = UIFactory.Label(bar.transform, title ?? "", Theme.Title, Theme.Ink, TextAnchor.MiddleLeft, true);
                TitleText.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
                UIFactory.FitInside(TitleText);   // a long title shrinks to fit the bar instead of spilling over the screen
            }
            return col;
        }
    }
}
