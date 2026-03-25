namespace Create_your_Adventure.Source.Engine.Core.Resources
{
    public readonly struct ResourceId : IEquatable<ResourceId>
    {
        public string Namespace { get; } // ═══ "cya", "mymod"
        public string Path { get; } // ═══ "dirt", "ruby_block"

        public ResourceId(string ns, string path)
        {
            Namespace = ns.ToLowerInvariant();
            Path = path.ToLowerInvariant();
        }

        public static ResourceId Parse(string fullName, string defaultNamespace = "cya")
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length == 1)
                return new ResourceId(defaultNamespace, parts[0]);
            return new ResourceId(parts[0], parts[1]);
        }

        public static bool TryParse(string fullName, out ResourceId result)
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length != 2) { result = default; return false; }
            result = new ResourceId(parts[0], parts[1]);
            return true;
        }

        public string FullName => $"{Namespace}:{Path}";
        public override string ToString()
        {
            return FullName;
        }

        public bool Equals(ResourceId other) =>
            Namespace == other.Namespace && Path == other.Path;
        public override bool Equals(object? obj) =>
            obj is ResourceId r && Equals(r);
        public override int GetHashCode()
        {
            return HashCode.Combine(Namespace, Path);
        }
        public static bool operator ==(ResourceId a, ResourceId b) => a.Equals(b);
        public static bool operator !=(ResourceId a, ResourceId b) => !a.Equals(b);
    }
}