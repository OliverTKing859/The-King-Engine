using TKingEngine.Abstractions.Infrastructure.Input.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Settings
{
    /// <summary>
    ///     🧱 Concrete marker settings for selecting and configuring the Silk.NET input backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Identifies the Silk.NET provider within the input pipeline architecture while device settings are passed via dedicated contexts.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputBackendSettings"/>
    ///     </para>
    /// </remarks>
    public sealed class SilkNetInputSettings : InputBackendSettings { }
}
