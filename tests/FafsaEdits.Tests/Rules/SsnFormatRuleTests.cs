using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class SsnFormatRuleTests
{
    private readonly SsnFormatRule _rule = new();

    private RuleCheck CheckStudent(string? ssn) =>
        _rule.Evaluate(TestData.ValidApplication().WithStudent(s => s with { Ssn = ssn }), Engines.Context());

    [Theory]
    [InlineData("123456789")]
    [InlineData("123-45-6789")]
    [InlineData(" 123456789 ")]
    public void Valid_formats_pass(string ssn) => Assert.Equal(RuleOutcome.Passed, CheckStudent(ssn).Outcome);

    [Theory]
    [InlineData("invalid")]
    [InlineData("12345678")]
    [InlineData("1234567890")]
    [InlineData("12345678a")]
    [InlineData("123 45 6789")]
    [InlineData("12-345-6789")]
    [InlineData("１２３４５６７８９")] // full-width digits are not ASCII digits
    public void Invalid_formats_fail(string ssn)
    {
        var check = CheckStudent(ssn);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal(["studentInfo.ssn"], check.Fields);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_student_ssn_fails(string? ssn)
    {
        var check = CheckStudent(ssn);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("missing", check.Message);
    }

    [Fact]
    public void Message_does_not_echo_the_ssn()
    {
        var check = CheckStudent("98765432X");

        Assert.DoesNotContain("98765432X", check.Message);
    }

    [Fact]
    public void Invalid_spouse_ssn_fails()
    {
        var app = TestData.ValidApplication() with { SpouseInfo = new SpouseInfo { FirstName = "A", LastName = "B", Ssn = "12" } };

        var check = _rule.Evaluate(app, Engines.Context());

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal(["spouseInfo.ssn"], check.Fields);
    }

    [Fact]
    public void Both_bad_ssns_are_reported_together()
    {
        var app = TestData.ValidApplication().WithStudent(s => s with { Ssn = "bad" })
            with { SpouseInfo = new SpouseInfo { Ssn = "bad" } };

        var check = _rule.Evaluate(app, Engines.Context());

        Assert.Equal(["studentInfo.ssn", "spouseInfo.ssn"], check.Fields);
    }

    [Fact]
    public void Missing_spouse_ssn_is_left_to_the_marital_status_rule()
    {
        var app = TestData.ValidApplication() with { SpouseInfo = new SpouseInfo { FirstName = "A", LastName = "B" } };

        Assert.Equal(RuleOutcome.Passed, _rule.Evaluate(app, Engines.Context()).Outcome);
    }
}
