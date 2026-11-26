using System.Collections.Generic;

namespace DraftAutoBattler
{
    public class BattleResult
    {
        public bool IsDraw;
        public BattleSide Winner;
        public int EndTick;
        public int BlueNexusHp;
        public int RedNexusHp;

        public override string ToString()
        {
            if (IsDraw) return $"Draw at tick {EndTick}";
            int loserHp = Winner == BattleSide.Blue ? RedNexusHp : BlueNexusHp;
            return $"{Winner.Label()} wins at tick {EndTick} (enemy nexus overkill {-loserHp})";
        }
    }

    public struct AbilitySnapshot
    {
        public bool HasProgress;
        public int Current;
        public int Max;
    }

    /// <summary>
    /// The state of one unit at the end of a tick.
    /// </summary>
    public class UnitSnapshot
    {
        public int UnitId;
        public int Hp;
        public int MaxHp;
        public bool IsAlive;

        // Champion only
        public int Power;
        public int Armor;
        public int AttackCooldown;
        public int TicksSinceAttack;
        public int TargetId = -1;
        public AbilitySnapshot[] Abilities;
    }

    /// <summary>
    /// The state of all units at the end of a tick plus everything that happened during that tick.
    /// </summary>
    public class BattleFrame
    {
        public int Tick;
        public UnitSnapshot[] Units;
        public List<BattleEvent> Events;
    }

    /// <summary>
    /// A fully simulated battle: the setup, a snapshot of every tick and the result.
    /// <br/> Frame 0 is the initial state, frame N the state after tick N.
    /// </summary>
    public class BattleRecord
    {
        public BattleSetup Setup { get; private set; }

        /// <summary>The battle after simulation. Use for unit ids/labels, not for state (use the frames for that).</summary>
        public Battle Battle { get; private set; }

        public List<BattleFrame> Frames { get; private set; } = new List<BattleFrame>();
        public BattleResult Result => Battle.Result;
        public int LastTick => Frames.Count - 1;

        private BattleRecord() { }

        public static BattleRecord Simulate(BattleSetup setup)
        {
            Battle battle = new Battle(setup);
            BattleRecord record = new BattleRecord() { Setup = setup, Battle = battle };

            record.Frames.Add(battle.CreateFrame(new List<BattleEvent>()));
            while (!battle.IsOver)
            {
                List<BattleEvent> events = battle.ExecuteTick();
                record.Frames.Add(battle.CreateFrame(events));
            }
            return record;
        }
    }
}
