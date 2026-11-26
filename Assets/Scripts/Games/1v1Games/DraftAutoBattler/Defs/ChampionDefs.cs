using System.Collections.Generic;
using UnityEngine;

namespace DraftAutoBattler
{
    public static class ChampionDefs
    {
        public static List<ChampionDef> Defs => new List<ChampionDef>()
        {
            new ChampionDef()
            {
                DefName = "Colossus",
                Label = "colossus",
                Archetype = "HP tank",
                Description = "A huge pile of health. The reliable tank without a hard counter.",
                BaseHp = 400,
                BasePower = 8,
                BaseArmor = 0,
                BaseAttackCooldown = 5,
                AbilityDefNames = new List<string>() { "Rally" },
                UiColor = new Color(0.30f, 0.65f, 0.35f),
            },

            new ChampionDef()
            {
                DefName = "Bastion",
                Label = "bastion",
                Archetype = "Armor tank",
                Description = "Heavily armored. Shuts down rapid attackers, but crumbles against heavy hitters.",
                BaseHp = 200,
                BasePower = 9,
                BaseArmor = 6,
                BaseAttackCooldown = 5,
                AbilityDefNames = new List<string>() { "Spikes" },
                UiColor = new Color(0.55f, 0.58f, 0.68f),
            },

            new ChampionDef()
            {
                DefName = "Needle",
                Label = "needle",
                Archetype = "Rapid attacker",
                Description = "Many small hits. Shreds high-HP targets without armor.",
                BaseHp = 150,
                BasePower = 9,
                BaseArmor = 1,
                BaseAttackCooldown = 2,
                AbilityDefNames = new List<string>() { "Flurry" },
                UiColor = new Color(0.90f, 0.75f, 0.20f),
            },

            new ChampionDef()
            {
                DefName = "Maul",
                Label = "maul",
                Archetype = "Heavy hitter",
                Description = "Few, huge hits. Cracks open armored targets.",
                BaseHp = 170,
                BasePower = 28,
                BaseArmor = 2,
                BaseAttackCooldown = 7,
                AbilityDefNames = new List<string>() { "Shatter" },
                UiColor = new Color(0.80f, 0.35f, 0.25f),
            },
        };
    }
}
