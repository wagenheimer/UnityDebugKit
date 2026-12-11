using UnityEngine;
using UnityEngine.UIElements;

namespace Wagenheimer.DebugKit
{
    /// <summary>
    /// Base class of a debug overlay. A subclass only describes its content: the floating button,
    /// window, zoom, drag, safe area, hotkeys and visibility switches belong to the kit.
    /// </summary>
    public abstract class DebugModule : MonoBehaviour
    {
        [Tooltip("Hot key that opens and closes this overlay. None disables it.")]
        public KeyCode toggleKey = KeyCode.None;

        [Tooltip("Also run in release builds. Keep off for production.")]
        public bool enableInReleaseBuilds;

        /// <summary>Name shown in the menu and in the window header.</summary>
        public abstract string Title { get; }

        /// <summary>One line under the name in the menu.</summary>
        public virtual string Hint => string.Empty;

        /// <summary>Position in the menu, smallest first.</summary>
        public virtual int Order => 100;

        /// <summary>Window width in panel units; it shrinks on narrow screens.</summary>
        public virtual float PreferredWidth => 500f;

        /// <summary>Seconds between <see cref="RefreshContent"/> calls while open.</summary>
        public virtual float RefreshInterval => 0.5f;

        /// <summary>Short text next to the name in the menu (an error count, for instance), or null.</summary>
        public virtual string Badge => null;

        public virtual Color BadgeColor => DebugUi.Amber;

        public bool IsOpen => DebugKit.Current == this;

        /// <summary>True after <see cref="BuildContent"/> ran: UI fields are safe to touch.</summary>
        protected bool IsBuilt { get; private set; }

        /// <summary>Fills the page. Called once, the first time the overlay is opened.</summary>
        protected abstract void BuildContent(VisualElement content);

        /// <summary>Updates values. Called when opened and then every <see cref="RefreshInterval"/>.</summary>
        protected virtual void RefreshContent() { }

        protected virtual void OnOpened() { }

        protected virtual void OnClosed() { }

        public void SetOpen(bool open)
        {
            if (open) DebugKit.Open(this);
            else if (IsOpen) DebugKit.Close();
        }

        protected virtual void Awake()
        {
            if (DebugKit.IsStripped || (!Debug.isDebugBuild && !Application.isEditor && !enableInReleaseBuilds))
            {
                Destroy(this);
                enabled = false;
                return;
            }

            if (Application.isPlaying && transform.parent == null) DontDestroyOnLoad(gameObject);
        }

        protected virtual void OnEnable() => DebugKit.Register(this);

        protected virtual void OnDisable() => DebugKit.Unregister(this);

        internal void Build(VisualElement content)
        {
            BuildContent(content);
            IsBuilt = true;
        }

        internal void Refresh() => RefreshContent();

        internal void NotifyOpened() => OnOpened();

        internal void NotifyClosed() => OnClosed();
    }
}
