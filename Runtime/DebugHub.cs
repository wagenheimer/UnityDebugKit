using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wagenheimer.DebugKit
{
    /// <summary>The one floating button and the one window every overlay shares.</summary>
    internal sealed class DebugHub : MonoBehaviour
    {
        private const string ZoomPrefsKey = "Wagenheimer.DebugKit.Zoom";
        private const float ZoomMin = 0.75f;
        private const float ZoomMax = 3f;
        private const float ZoomStep = 0.25f;
        private const float MenuWidth = 420f;
        private const float DragThresholdSqr = 100f;
        private const float ButtonMargin = 18f;

        private readonly Dictionary<DebugModule, VisualElement> _pages = new Dictionary<DebugModule, VisualElement>();

        private PanelSettings _panelSettings;
        private VisualElement _root;
        private Label _button;
        private VisualElement _window;
        private Button _backButton;
        private Label _title;
        private Label _zoomLabel;
        private ScrollView _scroll;
        private VisualElement _menu;
        private VisualElement _toast;
        private float _toastUntil;
        private float _zoom = 1f;
        private bool _isMaximized;
        private bool _isMoved;
        private float _nextRefreshTime;
        private float _nextHousekeepingTime;
        private float _pointerDownAt = -1f;

        public static DebugHub Instance { get; private set; }

        public DebugModule Current { get; private set; }

        private bool IsWindowOpen => _window.style.display == DisplayStyle.Flex;

        // A periodic rebuild would destroy the button under the finger and swallow the tap.
        private bool IsPointerHeld => _pointerDownAt >= 0f && Time.unscaledTime - _pointerDownAt < 5f;

        public static void Ensure()
        {
            if (Instance != null) return;

            var go = new GameObject("[DebugKit]");
            go.SetActive(false); // so UIDocument never enables without its PanelSettings
            DontDestroyOnLoad(go);
            var hub = go.AddComponent<DebugHub>();
            Instance = hub;
            hub.CreateDocument();
        }

        private void CreateDocument()
        {
            _panelSettings = CreatePanelSettings();
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            gameObject.SetActive(true);

            _zoom = Mathf.Clamp(PlayerPrefs.GetFloat(ZoomPrefsKey,
                DebugKit.DefaultZoom ?? (Application.isMobilePlatform ? 1.75f : 1f)), ZoomMin, ZoomMax);

            _root = document.rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.position = Position.Absolute;
            _root.style.left = _root.style.right = _root.style.top = _root.style.bottom = 0;
            _root.RegisterCallback<PointerDownEvent>(_ => _pointerDownAt = Time.unscaledTime, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerUpEvent>(_ => _pointerDownAt = -1f, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerCancelEvent>(_ => _pointerDownAt = -1f, TrickleDown.TrickleDown);

            BuildWindow();
            BuildButton();
            ApplyZoom();
        }

        private static PanelSettings CreatePanelSettings()
        {
            // A project can override the look with its own asset; it is cloned, never modified.
            var project = Resources.Load<PanelSettings>("Wagenheimer/DebugPanelSettings");
            PanelSettings settings;
            if (project != null)
            {
                settings = Instantiate(project);
            }
            else
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                // Must be set before the UIDocument uses it: player builds load no theme by default.
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Wagenheimer/DebugKitTheme");
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                settings.match = 0.5f;
            }

            settings.name = "DebugKitPanelSettings";
            settings.sortingOrder = 32760;
            return settings;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_panelSettings != null) Destroy(_panelSettings);
        }

        // ── Loop ─────────────────────────────────────────────────────────────

        private void Update()
        {
            var hidden = DebugKit.IsHidden;
            _root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (hidden) return;

            HandleHotkeys();

            if (_toast != null && Time.unscaledTime >= _toastUntil)
            {
                _toast.RemoveFromHierarchy();
                _toast = null;
            }

            if (Current != null && !IsPointerHeld && Time.unscaledTime >= _nextRefreshTime)
                RefreshCurrent();

            if (Time.unscaledTime < _nextHousekeepingTime) return;
            _nextHousekeepingTime = Time.unscaledTime + 0.5f;
            ApplySafeArea();
            UpdateButton();
            if (IsWindowOpen && Current == null && !IsPointerHeld) RebuildMenu(); // live badges
        }

        private void HandleHotkeys()
        {
            if (DebugHotkeys.Pressed(DebugKit.MenuKey))
            {
                if (IsWindowOpen) CloseWindow();
                else ShowMenu();
                return;
            }

            DebugModule match = null;
            var matches = 0;
            foreach (var module in DebugKit.Modules)
            {
                if (!DebugHotkeys.Pressed(module.toggleKey)) continue;
                match = module;
                matches++;
            }

            if (matches == 0) return;

            // Two overlays sharing a key: let the player pick instead of opening one at random.
            if (matches > 1) ShowMenu();
            else if (Current == match) CloseWindow();
            else Show(match);
        }

        // ── Navigation ───────────────────────────────────────────────────────

        public void ShowMenu()
        {
            LeaveCurrent();
            _title.text = $"Debug ({DebugKit.Modules.Count})";
            _backButton.style.display = DisplayStyle.None;
            RebuildMenu();
            _menu.style.display = DisplayStyle.Flex;
            OpenWindow(MenuWidth);
        }

        public void Show(DebugModule module)
        {
            if (Current == module && IsWindowOpen) return;

            LeaveCurrent();
            _menu.style.display = DisplayStyle.None;
            _backButton.style.display = DisplayStyle.Flex;
            _title.text = module.Title;
            Current = module;

            if (!_pages.TryGetValue(module, out var page))
            {
                page = new VisualElement();
                _pages[module] = page;
                _scroll.Add(page);
                Guard(module, () => module.Build(page), page);
            }

            page.style.display = DisplayStyle.Flex;
            OpenWindow(module.PreferredWidth);
            _scroll.scrollOffset = Vector2.zero;
            Guard(module, module.NotifyOpened, page);
            RefreshCurrent();
        }

        public void CloseWindow()
        {
            LeaveCurrent();
            _window.style.display = DisplayStyle.None;
        }

        private void LeaveCurrent()
        {
            if (Current == null) return;

            var module = Current;
            Current = null;
            if (_pages.TryGetValue(module, out var page)) page.style.display = DisplayStyle.None;
            Guard(module, module.NotifyClosed, null);
        }

        private void RefreshCurrent()
        {
            var module = Current;
            _nextRefreshTime = Time.unscaledTime + Mathf.Max(0.05f, module.RefreshInterval);
            Guard(module, module.Refresh, null);
        }

        // One broken overlay must not take the others down.
        private static void Guard(DebugModule module, Action action, VisualElement page)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, module);
                if (page != null) DebugUi.Label(page, $"{module.Title} failed: {ex.Message}", 11, DebugUi.Red);
            }
        }

        public void OnModulesChanged()
        {
            UpdateButton();
            if (IsWindowOpen && Current == null) ShowMenu();
        }

        public void Forget(DebugModule module)
        {
            if (Current == module) ShowMenu();
            if (_pages.TryGetValue(module, out var page))
            {
                page.RemoveFromHierarchy();
                _pages.Remove(module);
            }

            UpdateButton();
        }

        // ── Floating button ──────────────────────────────────────────────────

        private void BuildButton()
        {
            _button = new Label("DEBUG") { pickingMode = PickingMode.Position };
            var st = _button.style;
            st.position = Position.Absolute;
            st.height = 40;
            st.paddingLeft = st.paddingRight = 16;
            st.fontSize = 13;
            st.unityFontStyleAndWeight = FontStyle.Bold;
            st.unityTextAlign = TextAnchor.MiddleCenter;
            st.color = Color.white;
            st.backgroundColor = new Color(0.10f, 0.12f, 0.18f, 0.92f);
            DebugUi.Round(_button, 20);
            DebugUi.Border(_button, DebugUi.Cyan);

            var corner = DebugKit.ButtonCorner;
            if (corner == DebugCorner.BottomRight || corner == DebugCorner.TopRight) st.right = ButtonMargin;
            else st.left = ButtonMargin;
            if (corner == DebugCorner.BottomRight || corner == DebugCorner.BottomLeft) st.bottom = ButtonMargin;
            else st.top = ButtonMargin;

            MakeDraggable(_button, _button, () =>
            {
                if (IsWindowOpen) CloseWindow();
                else if (DebugKit.Modules.Count == 1) Show(DebugKit.Modules[0]);
                else ShowMenu();
            });
            _root.Add(_button);
        }

        private void UpdateButton()
        {
            var count = DebugKit.Modules.Count;
            _button.text = $"DEBUG {count}";
            _button.style.display = DebugKit.ShowButton && count > 0 && !IsWindowOpen
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        // Drags `target` by `handle`; a press that never moves counts as a tap.
        private void MakeDraggable(VisualElement handle, VisualElement target, Action onTap)
        {
            var pressed = false;
            var dragged = false;
            var startPointer = Vector2.zero;
            var startPosition = Vector2.zero;

            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (target == _window && (_isMaximized || evt.target is Button)) return;
                pressed = true;
                dragged = false;
                startPointer = evt.position;
                startPosition = new Vector2(target.layout.x, target.layout.y);
                handle.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!pressed) return;
                var delta = (Vector2)evt.position - startPointer;
                if (!dragged && delta.sqrMagnitude < DragThresholdSqr) return;
                dragged = true;
                if (target == _window) _isMoved = true;
                target.style.left = Mathf.Clamp(startPosition.x + delta.x, 0,
                    Mathf.Max(0, _root.layout.width - target.layout.width));
                target.style.top = Mathf.Clamp(startPosition.y + delta.y, 0,
                    Mathf.Max(0, _root.layout.height - target.layout.height));
                target.style.right = StyleKeyword.Auto;
                target.style.bottom = StyleKeyword.Auto;
            });
            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!pressed) return;
                pressed = false;
                handle.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
                if (!dragged) onTap?.Invoke();
            });
        }

        // ── Window ───────────────────────────────────────────────────────────

        private void BuildWindow()
        {
            _window = new VisualElement();
            var st = _window.style;
            st.position = Position.Absolute;
            st.maxWidth = Length.Percent(96);
            st.maxHeight = Length.Percent(92);
            st.backgroundColor = DebugUi.WindowColor;
            st.overflow = Overflow.Hidden;
            st.display = DisplayStyle.None;
            DebugUi.Round(_window, 10);
            DebugUi.Border(_window, DebugUi.BorderColor);

            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.flexShrink = 0;
            header.style.backgroundColor = DebugUi.HeaderColor;
            header.style.paddingLeft = header.style.paddingRight = 8;
            header.style.paddingTop = header.style.paddingBottom = 5;

            _backButton = DebugUi.Button(header, "<", ShowMenu, DebugButtonStyle.Mini);
            _title = DebugUi.Label(header, "Debug", 14);
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            _title.style.flexGrow = 1;
            _title.style.flexShrink = 1;
            _title.style.marginLeft = 6;
            _title.style.overflow = Overflow.Hidden;
            _title.style.whiteSpace = WhiteSpace.NoWrap;

            DebugUi.Button(header, "A-", () => SetZoom(_zoom - ZoomStep), DebugButtonStyle.Mini);
            _zoomLabel = DebugUi.Label(header, "1x", 10, DebugUi.Muted);
            DebugUi.Button(header, "A+", () => SetZoom(_zoom + ZoomStep), DebugButtonStyle.Mini);
            DebugUi.Button(header, "[ ]", ToggleMaximize, DebugButtonStyle.Mini);
            DebugUi.Button(header, "X", CloseWindow, DebugButtonStyle.Mini);
            MakeDraggable(header, _window, null);
            _window.Add(header);

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.flexGrow = 1;
            _scroll.style.flexShrink = 1;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.style.paddingLeft = _scroll.style.paddingRight = 10;
            _scroll.style.paddingTop = _scroll.style.paddingBottom = 10;
            _window.Add(_scroll);

            _menu = new VisualElement();
            _scroll.Add(_menu);
            _root.Add(_window);
        }

        private void OpenWindow(float width)
        {
            _window.style.display = DisplayStyle.Flex;
            _window.style.width = _isMaximized ? Length.Percent(100) : width;
            if (!_isMaximized && !_isMoved)
            {
                _window.style.left = StyleKeyword.Auto;
                _window.style.right = 16;
                _window.style.top = 24;
            }

            UpdateButton();
        }

        private void ToggleMaximize()
        {
            _isMaximized = !_isMaximized;
            _isMoved = false;
            var st = _window.style;
            st.maxWidth = Length.Percent(_isMaximized ? 100 : 96);
            st.maxHeight = Length.Percent(_isMaximized ? 100 : 92);
            st.height = _isMaximized ? new StyleLength(Length.Percent(100)) : new StyleLength(StyleKeyword.Auto);

            if (_isMaximized)
            {
                st.left = st.top = st.right = 0;
                st.width = Length.Percent(100);
            }
            else
            {
                OpenWindow(Current != null ? Current.PreferredWidth : MenuWidth);
            }
        }

        private void RebuildMenu()
        {
            _menu.Clear();

            foreach (var module in DebugKit.Modules)
            {
                var target = module;
                var row = DebugUi.Button(_menu, string.Empty, () => Show(target));
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.flexShrink = 0;
                row.style.marginBottom = 4;
                row.style.paddingTop = row.style.paddingBottom = 8;

                var texts = new VisualElement { pickingMode = PickingMode.Ignore };
                texts.style.flexGrow = 1;
                texts.style.flexShrink = 1;
                texts.style.alignItems = Align.FlexStart;
                var title = DebugUi.Label(texts, module.Title, 13);
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.pickingMode = PickingMode.Ignore;
                if (!string.IsNullOrEmpty(module.Hint))
                    DebugUi.Label(texts, module.Hint, 10.5f, DebugUi.Muted).pickingMode = PickingMode.Ignore;
                row.Add(texts);

                var badge = module.Badge;
                if (!string.IsNullOrEmpty(badge))
                    DebugUi.Badge(row, badge, module.BadgeColor).style.alignSelf = Align.Center;
            }

            var hide = DebugUi.Button(_menu, "Hide all until restart", DebugKit.HideUntilRestart,
                DebugButtonStyle.Danger);
            hide.style.marginTop = 6;
            hide.style.minHeight = 38;
        }

        // ── Toast ────────────────────────────────────────────────────────────

        public void ShowToast(string title, string message, Color accent, float seconds)
        {
            _toast?.RemoveFromHierarchy();

            _toast = DebugUi.Card(_root);
            _toast.pickingMode = PickingMode.Ignore;
            _toast.style.position = Position.Absolute;
            _toast.style.top = 22;
            _toast.style.alignSelf = Align.Center;
            _toast.style.maxWidth = Length.Percent(92);
            _toast.style.flexDirection = FlexDirection.Row;
            _toast.style.alignItems = Align.Center;
            DebugUi.Border(_toast, accent, 1.5f);

            var heading = DebugUi.Label(_toast, title, 10, accent);
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginRight = 8;
            heading.pickingMode = PickingMode.Ignore;

            var body = DebugUi.Label(_toast, message, 11);
            body.style.unityFontStyleAndWeight = FontStyle.Bold;
            body.style.flexShrink = 1;
            body.pickingMode = PickingMode.Ignore;

            _toastUntil = Time.unscaledTime + seconds;
        }

        // ── Zoom and safe area ───────────────────────────────────────────────

        private void SetZoom(float value)
        {
            _zoom = Mathf.Clamp(Mathf.Round(value / ZoomStep) * ZoomStep, ZoomMin, ZoomMax);
            PlayerPrefs.SetFloat(ZoomPrefsKey, _zoom);
            PlayerPrefs.Save();
            _isMoved = false;
            ApplyZoom();
        }

        private void ApplyZoom()
        {
            _panelSettings.referenceResolution = new Vector2Int(
                Mathf.RoundToInt(1920 / _zoom), Mathf.RoundToInt(1080 / _zoom));
            _zoomLabel.text = $"{_zoom:0.##}x";
        }

        private void ApplySafeArea()
        {
            var parent = _root.parent;
            if (parent == null || Screen.width <= 0) return;

            var width = parent.layout.width;
            if (float.IsNaN(width) || width <= 0f) return;

            var scale = width / Screen.width;
            var safe = Screen.safeArea;
            _root.style.left = safe.xMin * scale;
            _root.style.right = (Screen.width - safe.xMax) * scale;
            _root.style.top = (Screen.height - safe.yMax) * scale;
            _root.style.bottom = safe.yMin * scale;
        }
    }
}
