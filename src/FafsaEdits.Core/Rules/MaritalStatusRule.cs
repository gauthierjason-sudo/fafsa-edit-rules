using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>
/// E007 (conditional): a married student must give spouse information: first name, last name
/// and SSN. Skipped for students who are not married. The SSN's format is checked by E002.
/// </summary>
public sealed class MaritalStatusRule : IEditRule
{
    public string Id => "E007";
    public string Name => "Marital Status";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Married students must provide the spouse's first name, last name and Social Security Number.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        if (!application.IsMarried)
        {
            return RuleCheck.NotApplicable("Only applies to married students.");
        }

        var spouse = application.SpouseInfo;
        var missing = new List<(string Field, string Label)>();
        if (string.IsNullOrWhiteSpace(spouse?.FirstName))
        {
            missing.Add(("spouseInfo.firstName", "first name"));
        }

        if (string.IsNullOrWhiteSpace(spouse?.LastName))
        {
            missing.Add(("spouseInfo.lastName", "last name"));
        }

        if (string.IsNullOrWhiteSpace(spouse?.Ssn))
        {
            missing.Add(("spouseInfo.ssn", "SSN"));
        }

        if (missing.Count == 0)
        {
            return RuleCheck.Pass();
        }

        var message = spouse is null
            ? "Spouse information is required because the student is married."
            : $"Spouse details missing: {string.Join(", ", missing.Select(m => m.Label))}. These are required because the student is married.";
        return RuleCheck.Fail(message, [.. missing.Select(m => m.Field)]);
    }
}
