using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class MaritalStatusRuleTests
{
    private readonly MaritalStatusRule _rule = new();

    private static readonly SpouseInfo CompleteSpouse = new() { FirstName = "Sam", LastName = "Smith", Ssn = "987654321" };

    private RuleCheck Check(string? marital, SpouseInfo? spouse) =>
        _rule.Evaluate(TestData.ValidApplication() with { MaritalStatus = marital, SpouseInfo = spouse }, Engines.Context());

    [Fact]
    public void Married_with_complete_spouse_passes() => Assert.Equal(RuleOutcome.Passed, Check("married", CompleteSpouse).Outcome);

    [Fact]
    public void Married_without_spouse_fails()
    {
        var check = Check("married", null);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal("Spouse information is required because the student is married.", check.Message);
        Assert.Equal(["spouseInfo.firstName", "spouseInfo.lastName", "spouseInfo.ssn"], check.Fields);
    }

    [Fact]
    public void Married_with_partial_spouse_names_what_is_missing()
    {
        var check = Check("married", CompleteSpouse with { Ssn = " ", LastName = null });

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal("Spouse details missing: last name, SSN. These are required because the student is married.", check.Message);
        Assert.Equal(["spouseInfo.lastName", "spouseInfo.ssn"], check.Fields);
    }

    [Fact]
    public void Married_status_is_case_insensitive() => Assert.Equal(RuleOutcome.Failed, Check("MARRIED", null).Outcome);

    [Theory]
    [InlineData("single")]
    [InlineData(null)]
    public void Not_applicable_unless_married(string? marital) =>
        Assert.Equal(RuleOutcome.NotApplicable, Check(marital, null).Outcome);
}
