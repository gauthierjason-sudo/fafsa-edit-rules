namespace FafsaEdits.Core.Engine;

/// <summary>
/// Inputs a rule needs besides the application itself. Passing "today" in, instead of
/// reading the clock inside rules, keeps rules deterministic and easy to test.
/// </summary>
public sealed record RuleContext(DateOnly EvaluationDate, EditRulesOptions Options);
