using System.Collections.Concurrent;
using FafsaEdits.Core.Engine;

namespace FafsaEdits.Api.Metrics;

/// <summary>
/// Simple in-process counters, served at GET /metrics. Thread-safe and cheap.
/// In production these would be published to a metrics system (Prometheus, OpenTelemetry) instead.
/// </summary>
public sealed class ValidationMetrics
{
    private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
    private long _applicationsValidated;
    private readonly ConcurrentDictionary<ApplicationStatus, long> _byStatus = new();
    private readonly ConcurrentDictionary<string, long> _failuresByRule = new(StringComparer.Ordinal);

    public void Record(ValidationResult result)
    {
        Interlocked.Increment(ref _applicationsValidated);
        _byStatus.AddOrUpdate(result.Status, 1, (_, n) => n + 1);
        foreach (var failed in result.Results.Where(r => r.Outcome == RuleOutcome.Failed))
        {
            _failuresByRule.AddOrUpdate(failed.RuleId, 1, (_, n) => n + 1);
        }
    }

    public MetricsSnapshot Snapshot() => new(
        _startedAt,
        Interlocked.Read(ref _applicationsValidated),
        Enum.GetValues<ApplicationStatus>().ToDictionary(s => s.ToString(), s => _byStatus.GetValueOrDefault(s)),
        new SortedDictionary<string, long>(_failuresByRule));
}

public sealed record MetricsSnapshot(
    DateTimeOffset StartedAt,
    long ApplicationsValidated,
    IReadOnlyDictionary<string, long> ByStatus,
    IReadOnlyDictionary<string, long> FailuresByRule);
