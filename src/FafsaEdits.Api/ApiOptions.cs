namespace FafsaEdits.Api;

public sealed class ApiOptions
{
    public const string SectionName = "Api";

    /// <summary>Largest batch accepted in one request, to protect the service from oversized payloads.</summary>
    public int MaxBatchSize { get; set; } = 1000;
}
