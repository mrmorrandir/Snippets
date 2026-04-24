namespace Herkules.Sdk;

/// <summary>
/// Represents a detailed error object containing an error message and potential causes.
/// </summary>
/// <remarks>
/// This class is used to encapsulate information about an error, including its message
/// and any underlying errors that caused it. The <see cref="CausedBy"/> property contains
/// a collection of nested errors, allowing for a detailed representation of error hierarchies.
/// </remarks>
public class ErrorDetail
{
    /// <summary>
    /// Gets or sets the error message associated with the error detail.
    /// </summary>
    /// <remarks>
    /// This property holds a human-readable message describing the error that occurred.
    /// It is commonly used to provide context or information to the user or developer
    /// about the nature of the error.
    /// </remarks>
    public string Message { get; set; } = "Error";

    /// <summary>
    /// Gets or sets the collection of detailed errors that caused the current error.
    /// </summary>
    /// <remarks>
    /// This property represents a list of related errors that contribute to or explain
    /// the occurrence of the current error. It is used to establish a hierarchy of errors,
    /// enabling a comprehensive understanding of the root causes and their context.
    /// Each error detail in this collection is itself an instance of <see cref="ErrorDetail"/>.
    /// </remarks>
    public List<ErrorDetail> CausedBy { get; set; } = new();
}