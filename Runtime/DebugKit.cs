using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wagenheimer.DebugKit
{
    /// <summary>Screen corner of the floating DEBUG button.</summary>
    public enum DebugCorner { BottomRight, BottomLeft, TopRight, TopLeft }

    /// <summary>
    /// Entry point of the shared debug overlay. Every <see cref="DebugModule"/> in the game is listed
    /// behind one floating "DEBUG n" button and opens in one shared window.
    /// </summary>
    public static class DebugKit
    {
        /// <summary>PlayerPrefs key of the persistent "hide everything" switch. 1 hides.</summary>
        public const string PrefsKey = "Wagenheimer.DebugOverlays.Hidden";

        /// <summary>Scripting define that keeps every debug overlay from being created.</summary>
        public const string StripDefine = "WAGENHEIMER_NO_DEBUG_OVERLAYS";

        private static readonly List<DebugModule> RegisteredModules = new List<DebugModule>();
        private static bool _hiddenForSession;
        private static bool _hiddenByPrefs;
        private static float _nextPrefsPoll = float.NegativeInfinity;

        // ── Options (set before or after the first overlay appears) ──────────

        /// <summary>Corner the floating button starts in. The player can still drag it.</summary>
        public static DebugCorner ButtonCorner { get; set; } = DebugCorner.BottomRight;

        /// <summary>False hides the floating button; use the hotkey or <see cref="OpenMenu"/>.</summary>
        public static bool ShowButton { get; set; } = true;

        /// <summary>Key that opens and closes the menu. <see cref="KeyCode.None"/> disables it.</summary>
        public static KeyCode MenuKey { get; set; } = KeyCode.F1;

        /// <summary>Initial zoom; null picks 1.75 on mobile and 1 elsewhere. A zoom saved by the player wins.</summary>
        public static float? DefaultZoom { get; set; }

        // ── State ────────────────────────────────────────────────────────────

        /// <summary>True when <see cref="StripDefine"/> is defined.</summary>
        public static bool IsStripped
        {
            get
            {
#if WAGENHEIMER_NO_DEBUG_OVERLAYS
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>True when nothing must be drawn: stripped, hidden for this run, or hidden by the saved switch.</summary>
        public static bool IsHidden
        {
            get
            {
                if (IsStripped || _hiddenForSession) return true;

                var now = Time.realtimeSinceStartup;
                if (now >= _nextPrefsPoll || now < _nextPrefsPoll - 0.5f)
                {
                    _nextPrefsPoll = now + 0.5f;
                    _hiddenByPrefs = PlayerPrefs.GetInt(PrefsKey, 0) == 1;
                }

                return _hiddenByPrefs;
            }
        }

        /// <summary>Registered overlays, in menu order.</summary>
        public static IReadOnlyList<DebugModule> Modules => RegisteredModules;

        /// <summary>The overlay currently shown in the window, or null.</summary>
        public static DebugModule Current => DebugHub.Instance != null ? DebugHub.Instance.Current : null;

        // ── Commands ─────────────────────────────────────────────────────────

        /// <summary>Hides or shows every overlay, saved in PlayerPrefs.</summary>
        public static void SetHidden(bool hidden)
        {
            if (hidden) PlayerPrefs.SetInt(PrefsKey, 1);
            else PlayerPrefs.DeleteKey(PrefsKey);

            PlayerPrefs.Save();
            _nextPrefsPoll = float.NegativeInfinity;
        }

        /// <summary>Removes every overlay from the screen until the game restarts.</summary>
        public static void HideUntilRestart()
        {
            Close();
            _hiddenForSession = true;
        }

        /// <summary>Opens the list of overlays.</summary>
        public static void OpenMenu()
        {
            if (DebugHub.Instance != null) DebugHub.Instance.ShowMenu();
        }

        /// <summary>Opens one overlay in the shared window.</summary>
        public static void Open(DebugModule module)
        {
            if (module != null && DebugHub.Instance != null) DebugHub.Instance.Show(module);
        }

        /// <summary>Closes the shared window.</summary>
        public static void Close()
        {
            if (DebugHub.Instance != null) DebugHub.Instance.CloseWindow();
        }

        /// <summary>
        /// Shows a short message at the top of the screen, even while the window is closed.
        /// A new message replaces the previous one.
        /// </summary>
        public static void Toast(string title, string message, Color? accent = null, float seconds = 4f)
        {
            if (IsHidden || !Application.isPlaying) return;
            if (!Debug.isDebugBuild && !Application.isEditor && RegisteredModules.Count == 0) return;

            DebugHub.Ensure();
            DebugHub.Instance.ShowToast(title, message, accent ?? DebugUi.Green, seconds);
        }

        /// <summary>
        /// Adds a page of your own (cheats, level select...) without writing a class.
        /// <paramref name="build"/> fills the page the first time it opens.
        /// </summary>
        public static DebugModule AddPage(string title, string hint, Action<VisualElement> build,
            int order = 100, Action refresh = null)
        {
            if (IsStripped || !Application.isPlaying) return null;
            if (!Debug.isDebugBuild && !Application.isEditor) return null;

            var go = new GameObject($"[DebugPage] {title}");
            go.SetActive(false);
            var page = go.AddComponent<DebugPage>();
            page.Setup(title, hint, build, order, refresh);
            go.SetActive(true);
            return page;
        }

        // ── Registration (called by DebugModule) ─────────────────────────────

        internal static void Register(DebugModule module)
        {
            if (!Application.isPlaying || IsStripped || RegisteredModules.Contains(module)) return;

            RegisteredModules.Add(module);
            RegisteredModules.Sort(Compare);
            DebugHub.Ensure();
            DebugHub.Instance.OnModulesChanged();
        }

        internal static void Unregister(DebugModule module)
        {
            if (!RegisteredModules.Remove(module)) return;
            if (DebugHub.Instance != null) DebugHub.Instance.Forget(module);
        }

        private static int Compare(DebugModule a, DebugModule b)
        {
            var order = a.Order.CompareTo(b.Order);
            return order != 0 ? order : string.CompareOrdinal(a.Title, b.Title);
        }

        // Domain reload may be disabled in the Editor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RegisteredModules.Clear();
            _hiddenForSession = false;
            _nextPrefsPoll = float.NegativeInfinity;
        }
    }
}
