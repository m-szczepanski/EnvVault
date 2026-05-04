using System;
using System.Globalization;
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
        TimeSpan expected = TimeSpan.Parse(value, CultureInfo.InvariantCulture);

        // Act
        object result = ValueParser.Parse(value, typeof(TimeSpan));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_Double_ReturnsCorrectValue()
    {
        // Arrange
        string value = "3.14159";
        double expected = double.Parse(value, CultureInfo.InvariantCulture);

        // Act
        object result = ValueParser.Parse(value, typeof(double));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_MalformedDouble_ThrowsFormatException()
    {
        // Arrange
        string value = "1.2.3";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(double));

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Parse_Decimal_ReturnsCorrectValue()
    {
        // Arrange
        string value = "1234.50";
        decimal expected = decimal.Parse(value, CultureInfo.InvariantCulture);

        // Act
        object result = ValueParser.Parse(value, typeof(decimal));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_MalformedDecimal_ThrowsFormatException()
    {
        // Arrange
        string value = "12.34.56";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(decimal));

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Parse_Bool_ReturnsCorrectValue()
    {
        // Arrange
        string value = "true";

        // Act
        object result = ValueParser.Parse(value, typeof(bool));

        // Assert
        result.Should().Be(true);
    }

    [Fact]
    public void Parse_MalformedBool_ThrowsFormatException()
    {
        // Arrange
        string value = "not-a-bool";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(bool));

        // Assert
        act.Should().Throw<FormatException>();
    }

    [Fact]
    public void Parse_DateTime_ReturnsCorrectValue()
    {
        // Arrange
        string value = "05/04/2024 13:45:00";
        DateTime expected = new(2024, 4, 5, 13, 45, 0);
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Act
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            object result = ValueParser.Parse(value, typeof(DateTime));

            // Assert
            result.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_MalformedDateTime_ThrowsFormatException()
    {
        // Arrange
        string value = "04/13/2024 13:45:00";
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Act
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Action act = () => ValueParser.Parse(value, typeof(DateTime));

            // Assert
            act.Should().Throw<FormatException>();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_DateOnly_ReturnsCorrectValue()
    {
        // Arrange
        string value = "05-04-2024";
        DateOnly expected = new(2024, 4, 5);
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Act
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            object result = ValueParser.Parse(value, typeof(DateOnly));

            // Assert
            result.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_DateOnly_DotSeparated_ReturnsCorrectValue()
    {
        // Arrange
        string value = "05.04.2024";
        DateOnly expected = new(2024, 4, 5);
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Act
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            object result = ValueParser.Parse(value, typeof(DateOnly));

            // Assert
            result.Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_MalformedDateOnly_ThrowsFormatException()
    {
        // Arrange
        string value = "04-13-2024";
        CultureInfo originalCulture = CultureInfo.CurrentCulture;

        try
        {
            // Act
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Action act = () => ValueParser.Parse(value, typeof(DateOnly));

            // Assert
            act.Should().Throw<FormatException>();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_Uri_ReturnsCorrectValue()
    {
        // Arrange
        string value = "https://example.com/path?x=1";
        Uri expected = new(value, UriKind.Absolute);

        // Act
        object result = ValueParser.Parse(value, typeof(Uri));

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Parse_MalformedUri_ThrowsFormatException()
    {
        // Arrange
        string value = "http://[::1";

        // Act
        Action act = () => ValueParser.Parse(value, typeof(Uri));

        // Assert
        act.Should().Throw<FormatException>();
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
