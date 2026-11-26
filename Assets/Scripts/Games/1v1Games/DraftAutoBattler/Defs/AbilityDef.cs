using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DraftAutoBattler
{
    /// <summary>
    /// Blueprint of an ability, built from data parts: Trigger + optional Condition + Target + Effects.
    /// <br/> Every numeric value lives in Tunables so patches can change it. Effects and conditions reference tunables by key.
    /// <br/> The Description can contain {Key} placeholders that get replaced by the current tunable values.
    /// </summary>
    public class AbilityDef : Def
    {
        public AbilityKind Kind { get; init; } = AbilityKind.Passive;
        public AbilityTrigger Trigger { get; init; } = AbilityTrigger.OnBasicAttack;
        public AbilityCondition Condition { get; init; } = null;
        public AbilityTargetType Target { get; init; } = AbilityTargetType.Self;
        public List<AbilityEffect> Effects { get; init; } = new List<AbilityEffect>();

        /// <summary>
        /// Default values of all tunables of this ability. Active abilities need a "Cooldown" tunable.
        /// </summary>
        public Dictionary<string, Tunable> Tunables { get; init; } = new Dictionary<string, Tunable>();

        /// <summary>
        /// Generic abilities come from a global pool, are small and weak and fill free ability slots.
        /// </summary>
        public bool IsGeneric { get; init; } = false;

        /// <summary>
        /// If true, the UI shows a popup with the ability name whenever it fires. Disable for abilities that fire very often.
        /// </summary>
        public bool ShowTriggerPopup { get; init; } = true;

        /// <summary>
        /// Color used for this ability in the UI (cooldown bars, projectiles, popups).
        /// </summary>
        public Color UiColor { get; init; } = new Color(0.6f, 0.6f, 0.9f);

        public string ProjectileResourcePath => "DraftAutoBattler/Projectiles/" + DefName;
        private Sprite _ProjectileSprite;
        private bool _ProjectileSpriteLoaded;
        /// <summary>
        /// Sprite for projectiles of damage dealt by this ability. Null if no image exists (UI then uses a colored shape).
        /// </summary>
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

        public override bool Validate()
        {
            base.Validate();

            if (Kind == AbilityKind.Active && Trigger != AbilityTrigger.Cooldown) ThrowValidationError("Active abilities must use the Cooldown trigger.");
            if (Kind == AbilityKind.Passive && Trigger == AbilityTrigger.Cooldown) ThrowValidationError("Passive abilities can't use the Cooldown trigger.");
            if (Trigger == AbilityTrigger.Cooldown && !Tunables.ContainsKey(AbilityTunables.Cooldown)) ThrowValidationError($"Abilities with the Cooldown trigger need a '{AbilityTunables.Cooldown}' tunable.");
            if (Effects.Count == 0) ThrowValidationError("Ability has no effects.");

            // All referenced tunables must exist
            List<string> requiredKeys = Effects.SelectMany(e => e.RequiredTunables).ToList();
            if (Condition != null) requiredKeys.AddRange(Condition.RequiredTunables);
            foreach (string key in requiredKeys)
                if (!Tunables.ContainsKey(key)) ThrowValidationError($"Tunable '{key}' is used by an effect or condition but not defined.");

            foreach (var t in Tunables)
                if (!t.Value.IsWithinBounds) ThrowValidationError($"Tunable '{t.Key}' value {t.Value.Value} is outside its bounds [{t.Value.Min}, {t.Value.Max}].");

            return true;
        }

        /// <summary>
        /// Returns the description with all {Key} placeholders replaced by the given values.
        /// </summary>
        public string GetDescription(Dictionary<string, Tunable> values)
        {
            string text = Description;
            foreach (var kv in values) text = text.Replace("{" + kv.Key + "}", kv.Value.Value.ToString());
            return text;
        }

        public string GetTypeLabel()
        {
            if (Kind == AbilityKind.Active) return $"Active";
            return "Passive";
        }
    }
}
