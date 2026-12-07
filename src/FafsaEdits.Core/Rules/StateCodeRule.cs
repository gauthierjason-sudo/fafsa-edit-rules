using System.Collections.Frozen;
using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>
/// E006: state of legal residence must be a valid two-letter USPS code. Accepts the 50 states,
/// DC and the five inhabited US territories (FAFSA lets residents of these apply).
/// Input is trimmed and upper-cased first, so " ca " is accepted.
/// </summary>
public sealed class StateCodeRule : IEditRule
{
    public static readonly FrozenSet<string> ValidCodes = new[]
    {
        "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "FL", "GA",
        "HI", "ID", "IL", "IN", "IA", "KS", "KY", "LA", "ME", "MD",
        "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ",
        "NM", "NY", "NC", "ND", "OH", "OK", "OR", "PA", "RI", "SC",
        "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY",
        "DC",                               // District of Columbia
        "AS", "GU", "MP", "PR", "VI",       // American Samoa, Guam, N. Mariana Islands, Puerto Rico, US Virgin Islands
    }.ToFrozenSet(StringComparer.Ordinal);

    private const string Field = "stateOfResidence";

    public string Id => "E006";
    public string Name => "State Code";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Enter the two-letter postal code for the state of legal residence, for example CA or NY.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        var code = application.StateOfResidence?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            return RuleCheck.Fail("State of residence is missing.", Field);
        }

        return ValidCodes.Contains(code.ToUpperInvariant())
            ? RuleCheck.Pass()
            : RuleCheck.Fail($"'{code}' is not a valid US state or territory code.", Field);
    }
}
