using System.Text.RegularExpressions;
using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>
/// E002: the student's SSN must be 9 digits, written as 123456789 or 123-45-6789.
/// A spouse SSN, when one is given, must use the same format. Whether spouse details are
/// required at all is rule E007's job, so a missing spouse SSN is not reported here.
/// Messages never repeat the SSN itself, because results end up in logs and client screens.
/// </summary>
public sealed partial class SsnFormatRule : IEditRule
{
    private const string StudentField = "studentInfo.ssn";
    private const string SpouseField = "spouseInfo.ssn";

    public string Id => "E002";
    public string Name => "SSN Format";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Enter the Social Security Number as 9 digits, for example 123456789 or 123-45-6789.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        var problems = new List<string>();
        var fields = new List<string>();

        var studentSsn = application.StudentInfo?.Ssn;
        if (string.IsNullOrWhiteSpace(studentSsn))
        {
            problems.Add("Student SSN is missing.");
            fields.Add(StudentField);
        }
        else if (!IsValidFormat(studentSsn))
        {
            problems.Add("Student SSN must be exactly 9 digits.");
            fields.Add(StudentField);
        }

        var spouseSsn = application.SpouseInfo?.Ssn;
        if (!string.IsNullOrWhiteSpace(spouseSsn) && !IsValidFormat(spouseSsn))
        {
            problems.Add("Spouse SSN must be exactly 9 digits.");
            fields.Add(SpouseField);
        }

        return problems.Count == 0
            ? RuleCheck.Pass()
            : RuleCheck.Fail(string.Join(" ", problems), [.. fields]);
    }

    public static bool IsValidFormat(string ssn) => SsnPattern().IsMatch(ssn.Trim());

    // Nine digits, optionally grouped 3-2-4 with hyphens. [0-9] rather than \d, because \d also matches non-ASCII digits.
    [GeneratedRegex(@"^(?:[0-9]{9}|[0-9]{3}-[0-9]{2}-[0-9]{4})$")]
    private static partial Regex SsnPattern();
}
