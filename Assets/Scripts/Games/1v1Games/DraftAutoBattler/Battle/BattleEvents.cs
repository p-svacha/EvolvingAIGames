namespace DraftAutoBattler
{
    /// <summary>
    /// Something that happened during a tick. Events are purely informational (for UI, logs and later AI analysis).
    /// </summary>
    public abstract class BattleEvent
    {
        public int Tick;
        public abstract string GetLogText();
    }

    public class DamageEvent : BattleEvent
    {
        /// <summary>Null for sudden death.</summary>
        public BattleUnit Source;
        public BattleUnit Target;
        public int Amount;
        public bool IsBasicAttack;
        public bool IsTrueDamage;
        public AbilityDef Ability;
        public bool Dodged;

        public override string GetLogText()
        {
            string sourceText = Source == null ? "Sudden death" : Source.Label;
            string kind = Ability != null ? Ability.LabelCap : (IsBasicAttack ? "attack" : "damage");
            if (Dodged) return $"{sourceText} -> {Target.Label}: dodged ({kind})";
            return $"{sourceText} -> {Target.Label}: {Amount}{(IsTrueDamage ? " true" : "")} dmg ({kind})";
        }
    }

    public class HealEvent : BattleEvent
    {
        public BattleUnit Source;
        public BattleUnit Target;
        public int Amount;
        public AbilityDef Ability;

        public override string GetLogText() => $"{Source.Label} heals {Target.Label} for {Amount} ({Ability?.LabelCap})";
    }

    public class AbilityTriggeredEvent : BattleEvent
    {
        public BattleChampion Caster;
        public AbilityDef Ability;

        public override string GetLogText() => $"{Caster.Label} uses {Ability.LabelCap}";
    }

    public class StatChangeEvent : BattleEvent
    {
        public BattleUnit Source;
        public BattleChampion Target;
        public ChampionStat Stat;
        public int Amount;
        public int Duration;
        public AbilityDef Ability;

        public override string GetLogText() => $"{Target.Label}: {(Amount >= 0 ? "+" : "")}{Amount} {ChampionStats.GetShortLabel(Stat)} {(Duration < 0 ? "(permanent)" : $"for {Duration} ticks")} from next tick ({Ability?.LabelCap})";
    }

    public class DeathEvent : BattleEvent
    {
        public BattleUnit Unit;
        public int Overkill;

        public override string GetLogText() => $"{Unit.Label} {(Unit is BattleNexus ? "destroyed" : "dies")}{(Overkill > 0 ? $" (overkill {Overkill})" : "")}";
    }
}
