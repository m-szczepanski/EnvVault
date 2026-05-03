namespace EnvVault.Internal;

/// <summary>
/// Provides access to environment variables for binding.
/// </summary>
internal interface IEnvironmentVariableProvider
{
    /// <summary>
    /// Gets the environment variable value for the specified key.
    /// </summary>
    /// <param name="key">The environment variable key.</param>
    /// <returns>The raw value, or <c>null</c> if the variable is not present.</returns>
    /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
    string? Get(string key);
}
