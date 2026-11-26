using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Visual representation of one map slot and the champion on it: portrait, stats, health bar, attack and ability cooldowns.
    /// </summary>
    public class UI_DABSlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const float WIDTH = 230f;
        private const float PADDING = 7f;
        private const float HEADER_HEIGHT = 24f;
        private const float PORTRAIT_SIZE = 72f;
        private const float HP_BAR_HEIGHT = 20f;
        private const float SMALL_BAR_HEIGHT = 15f;
        private const float BAR_SPACING = 3f;
        private const float EMPTY_HEIGHT = 110f;

        private UI_DABSandbox Sandbox;
        public BattleSide Side { get; private set; }
        public int SlotIndex { get; private set; }
        public string SlotLabel { get; private set; }
        public RectTransform Rect { get; private set; }

        /// <summary>The champion of the current battle record on this slot. Null if empty.</summary>
        public BattleChampion Champion { get; private set; }

        /// <summary>Unit id of the current target according to the displayed frame. -1 if none.</summary>
        public int CurrentTargetId { get; private set; } = -1;

        // Elements
        private Image Background;
        private Outline HoverOutline;
        private RectTransform Content;
        private TextMeshProUGUI HeaderText;
        private TextMeshProUGUI StatsText;
        private UI_DABBar HpBar;
        private UI_DABBar AttackBar;
        private readonly List<UI_DABBar> AbilityBars = new List<UI_DABBar>();
        private GameObject DeadOverlay;
        private GameObject Badge;
        private TextMeshProUGUI BadgeText;

        public void Init(UI_DABSandbox sandbox, BattleSide side, int slotIndex, string slotLabel)
        {
            Sandbox = sandbox;
            Side = side;
            SlotIndex = slotIndex;
            SlotLabel = slotLabel;
            Rect = (RectTransform)transform;

            Background = gameObject.AddComponent<Image>();
            Background.color = DABUIFactory.SidePanelColor(side);
            Background.raycastTarget = true;

            HoverOutline = gameObject.AddComponent<Outline>();
            HoverOutline.effectDistance = new Vector2(3, -3);
            HoverOutline.enabled = false;

            SetChampion(null);
        }

        #region Build

        /// <summary>
        /// Rebuilds the slot content for the given champion (or the empty state).
        /// </summary>
        public void SetChampion(BattleChampion champion)
        {
            Champion = champion;
            CurrentTargetId = -1;
            AbilityBars.Clear();
            if (Content != null) Destroy(Content.gameObject);

            Content = DABUIFactory.CreateRect("Content", transform);
            DABUIFactory.Stretch(Content);

            if (champion == null) BuildEmpty();
            else BuildChampion(champion);

            // Path badge (top right corner)
            Image badgeImg = DABUIFactory.CreateImage("Badge", Content, DABUIFactory.SelectedColor);
            DABUIFactory.PlaceTopLeft(badgeImg.rectTransform, WIDTH - 30, -8, 36, 28);
            Badge = badgeImg.gameObject;
            BadgeText = DABUIFactory.CreateText("Text", badgeImg.transform, "", 18, TextAlignmentOptions.Center, Color.black);
            BadgeText.fontStyle = FontStyles.Bold;
            DABUIFactory.Stretch(BadgeText.rectTransform);
            Badge.SetActive(false);
        }

        private void BuildEmpty()
        {
            Rect.sizeDelta = new Vector2(WIDTH, EMPTY_HEIGHT);
            Background.color = DABUIFactory.SidePanelColor(Side) * new Color(0.75f, 0.75f, 0.75f, 1f);

            HeaderText = DABUIFactory.CreateText("Header", Content, $"<b>{SlotLabel}</b>", 20, TextAlignmentOptions.TopLeft, DABUIFactory.SideColor(Side));
            DABUIFactory.PlaceTopLeft(HeaderText.rectTransform, PADDING, 4, WIDTH - 2 * PADDING, HEADER_HEIGHT);

            TextMeshProUGUI emptyText = DABUIFactory.CreateText("Empty", Content, "empty\n<size=14>left click: place selected\nright click: clear</size>", 18, TextAlignmentOptions.Center, DABUIFactory.MutedTextColor);
            DABUIFactory.PlaceTopLeft(emptyText.rectTransform, PADDING, HEADER_HEIGHT + 4, WIDTH - 2 * PADDING, EMPTY_HEIGHT - HEADER_HEIGHT - 10);
        }

        private void BuildChampion(BattleChampion champion)
        {
            Background.color = DABUIFactory.SidePanelColor(Side);
            ChampionDef def = champion.Def;
            float innerWidth = WIDTH - 2 * PADDING;
            float y = 4;

            // Header
            HeaderText = DABUIFactory.CreateText("Header", Content, $"<color={DABUIFactory.ToHex(DABUIFactory.SideColor(Side))}><b>{SlotLabel}</b></color>  {def.LabelCap}", 20, TextAlignmentOptions.TopLeft);
            HeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            DABUIFactory.PlaceTopLeft(HeaderText.rectTransform, PADDING, y, innerWidth, HEADER_HEIGHT);
            y += HEADER_HEIGHT + 2;

            // Portrait
            CreatePortrait(Content, def, PADDING, y, PORTRAIT_SIZE);

            // Stats
            StatsText = DABUIFactory.CreateText("Stats", Content, "", 17, TextAlignmentOptions.TopLeft);
            DABUIFactory.PlaceTopLeft(StatsText.rectTransform, PADDING + PORTRAIT_SIZE + 10, y, innerWidth - PORTRAIT_SIZE - 10, PORTRAIT_SIZE);
            y += PORTRAIT_SIZE + 6;

            // Health
            HpBar = UI_DABBar.Create(Content, "HpBar", DABUIFactory.HpColor, 15);
            DABUIFactory.PlaceTopLeft(HpBar.Root, PADDING, y, innerWidth, HP_BAR_HEIGHT);
            y += HP_BAR_HEIGHT + BAR_SPACING;

            // Basic attack cooldown
            AttackBar = UI_DABBar.Create(Content, "AttackBar", DABUIFactory.AttackBarColor * new Color(0.75f, 0.75f, 0.75f, 1f), 12);
            DABUIFactory.PlaceTopLeft(AttackBar.Root, PADDING, y, innerWidth, SMALL_BAR_HEIGHT);
            y += SMALL_BAR_HEIGHT + BAR_SPACING;

            // Abilities
            foreach (AbilityRuntime ability in champion.Abilities)
            {
                UI_DABBar bar = UI_DABBar.Create(Content, "Ability_" + ability.Def.DefName, ability.Def.UiColor * new Color(0.7f, 0.7f, 0.7f, 1f), 12);
                DABUIFactory.PlaceTopLeft(bar.Root, PADDING, y, innerWidth, SMALL_BAR_HEIGHT);
                AbilityBars.Add(bar);
                y += SMALL_BAR_HEIGHT + BAR_SPACING;
            }

            Rect.sizeDelta = new Vector2(WIDTH, y + PADDING - BAR_SPACING);

            // Dead overlay
            Image overlay = DABUIFactory.CreateImage("DeadOverlay", Content, new Color(0, 0, 0, 0.65f));
            DABUIFactory.Stretch(overlay.rectTransform);
            TextMeshProUGUI deadText = DABUIFactory.CreateText("Text", overlay.transform, "DEAD", 36, TextAlignmentOptions.Center, DABUIFactory.HpLowColor);
            deadText.fontStyle = FontStyles.Bold;
            DABUIFactory.Stretch(deadText.rectTransform);
            DeadOverlay = overlay.gameObject;
            DeadOverlay.SetActive(false);
        }

        /// <summary>
        /// Creates a champion portrait: the champion image if one exists, otherwise a colored square with the initial.
        /// </summary>
        public static void CreatePortrait(Transform parent, ChampionDef def, float x, float y, float size)
        {
            Sprite sprite = def.Sprite;
            Image frame = DABUIFactory.CreateImage("Portrait", parent, sprite != null ? new Color(0, 0, 0, 0.3f) : def.UiColor);
            DABUIFactory.PlaceTopLeft(frame.rectTransform, x, y, size, size);

            if (sprite != null)
            {
                Image img = DABUIFactory.CreateImage("Image", frame.transform, Color.white, sprite);
                DABUIFactory.Stretch(img.rectTransform, 2, 2, 2, 2);
            }
            else
            {
                TextMeshProUGUI letter = DABUIFactory.CreateText("Letter", frame.transform, def.LabelCap.Substring(0, 1), size * 0.6f, TextAlignmentOptions.Center, new Color(0, 0, 0, 0.6f));
                letter.fontStyle = FontStyles.Bold;
                DABUIFactory.Stretch(letter.rectTransform);
            }
        }

        #endregion

        #region Display

        /// <summary>
        /// Shows the state of the champion at a specific tick.
        /// </summary>
        public void ShowSnapshot(UnitSnapshot snap)
        {
            if (Champion == null) return;
            ChampionVersion version = Champion.Version;

            // Stats (colored when changed during the battle)
            StatsText.text =
                $"{StatText(ChampionStat.Power, snap.Power, version)}\n" +
                $"{StatText(ChampionStat.Armor, snap.Armor, version)}\n" +
                $"{StatText(ChampionStat.AttackCooldown, snap.AttackCooldown, version)}";

            // Health
            float hpRatio = snap.MaxHp > 0 ? (float)snap.Hp / snap.MaxHp : 0f;
            HpBar.SetValue(hpRatio, $"{snap.Hp} / {snap.MaxHp}");
            HpBar.SetColor(Color.Lerp(DABUIFactory.HpLowColor, DABUIFactory.HpColor, Mathf.Clamp01(hpRatio * 1.5f)) * new Color(0.8f, 0.8f, 0.8f, 1f));

            // Basic attack
            AttackBar.SetValue((float)snap.TicksSinceAttack / Mathf.Max(1, snap.AttackCooldown), $"Attack  {snap.TicksSinceAttack}/{snap.AttackCooldown}");

            // Abilities
            for (int i = 0; i < AbilityBars.Count; i++)
            {
                AbilityRuntime ability = Champion.Abilities[i];
                AbilitySnapshot aSnap = snap.Abilities[i];
                if (aSnap.HasProgress) AbilityBars[i].SetValue((float)aSnap.Current / Mathf.Max(1, aSnap.Max), $"{ability.Def.LabelCap}  {aSnap.Current}/{aSnap.Max}");
                else AbilityBars[i].SetValue(1f, $"{ability.Def.LabelCap}  (passive)");
            }

            DeadOverlay.SetActive(!snap.IsAlive);
            CurrentTargetId = snap.IsAlive ? snap.TargetId : -1;
        }

        private static string StatText(ChampionStat stat, int value, ChampionVersion version)
        {
            int baseValue = version.GetStat(stat);
            string valueText = value.ToString();
            if (value != baseValue)
            {
                bool better = (value > baseValue) == (version.Stats[stat].BetterWhen == BetterWhen.Higher);
                Color c = better ? DABUIFactory.HpColor : DABUIFactory.HpLowColor;
                valueText = $"<color={DABUIFactory.ToHex(c)}>{value}</color> <size=12><color={DABUIFactory.ToHex(DABUIFactory.MutedTextColor)}>({baseValue})</color></size>";
            }
            return $"<color={DABUIFactory.ToHex(DABUIFactory.MutedTextColor)}>{ChampionStats.GetShortLabel(stat)}</color> {valueText}";
        }

        public void SetHighlight(bool active, Color color)
        {
            HoverOutline.effectColor = color;
            HoverOutline.enabled = active;
        }

        public void SetBadge(string text)
        {
            Badge.SetActive(!string.IsNullOrEmpty(text));
            BadgeText.text = text;
        }

        #endregion

        #region Input

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Sandbox.OnSlotLeftClicked(this);
            else if (eventData.button == PointerEventData.InputButton.Right) Sandbox.OnSlotRightClicked(this);
        }

        public void OnPointerEnter(PointerEventData eventData) => Sandbox.OnSlotHoverChanged(this, true);
        public void OnPointerExit(PointerEventData eventData) => Sandbox.OnSlotHoverChanged(this, false);

        #endregion
    }
}
