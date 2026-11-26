using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Test tool to put any champion on any slot of a map and watch the resulting battle tick by tick.
    /// <br/> Every change in placement immediately re-simulates the battle (it is deterministic and cheap), playback then starts at tick 0.
    /// </summary>
    public class UI_DABSandbox : MonoBehaviour
    {
        private DraftAutoBattlerGame Game;
        private PatchState Patch => Game.Patch;

        // Battle state
        private MapDef Map;
        private BattleSetup Setup;
        private BattleRecord Record;

        // Playback state
        private int DisplayedTick;
        private bool IsPlaying;
        private bool IsAnimatingTick;
        private int AnimatingTick;
        private float TickTimer;
        private bool AnimatedFrameApplied;
        private static readonly float[] Speeds = { 0.5f, 1f, 2f, 4f, 10f };
        private int SpeedIndex = 1;
        private float TickDuration => 1f / Speeds[SpeedIndex]; // Base speed: 1 tick per second

        // Interaction state
        private ChampionDef SelectedChampion;
        private UI_DABSlot HoveredSlot;

        // Layout
        private const float TOP_BAR_HEIGHT = 64f;
        private const float BOTTOM_BAR_HEIGHT = 96f;
        private const float LEFT_PANEL_WIDTH = 270f;
        private const float RIGHT_PANEL_WIDTH = 390f;
        private const float GAP = 8f;

        // Elements
        private RectTransform Root;
        private RectTransform Field;
        private RectTransform LinesLayer;
        private RectTransform UnitsLayer;
        private RectTransform EffectsLayer;
        private TextMeshProUGUI MapLabel;
        private TextMeshProUGUI MapDescriptionText;
        private TextMeshProUGUI TickText;
        private TextMeshProUGUI ResultText;
        private TextMeshProUGUI DetailsText;
        private TextMeshProUGUI LogText;
        private TextMeshProUGUI SuddenDeathBanner;
        private TextMeshProUGUI PlayButtonLabel;
        private readonly List<Button> SpeedButtons = new List<Button>();
        private readonly Dictionary<ChampionDef, Outline> ChampionButtonOutlines = new Dictionary<ChampionDef, Outline>();

        private UI_DABSlot[][] Slots;
        private UI_DABNexus[] NexusViews;
        private Image[][] TargetLines;

        #region Init

        public void Init(DraftAutoBattlerGame game)
        {
            Game = game;
            Root = (RectTransform)transform;

            BuildLayout();

            // Start with an example placement so there is something to watch immediately
            Map = MapDefOf.Focus;
            Setup = new BattleSetup(Map);
            Setup.Set(BattleSide.Blue, 0, Patch.Get(ChampionDefOf.Needle));
            Setup.Set(BattleSide.Blue, 1, Patch.Get(ChampionDefOf.Maul));
            Setup.Set(BattleSide.Red, 0, Patch.Get(ChampionDefOf.Needle));
            Setup.Set(BattleSide.Red, 1, Patch.Get(ChampionDefOf.Bastion));
            SelectChampion(ChampionDefOf.Colossus);
            RebuildField();
            RebuildRecord();
        }

        private void BuildLayout()
        {
            Image bg = DABUIFactory.CreateImage("Background", Root, DABUIFactory.BackgroundColor);
            DABUIFactory.Stretch(bg.rectTransform);

            BuildTopBar();
            BuildChampionPanel();
            BuildRightPanel();
            BuildBottomBar();
            BuildField();
        }

        private void BuildTopBar()
        {
            Image bar = DABUIFactory.CreateImage("TopBar", Root, DABUIFactory.PanelColor);
            RectTransform rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, TOP_BAR_HEIGHT);
            DABUIFactory.AddHorizontalLayout(bar.gameObject, 8, 10);

            TextMeshProUGUI title = DABUIFactory.CreateText("Title", rt, "<b>Draft Auto-Battler</b>  <size=16><color=#9aa>Sandbox</color></size>", 26, TextAlignmentOptions.Left);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            DABUIFactory.SetLayoutSize(title.gameObject, 330, -1);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("PrevMap", rt, "<", () => CycleMap(-1), 24).gameObject, 44, -1);
            MapLabel = DABUIFactory.CreateText("MapLabel", rt, "", 22, TextAlignmentOptions.Center);
            DABUIFactory.SetLayoutSize(MapLabel.gameObject, 210, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("NextMap", rt, ">", () => CycleMap(1), 24).gameObject, 44, -1);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateRect("Spacer", rt).gameObject, 20, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("Random", rt, "Random", RandomizePlacements).gameObject, 110, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("MirrorBlue", rt, "Mirror Blue", MirrorBlueToRed).gameObject, 130, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("Swap", rt, "Swap Sides", SwapSides).gameObject, 130, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("Clear", rt, "Clear", ClearPlacements).gameObject, 90, -1);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateRect("Spacer", rt).gameObject, 20, -1);
            MapDescriptionText = DABUIFactory.CreateText("MapDescription", rt, "", 15, TextAlignmentOptions.Left, DABUIFactory.MutedTextColor);
            DABUIFactory.SetLayoutSize(MapDescriptionText.gameObject, 200, -1, flexibleWidth: 1);
        }

        private void BuildChampionPanel()
        {
            Image panel = DABUIFactory.CreateImage("ChampionPanel", Root, DABUIFactory.PanelColor);
            RectTransform rt = panel.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = new Vector2(GAP, BOTTOM_BAR_HEIGHT + GAP);
            rt.offsetMax = new Vector2(GAP + LEFT_PANEL_WIDTH, -TOP_BAR_HEIGHT - GAP);
            DABUIFactory.AddVerticalLayout(panel.gameObject, 8, 10);

            TextMeshProUGUI header = DABUIFactory.CreateText("Header", rt, "<b>Champions</b>", 22);
            DABUIFactory.SetLayoutSize(header.gameObject, -1, 30);
            TextMeshProUGUI help = DABUIFactory.CreateText("Help", rt, "Select a champion, then left click a slot to place it. Right click a slot to clear it.", 14, TextAlignmentOptions.TopLeft, DABUIFactory.MutedTextColor);
            DABUIFactory.SetLayoutSize(help.gameObject, -1, 40);

            foreach (ChampionDef def in DefDatabase<ChampionDef>.AllDefs)
            {
                ChampionDef champion = def;
                Button button = DABUIFactory.CreateButton("Champion_" + def.DefName, rt, "", () => SelectChampion(champion));
                DABUIFactory.SetLayoutSize(button.gameObject, -1, 86);
                Destroy(DABUIFactory.GetButtonLabel(button).gameObject);

                UI_DABSlot.CreatePortrait(button.transform, def, 7, 7, 72);
                ChampionVersion v = Patch.Get(def);
                string text = $"<b>{def.LabelCap}</b>  <size=13><color=#9aa>{def.Archetype}</color></size>\n" +
                    $"<size=14>HP {v.GetStat(ChampionStat.MaxHp)}   PWR {v.GetStat(ChampionStat.Power)}\nARM {v.GetStat(ChampionStat.Armor)}   ACD {v.GetStat(ChampionStat.AttackCooldown)}\n" +
                    $"<color=#9aa>{string.Join(", ", v.Abilities.Select(a => a.Def.LabelCap))}</color></size>";
                TextMeshProUGUI label = DABUIFactory.CreateText("Text", button.transform, text, 18);
                DABUIFactory.PlaceTopLeft(label.rectTransform, 88, 5, LEFT_PANEL_WIDTH - 20 - 92, 78);

                Outline outline = button.gameObject.AddComponent<Outline>();
                outline.effectColor = DABUIFactory.SelectedColor;
                outline.effectDistance = new Vector2(3, -3);
                outline.enabled = false;
                ChampionButtonOutlines.Add(def, outline);
            }
        }

        private void BuildRightPanel()
        {
            Image panel = DABUIFactory.CreateImage("RightPanel", Root, DABUIFactory.PanelColor);
            RectTransform rt = panel.rectTransform;
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-GAP - RIGHT_PANEL_WIDTH, BOTTOM_BAR_HEIGHT + GAP);
            rt.offsetMax = new Vector2(-GAP, -TOP_BAR_HEIGHT - GAP);

            // Details (top half)
            RectTransform details = DABUIFactory.CreateRect("Details", rt);
            details.anchorMin = new Vector2(0, 0.52f);
            details.anchorMax = new Vector2(1, 1);
            details.offsetMin = new Vector2(12, 0);
            details.offsetMax = new Vector2(-12, -10);
            DetailsText = DABUIFactory.CreateText("Text", details, "", 16);
            DABUIFactory.Stretch(DetailsText.rectTransform);
            DetailsText.overflowMode = TextOverflowModes.Truncate;

            Image separator = DABUIFactory.CreateImage("Separator", rt, new Color(1, 1, 1, 0.1f));
            separator.rectTransform.anchorMin = new Vector2(0, 0.5f);
            separator.rectTransform.anchorMax = new Vector2(1, 0.5f);
            separator.rectTransform.sizeDelta = new Vector2(-24, 2);

            // Tick log (bottom half)
            RectTransform log = DABUIFactory.CreateRect("Log", rt);
            log.anchorMin = new Vector2(0, 0);
            log.anchorMax = new Vector2(1, 0.48f);
            log.offsetMin = new Vector2(12, 10);
            log.offsetMax = new Vector2(-12, 0);
            LogText = DABUIFactory.CreateText("Text", log, "", 14);
            DABUIFactory.Stretch(LogText.rectTransform);
            LogText.overflowMode = TextOverflowModes.Truncate;
        }

        private void BuildBottomBar()
        {
            Image bar = DABUIFactory.CreateImage("BottomBar", Root, DABUIFactory.PanelColor);
            RectTransform rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, BOTTOM_BAR_HEIGHT);
            HorizontalLayoutGroup layout = DABUIFactory.AddHorizontalLayout(bar.gameObject, 8, 18);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("ToStart", rt, "|<", () => JumpToTick(0), 22).gameObject, 56, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("StepBack", rt, "<", StepBackward, 22).gameObject, 56, -1);
            Button play = DABUIFactory.CreateButton("Play", rt, "Play", TogglePlay, 22);
            PlayButtonLabel = DABUIFactory.GetButtonLabel(play);
            DABUIFactory.SetLayoutSize(play.gameObject, 120, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("StepForward", rt, ">", StepForward, 22).gameObject, 56, -1);
            DABUIFactory.SetLayoutSize(DABUIFactory.CreateButton("ToEnd", rt, ">|", () => JumpToTick(Record.LastTick), 22).gameObject, 56, -1);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateRect("Spacer", rt).gameObject, 24, -1);
            for (int i = 0; i < Speeds.Length; i++)
            {
                int speedIndex = i;
                Button speedButton = DABUIFactory.CreateButton("Speed" + i, rt, Speeds[i] + "x", () => SetSpeed(speedIndex), 18);
                DABUIFactory.SetLayoutSize(speedButton.gameObject, 64, -1);
                speedButton.gameObject.AddComponent<Outline>().effectColor = DABUIFactory.SelectedColor;
                SpeedButtons.Add(speedButton);
            }
            SetSpeed(SpeedIndex);

            DABUIFactory.SetLayoutSize(DABUIFactory.CreateRect("Spacer", rt).gameObject, 24, -1);
            TickText = DABUIFactory.CreateText("Tick", rt, "", 24, TextAlignmentOptions.Left);
            TickText.textWrappingMode = TextWrappingModes.NoWrap;
            DABUIFactory.SetLayoutSize(TickText.gameObject, 260, -1);

            ResultText = DABUIFactory.CreateText("Result", rt, "", 24, TextAlignmentOptions.Left);
            DABUIFactory.SetLayoutSize(ResultText.gameObject, 300, -1, flexibleWidth: 1);

            TextMeshProUGUI keys = DABUIFactory.CreateText("Keys", rt, "Space: play/pause\nLeft/Right: step", 14, TextAlignmentOptions.Right, DABUIFactory.MutedTextColor);
            DABUIFactory.SetLayoutSize(keys.gameObject, 170, -1);
        }

        private void BuildField()
        {
            Image fieldBg = DABUIFactory.CreateImage("Field", Root, DABUIFactory.FieldColor);
            Field = fieldBg.rectTransform;
            Field.anchorMin = Vector2.zero;
            Field.anchorMax = Vector2.one;
            Field.offsetMin = new Vector2(LEFT_PANEL_WIDTH + 2 * GAP, BOTTOM_BAR_HEIGHT + GAP);
            Field.offsetMax = new Vector2(-RIGHT_PANEL_WIDTH - 2 * GAP, -TOP_BAR_HEIGHT - GAP);

            // Side tint and center line
            Image blueHalf = DABUIFactory.CreateImage("BlueHalf", Field, new Color(DABUIFactory.BlueColor.r, DABUIFactory.BlueColor.g, DABUIFactory.BlueColor.b, 0.04f));
            blueHalf.rectTransform.anchorMin = Vector2.zero;
            blueHalf.rectTransform.anchorMax = new Vector2(0.5f, 1);
            blueHalf.rectTransform.offsetMin = blueHalf.rectTransform.offsetMax = Vector2.zero;
            Image redHalf = DABUIFactory.CreateImage("RedHalf", Field, new Color(DABUIFactory.RedColor.r, DABUIFactory.RedColor.g, DABUIFactory.RedColor.b, 0.04f));
            redHalf.rectTransform.anchorMin = new Vector2(0.5f, 0);
            redHalf.rectTransform.anchorMax = Vector2.one;
            redHalf.rectTransform.offsetMin = redHalf.rectTransform.offsetMax = Vector2.zero;
            Image centerLine = DABUIFactory.CreateImage("CenterLine", Field, new Color(1, 1, 1, 0.08f));
            centerLine.rectTransform.anchorMin = new Vector2(0.5f, 0);
            centerLine.rectTransform.anchorMax = new Vector2(0.5f, 1);
            centerLine.rectTransform.sizeDelta = new Vector2(2, 0);

            LinesLayer = DABUIFactory.CreateRect("Lines", Field);
            DABUIFactory.Stretch(LinesLayer);
            UnitsLayer = DABUIFactory.CreateRect("Units", Field);
            DABUIFactory.Stretch(UnitsLayer);
            EffectsLayer = DABUIFactory.CreateRect("Effects", Field);
            DABUIFactory.Stretch(EffectsLayer);

            SuddenDeathBanner = DABUIFactory.CreateText("SuddenDeath", Field, "SUDDEN DEATH", 26, TextAlignmentOptions.Top, new Color(0.85f, 0.3f, 0.9f));
            SuddenDeathBanner.fontStyle = FontStyles.Bold;
            SuddenDeathBanner.rectTransform.anchorMin = new Vector2(0, 1);
            SuddenDeathBanner.rectTransform.anchorMax = new Vector2(1, 1);
            SuddenDeathBanner.rectTransform.pivot = new Vector2(0.5f, 1);
            SuddenDeathBanner.rectTransform.anchoredPosition = new Vector2(0, -6);
            SuddenDeathBanner.rectTransform.sizeDelta = new Vector2(0, 60);
            SuddenDeathBanner.gameObject.SetActive(false);
        }

        /// <summary>
        /// Recreates all slot and nexus views for the current map.
        /// </summary>
        private void RebuildField()
        {
            HoveredSlot = null;
            foreach (Transform t in UnitsLayer) Destroy(t.gameObject);
            foreach (Transform t in LinesLayer) Destroy(t.gameObject);
            ClearEffects();

            Slots = new UI_DABSlot[2][];
            TargetLines = new Image[2][];
            NexusViews = new UI_DABNexus[2];

            foreach (BattleSide side in new[] { BattleSide.Blue, BattleSide.Red })
            {
                int s = (int)side;
                Slots[s] = new UI_DABSlot[Map.SlotsPerSide];
                TargetLines[s] = new Image[Map.SlotsPerSide];

                for (int i = 0; i < Map.SlotsPerSide; i++)
                {
                    MapSlotDef slotDef = Map.Slots[i];
                    RectTransform slotRt = DABUIFactory.CreateRect($"Slot_{Map.GetSlotLabel(side, i)}", UnitsLayer);
                    UI_DABSlot slot = slotRt.gameObject.AddComponent<UI_DABSlot>();
                    slot.Init(this, side, i, Map.GetSlotLabel(side, i));
                    // Display only: red is mirrored horizontally (gameplay symmetry is defined by slot ids)
                    float x = side == BattleSide.Blue ? slotDef.DisplayX : 1f - slotDef.DisplayX;
                    DABUIFactory.PlaceNormalized(slotRt, new Vector2(x, 1f - slotDef.DisplayY), slotRt.sizeDelta);
                    Slots[s][i] = slot;

                    Image line = DABUIFactory.CreateImage($"TargetLine_{Map.GetSlotLabel(side, i)}", LinesLayer, new Color(DABUIFactory.SideColor(side).r, DABUIFactory.SideColor(side).g, DABUIFactory.SideColor(side).b, 0.45f));
                    line.gameObject.SetActive(false);
                    TargetLines[s][i] = line;
                }

                RectTransform nexusRt = DABUIFactory.CreateRect($"Nexus_{side}", UnitsLayer);
                UI_DABNexus nexus = nexusRt.gameObject.AddComponent<UI_DABNexus>();
                nexus.Init(side);
                DABUIFactory.PlaceNormalized(nexusRt, new Vector2(side == BattleSide.Blue ? 0.05f : 0.95f, 0.5f), new Vector2(UI_DABNexus.WIDTH, UI_DABNexus.HEIGHT));
                NexusViews[s] = nexus;
            }

            MapLabel.text = $"<b>{Map.LabelCap}</b> <size=15><color=#9aa>({Map.SlotsPerSide}v{Map.SlotsPerSide})</color></size>";
            MapDescriptionText.text = Map.Description;
        }

        #endregion

        #region Battle

        /// <summary>
        /// Simulates the battle for the current setup and shows tick 0.
        /// </summary>
        private void RebuildRecord()
        {
            Record = BattleRecord.Simulate(Setup);

            foreach (BattleSide side in new[] { BattleSide.Blue, BattleSide.Red })
            {
                for (int i = 0; i < Map.SlotsPerSide; i++)
                {
                    UI_DABSlot slot = Slots[(int)side][i];
                    slot.SetChampion(Record.Battle.GetChampion(side, i));
                    slot.Rect.sizeDelta = new Vector2(UI_DABSlot.WIDTH, slot.Rect.sizeDelta.y);
                }
                NexusViews[(int)side].SetNexus(Record.Battle.GetNexus(side));
            }

            IsPlaying = false;
            JumpToTick(0);
            RefreshDetails();
        }

        private void JumpToTick(int tick)
        {
            if (Record == null) return;
            ClearEffects();
            IsAnimatingTick = false;
            ShowFrame(Mathf.Clamp(tick, 0, Record.LastTick), animate: false);
        }

        /// <summary>
        /// Shows the state at the end of the given tick. If animate is true, also spawns damage numbers etc.
        /// </summary>
        private void ShowFrame(int tick, bool animate)
        {
            DisplayedTick = tick;
            BattleFrame frame = Record.Frames[tick];

            foreach (UI_DABSlot slot in Slots.SelectMany(s => s))
                if (slot.Champion != null) slot.ShowSnapshot(frame.Units[slot.Champion.Id]);
            foreach (UI_DABNexus nexus in NexusViews)
                nexus.ShowSnapshot(frame.Units[nexus.Nexus.Id]);

            TickText.text = $"Tick <b>{tick}</b> / {Record.LastTick}";
            SuddenDeathBanner.gameObject.SetActive(tick >= DABRules.SUDDEN_DEATH_START_TICK);
            SuddenDeathBanner.text = $"SUDDEN DEATH  <size=18>({DABRules.GetSuddenDeathDamage(Mathf.Max(tick, DABRules.SUDDEN_DEATH_START_TICK))} true dmg / tick)</size>";

            if (tick == Record.LastTick)
            {
                BattleResult result = Record.Result;
                Color c = result.IsDraw ? DABUIFactory.TextColor : DABUIFactory.SideColor(result.Winner);
                ResultText.text = $"<color={DABUIFactory.ToHex(c)}><b>{(result.IsDraw ? "DRAW" : result.Winner.Label().ToUpper() + " WINS")}</b></color> <size=16><color=#9aa>{result}</color></size>";
            }
            else ResultText.text = "";

            UpdateLog(frame);
            UpdatePlayButton();
            if (HoveredSlot != null) RefreshDetails();
            if (animate) SpawnImpactVisuals(frame);
        }

        private void UpdateLog(BattleFrame frame)
        {
            string text = $"<b>Tick {frame.Tick}</b>";
            if (frame.Tick == 0) text += "\n<color=#9aa>Battle start. Basic attacks fire on tick = attack cooldown, active abilities on tick = ability cooldown.</color>";
            const int maxLines = 26;
            int lines = 0;
            foreach (BattleEvent e in frame.Events)
            {
                if (lines++ >= maxLines)
                {
                    text += $"\n<color=#9aa>... {frame.Events.Count - maxLines} more</color>";
                    break;
                }
                BattleUnit source = e switch
                {
                    DamageEvent d => d.Source ?? d.Target,
                    HealEvent h => h.Source,
                    AbilityTriggeredEvent a => a.Caster,
                    StatChangeEvent s => s.Target,
                    DeathEvent de => de.Unit,
                    _ => null
                };
                Color c = source != null ? DABUIFactory.SideColor(source.Side) : DABUIFactory.TextColor;
                if (e is DeathEvent) c = DABUIFactory.HpLowColor;
                text += $"\n<color={DABUIFactory.ToHex(c * new Color(0.9f, 0.9f, 0.9f, 1f))}>{e.GetLogText()}</color>";
            }
            if (frame.Tick > 0 && frame.Events.Count == 0) text += "\n<color=#9aa>Nothing happened.</color>";
            LogText.text = text;
        }

        #endregion

        #region Playback

        private void Update()
        {
            HandleKeyboard();
            if (Record == null) return;

            if (IsAnimatingTick)
            {
                TickTimer += Time.deltaTime;
                // State changes become visible when projectiles arrive (half of the tick)
                if (!AnimatedFrameApplied && TickTimer >= TickDuration * 0.5f)
                {
                    AnimatedFrameApplied = true;
                    ShowFrame(AnimatingTick, animate: true);
                }
                if (TickTimer >= TickDuration) IsAnimatingTick = false;
            }

            if (!IsAnimatingTick && IsPlaying)
            {
                if (DisplayedTick < Record.LastTick) BeginTickAnimation(DisplayedTick + 1);
                else
                {
                    IsPlaying = false;
                    UpdatePlayButton();
                }
            }

            UpdateTargetLines();
        }

        private void HandleKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.Space)) TogglePlay();
            if (Input.GetKeyDown(KeyCode.RightArrow)) StepForward();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) StepBackward();
            if (Input.GetKeyDown(KeyCode.Home)) JumpToTick(0);
            if (Input.GetKeyDown(KeyCode.End)) JumpToTick(Record.LastTick);
        }

        private void TogglePlay()
        {
            if (Record == null) return;
            if (!IsPlaying && DisplayedTick >= Record.LastTick) JumpToTick(0); // Restart
            IsPlaying = !IsPlaying;
            UpdatePlayButton();
        }

        private void StepForward()
        {
            IsPlaying = false;
            if (IsAnimatingTick)
            {
                // Finish the current tick instantly
                ClearEffects();
                IsAnimatingTick = false;
                ShowFrame(AnimatingTick, animate: false);
                return;
            }
            if (DisplayedTick < Record.LastTick) BeginTickAnimation(DisplayedTick + 1);
            UpdatePlayButton();
        }

        private void StepBackward()
        {
            IsPlaying = false;
            int target = IsAnimatingTick && !AnimatedFrameApplied ? DisplayedTick : DisplayedTick - 1;
            JumpToTick(target);
        }

        private void SetSpeed(int index)
        {
            SpeedIndex = index;
            for (int i = 0; i < SpeedButtons.Count; i++)
                SpeedButtons[i].GetComponent<Outline>().enabled = i == index;
        }

        private void UpdatePlayButton()
        {
            if (PlayButtonLabel != null) PlayButtonLabel.text = IsPlaying ? "Pause" : "Play";
        }

        /// <summary>
        /// Starts the animation of a tick: projectiles and ability popups. The new state is applied halfway through.
        /// </summary>
        private void BeginTickAnimation(int tick)
        {
            IsAnimatingTick = true;
            AnimatingTick = tick;
            TickTimer = 0f;
            AnimatedFrameApplied = false;

            BattleFrame frame = Record.Frames[tick];
            float travelTime = TickDuration * 0.5f;

            foreach (BattleEvent e in frame.Events)
            {
                if (e is DamageEvent dmg && dmg.Source != null)
                {
                    Vector2 from = GetUnitPosition(dmg.Source);
                    Vector2 to = GetUnitPosition(dmg.Target);
                    Sprite sprite;
                    Color color;
                    float size;
                    if (dmg.Ability != null && !dmg.IsBasicAttack)
                    {
                        sprite = dmg.Ability.ProjectileSprite;
                        color = dmg.Ability.UiColor;
                        size = 12;
                    }
                    else
                    {
                        ChampionDef sourceDef = (dmg.Source as BattleChampion)?.Def;
                        sprite = sourceDef?.ProjectileSprite;
                        color = Color.Lerp(DABUIFactory.SideColor(dmg.Source.Side), Color.white, 0.25f);
                        size = 18;
                    }
                    UI_DABProjectile.Spawn(EffectsLayer, from, to, travelTime, sprite, color, sprite != null ? size * 2f : size);
                }
                else if (e is AbilityTriggeredEvent cast && cast.Ability.ShowTriggerPopup)
                {
                    Vector2 pos = GetUnitPosition(cast.Caster) + new Vector2(0, 70);
                    UI_DABFloatingText.Spawn(EffectsLayer, pos, cast.Ability.LabelCap + "!", cast.Ability.UiColor, 22, Mathf.Max(0.4f, TickDuration * 1.2f), 25f);
                }
            }
        }

        /// <summary>
        /// Damage/heal numbers, dodges, stat changes and overkill when the state of a tick is applied.
        /// </summary>
        private void SpawnImpactVisuals(BattleFrame frame)
        {
            Dictionary<BattleUnit, int> stackCount = new Dictionary<BattleUnit, int>();
            float duration = Mathf.Max(0.45f, TickDuration * 1.1f);

            Vector2 NextPosition(BattleUnit unit)
            {
                stackCount.TryGetValue(unit, out int n);
                stackCount[unit] = n + 1;
                float xOffset = ((n % 3) - 1) * 44f;
                float yOffset = 10f + (n / 3) * 24f;
                return GetUnitPosition(unit) + new Vector2(xOffset, yOffset);
            }

            foreach (BattleEvent e in frame.Events)
            {
                switch (e)
                {
                    case DamageEvent dmg:
                        if (dmg.Dodged)
                            UI_DABFloatingText.Spawn(EffectsLayer, NextPosition(dmg.Target), "dodge", new Color(0.5f, 0.9f, 1f), 20, duration);
                        else
                        {
                            Color c = dmg.Source == null ? new Color(0.85f, 0.35f, 0.95f) : (dmg.Ability != null ? dmg.Ability.UiColor : new Color(1f, 0.45f, 0.4f));
                            UI_DABFloatingText.Spawn(EffectsLayer, NextPosition(dmg.Target), "-" + dmg.Amount, c, dmg.IsBasicAttack ? 26 : 20, duration);
                        }
                        break;

                    case HealEvent heal:
                        UI_DABFloatingText.Spawn(EffectsLayer, NextPosition(heal.Target), "+" + heal.Amount, DABUIFactory.HpColor, 24, duration);
                        break;

                    case StatChangeEvent stat:
                        string statText = $"{(stat.Amount >= 0 ? "+" : "")}{stat.Amount} {ChampionStats.GetShortLabel(stat.Stat)}";
                        UI_DABFloatingText.Spawn(EffectsLayer, GetUnitPosition(stat.Target) + new Vector2(0, -40), statText, stat.Ability != null ? stat.Ability.UiColor : DABUIFactory.TextColor, 18, duration, 20f);
                        break;

                    case DeathEvent death:
                        if (death.Overkill > 0)
                            UI_DABFloatingText.Spawn(EffectsLayer, GetUnitPosition(death.Unit) + new Vector2(0, -15), $"OVERKILL {death.Overkill}", new Color(0.95f, 0.4f, 0.95f), 24, duration * 1.6f, 30f);
                        break;
                }
            }
        }

        private void ClearEffects()
        {
            if (EffectsLayer == null) return;
            foreach (Transform t in EffectsLayer) Destroy(t.gameObject);
        }

        private RectTransform GetUnitRect(BattleUnit unit)
        {
            if (unit is BattleChampion c) return Slots[(int)c.Side][c.SlotIndex].Rect;
            return NexusViews[(int)unit.Side].Rect;
        }

        private Vector2 GetUnitPosition(BattleUnit unit) => DABUIFactory.GetLocalCenter(EffectsLayer, GetUnitRect(unit));

        /// <summary>
        /// Draws a line from every living champion to the unit it currently attacks.
        /// </summary>
        private void UpdateTargetLines()
        {
            if (Slots == null) return;
            foreach (BattleSide side in new[] { BattleSide.Blue, BattleSide.Red })
            {
                for (int i = 0; i < Map.SlotsPerSide; i++)
                {
                    UI_DABSlot slot = Slots[(int)side][i];
                    Image line = TargetLines[(int)side][i];
                    bool show = slot.Champion != null && slot.CurrentTargetId >= 0;
                    line.gameObject.SetActive(show);
                    if (!show) continue;

                    BattleUnit target = Record.Battle.GetUnit(slot.CurrentTargetId);
                    Vector2 from = DABUIFactory.GetLocalCenter(LinesLayer, slot.Rect);
                    Vector2 to = DABUIFactory.GetLocalCenter(LinesLayer, GetUnitRect(target));
                    // Slight offset per side so lines between two champions attacking each other don't overlap
                    Vector2 normal = new Vector2(-(to - from).y, (to - from).x).normalized * 5f;
                    DABUIFactory.SetLine(line.rectTransform, from + normal, to + normal, 3f);
                }
            }
        }

        #endregion

        #region Placement

        private void SelectChampion(ChampionDef def)
        {
            SelectedChampion = def;
            foreach (var kv in ChampionButtonOutlines) kv.Value.enabled = kv.Key == def;
        }

        public void OnSlotLeftClicked(UI_DABSlot slot)
        {
            if (SelectedChampion == null) return;
            Setup.Set(slot.Side, slot.SlotIndex, Patch.Get(SelectedChampion));
            RebuildRecord();
        }

        public void OnSlotRightClicked(UI_DABSlot slot)
        {
            Setup.Set(slot.Side, slot.SlotIndex, null);
            RebuildRecord();
        }

        private void CycleMap(int direction)
        {
            List<MapDef> maps = DefDatabase<MapDef>.AllDefs;
            int index = (maps.IndexOf(Map) + direction + maps.Count) % maps.Count;

            // Keep placements of slots that also exist on the new map
            MapDef newMap = maps[index];
            BattleSetup newSetup = new BattleSetup(newMap);
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Mathf.Min(Map.SlotsPerSide, newMap.SlotsPerSide); i++)
                    newSetup.Set((BattleSide)s, i, Setup.Get((BattleSide)s, i));

            Map = newMap;
            Setup = newSetup;
            RebuildField();
            RebuildRecord();
        }

        private void RandomizePlacements()
        {
            List<ChampionVersion> all = Patch.AllChampions;
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Map.SlotsPerSide; i++)
                    Setup.Set((BattleSide)s, i, all[Random.Range(0, all.Count)]);
            RebuildRecord();
        }

        private void MirrorBlueToRed()
        {
            for (int i = 0; i < Map.SlotsPerSide; i++) Setup.Set(BattleSide.Red, i, Setup.Get(BattleSide.Blue, i));
            RebuildRecord();
        }

        private void SwapSides()
        {
            for (int i = 0; i < Map.SlotsPerSide; i++)
            {
                ChampionVersion blue = Setup.Get(BattleSide.Blue, i);
                Setup.Set(BattleSide.Blue, i, Setup.Get(BattleSide.Red, i));
                Setup.Set(BattleSide.Red, i, blue);
            }
            RebuildRecord();
        }

        private void ClearPlacements()
        {
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < Map.SlotsPerSide; i++)
                    Setup.Set((BattleSide)s, i, null);
            RebuildRecord();
        }

        #endregion

        #region Hover / details

        public void OnSlotHoverChanged(UI_DABSlot slot, bool hovered)
        {
            if (hovered) HoveredSlot = slot;
            else if (HoveredSlot == slot) HoveredSlot = null;
            RefreshDetails();
        }

        /// <summary>
        /// Updates the details panel and the path badges for the hovered slot.
        /// </summary>
        private void RefreshDetails()
        {
            // Clear highlights
            foreach (UI_DABSlot s in Slots.SelectMany(x => x))
            {
                s.SetBadge(null);
                s.SetHighlight(false, Color.white);
            }
            foreach (UI_DABNexus n in NexusViews) n.SetBadge(null);

            if (HoveredSlot == null)
            {
                DetailsText.text =
                    $"<b><size=22>Map: {Map.LabelCap}</size></b>\n{Map.Description}\n\n" +
                    $"<color=#9aa>Each champion attacks the first living enemy on its path, then the enemy nexus. Hover a slot to see its path and details.\n\n" +
                    $"Damage = power - armor (min 1). Everything in a tick resolves simultaneously. Sudden death starts at tick {DABRules.SUDDEN_DEATH_START_TICK}.</color>";
                return;
            }

            UI_DABSlot slot = HoveredSlot;
            slot.SetHighlight(true, DABUIFactory.SelectedColor);
            BattleSide enemy = slot.Side.Opponent();

            // Path badges (empty slots are skipped, the nexus is always last)
            List<string> pathLabels = new List<string>();
            int order = 1;
            foreach (int targetIndex in Map.Slots[slot.SlotIndex].PathIndices)
            {
                if (Setup.Get(enemy, targetIndex) == null) continue;
                Slots[(int)enemy][targetIndex].SetBadge(order.ToString());
                pathLabels.Add(Map.GetSlotLabel(enemy, targetIndex));
                order++;
            }
            NexusViews[(int)enemy].SetBadge(order.ToString());
            pathLabels.Add("Nexus");
            string pathText = $"<color=#9aa>Path:</color> {string.Join(" -> ", pathLabels)}";

            if (slot.Champion == null)
            {
                DetailsText.text = $"<b><size=22>{slot.SlotLabel}</size></b>  <color=#9aa>(empty)</color>\n{pathText}\n\n<color=#9aa>Left click to place {(SelectedChampion != null ? SelectedChampion.LabelCap : "the selected champion")}.</color>";
                return;
            }

            BattleChampion champion = slot.Champion;
            ChampionVersion v = champion.Version;
            UnitSnapshot snap = Record.Frames[DisplayedTick].Units[champion.Id];
            string text =
                $"<b><size=22>{slot.SlotLabel} {champion.Def.LabelCap}</size></b>  <color=#9aa>{champion.Def.Archetype}</color>\n" +
                $"<color=#9aa>{champion.Def.Description}</color>\n" +
                $"{pathText}\n\n" +
                $"HP {snap.Hp}/{snap.MaxHp}   PWR {snap.Power}   ARM {snap.Armor}   ACD {snap.AttackCooldown}\n" +
                $"<color=#9aa>Base: HP {v.GetStat(ChampionStat.MaxHp)}   PWR {v.GetStat(ChampionStat.Power)}   ARM {v.GetStat(ChampionStat.Armor)}   ACD {v.GetStat(ChampionStat.AttackCooldown)}</color>\n";

            foreach (AbilityVersion ability in v.Abilities)
            {
                string type = ability.Def.Kind == AbilityKind.Active ? $"Active, CD {ability.GetValue(AbilityTunables.Cooldown)}" : "Passive";
                text += $"\n<color={DABUIFactory.ToHex(ability.Def.UiColor)}><b>{ability.Def.LabelCap}</b></color> <color=#9aa>({type}{(ability.Def.IsGeneric ? ", generic" : "")})</color>\n{ability.GetDescription()}\n";
            }
            DetailsText.text = text;
        }

        #endregion
    }
}
