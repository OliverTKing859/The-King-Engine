using System;

namespace TKingEngine.Modules.Configuration;

internal sealed record ConfigRegistration(Type Type, object Value);
