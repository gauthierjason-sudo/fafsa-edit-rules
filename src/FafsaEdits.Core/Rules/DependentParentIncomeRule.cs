using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;

namespace FafsaEdits.Core.Rules;

/// <summary>
/// E003 (conditional): a dependent student must report parent income. Zero is a valid answer;
/// only a missing value fails. Skipped for independent students. Whether the amount is
/// negative is rule E004's job.
/// </summary>
public sealed class DependentParentIncomeRule : IEditRule
{
    public string Id => "E003";
    public string Name => "Dependent Parent Income";
    public Severity DefaultSeverity => Severity.Error;
    public string HowToFix => "Dependent students must report their parents' income. Enter 0 if the parents had no income.";

    public RuleCheck Evaluate(FafsaApplication application, RuleContext context)
    {
        if (!application.IsDependent)
        {
            return RuleCheck.NotApplicable("Only applies to dependent students.");
        }

        return application.Income?.ParentIncome is null
            ? RuleCheck.Fail("Parent income is required because the student is dependent.", "income.parentIncome")
            : RuleCheck.Pass();
    }
}
