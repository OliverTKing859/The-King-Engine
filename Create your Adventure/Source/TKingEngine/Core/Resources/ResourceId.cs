namespace Create_your_Adventure.Source.KingsEngine.Core.Resources
{
    /// <summary>
    /// Represents a namespaced resource identifier for mod compatibility and resource organization.
    /// Format: "namespace:path" (e.g., "cya:dirt", "mymod:ruby_block").
    /// Namespaces prevent conflicts between mods - each mod uses its own namespace.
    /// Immutable value type with case-insensitive comparison (normalized to lowercase).
    /// Supports value equality and can be used as dictionary keys.
    /// </summary>
    public readonly struct ResourceId : IEquatable<ResourceId>
    {
        /// <summary>
        /// Gets the namespace portion of the resource identifier.
        /// Typically the mod ID or core namespace (e.g., "cya", "mymod").
        /// Normalized to lowercase for case-insensitive matching.
        /// </summary>
        public string Namespace { get; }

        /// <summary>
        /// Gets the path portion of the resource identifier.
        /// The specific resource name within the namespace (e.g., "dirt", "ruby_block").
        /// Normalized to lowercase for case-insensitive matching.
        /// </summary>

        public string Path { get; }

        /// <summary>
        /// Initializes a new ResourceId with the specified namespace and path.
        /// Both values are normalized to lowercase for consistency.
        /// </summary>
        /// <param name="ns">The namespace (mod ID). Cannot be null or empty.</param>
        /// <param name="path">The resource path. Cannot be null or empty.</param>
        public ResourceId(string ns, string path)
        {
            Namespace = ns.ToLowerInvariant();
            Path = path.ToLowerInvariant();
        }

        /// <summary>
        /// Parses a resource identifier from a string.
        /// Supports two formats: "namespace:path" or just "path" (uses default namespace).
        /// Examples: "cya:dirt" → namespace="cya", path="dirt"
        ///           "dirt" → namespace="cya", path="dirt" (with default)
        /// </summary>
        /// <param name="fullName">The string to parse (e.g., "cya:dirt" or "dirt").</param>
        /// <param name="defaultNamespace">Namespace to use if not specified (default: "cya").</param>
        /// <returns>A new ResourceId instance.</returns>
        public static ResourceId Parse(string fullName, string defaultNamespace = "cya")
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length == 1)
                return new ResourceId(defaultNamespace, parts[0]);
            return new ResourceId(parts[0], parts[1]);
        }

        /// <summary>
        /// Attempts to parse a resource identifier from a string.
        /// Requires explicit namespace - returns false if colon is missing.
        /// Use this when you need to validate that a namespace was explicitly provided.
        /// </summary>
        /// <param name="fullName">The string to parse (must contain ':').</param>
        /// <param name="result">The parsed ResourceId if successful, default otherwise.</param>
        /// <returns>True if parsing succeeded (contains ':'), false otherwise.</returns>
        public static bool TryParse(string fullName, out ResourceId result)
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length != 2) { result = default; return false; }
            result = new ResourceId(parts[0], parts[1]);
            return true;
        }

        /// <summary>
        /// Gets the full name in "namespace:path" format.
        /// Example: "cya:dirt"
        /// </summary>
        public string FullName => $"{Namespace}:{Path}";

        /// <summary>
        /// Returns the full name string representation.
        /// </summary>
        public override string ToString()
        {
            return FullName;
        }

        /// <summary>
        /// Checks if two ResourceIds are equal (case-insensitive).
        /// Compares both namespace and path.
        /// </summary>
        public bool Equals(ResourceId other) =>
            Namespace == other.Namespace && Path == other.Path;

        /// <summary>
        /// Checks if this ResourceId equals an object.
        /// Returns true only if obj is a ResourceId with matching namespace and path.
        /// </summary>
        public override bool Equals(object? obj) =>
            obj is ResourceId r && Equals(r);

        /// <summary>
        /// Computes a hash code based on namespace and path.
        /// Equal ResourceIds produce the same hash code.
        /// </summary>
        public override int GetHashCode()
        {
            return HashCode.Combine(Namespace, Path);
        }

        /// <summary>
        /// Equality operator - checks if two ResourceIds are equal.
        /// </summary>
        public static bool operator ==(ResourceId a, ResourceId b) => a.Equals(b);

        /// <summary>
        /// Inequality operator - checks if two ResourceIds are different.
        /// </summary>
        public static bool operator !=(ResourceId a, ResourceId b) => !a.Equals(b);
    }
}