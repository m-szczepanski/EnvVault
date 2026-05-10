using System;
using Microsoft.Extensions.Configuration;

namespace EnvVault.Internal;

internal sealed class ConfigurationEnvironmentProvider : IEnvironmentVariableProvider
{
    private readonly IConfiguration _configuration;

    internal ConfigurationEnvironmentProvider(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        _configuration = configuration;
    }

    public string? Get(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        return _configuration[key];
    }
}
