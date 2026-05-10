using System;
using System.Collections.Generic;
using System.Reflection;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using EnvVault.Attributes;

namespace EnvVault.Benchmarks;

public static class Program
{
	public static void Main(string[] args)
	{
		BenchmarkRunner.Run<EnvVaultBenchmarks>();
	}
}

[MemoryDiagnoser]
// BenchmarkDotNet requires non-sealed benchmark types.
public class EnvVaultBenchmarks
{
	private IEnvironmentVariableProvider? _provider;
	private RecordConfig? _recordResult;
	private ClassConfig? _classResult;

	private IEnvironmentVariableProvider Provider
		=> _provider ?? throw new InvalidOperationException("Benchmark setup did not run.");

	[GlobalSetup]
	public void Setup()
	{
		_provider = new InMemoryEnvironment(new Dictionary<string, string?>
		{
			["API_PORT"] = "8080",
			["API_KEY"] = "test-key",
			["TIMEOUT_MS"] = "00:00:30",
			["IS_ENABLED"] = "true",
		});

		_recordResult = new RecordConfig(8080, "test-key", TimeSpan.FromSeconds(30), true);
		_classResult = new ClassConfig
		{
			Port = 8080,
			Key = "test-key",
			Timeout = TimeSpan.FromSeconds(30),
			IsEnabled = true,
		};
	}

	[GlobalSetup(Targets = [nameof(MapRecordWarm), nameof(MapClassWarm)])]
	public void SetupWarm()
	{
		IEnvironmentVariableProvider provider = Provider;
		EnvBinder.Map<RecordConfig>(provider);
		EnvBinder.Map<ClassConfig>(provider);
	}

	[IterationSetup(Targets = [nameof(MapRecordCold), nameof(MapClassCold)])]
	public void SetupCold()
	{
		ReflectionCacheReset.Clear();
	}

	[Benchmark(Description = "Map record (cold cache)")]
	public void MapRecordCold()
	{
		_recordResult = EnvBinder.Map<RecordConfig>(Provider);
	}

	[Benchmark(Description = "Map record (warm cache)")]
	public void MapRecordWarm()
	{
		_recordResult = EnvBinder.Map<RecordConfig>(Provider);
	}

	[Benchmark(Description = "Map class (cold cache)")]
	public void MapClassCold()
	{
		_classResult = EnvBinder.Map<ClassConfig>(Provider);
	}

	[Benchmark(Description = "Map class (warm cache)")]
	public void MapClassWarm()
	{
		_classResult = EnvBinder.Map<ClassConfig>(Provider);
	}

	private sealed record RecordConfig(
		[param: Env("API_PORT", Required = true)] int Port,
		[param: Env("API_KEY", Required = true)] string Key,
		[param: Env("TIMEOUT_MS", Default = "00:00:30")] TimeSpan Timeout,
		[param: Env("IS_ENABLED", Default = "true")] bool IsEnabled);

	private sealed class ClassConfig
	{
		[Env("API_PORT", Required = true)]
		public int Port { get; set; }

		[Env("API_KEY", Required = true)]
		public string Key { get; set; } = string.Empty;

		[Env("TIMEOUT_MS", Default = "00:00:30")]
		public TimeSpan Timeout { get; set; }

		[Env("IS_ENABLED", Default = "true")]
		public bool IsEnabled { get; set; }
	}

	private sealed class InMemoryEnvironment : IEnvironmentVariableProvider
	{
		private readonly IReadOnlyDictionary<string, string?> _values;

		public InMemoryEnvironment(IReadOnlyDictionary<string, string?> values)
		{
			_values = values;
		}

		public string? Get(string key)
		{
			ArgumentNullException.ThrowIfNull(key);

			return _values.GetValueOrDefault(key);
		}
	}
}

internal static class ReflectionCacheReset
{
	private static readonly Action? ClearAction = BuildClearAction();

	internal static void Clear()
	{
		if (ClearAction is null)
			throw new InvalidOperationException("Reflection cache reset is unavailable.");

		ClearAction();
	}

	private static Action? BuildClearAction()
	{
		// ReflectionCache is internal, so benchmarks clear it via reflection.
		Type? cacheType = typeof(EnvBinder).Assembly.GetType("EnvVault.Internal.ReflectionCache");
		if (cacheType is null)
			return null;

		FieldInfo? field = cacheType.GetField("Cache", BindingFlags.NonPublic | BindingFlags.Static);
		if (field is null)
			return null;

		object? cache = field.GetValue(null);
		if (cache is null)
			return null;

		MethodInfo? clear = cache.GetType().GetMethod("Clear", BindingFlags.Public | BindingFlags.Instance);
		if (clear is null)
			return null;

		return () => clear.Invoke(cache, Array.Empty<object?>());
	}
}
