using System;
using System.Collections.Generic;

namespace DraftAutoBattler
{
    /// <summary>
    /// The four base stats every champion has. There are no other base stats.
    /// </summary>
    public enum ChampionStat
    {
        MaxHp,
        Power,
        Armor,
        AttackCooldown
    }

    /// <summary>
    /// Global metadata (bounds, labels) of champion base stats.
    /// </summary>
    public static class ChampionStats
    {
        public static readonly List<ChampionStat> All = new List<ChampionStat>() { ChampionStat.MaxHp, ChampionStat.Power, ChampionStat.Armor, ChampionStat.AttackCooldown };

        /// <summary>
        /// Creates a tunable for the given stat using the global bounds.
        /// </summary>
        public static Tunable CreateTunable(ChampionStat stat, int value)
        {
            return stat switch
            {
                ChampionStat.MaxHp => new Tunable(value, 30, 500, 10, BetterWhen.Higher),
                ChampionStat.Power => new Tunable(value, 5, 50, 1, BetterWhen.Higher),
                ChampionStat.Armor => new Tunable(value, 0, 20, 1, BetterWhen.Higher),
                ChampionStat.AttackCooldown => new Tunable(value, 1, 20, 1, BetterWhen.Lower),
                _ => throw new Exception($"Stat {stat} not handled.")
            };
        }

        /// <summary>
        /// The lowest value a stat can reach during a battle through modifiers (e.g. armor reduction).
        /// </summary>
        public static int GetBattleMinimum(ChampionStat stat)
        {
            return stat switch
            {
                ChampionStat.MaxHp => 1,
                ChampionStat.Power => 0,
                ChampionStat.Armor => 0,
                ChampionStat.AttackCooldown => 1,
                _ => 0
            };
        }

        public static string GetLabel(ChampionStat stat)
        {
            return stat switch
            {
                ChampionStat.MaxHp => "HP",
                ChampionStat.Power => "Power",
                ChampionStat.Armor => "Armor",
                ChampionStat.AttackCooldown => "Attack cooldown",
                _ => stat.ToString()
            };
        }

        public static string GetShortLabel(ChampionStat stat)
        {
            return stat switch
            {
                ChampionStat.MaxHp => "HP",
                ChampionStat.Power => "PWR",
                ChampionStat.Armor => "ARM",
                ChampionStat.AttackCooldown => "ACD",
                _ => stat.ToString()
            };
        }
    }
}
