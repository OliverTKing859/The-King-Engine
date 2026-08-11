Ja. **Jetzt wird es deutlich sauberer.** Und ich würde deine Idee sogar etwas stärker formulieren:

> Ein `InputChord` besteht aus **Modifier-Tokens** und genau **einem Primary-Token**.
> Der Primary-Token ist der zuletzt angegebene Token und definiert den eigentlichen Trigger.

Damit wird aus:

```csharp
AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.A)
```

semantisch:

```text
Modifier: CTRL  → Held
Modifier: SHIFT → Held
Primary:  A     → Pressed
```

Und genau das gehört in `InputChord`, **nicht** in `InputAction` und auch nicht in `InputBinding`.

Ein wichtiger Punkt bei deinem bisherigen Code: Du sortierst momentan **alle Tokens**. Damit geht die Information verloren, welcher Token der Primary war. Wir sollten also **vor dem Sortieren** den letzten Token herausnehmen und nur die Modifier sortieren.

Ich würde es so aufbauen.

### `InputChord` – erste Erweiterung

```csharp id="48172"
using TKingEngine.Composition.Input.Token;

namespace TKingEngine.Composition.Input.Chord
{
    /// <summary>
    ///     📋 Value-type input combination containing a primary token
    ///     and ordered modifier tokens.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputChord"/> defines complex input patterns such as
    ///         hotkey combinations and multi-device input actions.
    ///     </para>
    ///     <para>
    ///         The final token supplied to the constructor is treated as the
    ///         primary token. All preceding tokens are treated as modifiers.
    ///     </para>
    ///     <para>
    ///         Example:
    ///         <c>CTRL + SHIFT + A</c>
    ///         becomes <c>CTRL</c> and <c>SHIFT</c> as modifiers and
    ///         <c>A</c> as the primary token.
    ///     </para>
    ///     <para>
    ///         The primary token is the trigger input while modifier tokens
    ///         must remain active for the chord to match.
    ///     </para>
    /// </remarks>
    public readonly record struct InputChord
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     📦 <i>Ordered token storage containing modifiers followed by the primary token.</i>
        /// </summary>
        private readonly InputToken[] tokens;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     📄 Gets a read-only span containing all chord tokens.
        /// </summary>
        /// <remarks>
        ///     Modifier tokens are stored first and the primary token is stored last.
        /// </remarks>
        public ReadOnlySpan<InputToken> Tokens
            => tokens;

        /// <summary>
        ///     📄 Gets the primary trigger token of this chord.
        /// </summary>
        public InputToken PrimaryToken
            => tokens.Length > 0
                ? tokens[^1]
                : default;

        /// <summary>
        ///     📄 Gets a read-only span containing all modifier tokens.
        /// </summary>
        public ReadOnlySpan<InputToken> ModifierTokens
            => tokens.Length > 1
                ? tokens.AsSpan(0, tokens.Length - 1)
                : ReadOnlySpan<InputToken>.Empty;

        /// <summary>
        ///     📄 Gets the number of tokens contained in the chord.
        /// </summary>
        public int Count
            => tokens.Length;

        /// <summary>
        ///     🚩 Indicates whether this chord contains multiple input tokens.
        /// </summary>
        public bool IsCombo
            => tokens.Length > 1;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputChord"/> struct.
        /// </summary>
        /// <param name="tokens">
        ///     Input tokens forming the chord. The final token becomes the primary token.
        /// </param>
        public InputChord(params InputToken[] tokens)
        {
            if (tokens is null || tokens.Length == 0)
            {
                this.tokens = Array.Empty<InputToken>();
                return;
            }

            if (tokens.Length == 1)
            {
                this.tokens = new[]
                {
                    tokens[0]
                };

                return;
            }

            var copy = new InputToken[tokens.Length - 1];

            Array.Copy(
                tokens,
                0,
                copy,
                0,
                tokens.Length - 1
            );

            Array.Sort(copy, Compare);

            this.tokens = new InputToken[tokens.Length];

            Array.Copy(
                copy,
                0,
                this.tokens,
                0,
                copy.Length
            );

            // Primary token always remains last.
            this.tokens[^1] = tokens[^1];
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // COMPARISON
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     👋 Compares two modifier tokens deterministically by device type and code.
        /// </summary>
        private static int Compare(
            InputToken a,
            InputToken b
            )
        {
            int deviceCompare = a.Device.CompareTo(b.Device);

            return deviceCompare != 0
                ? deviceCompare
                : a.Code.CompareTo(b.Code);
        }
    }
}
```

Damit haben wir jetzt eine sehr wichtige Eigenschaft:

```csharp
new InputChord(
    CTRL,
    SHIFT,
    A
);
```

ergibt intern:

```text
tokens[0] = CTRL
tokens[1] = SHIFT
tokens[2] = A
               ↑
          PrimaryToken
```

Die Modifier dürfen weiterhin sortiert werden, weil ihre Reihenfolge semantisch egal ist.

---

## Und jetzt wird der Analyzer richtig schön

Dein bisheriges:

```csharp
IsComboPressed(InputChord chord)
```

war:

```text
alle Down
+
irgendeiner Pressed
```

Das können wir jetzt ersetzen durch die gewünschte Semantik:

```text
Modifier:
    IsDown()

Primary:
    IsPressed()
```

Der Boilerplate dafür:

```csharp id="62037"
/// <summary>
///     🎮 Checks whether an input chord was triggered during the current frame.
/// </summary>
/// <remarks>
///     All modifier tokens must currently be held while the primary token
///     must produce a rising edge during the current frame.
/// </remarks>
/// <param name="chord">
///     ⚙️ <i>The input chord definition to evaluate.</i>
/// </param>
/// <returns>
///     <see langword="true"/> if all modifiers are held and the primary
///     token was pressed; otherwise, <see langword="false"/>.
/// </returns>
internal bool IsComboPressed(InputChord chord)
{
    if (chord.Count == 0)
        return false;

    var modifiers = chord.ModifierTokens;

    for (int i = 0; i < modifiers.Length; i++)
    {
        if (!IsDown(modifiers[i]))
            return false;
    }

    return IsPressed(chord.PrimaryToken);
}
```

Das ist jetzt exakt deine gewünschte Semantik.

### Held

```csharp id="8m0f6s"
/// <summary>
///     🎮 Checks whether an input chord is currently held.
/// </summary>
/// <param name="chord">
///     ⚙️ <i>The input chord definition to evaluate.</i>
/// </param>
/// <returns>
///     <see langword="true"/> if all chord tokens are currently held;
///     otherwise, <see langword="false"/>.
/// </returns>
internal bool IsComboHeld(InputChord chord)
{
    if (chord.Count == 0)
        return false;

    var tokens = chord.Tokens;

    for (int i = 0; i < tokens.Length; i++)
    {
        if (!IsDown(tokens[i]))
            return false;
    }

    return true;
}
```

### Released

Und hier können wir endlich deinen aktuellen Fehler beheben:

```csharp id="af4q0x"
/// <summary>
///     🎮 Checks whether an input chord was released during the current frame.
/// </summary>
/// <remarks>
///     Modifier tokens must remain held while the primary token produces
///     a falling edge during the current frame.
/// </remarks>
/// <param name="chord">
///     ⚙️ <i>The input chord definition to evaluate.</i>
/// </param>
/// <returns>
///     <see langword="true"/> if all modifiers are held and the primary
///     token was released; otherwise, <see langword="false"/>.
/// </returns>
internal bool IsComboReleased(InputChord chord)
{
    if (chord.Count == 0)
        return false;

    var modifiers = chord.ModifierTokens;

    for (int i = 0; i < modifiers.Length; i++)
    {
        if (!IsDown(modifiers[i]))
            return false;
    }

    return IsReleased(chord.PrimaryToken);
}
```

Dann wird `KeyCodeBinding` entsprechend:

```csharp id="p9v3nq"
public override bool IsPressed(InputAnalyzer analyzer)
    => analyzer.IsComboPressed(chord);

public override bool IsHeld(InputAnalyzer analyzer)
    => analyzer.IsComboHeld(chord);

public override bool IsReleased(InputAnalyzer analyzer)
    => analyzer.IsComboReleased(chord);
```

---

## Und `IsCombo`?

Das ist jetzt plötzlich sehr einfach.

`InputChord` weiß:

```csharp id="l8u3c"
public bool IsCombo => tokens.Length > 1;
```

Das ist **keine Hardware-Auswertung**. Es ist eine strukturelle Eigenschaft des Chords.

Das ist ein wichtiger Unterschied:

```text
InputChord
    ↓
"Bin ich strukturell ein Combo?"
    → IsCombo
```

während:

```text
InputAnalyzer
    ↓
"Hat das Combo gerade ausgelöst?"
    → IsComboPressed()
```

Das gefällt mir wesentlich besser als `InputBinding.IsCombo`.

---

### Und damit bekommen wir später genau diese API

```csharp id="9d5a0p"
input.Register("Dodge", InputActionType.Pressed)
    .AddKey(
        KeyCode.LeftControl,
        KeyCode.LeftShift,
        KeyCode.A
    );
```

Intern:

```text
InputAction
    Type = Pressed

InputBinding
    └── InputChord
        ├── LeftControl → Modifier
        ├── LeftShift   → Modifier
        └── A           → Primary
```

Analyzer:

```text
LeftControl → Down?    ✓
LeftShift   → Down?    ✓
A           → Pressed? ✓

=> Action ausgelöst
=> IsCombo = true
```

Und bei:

```csharp
.AddKey(KeyCode.A)
```

gibt es keinen Modifier:

```text
A → Primary
```

also:

```text
Count = 1
IsCombo = false
```

**Das ist meiner Meinung nach jetzt eine sehr klare Grundlage.**

Ein Punkt würde ich aber bewusst noch **nicht** anfassen: `LongPress` und `DoublePress` bei einem Combo. Dafür haben wir mit `PrimaryToken` jetzt endlich die Grundlage, um später sauber zu entscheiden, ob `CTRL + A` bedeutet „A long-pressed, während CTRL gehalten wird“ bzw. „A double-pressed, während CTRL gehalten wird“. Das würde ich erst im nächsten Schritt festlegen, statt jetzt voreilig Logik einzubauen.


---

# InputAction und InputActionMaps

Nochmal nach der Architektur, Verantwortungen und wie man diese Klassen inhaltlich noch verbessern könnte.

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