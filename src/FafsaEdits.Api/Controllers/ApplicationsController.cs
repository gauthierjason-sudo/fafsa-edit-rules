using System.Diagnostics;
using FafsaEdits.Api.Metrics;
using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using Microsoft.AspNetCore.Mvc;

namespace FafsaEdits.Api.Controllers;

[ApiController]
[Route("api/v1/applications")]
public sealed class ApplicationsController(
    EditRuleEngine engine,
    ValidationMetrics metrics,
    ILogger<ApplicationsController> logger) : ControllerBase
{
    /// <summary>
    /// Validates one application. Returns 200 with the results whether or not the application
    /// passes: a failed edit is a normal business answer, not an HTTP error. 400 is only for
    /// a body that cannot be read (bad JSON, wrong types).
    /// </summary>
    [HttpPost("validate")]
    public ActionResult<ValidationResult> Validate([FromBody] FafsaApplication application)
    {
        var timer = Stopwatch.StartNew();
        var result = engine.Validate(application);
        metrics.Record(result);

        // Structured log: no names, SSNs or dates of birth, only the outcome.
        logger.LogInformation(
            "Validated application: {Status}, {FailedCount} failed ({FailedRules}), rule set {RuleSetVersion}, {ElapsedMs:F2} ms",
            result.Status,
            result.Summary.Failed,
            string.Join(",", result.Results.Where(r => r.Outcome == RuleOutcome.Failed).Select(r => r.RuleId)),
            result.RuleSetVersion,
            timer.Elapsed.TotalMilliseconds);

        return result;
    }
}
