namespace FafsaEdits.Core.Engine;

/// <summary>Rule settings bound from the "EditRules" configuration section.</summary>
public sealed class EditRulesOptions
{
    public const string SectionName = "EditRules";

    /// <summary>Label for the active rule set, echoed in every result for traceability.</summary>
    public string RuleSetVersion { get; set; } = "2026-27.1";

    /// <summary>Minimum student age in whole years (rule E001).</summary>
    public int MinimumStudentAge { get; set; } = 14;

    /// <summary>Per-rule overrides keyed by rule id, for example "E004".</summary>
    public Dictionary<string, RuleSettings> Rules { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class RuleSettings
{
    public bool Enabled { get; set; } = true;

    /// <summary>Overrides the rule's default severity when set.</summary>
    public Severity? Severity { get; set; }
}
