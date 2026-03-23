using System;
using System.Collections.Generic;
using System.Text;

namespace Create_your_Adventure.Source.Engine.Assets
{
    public readonly struct ResourceLocation : IEquatable<ResourceLocation>
    {
        public string Namespace { get; } // ═══ "cya", "mymod"
        public string Path { get; } // ═══ "dirt", "ruby_block"

        public ResourceLocation(string ns, string path)
        {
            Namespace = ns;
            Path = path;
        }

        public static ResourceLocation Parse(string fullName)
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length != 2)
                throw new ArgumentException($"Invalid ResourceLocation: '{fullName}'");
            return new ResourceLocation(parts[0], parts[1]);
        }

        public static bool TryParse(string fullName, out ResourceLocation result)
        {
            var parts = fullName.Split(':', 2);
            if (parts.Length != 2) { result = default; return false; }
            result = new ResourceLocation(parts[0], parts[1]);
            return true;
        }

        public string FullName => $"{Namespace}:{Path}";
        public override string ToString()
        {
            return FullName;
        }

        public bool Equals(ResourceLocation other) =>
            Namespace == other.Namespace && Path == other.Path;
        public override bool Equals(object? obj) =>
            obj is ResourceLocation r && Equals(r);
        public override int GetHashCode()
        {
            return HashCode.Combine(Namespace, Path);
        }
        public static bool operator ==(ResourceLocation a, ResourceLocation b) => a.Equals(b);
        public static bool operator !=(ResourceLocation a, ResourceLocation b) => !a.Equals(b);
    }
}