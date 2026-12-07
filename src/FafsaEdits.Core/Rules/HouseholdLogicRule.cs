using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>
/// E005: the number of household members in college cannot exceed the number in the household.
/// Both numbers are required and must be at least 1, because the student counts in both.
/// </summary>
public sealed class HouseholdLogicRule : IEditRule
{
    private const string HouseholdField = "household.numberInHousehold";
    private const string CollegeField = "household.numberInCollege";

    public string Id => "E005";
    public string Name => "Household Logic";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Check the household numbers. Count the student in both, and the number in college cannot be more than the number in the household.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        var inHousehold = application.Household?.NumberInHousehold;
        var inCollege = application.Household?.NumberInCollege;

        var missing = new List<string>();
        if (inHousehold is null)
        {
            missing.Add(HouseholdField);
        }

        if (inCollege is null)
        {
            missing.Add(CollegeField);
        }

        if (missing.Count > 0)
        {
            return RuleCheck.Fail("Number in household and number in college are both required.", [.. missing]);
        }

        if (inHousehold < 1 || inCollege < 1)
        {
            return RuleCheck.Fail(
                $"Number in household ({inHousehold}) and number in college ({inCollege}) must each be at least 1, because the student is counted in both.",
                HouseholdField, CollegeField);
        }

        return inCollege > inHousehold
            ? RuleCheck.Fail(
                $"Number in college ({inCollege}) cannot exceed number in household ({inHousehold}).",
                CollegeField, HouseholdField)
            : RuleCheck.Pass();
    }
}
