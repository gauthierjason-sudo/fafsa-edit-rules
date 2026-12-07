using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>E004: every income amount that is reported must be zero or more. Missing amounts are not checked here.</summary>
public sealed class IncomeNotNegativeRule : IEditRule
{
    public string Id => "E004";
    public string Name => "Income Validation";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Income amounts cannot be negative. Enter 0 if there was no income, or report losses as 0.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        var income = application.Income;
        if (income is null)
        {
            return RuleCheck.NotApplicable("No income was reported.");
        }

        var negative = new List<(string Field, string Label)>();
        if (income.StudentIncome < 0)
        {
            negative.Add(("income.studentIncome", "Student income"));
        }

        if (income.ParentIncome < 0)
        {
            negative.Add(("income.parentIncome", "Parent income"));
        }

        return negative.Count == 0
            ? RuleCheck.Pass()
            : RuleCheck.Fail(
                $"{string.Join(" and ", negative.Select(n => n.Label))} cannot be negative.",
                [.. negative.Select(n => n.Field)]);
    }
}
