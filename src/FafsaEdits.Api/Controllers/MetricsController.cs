using FafsaEdits.Api.Metrics;
using Microsoft.AspNetCore.Mvc;

namespace FafsaEdits.Api.Controllers;

[ApiController]
[Route("metrics")]
public sealed class MetricsController(ValidationMetrics metrics) : ControllerBase
{
    [HttpGet]
    public MetricsSnapshot Get() => metrics.Snapshot();
}
