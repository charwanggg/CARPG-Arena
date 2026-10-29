using System;

public enum DurationType
{
    Permanent,
    Turns,
    Rounds
}

public readonly struct BattleDuration
{
    public DurationType Unit { get; }
    public int Remaining { get; }

    public bool IsExpired => Unit != DurationType.Permanent && Remaining == 0;

    private BattleDuration(DurationType unit, int remaining)
    {
        Unit = unit;
        Remaining = remaining;
    }

    public static BattleDuration Permanent => default;

    public static BattleDuration Turns(int count) => Timed(DurationType.Turns, count);

    public static BattleDuration Rounds(int count) => Timed(DurationType.Rounds, count);

    private static BattleDuration Timed(DurationType unit, int count)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Duration must have at least one tick.");

        return new BattleDuration(unit, count);
    }

    public BattleDuration Tick(DurationType clock)
    {
        if (Unit != clock || Unit == DurationType.Permanent || IsExpired)
            return this;

        return new BattleDuration(Unit, Remaining - 1);
    }
}

public interface IDuration
{
    BattleDuration Duration { get; }
    void TickDuration(DurationType clock);
}
