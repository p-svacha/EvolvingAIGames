using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Visual representation of a nexus with its health bar.
    /// </summary>
    public class UI_DABNexus : MonoBehaviour
    {
        public const float WIDTH = 104f;
        public const float HEIGHT = 190f;
        public const string SPRITE_RESOURCE_PATH = "DraftAutoBattler/Nexus";

        public BattleSide Side { get; private set; }
        public RectTransform Rect { get; private set; }
        public BattleNexus Nexus { get; private set; }

        private UI_DABBar HpBar;
        private TextMeshProUGUI OverkillText;
        private GameObject DestroyedOverlay;
        private GameObject Badge;
        private TextMeshProUGUI BadgeText;

        private static Sprite _NexusSprite;
        private static bool _NexusSpriteLoaded;
        private static Sprite NexusSprite
        {
            get
            {
                if (!_NexusSpriteLoaded)
                {
                    _NexusSprite = HelperFunctions.TextureToSprite(SPRITE_RESOURCE_PATH);
                    _NexusSpriteLoaded = true;
                }
                return _NexusSprite;
            }
        }

        public void Init(BattleSide side)
        {
            Side = side;
            Rect = (RectTransform)transform;
            Rect.sizeDelta = new Vector2(WIDTH, HEIGHT);

            Image bg = gameObject.AddComponent<Image>();
            bg.color = DABUIFactory.SidePanelColor(side);
            bg.raycastTarget = false;

            TextMeshProUGUI header = DABUIFactory.CreateText("Header", transform, $"<b>{side.Label()}\nNexus</b>", 18, TextAlignmentOptions.Top, DABUIFactory.SideColor(side));
            DABUIFactory.PlaceTopLeft(header.rectTransform, 4, 4, WIDTH - 8, 46);

            // Icon
            Sprite sprite = NexusSprite;
            Image icon = DABUIFactory.CreateImage("Icon", transform, sprite != null ? Color.white : DABUIFactory.SideColor(side) * new Color(0.7f, 0.7f, 0.7f, 1f), sprite);
            DABUIFactory.PlaceTopLeft(icon.rectTransform, (WIDTH - 72) / 2, 54, 72, 72);
            if (sprite == null) icon.rectTransform.localEulerAngles = new Vector3(0, 0, 45); // Diamond as placeholder

            HpBar = UI_DABBar.Create(transform, "HpBar", DABUIFactory.HpColor, 14);
            DABUIFactory.PlaceTopLeft(HpBar.Root, 6, 136, WIDTH - 12, 22);

            OverkillText = DABUIFactory.CreateText("Overkill", transform, "", 13, TextAlignmentOptions.Top, DABUIFactory.HpLowColor);
            DABUIFactory.PlaceTopLeft(OverkillText.rectTransform, 2, 162, WIDTH - 4, 24);

            // Destroyed overlay
            Image overlay = DABUIFactory.CreateImage("DestroyedOverlay", transform, new Color(0, 0, 0, 0.6f));
            DABUIFactory.Stretch(overlay.rectTransform);
            TextMeshProUGUI destroyedText = DABUIFactory.CreateText("Text", overlay.transform, "DESTROYED", 16, TextAlignmentOptions.Center, DABUIFactory.HpLowColor);
            destroyedText.fontStyle = FontStyles.Bold;
            DABUIFactory.Stretch(destroyedText.rectTransform);
            DestroyedOverlay = overlay.gameObject;
            DestroyedOverlay.SetActive(false);

            // Path badge
            Image badgeImg = DABUIFactory.CreateImage("Badge", transform, DABUIFactory.SelectedColor);
            DABUIFactory.PlaceTopLeft(badgeImg.rectTransform, WIDTH - 30, -8, 36, 28);
            Badge = badgeImg.gameObject;
            BadgeText = DABUIFactory.CreateText("Text", badgeImg.transform, "", 18, TextAlignmentOptions.Center, Color.black);
            BadgeText.fontStyle = FontStyles.Bold;
            DABUIFactory.Stretch(BadgeText.rectTransform);
            Badge.SetActive(false);
        }

        public void SetNexus(BattleNexus nexus) => Nexus = nexus;

        public void ShowSnapshot(UnitSnapshot snap)
        {
            float ratio = snap.MaxHp > 0 ? (float)snap.Hp / snap.MaxHp : 0f;
            HpBar.SetValue(ratio, $"{snap.Hp}/{snap.MaxHp}");
            HpBar.SetColor(Color.Lerp(DABUIFactory.HpLowColor, DABUIFactory.HpColor, Mathf.Clamp01(ratio * 1.5f)) * new Color(0.8f, 0.8f, 0.8f, 1f));
            OverkillText.text = snap.Hp < 0 ? $"overkill {-snap.Hp}" : "";
            DestroyedOverlay.SetActive(!snap.IsAlive);
        }

        public void SetBadge(string text)
        {
            Badge.SetActive(!string.IsNullOrEmpty(text));
            BadgeText.text = text;
        }
    }
}
