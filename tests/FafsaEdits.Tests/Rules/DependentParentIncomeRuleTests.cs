using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class DependentParentIncomeRuleTests
{
    private readonly DependentParentIncomeRule _rule = new();

    private RuleCheck Check(string? dependency, decimal? parentIncome, bool noIncomeSection = false)
    {
        var app = TestData.ValidApplication() with
        {
            DependencyStatus = dependency,
            Income = noIncomeSection ? null : new Income { StudentIncome = 5000, ParentIncome = parentIncome },
        };
        return _rule.Evaluate(app, Engines.Context());
    }

    [Fact]
    public void Dependent_with_parent_income_passes() => Assert.Equal(RuleOutcome.Passed, Check("dependent", 65000).Outcome);

    [Fact]
    public void Dependent_with_zero_parent_income_passes() => Assert.Equal(RuleOutcome.Passed, Check("dependent", 0).Outcome);

    [Fact]
    public void Dependent_without_parent_income_fails()
    {
        var check = Check("dependent", null);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal(["income.parentIncome"], check.Fields);
    }

    [Fact]
    public void Dependent_without_income_section_fails() =>
        Assert.Equal(RuleOutcome.Failed, Check("dependent", null, noIncomeSection: true).Outcome);

    [Theory]
    [InlineData("DEPENDENT")]
    [InlineData(" Dependent ")]
    public void Dependency_status_is_case_and_space_insensitive(string status) =>
        Assert.Equal(RuleOutcome.Failed, Check(status, null).Outcome);

    [Theory]
    [InlineData("independent")]
    [InlineData(null)]
    public void Not_applicable_unless_dependent(string? status) =>
        Assert.Equal(RuleOutcome.NotApplicable, Check(status, null).Outcome);
}
