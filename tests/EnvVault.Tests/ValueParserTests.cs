using System;
using EnvVault.Internal;
using FluentAssertions;
using Xunit;

namespace EnvVault.Tests;

public sealed class ValueParserTests
{
    private enum SampleColor
    {
        Red,
        Green,
    }

    [Fact]
    public void Parse_StringType_ReturnsValueAsIs()
    {
        // Arrange
        string value = "hello";

        // Act
        object result = ValueParser.Parse(value, typeof(string));

        // Assert
        result.Should().Be(value);
    }

    [Fact]
    public void Parse_EnumType_ParsedCaseInsensitive()
    {
        // Arrange
        string value = "gReEn";

        // Act
        object result = ValueParser.Parse(value, typeof(SampleColor));

        // Assert
        result.Should().Be(SampleColor.Green);
    }

    [Fact]
    public void Parse_InvalidEnumValue_ThrowsArgumentException()
    {
        // Arrange
        string value = "NotAColor";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(SampleColor));

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
