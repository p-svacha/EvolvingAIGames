using System;
using System.Collections.Generic;
using System.Linq;

namespace DraftAutoBattler
{
    /// <summary>
    /// Anything that can be targeted in a battle: a champion or a nexus.
    /// </summary>
    public abstract class BattleUnit
    {
        public int Id { get; private set; }
        public BattleSide Side { get; private set; }
        public int Hp { get; set; }
        public bool IsDead { get; set; }
        public bool IsAlive => !IsDead;

        public abstract int MaxHp { get; }
        public abstract int Armor { get; }
        public abstract string Label { get; }

        protected BattleUnit(int id, BattleSide side)
        {
            Id = id;
            Side = side;
        }

        public override string ToString() => Label;
    }

    public class BattleNexus : BattleUnit
    {
        private readonly int _MaxHp;
        public override int MaxHp => _MaxHp;
        public override int Armor => 0; // Future: armored nexus as a map attribute
        public override string Label => $"{Side.Label()} Nexus";

        public BattleNexus(int id, BattleSide side, int maxHp) : base(id, side)
        {
            _MaxHp = maxHp;
            Hp = maxHp;
        }
    }

    /// <summary>
    /// A temporary stat change on a champion.
    /// </summary>
    public class StatModifier
    {
        public ChampionStat Stat;
        public int Amount;
        public int RemainingTicks;
        public AbilityDef Source;
    }

    /// <summary>
    /// Runtime state of one ability of a champion within a battle.
    /// </summary>
    public class AbilityRuntime
    {
        public AbilityVersion Version { get; private set; }
        public AbilityDef Def => Version.Def;

        /// <summary>Ticks since the last cast (or since battle start). The ability is ready when this reaches the cooldown.</summary>
        public int TicksSinceCast { get; set; }
        public int TimesTriggered { get; set; }

        public AbilityRuntime(AbilityVersion version)
        {
            Version = version;
        }

        public bool HasCooldown => Def.Trigger == AbilityTrigger.Cooldown;
        public int Cooldown => HasCooldown ? Version.GetValue(AbilityTunables.Cooldown) : 0;
        public bool IsReady => HasCooldown && TicksSinceCast >= Cooldown;
    }

    /// <summary>
    /// A champion placed on a slot within a battle.
    /// </summary>
    public class BattleChampion : BattleUnit
    {
        public ChampionVersion Version { get; private set; }
        public ChampionDef Def => Version.Def;
        public int SlotIndex { get; private set; }
        public string SlotLabel { get; private set; }

        /// <summary>Stats including permanent in-battle changes (e.g. shatter), before temporary modifiers.</summary>
        private readonly Dictionary<ChampionStat, int> BaseStats;
        public List<StatModifier> Modifiers { get; private set; } = new List<StatModifier>();

        public List<AbilityRuntime> Abilities { get; private set; }

        /// <summary>Enemy units this champion attacks in order (existing champions on its path, then the enemy nexus).</summary>
        public List<BattleUnit> Path { get; set; }

        // Counters
        public int TicksSinceAttack { get; set; }
        public int BasicAttackCount { get; set; }
        public int AttackedTickCount { get; set; }

        public override int MaxHp => GetStat(ChampionStat.MaxHp);
        public override int Armor => GetStat(ChampionStat.Armor);
        public override string Label => $"{SlotLabel} {Def.LabelCap}";

        public BattleChampion(int id, BattleSide side, int slotIndex, string slotLabel, ChampionVersion version) : base(id, side)
        {
            Version = version;
            SlotIndex = slotIndex;
            SlotLabel = slotLabel;
            BaseStats = ChampionStats.All.ToDictionary(s => s, s => version.GetStat(s));
            Abilities = version.Abilities.Select(a => new AbilityRuntime(a)).ToList();
            Hp = MaxHp;
        }

        /// <summary>
        /// Current value of a stat including all modifiers, clamped to the in-battle minimum.
        /// </summary>
        public int GetStat(ChampionStat stat)
        {
            int value = BaseStats[stat];
            foreach (StatModifier m in Modifiers)
                if (m.Stat == stat) value += m.Amount;
            return Math.Max(ChampionStats.GetBattleMinimum(stat), value);
        }

        public void ApplyPermanentStatChange(ChampionStat stat, int amount)
        {
            BaseStats[stat] = Math.Max(ChampionStats.GetBattleMinimum(stat), BaseStats[stat] + amount);
        }

        /// <summary>
        /// Returns the first living enemy on this champion's path (the nexus if all others are dead).
        /// </summary>
        public BattleUnit GetPathTarget() => Path.FirstOrDefault(u => u.IsAlive);

        public IEnumerable<AbilityRuntime> GetAbilities(AbilityTrigger trigger) => Abilities.Where(a => a.Def.Trigger == trigger);
    }
}
