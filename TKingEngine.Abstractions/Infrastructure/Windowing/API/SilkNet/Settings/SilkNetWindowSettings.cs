using TKingEngine.Abstractions.Infrastructure.Windowing.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Windowing.API.SilkNet.Settings
{
    /// <summary>
    ///     🧱 Concrete marker settings for resolving and selecting the Silk.NET window backend implementation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Passed to backend resolution pipelines to instantiate and configure Silk.NET windowing components.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="WindowBackendSettings"/>
    ///     </para>
    /// </remarks>
    public sealed class SilkNetWindowSettings : WindowBackendSettings { }
}
