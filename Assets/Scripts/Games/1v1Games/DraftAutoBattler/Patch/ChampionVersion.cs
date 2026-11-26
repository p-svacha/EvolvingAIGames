using System.Collections.Generic;
using System.Linq;

namespace DraftAutoBattler
{
    /// <summary>
    /// The state of an ability as of a specific patch: its def and the current values of all its tunables.
    /// </summary>
    public class AbilityVersion
    {
        public AbilityDef Def { get; private set; }
        public Dictionary<string, Tunable> Values { get; private set; }

        public AbilityVersion(AbilityDef def)
        {
            Def = def;
            Values = def.Tunables.ToDictionary(kv => kv.Key, kv => kv.Value.Clone());
        }

        private AbilityVersion(AbilityDef def, Dictionary<string, Tunable> values)
        {
            Def = def;
            Values = values;
        }

        public int GetValue(string key)
        {
            if (Values.TryGetValue(key, out Tunable t)) return t.Value;
            throw new System.Exception($"Ability {Def.DefName} has no tunable '{key}'.");
        }

        public bool HasValue(string key) => Values.ContainsKey(key);

        public string GetDescription() => Def.GetDescription(Values);

        public AbilityVersion Clone() => new AbilityVersion(Def, Values.ToDictionary(kv => kv.Key, kv => kv.Value.Clone()));
    }

    /// <summary>
    /// The state of a champion as of a specific patch: base stats and abilities with all tunable values.
    /// <br/> Battles always use ChampionVersions (never ChampionDefs directly), so patches can change champions
    /// and replays can store an exact snapshot of the stats that were used.
    /// <br/> Treat a version as immutable once it is used in a battle; a new patch should clone it first.
    /// </summary>
    public class ChampionVersion
    {
        public ChampionDef Def { get; private set; }
        public Dictionary<ChampionStat, Tunable> Stats { get; private set; }
        public List<AbilityVersion> Abilities { get; private set; }

        /// <summary>
        /// Creates the base (unpatched) version of a champion.
        /// </summary>
        public ChampionVersion(ChampionDef def)
        {
            Def = def;
            Stats = ChampionStats.All.ToDictionary(s => s, s => ChampionStats.CreateTunable(s, def.GetBaseStat(s)));
            Abilities = def.Abilities.Select(a => new AbilityVersion(a)).ToList();
        }

        private ChampionVersion() { }

        public int GetStat(ChampionStat stat) => Stats[stat].Value;

        public string Label => Def.LabelCap;

        /// <summary>
        /// Returns all tunables of this champion (base stats + all ability values). Used by the patch system.
        /// </summary>
        public List<Tunable> GetAllTunables()
        {
            List<Tunable> all = new List<Tunable>();
            all.AddRange(Stats.Values);
            foreach (AbilityVersion a in Abilities) all.AddRange(a.Values.Values);
            return all;
        }

        public ChampionVersion Clone()
        {
            return new ChampionVersion()
            {
                Def = Def,
                Stats = Stats.ToDictionary(kv => kv.Key, kv => kv.Value.Clone()),
                Abilities = Abilities.Select(a => a.Clone()).ToList(),
            };
        }

        public override string ToString() => $"{Label} (HP {GetStat(ChampionStat.MaxHp)}, PWR {GetStat(ChampionStat.Power)}, ARM {GetStat(ChampionStat.Armor)}, ACD {GetStat(ChampionStat.AttackCooldown)})";
    }
}
