using System;

namespace DraftAutoBattler
{
    /// <summary>
    /// Direction in which a tunable value is considered better. Used by the patch system to determine buff/nerf direction.
    /// </summary>
    public enum BetterWhen
    {
        Higher,
        Lower
    }

    /// <summary>
    /// A numeric value that can be changed by patches (base stats and every number within an ability).
    /// <br/> Defs only hold the original blueprint values. At runtime, tunables are always cloned into a ChampionVersion so defs are never changed.
    /// </summary>
    public class Tunable
    {
        public int Value { get; set; }
        public int Min { get; private set; }
        public int Max { get; private set; }
        public int Step { get; private set; }
        public BetterWhen BetterWhen { get; private set; }

        public Tunable(int value, int min, int max, int step, BetterWhen betterWhen)
        {
            Value = value;
            Min = min;
            Max = max;
            Step = step;
            BetterWhen = betterWhen;
        }

        public Tunable Clone() => new Tunable(Value, Min, Max, Step, BetterWhen);

        public bool IsWithinBounds => Value >= Min && Value <= Max;

        /// <summary>
        /// Changes the value by the given amount of steps in the buff or nerf direction and clamps it to min/max.
        /// <br/> Returns the actual change in value.
        /// </summary>
        public int ApplySteps(int steps, bool buff)
        {
            int direction = (buff == (BetterWhen == BetterWhen.Higher)) ? 1 : -1;
            int oldValue = Value;
            Value = Math.Clamp(Value + direction * steps * Step, Min, Max);
            return Value - oldValue;
        }

        public override string ToString() => Value.ToString();
    }
}
