namespace TKingEngine.Abstractions.Input.Chord
{
    public readonly record struct InputChord
    {
        public InputToken Main { get; }
        public IReadOnlyList<InputToken> Modifiers { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        public InputChord(InputToken main, params InputToken[] modifiers)
        {
            Main = main;
            Modifiers = modifiers ?? Array.Empty<InputToken>();
        }
    }
}