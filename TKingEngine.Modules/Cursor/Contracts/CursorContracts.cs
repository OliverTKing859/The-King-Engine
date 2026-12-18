using TKingEngine.API.Module.Cursor;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Cursor.Contracts;

[ModuleServiceContract("Cursor", "Composition")]
internal interface ICursorServices
{
    ICursor Cursor { get; }
}
