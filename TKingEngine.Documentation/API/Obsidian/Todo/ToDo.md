# Time-Manager

- `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedDeltaTime);`

# Service fehlt IService

Wie bei IModule sollte es auch einen IService geben.

# MathConstant

public static class MathConstants/<T/>
    where T : IFloatingPointIeee754/<T/>

`GeometryEpsilon `
`IntersectionEpsilon `
`NormalizationEpsilon `

# RendererModule

`IWindowHandleProvider` für den Handle an sich erschaffen.

- Damit Window sozusagen abgelöst ist von dem Renderer.

    - Das gleiche gilt für Input und Cursor auch
    

`ITime`, `IFixedTime` und `IFrameTime` sollen rüber zum Manager, er ist dafür zuständig als der Module, der Orchestriert.

# InputModule

Ist abhängig von Silk.Net, `SilkNetInputSettings`, dass muss unter `EngineConfig` aufgerufen werden.

# InputState

Verantwortungen trennen zwischen der HauptState und Mouse, Keys, Gamepad

# InputAnalyzer

Combo wird nicht hinzugefügt.
Umbedingt fixen.

Und nach verbesserungen durchsehen. Vielleicht sogar auch hier wieder Tastatur, Mouse, Gamepad trennen.