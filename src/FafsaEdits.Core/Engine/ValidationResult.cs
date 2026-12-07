namespace FafsaEdits.Core.Engine;

public enum ApplicationStatus
{
    /// <summary>Every applicable rule passed.</summary>
    Valid,

    /// <summary>No errors, but at least one warning needs review.</summary>
    ValidWithWarnings,

    /// <summary>At least one error-level rule failed; the application must be corrected.</summary>
    Invalid,
}

public sealed record ValidationSummary(
    int RulesEvaluated,
    int Passed,
    int Failed,
    int NotApplicable,
    int Errors,
    int Warnings,
    int Infos);

/// <summary>The full outcome of running the edit rules against one application.</summary>
public sealed record ValidationResult
{
    public required ApplicationStatus Status { get; init; }
    public required string RuleSetVersion { get; init; }
    public required DateOnly EvaluationDate { get; init; }
    public required ValidationSummary Summary { get; init; }

    /// <summary>One entry per enabled rule, in rule-id order.</summary>
    public required IReadOnlyList<RuleResult> Results { get; init; }
}
