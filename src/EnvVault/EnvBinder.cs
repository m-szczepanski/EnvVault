using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using EnvVault.Exceptions;
using EnvVault.Internal;
using Microsoft.Extensions.Configuration;

namespace EnvVault;

/// <summary>
/// Provides entry points for binding environment variables to configuration objects.
/// </summary>
public static class EnvBinder
{
    /// <summary>
    /// Maps environment variables into a new instance of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The configuration type to populate.</typeparam>
    /// <returns>The populated configuration instance.</returns>
    /// <exception cref="EnvVaultException">
    /// Thrown when required variables are missing or values cannot be parsed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the target type cannot be constructed or its bindings are invalid.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Thrown when a bound member uses an unsupported target type.
    /// </exception>
    [RequiresUnreferencedCode("Uses reflection to construct and populate configuration types.")]
    public static T Map<T>()
    {
        return Map<T>(SystemEnvironmentProvider.Instance);
    }

    /// <summary>
    /// Maps configuration values from the specified configuration into a new instance of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The configuration type to populate.</typeparam>
    /// <param name="configuration">The configuration to read values from.</param>
    /// <returns>The populated configuration instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <exception cref="EnvVaultException">
    /// Thrown when required variables are missing or values cannot be parsed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the target type cannot be constructed or its bindings are invalid.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Thrown when a bound member uses an unsupported target type.
    /// </exception>
    [RequiresUnreferencedCode("Uses reflection to construct and populate configuration types.")]
    public static T Map<T>(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ConfigurationEnvironmentProvider provider = new(configuration);
        return Map<T>(provider);
    }

    /// <summary>
    /// Maps environment variables from the specified provider into a new instance of <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The configuration type to populate.</typeparam>
    /// <param name="provider">The environment variable provider to read values from.</param>
    /// <returns>The populated configuration instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="EnvVaultException">
    /// Thrown when required variables are missing or values cannot be parsed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the target type cannot be constructed or its bindings are invalid.
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// Thrown when a bound member uses an unsupported target type.
    /// </exception>
    [RequiresUnreferencedCode("Uses reflection to construct and populate configuration types.")]
    public static T Map<T>(IEnvironmentVariableProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        Type targetType = typeof(T);
        FrozenDictionary<string, ConfigurationEntry> entries = ReflectionCache.GetEntries(targetType);

        return UsesConstructor(entries, out ConstructorInfo? constructor)
            ? MapConstructor<T>(constructor!, entries, provider)
            : MapProperties<T>(targetType, entries, provider);
    }

    private static bool UsesConstructor(
        FrozenDictionary<string, ConfigurationEntry> entries,
        out ConstructorInfo? constructor)
    {
        constructor = null;

        foreach (KeyValuePair<string, ConfigurationEntry> pair in entries)
        {
            ConfigurationEntry entry = pair.Value;
            if (entry.Source != EntrySource.ConstructorParameter)
                continue;

            if (entry.Parameter is null)
                throw new InvalidOperationException(
                    $"Constructor entry for key '{entry.Key}' is missing parameter metadata.");

            constructor = entry.Parameter.Member as ConstructorInfo
                ?? throw new InvalidOperationException(
                    $"Constructor entry for key '{entry.Key}' is missing constructor metadata.");

            return true;
        }

        return false;
    }

    [RequiresUnreferencedCode("Uses reflection to invoke constructors.")]
    private static T MapConstructor<T>(
        ConstructorInfo constructor,
        FrozenDictionary<string, ConfigurationEntry> entries,
        IEnvironmentVariableProvider provider)
    {
        List<string> errors = new();
        ParameterInfo[] parameters = constructor.GetParameters();
        object?[] arguments = new object?[parameters.Length];

        foreach (KeyValuePair<string, ConfigurationEntry> pair in entries)
        {
            ConfigurationEntry entry = pair.Value;
            if (entry.Source != EntrySource.ConstructorParameter)
                continue;

            ParameterInfo parameter = entry.Parameter
                ?? throw new InvalidOperationException(
                    $"Constructor entry for key '{entry.Key}' is missing parameter metadata.");

            if (!TryGetRawValue(entry, provider, errors, out string raw))
            {
                if (!entry.Required)
                    arguments[parameter.Position] = GetParameterDefaultValue(parameter, entry.TargetType);

                continue;
            }

            if (!TryParseValue(entry, raw, errors, out object? parsed))
                continue;

            arguments[parameter.Position] = parsed;
        }

        if (errors.Count > 0)
            throw new EnvVaultException(errors);

        object? instance = constructor.Invoke(arguments);
        return instance is null
            ? throw new InvalidOperationException($"Constructor for '{typeof(T)}' returned null.")
            : (T)instance;
    }

    [RequiresUnreferencedCode("Uses reflection to set properties.")]
    private static T MapProperties<T>(
        Type targetType,
        FrozenDictionary<string, ConfigurationEntry> entries,
        IEnvironmentVariableProvider provider)
    {
        List<string> errors = new();
        object? instance;
        try
        {
            instance = Activator.CreateInstance(targetType);
        }
        catch (MissingMethodException ex)
        {
            throw new InvalidOperationException(
                $"Type '{targetType}' must have a public parameterless constructor.", ex);
        }
        catch (MemberAccessException ex)
        {
            throw new InvalidOperationException(
                $"Type '{targetType}' must have a public parameterless constructor.", ex);
        }

        if (instance is null)
        {
            throw new InvalidOperationException(
                $"Type '{targetType}' must have a public parameterless constructor.");
        }

        foreach (KeyValuePair<string, ConfigurationEntry> pair in entries)
        {
            ConfigurationEntry entry = pair.Value;
            if (entry.Source != EntrySource.Property)
                continue;

            PropertyInfo property = entry.Property
                ?? throw new InvalidOperationException(
                    $"Property entry for key '{entry.Key}' is missing property metadata.");

            if (!TryGetRawValue(entry, provider, errors, out string raw))
                continue;

            if (!TryParseValue(entry, raw, errors, out object? parsed))
                continue;

            property.SetValue(instance, parsed);
        }

        if (errors.Count > 0)
            throw new EnvVaultException(errors);

        return (T)instance;
    }

    private static bool TryGetRawValue(
        ConfigurationEntry entry,
        IEnvironmentVariableProvider provider,
        List<string> errors,
        out string raw)
    {
        string? value = provider.Get(entry.Key);
        // Empty and whitespace-only values are treated as absent.
        if (!string.IsNullOrWhiteSpace(value))
        {
            raw = value;
            return true;
        }

        if (entry.Default is not null)
        {
            raw = entry.Default;
            return true;
        }

        if (entry.Required)
            errors.Add($"Missing required environment variable '{entry.Key}'.");

        raw = string.Empty;
        return false;
    }

    private static bool TryParseValue(
        ConfigurationEntry entry,
        string raw,
        List<string> errors,
        out object? parsed)
    {
        try
        {
            parsed = entry.Parser(raw);
            return true;
        }
        catch (FormatException ex)
        {
            errors.Add(BuildParseError(entry, ex));
        }
        catch (OverflowException ex)
        {
            errors.Add(BuildParseError(entry, ex));
        }
        catch (ArgumentException ex)
        {
            errors.Add(BuildParseError(entry, ex));
        }

        parsed = null;
        return false;
    }

    private static string BuildParseError(ConfigurationEntry entry, Exception exception)
    {
        return $"Failed to parse environment variable '{entry.Key}' as '{entry.TargetType}': {exception.Message}";
    }

    private static object? GetDefaultValue(Type targetType)
    {
        return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
    }

    private static object? GetParameterDefaultValue(ParameterInfo parameter, Type targetType)
    {
        if (parameter.HasDefaultValue && parameter.DefaultValue != DBNull.Value && parameter.DefaultValue != Missing.Value)
        {
            return parameter.DefaultValue;
        }

        return GetDefaultValue(targetType);
    }
}
