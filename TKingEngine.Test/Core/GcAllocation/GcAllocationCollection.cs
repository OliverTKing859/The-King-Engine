using Xunit;

namespace TKingEngine.Test.Core.GcAllocation;

/// <summary>Prevents GC measurement tests from running in parallel with each other.</summary>
[CollectionDefinition("GcAllocation", DisableParallelization = true)]
public sealed class GcAllocationCollection { }
