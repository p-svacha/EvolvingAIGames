using System;
using System.Collections.Generic;
using System.Linq;

namespace DraftAutoBattler
{
    /// <summary>
    /// Deterministic tick-based battle simulation. No randomness, integer math only.
    /// <br/> Each tick has two phases:
    /// <br/> 1. Read phase: everything reads only start-of-tick state and produces intents (damage, heal, stat change).
    /// <br/> 2. Commit phase: all HP changes per unit are summed, clamped to max HP, then deaths are checked.
    /// <br/> Stat changes take effect from the next tick. Death triggers fire in the next tick.
    /// </summary>
    public class Battle
    {
        public BattleSetup Setup { get; private set; }
        public MapDef Map => Setup.Map;
        public int Tick { get; private set; }

        public List<BattleUnit> Units { get; private set; } = new List<BattleUnit>();
        public List<BattleChampion> Champions { get; private set; } = new List<BattleChampion>();
        private readonly BattleNexus[] Nexus = new BattleNexus[2];
        private readonly BattleChampion[][] SlotChampions = new BattleChampion[2][];

        public bool IsOver { get; private set; }
        public BattleResult Result { get; private set; }

        // Working state of the current tick
        private List<BattleEvent> TickEvents;
        private readonly Queue<DamageIntent> DamageQueue = new Queue<DamageIntent>();
        private readonly List<HealIntent> HealIntents = new List<HealIntent>();
        private readonly List<StatChangeIntent> StatChangeIntents = new List<StatChangeIntent>();
        private readonly HashSet<BattleUnit> Dodging = new HashSet<BattleUnit>();
        private readonly Dictionary<BattleUnit, int> HpChanges = new Dictionary<BattleUnit, int>();
        private readonly Dictionary<BattleUnit, List<BattleChampion>> DamageSources = new Dictionary<BattleUnit, List<BattleChampion>>();

        // Deaths of the previous tick whose triggers fire in the current tick
        private List<PendingDeath> PendingDeaths = new List<PendingDeath>();
        private class PendingDeath
        {
            public BattleUnit Unit;
            public List<BattleChampion> Killers;
        }

        #region Init

        public Battle(BattleSetup setup)
        {
            Setup = setup;
            int id = 0;

            // Champions
            foreach (BattleSide side in new[] { BattleSide.Blue, BattleSide.Red })
            {
                SlotChampions[(int)side] = new BattleChampion[Map.SlotsPerSide];
                for (int i = 0; i < Map.SlotsPerSide; i++)
                {
                    ChampionVersion version = setup.Get(side, i);
                    if (version == null) continue;
                    BattleChampion champion = new BattleChampion(id++, side, i, Map.GetSlotLabel(side, i), version);
                    SlotChampions[(int)side][i] = champion;
                    Champions.Add(champion);
                    Units.Add(champion);
                }
            }

            // Nexus
            foreach (BattleSide side in new[] { BattleSide.Blue, BattleSide.Red })
            {
                Nexus[(int)side] = new BattleNexus(id++, side, Map.NexusHp);
                Units.Add(Nexus[(int)side]);
            }

            // Paths (empty slots are skipped, the enemy nexus is always last)
            foreach (BattleChampion c in Champions)
            {
                BattleSide enemy = c.Side.Opponent();
                c.Path = Map.Slots[c.SlotIndex].PathIndices
                    .Select(i => (BattleUnit)GetChampion(enemy, i))
                    .Where(u => u != null)
                    .ToList();
                c.Path.Add(GetNexus(enemy));
            }
        }

        public BattleChampion GetChampion(BattleSide side, int slotIndex) => SlotChampions[(int)side][slotIndex];
        public BattleNexus GetNexus(BattleSide side) => Nexus[(int)side];
        public BattleUnit GetUnit(int id) => Units[id];

        #endregion

        #region Tick

        /// <summary>
        /// Executes one tick and returns all events that happened in it.
        /// </summary>
        public List<BattleEvent> ExecuteTick()
        {
            if (IsOver) throw new Exception("Battle is already over.");

            Tick++;
            TickEvents = new List<BattleEvent>();
            DamageQueue.Clear();
            HealIntents.Clear();
            StatChangeIntents.Clear();
            Dodging.Clear();
            HpChanges.Clear();
            DamageSources.Clear();

            // ---------- Read phase ----------
            FireDeathTriggers();
            DoActions();
            AddSuddenDeathDamage();
            FireAttackedTickTriggers();
            ResolveDamageQueue();

            // ---------- Commit phase ----------
            CommitHpChanges();
            CommitStatChanges();
            CheckBattleEnd();

            foreach (BattleEvent e in TickEvents) e.Tick = Tick;
            return TickEvents;
        }

        /// <summary>
        /// Death triggers (deathrattles, on kill, on ally/enemy death) of units that died in the previous tick.
        /// </summary>
        private void FireDeathTriggers()
        {
            List<PendingDeath> deaths = PendingDeaths;
            PendingDeaths = new List<PendingDeath>();

            foreach (PendingDeath death in deaths)
            {
                if (death.Unit is BattleChampion deadChampion)
                    FireTrigger(deadChampion, AbilityTrigger.OnDeath, triggerTarget: null, triggerSource: death.Killers.FirstOrDefault(), allowDeadCaster: true);

                foreach (BattleChampion c in Champions.Where(c => c.IsAlive))
                    FireTrigger(c, c.Side == death.Unit.Side ? AbilityTrigger.OnAllyDeath : AbilityTrigger.OnEnemyDeath, triggerTarget: death.Unit);

                foreach (BattleChampion killer in death.Killers.Where(k => k.IsAlive))
                    FireTrigger(killer, AbilityTrigger.OnKill, triggerTarget: death.Unit);
            }
        }

        /// <summary>
        /// Basic attacks and active abilities of all living champions.
        /// </summary>
        private void DoActions()
        {
            foreach (BattleChampion c in Champions)
            {
                if (c.IsDead) continue;

                // Basic attack: first one on tick = attack cooldown, then every attack cooldown ticks
                c.TicksSinceAttack++;
                if (c.TicksSinceAttack >= c.GetStat(ChampionStat.AttackCooldown))
                {
                    BattleUnit target = c.GetPathTarget();
                    if (target != null)
                    {
                        c.TicksSinceAttack = 0;
                        c.BasicAttackCount++;
                        AddDamageIntent(new DamageIntent()
                        {
                            Source = c,
                            Target = target,
                            BaseValue = c.GetStat(ChampionStat.Power),
                            IsBasicAttack = true,
                            Depth = 0,
                        });
                        FireTrigger(c, AbilityTrigger.OnBasicAttack, triggerTarget: target);
                    }
                }

                // Active abilities: first cast on tick = cooldown. If not castable when ready, it stays ready.
                foreach (AbilityRuntime ability in c.Abilities)
                {
                    if (!ability.HasCooldown) continue;
                    ability.TicksSinceCast++;
                    if (ability.IsReady)
                    {
                        AbilityContext ctx = new AbilityContext() { Battle = this, Caster = c, Ability = ability, Depth = 0 };
                        if (TryActivate(ctx)) ability.TicksSinceCast = 0;
                    }
                }
            }
        }

        private void AddSuddenDeathDamage()
        {
            int damage = DABRules.GetSuddenDeathDamage(Tick);
            if (damage <= 0) return;

            foreach (BattleUnit unit in Units)
            {
                if (unit.IsDead) continue;
                AddDamageIntent(new DamageIntent()
                {
                    Source = null,
                    Target = unit,
                    BaseValue = damage,
                    IsTrueDamage = true,
                    Depth = DABRules.MAX_REACTION_DEPTH, // Never triggers anything
                });
            }
        }

        /// <summary>
        /// "On attacked tick" triggers for all champions that receive at least one basic attack this tick. Resolved before damage so dodges work.
        /// </summary>
        private void FireAttackedTickTriggers()
        {
            List<DamageIntent> basicAttacks = DamageQueue.Where(i => i.IsBasicAttack).ToList();
            List<BattleUnit> attackedUnits = basicAttacks.Select(i => i.Target).Distinct().ToList();

            foreach (BattleUnit unit in attackedUnits)
            {
                if (unit is not BattleChampion champion) continue;
                champion.AttackedTickCount++;
                BattleUnit firstAttacker = basicAttacks.First(i => i.Target == unit).Source;
                FireTrigger(champion, AbilityTrigger.OnAttackedTick, triggerSource: firstAttacker);
            }
        }

        /// <summary>
        /// Calculates final damage of all damage intents (including those created by reactions to other damage) and sums them per target.
        /// </summary>
        private void ResolveDamageQueue()
        {
            while (DamageQueue.Count > 0)
            {
                DamageIntent intent = DamageQueue.Dequeue();

                if (intent.IsBasicAttack && Dodging.Contains(intent.Target))
                {
                    TickEvents.Add(new DamageEvent() { Source = intent.Source, Target = intent.Target, Amount = 0, IsBasicAttack = true, Ability = intent.Ability, Dodged = true });
                    continue;
                }

                int damage = CalculateDamage(intent);
                AddHpChange(intent.Target, -damage);

                if (intent.Source is BattleChampion sourceChampion)
                {
                    if (!DamageSources.TryGetValue(intent.Target, out List<BattleChampion> sources))
                    {
                        sources = new List<BattleChampion>();
                        DamageSources.Add(intent.Target, sources);
                    }
                    if (!sources.Contains(sourceChampion)) sources.Add(sourceChampion);
                }

                TickEvents.Add(new DamageEvent()
                {
                    Source = intent.Source,
                    Target = intent.Target,
                    Amount = damage,
                    IsBasicAttack = intent.IsBasicAttack,
                    IsTrueDamage = intent.IsTrueDamage,
                    Ability = intent.Ability,
                });

                // Reactive triggers
                if (intent.IsBasicAttack && intent.Depth < DABRules.MAX_REACTION_DEPTH)
                {
                    int reactionDepth = intent.Depth + 1;
                    if (intent.Source is BattleChampion attacker && attacker.IsAlive)
                    {
                        int damageForLifesteal = Math.Min(damage, Math.Max(0, intent.Target.Hp)); // Overkill does not heal
                        FireTrigger(attacker, AbilityTrigger.OnBasicHitDealt, triggerTarget: intent.Target, triggerDamage: damageForLifesteal, depth: reactionDepth);
                    }
                    if (intent.Target is BattleChampion defender && defender.IsAlive)
                        FireTrigger(defender, AbilityTrigger.OnBasicHitReceived, triggerSource: intent.Source, depth: reactionDepth);
                }
            }
        }

        /// <summary>
        /// Damage pipeline: base value -> power modifiers (round down) -> minus armor (unless true damage) -> floor at 1.
        /// </summary>
        public static int CalculateDamage(int baseValue, int powerPercent, bool isTrueDamage, int armor)
        {
            int value = baseValue * powerPercent / 100;
            if (!isTrueDamage) value -= armor;
            return Math.Max(1, value);
        }
        private int CalculateDamage(DamageIntent intent) => CalculateDamage(intent.BaseValue, intent.PowerPercent, intent.IsTrueDamage, intent.Target.Armor);

        private void CommitHpChanges()
        {
            // Heals are summed together with damage
            foreach (HealIntent heal in HealIntents)
            {
                AddHpChange(heal.Target, heal.Amount);
                TickEvents.Add(new HealEvent() { Source = heal.Source, Target = heal.Target, Amount = heal.Amount, Ability = heal.Ability });
            }

            foreach (BattleUnit unit in Units)
            {
                if (!HpChanges.TryGetValue(unit, out int change)) continue;

                int newHp = Math.Min(unit.Hp + change, unit.MaxHp);
                if (newHp > 0)
                {
                    unit.Hp = newHp;
                    continue;
                }

                // Death
                int overkill = -newHp;
                unit.IsDead = true;
                unit.Hp = unit is BattleNexus ? newHp : 0; // Nexus HP is not clamped so overkill can be compared
                TickEvents.Add(new DeathEvent() { Unit = unit, Overkill = overkill });

                List<BattleChampion> killers = DamageSources.TryGetValue(unit, out List<BattleChampion> sources) ? sources : new List<BattleChampion>();
                PendingDeaths.Add(new PendingDeath() { Unit = unit, Killers = killers });
            }
        }

        /// <summary>
        /// Ticks down existing temporary modifiers, then applies the new stat changes so they take effect from the next tick.
        /// </summary>
        private void CommitStatChanges()
        {
            foreach (BattleChampion c in Champions)
            {
                foreach (StatModifier m in c.Modifiers) m.RemainingTicks--;
                c.Modifiers.RemoveAll(m => m.RemainingTicks <= 0);
            }

            foreach (StatChangeIntent change in StatChangeIntents)
            {
                if (change.Target.IsDead) continue;

                if (change.Duration < 0) change.Target.ApplyPermanentStatChange(change.Stat, change.Amount);
                else change.Target.Modifiers.Add(new StatModifier() { Stat = change.Stat, Amount = change.Amount, RemainingTicks = change.Duration, Source = change.Ability });

                TickEvents.Add(new StatChangeEvent() { Source = change.Source, Target = change.Target, Stat = change.Stat, Amount = change.Amount, Duration = change.Duration, Ability = change.Ability });
            }

            // Max HP may have changed
            foreach (BattleChampion c in Champions)
                if (c.IsAlive && c.Hp > c.MaxHp) c.Hp = c.MaxHp;
        }

        private void CheckBattleEnd()
        {
            bool blueDead = GetNexus(BattleSide.Blue).Hp <= 0;
            bool redDead = GetNexus(BattleSide.Red).Hp <= 0;
            if (!blueDead && !redDead && Tick < DABRules.MAX_TICKS) return;

            IsOver = true;
            int blueHp = GetNexus(BattleSide.Blue).Hp;
            int redHp = GetNexus(BattleSide.Red).Hp;
            Result = new BattleResult() { EndTick = Tick, BlueNexusHp = blueHp, RedNexusHp = redHp };

            // If both die in the same tick (or the tick cap is reached), the nexus with more HP (= less overkill) wins.
            // Equal HP is a draw for now. (GDD: coin flip, should be very rare)
            if (blueHp == redHp) Result.IsDraw = true;
            else Result.Winner = blueHp > redHp ? BattleSide.Blue : BattleSide.Red;
        }

        #endregion

        #region Abilities

        private void FireTrigger(BattleChampion owner, AbilityTrigger trigger, BattleUnit triggerTarget = null, BattleUnit triggerSource = null, int triggerDamage = 0, int depth = 0, bool allowDeadCaster = false)
        {
            if (owner.IsDead && !allowDeadCaster) return;
            foreach (AbilityRuntime ability in owner.GetAbilities(trigger))
            {
                TryActivate(new AbilityContext()
                {
                    Battle = this,
                    Caster = owner,
                    Ability = ability,
                    TriggerTarget = triggerTarget,
                    TriggerSource = triggerSource,
                    TriggerDamage = triggerDamage,
                    Depth = depth,
                });
            }
        }

        /// <summary>
        /// Checks the condition, selects targets and applies all effects. Returns false if the ability did not fire.
        /// </summary>
        private bool TryActivate(AbilityContext ctx)
        {
            AbilityDef def = ctx.Def;
            if (def.Condition != null && !def.Condition.IsMet(ctx)) return false;

            List<BattleUnit> targets = SelectTargets(ctx);
            if (targets.Count == 0) return false;

            ctx.Ability.TimesTriggered++;
            TickEvents.Add(new AbilityTriggeredEvent() { Caster = ctx.Caster, Ability = def });
            foreach (AbilityEffect effect in def.Effects) effect.Apply(ctx, targets);
            return true;
        }

        private List<BattleUnit> SelectTargets(AbilityContext ctx)
        {
            BattleChampion caster = ctx.Caster;
            IEnumerable<BattleChampion> livingAllies = Champions.Where(c => c.Side == caster.Side && c.IsAlive);
            IEnumerable<BattleChampion> livingEnemies = Champions.Where(c => c.Side != caster.Side && c.IsAlive);

            List<BattleUnit> targets = ctx.Def.Target switch
            {
                AbilityTargetType.Self => new List<BattleUnit>() { caster },
                AbilityTargetType.PathTarget => new List<BattleUnit>() { caster.GetPathTarget() },
                AbilityTargetType.TriggerTarget => new List<BattleUnit>() { ctx.TriggerTarget },
                AbilityTargetType.TriggerSource => new List<BattleUnit>() { ctx.TriggerSource },
                AbilityTargetType.AllAllies => livingAllies.Cast<BattleUnit>().ToList(),
                AbilityTargetType.AllEnemies => livingEnemies.Cast<BattleUnit>().ToList(),
                AbilityTargetType.AllEnemiesOnPath => caster.Path.Where(u => u is BattleChampion && u.IsAlive).ToList(),
                AbilityTargetType.LowestHpAlly => livingAllies.OrderBy(c => c.Hp).ThenBy(c => c.Id).Take(1).Cast<BattleUnit>().ToList(),
                _ => throw new Exception($"Target type {ctx.Def.Target} not handled.")
            };

            return targets.Where(t => t != null && t.IsAlive).ToList();
        }

        #endregion

        #region Intents (called by effects)

        public void AddDamageIntent(DamageIntent intent) => DamageQueue.Enqueue(intent);
        public void AddHealIntent(HealIntent intent) => HealIntents.Add(intent);
        public void AddStatChangeIntent(StatChangeIntent intent) => StatChangeIntents.Add(intent);
        public void AddDodge(BattleUnit unit) => Dodging.Add(unit);

        private void AddHpChange(BattleUnit unit, int amount)
        {
            HpChanges.TryGetValue(unit, out int current);
            HpChanges[unit] = current + amount;
        }

        #endregion

        #region Snapshots

        public BattleFrame CreateFrame(List<BattleEvent> events)
        {
            BattleFrame frame = new BattleFrame()
            {
                Tick = Tick,
                Events = events,
                Units = new UnitSnapshot[Units.Count],
            };

            foreach (BattleUnit unit in Units)
            {
                UnitSnapshot snap = new UnitSnapshot()
                {
                    UnitId = unit.Id,
                    Hp = unit.Hp,
                    MaxHp = unit.MaxHp,
                    IsAlive = unit.IsAlive,
                };

                if (unit is BattleChampion c)
                {
                    snap.Power = c.GetStat(ChampionStat.Power);
                    snap.Armor = c.GetStat(ChampionStat.Armor);
                    snap.AttackCooldown = c.GetStat(ChampionStat.AttackCooldown);
                    snap.TicksSinceAttack = Math.Min(c.TicksSinceAttack, snap.AttackCooldown);
                    snap.TargetId = c.IsAlive ? (c.GetPathTarget()?.Id ?? -1) : -1;
                    snap.Abilities = new AbilitySnapshot[c.Abilities.Count];
                    for (int i = 0; i < c.Abilities.Count; i++)
                    {
                        AbilityRuntime a = c.Abilities[i];
                        AbilitySnapshot aSnap = new AbilitySnapshot();
                        if (a.HasCooldown)
                        {
                            aSnap.HasProgress = true;
                            aSnap.Max = a.Cooldown;
                            aSnap.Current = Math.Min(a.TicksSinceCast, a.Cooldown);
                        }
                        else if (a.Def.Condition != null && a.Def.Condition.TryGetProgress(c, a, out int cur, out int max))
                        {
                            aSnap.HasProgress = true;
                            aSnap.Current = cur;
                            aSnap.Max = max;
                        }
                        snap.Abilities[i] = aSnap;
                    }
                }

                frame.Units[unit.Id] = snap;
            }
            return frame;
        }

        #endregion
    }
}
