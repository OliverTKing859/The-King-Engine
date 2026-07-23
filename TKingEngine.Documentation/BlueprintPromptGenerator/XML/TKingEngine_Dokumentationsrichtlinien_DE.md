# XML Class Dokumentation

**AI Instructions**

Add the following elements where appropriate:

* Comments
* Logger entries
* Summaries

All comments, summaries, and logger messages must be written in English.

---

# 1. CODE ARCHITEKTUR

## CODE ALIGNMENT

TKingEngine verwendet vertikale Ausrichtung für zusammengehörige Deklarationen und Zuweisungen, um die Lesbarkeit und das visuelle Scannen zu verbessern.

Wenn mehrere Variablen, Parameter, Felder oder Zuweisungen zum selben logischen Block gehören, sollten sie so ausgerichtet werden, dass Bezeichner, Zuweisungsoperatoren und Werte saubere visuelle Spalten bilden.

Diese Regel gilt nur innerhalb desselben logischen Codeblocks.

### Beispiel

#### Field Alignment

```csharp
// ═══ 🧠 Engine Logger
private readonly ILogger         logger;

// ═══ ⚙️ Engine Input State
private readonly InputState      state;

// ═══ ⚙️ Engine Input Analyzer
private readonly InputAnalyzer   analyzer;

// ═══ ⚙️ Engine Input Registry
private readonly InputRegistry   registry;

// ═══ ⚙️ Engine Input Query Service
private readonly InputQueryService queryService;

```

#### Constructor Parameter Alignment

```csharp
public InputManager(
    ILogger           logger,
    InputState        state,
    InputAnalyzer     analyzer,
    InputRegistry     registry,
    InputQueryService queryService)
{
// Assignment Alignment
this.logger       = logger;
this.state        = state;
this.analyzer     = analyzer;
this.registry     = registry;
this.queryService = queryService;
}

```

#### Local Variable Alignment

```csharp
var actionMap     = registry.GetMap(name);
var contextHandle = InputContext.Gameplay;
var priority      = actionMap.Priority;

```

### Regeln

* Deklarationen nur innerhalb desselben logischen Blocks ausrichten.
* Konstruktor-Zuweisungen immer dann ausrichten, wenn mehrere Zuweisungen zusammen auftreten.
* Feld-Deklarationen ausrichten, wenn mehrere Felder mit ähnlichem Zweck gruppiert sind.
* Keine übermäßigen Abstände über nicht zusammenhängende Codeabschnitte hinweg einfügen.
* Lesbarkeit hat Vorrang vor strikter Ausrichtung.
* Kleine Blöcke mit ein oder zwei Deklarationen benötigen keine Ausrichtung.
* Wenn eine neue Deklaration zu einem ausgerichteten Block hinzugefügt wird, sollte der gesamte Block neu ausgerichtet werden.
* Der Zuweisungsoperator (=) sollte, wo praktikabel, eine konsistente vertikale Spalte bilden.

Das Ziel ist es, große Engine-Systeme leichter scanbar und wartbar zu machen, ohne die Funktionalität zu beeinträchtigen.

---

## WRAPPING & LINE BREAKS

Um saubere und scanbare Codestrukturen zu erhalten, müssen lange Deklarationen, Zuweisungen und Rückgaben über mehrere Zeilen umgebrochen werden, anstatt sie als eine einzige durchgehende Zeile zu schreiben.

### Regeln

* **Return Statements:** Beim Zurückgeben neuer, umgebrochener Instanzen oder komplexer Ausdrücke die Argumente oder den Body in eine neue, eingerückte Zeile setzen.
* **Class Inheritances:** Den Doppelpunkt (`:`) und die Basis-Interface-/Klassenangabe in eine neue, eingerückte Zeile unterhalb der Klassendefinition setzen.
* **Constructor Parameters & Multi-line Bodies:** Parameter sauber umbrechen und einfache Zuweisungen, sofern es die Klarheit verbessert, in einen mehrzeiligen Body setzen.

### Beispiele

#### Wrapped Return Statement
```csharp
// ❌ Avoid single-line chaining for complex returns
return new SilkNetNativeWindowHandle(native);

//  Clean wrapped format
return new SilkNetNativeWindowHandle(
    native
);

```

#### Wrapped Class Inheritance

```csharp
// ❌ Avoid pushing inheritances far to the right
public sealed class InputBackendFactory : IInputBackendFactory

//  Clean wrapped format
public sealed class InputBackendFactory :
    IInputBackendFactory

```

#### Wrapped Constructor & Body

```csharp
// ❌ Avoid squeezing parameters and logic onto one line
public SilkNetWindowInputContext(IInputContext native) { Native = native; }

//  Clean wrapped format
public SilkNetWindowInputContext(
    IInputContext native
)
{
    Native = native;
}

```

---

## Comment System

TKingEngine verwendet einen strukturierten, visuellen Kommentarstil, um die Lesbarkeit und Navigation innerhalb großer Systeme zu verbessern.

### Inline Comment Style

```csharp
// ═══ Comment

```

Inline-Kommentare werden als visuelle Markierungen für wichtige Implementierungsdetails, Engine-Verhalten oder nicht offensichtliche Logik verwendet.
Sie sollten nur verwendet werden, wenn die Absicht des Codes nicht unmittelbar ersichtlich ist.

#### Beispiel

```csharp
// ═══ Accumulate engine time for time-based input detection
elapsedTime += (float)delta;

// ═══ Poll all devices without enumerator allocation
for (int i = 0; i < devices.Count; i++)
    devices[i].Poll(state);

```

### Section Headers

TKingEngine verwendet große, visuelle Section-Header, um logische Bereiche innerhalb einer Klasse voneinander zu trennen.

```csharp
// ════════════════════════════════════════════════════════════
// SECTION HEADER
// ════════════════════════════════════════════════════════════

```

Diese Header verbessern die Navigation und sorgen für eine konsistente Struktur innerhalb der gesamten Engine.

#### Common Section Layout

```csharp
// FIELDS
// PUBLIC / PROPERTIES
// CONSTRUCTOR
// CONTEXT SYSTEM
// HELPER

```

Nicht jede Klasse benötigt alle Sections. Die Struktur richtet sich nach der Verantwortlichkeit der Klasse.

#### FIELDS

Enthält private, readonly und interne State-Felder.

* **Regel:** Jeder Kommentar muss mit einem passenden strukturellen Emoji (z. B. `🧠`, `⚙️`, `📦`) versehen sein, um den Zweck des Feldes visuell zu kennzeichnen.

```csharp
// ═══ 🧠 Console logger
private readonly ILogger logger;

// ═══ 📦 Marks cached data as outdated
private bool dirty = true;

```

#### PUBLIC / PROPERTIES (and Methods)

Enthält öffentlich zugängliche Properties, APIs oder State-Exposition.

* **Regel:** Kommentare und einzeilige Summaries über Properties und öffentlichen Methoden müssen mit einem passenden strukturellen Emoji beginnen.

```csharp
/// <summary>
///     🚀 Gets the currently active cursor mode.
/// </summary>
public EngineCursorMode CurrentMode
    => controller.CurrentMode;

```

#### **Beispiel:** *CONSTRUCTOR*

Wird verwendet, wenn die Klasse Dependency Injection oder Laufzeit-Initialisierung benötigt.

```csharp
/// <summary>
///     Initializes a new instance of the InputManager class.
/// </summary>
public InputManager(
    ILogger    logger,
    InputState state)
{
    this.logger = logger;
    this.state  = state;
}

```

#### METHOD CATEGORIES

Wird verwendet, um zusammengehörige Funktionalität zu lesbaren Systemen zu gruppieren.

```csharp
// ════════════════════════════════════════════════════════════
// CONTEXT SYSTEM
// ════════════════════════════════════════════════════════════

```

##### Beispiel

```csharp
/// <summary>
///     🔄 Enables the specified input context within the system.
/// </summary>
public void EnableContext(InputContextHandle handle)
    => contextManager.EnableContext(handle);

```

#### HELPER

Enthält interne Utility-Methoden, die zur Reduzierung von Duplikaten oder zur Vereinfachung des Logikflusses dienen.

```csharp
// ════════════════════════════════════════════════════════════
// HELPER
// ════════════════════════════════════════════════════════════

```

---

# 2. LOGGER SYSTEM

Der Logger verbessert das Debugging und die Laufzeitdiagnose innerhalb der gesamten Engine.
Er ist für strukturiertes, kategoriebasiertes Logging mit optionalen Klassen-/Kontextinformationen ausgelegt, um eine klare Nachverfolgbarkeit zur Laufzeit zu ermöglichen.

### Log Levels

| Level | Priority | Beschreibung |
| --- | --- | --- |
| Trace | 0 | Wird für frame-basiertes oder hochfrequentes Debugging verwendet. Nur für temporäre Diagnosezwecke gedacht. |
| Debug | 1 | Wird für technische Entwicklungsinformationen wie Registrierungen, Modulzustand oder Ausführungsablauf verwendet. |
| Info | 2 | Wird für normale Laufzeitereignisse und erfolgreiche Operationen verwendet. |
| Warn | 3 | Kennzeichnet unerwartete, aber wiederherstellbare Situationen. |
| Error | 4 | Repräsentiert Fehler, die verhindern, dass ein Feature oder Subsystem korrekt funktioniert. |
| Fatal | 5 | Kritischer Engine-Fehler. Führt in der Regel zum Herunterfahren oder zur Terminierung. |

#### Logger Example

```csharp
// ═══ 🧠 Console Logger
private readonly ILogger logger;
// ═══ 📦 Logging Category
private static readonly LogCategory LogCategory = LogCategory.Input;
// ═══ 🧭 Logging Context
private static readonly string LogContext = "ActionMap";

logger.Debug(
    LogCategory,
    LogContext,
    "Input system initialized."
);

```

### Exception Handling Rules

Alle Exceptions müssen explizit über das Logger-System geloggt werden.

* **Warn** verwenden, wenn das System die Ausführung sicher fortsetzen kann.
* **Error** verwenden, wenn ein Fehler dazu führt, dass ein Subsystem oder Feature nicht mehr funktioniert oder abstürzt.
* **Fatal** nur für kritische Engine-Fehler verwenden, die ein Herunterfahren oder eine Terminierung erfordern.

#### Beispiel:

##### High-Level

```csharp
try
{
    InitializeVulkan();
}
catch (Exception ex)
{
    logger.Error(
        LogCategory.Vulkan,
        "LogContext",
        "Vulkan initialization failed.",
        ex
    );
}

```

##### Low-Level

```csharp
if (!InitializeVulkan())
{
    logger.Error(LogCategory.Vulkan, "LogContext", "Vulkan initialization failed.");
    return false;

    throw new InvalidOperationException(
        $"{LogCategory}:{ LogContext} Vulkan initialization failed."
    );
}

```

---

### Logging Guidelines

* Übermäßiges Logging in frame-basierten Systemen vermeiden, außer bei Verwendung von **Trace**.
* Debug-Logs sollten nur für Entwicklung und Subsystem-Zustandsverfolgung verwendet werden.
* Strukturierte Kategorien (`LogCategory + LogContext`) immer der rohen String-Verkettung vorziehen.
* Logging über alle Engine-Module hinweg konsistent halten.

---

# 3. SUMMARY THEMA (XML Summaries)

XML-Summaries sind erforderlich für:

* öffentliche Member
* interne Engine-APIs
* wichtige Abstraktionen

Private oder geschützte (protected) Member benötigen nur dann Summaries, wenn die Logik komplex oder nicht offensichtlich ist.

### 🧠 Emoji Usage in XML Summaries (WICHTIGE REGEL)

Emojis sind innerhalb von XML-Summaries für Felder, öffentliche Properties und Methoden **erlaubt und erforderlich**, jedoch unter strengen semantischen Einschränkungen.

#### Erlaubte Verwendung

* Nur zur **kategorialen Kennzeichnung**
* Nur wenn es die Scanbarkeit verbessert
* Nur in **Engine-Level- oder Diagnose-APIs**

#### Empfohlene Fälle

| **Emoji** |         **Thema / Begriff**         | **Bedeutung & Funktion in der TKingEngine**                                                                                                                                           |
| :-------: | :---------------------------------: | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
|  *Topic*  |         **Klassen & Typen**         |                                                                                                                                                                                       |
|    🧱     |         *Klassen (Classes)*         | Kennzeichnet konkrete Klassen-Implementierungen in den jeweiligen Schichten.                                                                                                          |
|    🤝     |    *Schnittstellen (Interfaces)*    | Markiert Verträge und Schnittstellen, hauptsächlich in der **Abstractions**-Schicht (z. B. `IRenderer`, `IWindow`).                                                                   |
|    🏛️    |   *Abstrakte Klassen (Abstracts)*   | Kennzeichnet abstrakte Basisklassen ohne eigene Logik als Grundgerüst.                                                                                                                |
|    📋     |        *Werttypen (Structs)*        | Kennzeichnet reine Datenstrukturen, DTOs, Vektoren und Records (z. B. `Vec2D<T>`).                                                                                                    |
|    🌍     |        *Union* (later C# 15)        | Markiert Typen-Vereinigungen oder discriminated unions für erweiterte Typabfragen.                                                                                                    |
|    🐣     |     *Konstruktor (Constructor)*     | Kennzeichnet die Instanziierung und Initialisierung von Objekten.                                                                                                                     |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |    **Funktions-Schlüsselwörter**    |                                                                                                                                                                                       |
|    ⚙️     |    *System-Logik & Engine-Herz*     | Markiert Kern-Logik und Backend-Engine-Systeme aus der **Core**-Schicht (z. B. `EngineLoop`, `Time`).                                                                                 |
|    🏗️    |    *Architektur (Architecture)*     | Kennzeichnet strukturelle Schichten-Regeln, fundamentale System-Konstruktionen, Entwurfsmuster (z. B. Composition Root) sowie Komponenten, die das architektonische Fundament bilden. |
|    🧠     |      *Orchestrator & Manager*       | Kennzeichnet den globalen `EngineOrchestrator` oder zustandsbehaftete Manager, die Modul-Logik verwalten.                                                                             |
|    🛠️    |        *Resolver & Backend*         | Kennzeichnet Auswahllogik für Implementierungen (Resolver) sowie konkrete Grafik/API-Backends in **Infrastructure**.                                                                  |
|    📦     |       *Daten, Zustand, Cache*       | Kennzeichnet reine Zustände, Konfigurationen, Asset-Caches und Datencontainer ohne Verhalten.                                                                                         |
|    🩷     |     *Lebenszyklus (Lifecycle)*      | Signalisiert Komponenten und Phasen, die direkt den offiziellen Engine-Lifecycle durchlaufen (`Build` $\rightarrow$ `Dispose`).                                                       |
|    📒     |         *Kontext (Context)*         | Kennzeichnet reine Zustands- und Handle-Container innerhalb von Backends (z. B. Vulkan `DeviceContext`).                                                                              |
|    🎆     |        *Ereignisse (Events)*        | Markiert reine Event-Signaturen, Event-Busse und Entkopplungssignale zwischen Modulen.                                                                                                |
|    👋     |      *Hilfsmethoden (Helpers)*      | Kennzeichnet interne mathematische Bit-Operationen, Konvertierungen oder private Hilfsfunktionen.                                                                                     |
|    📄     | *Namens-Eigenschaften (Properties)* | Kennzeichnet Bezeichner- und Namens-Eigenschaften (z. B. `string Name`, `string Id`, Modulbezeichner).                                                                                |
|    📜     |    *Registrierungen (Register)*     | Markiert Registrierungs-Systeme, Anmelde-Funktionen oder Lookup-Tabellen (z. B. `ModuleRegistry`).                                                                                    |
|    🐍     |       *Pipeline & Datenfluss*       | Kennzeichnet eine lineare, fließende Daten-Verarbeitungskette ohne starren Loop (z. B. die `Asset-Pipeline`).                                                                         |
|    🔄     |   *Updates & Verarbeitungs-Loop*    | Markiert die kontinuierliche, sich wiederholende Ausführung zur Laufzeit (z. B. Frame-Updates im `EngineLoop`).                                                                       |
|    🗺️    |   *Mappings, Actions Maps & Maps*   | Kennzeichnet Eingabe-Zuweisungen (`Actionmaps`), Rauschfunktionen (`Noise`) oder logische Daten-Karten.                                                                               |
|    🚀     |     *Performance & Fast-Paths*      | Markiert den Zünder der Engine (`EngineBootstrap`), kritische Fast-Paths oder performancerelevante APIs.                                                                              |
|    🧭     |   *Navigation & Service-Routing*    | Kennzeichnet die Service-Vermittlung (`IModuleServices`), API-Resolver oder Routing-Mechanismen.                                                                                      |
|     ⌛     |      *Frame-Zeit, & Deltatime*      | Kennzeichnet dynamische Zeitmessung, variable Frame-Schritte (`Deltatime`) oder das Handling einzelner Frames.                                                                        |
|    🕰️    |               *Ticks*               | Markiert verstrichene CPU-Ticks oder diskrete System-Takte im Zeitgeber.                                                                                                              |
|    ⏱️     |    *Fixed Ticks & Akkumulierung*    | Markiert akkumulierte Zeitpuffer (`Accumulated time`) und den deterministischen Herzschlag der Engine.                                                                                |
|    🔍     |          *Suche & Lookup*           | Kennzeichnet Suchoperationen, Filterungen oder das Finden von Modulen/Services in Registries.                                                                                         |
|    📺     |         *Rauschen (Noise)*          | Signalisiert prozedurale Generierungs-Algorithmen, Perlin/Simplex Noise oder Zufalls-Karten.                                                                                          |
|    💥     |         *Exception & Crash*         | Markiert bewusst geworfene Laufzeit-Fehler (`Exceptions`), fatal abgebrochene Zustände, Panic-Handler oder Crash-Reporting-Systeme.                                                   |
|    🐞     |           *Bugs (Fehler)*           | Signalisiert temporäre Workarounds, bekannte Fehler-Pfade, Debugging-Hilfsmethoden oder Fixes für spezifische Edge-Cases.                                                             |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |      **Text- Schlüsselwörter**      |                                                                                                                                                                                       |
|    📔     |         *Muster (Pattern)*          | Kennzeichnet die Einhaltung eines spezifischen Entwurfsmusters (z. B. Manager-Resolver-Backend).                                                                                      |
|    📰     |       *Abschnittsüberschrift*       | Dient zur visuellen Gliederung innerhalb von Code-Dokumentationen und XML-Kommentaren.                                                                                                |
|    💬     |       *Kommentare & Hinweise*       | Kennzeichnet erklärende Anmerkungen, Architektur-Notizen oder Entwickler-Hinweise im Code.                                                                                            |
|    🎲     |           *Block, Voxel*            | Kennzeichnet Voxel-Strukturen, Block-Daten oder räumliche Raster-Einheiten.                                                                                                           |
|    📂     |         *Usings & Importe*          | Kennzeichnet Import-Anweisungen und Abhängigkeits-Deklarationen auf Datei-Ebene.                                                                                                      |
|    🗂️    |      *Struktur & Organisation*      | Kennzeichnet organisatorische Ordner-Strukturen, Namespaces oder Modul-Gruppierungen.                                                                                                 |
|    📑     |       *Kategorie (Category)*        | Kennzeichnet die Zuordnung zu bestimmten Log-Kategorien (`LogCategory`), Modul-Klassifizierungen oder thematischen Gruppierungen im Code.                                             |
|    🧩     |       *Beispiele (Examples)*        | Kennzeichnet Beispiel-Implementierungen, Code-Snippets oder Verwendungsbeispiele in Kommentaren.                                                                                      |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |     **Thread-Schlüsselwörter**      |                                                                                                                                                                                       |
|    ⚠️     |    *Einschränkungen & Warnungen*    | **Wichtiger Warnmarker:** Signalisiert Architektur-Ausnahmen, Thread-Grenzen oder kritische Schichten-Restriktionen.                                                                  |
|    ♻️     |    *Thread-Sicher (Thread-Safe)*    | Signalisiert, dass eine Komponente oder Methode bedenkenlos von mehreren Threads gleichzeitig aufgerufen werden kann.                                                                 |
|     ⛔     |  *Nur Haupt-Thread (Main Thread)*   | **Kritischer Marker:** Signalisiert, dass eine Komponente exklusiv auf dem Engine-Main-Thread aufgerufen werden muss.                                                                 |
|    🔒     |       *Intern Synchronisiert*       | Kennzeichnet Komponenten, die intern über Locks oder Mutexe selbst für ihre Thread-Sicherheit sorgen.                                                                                 |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |       **Modul-Lebenszyklus**        |                                                                                                                                                                                       |
|    🏗️    |  *Phase 1 & 2: Erstellen & Bauen*   | Markiert Konstruktion, `Create()`-Methoden, Fabriken (Factories) und die `Build`-Phase (`IBuildableModule`).                                                                          |
|    🔌     |    *Phase 3: Verdrahten (Wire)*     | Kennzeichnet das Verknüpfen und Zusammenstecken von Abhängigkeiten in der `Wire`-Phase (`IWireableModule`).                                                                           |
|     ✅     |        *Phase 4: Validieren*        | Markiert die Überprüfung von Konfigurationen und Systemzuständen in der `Validate`-Phase (`IValidatableModule`).                                                                      |
|    🚀     |        *Phase 5: Aktivieren*        | Signalisiert das Zünden und Starten der Systeme in der `Activate`-Phase (`IActivateableModule`).                                                                                      |
|    🔁     |    *Phase 6: Laufzeit (Runtime)*    | Markiert den aktiven Herzschlag der Engine, Frame-Updates, kontinuierliche Verarbeitung (`IRuntimeModule`).                                                                           |
|    🧹     |   *Phase 7: Entsorgen (Dispose)*    | Kennzeichnet die kontrollierte Freigabe von Ressourcen, das Zerstören (`Destroy()`) und das `IDisposableModule`.                                                                      |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |      **Modul-Schlüsselwörter**      |                                                                                                                                                                                       |
|    🧩     |       *Modul & Modul-Kontext*       | Kennzeichnet konkrete Modul-Implementierungen (`IModule`, `Module`) oder den `ModuleContext`.                                                                                         |
|    📚     |     *Modul-Sammlung & Registry*     | Markiert die Auflistung aller Module, Meta-Module oder das zentrale Registrierungs-Verzeichnis (`ModuleRegistry`).                                                                    |
|    🧷     |       *Service & Vermittler*        | Kennzeichnet eine zustandslose Hilfs- oder Transformations-Komponente (`IModuleServices`, `ModuleService`).                                                                           |
|    🧺     |         *Service-Registry*          | Markiert den Container, über den Root Infrastructure-Factories typsicher anmeldet (`IModuleServiceRegistry`).                                                                         |
|    📊     |  *Modul-Reihenfolge & Reihenfolge*  | Signalisiert die Bestimmung, Sortierung oder Analyse der Modul-Reihenfolge innerhalb des Orchestrators.                                                                               |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |           **Properties**            |                                                                                                                                                                                       |
|    🔼     |     *Aktiviert-Schalter (bool)*     | Signalisiert Aktivierungs-Zustände (z. B. `bool IsEnabled`) – Wert schaltet eine Funktion ein.                                                                                        |
|    🚩     |    *Status-Flags & Dirty (bool)*    | Kennzeichnet Zustandsabfragen (z. B. `bool IsValid`), Prädikate oder Status-Marker (`Dirty`-State).                                                                                   |
|    🔽     |    *Deaktiviert-Schalter (bool)*    | Signalisiert Deaktivierungs- oder Sperr-Zustände (z. B. `bool IsDisabled`, `bool IsDisposed`).                                                                                        |
|    🎚️    |   *Allgemeine Bool-Eigenschaften*   | Kennzeichnet sonstige Schalter, Optionen oder Umschalt-Parameter vom Typ `bool`.                                                                                                      |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |          **Console Topic**          |                                                                                                                                                                                       |
|    🖨️    |     *Konsolenausgabe (Logger)*      | Kennzeichnet System-Logger (`ILogger`), Formatierung, Konsolen-Drucker sowie Methoden zur Diagnose-, Debug- und Log-Ausgabe.                                                          |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |           **Input Topic**           |                                                                                                                                                                                       |
|    ⌨️     |        *Tastatur (Keyboard)*        | Kennzeichnet Klassen, Enums (z. B. `KeyCode`) oder Event-Strukturen zur Tastatur-Verarbeitung.                                                                                        |
|    🖱️    |           *Maus (Mouse)*            | Kennzeichnet Maus-Interaktionen, Cursor-Zustände, Koordinaten-Konvertierungen und `MouseButton`-Enums.                                                                                |
|    🎮     |     *Game Controller & Gamepad*     | Markiert Schnittstellen zur Gameplay-Eingabe oder High-Level Gamepad- und Controller-Abstraktionen.                                                                                   |
|    🕹️    |         *Joystick & Achsen*         | Kennzeichnet dedizierte, hardwarenahe Joystick-Achsen, Flugsteuerungs-Peripherie oder analoge Eingaben.                                                                               |
|           |                                     |                                                                                                                                                                                       |
|  *Topic*  |          **Window Topic**           |                                                                                                                                                                                       |
|    🪟     |      *Fenster-System (Window)*      | Kennzeichnet Fenster-Verwaltung, Auflösung, Display-Modi oder Schnittstellen aus dem `WindowModule`.                                                                                  |

> Für bestimmte Texte bitte ein passendes Emoji einfügen.
> Beispiel: „key.held" ist `🔥`, weil es die CPU hochdreht.

#### Verbotene Verwendung

* dekorative Emoji-Verwendung
* mehrere Emojis pro Summary
* Emojis in Low-Level-SDK-/öffentlichem API-Rauschen
* das Ersetzen technischer Bedeutung durch Emojis

---

### Faustregel

> Emojis in XML-Summaries müssen die *Struktur klären*, nicht den Text dekorieren.

---

### Beispiel

```csharp
/// <summary>
///     ⚙️ Central composition root responsible for constructing,
///     wiring, validating, and activating all engine modules.
/// </summary>

```

### XML Documentation Tags

XML-Tags nur verwenden, wenn sie für das Subsystem oder Design der API relevant sind.
Unterstützte Tags umfassen:

```csharp
<summary>
<remarks>
<param>
<returns>
<exception>
<example>
<see>
<seealso>
<inheritdoc />

```

### XML Documentation Formatting

XML-Dokumentation so formatieren, dass sie im Quellcode gut lesbar ist.
Lange Summaries, Remarks, Beschreibungen oder Beispiele nicht als einen einzigen durchgehenden Textblock schreiben.
Inhalte bevorzugt über mehrere Zeilen umbrechen und die Einrückung konsistent mit dem umgebenden Code ausrichten.

```csharp
/// <summary>
///     ⚙️ Central composition root responsible for constructing,
///     wiring, validating, and activating all engine modules.
/// </summary>

```

#### Single-Line Summaries (Short Messages / Properties / Public Fields)

Für öffentliche Properties, einfache Felder oder sehr kurze, selbsterklärende Meldungen die XML-Summary in **eine einzige Zeile** zusammenfassen, um visuellen Ballast zu reduzieren und vertikalen Platz zu sparen. **Sicherstellen, dass das passende Emoji direkt am Anfang steht.**

```csharp
/// <summary>📦 The unique identifier for the engine instance.</summary>
public Guid InstanceId { get; init; }

/// <summary>🚀 Gets a value indicating whether the engine is currently running.</summary>
public bool IsRunning { get; private set; }

```

#### Larger Documentation Blocks

Für größere Dokumentationsblöcke:

* Einrückung innerhalb von XML-Tags verwenden.
* Lange Sätze über mehrere Zeilen umbrechen.
* Logische Abschnitte bei Bedarf durch leere XML-Zeilen trennen.
* `<para>`-Elemente für einzelne Absätze verwenden.
* Listeneinträge vertikal ausgerichtet und leicht scanbar halten.
* Lesbarkeit des Quellcodes gegenüber der Minimierung der Zeilenanzahl bevorzugen.

```csharp
/// <remarks>
///     <para>
///         The orchestrator executes the engine startup lifecycle
///         in multiple phases.
///     </para>
///     
///     <list type="number">
///         <item>
///             <description>
///                 Register engine modules.
///             </description>
///         </item>
///     </list>
/// </remarks>

```

Das Ziel ist es, die XML-Dokumentation visuell konsistent mit der umgebenden Codebasis zu halten und die Wartbarkeit während Code-Reviews zu erleichtern.

### 🧵 Thread Marking Rule (VERPFLICHTEND UNTER CLASS SUMMARIES)

Ein Thread-Marker ist ERFORDERLICH direkt unterhalb jeder XML-`<summary>`
für öffentliche Klassen und interne Engine-APIs, die nicht trivial sind.

Dieser Marker definiert den Ausführungs- oder Verarbeitungskontext der Klasse
innerhalb der Engine (z. B. Update-Loop, Rendering, IO, Simulation).

#### REGELN:

- Muss unmittelbar NACH dem XML-Summary-Block platziert werden
- Darf bei engine-relevanten oder nicht-trivialen Klassen NICHT weggelassen werden
- Muss den primären Ausführungs-Thread/-Kontext beschreiben
- Darf NICHT dekorativ oder optional sein
- Muss einen konsistenten Namensstil im gesamten Codebase verwenden

#### FORMAT:

```csharp
<summary>
    ⚙️ Handles core simulation update logic.

    🧵 Thread: Simulation / Main Update Loop
</summary>

```

! Die Emoji-Slider oben ziehen !

#### ERLAUBTE THREAD-WERTE:

- Main Thread
- Render Thread
- Simulation Thread
- IO Thread
- Worker Thread
- Unknown / Unspecified (nur, wenn wirklich unvermeidbar)

#### STRIKTE REGELN:

- KEINE mehreren Threads zuweisen, außer wenn explizit als Pipeline konzipiert
- Den Thread-Marker NICHT weglassen, wenn der Kontext bekannt ist
- KEINEN dekorativen oder themenfremden Text verwenden
- Klarheit immer der Kürze vorziehen

### Inherited Documentation

`inheritdoc` verwenden, wenn die Dokumentation identisch mit dem implementierten Interface oder Basis-Member ist.

```csharp
<inheritdoc />

```

Unnötige Duplizierung von Summaries vermeiden.
