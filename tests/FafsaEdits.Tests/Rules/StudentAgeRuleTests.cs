using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class StudentAgeRuleTests
{
    private readonly StudentAgeRule _rule = new();

    private RuleCheck Check(DateOnly? dob, EditRulesOptions? options = null) =>
        _rule.Evaluate(TestData.ValidApplication().WithStudent(s => s with { DateOfBirth = dob }), Engines.Context(options));

    [Fact]
    public void Adult_passes() => Assert.Equal(RuleOutcome.Passed, Check(new DateOnly(2003, 5, 15)).Outcome);

    [Fact]
    public void Exactly_14_today_passes() => Assert.Equal(RuleOutcome.Passed, Check(new DateOnly(2012, 12, 7)).Outcome);

    [Fact]
    public void One_day_short_of_14_fails()
    {
        var check = Check(new DateOnly(2012, 12, 8));

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("13 years old", check.Message);
        Assert.Equal(["studentInfo.dateOfBirth"], check.Fields);
    }

    [Fact]
    public void Young_child_fails() => Assert.Equal(RuleOutcome.Failed, Check(new DateOnly(2015, 1, 1)).Outcome);

    [Fact]
    public void Missing_date_of_birth_fails()
    {
        var check = Check(null);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("missing", check.Message);
    }

    [Fact]
    public void Missing_student_info_fails()
    {
        var check = _rule.Evaluate(TestData.ValidApplication() with { StudentInfo = null }, Engines.Context());

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
    }

    [Fact]
    public void Future_date_of_birth_fails()
    {
        var check = Check(new DateOnly(2030, 1, 1));

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("future", check.Message);
    }

    [Fact]
    public void Minimum_age_comes_from_configuration()
    {
        var options = new EditRulesOptions { MinimumStudentAge = 25 };

        Assert.Equal(RuleOutcome.Failed, Check(new DateOnly(2003, 5, 15), options).Outcome);
    }

    [Theory]
    [InlineData("2008-02-29", "2022-02-28", 13)]
    [InlineData("2008-02-29", "2022-03-01", 14)]
    [InlineData("2008-02-29", "2024-02-29", 16)]
    [InlineData("2000-12-31", "2014-12-30", 13)]
    [InlineData("2000-12-31", "2014-12-31", 14)]
    public void Age_calculation_handles_birthdays_and_leap_years(string dob, string on, int expected) =>
        Assert.Equal(expected, StudentAgeRule.AgeOn(DateOnly.Parse(dob), DateOnly.Parse(on)));
}
