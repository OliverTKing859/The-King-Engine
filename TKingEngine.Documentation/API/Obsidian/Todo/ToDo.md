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

# InputBinding

### Verbesserung

Im Konstruktor zusätzlich

```
private readonly InputToken[] modifierTokens;
```

erzeugen.

Dann wird später nur noch

```
modifierTokens[i]
```

verwendet.

Das würde die Dokumentation vollständig korrekt machen und gleichzeitig die Laufzeit-Allokationen (falls `InputToken` eine Klasse ist) eliminieren.

# InputAction und InputActionMaps

Nochmal nach der Architektur gucken.

# InputRegistry

XML:

> Unique identifier for the input context.

Problem:

Das hier ist möglich:

```
new InputContextHandle("");
```

oder

```
new InputContextHandle(null);
```

### Architekturvorschlag:

```
public InputContextHandle(string name)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    Name = name;
}
```

# InputContext

## ⚠️ Schwäche 1: `InputContextManager` kennt konkrete `InputRegistry`

Aktuell:

```
private readonly InputRegistry registry;
```

Problem:

Die Abstraktion ist:

```
IInputContextService
        |
InputContextManager
        |
InputRegistry (Concrete)
```

Damit hängt die obere Verwaltung direkt an einer Implementierung.

Besser:

```
IInputContextService
        |
InputContextManager
        |
IInputRegistry
```

Falls später Tests oder andere Input Backends kommen, ist das einfacher.

---

## ⚠️ Schwäche 2: `InputContext` könnte wirklich immutable sein

Aktuell:

```
private readonly List<string> mapNames;
```

Besser:

```
private readonly IReadOnlyList<string> mapNames;
```

oder:

```
private readonly ImmutableArray<string> mapNames;
```

Dann stimmt die Dokumentation wirklich.

---

## ⚠️ Schwäche 3: Handle und Name doppelt

Du hast:

```
Dictionary<InputContextHandle, InputContext>
```

aber:

```
InputContext.Name
```

enthält nochmal:

```
handle.Name
```

Aktuell gibt es zwei Wahrheiten.

Risiko:

```
Handle.Name != Context.Name
```

Besser:

```
InputContext
{
    InputContextHandle Handle {get;}
}
```

Dann bleibt die Identität erhalten.

# InputManager

## Größte Schwäche ⚠️

`InputManager` ist aktuell gleichzeitig:

- Lifecycle Controller
- Device Owner
- Configuration Entry Point
- Runtime Pipeline Coordinator

Das ist noch vertretbar, aber die Grenze wird bei Wachstum kritisch.

Der erste Kandidat zum Auslagern wäre:

```
InputConfiguration
        |
        +-- AttachDevices()
        +-- AttachDeltaControl()
```

Dann bleibt:

```
InputManager
    |
    + Lifecycle
    + Runtime Processing
```

Das würde die Architektur deutlich näher an eine Engine-taugliche Struktur bringen.

# InputFacade

## 1. SetDeltaControl()

Momentan:

```
public void SetDeltaControl(...)
```

Damit besitzt die Facade eine Write-Abhängigkeit.

Architektonisch wäre sauberer:

```
InputModule
      │
      ▼
MouseBackend
      │
      ▼
InputState
```

anstatt

```
InputModule
      │
      ▼
InputFacade
      │
      ▼
MouseBackend
```

Die Facade sollte eigentlich möglichst **nur lesen und delegieren**.

Das ist kein Fehler, aber eine kleine Verletzung des Facade-Musters.

# RenderManager und generell Render implementiert alpha nicht

# InputConverter

## 🟡 Verbesserung 1

Alle drei Klassen besitzen exakt dieselbe Architektur:

```
Build()

↓

Dictionary

↓

FrozenDictionary

↓

Convert()

↓

GetMappings()
```

Das ist praktisch identischer Code.

Das verletzt zwar kein SOLID-Prinzip, erzeugt aber unnötige Duplizierung.

Man könnte später eine interne Hilfsklasse besitzen:

```
ConverterBuilder
```

welche

```
IEnumerable<(TSource,TTarget)>

↓

FrozenDictionary<TSource,TTarget>
```

erstellt.

Dadurch verschwindet sämtlicher doppelter Build-Code.

---

## 🟢 Verbesserung 2

`GetMappings()`

arbeitet mit

```
yield return
```

Das ist völlig in Ordnung.

Da diese Methode aber **nur einmal beim Initialisieren** ausgeführt wird, wäre alternativ auch möglich:

```
new Dictionary<Key, KeyCode>
{
    ...
}
.ToFrozenDictionary();
```

Das ist Geschmackssache.

Performance-Unterschied praktisch nicht messbar.

# Input Devices

## 2. Poll(IInputSink)

Die Methode

```
Poll(IInputSink sink)
```

nimmt jedes Mal erneut einen Sink entgegen.

Dabei besitzt die Basisklasse bereits

```
protected IInputSink? sink;
```

Das wirkt doppelt.

Man könnte überlegen

```
Poll()
```

zu verwenden.

Dann arbeitet jede Klasse automatisch mit dem registrierten Sink.

Das reduziert API-Komplexität.

Das ist kein Fehler.

Nur eine mögliche Vereinfachung.


# InputSilkNETBackend

## 1. Schwerwiegender Fehler

### `CreateDevices()`

```
var devices = new List<IInputDevice>();
```

Jeder Aufruf erzeugt neue Geräte.

---

Die Dokumentation behauptet:

> erzeugte Geräte

Der Code macht:

> erzeugt immer neue Geräte

Das widerspricht sich.

---

### Empfehlung

Geräte einmal erzeugen.

Beispielsweise

```
private IReadOnlyList<IInputDevice>? devices;
```

Dann

```
if(devices != null)
    return devices;

devices = ...
return devices;
```

Dadurch:

- nur eine Keyboard-Instanz
- nur eine Mouse-Instanz
- nur ein Gamepad
- identische Objekte während der Laufzeit

Das entspricht auch der Dokumentation.

---

## 2. Schwerwiegender Fehler

```
private SilkNetMouseDevice? mouseDevice;
```

wird nie gesetzt.

---

Dadurch:

```
GetMouseDeltaControl()
```

liefert immer

```
null
```

---

Das widerspricht ebenfalls der Dokumentation.

---

Empfehlung

Beim Erzeugen:

```
mouseDevice = new SilkNetMouseDevice(...);

devices.Add(mouseDevice);
```

---

## 3. Logging

Konstruktor

```
ILogger logger
```

und

```
context.Logger
```

existieren gleichzeitig.

In `Initialize()` wird

```
context.Logger
```

weitergegeben.

Andere Methoden nutzen

```
logger
```

---

Das wirkt doppelt.

Hier sollte nur eine Loggerquelle existieren.

# InputBackend

## ⚠️ Kleinigkeit

`InputBackendContext`

enthält

```
Logger
```

und

`InputBackendResolver`

bekommt den Logger nochmals separat.

```
new InputBackendResolver(
    inputContext,
    logger
)
```

Der Resolver besitzt also

```
context.Logger
```

UND

```
logger
```

Das ist doppelt.

---

### Lösung

Entweder

Context enthält Logger

oder

Resolver bekommt Logger.

Beides ist redundant.