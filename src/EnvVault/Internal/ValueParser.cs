using System;

namespace EnvVault.Internal;

internal static class ValueParser
{
    internal static object Parse(string value, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(targetType);

        if (targetType == typeof(string))
        {
            return value;
        }

        if (targetType.IsEnum)
        {
            return Enum.Parse(targetType, value, ignoreCase: true);
        }

        throw new NotSupportedException($"Type '{targetType}' is not supported.");
    }
}
