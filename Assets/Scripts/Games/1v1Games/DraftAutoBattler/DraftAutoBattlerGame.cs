using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DraftAutoBattler
{
    /// <summary>
    /// Entry point of the Draft Auto-Battler. Loads all defs, creates the base patch and builds the UI in code.
    /// <br/> Only needs to be put on an empty GameObject in a scene (see Scenes/DraftAutoBattler.unity).
    /// <br/> The battle simulation itself (Battle, BattleRecord) is pure C# and has no dependency on this class, so it can later
    /// be driven by a VersusSimulationModel / Match for AI training, a draft phase or a series.
    /// </summary>
    public class DraftAutoBattlerGame : MonoBehaviour
    {
        public PatchState Patch { get; private set; }
        public UI_DABSandbox Sandbox { get; private set; }

        private void Start()
        {
            LoadDefs();
            Patch = PatchState.CreateBasePatch();
            BuildUI();
        }

        /// <summary>
        /// Loads all Draft Auto-Battler defs into the def databases.
        /// </summary>
        public static void LoadDefs()
        {
            DefDatabaseRegistry.ClearAllDatabases();

            DefDatabase<AbilityDef>.AddDefs(AbilityDefs.Defs);
            DefDatabase<ChampionDef>.AddDefs(ChampionDefs.Defs);
            DefDatabase<MapDef>.AddDefs(MapDefs.Defs);

            DefDatabaseRegistry.ResolveAllReferences();
            DefDatabaseRegistry.OnLoadingDone();
        }

        private void BuildUI()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            GameObject canvasObject = new GameObject("DraftAutoBattler Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = DABUIFactory.CreateRect("Sandbox", canvasObject.transform);
            DABUIFactory.Stretch(root);
            Sandbox = root.gameObject.AddComponent<UI_DABSandbox>();
            Sandbox.Init(this);
        }
    }
}
