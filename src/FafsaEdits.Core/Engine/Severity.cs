namespace FafsaEdits.Core.Engine;

/// <summary>How serious a failed rule is.</summary>
public enum Severity
{
    /// <summary>Informational only; never affects the application status.</summary>
    Info,

    /// <summary>Needs a second look, but the application can still be processed.</summary>
    Warning,

    /// <summary>The application cannot be processed until this is corrected.</summary>
    Error,
}
