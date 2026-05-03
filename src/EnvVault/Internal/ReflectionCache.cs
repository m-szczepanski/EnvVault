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
        Dictionary<string, ConfigurationEntry> entries = new(StringComparer.Ordinal);

        ConstructorInfo? constructor = SelectConstructor(targetType);
        if (constructor is not null)
        {
            if (HasEnvProperties(targetType))
                throw new InvalidOperationException(
                    $"Type '{targetType}' cannot mix [Env] constructor parameters with [Env] properties.");

            AddConstructorEntries(entries, targetType, constructor);
            return entries.ToFrozenDictionary(StringComparer.Ordinal);
        }

        AddPropertyEntries(entries, targetType);

        if (entries.Count == 0)
            throw new InvalidOperationException(
                $"Type '{targetType}' does not define any [Env] bindings.");

        return entries.ToFrozenDictionary(StringComparer.Ordinal);
    }

    [RequiresUnreferencedCode("Uses reflection to discover configuration entries.")]
    private static void AddConstructorEntries(
        Dictionary<string, ConfigurationEntry> entries,
        Type targetType,
        ConstructorInfo constructor)
    {
        ParameterInfo[] parameters = constructor.GetParameters();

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
    }

    [RequiresUnreferencedCode("Uses reflection to discover configuration entries.")]
    private static void AddPropertyEntries(Dictionary<string, ConfigurationEntry> entries, Type targetType)
    {
        PropertyInfo[] properties = targetType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (PropertyInfo property in properties)
        {
            EnvAttribute? attribute = property.GetCustomAttribute<EnvAttribute>(inherit: true);
            if (attribute is null)
                continue;

            if (property.GetIndexParameters().Length != 0)
                throw new InvalidOperationException(
                    $"Indexed property '{property.Name}' on type '{targetType}' cannot be annotated with [Env].");

            if (property.SetMethod is null)
                throw new InvalidOperationException(
                    $"Property '{property.Name}' on type '{targetType}' must be settable when annotated with [Env].");

            if (entries.ContainsKey(attribute.Key))
                throw new InvalidOperationException(
                    $"Duplicate environment key '{attribute.Key}' on type '{targetType}'.");

            Func<string, object> parser = ValueParser.CreateParser(property.PropertyType);

            entries.Add(attribute.Key, new ConfigurationEntry
            {
                Key = attribute.Key,
                TargetType = property.PropertyType,
                Required = attribute.Required,
                Default = attribute.Default,
                Parser = parser,
                Source = EntrySource.Property,
                Parameter = null,
                Property = property,
            });
        }
    }

    [RequiresUnreferencedCode("Uses reflection to detect [Env] properties.")]
    private static bool HasEnvProperties(Type targetType)
    {
        PropertyInfo[] properties = targetType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (PropertyInfo property in properties)
        {
            if (property.GetCustomAttribute<EnvAttribute>(inherit: true) is not null)
                return true;
        }

        return false;
    }

    [RequiresUnreferencedCode("Uses reflection to select the constructor with [Env] parameters.")]
    private static ConstructorInfo? SelectConstructor(Type targetType)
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

        return selected;
    }
}
