using System;
using System.Collections.Generic;
using EnvVault.Attributes;
using EnvVault.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EnvVault.Tests;

public sealed class EnvBinderTests
{
    private sealed record RecordConfig(
        [param: Env("APP_NAME", Required = true)] string Name,
        [param: Env("APP_PORT")] int Port);

    private sealed class PropertyConfig
    {
        [Env("APP_NAME", Required = true)]
        public string Name { get; set; } = string.Empty;

        [Env("APP_PORT")]
        public int Port { get; set; }
    }

    private sealed class PropertyDefaultPortConfig
    {
        [Env("APP_NAME", Required = true)]
        public string Name { get; set; } = string.Empty;

        [Env("APP_PORT")]
        public int Port { get; set; } = 9000;
    }

    private sealed record RequiredRecordConfig(
        [param: Env("APP_NAME", Required = true)] string Name,
        [param: Env("APP_PORT", Required = true)] int Port);

    private sealed class ParseErrorConfig
    {
        [Env("APP_PORT", Required = true)]
        public int Port { get; set; }
    }

    private sealed record DefaultPortConfig(
        [param: Env("APP_PORT")] int Port = 8080);

    [Fact]
    public void Map_RecordType_ReturnsPopulatedInstance()
    {
        // Arrange
        RecordConfig expected = new("EnvVault", 8081);
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "EnvVault",
            ["APP_PORT"] = "8081",
        });

        // Act
        RecordConfig result = EnvBinder.Map<RecordConfig>(environment);

        // Assert
        result.Name.Should().Be(expected.Name);
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_ClassType_ReturnsPopulatedInstance()
    {
        // Arrange
        PropertyConfig expected = new();
        expected.Name = "EnvVault";
        expected.Port = 8082;
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "EnvVault",
            ["APP_PORT"] = "8082",
        });

        // Act
        PropertyConfig result = EnvBinder.Map<PropertyConfig>(environment);

        // Assert
        result.Name.Should().Be(expected.Name);
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_Configuration_ReturnsPopulatedInstance()
    {
        // Arrange
        RecordConfig expected = new("EnvVault", 8081);
        Dictionary<string, string?> values = new()
        {
            ["APP_NAME"] = "EnvVault",
            ["APP_PORT"] = "8081",
        };
        IConfiguration configuration = BuildConfiguration(values);

        // Act
        RecordConfig result = EnvBinder.Map<RecordConfig>(configuration);

        // Assert
        result.Name.Should().Be(expected.Name);
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_Configuration_MissingRequiredValue_ThrowsEnvVaultException()
    {
        // Arrange
        Dictionary<string, string?> values = new()
        {
            ["APP_PORT"] = "8081",
        };
        IConfiguration configuration = BuildConfiguration(values);

        // Act
        Action act = () => EnvBinder.Map<RecordConfig>(configuration);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
    }

    [Fact]
    public void Map_RecordType_MissingRequiredValues_ThrowsEnvVaultException()
    {
        // Arrange
        RequiredRecordConfig expected = new("EnvVault", 8080);
        StubEnvironment environment = new(new Dictionary<string, string>());

        // Act
        Action act = () => EnvBinder.Map<RequiredRecordConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(2);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_PORT", StringComparison.Ordinal));

        expected.Name.Should().Be("EnvVault");
        expected.Port.Should().Be(8080);
    }

    [Fact]
    public void Map_RecordType_EmptyStringRequiredValue_ThrowsEnvVaultException()
    {
        // Arrange
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = string.Empty,
            ["APP_PORT"] = "8081",
        });

        // Act
        Action act = () => EnvBinder.Map<RecordConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
    }

    [Fact]
    public void Map_RecordType_WhitespaceRequiredValue_ThrowsEnvVaultException()
    {
        // Arrange
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "   ",
            ["APP_PORT"] = "8081",
        });

        // Act
        Action act = () => EnvBinder.Map<RecordConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
    }

    [Fact]
    public void Map_ClassType_EmptyRequiredValue_ThrowsEnvVaultException()
    {
        // Arrange
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = string.Empty,
            ["APP_PORT"] = "8081",
        });

        // Act
        Action act = () => EnvBinder.Map<PropertyConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
    }

    [Fact]
    public void Map_ClassType_WhitespaceRequiredValue_ThrowsEnvVaultException()
    {
        // Arrange
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "   ",
            ["APP_PORT"] = "8081",
        });

        // Act
        Action act = () => EnvBinder.Map<PropertyConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_NAME", StringComparison.Ordinal));
    }

    [Fact]
    public void Map_ClassType_ParseFailure_ThrowsEnvVaultException()
    {
        // Arrange
        ParseErrorConfig expected = new();
        expected.Port = 8080;
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_PORT"] = "not-a-number",
        });

        // Act
        Action act = () => EnvBinder.Map<ParseErrorConfig>(environment);

        // Assert
        EnvVaultException exception = act.Should().Throw<EnvVaultException>().Which;
        exception.Errors.Should().HaveCount(1);
        exception.Errors.Should().ContainSingle(error => error.Contains("APP_PORT", StringComparison.Ordinal));

        expected.Port.Should().Be(8080);
    }

    [Fact]
    public void Map_RecordType_MissingOptionalValue_UsesConstructorDefault()
    {
        // Arrange
        DefaultPortConfig expected = new(8080);
        StubEnvironment environment = new(new Dictionary<string, string>());

        // Act
        DefaultPortConfig result = EnvBinder.Map<DefaultPortConfig>(environment);

        // Assert
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_RecordType_EmptyStringOptionalValue_UsesConstructorDefault()
    {
        // Arrange
        DefaultPortConfig expected = new(8080);
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_PORT"] = string.Empty,
        });

        // Act
        DefaultPortConfig result = EnvBinder.Map<DefaultPortConfig>(environment);

        // Assert
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_RecordType_WhitespaceOptionalValue_UsesConstructorDefault()
    {
        // Arrange
        DefaultPortConfig expected = new(8080);
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_PORT"] = "  ",
        });

        // Act
        DefaultPortConfig result = EnvBinder.Map<DefaultPortConfig>(environment);

        // Assert
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_ClassType_EmptyOptionalValue_UsesPropertyDefault()
    {
        // Arrange
        PropertyDefaultPortConfig expected = new();
        expected.Name = "EnvVault";
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "EnvVault",
            ["APP_PORT"] = string.Empty,
        });

        // Act
        PropertyDefaultPortConfig result = EnvBinder.Map<PropertyDefaultPortConfig>(environment);

        // Assert
        result.Name.Should().Be(expected.Name);
        result.Port.Should().Be(expected.Port);
    }

    [Fact]
    public void Map_ClassType_WhitespaceOptionalValue_UsesPropertyDefault()
    {
        // Arrange
        PropertyDefaultPortConfig expected = new();
        expected.Name = "EnvVault";
        StubEnvironment environment = new(new Dictionary<string, string>
        {
            ["APP_NAME"] = "EnvVault",
            ["APP_PORT"] = "  ",
        });

        // Act
        PropertyDefaultPortConfig result = EnvBinder.Map<PropertyDefaultPortConfig>(environment);

        // Assert
        result.Name.Should().Be(expected.Name);
        result.Port.Should().Be(expected.Port);
    }

    private sealed class StubEnvironment : IEnvironmentVariableProvider
    {
        private readonly IReadOnlyDictionary<string, string> _values;

        public StubEnvironment(IReadOnlyDictionary<string, string> values)
        {
            _values = values;
        }

        public string? Get(string key)
        {
            ArgumentNullException.ThrowIfNull(key);

            return _values.GetValueOrDefault(key);
        }
    }

    private static IConfiguration BuildConfiguration(IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        ConfigurationBuilder builder = new();
        builder.Add(new DictionaryConfigurationSource(values));
        return builder.Build();
    }

    private sealed class DictionaryConfigurationSource : IConfigurationSource
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public DictionaryConfigurationSource(IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            _values = values;
        }

        public IConfigurationProvider Build(IConfigurationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            return new DictionaryConfigurationProvider(_values);
        }
    }

    private sealed class DictionaryConfigurationProvider : ConfigurationProvider
    {
        public DictionaryConfigurationProvider(IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            foreach (KeyValuePair<string, string?> pair in values)
            {
                if (pair.Value is not null)
                    Data[pair.Key] = pair.Value;
            }
        }
    }
}
