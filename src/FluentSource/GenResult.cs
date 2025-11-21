namespace FluentSource;

using Microsoft.CodeAnalysis;

/*/// <summary>
/// Polyfill for init-only properties in .NET Standard 2.0.
/// </summary>
internal static class IsExternalInit
{
}*/

/// <summary>
/// Represents the result of a transformation pipeline stage.
/// Carries either a valid value (Success) or a diagnostic error (Failure).
/// Use this to handle logic errors gracefully without throwing exceptions.
/// </summary>
/// <typeparam name="T">The type of the valid value.</typeparam>
public readonly struct GenResult<T>
{
    /// <summary>
    /// Gets the successfully generated model. Null if <see cref="IsSuccess"/> is false.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Gets the diagnostic error if the operation failed. Null if <see cref="IsSuccess"/> is true.
    /// </summary>
    public Diagnostic? Error { get; }

    /// <summary>
    /// Gets a value indicating whether the operation was successful.
    /// </summary>
    /// <value>true if the operation was successful; otherwise, false.</value>
    public bool IsSuccess => Error is null;

    /// <summary>
    /// Initializes a new instance of the <see cref="GenResult{T}"/> struct.
    /// </summary>
    /// <param name="value">The result value if successful.</param>
    /// <param name="error">The error if the operation failed.</param>
    private GenResult(T? value, Diagnostic? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>
    /// Creates a successful result with the specified value.
    /// </summary>
    /// <param name="value">The successful result value.</param>
    /// <returns>A successful <see cref="GenResult{T}"/>.</returns>
    public static GenResult<T> Success(T value) => new(value, null);

    /// <summary>
    /// Creates a failed result with the specified diagnostic error.
    /// </summary>
    /// <param name="error">The diagnostic error.</param>
    /// <returns>A failed <see cref="GenResult{T}"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="error"/> is null.</exception>
    public static GenResult<T> Fail(Diagnostic error)
    {
        if (error is null)
            throw new ArgumentNullException(nameof(error));
            
        return new(default, error);
    }

    /// <summary>
    /// Implicitly converts a value to a successful <see cref="GenResult{T}"/>.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    public static implicit operator GenResult<T>(T value) => Success(value);
    
    /// <summary>
    /// Implicitly converts a diagnostic to a failed <see cref="GenResult{T}"/>.
    /// </summary>
    /// <param name="error">The diagnostic error to convert.</param>
    public static implicit operator GenResult<T>(Diagnostic error) => Fail(error);
}
