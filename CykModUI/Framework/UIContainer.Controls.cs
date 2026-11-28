using System;
using UnityEngine;
using UnityEngine.UI;

namespace CykModUI
{
    public sealed partial class UIContainer
    {
        /// <summary>Two-way single choice; out-of-range indices show no selection.</summary>
        public UIElement Choice(string title, UIState<int> state, params string[] options)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (options == null || options.Length == 0)
                throw new ArgumentException("At least one option is required.", nameof(options));

            var group = Column(body =>
            {
                if (!string.IsNullOrEmpty(title)) body.Text(title).Color(Theme.Muted);
                var buttons = new UIButton[options.Length];
                body.Row(row =>
                {
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        int index = i;
                        buttons[i] = row.Button(options[i], () => state.Value = index);
                    }
                });

                int selected = -1;
                body.Lifetime.Own(state.Subscribe(value =>
                {
                    int next = value >= 0 && value < buttons.Length ? value : -1;
                    if (next == selected) return;
                    if (selected >= 0 && buttons[selected].Root != null) buttons[selected].Selected(false);
                    if (next >= 0 && buttons[next].Root != null) buttons[next].Selected(true);
                    selected = next;
                }));
            });
            return new UIElement(group.Root.gameObject, group.Lifetime);
        }

        /// <summary>Read-only progress in the given range; display is clamped without changing state.</summary>
        public UIElement Progress(string title, UIState<float> state, float max = 100f)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (!(max > 0f) || float.IsInfinity(max)) throw new ArgumentOutOfRangeException(nameof(max));

            var group = Column(body =>
            {
                var caption = body.Text("").Color(Theme.Muted);
                var track = new GameObject("Progress Track", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                track.transform.SetParent(body.Root, false);
                track.GetComponent<LayoutElement>().preferredHeight = 10f;
                var background = track.GetComponent<Image>();
                background.color = Theme.InputBackground;
                background.raycastTarget = false;

                var fillObject = new GameObject("Progress Fill", typeof(RectTransform), typeof(Image));
                fillObject.transform.SetParent(track.transform, false);
                var fill = (RectTransform)fillObject.transform;
                fill.anchorMin = Vector2.zero;
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                var image = fillObject.GetComponent<Image>();
                image.color = Theme.Accent;
                image.raycastTarget = false;

                int shownPercent = -1;
                body.Lifetime.Own(state.Subscribe(value =>
                {
                    if (fill == null) return;
                    float fraction = float.IsNaN(value) ? 0f : Mathf.Clamp01(value / max);
                    fill.anchorMax = new Vector2(fraction, 1f);
                    int percent = Mathf.RoundToInt(fraction * 100f);
                    if (percent == shownPercent) return;
                    shownPercent = percent;
                    caption.Text.text = string.IsNullOrEmpty(title) ? percent + "%" : title + " · " + percent + "%";
                }));
            });
            return new UIElement(group.Root.gameObject, group.Lifetime);
        }
    }
}
