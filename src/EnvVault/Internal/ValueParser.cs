using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace EnvVault.Internal;

internal static class ValueParser
{
    private static readonly ConcurrentDictionary<Type, MethodInfo> ParsableMethodCache = new();
    private static readonly ConcurrentDictionary<Type, Func<string, object>> ParsableDelegateCache = new();
    private static readonly ConcurrentDictionary<Type, bool> ParsableTypeCache = new();
    private static readonly MethodInfo ParseParsableDefinition = GetParseParsableDefinition();

    [RequiresUnreferencedCode("Uses reflection to build parsers for IParsable<T> targets.")]
    internal static object Parse(string value, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(targetType);

        Func<string, object> parser = CreateParser(targetType);
        return Parse(value, parser);
    }

    internal static object Parse(string value, Func<string, object> parser)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(parser);

        object result = parser(value);
        return result ?? throw new InvalidOperationException("Parsed value was null.");
    }

    [RequiresUnreferencedCode("Uses reflection to build IParsable<T> parser delegates.")]
    internal static Func<string, object> CreateParser(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);

        Type? underlyingType = Nullable.GetUnderlyingType(targetType);
        
        if (underlyingType is not null)
            targetType = underlyingType;

        if (targetType == typeof(string))
            return static value => value;

        if (targetType.IsEnum)
        {
            Type enumType = targetType;
            return value => Enum.Parse(enumType, value, ignoreCase: true);
        }

        if (ImplementsParsable(targetType))
            return ParsableDelegateCache.GetOrAdd(targetType, static type =>
            {
                MethodInfo parseMethod = ParsableMethodCache.GetOrAdd(type, static t =>
                    ParseParsableDefinition.MakeGenericMethod(t));

                return (Func<string, object>)parseMethod.CreateDelegate(typeof(Func<string, object>));
            });

        throw new NotSupportedException($"Type '{targetType}' is not supported.");
    }

    [RequiresUnreferencedCode("Uses reflection to locate ParseParsable for IParsable<T> bindings.")]
    private static MethodInfo GetParseParsableDefinition()
    {
        return typeof(ValueParser).GetMethod(nameof(ParseParsable), BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("ParseParsable method could not be located.");
    }

    [RequiresUnreferencedCode("Uses reflection to inspect IParsable<T> implementations.")]
    private static bool ImplementsParsable(Type targetType)
    {
        return ParsableTypeCache.GetOrAdd(targetType, static type =>
        {
            foreach (Type iface in type.GetInterfaces())
            {
                if (!iface.IsGenericType)
                    continue;

                if (iface.GetGenericTypeDefinition() == typeof(IParsable<>))
                    return iface.GenericTypeArguments[0] == type;
            }

            return false;
        });
    }

    private static object ParseParsable<T>(string value) where T : IParsable<T>
    {
        ArgumentNullException.ThrowIfNull(value);

        return T.Parse(value, CultureInfo.InvariantCulture);
    }
}
