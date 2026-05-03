using System;
using System.Collections.Frozen;
using EnvVault.Attributes;
using EnvVault.Internal;
using FluentAssertions;
using Xunit;

namespace EnvVault.Tests;

public sealed class ReflectionCacheTests
{
    private sealed record SampleConfig(
        [param: Env("APP_NAME", Required = true)] string Name,
        [param: Env("APP_PORT", Default = "8080")] int Port);

    private sealed record MixedParamConfig(
        [param: Env("APP_NAME")] string Name,
        int Port);

    [Fact]
    public void GetEntries_RecordType_ReturnsConstructorEntries()
    {
        // Arrange
        Type targetType = typeof(SampleConfig);

        // Act
        FrozenDictionary<string, ConfigurationEntry> entries = ReflectionCache.GetEntries(targetType);

        // Assert
        entries.Should().HaveCount(2);

        entries.Should().ContainKey("APP_NAME");
        ConfigurationEntry nameEntry = entries["APP_NAME"];
        nameEntry.Key.Should().Be("APP_NAME");
        nameEntry.TargetType.Should().Be(typeof(string));
        nameEntry.Required.Should().BeTrue();
        nameEntry.Default.Should().BeNull();
        nameEntry.Source.Should().Be(EntrySource.ConstructorParameter);
        nameEntry.Parameter.Should().NotBeNull();
        nameEntry.Property.Should().BeNull();

        entries.Should().ContainKey("APP_PORT");
        ConfigurationEntry portEntry = entries["APP_PORT"];
        portEntry.Key.Should().Be("APP_PORT");
        portEntry.TargetType.Should().Be(typeof(int));
        portEntry.Required.Should().BeFalse();
        portEntry.Default.Should().Be("8080");
        portEntry.Source.Should().Be(EntrySource.ConstructorParameter);
        portEntry.Parameter.Should().NotBeNull();
        portEntry.Property.Should().BeNull();
    }

    [Fact]
    public void GetEntries_SameType_ReturnsSameFrozenDictionaryInstance()
    {
        // Arrange
        Type targetType = typeof(SampleConfig);

        // Act
        FrozenDictionary<string, ConfigurationEntry> first = ReflectionCache.GetEntries(targetType);
        FrozenDictionary<string, ConfigurationEntry> second = ReflectionCache.GetEntries(targetType);

        // Assert
        object.ReferenceEquals(first, second).Should().BeTrue();
    }

    [Fact]
    public void GetEntries_MixedEnvParameters_ThrowsInvalidOperationException()
    {
        // Arrange
        Type targetType = typeof(MixedParamConfig);

        // Act
        Action act = () => ReflectionCache.GetEntries(targetType);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }
}
