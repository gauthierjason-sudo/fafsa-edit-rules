namespace FafsaEdits.Core.Engine;

public enum RuleOutcome
{
    Passed,
    Failed,

    /// <summary>The rule's condition did not apply (for example, the spouse rule for a single student).</summary>
    NotApplicable,
}

/// <summary>What a single rule decided, before engine settings (such as severity) are applied.</summary>
public sealed record RuleCheck(RuleOutcome Outcome, string? Message = null, IReadOnlyList<string>? Fields = null)
{
    public static RuleCheck Pass() => new(RuleOutcome.Passed);

    public static RuleCheck NotApplicable(string reason) => new(RuleOutcome.NotApplicable, reason);

    public static RuleCheck Fail(string message, params string[] fields) => new(RuleOutcome.Failed, message, fields);
}

/// <summary>The reported result of one rule for one application.</summary>
public sealed record RuleResult
{
    public required string RuleId { get; init; }
    public required string RuleName { get; init; }
    public required Severity Severity { get; init; }
    public required RuleOutcome Outcome { get; init; }

    /// <summary>What is wrong (failed) or why the rule was skipped (not applicable).</summary>
    public string? Message { get; init; }

    /// <summary>JSON paths of the fields involved, so a client can highlight them.</summary>
    public IReadOnlyList<string> Fields { get; init; } = [];

    /// <summary>How to correct the problem. Only set when the rule failed.</summary>
    public string? HowToFix { get; init; }
}
