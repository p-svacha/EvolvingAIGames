using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Helper functions to build the Draft Auto-Battler UI in code, so no prefabs or scene wiring are needed.
    /// </summary>
    public static class DABUIFactory
    {
        // Palette
        public static readonly Color BackgroundColor = new Color(0.07f, 0.08f, 0.10f);
        public static readonly Color PanelColor = new Color(0.12f, 0.13f, 0.16f);
        public static readonly Color FieldColor = new Color(0.10f, 0.11f, 0.13f);
        public static readonly Color ButtonColor = new Color(0.24f, 0.26f, 0.31f);
        public static readonly Color ButtonHoverColor = new Color(0.32f, 0.35f, 0.42f);
        public static readonly Color ButtonPressedColor = new Color(0.40f, 0.44f, 0.52f);
        public static readonly Color SelectedColor = new Color(0.85f, 0.70f, 0.25f);
        public static readonly Color TextColor = new Color(0.92f, 0.93f, 0.95f);
        public static readonly Color MutedTextColor = new Color(0.62f, 0.64f, 0.70f);
        public static readonly Color BlueColor = new Color(0.35f, 0.60f, 1.00f);
        public static readonly Color RedColor = new Color(1.00f, 0.40f, 0.38f);
        public static readonly Color HpColor = new Color(0.30f, 0.80f, 0.35f);
        public static readonly Color HpLowColor = new Color(0.90f, 0.30f, 0.25f);
        public static readonly Color AttackBarColor = new Color(0.95f, 0.80f, 0.35f);
        public static readonly Color BarBackgroundColor = new Color(0.05f, 0.05f, 0.06f, 0.9f);

        public static Color SideColor(BattleSide side) => side == BattleSide.Blue ? BlueColor : RedColor;
        public static Color SidePanelColor(BattleSide side) => side == BattleSide.Blue ? new Color(0.13f, 0.17f, 0.25f) : new Color(0.25f, 0.13f, 0.14f);
        public static string ToHex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null, bool raycastTarget = false)
        {
            RectTransform rt = CreateRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.preserveAspect = sprite != null;
            img.raycastTarget = raycastTarget;
            return img;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft, Color? color = null)
        {
            RectTransform rt = CreateRect(name, parent);
            TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? TextColor;
            tmp.raycastTarget = false;
            tmp.richText = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        public static Button CreateButton(string name, Transform parent, string label, UnityAction onClick, float fontSize = 18)
        {
            Image img = CreateImage(name, parent, Color.white, raycastTarget: true);
            Button button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHoverColor;
            colors.pressedColor = ButtonPressedColor;
            colors.selectedColor = ButtonColor;
            colors.disabledColor = new Color(0.18f, 0.18f, 0.2f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.navigation = new Navigation() { mode = Navigation.Mode.None }; // Keyboard shortcuts should not trigger buttons
            if (onClick != null) button.onClick.AddListener(onClick);
            // Deselect after click so keyboard shortcuts (e.g. space) don't also "submit" the last clicked button
            button.onClick.AddListener(() =>
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            });

            TextMeshProUGUI text = CreateText("Label", img.transform, label, fontSize, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 4, 4, 2, 2);
            return button;
        }

        public static TextMeshProUGUI GetButtonLabel(Button button) => button.GetComponentInChildren<TextMeshProUGUI>();

        /// <summary>
        /// Stretches the rect over its parent with the given margins.
        /// </summary>
        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>
        /// Places the rect with a fixed size relative to the top left corner of its parent (y goes down).
        /// </summary>
        public static void PlaceTopLeft(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        /// <summary>
        /// Places the rect centered at a normalized position within its parent.
        /// </summary>
        public static void PlaceNormalized(RectTransform rt, Vector2 normalizedPosition, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = normalizedPosition;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        /// <summary>
        /// Adds a LayoutElement with fixed preferred sizes (for children of layout groups). Use -1 to not set a dimension.
        /// </summary>
        public static LayoutElement SetLayoutSize(GameObject go, float width, float height, float flexibleWidth = 0)
        {
            LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.minWidth = width;
            le.flexibleWidth = flexibleWidth;
            return le;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(GameObject go, float spacing, int padding)
        {
            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return layout;
        }

        public static VerticalLayoutGroup AddVerticalLayout(GameObject go, float spacing, int padding)
        {
            VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /// <summary>
        /// Positions a (centered-anchor) rect as a line between two local points of its parent.
        /// </summary>
        public static void SetLine(RectTransform line, Vector2 from, Vector2 to, float thickness)
        {
            Vector2 dir = to - from;
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(dir.magnitude, thickness);
            line.anchoredPosition = (from + to) * 0.5f;
            line.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Returns the center of the target rect in the local space of the layer (matches anchoredPosition of centered-anchor children).
        /// </summary>
        public static Vector2 GetLocalCenter(RectTransform layer, RectTransform target)
        {
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector3 local = layer.InverseTransformPoint(worldCenter);
            Vector2 pivotOffset = new Vector2((layer.pivot.x - 0.5f) * layer.rect.width, (layer.pivot.y - 0.5f) * layer.rect.height);
            return (Vector2)local + pivotOffset;
        }
    }
}
