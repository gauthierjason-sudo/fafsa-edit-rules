using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Engine;

/// <summary>
/// One FAFSA edit. Rules are stateless and independent of each other, so they can
/// run in any order and be shared across threads. To add a rule, create a class that
/// implements this interface in this assembly; it is picked up automatically.
/// </summary>
public interface IEditRule
{
    /// <summary>Stable identifier used in results, logs and configuration, for example "E001".</summary>
    string Id { get; }

    string Name { get; }

    /// <summary>Severity used unless configuration overrides it.</summary>
    Severity DefaultSeverity { get; }

    /// <summary>Guidance shown to the user when the rule fails.</summary>
    string HowToFix { get; }

    RuleCheck Evaluate(FafsaApplication application, RuleContext context);
}
