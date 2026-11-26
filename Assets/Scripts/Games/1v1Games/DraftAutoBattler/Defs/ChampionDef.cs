using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DraftAutoBattler
{
    /// <summary>
    /// Blueprint of a champion: 4 base stats and 0-4 abilities.
    /// <br/> Defs are never changed at runtime. Patches work on ChampionVersion copies (see PatchState).
    /// </summary>
    public class ChampionDef : Def
    {
        public string Archetype { get; init; } = "";

        public int BaseHp { get; init; } = 100;
        public int BasePower { get; init; } = 10;
        public int BaseArmor { get; init; } = 0;
        public int BaseAttackCooldown { get; init; } = 5;

        public List<string> AbilityDefNames { get; init; } = new List<string>();
        public List<AbilityDef> Abilities { get; private set; }

        /// <summary>
        /// Color used in the UI when no image exists and for the champion's basic attack projectiles.
        /// </summary>
        public Color UiColor { get; init; } = Color.gray;

        // Sprites (loaded lazily from Resources so defs can be created without images)
        public string SpriteResourcePath => "DraftAutoBattler/Champions/" + DefName;
        public string ProjectileResourcePath => "DraftAutoBattler/Projectiles/" + DefName;

        private Sprite _Sprite;
        private bool _SpriteLoaded;
        public override Sprite Sprite
        {
            get
            {
                if (!_SpriteLoaded)
                {
                    _Sprite = HelperFunctions.TextureToSprite(SpriteResourcePath);
                    _SpriteLoaded = true;
                }
                return _Sprite;
            }
            init
            {
                _Sprite = value;
                _SpriteLoaded = value != null;
            }
        }

        private Sprite _ProjectileSprite;
        private bool _ProjectileSpriteLoaded;
        public Sprite ProjectileSprite
        {
            get
            {
                if (!_ProjectileSpriteLoaded)
                {
                    _ProjectileSprite = HelperFunctions.TextureToSprite(ProjectileResourcePath);
                    _ProjectileSpriteLoaded = true;
                }
                return _ProjectileSprite;
            }
        }

        public int GetBaseStat(ChampionStat stat)
        {
            return stat switch
            {
                ChampionStat.MaxHp => BaseHp,
                ChampionStat.Power => BasePower,
                ChampionStat.Armor => BaseArmor,
                ChampionStat.AttackCooldown => BaseAttackCooldown,
                _ => 0
            };
        }

        public override void ResolveReferences()
        {
            Abilities = AbilityDefNames.Select(n => DefDatabase<AbilityDef>.GetNamed(n)).ToList();
        }

        public override bool Validate()
        {
            base.Validate();

            foreach (ChampionStat stat in ChampionStats.All)
            {
                Tunable t = ChampionStats.CreateTunable(stat, GetBaseStat(stat));
                if (!t.IsWithinBounds) ThrowValidationError($"Base stat {stat} = {t.Value} is outside its bounds [{t.Min}, {t.Max}].");
            }
            if (AbilityDefNames.Count > DABRules.MAX_ABILITIES) ThrowValidationError($"Champion has more than {DABRules.MAX_ABILITIES} abilities.");
            return true;
        }

        public override void OnLoadingDefsDone()
        {
            if (Abilities.Count(a => !a.IsGeneric) > DABRules.MAX_CHAMPION_ABILITIES) ThrowValidationError($"Champion has more than {DABRules.MAX_CHAMPION_ABILITIES} champion-specific abilities.");
        }
    }
}
