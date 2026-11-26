namespace DraftAutoBattler
{
    public enum BattleSide
    {
        Blue = 0,
        Red = 1
    }

    public static class BattleSideExtensions
    {
        public static BattleSide Opponent(this BattleSide side) => side == BattleSide.Blue ? BattleSide.Red : BattleSide.Blue;
        public static string Prefix(this BattleSide side) => side == BattleSide.Blue ? "B" : "R";
        public static string Label(this BattleSide side) => side == BattleSide.Blue ? "Blue" : "Red";
    }
}
