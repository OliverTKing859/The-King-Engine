namespace TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings
{
    /// <summary>
    ///     ⚙️ Base configuration contract for all input backend implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="InputBackendSettings"/> acts as an extension point for all
    ///         backend-specific configuration containers (e.g. Silk.NET, future APIs,
    ///         or platform-native input systems).
    ///     </para>
    ///
    ///     <para>
    ///         This type is intentionally empty and serves as a structural marker
    ///         within the abstraction layer.
    ///     </para>
    ///
    ///     <para>
    ///         It enables polymorphic handling of backend configuration without
    ///         coupling the engine to a specific input implementation.
    ///     </para>
    /// </remarks>
    public abstract class InputBackendSettings
    {
        // ════════════════════════════════════════════════════════════
        // MARKER BASE TYPE (NO IMPLEMENTATION)
        // ════════════════════════════════════════════════════════════}
    }
}
