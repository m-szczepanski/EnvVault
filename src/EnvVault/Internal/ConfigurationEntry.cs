using System;
using System.Reflection;

namespace EnvVault.Internal;

internal sealed class ConfigurationEntry
{
    public required string Key { get; init; }

    public required Type TargetType { get; init; }

    public required bool Required { get; init; }

    public string? Default { get; init; }

    public required Func<string, object> Parser { get; init; }

    public required EntrySource Source { get; init; }

    public ParameterInfo? Parameter { get; init; }

    public PropertyInfo? Property { get; init; }
}

internal enum EntrySource
{
    ConstructorParameter,
    Property,
}
