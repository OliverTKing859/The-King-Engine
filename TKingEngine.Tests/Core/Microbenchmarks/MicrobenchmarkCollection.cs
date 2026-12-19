using Xunit;

namespace TKingEngine.Tests.Core.Microbenchmarks;

/// <summary>
///     Prevents microbenchmark tests from running in parallel with each other.
///     Parallelism introduces OS scheduling jitter that inflates timing measurements.
/// </summary>
[CollectionDefinition("Microbenchmarks", DisableParallelization = true)]
public sealed class MicrobenchmarkCollection { }
