namespace DraftAutoBattler
{
    /// <summary>
    /// Global rule constants of the Draft Auto-Battler.
    /// </summary>
    public static class DABRules
    {
        // Sudden death
        public const int SUDDEN_DEATH_START_TICK = 300; // First tick in which sudden death damage is dealt.
        public const int SUDDEN_DEATH_BASE_DAMAGE = 1; // True damage dealt on the first sudden death tick.
        public const int SUDDEN_DEATH_DAMAGE_INCREASE_PER_TICK = 1; // How much the sudden death damage increases each tick after that.

        // Safety
        public const int MAX_TICKS = 5000; // Hard cap so a battle can never run forever. Sudden death should always end a battle long before this.
        public const int MAX_REACTION_DEPTH = 3; // How deep reactive triggers (e.g. "on hit received") can chain within one tick.

        // Maps
        public const int DEFAULT_NEXUS_HP = 200;
        public const int MIN_SLOTS_PER_SIDE = 2; // No 1v1 maps.
        public const int MAX_SLOTS_PER_SIDE = 5;

        // Champions
        public const int MAX_ABILITIES = 4;
        public const int MAX_CHAMPION_ABILITIES = 3; // Non-generic abilities per champion.

        /// <summary>
        /// Returns the true damage that every unit takes in the given tick due to sudden death (0 if not active yet).
        /// </summary>
        public static int GetSuddenDeathDamage(int tick)
        {
            if (tick < SUDDEN_DEATH_START_TICK) return 0;
            return SUDDEN_DEATH_BASE_DAMAGE + (tick - SUDDEN_DEATH_START_TICK) * SUDDEN_DEATH_DAMAGE_INCREASE_PER_TICK;
        }
    }
}
