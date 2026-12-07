using System.Diagnostics;
using FafsaEdits.Api.Metrics;
using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FafsaEdits.Api.Controllers;

[ApiController]
[Route("api/v1/applications")]
public sealed class ApplicationsController(
    EditRuleEngine engine,
    ValidationMetrics metrics,
    IOptions<ApiOptions> apiOptions,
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

    /// <summary>Validates a list of applications in one call. Results come back in the same order.</summary>
    [HttpPost("validate-batch")]
    public ActionResult<BatchValidationResponse> ValidateBatch([FromBody] List<FafsaApplication> applications)
    {
        var max = apiOptions.Value.MaxBatchSize;
        if (applications.Count == 0 || applications.Count > max)
        {
            return Problem(
                title: "Invalid batch size",
                detail: $"Send between 1 and {max} applications per batch; received {applications.Count}.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (applications.Any(a => a is null))
        {
            return Problem(
                title: "Invalid batch",
                detail: "The batch contains a null entry.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var timer = Stopwatch.StartNew();
        var results = engine.ValidateBatch(applications);
        foreach (var result in results)
        {
            metrics.Record(result);
        }

        var response = new BatchValidationResponse(
            Total: results.Count,
            Valid: results.Count(r => r.Status == ApplicationStatus.Valid),
            ValidWithWarnings: results.Count(r => r.Status == ApplicationStatus.ValidWithWarnings),
            Invalid: results.Count(r => r.Status == ApplicationStatus.Invalid),
            Results: results.Select((r, i) => new BatchItemResult(i, r)).ToList());

        logger.LogInformation(
            "Validated batch of {Total}: {Valid} valid, {Warnings} with warnings, {Invalid} invalid, {ElapsedMs:F2} ms",
            response.Total, response.Valid, response.ValidWithWarnings, response.Invalid, timer.Elapsed.TotalMilliseconds);

        return response;
    }
}

public sealed record BatchItemResult(int Index, ValidationResult Result);

public sealed record BatchValidationResponse(
    int Total,
    int Valid,
    int ValidWithWarnings,
    int Invalid,
    IReadOnlyList<BatchItemResult> Results);
