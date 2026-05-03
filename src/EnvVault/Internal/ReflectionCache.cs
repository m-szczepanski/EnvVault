using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using EnvVault.Attributes;

namespace EnvVault.Internal;

internal static class ReflectionCache
{
    private static readonly ConcurrentDictionary<Type, FrozenDictionary<string, ConfigurationEntry>> Cache = new();

    [RequiresUnreferencedCode("Uses reflection to discover configuration entries.")]
    internal static FrozenDictionary<string, ConfigurationEntry> GetEntries(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);

        return Cache.GetOrAdd(targetType, BuildEntries);
    }

    [RequiresUnreferencedCode("Uses reflection to discover configuration entries.")]
    private static FrozenDictionary<string, ConfigurationEntry> BuildEntries(Type targetType)
    {
        ConstructorInfo constructor = SelectConstructor(targetType);
        ParameterInfo[] parameters = constructor.GetParameters();

        Dictionary<string, ConfigurationEntry> entries = new(StringComparer.Ordinal);

        foreach (ParameterInfo parameter in parameters)
        {
            EnvAttribute? attribute = parameter.GetCustomAttribute<EnvAttribute>(inherit: true);
            if (attribute is null)
                throw new InvalidOperationException(
                    $"Constructor parameter '{parameter.Name}' on type '{targetType}' must be annotated with [Env].");

            if (entries.ContainsKey(attribute.Key))
                throw new InvalidOperationException(
                    $"Duplicate environment key '{attribute.Key}' on type '{targetType}'.");

            Func<string, object> parser = ValueParser.CreateParser(parameter.ParameterType);

            entries.Add(attribute.Key, new ConfigurationEntry
            {
                Key = attribute.Key,
                TargetType = parameter.ParameterType,
                Required = attribute.Required,
                Default = attribute.Default,
                Parser = parser,
                Source = EntrySource.ConstructorParameter,
                Parameter = parameter,
                Property = null,
            });
        }

        return entries.ToFrozenDictionary(StringComparer.Ordinal);
    }

    [RequiresUnreferencedCode("Uses reflection to select the constructor with [Env] parameters.")]
    private static ConstructorInfo SelectConstructor(Type targetType)
    {
        ConstructorInfo[] constructors = targetType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        ConstructorInfo? selected = null;

        foreach (ConstructorInfo constructor in constructors)
        {
            ParameterInfo[] parameters = constructor.GetParameters();
            if (parameters.Length == 0)
                continue;

            bool hasEnv = false;
            bool allEnv = true;

            foreach (ParameterInfo parameter in parameters)
            {
                EnvAttribute? attribute = parameter.GetCustomAttribute<EnvAttribute>(inherit: true);
                if (attribute is null)
                {
                    allEnv = false;
                }
                else
                {
                    hasEnv = true;
                }
            }

            if (!hasEnv)
                continue;

            if (!allEnv)
                throw new InvalidOperationException(
                    $"All constructor parameters on type '{targetType}' must be annotated with [Env].");

            if (selected is not null)
                throw new InvalidOperationException(
                    $"Multiple constructors on type '{targetType}' are decorated with [Env] parameters.");

            selected = constructor;
        }

        if (selected is null)
            throw new InvalidOperationException(
                $"Type '{targetType}' does not define a constructor with [Env] parameters.");

        return selected;
    }
}
