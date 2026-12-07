using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class HouseholdLogicRuleTests
{
    private readonly HouseholdLogicRule _rule = new();

    private RuleCheck Check(int? household, int? college) =>
        _rule.Evaluate(TestData.ValidApplication() with { Household = new Household { NumberInHousehold = household, NumberInCollege = college } }, Engines.Context());

    [Theory]
    [InlineData(4, 1)]
    [InlineData(2, 2)]
    [InlineData(1, 1)]
    public void College_at_or_below_household_passes(int household, int college) =>
        Assert.Equal(RuleOutcome.Passed, Check(household, college).Outcome);

    [Fact]
    public void College_above_household_fails()
    {
        var check = Check(2, 5);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal("Number in college (5) cannot exceed number in household (2).", check.Message);
    }

    [Fact]
    public void One_over_fails() => Assert.Equal(RuleOutcome.Failed, Check(3, 4).Outcome);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(-1, 1)]
    public void Counts_below_one_fail(int household, int college)
    {
        var check = Check(household, college);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("at least 1", check.Message);
    }

    [Theory]
    [InlineData(null, 1, "household.numberInHousehold")]
    [InlineData(4, null, "household.numberInCollege")]
    public void Missing_count_fails_and_names_the_field(int? household, int? college, string field)
    {
        var check = Check(household, college);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal([field], check.Fields);
    }

    [Fact]
    public void Missing_household_section_fails() =>
        Assert.Equal(RuleOutcome.Failed, _rule.Evaluate(TestData.ValidApplication() with { Household = null }, Engines.Context()).Outcome);
}
