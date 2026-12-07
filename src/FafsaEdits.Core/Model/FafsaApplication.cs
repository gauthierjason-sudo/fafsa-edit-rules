namespace FafsaEdits.Core.Model;

/// <summary>
/// FAFSA application data as submitted. Every field is nullable on purpose:
/// the service must accept incomplete applications and report what is missing
/// through the edit rules, rather than rejecting the whole request.
/// </summary>
public sealed record FafsaApplication
{
    public StudentInfo? StudentInfo { get; init; }

    /// <summary>"dependent" or "independent" (case-insensitive).</summary>
    public string? DependencyStatus { get; init; }

    /// <summary>"single" or "married" (case-insensitive).</summary>
    public string? MaritalStatus { get; init; }

    public SpouseInfo? SpouseInfo { get; init; }

    public Household? Household { get; init; }

    public Income? Income { get; init; }

    /// <summary>Two-letter US state or territory code, for example "CA".</summary>
    public string? StateOfResidence { get; init; }

    public bool IsDependent =>
        string.Equals(DependencyStatus?.Trim(), "dependent", StringComparison.OrdinalIgnoreCase);

    public bool IsMarried =>
        string.Equals(MaritalStatus?.Trim(), "married", StringComparison.OrdinalIgnoreCase);
}

public sealed record StudentInfo
{
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Ssn { get; init; }
    public DateOnly? DateOfBirth { get; init; }
}

public sealed record SpouseInfo
{
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string? Ssn { get; init; }
}

public sealed record Household
{
    public int? NumberInHousehold { get; init; }
    public int? NumberInCollege { get; init; }
}

public sealed record Income
{
    public decimal? StudentIncome { get; init; }
    public decimal? ParentIncome { get; init; }
}
