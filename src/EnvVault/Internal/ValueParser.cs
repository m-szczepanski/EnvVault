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
    private static readonly string[] DateOnlyFormats = ["dd/MM/yyyy", "dd-MM-yyyy", "dd.MM.yyyy"];
    private static readonly string[] DateTimeFormats =
    [
        "dd/MM/yyyy",
        "dd-MM-yyyy",
        "dd.MM.yyyy",
        "dd/MM/yyyy HH:mm",
        "dd-MM-yyyy HH:mm",
        "dd.MM.yyyy HH:mm",
        "dd/MM/yyyy HH:mm:ss",
        "dd-MM-yyyy HH:mm:ss",
        "dd.MM.yyyy HH:mm:ss",
        "dd/MM/yyyy HH:mm:ss.FFFFFFF",
        "dd-MM-yyyy HH:mm:ss.FFFFFFF",
        "dd.MM.yyyy HH:mm:ss.FFFFFFF",
        "dd/MM/yyyy'T'HH:mm",
        "dd-MM-yyyy'T'HH:mm",
        "dd.MM.yyyy'T'HH:mm",
        "dd/MM/yyyy'T'HH:mm:ss",
        "dd-MM-yyyy'T'HH:mm:ss",
        "dd.MM.yyyy'T'HH:mm:ss",
        "dd/MM/yyyy'T'HH:mm:ss.FFFFFFF",
        "dd-MM-yyyy'T'HH:mm:ss.FFFFFFF",
        "dd.MM.yyyy'T'HH:mm:ss.FFFFFFF",
    ];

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

        if (targetType == typeof(DateOnly))
            return static value => ParseDateOnly(value);

        if (targetType == typeof(DateTime))
            return static value => ParseDateTime(value);

        if (targetType == typeof(Uri))
            return static value => new Uri(value, UriKind.Absolute);

        if (targetType.IsEnum)
        {
            Type enumType = targetType;
            return value => ParseEnumValue(enumType, value);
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

    private static DateOnly ParseDateOnly(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!DateOnly.TryParseExact(value, DateOnlyFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateOnly parsed))
        {
            throw new FormatException(
            "Value must match one of the following date formats: dd/MM/yyyy, dd-MM-yyyy, dd.MM.yyyy.");
        }

        return parsed;
    }

    private static DateTime ParseDateTime(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!DateTime.TryParseExact(value, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime parsed))
        {
            throw new FormatException(
            "Value must use a day-first date format (dd/MM/yyyy, dd-MM-yyyy, dd.MM.yyyy) with optional time " +
            "in 24-hour format (HH:mm[:ss[.fffffff]]) separated by a space or 'T'.");
        }

        return parsed;
    }

    private static object ParseEnumValue(Type enumType, string value)
    {
        object parsed = Enum.Parse(enumType, value, ignoreCase: true);
        if (!IsValidEnumValue(enumType, value, parsed))
            throw new ArgumentException($"Value '{value}' is not valid for enum '{enumType}'.", nameof(value));

        return parsed;
    }

    private static bool IsValidEnumValue(Type enumType, string raw, object parsed)
    {
        if (Enum.IsDefined(enumType, parsed))
            return true;

        if (!enumType.IsDefined(typeof(FlagsAttribute), inherit: false))
            return false;

        string[] tokens = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
            return false;

        foreach (string token in tokens)
        {
            if (IsNumericToken(token))
                return false;

            if (!Enum.TryParse(enumType, token, ignoreCase: true, out object? single))
                return false;

            if (!Enum.IsDefined(enumType, single))
                return false;
        }

        return true;
    }

    private static bool IsNumericToken(string value)
    {
        if (value.Length == 0)
            return false;

        int start = 0;
        if (value[0] is '+' or '-')
        {
            if (value.Length == 1)
                return false;

            start = 1;
        }

        for (int i = start; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                return false;
        }

        return true;
    }
}
