namespace Awake.Core;

public enum SessionMode { Off, Indefinite, Timed, Until }

public sealed class AwakeSession
{
    private readonly TimeProvider clock;
    private readonly long started;
    private readonly TimeSpan duration;
    private readonly DateTimeOffset deadline;

    private AwakeSession(SessionMode mode, TimeProvider clock, TimeSpan duration = default, DateTimeOffset deadline = default)
    {
        Mode = mode;
        this.clock = clock;
        this.duration = duration;
        this.deadline = deadline;
        started = clock.GetTimestamp();
    }

    public SessionMode Mode { get; }
    public bool IsActive => Mode != SessionMode.Off;

    public static AwakeSession Off(TimeProvider? clock = null) => new(SessionMode.Off, clock ?? TimeProvider.System);
    public static AwakeSession Indefinite(TimeProvider? clock = null) => new(SessionMode.Indefinite, clock ?? TimeProvider.System);

    public static AwakeSession Timed(TimeSpan duration, TimeProvider? clock = null)
    {
        if (duration <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        return new(SessionMode.Timed, clock ?? TimeProvider.System, duration);
    }

    public static AwakeSession Until(DateTimeOffset deadline, TimeProvider? clock = null)
    {
        clock ??= TimeProvider.System;
        if (deadline <= clock.GetUtcNow()) throw new ArgumentOutOfRangeException(nameof(deadline));
        return new(SessionMode.Until, clock, deadline: deadline);
    }

    public TimeSpan? Remaining => Mode switch
    {
        SessionMode.Timed => Clamp(duration - clock.GetElapsedTime(started)),
        SessionMode.Until => Clamp(deadline - clock.GetUtcNow()),
        _ => null
    };

    public bool IsExpired => Remaining is { } remaining && remaining <= TimeSpan.Zero;

    private static TimeSpan Clamp(TimeSpan value) => value < TimeSpan.Zero ? TimeSpan.Zero : value;
}

public static class ExecutionFlags
{
    public const uint Continuous = 0x80000000;
    public const uint SystemRequired = 0x00000001;
    public const uint DisplayRequired = 0x00000002;

    public static uint ForSession(bool active, bool keepDisplayOn, bool locked) => !active
        ? Continuous
        : Continuous | SystemRequired | (keepDisplayOn && !locked ? DisplayRequired : 0u);
}
