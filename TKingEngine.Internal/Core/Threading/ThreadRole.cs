namespace TKingEngine.Internal.Core.Threading;

/// <summary>Identifies a TKE logical execution and ownership role.</summary>
public enum ThreadRole
{
    Unknown = 0,
    Platform = 1,
    Game = 2,
    Render = 3,
    Worker = 4
}
