using FafsaEdits.Core.Engine;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FafsaEdits.Api.Controllers;

[ApiController]
[Route("api/v1/rules")]
public sealed class RulesController(EditRuleEngine engine, IOptionsMonitor<EditRulesOptions> options) : ControllerBase
{
    /// <summary>Lists every rule with its current (configured) severity and whether it is enabled.</summary>
    [HttpGet]
    public RuleCatalog Get() => new(
        options.CurrentValue.RuleSetVersion,
        engine.Rules.Select(r => new RuleDescription(r.Id, r.Name, engine.EffectiveSeverity(r), engine.IsEnabled(r), r.HowToFix)).ToList());
}

public sealed record RuleCatalog(string RuleSetVersion, IReadOnlyList<RuleDescription> Rules);

public sealed record RuleDescription(string Id, string Name, Severity Severity, bool Enabled, string HowToFix);
