using System;
using System.Collections.Generic;
using System.Text;

namespace EnvVault.Exceptions;

/// <summary>
/// Represents a validation error that occurred while binding environment variables.
/// </summary>
public sealed class EnvVaultException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EnvVaultException"/> class.
    /// </summary>
    /// <param name="errors">The list of validation errors.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="errors"/> is empty.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="errors"/> is null.</exception>
    public EnvVaultException(IReadOnlyList<string> errors)
        : base(BuildMessage(ValidateErrors(errors)))
    {
        Errors = CopyErrors(errors);
    }

    /// <summary>
    /// Gets the collection of validation errors.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    private static IReadOnlyList<string> ValidateErrors(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors.Count == 0 ? throw new ArgumentException("At least one validation error must be provided.",
            nameof(errors)) : errors;
    }

    private static string BuildMessage(IReadOnlyList<string> errors)
    {
        if (errors.Count == 1)
        {
            return errors[0];
        }

        var builder = new StringBuilder();
        foreach (var t in errors)
        {
            builder.Append("- ");
            builder.AppendLine(t);
        }

        return builder.ToString().TrimEnd();
    }

    private static string[] CopyErrors(IReadOnlyList<string> errors)
    {
        var copy = new string[errors.Count];
        for (var i = 0; i < errors.Count; i++)
        {
            copy[i] = errors[i];
        }

        return copy;
    }
}
