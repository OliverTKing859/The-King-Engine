# ~~InputModule~~

~~Ist abhängig von Silk.Net, `SilkNetInputSettings`, dass muss unter `EngineConfig` aufgerufen werden.~~

# ~~InputState~~

~~Verantwortungen trennen zwischen der HauptState und Mouse, Keys, Gamepad~~

# InputAnalyzer

Combo wird nicht hinzugefügt.
Umbedingt fixen.

Und nach verbesserungen durchsehen. Vielleicht sogar auch hier wieder Tastatur, Mouse, Gamepad trennen.

---

1. ~~InputChord überarbeiten~~
   ↓
2. ~~Combo-Auslösung korrekt implementieren~~
   ↓
3. Ctrl + Shift + Alt beliebig kombinierbar
   ↓
4. IsComboPressed / IsComboHeld sauber definieren
   ↓
5. InputAnalyzer Verantwortlichkeiten prüfen
   ↓
6. Keyboard / Mouse / Gamepad Analyse trennen
   ↓
7. gemeinsames Token-Konzept beibehalten
   ↓
8. globale Token-Offsets möglichst entfernen
   ↓
9. danach API und Benennung aufräumen

---

1. Combo/Chord sauber korrigieren

InputChord sollte mehrere beliebige InputTokens aufnehmen können.

Zum Beispiel konzeptionell:

InputChord(
    InputToken token,
    params InputToken[] tokens
)

oder noch besser eine passende immutable Token-Sammlung.

Dann:

Ctrl + Shift + A

ist einfach:

[Ctrl, Shift, A]

Der Analyzer muss nicht wissen, dass Ctrl und Shift „Modifier“ sind.

Das ist wichtig, weil Ctrl, Shift und Alt aus Sicht des Low-Level-Input-Systems keine besondere Kategorie benötigen. Sie sind schlicht Keyboard-Tokens.

2. IsComboPressed und IsComboHeld unterscheiden

Die Semantik sollte glasklar sein.

IsComboHeld

Alle Bestandteile müssen aktuell gehalten werden:

Ctrl DOWN
Shift DOWN
A DOWN

=> true

Sobald einer losgelassen wird:

Ctrl DOWN
Shift UP
A DOWN

=> false
IsComboPressed

Der Chord wird genau in dem Frame ausgelöst, in dem der letzte benötigte Bestandteil gedrückt wird.

Beispiel:

Frame 1:
Ctrl ↓

Frame 2:
Shift ↓

Frame 3:
A ↓

=> IsComboPressed(Ctrl + Shift + A) == true

Das ist wesentlich robuster als einfach Main vorauszusetzen.

3. Tastatur, Mouse und Gamepad würde ich hier tatsächlich trennen

Das ist meiner Meinung nach der zweite wichtige Teil deiner TODO.

Der aktuelle InputAnalyzer macht momentan sehr viel:

InputAnalyzer
├── Keyboard
│   ├── IsDown
│   ├── IsPressed
│   ├── IsReleased
│   └── Timing
│
├── Mouse
│   ├── IsDown
│   ├── IsPressed
│   └── IsReleased
│
├── Gamepad
│   ├── IsDown
│   ├── IsPressed
│   └── IsReleased
│
├── Combo
├── Double Press
├── Long Press
├── Axis
└── Stick Processing

Das ist inzwischen ein ziemlich großer Verantwortungsbereich.

Ich würde aber nicht sofort drei komplett unabhängige Analyzer bauen.

Eher:

InputAnalyzer
│
├── KeyboardAnalyzer
├── MouseAnalyzer
└── GamepadAnalyzer

und darüber die gemeinsamen Konzepte:

InputToken
InputChord
InputState
KeyboardAnalyzer

Verantwortlich für:

IsDown(KeyCode)
IsPressed(KeyCode)
IsReleased(KeyCode)
GetHoldTime(KeyCode)
IsLongPressed(KeyCode)
IsDoublePressed(KeyCode)
MouseAnalyzer
IsDown(MouseButton)
IsPressed(MouseButton)
IsReleased(MouseButton)
GetHoldTime(MouseButton)
...
GamepadAnalyzer
IsDown(GamepadButton)
IsPressed(GamepadButton)
IsReleased(GamepadButton)

GetAxis(...)
GetLeftStick(...)
GetRightStick(...)

Der Gamepad-Teil ist ohnehin bereits qualitativ anders als Keyboard/Mouse, weil er zusätzlich analoge Eingaben besitzt.

# InputBinding

### Verbesserung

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

---
---
---

# WindowDevice

## 2. GraphicsBackend Mapping

Im Konstruktor:

```
switch(graphicsSettings)
```

Dadurch kennt das Windowing:

- OpenGL
- Vulkan

Eigentlich müsste Windowing gar nichts über Graphics APIs wissen.

Das wäre schöner als Factory.

Zum Beispiel

```
IGraphicsAPIBuilder
```

↓

```
WindowDevice
```

↓

```
GraphicsAPI
```

Dann wäre Windowing vollständig unabhängig vom Rendering.

**Nicht notwendig.**

Aber architektonisch sauberer.

# 🟡 SilkNetWindowContext implementieren?

# WindowBackend

## 🟡 1. Doppelter Logger

Im Resolver existiert

```
private readonly ILogger logger;
```

gleichzeitig enthält

```
WindowBackendContext.Logger
```

ebenfalls denselben Logger.

Dadurch existieren zwei Referenzen auf dasselbe Objekt.

### Empfehlung

Entweder

```
context.Logger
```

verwenden

oder

den Logger aus dem Context entfernen.

Momentan ist es leicht redundant.

---

## 🟡 2. WindowBackendContext

Der Name

```
Context
```

passt.

Allerdings ist die Klasse eigentlich eher

> ConstructionContext

oder

> ResolutionContext

Da sie ausschließlich beim Erzeugen verwendet wird.

Ist aber Geschmackssache.

# Logger

# Architekturanalyse

## 1. Dead Code

Der größte Punkt.

```
DisabledCategories
```

existiert komplett ungenutzt.

Entweder

- entfernen

oder

- konsequent verwenden.

---

## 2. Doppelte Speicherung

Momentan existieren theoretisch zwei Mechanismen

```
DisabledCategories
DisabledRules
```

aber nur einer wird verwendet.

Das erhöht unnötig die Komplexität.

Ich würde ausschließlich

```
DisabledRules
```

verwenden.

Mit

```
(Category, null)
```

hast du bereits das vollständige Verhalten.

---

## 3. ToUpper()

Momentan passiert überall

```
category.ToUpper()
```

ohne Culture.

Ich würde daraus machen

```
ToUpperInvariant()
```

Da Logging technisch ist und keine sprachabhängige Großschreibung benötigt.

---

## 4. LoggerConfig

Ich würde LoggerConfig als reine Datenklasse betrachten.

Momentan ist das der Fall.

Das gefällt mir.

Keine Änderung notwendig.

# Cursor Converter

## 1. Fallback

### ❌ Aktuell

```
_ => SilkNetCursorMode.Normal
```

Das verschluckt ungültige Enumwerte vollständig.

Dadurch merkt später niemand, dass irgendwo ein Fehler entstanden ist.

Gerade in einer Engine ist das Debuggen dadurch schwerer.

### Empfehlung

Falls Performance egal ist:

```
_ => throw new ArgumentOutOfRangeException(...)
```

Falls der Fallback bewusst gewollt ist (Release-Stabilität), solltest du das ausdrücklich dokumentieren.

Die Dokumentation erwähnt den Fallback bereits, allerdings fehlt die Begründung.

Zum Beispiel:

> Unknown values intentionally fall back to `Normal` to maintain platform stability even when invalid enum values are supplied.

Dann versteht jeder Entwickler sofort, dass das Design Absicht ist.

---

## 2. Verantwortlichkeit

Du schreibst mehrfach

> Bounding Box Clamping

Das ist korrekt.

Ich würde aber überall dieselbe Bezeichnung verwenden.

Momentan steht einmal

> Bounding Box Clamping

und später

> physische Beschränkung der Mauszeiger-Position

Einheitlicher wäre beispielsweise:

> Cursor confinement (bounding box clamping)

Dann benutzt die komplette Dokumentation denselben Begriff.

# SilkNetBackend

## 1. SilkNetCursorContext existiert ohne Funktion ⭐

### ❌ Fehler

Du besitzt

```
SilkNetCursorContext
```

welcher leer ist.

```
internal sealed class SilkNetCursorContext
{
    // Future
}
```

Gleichzeitig existiert

```
CursorBackendContext
```

welcher tatsächlich benutzt wird.

---

### Problem

Es gibt zwei Context-Klassen.

Nur eine davon wird verwendet.

Das verwirrt zukünftige Entwickler.

---

### ✅ Lösung

Entweder

- `SilkNetCursorContext` löschen

oder

- tatsächlich verwenden.

Im jetzigen Zustand würde ich ihn entfernen.

---

## 2. Hard Cast

### ❌ Fehler

```
var silkContext =
    (SilkNetWindowInputContext)context.InputContext;
```

Das funktioniert.

Aber dadurch weiß das Backend bereits exakt,

> welcher InputContext existiert.

Dadurch entsteht eine harte Kopplung.

---

### Verbesserung

Falls später

- SDL
- GLFW
- Win32

existieren,

musst du diese Klasse anpassen.

Ich würde deshalb überlegen,

ob

```
CursorBackendContext
```

direkt den fertigen

```
IMouse
```

liefert.

Dann kennt das Backend den WindowInputContext gar nicht mehr.

Das wäre sauberer.

## 3. Logging

### ❌ Kleinigkeit

```
SilkNetCursorDevice created ...
```

Der Logger ist nur beim Erzeugen aktiv.

Falls später

```
mouse == null
```

auftritt,

wäre ein

```
Warning
```

sehr hilfreich.

Beispielsweise

```
No hardware mouse detected.
Cursor commands will be ignored.
```

Das spart später Debugging.

# Cursor

## 1. Logger doppelt vorhanden ⭐

Hier ist mir etwas aufgefallen.

`CursorBackendContext`

enthält bereits

```
ILogger Logger
```

Gleichzeitig besitzt

```
CursorBackendResolver
```

noch einmal

```
private readonly ILogger logger;
```

Und im Konstruktor:

```
CursorBackendResolver(
    CursorBackendContext context,
    ILogger logger)
```

später:

```
new SilkNetCursorBackend(
    context,
    context.Logger
)
```

---

### Problem

Es existieren zwei Logger-Referenzen.

Beide zeigen vermutlich auf dieselbe Instanz.

Das ist redundant.

---

### ✅ Lösung

Entweder

```
CursorBackendContext
```

enthält keinen Logger

**oder**

der Resolver verwendet ausschließlich

```
context.Logger
```

Dann existiert der Logger nur einmal.

---

## 2. Switch Expression

Sehr gut gelöst.

```
settings switch
{
    SilkNetCursorSettings => ...
}
```

Das erfüllt das Open/Closed-Prinzip hervorragend.

Hier gibt es nichts zu verbessern.

# RendererBackend

## Kleinere Schwäche 1

RendererBackendContext

ist momentan eigentlich nur

```
WindowHandle
EventBus
Logger
```

also drei Properties.

Falls später noch

```
Allocator

GraphicsCapabilities

MemoryManager

SynchronizationManager
```

hinzukommen,

ist das völlig okay.

Momentan könnte man theoretisch direkt den Constructor aufrufen.

Ich würde den Context trotzdem behalten.

Warum?

Weil er zukünftiges Wachstum auffängt.

Also:

**Kein Änderungsbedarf.**

---

## Kleinere Schwäche 2

Resolver benutzt

```
switch(settings)
```

Das bedeutet:

Bei jedem neuen Backend

musst du

```
RendererBackendResolver
```

ändern.

Dadurch verletzt man leicht das Open/Closed Principle.

Später wäre besser:

```
Dictionary<Type, Func<IRendererBackend>>
```

oder

```
BackendFactoryRegistry
```

Dann muss der Resolver nie wieder geändert werden.

Für aktuell völlig okay.

---

## Kleinere Schwäche 3

Der Resolver kennt

```
VulkanBackend
```

direkt.

Dadurch hängt Infrastructure.Backend

von Vulkan ab.

Das ist vermutlich gewollt.

Falls irgendwann

Plugins

DLLs

dynamische Backends

kommen,

würde man stattdessen Factories registrieren.