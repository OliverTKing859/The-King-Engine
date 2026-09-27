namespace TKingEngine.API.Core.Time
{
    /// <summary>
    ///     Public game-facing view of the active time context.
    /// </summary>
    public interface ITime
    {
        /// <summary>Time elapsed since the previous variable update, in seconds.</summary>
        double DeltaTime { get; }

        /// <summary>Duration of one fixed update step, in seconds.</summary>
        double FixedDeltaTime { get; }

        /// <summary>Total elapsed engine time, in seconds.</summary>
        double TotalTime { get; }

        /// <summary>Current variable-update frame number.</summary>
        long UpdateSequence { get; }
    }
}
