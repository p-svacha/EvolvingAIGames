using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Simple progress bar (background + fill + label) built in code. Used for health and cooldowns.
    /// </summary>
    public class UI_DABBar
    {
        public RectTransform Root { get; private set; }
        public Image Background { get; private set; }
        public Image Fill { get; private set; }
        public TextMeshProUGUI Label { get; private set; }

        public static UI_DABBar Create(Transform parent, string name, Color fillColor, float fontSize)
        {
            UI_DABBar bar = new UI_DABBar();
            bar.Background = DABUIFactory.CreateImage(name, parent, DABUIFactory.BarBackgroundColor);
            bar.Root = bar.Background.rectTransform;

            bar.Fill = DABUIFactory.CreateImage("Fill", bar.Root, fillColor);
            RectTransform fillRt = bar.Fill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.pivot = new Vector2(0, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            bar.Label = DABUIFactory.CreateText("Label", bar.Root, "", fontSize, TextAlignmentOptions.Center);
            bar.Label.textWrappingMode = TextWrappingModes.NoWrap;
            bar.Label.fontStyle = FontStyles.Bold;
            DABUIFactory.Stretch(bar.Label.rectTransform, 4, 4, 0, 0);
            return bar;
        }

        public void SetValue(float ratio, string text)
        {
            Fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            Label.text = text;
        }

        public void SetColor(Color color) => Fill.color = color;
    }
}
