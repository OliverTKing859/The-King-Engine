# Time-Manager

- `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fixedDeltaTime);`

# Engine Loop & Engine Lifecycle

`ITickable` von der Aufgabe von Fixed Tick entfernen und `IFixedTickable` erschaffen.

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