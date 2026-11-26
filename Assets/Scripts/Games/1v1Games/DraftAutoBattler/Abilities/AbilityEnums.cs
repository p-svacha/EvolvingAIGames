namespace DraftAutoBattler
{
    public enum AbilityKind
    {
        Active, // Has a cooldown (and optionally an activation condition)
        Passive // Always on or triggered by an event
    }

    /// <summary>
    /// When an ability fires.
    /// </summary>
    public enum AbilityTrigger
    {
        Cooldown,            // Active abilities: fires when the cooldown is ready and the condition is met.
        OnBasicAttack,       // Once per basic attack the owner performs (not per damage instance).
        OnBasicHitDealt,     // Per basic attack damage instance the owner lands (not dodged). Context contains the damage dealt.
        OnBasicHitReceived,  // Per basic attack damage instance the owner receives (not dodged).
        OnAttackedTick,      // Once per tick in which the owner receives at least one basic attack. Resolved before damage (e.g. dodge).
        OnKill,              // In the tick after the owner dealt damage to a champion that died.
        OnDeath,             // In the tick after the owner died (deathrattle).
        OnAllyDeath,         // In the tick after an allied champion died.
        OnEnemyDeath,        // In the tick after an enemy champion died.
    }

    /// <summary>
    /// Whom an ability affects.
    /// </summary>
    public enum AbilityTargetType
    {
        Self,
        PathTarget,          // First living enemy on the owner's path (can be the nexus).
        TriggerTarget,       // The unit the triggering attack/hit was aimed at.
        TriggerSource,       // The unit that caused the trigger (e.g. the attacker).
        AllAllies,           // All living allied champions, including self.
        AllEnemies,          // All living enemy champions.
        AllEnemiesOnPath,    // All living enemy champions on the owner's path.
        LowestHpAlly,        // The living allied champion (including self) with the lowest current HP.
    }

    /// <summary>
    /// Well-known tunable keys used by the battle system itself.
    /// </summary>
    public static class AbilityTunables
    {
        public const string Cooldown = "Cooldown";
    }
}
