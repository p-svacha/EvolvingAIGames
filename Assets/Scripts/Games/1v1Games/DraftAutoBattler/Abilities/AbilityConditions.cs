using System.Collections.Generic;

namespace DraftAutoBattler
{
    /// <summary>
    /// Optional condition that has to be true for an ability to fire. Reads only start-of-tick state.
    /// </summary>
    public abstract class AbilityCondition
    {
        public abstract bool IsMet(AbilityContext ctx);

        /// <summary>
        /// Tunable keys this condition reads. Used for validation.
        /// </summary>
        public virtual IEnumerable<string> RequiredTunables => new string[0];

        /// <summary>
        /// For counter-based conditions: returns the current counter progress for UI display.
        /// </summary>
        public virtual bool TryGetProgress(BattleChampion owner, AbilityRuntime ability, out int current, out int max)
        {
            current = 0;
            max = 0;
            return false;
        }
    }

    /// <summary>
    /// True on every Nth basic attack of the owner. Counts the owner's own attacks (at most one per tick).
    /// </summary>
    public class EveryNthBasicAttackCondition : AbilityCondition
    {
        public string NKey { get; init; } = "N";

        public override bool IsMet(AbilityContext ctx)
        {
            int n = ctx.GetValue(NKey);
            return n > 0 && ctx.Caster.BasicAttackCount % n == 0;
        }

        public override IEnumerable<string> RequiredTunables => new string[] { NKey };

        public override bool TryGetProgress(BattleChampion owner, AbilityRuntime ability, out int current, out int max)
        {
            max = ability.Version.GetValue(NKey);
            current = max > 0 ? owner.BasicAttackCount % max : 0;
            return true;
        }
    }

    /// <summary>
    /// True on every Nth tick in which the owner receives at least one basic attack. Abilities do not advance this counter.
    /// </summary>
    public class EveryNthAttackedTickCondition : AbilityCondition
    {
        public string NKey { get; init; } = "N";

        public override bool IsMet(AbilityContext ctx)
        {
            int n = ctx.GetValue(NKey);
            return n > 0 && ctx.Caster.AttackedTickCount % n == 0;
        }

        public override IEnumerable<string> RequiredTunables => new string[] { NKey };

        public override bool TryGetProgress(BattleChampion owner, AbilityRuntime ability, out int current, out int max)
        {
            max = ability.Version.GetValue(NKey);
            current = max > 0 ? owner.AttackedTickCount % max : 0;
            return true;
        }
    }

    /// <summary>
    /// True if the owner's HP is below X% of its max HP (start-of-tick state).
    /// </summary>
    public class HpBelowPercentCondition : AbilityCondition
    {
        public string PercentKey { get; init; } = "HpPercent";

        public override bool IsMet(AbilityContext ctx)
        {
            int percent = ctx.GetValue(PercentKey);
            return ctx.Caster.Hp * 100 < ctx.Caster.MaxHp * percent;
        }

        public override IEnumerable<string> RequiredTunables => new string[] { PercentKey };
    }
}
