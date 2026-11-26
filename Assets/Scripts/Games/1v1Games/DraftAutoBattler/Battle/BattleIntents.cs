namespace DraftAutoBattler
{
    /// <summary>
    /// Intents are produced in the read phase of a tick and resolved together in the commit phase.
    /// </summary>
    public class DamageIntent
    {
        /// <summary>Null for environmental damage (sudden death).</summary>
        public BattleUnit Source;
        public BattleUnit Target;

        /// <summary>Power or the ability's base value.</summary>
        public int BaseValue;

        /// <summary>Power modifier in percent (e.g. 200 for x200%).</summary>
        public int PowerPercent = 100;

        public bool IsTrueDamage;
        public bool IsBasicAttack;

        /// <summary>Ability that caused this damage. Null for plain basic attacks and sudden death.</summary>
        public AbilityDef Ability;

        /// <summary>Reaction depth. Reactive triggers only fire up to DABRules.MAX_REACTION_DEPTH.</summary>
        public int Depth;
    }

    public class HealIntent
    {
        public BattleUnit Source;
        public BattleUnit Target;
        public int Amount;
        public AbilityDef Ability;
    }

    public class StatChangeIntent
    {
        public BattleUnit Source;
        public BattleChampion Target;
        public ChampionStat Stat;
        public int Amount;

        /// <summary>Duration in ticks. -1 = permanent.</summary>
        public int Duration;
        public AbilityDef Ability;
    }
}
