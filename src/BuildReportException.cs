namespace Trysac.UnityBuildReportAnalyzer;

/// <summary>
/// Exception thrown for errors related to build report parsing or processing.
/// </summary>
public class BuildReportException : Exception
{
    /// <summary>
    /// Stable machine-readable code for this error.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildReportException"/> class.
    /// </summary>
    public BuildReportException()
        : this("build report processing failed", "BUILD_REPORT")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildReportException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The error message.</param>
    public BuildReportException(string message)
        : this(message, "BUILD_REPORT")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildReportException"/> class with a specified error message and code.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="code">The machine-readable code.</param>
    public BuildReportException(string message, string code)
        : base(message)
    {
        Code = code;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BuildReportException"/> class with a specified error message, code, and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="code">The machine-readable code.</param>
    /// <param name="innerException">The inner exception.</param>
    public BuildReportException(string message, string code, Exception innerException)
        : base(message, innerException)
    {
        Code = code;
    }

    /// <summary>
    /// Creates a <see cref="BuildReportException"/> for the case when no build report is found.
    /// </summary>
    /// <returns>The exception instance.</returns>
    public static BuildReportException NoBuildReport() => new("no build report found", "NO_BUILD_REPORT");
}
