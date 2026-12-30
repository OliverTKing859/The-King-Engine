using TKingEngine.API.Module.Input.Map.Handle;

namespace TKingEngine.API.Module.Input
{
    /// <summary>
    ///     🤝 Defines input context registration and activation operations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧭 Provides access to input map-set context management without exposing
    ///         the underlying context manager implementation.
    ///     </para>
    /// </remarks>
    public interface IInputContext
    {    
        /// <summary>
        ///     📜 Registers an input map set and associates it with the specified action maps.
        /// </summary>
        /// <param name="handle">🧭 <i>Handle uniquely identifying the input map set.</i></param>
        /// <param name="mapNames">🗺️ <i>Names of the action maps associated with the map set.</i></param>
        void RegisterMapSet(InputMapSetHandle handle, params string[] mapNames);

        /// <summary>
        ///     🧭 Activates the input map set identified by the specified handle.
        /// </summary>
        /// <param name="handle">🧭 <i>Handle identifying the input map set to activate.</i></param>
        void SetActionMapSet(InputMapSetHandle handle);
    }
}
