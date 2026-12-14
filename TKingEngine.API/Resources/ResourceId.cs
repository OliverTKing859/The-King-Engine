namespace TKingEngine.API.Resources;

/// <summary>A canonical, type-independent identifier for a content resource.</summary>
public readonly struct ResourceId : IEquatable<ResourceId>
{
    public string Namespace { get; }
    public string Path { get; }
    public bool IsValid => Namespace is not null && Path is not null;

    public ResourceId(string resourceNamespace, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceNamespace);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string ns = resourceNamespace.ToLowerInvariant();
        string normalizedPath = path.ToLowerInvariant();
        if (!IsPart(ns, false) || !IsPart(normalizedPath, true))
            throw new ArgumentException($"Invalid resource identifier '{resourceNamespace}:{path}'.");
        Namespace = ns;
        Path = normalizedPath;
    }

    public static ResourceId Parse(string value)
    {
        if (!TryParse(value, out ResourceId id))
            throw new FormatException($"Invalid resource identifier '{value}'. Expected namespace:path.");
        return id;
    }

    public static bool TryParse(string? value, out ResourceId id)
    {
        id = default;
        if (string.IsNullOrEmpty(value)) return false;
        int separator = value.IndexOf(':');
        if (separator <= 0 || separator == value.Length - 1 || value.IndexOf(':', separator + 1) >= 0)
            return false;
        try { id = new ResourceId(value[..separator], value[(separator + 1)..]); return true; }
        catch (ArgumentException) { return false; }
    }

    private static bool IsPart(string value, bool allowSlash)
    {
        foreach (string segment in value.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..") return false;
            foreach (char c in segment)
                if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-' or '.')) return false;
        }
        return allowSlash || !value.Contains('/');
    }

    public bool Equals(ResourceId other) => Namespace == other.Namespace && Path == other.Path;
    public override bool Equals(object? obj) => obj is ResourceId other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Namespace, Path);
    public static bool operator ==(ResourceId left, ResourceId right) => left.Equals(right);
    public static bool operator !=(ResourceId left, ResourceId right) => !left.Equals(right);
    public override string ToString() => IsValid ? $"{Namespace}:{Path}" : string.Empty;
}
