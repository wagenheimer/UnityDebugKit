using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wagenheimer.DebugKit
{
    public enum DebugButtonStyle { Normal, Primary, Danger, Mini }

    /// <summary>The widgets every overlay is built from, so they all look and behave the same.</summary>
    public static class DebugUi
    {
        public static readonly Color Green = new Color(0.18f, 0.75f, 0.38f);
        public static readonly Color Amber = new Color(0.95f, 0.70f, 0.18f);
        public static readonly Color Red = new Color(0.90f, 0.30f, 0.28f);
        public static readonly Color Cyan = new Color(0.28f, 0.78f, 0.95f);
        public static readonly Color Orange = new Color(0.98f, 0.55f, 0.18f);
        public static readonly Color Text = new Color(0.92f, 0.93f, 0.96f);
        public static readonly Color Muted = new Color(0.65f, 0.68f, 0.76f);
        public static readonly Color WindowColor = new Color(0.08f, 0.09f, 0.13f, 0.98f);
        public static readonly Color HeaderColor = new Color(0.11f, 0.14f, 0.21f);
        public static readonly Color CardColor = new Color(0.11f, 0.13f, 0.19f);
        public static readonly Color BorderColor = new Color(0.22f, 0.27f, 0.38f);
        public static readonly Color ButtonColor = new Color(0.17f, 0.22f, 0.33f);
        public static readonly Color PrimaryColor = new Color(0.13f, 0.38f, 0.62f);
        public static readonly Color DangerColor = new Color(0.52f, 0.16f, 0.16f);

        /// <summary>A titled box. Add rows and buttons to the returned element.</summary>
        public static VisualElement Card(VisualElement parent, string title = null)
        {
            var card = new VisualElement();
            card.style.backgroundColor = CardColor;
            card.style.paddingLeft = card.style.paddingRight = 10;
            card.style.paddingTop = card.style.paddingBottom = 8;
            card.style.marginBottom = 8;
            Round(card, 7);
            Border(card, BorderColor);

            if (!string.IsNullOrEmpty(title))
            {
                var label = Label(card, title, 12, Cyan);
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.marginBottom = 6;
            }

            parent?.Add(card);
            return card;
        }

        public static Label Label(VisualElement parent, string text, float size = 11, Color? color = null)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color ?? Text;
            label.style.whiteSpace = WhiteSpace.Normal;
            parent?.Add(label);
            return label;
        }

        /// <summary>A "name: value" line. Returns the value label.</summary>
        public static Label Row(VisualElement parent, string name, string value = "-")
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.marginBottom = 3;

            var left = Label(row, name, 11, Muted);
            left.style.marginRight = 8;
            left.style.flexShrink = 0;

            var right = Label(row, value, 11);
            right.style.unityFontStyleAndWeight = FontStyle.Bold;
            right.style.flexShrink = 1;
            right.style.unityTextAlign = TextAnchor.UpperRight;

            parent?.Add(row);
            return right;
        }

        /// <summary>A line of buttons that wraps on narrow screens.</summary>
        public static VisualElement ButtonRow(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 4;
            parent?.Add(row);
            return row;
        }

        public static Button Button(VisualElement parent, string text, Action onClick,
            DebugButtonStyle style = DebugButtonStyle.Normal)
        {
            var button = new Button(onClick) { text = text };
            var mini = style == DebugButtonStyle.Mini;
            var st = button.style;
            st.fontSize = mini ? 11 : 12;
            st.color = Color.white;
            st.backgroundColor = style == DebugButtonStyle.Primary ? PrimaryColor
                : style == DebugButtonStyle.Danger ? DangerColor : ButtonColor;
            st.minHeight = mini ? 26 : 32;
            st.paddingLeft = st.paddingRight = mini ? 8 : 10;
            st.marginLeft = st.marginRight = 2;
            st.marginTop = st.marginBottom = 2;
            st.flexGrow = mini ? 0 : 1;
            Border(button, Color.clear, 0);
            Round(button, 5);
            parent?.Add(button);
            return button;
        }

        /// <summary>A small colored tag. Change it later with <see cref="SetBadge"/>.</summary>
        public static Label Badge(VisualElement parent, string text, Color color)
        {
            var badge = new Label(text);
            badge.style.fontSize = 10;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            badge.style.color = Color.white;
            badge.style.paddingLeft = badge.style.paddingRight = 6;
            badge.style.paddingTop = badge.style.paddingBottom = 2;
            badge.style.alignSelf = Align.FlexStart;
            Round(badge, 4);
            SetBadge(badge, text, color);
            parent?.Add(badge);
            return badge;
        }

        public static void SetBadge(Label badge, string text, Color color)
        {
            badge.text = text;
            badge.style.backgroundColor = color;
        }

        /// <summary>Exclusive filter chips. <paramref name="selected"/> is the initial choice.</summary>
        public static VisualElement Filters(VisualElement parent, string[] options, string selected,
            Action<string> onSelect)
        {
            var row = ButtonRow(parent);

            void Paint(Button chosen)
            {
                foreach (var child in row.Children())
                {
                    if (!(child is Button button) || !button.ClassListContains("dk-filter")) continue;
                    var active = button == chosen;
                    button.style.backgroundColor = active ? Cyan : ButtonColor;
                    button.style.color = active ? Color.black : Muted;
                }
            }

            Button initial = null;
            foreach (var option in options)
            {
                var value = option;
                Button button = null;
                button = Button(row, value, () =>
                {
                    Paint(button);
                    onSelect?.Invoke(value);
                }, DebugButtonStyle.Mini);
                button.AddToClassList("dk-filter");
                if (value == selected) initial = button;
            }

            Paint(initial);
            return row;
        }

        /// <summary>A dark box for log lines; fill it with <see cref="LogLine"/>.</summary>
        public static VisualElement LogBox(VisualElement parent)
        {
            var box = new VisualElement();
            box.style.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            box.style.paddingLeft = box.style.paddingRight = 8;
            box.style.paddingTop = box.style.paddingBottom = 6;
            Round(box, 5);
            parent?.Add(box);
            return box;
        }

        public static Label LogLine(VisualElement box, string text, Color? color = null)
        {
            var line = Label(box, text, 10.5f, color);
            line.style.marginBottom = 2;
            line.selection.isSelectable = true;
            return line;
        }

        public static void Round(VisualElement element, float radius)
        {
            var st = element.style;
            st.borderTopLeftRadius = st.borderTopRightRadius =
                st.borderBottomLeftRadius = st.borderBottomRightRadius = radius;
        }

        public static void Border(VisualElement element, Color color, float width = 1f)
        {
            var st = element.style;
            st.borderLeftWidth = st.borderRightWidth = st.borderTopWidth = st.borderBottomWidth = width;
            st.borderLeftColor = st.borderRightColor = st.borderTopColor = st.borderBottomColor = color;
        }
    }
}
