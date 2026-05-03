using System;

namespace EnvVault.Attributes;

/// <summary>
/// Marks a property or constructor parameter as an environment-bound value.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class EnvAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EnvAttribute"/> class.
    /// </summary>
    /// <param name="key">The environment variable key.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
    public EnvAttribute(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        Key = key;
    }

    /// <summary>
    /// Gets the environment variable key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets or sets whether the variable is required.
    /// </summary>
    public bool Required { get; init; }

    /// <summary>
    /// Gets or sets the default string value used when the variable is absent.
    /// </summary>
    public string? Default { get; init; }
}
