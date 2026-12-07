using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class IncomeNotNegativeRuleTests
{
    private readonly IncomeNotNegativeRule _rule = new();

    private RuleCheck Check(decimal? student, decimal? parent) =>
        _rule.Evaluate(TestData.ValidApplication() with { Income = new Income { StudentIncome = student, ParentIncome = parent } }, Engines.Context());

    [Theory]
    [InlineData(5000.0, 65000.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(null, null)]
    [InlineData(0.01, null)]
    public void Zero_positive_or_missing_amounts_pass(double? student, double? parent) =>
        Assert.Equal(RuleOutcome.Passed, Check((decimal?)student, (decimal?)parent).Outcome);

    [Fact]
    public void Negative_student_income_fails()
    {
        var check = Check(-1000, 65000);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal(["income.studentIncome"], check.Fields);
        Assert.Equal("Student income cannot be negative.", check.Message);
    }

    [Fact]
    public void Negative_parent_income_fails()
    {
        var check = Check(5000, -0.01m);

        Assert.Equal(["income.parentIncome"], check.Fields);
    }

    [Fact]
    public void Both_negative_are_reported_together()
    {
        var check = Check(-1, -1);

        Assert.Equal(["income.studentIncome", "income.parentIncome"], check.Fields);
        Assert.Equal("Student income and Parent income cannot be negative.", check.Message);
    }

    [Fact]
    public void No_income_section_is_not_applicable() =>
        Assert.Equal(RuleOutcome.NotApplicable, _rule.Evaluate(TestData.ValidApplication() with { Income = null }, Engines.Context()).Outcome);
}
