using System.Collections.Generic;
using UnityEngine;

namespace DraftAutoBattler
{
    public static class AbilityDefs
    {
        public static List<AbilityDef> Defs => new List<AbilityDef>()
        {
            // --------------- Champion abilities ---------------

            new AbilityDef()
            {
                DefName = "Rally",
                Label = "rally",
                Description = "Heals all allies, including self, for {Heal} HP. Cooldown {Cooldown}.",
                Kind = AbilityKind.Active,
                Trigger = AbilityTrigger.Cooldown,
                Target = AbilityTargetType.AllAllies,
                Effects = new List<AbilityEffect>()
                {
                    new HealEffect() { AmountKey = "Heal" },
                },
                Tunables = new Dictionary<string, Tunable>()
                {
                    { AbilityTunables.Cooldown, new Tunable(20, 1, 50, 1, BetterWhen.Lower) },
                    { "Heal", new Tunable(10, 1, 100, 1, BetterWhen.Higher) },
                },
                UiColor = new Color(0.35f, 0.85f, 0.4f),
            },

            new AbilityDef()
            {
                DefName = "Spikes",
                Label = "spikes",
                Description = "Each basic attack hit received deals {Damage} true damage back to the attacker.",
                Kind = AbilityKind.Passive,
                Trigger = AbilityTrigger.OnBasicHitReceived,
                Target = AbilityTargetType.TriggerSource,
                Effects = new List<AbilityEffect>()
                {
                    new DamageEffect() { AmountKey = "Damage", TrueDamage = true },
                },
                Tunables = new Dictionary<string, Tunable>()
                {
                    { "Damage", new Tunable(1, 1, 10, 1, BetterWhen.Higher) },
                },
                ShowTriggerPopup = false,
                UiColor = new Color(0.75f, 0.75f, 0.8f),
            },

            new AbilityDef()
            {
                DefName = "Flurry",
                Label = "flurry",
                Description = "Every {N}th basic attack hits twice (two separate damage instances, each reduced by armor).",
                Kind = AbilityKind.Passive,
                Trigger = AbilityTrigger.OnBasicAttack,
                Condition = new EveryNthBasicAttackCondition() { NKey = "N" },
                Target = AbilityTargetType.TriggerTarget,
                Effects = new List<AbilityEffect>()
                {
                    new ExtraBasicHitEffect(),
                },
                Tunables = new Dictionary<string, Tunable>()
                {
                    { "N", new Tunable(4, 2, 10, 1, BetterWhen.Lower) },
                },
                UiColor = new Color(1f, 0.85f, 0.3f),
            },

            new AbilityDef()
            {
                DefName = "Shatter",
                Label = "shatter",
                Description = "Each basic attack permanently reduces the target's armor by {Amount} (min 0).",
                Kind = AbilityKind.Passive,
                Trigger = AbilityTrigger.OnBasicAttack,
                Target = AbilityTargetType.TriggerTarget,
                Effects = new List<AbilityEffect>()
                {
                    new StatChangeEffect() { Stat = ChampionStat.Armor, AmountKey = "Amount", Sign = -1 },
                },
                Tunables = new Dictionary<string, Tunable>()
                {
                    { "Amount", new Tunable(1, 1, 5, 1, BetterWhen.Higher) },
                },
                ShowTriggerPopup = false,
                UiColor = new Color(0.95f, 0.5f, 0.2f),
            },
        };
    }
}
