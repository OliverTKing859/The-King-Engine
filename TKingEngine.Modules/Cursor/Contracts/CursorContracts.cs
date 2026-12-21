using TKingEngine.API.Module.Cursor;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Cursor.Contracts;

[ModuleContractPolicy("Cursor", "Composition")]
public interface ICursorContract
{
    ICursor Cursor { get; }
}
