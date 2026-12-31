using System.Collections.Concurrent;

namespace TKingEngine.Infrastructure.Logger.Console
{
    /// <summary>Serializes console I/O away from engine worker and render threads.</summary>
    internal sealed class ConsoleOutputDispatcher
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ConcurrentQueue<(string Message, ConsoleColor Color)> _pending = new();
        private readonly AutoResetEvent                                        _wake    = new(false);
        private readonly Thread                                                _worker;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConsoleOutputDispatcher()
        {
            _worker = new Thread(Drain)
            {
                IsBackground = true,
                Name = "TKE Console Logger"
            };
            _worker.Start();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        public void Enqueue(string message, ConsoleColor color)
        {
            _pending.Enqueue((message, color));
            _wake.Set();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private void Drain()
        {
            while (true)
            {
                _wake.WaitOne();

                while (_pending.TryDequeue(out (string Message, ConsoleColor Color) entry))
                {
                    try
                    {
                        System.Console.ForegroundColor = entry.Color;
                        System.Console.WriteLine(entry.Message);
                        System.Console.ResetColor();
                    }

                    catch (IOException)
                    {
                        // Console output can disappear when the host closes its stream.
                    }
                }
            }
        }
    }
}
