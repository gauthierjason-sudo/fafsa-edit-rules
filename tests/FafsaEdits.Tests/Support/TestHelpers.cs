using FafsaEdits.Core.Engine;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FafsaEdits.Tests.Support;

/// <summary>A clock frozen at a given date, so age calculations are repeatable.</summary>
public sealed class FixedTimeProvider(DateOnly today) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Options holder whose value tests can swap to simulate a configuration change.</summary>
public sealed class TestOptionsMonitor<T>(T value) : IOptionsMonitor<T>
{
    public T CurrentValue { get; set; } = value;

    public T Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<T, string?> listener) => null;
}

public static class Engines
{
    public static RuleContext Context(EditRulesOptions? options = null) =>
        new(TestData.Today, options ?? new EditRulesOptions());

    public static EditRuleEngine Create(IEnumerable<IEditRule> rules, EditRulesOptions? options = null) =>
        Create(rules, new TestOptionsMonitor<EditRulesOptions>(options ?? new EditRulesOptions()));

    public static EditRuleEngine Create(IEnumerable<IEditRule> rules, IOptionsMonitor<EditRulesOptions> options) =>
        new(rules, options, new FixedTimeProvider(TestData.Today), NullLogger<EditRuleEngine>.Instance);
}
