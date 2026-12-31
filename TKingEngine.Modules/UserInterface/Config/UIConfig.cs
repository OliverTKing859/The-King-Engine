namespace TKingEngine.Modules.UserInterface.Config;

/// <summary>
///     Runtime configuration for the engine UI overlay.
/// </summary>
/// <remarks>
///     Properties are written on the game thread (via <see cref="TKingEngine.Modules.UserInterface.Facade.UIFacade"/>)
///     and read on the render thread (in <see cref="TKingEngine.Modules.UserInterface.Manager.UIManager"/>).
///     Volatile backing fields and <see cref="System.Threading.Volatile"/> accessors on
///     <see cref="Scale"/> ensure cross-thread visibility without additional locks.
/// </remarks>
internal sealed class UIConfig
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private volatile bool _enabled       = true;
    private volatile bool _showLeftWing  = true;
    private volatile bool _showRightWing = true;
    private          int  _scaleBits     = BitConverter.SingleToInt32Bits(1.5f);

    // ═══ Written from the game thread, read from the render thread.
    private IReadOnlyList<(string Label, string Value)>? _gamePanelRows;

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public bool Enabled
    {
        get => _enabled;
        set => _enabled = value;
    }

    /// <summary>
    ///     UI scale factor. Reads and writes are performed through
    ///     <see cref="System.Threading.Volatile"/> to guarantee cross-thread visibility of the
    ///     underlying <c>int</c> bit representation.
    /// </summary>
    public float Scale
    {
        get => BitConverter.Int32BitsToSingle(Volatile.Read(ref _scaleBits));
        set => Volatile.Write(ref _scaleBits, BitConverter.SingleToInt32Bits(value));
    }

    public bool ShowLeftWing
    {
        get => _showLeftWing;
        set => _showLeftWing = value;
    }

    public bool ShowRightWing
    {
        get => _showRightWing;
        set => _showRightWing = value;
    }

    public IReadOnlyList<(string Label, string Value)>? GamePanelRows
    {
        get => Volatile.Read(ref _gamePanelRows);
        set => Volatile.Write(ref _gamePanelRows, value);
    }
}
