using TKingEngine.API.Core.Game;

namespace TKingEngine.Core.Game.Instance;

/// <summary>Owns one independently running game runtime.</summary>
public sealed class GameInstance : IDisposable
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Action run;
    private readonly Action close;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public GameInstanceId    Id     { get; }
    public IGame             Game   { get; }
    public GameConfig        Config { get; }
    public GameInstanceState State  { get; private set; } = GameInstanceState.Created;
    public bool IsClosed
        => State is GameInstanceState.Closing or GameInstanceState.Disposed;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public GameInstance(
        GameInstanceId id,
        IGame          game,
        GameConfig     config,
        Action         run,
        Action         close
        )
    {
        Game       = game   ?? throw new ArgumentNullException(nameof(game));
        Config     = config ?? throw new ArgumentNullException(nameof(config));
        this.run   = run    ?? throw new ArgumentNullException(nameof(run));
        this.close = close  ?? throw new ArgumentNullException(nameof(close));

        Id    = id;
        State = GameInstanceState.Validated;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    public void Run()
    {
        if (State is GameInstanceState.Disposed or GameInstanceState.Closing)
            throw new ObjectDisposedException(nameof(GameInstance));

        try
        {
            State = GameInstanceState.Running;
            run();
        }
        catch
        {
            State = GameInstanceState.Failed;
            throw;
        }
    }

    public void Close()
    {
        if (State is GameInstanceState.Closing or GameInstanceState.Disposed)
            return;

        State = GameInstanceState.Closing;

        try
        {
            close();
            State = GameInstanceState.Disposed;
        }
        catch
        {
            State = GameInstanceState.Failed;
            throw;
        }
    }

    public void Dispose() => Close();

    internal void MarkDisposedAfterRuntimeShutdown()
        => State = GameInstanceState.Disposed;
}
