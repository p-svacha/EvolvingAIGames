using System.Collections.Generic;

namespace DraftAutoBattler
{
    /// <summary>
    /// What an ability does to its targets. Effects never change state directly; they only register intents on the battle,
    /// which are resolved simultaneously in the commit phase of the tick.
    /// </summary>
    public abstract class AbilityEffect
    {
        public abstract void Apply(AbilityContext ctx, List<BattleUnit> targets);

        /// <summary>
        /// Tunable keys this effect reads. Used for validation.
        /// </summary>
        public virtual IEnumerable<string> RequiredTunables => new string[0];
    }

    /// <summary>
    /// Deals a flat amount of (optionally true) damage to each target.
    /// </summary>
    public class DamageEffect : AbilityEffect
    {
        public string AmountKey { get; init; } = "Damage";
        public bool TrueDamage { get; init; } = false;

        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            int amount = ctx.GetValue(AmountKey);
            foreach (BattleUnit target in targets)
            {
                ctx.Battle.AddDamageIntent(new DamageIntent()
                {
                    Source = ctx.Caster,
                    Target = target,
                    BaseValue = amount,
                    IsTrueDamage = TrueDamage,
                    IsBasicAttack = false,
                    Ability = ctx.Def,
                    Depth = ctx.Depth + 1,
                });
            }
        }

        public override IEnumerable<string> RequiredTunables => new string[] { AmountKey };
    }

    /// <summary>
    /// Deals damage based on the caster's power (e.g. 150% of power) to each target. Not a basic attack.
    /// </summary>
    public class PowerDamageEffect : AbilityEffect
    {
        public string PercentKey { get; init; } = "PowerPercent";
        public bool TrueDamage { get; init; } = false;

        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            foreach (BattleUnit target in targets)
            {
                ctx.Battle.AddDamageIntent(new DamageIntent()
                {
                    Source = ctx.Caster,
                    Target = target,
                    BaseValue = ctx.Caster.GetStat(ChampionStat.Power),
                    PowerPercent = ctx.GetValue(PercentKey),
                    IsTrueDamage = TrueDamage,
                    IsBasicAttack = false,
                    Ability = ctx.Def,
                    Depth = ctx.Depth + 1,
                });
            }
        }

        public override IEnumerable<string> RequiredTunables => new string[] { PercentKey };
    }

    /// <summary>
    /// Adds an additional basic attack damage instance (based on power, reduced by armor) on each target.
    /// <br/> Counts as a basic attack hit (triggers "on basic hit" effects) but not as an additional basic attack (does not advance attack counters).
    /// </summary>
    public class ExtraBasicHitEffect : AbilityEffect
    {
        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            foreach (BattleUnit target in targets)
            {
                ctx.Battle.AddDamageIntent(new DamageIntent()
                {
                    Source = ctx.Caster,
                    Target = target,
                    BaseValue = ctx.Caster.GetStat(ChampionStat.Power),
                    IsTrueDamage = false,
                    IsBasicAttack = true,
                    Ability = ctx.Def,
                    Depth = ctx.Depth, // Same depth as the attack itself, since it is part of the same attack.
                });
            }
        }
    }

    /// <summary>
    /// Heals each target by a flat amount. Heals are summed with damage in the commit phase and then clamped to max HP.
    /// </summary>
    public class HealEffect : AbilityEffect
    {
        public string AmountKey { get; init; } = "Heal";

        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            int amount = ctx.GetValue(AmountKey);
            foreach (BattleUnit target in targets)
            {
                ctx.Battle.AddHealIntent(new HealIntent()
                {
                    Source = ctx.Caster,
                    Target = target,
                    Amount = amount,
                    Ability = ctx.Def,
                });
            }
        }

        public override IEnumerable<string> RequiredTunables => new string[] { AmountKey };
    }

    /// <summary>
    /// Changes a stat of each target champion, either permanently or for a number of ticks. Takes effect from the next tick.
    /// </summary>
    public class StatChangeEffect : AbilityEffect
    {
        public ChampionStat Stat { get; init; }
        public string AmountKey { get; init; } = "Amount";

        /// <summary>+1 to increase the stat by the amount, -1 to decrease it.</summary>
        public int Sign { get; init; } = 1;

        /// <summary>Tunable key for the duration in ticks. Null = permanent.</summary>
        public string DurationKey { get; init; } = null;

        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            int amount = ctx.GetValue(AmountKey) * Sign;
            int duration = DurationKey == null ? -1 : ctx.GetValue(DurationKey);
            foreach (BattleUnit target in targets)
            {
                if (target is not BattleChampion champion) continue; // Nexus has no stats
                ctx.Battle.AddStatChangeIntent(new StatChangeIntent()
                {
                    Source = ctx.Caster,
                    Target = champion,
                    Stat = Stat,
                    Amount = amount,
                    Duration = duration,
                    Ability = ctx.Def,
                });
            }
        }

        public override IEnumerable<string> RequiredTunables
        {
            get
            {
                List<string> keys = new List<string>() { AmountKey };
                if (DurationKey != null) keys.Add(DurationKey);
                return keys;
            }
        }
    }

    /// <summary>
    /// The targets dodge all basic attack instances they receive this tick. Only meaningful with the OnAttackedTick trigger.
    /// </summary>
    public class DodgeBasicAttacksEffect : AbilityEffect
    {
        public override void Apply(AbilityContext ctx, List<BattleUnit> targets)
        {
            foreach (BattleUnit target in targets) ctx.Battle.AddDodge(target);
        }
    }
}
