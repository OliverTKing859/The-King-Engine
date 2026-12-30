namespace TKingEngine.API.Core.Game
{
    /// <summary>Outcome status of a runtime settings change request.</summary>
    public enum RuntimeSettingsChangeStatus
    {
        Applied,
        NoChange,
        Invalid,
        Failed,
        PersistenceFailed,
        RestartRequired,
        Unhandled,
        /// <summary>Request was accepted and will be applied by the owning platform context.</summary>
        Pending
    }
}
