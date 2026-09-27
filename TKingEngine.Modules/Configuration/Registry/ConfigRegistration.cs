using System;

namespace TKingEngine.Modules.Configuration.Registry;

internal sealed record ConfigRegistration(Type Type, object Value);
