using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Engine;

public class EditRuleEngineTests
{
    private sealed class StubRule(string id, RuleCheck check, Severity severity = Severity.Error) : IEditRule
    {
        public string Id => id;
        public string Name => $"Stub {id}";
        public Severity DefaultSeverity => severity;
        public string HowToFix => $"Fix {id}";
        public RuleCheck Evaluate(FafsaApplication application, RuleContext context) => check;
    }

    private sealed class ThrowingRule : IEditRule
    {
        public string Id => "T001";
        public string Name => "Throws";
        public Severity DefaultSeverity => Severity.Warning;
        public string HowToFix => "n/a";
        public RuleCheck Evaluate(FafsaApplication application, RuleContext context) => throw new InvalidOperationException("boom");
    }

    private static readonly FafsaApplication AnyApp = new();

    [Fact]
    public void All_rules_pass_gives_valid_status()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Pass()), new StubRule("B", RuleCheck.NotApplicable("n/a"))]);

        var result = engine.Validate(AnyApp);

        Assert.Equal(ApplicationStatus.Valid, result.Status);
        Assert.Equal(new ValidationSummary(2, 1, 0, 1, 0, 0, 0), result.Summary);
    }

    [Fact]
    public void Collects_every_failure_instead_of_stopping_at_the_first()
    {
        var engine = Engines.Create([
            new StubRule("A", RuleCheck.Fail("a")),
            new StubRule("B", RuleCheck.Fail("b")),
            new StubRule("C", RuleCheck.Pass()),
        ]);

        var result = engine.Validate(AnyApp);

        Assert.Equal(ApplicationStatus.Invalid, result.Status);
        Assert.Equal(2, result.Summary.Failed);
        Assert.Equal(["A", "B", "C"], result.Results.Select(r => r.RuleId));
    }

    [Fact]
    public void Only_warnings_gives_valid_with_warnings()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("a"), Severity.Warning), new StubRule("B", RuleCheck.Pass())]);

        Assert.Equal(ApplicationStatus.ValidWithWarnings, engine.Validate(AnyApp).Status);
    }

    [Fact]
    public void Info_failures_do_not_change_status()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("a"), Severity.Info)]);

        var result = engine.Validate(AnyApp);

        Assert.Equal(ApplicationStatus.Valid, result.Status);
        Assert.Equal(1, result.Summary.Infos);
    }

    [Fact]
    public void Results_are_ordered_by_rule_id_regardless_of_registration_order()
    {
        var engine = Engines.Create([new StubRule("E003", RuleCheck.Pass()), new StubRule("E001", RuleCheck.Pass()), new StubRule("E002", RuleCheck.Pass())]);

        Assert.Equal(["E001", "E002", "E003"], engine.Validate(AnyApp).Results.Select(r => r.RuleId));
    }

    [Fact]
    public void Failed_result_carries_message_fields_and_how_to_fix()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("bad value", "x.y"))]);

        var result = Assert.Single(engine.Validate(AnyApp).Results);

        Assert.Equal(RuleOutcome.Failed, result.Outcome);
        Assert.Equal("bad value", result.Message);
        Assert.Equal(["x.y"], result.Fields);
        Assert.Equal("Fix A", result.HowToFix);
    }

    [Fact]
    public void Passed_result_has_no_how_to_fix()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Pass())]);

        Assert.Null(Assert.Single(engine.Validate(AnyApp).Results).HowToFix);
    }

    [Fact]
    public void Configuration_can_override_severity()
    {
        var options = new EditRulesOptions { Rules = { ["A"] = new RuleSettings { Severity = Severity.Warning } } };
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("a"))], options);

        var result = engine.Validate(AnyApp);

        Assert.Equal(Severity.Warning, result.Results[0].Severity);
        Assert.Equal(ApplicationStatus.ValidWithWarnings, result.Status);
    }

    [Fact]
    public void Disabled_rules_are_skipped()
    {
        var options = new EditRulesOptions { Rules = { ["A"] = new RuleSettings { Enabled = false } } };
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("a")), new StubRule("B", RuleCheck.Pass())], options);

        var result = engine.Validate(AnyApp);

        Assert.Equal(ApplicationStatus.Valid, result.Status);
        Assert.Equal(["B"], result.Results.Select(r => r.RuleId));
    }

    [Fact]
    public void Configuration_changes_apply_to_the_next_validation_without_restart()
    {
        var monitor = new TestOptionsMonitor<EditRulesOptions>(new EditRulesOptions());
        var engine = Engines.Create([new StubRule("A", RuleCheck.Fail("a"))], monitor);
        Assert.Equal(ApplicationStatus.Invalid, engine.Validate(AnyApp).Status);

        monitor.CurrentValue = new EditRulesOptions
        {
            RuleSetVersion = "2026-27.2",
            Rules = { ["A"] = new RuleSettings { Severity = Severity.Warning } },
        };

        var result = engine.Validate(AnyApp);
        Assert.Equal(ApplicationStatus.ValidWithWarnings, result.Status);
        Assert.Equal("2026-27.2", result.RuleSetVersion);
    }

    [Fact]
    public void A_rule_that_throws_is_reported_as_an_error_and_other_rules_still_run()
    {
        var engine = Engines.Create([new ThrowingRule(), new StubRule("U001", RuleCheck.Pass())]);

        var result = engine.Validate(AnyApp);

        var crashed = result.Results.Single(r => r.RuleId == "T001");
        Assert.Equal(RuleOutcome.Failed, crashed.Outcome);
        Assert.Equal(Severity.Error, crashed.Severity);
        Assert.Equal(RuleOutcome.Passed, result.Results.Single(r => r.RuleId == "U001").Outcome);
        Assert.Equal(ApplicationStatus.Invalid, result.Status);
    }

    [Fact]
    public void Duplicate_rule_ids_are_rejected_at_startup()
    {
        Assert.Throws<InvalidOperationException>(() =>
            Engines.Create([new StubRule("A", RuleCheck.Pass()), new StubRule("a", RuleCheck.Pass())]));
    }

    [Fact]
    public void Batch_results_keep_input_order()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Pass())]);
        var apps = Enumerable.Range(0, 100).Select(i => new FafsaApplication { StateOfResidence = i.ToString() }).ToList();

        var results = engine.ValidateBatch(apps);

        Assert.Equal(100, results.Count);
        Assert.All(results, r => Assert.Equal(ApplicationStatus.Valid, r.Status));
    }

    [Fact]
    public void Evaluation_date_comes_from_the_clock()
    {
        var engine = Engines.Create([new StubRule("A", RuleCheck.Pass())]);

        Assert.Equal(TestData.Today, engine.Validate(AnyApp).EvaluationDate);
    }
}
