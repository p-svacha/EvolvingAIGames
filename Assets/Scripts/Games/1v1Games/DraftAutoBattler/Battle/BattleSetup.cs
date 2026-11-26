using System.Linq;

namespace DraftAutoBattler
{
    /// <summary>
    /// All inputs of a battle: map + champions on slots (with their exact patch stats).
    /// <br/> Map + placements + current patch = one fixed outcome. A BattleSetup is therefore also a complete replay.
    /// </summary>
    public class BattleSetup
    {
        public MapDef Map { get; private set; }

        /// <summary>
        /// Placements[side][slotIndex]. Null = empty slot.
        /// </summary>
        public ChampionVersion[][] Placements { get; private set; }

        public BattleSetup(MapDef map)
        {
            Map = map;
            Placements = new ChampionVersion[2][];
            Placements[0] = new ChampionVersion[map.SlotsPerSide];
            Placements[1] = new ChampionVersion[map.SlotsPerSide];
        }

        public ChampionVersion Get(BattleSide side, int slotIndex) => Placements[(int)side][slotIndex];
        public void Set(BattleSide side, int slotIndex, ChampionVersion champion) => Placements[(int)side][slotIndex] = champion;

        public bool IsSlotFree(BattleSide side, int slotIndex) => Get(side, slotIndex) == null;
        public int NumPlaced(BattleSide side) => Placements[(int)side].Count(c => c != null);

        public BattleSetup Clone()
        {
            BattleSetup clone = new BattleSetup(Map);
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < Map.SlotsPerSide; i++)
                    clone.Placements[side][i] = Placements[side][i];
            return clone;
        }

        public override string ToString()
        {
            string Side(BattleSide s) => string.Join(", ", Enumerable.Range(0, Map.SlotsPerSide).Select(i => $"{Map.GetSlotLabel(s, i)}={(Get(s, i) == null ? "-" : Get(s, i).Label)}"));
            return $"{Map.LabelCap}: {Side(BattleSide.Blue)} | {Side(BattleSide.Red)}";
        }
    }
}
