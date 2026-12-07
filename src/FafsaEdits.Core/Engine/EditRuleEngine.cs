using FafsaEdits.Core.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FafsaEdits.Core.Engine;

/// <summary>
/// Runs every enabled edit rule against an application and collects all results.
/// It never stops at the first failure: the applicant should see everything to fix at once.
/// The engine holds no per-request state, so one instance serves all requests.
/// </summary>
public sealed class EditRuleEngine
{
    private readonly IReadOnlyList<IEditRule> _rules;
    private readonly IOptionsMonitor<EditRulesOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EditRuleEngine> _logger;

    public EditRuleEngine(
        IEnumerable<IEditRule> rules,
        IOptionsMonitor<EditRulesOptions> options,
        TimeProvider timeProvider,
        ILogger<EditRuleEngine> logger)
    {
        _rules = rules.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;

        var duplicate = _rules.GroupBy(r => r.Id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Two edit rules share the id '{duplicate.Key}'. Rule ids must be unique.");
        }
    }

    /// <summary>All registered rules, in evaluation order.</summary>
    public IReadOnlyList<IEditRule> Rules => _rules;

    public ValidationResult Validate(FafsaApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        return Validate(application, CreateContext());
    }

    /// <summary>
    /// Validates many applications. All of them use the same rule settings and evaluation date,
    /// even if configuration changes mid-batch. Order of results matches order of input.
    /// </summary>
    public IReadOnlyList<ValidationResult> ValidateBatch(IReadOnlyList<FafsaApplication> applications)
    {
        ArgumentNullException.ThrowIfNull(applications);
        var context = CreateContext();

        // Rules are CPU-only and stateless, so large batches can safely use every core.
        return applications.Count < 32
            ? applications.Select(a => Validate(a, context)).ToList()
            : applications.AsParallel().AsOrdered().Select(a => Validate(a, context)).ToList();
    }

    /// <summary>The severity a rule reports with, after configuration overrides.</summary>
    public Severity EffectiveSeverity(IEditRule rule) => EffectiveSeverity(rule, _options.CurrentValue);

    public bool IsEnabled(IEditRule rule) => IsEnabled(rule, _options.CurrentValue);

    private RuleContext CreateContext() =>
        new(DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime), _options.CurrentValue);

    private ValidationResult Validate(FafsaApplication application, RuleContext context)
    {
        var results = new List<RuleResult>(_rules.Count);
        foreach (var rule in _rules)
        {
            if (IsEnabled(rule, context.Options))
            {
                results.Add(Run(rule, application, context));
            }
        }

        var failed = results.Where(r => r.Outcome == RuleOutcome.Failed).ToList();
        var summary = new ValidationSummary(
            RulesEvaluated: results.Count,
            Passed: results.Count(r => r.Outcome == RuleOutcome.Passed),
            Failed: failed.Count,
            NotApplicable: results.Count(r => r.Outcome == RuleOutcome.NotApplicable),
            Errors: failed.Count(r => r.Severity == Severity.Error),
            Warnings: failed.Count(r => r.Severity == Severity.Warning),
            Infos: failed.Count(r => r.Severity == Severity.Info));

        var status = summary.Errors > 0 ? ApplicationStatus.Invalid
            : summary.Warnings > 0 ? ApplicationStatus.ValidWithWarnings
            : ApplicationStatus.Valid;

        return new ValidationResult
        {
            Status = status,
            RuleSetVersion = context.Options.RuleSetVersion,
            EvaluationDate = context.EvaluationDate,
            Summary = summary,
            Results = results,
        };
    }

    private RuleResult Run(IEditRule rule, FafsaApplication application, RuleContext context)
    {
        var severity = EffectiveSeverity(rule, context.Options);
        RuleCheck check;
        try
        {
            check = rule.Evaluate(application, context);
        }
        catch (Exception ex)
        {
            // A bug in one rule must not hide the other rules' results. Treat the rule as failed
            // with error severity: it is safer to hold an application than to wrongly pass it.
            _logger.LogError(ex, "Edit rule {RuleId} threw while evaluating an application", rule.Id);
            check = RuleCheck.Fail("This check could not be completed because of a system problem.");
            severity = Severity.Error;
        }

        return new RuleResult
        {
            RuleId = rule.Id,
            RuleName = rule.Name,
            Severity = severity,
            Outcome = check.Outcome,
            Message = check.Message,
            Fields = check.Fields ?? [],
            HowToFix = check.Outcome == RuleOutcome.Failed ? rule.HowToFix : null,
        };
    }

    private static bool IsEnabled(IEditRule rule, EditRulesOptions options) =>
        !options.Rules.TryGetValue(rule.Id, out var settings) || settings.Enabled;

    private static Severity EffectiveSeverity(IEditRule rule, EditRulesOptions options) =>
        options.Rules.TryGetValue(rule.Id, out var settings) && settings.Severity is { } overridden
            ? overridden
            : rule.DefaultSeverity;
}
