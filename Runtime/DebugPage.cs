using System;
using UnityEngine.UIElements;

namespace Wagenheimer.DebugKit
{
    /// <summary>A page defined by delegates, created with <see cref="DebugKit.AddPage"/>.</summary>
    internal sealed class DebugPage : DebugModule
    {
        private string _title = "Page";
        private string _hint = string.Empty;
        private int _order = 100;
        private Action<VisualElement> _build;
        private Action _refresh;

        public override string Title => _title;
        public override string Hint => _hint;
        public override int Order => _order;

        internal void Setup(string title, string hint, Action<VisualElement> build, int order, Action refresh)
        {
            _title = title;
            _hint = hint;
            _order = order;
            _build = build;
            _refresh = refresh;
        }

        protected override void BuildContent(VisualElement content) => _build?.Invoke(content);

        protected override void RefreshContent() => _refresh?.Invoke();
    }
}
