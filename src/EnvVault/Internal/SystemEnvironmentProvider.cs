namespace EnvVault.Internal;

using System;

internal sealed class SystemEnvironmentProvider : IEnvironmentVariableProvider
{
    internal static SystemEnvironmentProvider Instance { get; } = new();

    private SystemEnvironmentProvider()
    {
    }

    public string? Get(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        return Environment.GetEnvironmentVariable(key);
    }
}
