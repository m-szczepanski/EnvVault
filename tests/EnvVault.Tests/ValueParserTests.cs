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
        Green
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
    public void Parse_EnumType_ParsedExactCase()
    {
        // Arrange
        string value = "Red";

        // Act
        object result = ValueParser.Parse(value, typeof(SampleColor));

        // Assert
        result.Should().Be(SampleColor.Red);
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

    [Fact]
    public void Parse_NumericEnumValue_ThrowsArgumentException()
    {
        // Arrange
        string value = "123";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(SampleColor));

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Parse_Int_ReturnsCorrectValue()
    {
        // Arrange
        string value = "42";

        // Act
        object result = ValueParser.Parse(value, typeof(int));

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Parse_Guid_ReturnsCorrectValue()
    {
        // Arrange
        Guid expected = Guid.Parse("c1a8b449-5aa6-4a73-a79c-9e419e9a2c6d");
        string value = expected.ToString();

        // Act
        object result = ValueParser.Parse(value, typeof(Guid));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_TimeSpan_ReturnsCorrectValue()
    {
        // Arrange
        string value = "00:05:30";
        TimeSpan expected = TimeSpan.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        // Act
        object result = ValueParser.Parse(value, typeof(TimeSpan));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_UnsupportedType_ThrowsNotSupportedException()
    {
        // Arrange
        string value = "anything";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(ValueParserTests));

        // Assert
        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Parse_MalformedInt_ThrowsFormatException()
    {
        // Arrange
        string value = "not-an-int";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(int));

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Parse_NullableInt_ReturnsCorrectValue()
    {
        // Arrange
        string value = "42";

        // Act
        object result = ValueParser.Parse(value, typeof(int?));

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void Parse_NullableGuid_ReturnsCorrectValue()
    {
        // Arrange
        Guid expected = Guid.Parse("c1a8b449-5aa6-4a73-a79c-9e419e9a2c6d");
        string value = expected.ToString();

        // Act
        object result = ValueParser.Parse(value, typeof(Guid?));

        // Assert
        result.Should().Be(expected);
    }
}
