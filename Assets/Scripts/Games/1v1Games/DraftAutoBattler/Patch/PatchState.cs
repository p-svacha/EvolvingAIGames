using System.Collections.Generic;
using System.Linq;

namespace DraftAutoBattler
{
    /// <summary>
    /// The state of all champions at a specific patch.
    /// <br/> Patch 0 is created from the champion defs. Later, the patch system creates a new PatchState by cloning the previous one and rolling changes.
    /// <br/> Future: global bans and the generic ability pool belong here too.
    /// </summary>
    public class PatchState
    {
        public int PatchNumber { get; private set; }
        public Dictionary<ChampionDef, ChampionVersion> Champions { get; private set; }

        private PatchState() { }

        /// <summary>
        /// Creates the initial patch with all champions at their base values.
        /// </summary>
        public static PatchState CreateBasePatch()
        {
            return new PatchState()
            {
                PatchNumber = 0,
                Champions = DefDatabase<ChampionDef>.AllDefs.ToDictionary(d => d, d => new ChampionVersion(d)),
            };
        }

        public ChampionVersion Get(ChampionDef def) => Champions[def];

        public List<ChampionVersion> AllChampions => Champions.Values.ToList();

        /// <summary>
        /// Creates a deep copy as the base for the next patch.
        /// </summary>
        public PatchState CreateNextPatch()
        {
            return new PatchState()
            {
                PatchNumber = PatchNumber + 1,
                Champions = Champions.ToDictionary(kv => kv.Key, kv => kv.Value.Clone()),
            };
        }
    }
}
