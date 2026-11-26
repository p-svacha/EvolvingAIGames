using TMPro;
using UnityEngine;

namespace DraftAutoBattler
{
    /// <summary>
    /// A text (damage number, heal, ability name...) that rises and fades out, then destroys itself.
    /// </summary>
    public class UI_DABFloatingText : MonoBehaviour
    {
        private RectTransform Rect;
        private TextMeshProUGUI Text;
        private Vector2 StartPosition;
        private float Duration;
        private float Elapsed;
        private float Rise;
        private Color BaseColor;

        public static UI_DABFloatingText Spawn(RectTransform layer, Vector2 position, string text, Color color, float fontSize, float duration, float rise = 40f)
        {
            TextMeshProUGUI tmp = DABUIFactory.CreateText("FloatingText", layer, text, fontSize, TextAlignmentOptions.Center, color);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.fontStyle = FontStyles.Bold;

            UI_DABFloatingText ft = tmp.gameObject.AddComponent<UI_DABFloatingText>();
            ft.Text = tmp;
            ft.Rect = tmp.rectTransform;
            ft.Rect.anchorMin = ft.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            ft.Rect.pivot = new Vector2(0.5f, 0.5f);
            ft.Rect.sizeDelta = new Vector2(200, fontSize + 8);
            ft.Rect.anchoredPosition = position;
            ft.StartPosition = position;
            ft.Duration = Mathf.Max(0.05f, duration);
            ft.Rise = rise;
            ft.BaseColor = color;
            return ft;
        }

        private void Update()
        {
            Elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(Elapsed / Duration);
            Rect.anchoredPosition = StartPosition + new Vector2(0, Rise * t);

            float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            Text.color = new Color(BaseColor.r, BaseColor.g, BaseColor.b, BaseColor.a * alpha);

            if (t >= 1f) Destroy(gameObject);
        }
    }
}
