namespace DraftAutoBattler
{
    /// <summary>
    /// All information about one firing of an ability, passed to conditions, target selection and effects.
    /// </summary>
    public class AbilityContext
    {
        public Battle Battle { get; set; }
        public BattleChampion Caster { get; set; }
        public AbilityRuntime Ability { get; set; }

        /// <summary>The unit the triggering attack/hit was aimed at (if any).</summary>
        public BattleUnit TriggerTarget { get; set; }

        /// <summary>The unit that caused the trigger, e.g. the attacker for "on hit received" (if any).</summary>
        public BattleUnit TriggerSource { get; set; }

        /// <summary>Final damage of the triggering damage instance, capped at the target's remaining HP (for lifesteal etc.).</summary>
        public int TriggerDamage { get; set; }

        /// <summary>Reaction depth of the trigger. Intents created by this ability get depth + 1.</summary>
        public int Depth { get; set; }

        public AbilityDef Def => Ability.Def;
        public int GetValue(string key) => Ability.Version.GetValue(key);
    }
}
