using FafsaEdits.Core;
using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Engine;

/// <summary>Runs the real rule set end to end against the assignment's sample applications.</summary>
public class AllRulesTests
{
    private static EditRuleEngine RealEngine(EditRulesOptions? options = null) =>
        Engines.Create(ServiceCollectionExtensions.DiscoverRuleTypes().Select(t => (IEditRule)Activator.CreateInstance(t)!), options);

    [Fact]
    public void All_seven_rules_are_discovered()
    {
        Assert.Equal(["E001", "E002", "E003", "E004", "E005", "E006", "E007"], RealEngine().Rules.Select(r => r.Id));
    }

    [Fact]
    public void Sample_valid_application_is_valid()
    {
        var result = RealEngine().Validate(TestData.ValidApplication());

        Assert.Equal(ApplicationStatus.Valid, result.Status);
        Assert.Equal(0, result.Summary.Failed);
        Assert.Equal(6, result.Summary.Passed);
        // E007 (spouse) does not apply to a single student.
        Assert.Equal(RuleOutcome.NotApplicable, result.Results.Single(r => r.RuleId == "E007").Outcome);
    }

    [Fact]
    public void Sample_invalid_application_reports_all_seven_violations()
    {
        var result = RealEngine().Validate(TestData.InvalidApplication());

        Assert.Equal(ApplicationStatus.Invalid, result.Status);
        Assert.Equal(7, result.Summary.Failed);
        Assert.Equal(7, result.Summary.Errors);
        Assert.All(result.Results, r =>
        {
            Assert.Equal(RuleOutcome.Failed, r.Outcome);
            Assert.False(string.IsNullOrWhiteSpace(r.Message));
            Assert.False(string.IsNullOrWhiteSpace(r.HowToFix));
            Assert.NotEmpty(r.Fields);
        });
    }

    [Fact]
    public void Empty_application_fails_gracefully_without_exceptions()
    {
        var result = RealEngine().Validate(new FafsaApplication());

        Assert.Equal(ApplicationStatus.Invalid, result.Status);
        // Age, SSN, household and state fail; the conditional and income rules do not apply.
        Assert.Equal(["E001", "E002", "E005", "E006"], result.Results.Where(r => r.Outcome == RuleOutcome.Failed).Select(r => r.RuleId));
    }

    [Fact]
    public void Independent_married_student_with_spouse_is_valid()
    {
        var app = TestData.ValidApplication() with
        {
            DependencyStatus = "independent",
            MaritalStatus = "married",
            SpouseInfo = new SpouseInfo { FirstName = "Sam", LastName = "Smith", Ssn = "987-65-4321" },
            Income = new Income { StudentIncome = 30000 },
        };

        var result = RealEngine().Validate(app);

        Assert.Equal(ApplicationStatus.Valid, result.Status);
        Assert.Equal(RuleOutcome.NotApplicable, result.Results.Single(r => r.RuleId == "E003").Outcome);
    }
}
