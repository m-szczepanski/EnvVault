using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;

namespace EnvVault.Internal;

internal static class ValueParser
{
    private static readonly ConcurrentDictionary<Type, MethodInfo> ParsableMethodCache = new();
    private static readonly ConcurrentDictionary<Type, Func<string, object>> ParsableDelegateCache = new();
    private static readonly ConcurrentDictionary<Type, bool> ParsableTypeCache = new();
    private static readonly MethodInfo ParseParsableDefinition =
        typeof(ValueParser).GetMethod(nameof(ParseParsable), BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("ParseParsable method could not be located.");

    internal static object Parse(string value, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(targetType);

        if (targetType == typeof(string))
            return value;

        if (targetType.IsEnum)
            return Enum.Parse(targetType, value, ignoreCase: true);

        if (ImplementsParsable(targetType))
        {
            Func<string, object> parser = ParsableDelegateCache.GetOrAdd(targetType, static type =>
            {
                MethodInfo parseMethod = ParsableMethodCache.GetOrAdd(type, static t =>
                    ParseParsableDefinition.MakeGenericMethod(t));

                return (Func<string, object>)parseMethod.CreateDelegate(typeof(Func<string, object>));
            });

            object result = parser(value);
            return result ?? throw new InvalidOperationException("Parsed value was null.");
        }

        throw new NotSupportedException($"Type '{targetType}' is not supported.");
    }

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
