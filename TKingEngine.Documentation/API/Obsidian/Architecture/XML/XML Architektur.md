---
Datum: 22.07.2026
Aktualisiert: 26.07.2026
Siehe auch:
  - "[[XML Emoji Vokabular]]"
  - "[[XML Muster]]"
  - "[[XML Threading]]"
tags:
  - Architecture
  - XML
---

# 📖 XML Architektur

Die **XML-Dokumentation** ist ein zentraler Bestandteil der Dokumentation innerhalb der **TKingEngine**.
Gemeinsam mit der **Markdown-Dokumentation** bildet sie die Wissensgrundlage der Engine und
unterstützt sowohl Entwickler als auch KI-Systeme beim Verständnis des Quellcodes.

Beide Dokumentationsarten verfolgen dabei unterschiedliche Aufgaben und ergänzen sich gegenseitig:

- Die `.md`-[[Markdown Architektur|Dokumentation]] beantwortet die Frage:
  > **„Warum existiert dieses System und wie funktioniert es?“**

- Die `XML-Summary` Dokumentation beantwortet die Frage:
  > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**

Während die **Markdown-Dokumentation** die Architektur und das Zusammenspiel ganzer Systeme beschreibt,
dokumentiert die XML-Summary die Bedeutung einzelner `Klassen`, `Methoden`, `Eigenschaften` und
weiterer Programmelemente direkt im Quellcode.

Dadurch bleibt die wichtigste Dokumentation immer unmittelbar dort verfügbar, wo sie benötigt wird.

## 🎯 Ziel

Die **XML-Dokumentation** verfolgt mehrere Ziele:

- Sie **beschreibt** die Verantwortung eines Programmelements.
- Sie **erleichtert** Entwicklern das Verständnis des Quellcodes.
- Sie **unterstützt** LLMs beim korrekten Interpretieren der Engine-Architektur.
- Sie **verbessert** die Lesbarkeit der öffentlichen API.
- Sie **reduziert** Missverständnisse über die Aufgabe einzelner Klassen und Methoden.

XML-Summaries beschreiben **nicht**, wie ein Algorithmus implementiert wurde.
Stattdessen dokumentieren sie **die Identität, Verantwortung und den vorgesehenen Verwendungszweck** eines Programmelements.

---

## 📑 Summary-Struktur

Grundsätzlich **SOLLTE** jedes Programmelement dokumentiert werden, dessen Aufgabe nicht unmittelbar aus seinem Namen hervorgeht.

Hierzu gehören insbesondere:

- `Classes`
- `Structs`
- `Interfaces`
- `Fields`
- `Properties`
- `Constructors`
- `Methods`
- `Events`

Je größer die Verantwortung eines Programmelements ist, desto ausführlicher **SOLLTE** auch seine XML-Dokumentation ausfallen.

Kleine Felder oder einfache Properties benötigen häufig lediglich eine kurze Definition.
Größere Klassen oder öffentliche APIs dagegen profitieren von einer ausführlichen Dokumentation mit zusätzlichen XML-Tags.

### 📜 Regeln

- Jedes öffentliche Programmelement **MUSS** eine XML-Dokumentation besitzen.
- Engine-interne Kernsysteme **SOLLTEN** unabhängig von ihrer Sichtbarkeit dokumentiert werden.
- Private Felder und Methoden **SOLLTEN** dokumentiert werden, wenn ihre Aufgabe nicht unmittelbar verständlich ist.
- Die XML-Dokumentation **MUSS** in **US-Englisch** geschrieben werden.
- XML-Kommentare **MÜSSEN** die Verantwortung eines Programmelements beschreiben und **DÜRFEN NICHT** dessen komplette Implementierung erklären.
- Die `<summary>` **beschreibt** die Identität und Hauptverantwortung eines Programmelements.
- Zusätzliche Informationen **gehören** in `<remarks>`.

### 🎯 Begründung

Die XML-Dokumentation dient als unmittelbare Beschreibung des Quellcodes.

Da sie direkt im Code vorhanden ist, kann sie von Entwicklern, IDEs, Dokumentationsgeneratoren und KI-Systemen gleichermaßen verwendet werden.

Im Gegensatz zur Markdown-Dokumentation beschreibt sie keine vollständigen Systeme,
sondern ausschließlich das jeweilige Programmelement selbst.

---

## 🗂️ XML Formatierung

Die **XML-Dokumentation** soll nicht nur in der erzeugten Dokumentation gut lesbar sein,
sondern auch direkt im Quellcode.

Aus diesem Grund folgt die **TKingEngine** einer einheitlichen Formatierung,
damit XML-Kommentare unabhängig von ihrer Größe konsistent aufgebaut sind.

Grundsätzlich werden zwei Arten von **XML-Dokumentation** unterschieden:

- [[XML Architektur#📄 Single-Line XMLs|Single-Line]]
- [[XML Architektur#📚 Long-Line XMLs|Long-Line]]

Welche Variante verwendet wird,
hängt von der Verantwortung und
Komplexität des jeweiligen Programmelements ab.

### 📜 Regeln

- XML-Kommentare **MÜSSEN** konsistent formatiert werden.
- Die Lesbarkeit des Quellcodes **HAT VORRANG** vor einer möglichst geringen Zeilenanzahl.
- XML-Kommentare **SOLLTEN** denselben visuellen Stil im gesamten Projekt verwenden.
- Bei längeren Beschreibungen **MUSS** die Einrückung an den umgebenden Code angepasst werden.
- Logisch zusammengehörige Inhalte **SOLLTEN** gemeinsam gruppiert werden.
- XML-Dokumentationen **dürfen** Textformatierungen verwenden, wenn diese die Lesbarkeit verbessern.

### ✨ Textformatierung innerhalb von XML
#### `<b>` Fett

Verwendung:

- wichtige Aktionen
- zentrale Konzepte
- besondere Begriffe

#### `<i>` Kursiv

Verwendung:

- private Felder
- XML-Tag `<list>` die `<description>`, nicht `<term>` und `<param>`
- Variable Definitionen

### 🎯 Begründung

**XML-Dokumentation** wird wesentlich häufiger im Quellcode gelesen als in einer erzeugten **API-Dokumentation**.

Eine konsistente Formatierung erleichtert das schnelle Erfassen von Informationen und
verbessert sowohl die Lesbarkeit für Entwickler als auch die Verarbeitung durch KI-Systeme.

Dadurch bleibt die Dokumentation unabhängig von ihrer Länge übersichtlich und einheitlich.

---

### 📄 Single-Line XMLs

Single-Line XMLs werden für kurze und eindeutig verständliche Programmelemente verwendet.

Sie beschreiben ausschließlich die Aufgabe oder
Bedeutung eines Programmelements und bestehen vollständig aus einer einzigen XML-Zeile.

Dadurch bleibt der Quellcode kompakt, ohne auf Dokumentation verzichten zu müssen.

#### Geeignete Programmelemente

Single-Line XMLs eignen sich insbesondere für:

- einfache `Fields`
- einfache `Properties`
- selbsterklärende `Methods`
- kurze `Constructors`

Sobald eine ausführlichere Erklärung erforderlich wird,
**SOLLTE** stattdessen eine [[XML Architektur#📚 Long-Line XMLs|Long-Line]] verwendet werden.

#### 📜 Regeln

- Eine Single-Line XML **MUSS** vollständig in einer Zeile stehen.
- Eine Single-Line XML SOLLTE mit einem passenden Emoji beginnen, wenn eine eindeutige Kategorie existiert. (Siehe [[XML Emoji Vokabular]])
- Eine Single-Line XML **MUSS** die Aufgabe oder Bedeutung des Programmelements beschreiben.
- Eine Single-Line XML **DARF NICHT** zusätzliche XML-Tags wie `<remarks>` oder `<example>` verwenden.
- Eine Single-Line XML **SOLLTE** nur verwendet werden, wenn keine weitere Erklärung notwendig ist.

#### 🧩 Referenz

```csharp
// ════════════════════════════════════════════════════════════════════════════════
// FIELDS
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>🖨️ <i>Console Logger.</i></summary>
private readonly        ILogger     logger;
/// <summary>📦 <i>Logging Category.</i></summary>
private static readonly LogCategory LogCategory = LogCategory.Core;
/// <summary>🧭 <i>Logging Context.</i></summary>
private static readonly string      LogContext  = "Orchestrator";

/// <summary>🧩 <i>Shared module resolution context.</i></summary>
private readonly IModuleContext  moduleContext;
/// <summary>📚 <i>Registry holding module instances and lifetime ownership.</i></summary>
private readonly IModuleRegistry moduleRegistry;

// ════════════════════════════════════════════════════════════════════════════════
// PROPERTIES
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>🧩 Shared module context for dependency resolution.</summary>
public IModuleContext Context => moduleContext;
```

#### 🎯 Begründung

Viele Programmelemente besitzen lediglich eine eindeutige Verantwortung.

Eine mehrzeilige **XML-Dokumentation** würde in diesen Fällen keinen zusätzlichen Informationsgewinn bieten und
den Quellcode unnötig verlängern.

Single-Line XMLs sorgen daher für eine kompakte und dennoch vollständige Dokumentation.
Entwickler und KI-Systeme erkennen die Bedeutung eines Programmelements unmittelbar,
ohne zwischen mehreren Zeilen wechseln zu müssen.

---
### 📚 Long-Line XMLs

Long-Line XMLs werden verwendet,
wenn ein Programmelement über seine reine Definition hinaus erläutert werden muss.

Im Gegensatz zu einer Single-Line XML beschreiben sie nicht nur **was** ein Programmelement ist,
sondern können zusätzlich dessen Verantwortung, Verhalten, Besonderheiten sowie die Verwendung innerhalb der Engine dokumentieren.

Hierfür stehen die verschiedenen XML-Tags zur Verfügung,
die je nach Anwendungsfall kombiniert werden können.

#### Geeignete Programmelemente

Long-Line XMLs eignen sich insbesondere für:

- Klassen
- Interfaces
- Structs
- öffentliche APIs
- komplexe Konstruktoren
- umfangreiche Methoden
- Programmelemente mit besonderen Einschränkungen oder Nebenwirkungen

#### 📜 Regeln

- Long-Line XMLs **MÜSSEN** innerhalb der XML-Tags konsistent eingerückt werden.
- Längere Beschreibungen **SOLLTEN** auf mehrere Zeilen verteilt werden.
- Logische Themen **SOLLTEN** mit `<para>` voneinander getrennt werden.
- XML-Tags **SOLLTEN** nur verwendet werden, wenn sie einen tatsächlichen Informationsgewinn bieten.
- Die `<summary>` **sollte** bewusst kurz gehalten werden.
- Ausführliche Erklärungen **SOLLTEN** innerhalb von `<remarks>` dokumentiert werden.
- Zusätzliche Informationen **gehören** in geeignete XML-Tags wie `<remarks>`, `<param>` oder `<returns>`.

#### 📑 Empfohlene XML-Tags

Je nach Programmelement können unter anderem folgende XML-Tags verwendet werden:

- `<remarks>`
- `<para>`
- `<param>`
- `<typeparam>`
- `<typeparamref>`
- `<paramref>`
- `<returns>`
- `<value>`
- `<exception>`
- `<example>`
- `<code>`
- `<list>`
- `<see>`
- `<seealso>`
- `<inheritdoc/>`

Nicht jeder XML-Tag ist für jedes Programmelement sinnvoll.
Es sollten ausschließlich diejenigen Tags verwendet werden,
die die Dokumentation tatsächlich verbessern.

#### 📑 `<remarks>` Struktur

Der `<remarks>`-Abschnitt erweitert die `<summary>` und
beschreibt **zusätzliche Informationen** eines **Programmelements**.

Damit **XML-Dokumentationen** innerhalb der **TKingEngine** konsistent bleiben,
sollte die **Reihenfolge** der Informationen eingehalten werden.

**Wenn** es in der Klasse selbst, logische Quellcodes von Methoden als Gruppe ergibt,
werden diese in der Klassen-XML als `<list>` mit `<term>` und `<description>` erwähnt.

##### 🧩 Beispiel:

1. `IInitializable` ->
2. `IPreTickable` ->
3. `ITickable` ->
4. `IPostTickable` ->
5. `IDisposable`

### Empfohlene Reihenfolge

1. 📄 **Allgemeine Beschreibung**  
    Beschreibt Zweck, Bedeutung und Rolle des Programmelements.
2. ⚙️ **Verhalten oder Ablauf**  
    Beschreibt Verantwortlichkeiten und erwartetes Verhalten.
3. 🧩 **Beispiele (optional)**  
    Wird hauptsächlich für öffentliche APIs verwendet, wenn die Nutzung nicht eindeutig ist.
4. ⚠️ **Besondere Einschränkungen (optional)**
    Dieser Abschnitt wird nur verwendet, wenn besondere Voraussetzungen bestehen, beispielsweise:
    
    * **⚠️ Einschränkungen & Warnungen** - **Wichtiger Warnmarker:** Signalisiert Architektur-Ausnahmen, Thread-Grenzen oder kritische Schichten-Restriktionen.
        
    * **♻️ Thread-Sicher (Thread-Safe)** - Signalisiert, dass eine Komponente oder Methode bedenkenlos von mehreren Threads gleichzeitig aufgerufen werden kann.
        
    * **❗Nicht-Thread-Sicher (Not-Thread-Safe)** - Signalisiert, dass eine Komponente oder Methode nicht von mehreren Threads gleichzeitig aufgerufen werden sollte.
        
    * **⛔ Nur Haupt-Thread (Main Thread)** - **Kritischer Marker:** Signalisiert, dass eine Komponente exklusiv auf dem Engine-Main-Thread aufgerufen werden muss.
        
    * **🔒 Intern Synchronisiert** - Kennzeichnet Komponenten, die intern über Locks oder Mutexe selbst für ihre Thread-Sicherheit sorgen.
        
    * Plattformabhängigkeiten
          
    * Besondere Lebenszyklusregeln
          
5. 🧱 **Beziehungen**  
    Verweist auf verwandte Klassen, Interfaces oder Systeme mit `<see>` und `<seealso>`.

Nicht jeder Abschnitt ist erforderlich.
Nur relevante Informationen **SOLLTEN** dokumentiert werden.

#### 🧩 Referenz

```csharp
/// <summary>
///     ⚙️ <b>Central orchestration</b> root of the engine responsible for managing
///     the <b>full module lifecycle</b> from construction through disposal.
/// </summary>
/// <remarks>
///     <para>
///         🧠 The <b>orchestrator</b> guarantees <b>deterministic execution order</b> and provides a <b>single
///         composition</b> entry point for all engine modules during startup and shutdown.
///     </para>
///
///     <para>
///         The <b>complete module lifecycle</b> is executed through distinct sequential phases:
///         <list type="number">
///             <item>
///                 <term><see cref="RunBuildPhase"/></term>
///                 <description>🏗️ <i>Builds structural module components for buildable modules.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunConfigPhase"/></term>
///                 <description>🛠️ <i>Configures internal settings and options across registered modules.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunWirePhase"/></term>
///                 <description>🔌 <i>Wires inter-module dependencies and registers shared services.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunValidatePhase"/></term>
///                 <description>✅ <i>Validates module integrity and checks required system bindings.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunActivatePhase"/></term>
///                 <description>🚀 <i>Activates operational components and prepares loop execution.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunRuntimePhase"/></term>
///                 <description>🔁 <i>Registers runtime execution components into the engine loop.</i></description>
///             </item>
///             <item>
///                 <term><see cref="RunDisposePhase"/></term>
///                 <description>🧹 <i>Disposes modules in reverse registration order during teardown.</i></description>
///             </item>
///         </list>
///     </para>
///
///     <para>
///         🧱 <i>Related classes:</i>
///         <seealso cref="IModuleContext"/>
///         <seealso cref="IModuleRegistry"/>
///         <seealso cref="IModuleServices"/>
///         <seealso cref="IModuleServiceRegistry"/>
///     </para>
/// </remarks>
public sealed class EngineOrchestrator
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     🚀 Initializes a new instance of the <see cref="EngineOrchestrator"/> class
    ///     with all required composition contexts, registries, and logging services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This constructor is used for explicit dependency injection scenarios
    ///         where the composition infrastructure is already initialized.
    ///     </para>
    ///     <para>
    ///         For most use cases, prefer using the static <see cref="Create"/>
    ///         factory method which automatically wires all dependencies.
    ///     </para>
    /// </remarks>
    /// <param name="logger">🧠 <i>Logging instance used for engine orchestration diagnostics.</i></param>
    /// <param name="moduleContext">🧩 <i>Shared context used for inter-module dependency resolution.</i></param>
    /// <param name="moduleRegistry">📚 <i>Registry managing ownership and lifetime of registered modules.</i></param>
    /// <param name="moduleServices">🧷 <i>Service container providing type-based service lookup.</i></param>
    /// <param name="moduleServiceRegistry">🧺 <i>Composition-time gateway for registering module services.</i></param>
    public EngineOrchestrator(
    ILogger                logger,
    IModuleContext         moduleContext,
    IModuleRegistry        moduleRegistry,
    IModuleServices        moduleServices,
    IModuleServiceRegistry moduleServiceRegistry
        )
    {
    
    }
    
    // ════════════════════════════════════════════════════════════════════════════════
    // FACTORY (Methode)
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     📦 Registers a module into the <b>engine execution pipeline</b>
    ///     and adds it to the <b>deterministic execution order</b>.
    /// </summary>
    /// <remarks>
    ///     <b>Modules</b> are executed in the <b>exact order</b> they are registered.
    ///     Registration order is preserved across <b>all lifecycle phases</b>.
    /// </remarks>
    /// <typeparam name="TModule">The module type implementing <see cref="IModule"/>.</typeparam>
    /// <param name="module">🧩 <i>The module instance to register.</i></param>
    public void Register<TModule>(
        TModule module
        )
        where TModule : class, IModule
    {
    
    }
}
```

#### 🎯 Begründung

Komplexe Programmelemente lassen sich häufig nicht durch eine einzelne Zusammenfassung vollständig beschreiben.

Durch die Trennung zwischen `<summary>` und `<remarks>` bleibt die wichtigste Information sofort sichtbar,
während zusätzliche Details bei Bedarf nachgelesen werden können.

Die verschiedenen XML-Tags ermöglichen es außerdem,
Beziehungen zwischen Programmelementen, Einschränkungen,
Beispiele oder Rückgabewerte strukturiert zu dokumentieren.

Dadurch entsteht eine Dokumentation,
die sowohl für Entwickler als auch für KI-Systeme leicht verständlich und langfristig wartbar bleibt.

---

## 📔 XML-Muster

Die folgenden **Muster** definieren den **empfohlenen Standardaufbau** der **XML-Dokumentation** innerhalb der **TKingEngine**.

Sie zeigen, welche **XML-Tags** bei den jeweiligen Programmelementen typischerweise verwendet werden und
in welcher Reihenfolge sie erscheinen sollten.

Nicht jedes **XML-Tag** ist für jedes Programmelement erforderlich.
Tags dürfen entfallen, sofern sie keinen zusätzlichen Informationsgewinn bieten.

Die dargestellten **Muster** dienen als Grundlage für eine konsistente Dokumentation im gesamten **Projekt**.

### 📜 Allgemeine Regeln

- Jedes öffentliche Programmelement **MUSS** dokumentiert werden.
- Engine-interne Kernsysteme **SOLLTEN** ebenfalls dokumentiert werden.
- Die Größe einer XML-Dokumentation **SOLLTE** der Verantwortung des Programmelements entsprechen.
- XML-Tags **SOLLTEN** nur verwendet werden, wenn sie einen tatsächlichen Mehrwert bieten.
- XML-Kommentare **MÜSSEN** in **US-English** geschrieben werden.
- Thread-Eigenschaften **SOLLTEN** nur dokumentiert werden, wenn das Programmelement selbst eine Thread-Anforderung besitzt oder dessen korrekte Verwendung von einer bestimmten Thread-Ausführung abhängt.**  
    - Eine indirekte Nutzung innerhalb eines bestimmten Threads begründet keine Thread-Affinität.
- Die Bedeutung verwendeter Emojis richtet sich nach [[XML Emoji Vokabular]].

### 🎯 Ziel

Die folgenden **Muster** stellen keine verpflichtenden Vorlagen dar.

Sie zeigen den empfohlenen Aufbau für die verschiedenen Programmelemente der Engine und helfen dabei,
eine einheitliche Dokumentationsstruktur einzuhalten.

Die Muster findest du hier: [[XML Muster]].

---
## 😀 Emoji Verwendung

Emojis sind ein Bestandteil der **XML-Dokumentation** innerhalb der **TKingEngine**.

Sie dienen nicht der Dekoration,
sondern besitzen eine feste semantische Bedeutung innerhalb der Dokumentation.

Ein Emoji stellt eine visuelle Kategorie dar und ermöglicht es Entwicklern sowie KI-Systemen,
die Rolle eines Programmelements schneller zu erkennen.

Die vollständige Zuordnung aller Emojis und ihrer Bedeutungen befindet sich in: [[XML Emoji Vokabular]].

---

### 📜 Regeln

- Emojis **MÜSSEN** ausschließlich zur semantischen Kennzeichnung verwendet werden.
- Emojis **DÜRFEN NICHT** als reine Dekoration eingesetzt werden.
- Ein Emoji **MUSS** die Bedeutung des dokumentierten Programmelements widerspiegeln.
- Eine Summary oder einzelne Beschreibung **SOLLTE** mit höchstens einem semantischen Emoji beginnen.
- Mehrere Emojis in einer einzelnen Summary **SOLLTEN vermieden werden**, sofern keine getrennten Bedeutungen dargestellt werden.
- Die Auswahl eines Emojis **MUSS** anhand der [[XML Emoji Vokabular]] erfolgen.
- Neue Emojis **MÜSSEN** zuerst in der Emoji-Definition dokumentiert werden, bevor sie innerhalb der Engine verwendet werden.

---

### 🧩 Referenz

#### Gute Verwendung

```csharp
/// <summary>
///     ⚙️ Central orchestration root responsible the central engine update system.
/// </summary>
private EngineLoop loop;
```

Das Emoji beschreibt hier die Verantwortung des Programmelements:

`⚙️` → System-Logik / Engine-Herz

---

#### Schlechte Verwendung

```csharp
/// <summary>
///     🚀 The engine loop.
/// </summary>
private EngineLoop loop;
```

Obwohl der Begriff "Engine" mit Leistung verbunden werden kann,
beschreibt die Klasse keine Performance-Funktion.

Das Emoji vermittelt dadurch eine falsche Bedeutung.

---

### 🎯 Begründung

Emojis dienen innerhalb der **TKingEngine** als zusätzliche visuelle **Metadaten**.

Ein Entwickler oder KI-System kann dadurch schneller erkennen,
welchem Bereich ein Programmelement zugeordnet ist.

Da die Bedeutung jedes Emojis fest definiert ist,
entsteht eine einheitliche Sprache innerhalb der gesamten Codebasis.

Die Emojis ersetzen jedoch niemals technische Begriffe oder
eine vollständige Dokumentation.

Sie unterstützen ausschließlich die schnelle Orientierung.

### 📋 Emoji Kategorien

Siehe hier: [[XML Emoji Vokabular]].

---
