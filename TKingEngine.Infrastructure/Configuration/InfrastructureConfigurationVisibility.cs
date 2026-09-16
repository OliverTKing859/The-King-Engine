using System.Runtime.CompilerServices;

// Composition orchestrates the technical loader but does not expose these
// implementation types through the public engine or game API.
[assembly: InternalsVisibleTo("TKingEngine.Composition")]
