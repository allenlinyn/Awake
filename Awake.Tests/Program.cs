using Awake.Core;

static void Assert(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

var clock = new TestClock();
var timed = AwakeSession.Timed(TimeSpan.FromMinutes(30), clock);
Assert(timed.Remaining == TimeSpan.FromMinutes(30), "Initial duration");
clock.Advance(TimeSpan.FromMinutes(29));
Assert(timed.Remaining == TimeSpan.FromMinutes(1), "Remaining duration");
clock.Advance(TimeSpan.FromMinutes(2));
Assert(timed.IsExpired && timed.Remaining == TimeSpan.Zero, "Timed expiration");

var until = AwakeSession.Until(clock.GetUtcNow().AddHours(1), clock);
clock.SetUtcNow(clock.GetUtcNow().AddHours(2));
Assert(until.IsExpired, "Deadline follows wall clock");
var monotonic = AwakeSession.Timed(TimeSpan.FromMinutes(10), clock);
clock.SetUtcNow(clock.GetUtcNow().AddDays(1));
Assert(monotonic.Remaining == TimeSpan.FromMinutes(10), "Duration ignores wall-clock changes");
Assert(!AwakeSession.Indefinite(clock).IsExpired && !AwakeSession.Off(clock).IsActive, "Indefinite and off");

try { AwakeSession.Timed(TimeSpan.Zero, clock); throw new Exception("Accepted zero duration"); }
catch (ArgumentOutOfRangeException) { }
try { AwakeSession.Until(clock.GetUtcNow(), clock); throw new Exception("Accepted past deadline"); }
catch (ArgumentOutOfRangeException) { }

Assert(ExecutionFlags.ForSession(false, true, false) == ExecutionFlags.Continuous, "Off flags");
Assert(ExecutionFlags.ForSession(true, false, false) == (ExecutionFlags.Continuous | ExecutionFlags.SystemRequired), "System flags");
Assert(ExecutionFlags.ForSession(true, true, false) == (ExecutionFlags.Continuous | ExecutionFlags.SystemRequired | ExecutionFlags.DisplayRequired), "Display flags");
Assert(ExecutionFlags.ForSession(true, true, true) == (ExecutionFlags.Continuous | ExecutionFlags.SystemRequired), "Locked flags");
Console.WriteLine("All Awake core checks passed.");

sealed class TestClock : TimeProvider
{
    private DateTimeOffset utc = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private long timestamp;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => timestamp;
    public override DateTimeOffset GetUtcNow() => utc;
    public void Advance(TimeSpan elapsed) { timestamp += elapsed.Ticks; utc += elapsed; }
    public void SetUtcNow(DateTimeOffset value) => utc = value;
}
