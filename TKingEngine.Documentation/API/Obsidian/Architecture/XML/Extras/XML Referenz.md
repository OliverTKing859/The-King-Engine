---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[XML Architektur]]"
  - "[[XML Formatierung]]"
  - "[[XML KI Regeln]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Threading]]"
tags:
  - XML
  - Reference
---

# 📔 XML Referenz

Die folgenden **Muster** definieren den **empfohlenen Standardaufbau** der **XML-Dokumentation** innerhalb der **TKingEngine**.

Sie zeigen, welche **XML-Tags** bei den jeweiligen Programmelementen typischerweise verwendet werden und

in welcher Reihenfolge sie erscheinen sollten.

Nicht jedes **XML-Tag** ist für jedes Programmelement erforderlich.

Tags dürfen entfallen, sofern sie keinen zusätzlichen Informationsgewinn bieten.

Die dargestellten **Muster** dienen als Grundlage für eine konsistente Dokumentation im gesamten **Projekt**.

---

## 📜 Allgemeine Regeln

* Jedes öffentliche Programmelement **MUSS** dokumentiert werden.
    
* Engine-interne Kernsysteme **SOLLTEN** ebenfalls dokumentiert werden.
    
* Die Größe einer XML-Dokumentation **SOLLTE** der Verantwortung des Programmelements entsprechen.
    
* XML-Tags **SOLLTEN** nur verwendet werden, wenn sie einen tatsächlichen Mehrwert bieten.
    
* XML-Kommentare **MÜSSEN** in **US-English** geschrieben werden.
    
* Thread-Eigenschaften **SOLLTEN** nur dokumentiert werden, wenn das Programmelement selbst eine Thread-Anforderung besitzt oder dessen korrekte Verwendung von einer bestimmten Thread-Ausführung abhängt.
    
    * Eine indirekte Nutzung innerhalb eines bestimmten Threads begründet keine Thread-Affinität.
        
* Die Bedeutung verwendeter Emojis richtet sich nach [[Engine Emoji Vokabular|Emoji Vokabular]].
    

---

## 🎯 Ziel

Die folgenden **Muster** stellen keine verpflichtenden Vorlagen dar.

Sie zeigen den empfohlenen Aufbau für die verschiedenen Programmelemente der Engine und helfen dabei,

eine einheitliche Dokumentationsstruktur einzuhalten.

---

## 📄 Properties

**Properties** stellen öffentlich zugängliche Werte eines Programmelements dar.

Sie ermöglichen den kontrollierten **Zugriff** auf **interne Daten** und

können neben reinen Speicherwerten auch berechnete oder validierte **Zustände** darstellen.

Eine `Property` dokumentiert daher nicht nur den gespeicherten Wert,

sondern vor allem die **Bedeutung dieses Wertes** innerhalb des Systems.

Typische Einsatzbereiche:

* Zustände
    
* Konfigurationen
    
* Bezeichner
    
* Datenzugriff
    
* berechnete Werte
    
* öffentliche API-Werte
    

### 📜 Regeln

* Jede öffentliche Property **MUSS** eine XML-Dokumentation besitzen.
    
* Die `<summary>` **MUSS** die Bedeutung des Wertes beschreiben.
    
* Eine Property **DARF NICHT** ausschließlich den Namen der Property wiederholen.
    
* Wertebereiche oder Einheiten **MÜSSEN** dokumentiert werden, wenn sie für die korrekte Verwendung relevant sind.
    
* Berechnete Properties **SOLLTEN** erklären, wie der Wert interpretiert wird.
    
* Schreibgeschützte Properties **SOLLTEN** dokumentieren, warum der Wert nicht verändert werden darf.
    
* Zustandsändernde Properties **SOLLTEN** mögliche Auswirkungen beschreiben.
    
* Die XML-Dokumentation **SOLLTE** keine interne Speicherung erklären, sofern diese nicht öffentlich relevant ist.
    

---

### 📄 Einfache Properties

Einfache Properties besitzen **eine eindeutige Bedeutung** und

benötigen meistens nur eine kurze Definition.

Typische Beispiele:

* Namen
    
* IDs
    
* einfache Zustände
    
* Konfigurationswerte
    

#### 🧩 Beispiel

```csharp
/// <summary>📄 Name of this engine module.</summary>
public string Name { get; }
```

---
### 🔼 Status- und Zustands-Properties

**Properties**, die den **aktuellen Zustand** eines Systems beschreiben,

sollten den **Zustand** und dessen Bedeutung erklären.

Typische Beispiele:

* Aktivierungsstatus
    
* Validierungsstatus
    
* Lifecycle-Zustände
    

#### 🧩 Beispiel

```csharp
/// <summary>🚩 Indicates whether the module has completed validation.</summary>
public bool IsValid { get; private set; }
```

---

### 📦 Daten- und Konfigurations-Properties

**Properties**, die Konfigurationswerte oder Daten bereitstellen,

sollten zusätzliche Informationen dokumentieren,

wenn der Wert ohne Kontext missverständlich wäre.

Dabei können verwendet werden:

* `<remarks>`
    
* `<value>`
    
* `<para>`
    
* `<example>`
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     📦 Gets the maximum number of active chunks.
/// </summary>
/// <remarks>
///     <para>
///         📄 The value controls how many chunks can be
///         processed simultaneously by the world system.
///     </para>
///
///     <para>
///         ⚠️ Higher values increase memory usage.
///     </para>
/// </remarks>
public int MaxActiveChunks { get; }
```

---

### 🎚️ Bool-Properties

**Bool-Properties** besitzen häufig eine besondere Bedeutung,

da ihr Name alleine nicht immer alle Auswirkungen beschreibt.

Sie sollten eindeutig erklären, was `true` und `false` bedeuten.

### 📜 Regeln

* Bool-Properties **MÜSSEN** eindeutig beschreiben, welcher Zustand durch `true` repräsentiert wird.
    
* Doppeldeutige Namen **SOLLTEN** vermieden werden.
    
* Negative Zustände **SOLLTEN** klar beschrieben werden.
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     🔼 Indicates whether the renderer is currently enabled.
/// </summary>
/// <remarks>
///     <para>
///         When enabled, the renderer participates
///         in the rendering pipeline.
///     </para>
/// </remarks>
public bool IsEnabled { get; set; }
```

---

### 🎯 Berechnete Properties

**Berechnete Properties** besitzen keinen direkten Speicherwert und

liefern ein Ergebnis aus internen Daten.

Diese **Properties** sollten dokumentieren, was der Wert repräsentiert.

#### 🧩 Beispiel

```csharp
/// <summary>
///     ⌛ Gets the elapsed engine time in seconds.
/// </summary>
/// <remarks>
///     📄 The value represents the accumulated runtime
///     since engine startup.
/// </remarks>
public double TotalTime { get; }
```

### 🎯 Begründung

**Properties** sind häufig der direkte Zugriffspunkt auf Zustände und

Daten innerhalb einer **Engine**.

Eine klare Dokumentation **verhindert Fehlinterpretationen** darüber,

was ein Wert bedeutet oder welche Auswirkungen Änderungen besitzen.

Da **Properties** Teil der **öffentlichen API** sein können,

ist ihre Bedeutung wichtiger als ihre interne Speicherung.

Die **XML-Dokumentation** beschreibt deshalb

die **Rolle des Wertes** innerhalb des **Systems** und

nicht die technische Umsetzung dahinter.

---

## 🧱 Klassen

**Klassen** bilden den zentralen Bestandteil der meisten Engine-Systeme und

besitzen häufig die umfangreichste **XML-Dokumentation**.

Neben einer kurzen Zusammenfassung können Klassen ihre **Verantwortung**,

Beziehungen zu anderen **Klassen**, **Thread-Einschränkungen** sowie wichtige **Architekturhinweise** dokumentieren.

### 📜 Regeln

* Jede öffentliche Klasse **MUSS** mindestens eine `<summary>` besitzen.
    
* Größere Klassen **SOLLTEN** ihre ausführliche Beschreibung innerhalb von `<remarks>` dokumentieren.
    
* Mehrere Themenbereiche **SOLLTEN** mit `<para>` getrennt werden.
    
* Verwandte Klassen **SOLLTEN** mit `<see>` oder `<seealso>` referenziert werden.
    
* Thread-Einschränkungen **MÜSSEN** innerhalb von `<remarks>` dokumentiert werden.
    
* Beispiele **SOLLTEN** mit `<example>` dokumentiert werden, wenn die Verwendung nicht unmittelbar ersichtlich ist.
    

### 🧩 Beispiel

```csharp
/// <summary>
///     🧱 Represents the central module orchestrator of the engine.
/// </summary>
/// <remarks>
///     <para>
///         📄 Coordinates the complete lifecycle of all registered engine
///         modules and manages their initialization order.
///     </para>
///
///     <para>
///         🧱 Related components:
///         <see cref="EngineModule"/>, 
///         <see cref="ModuleRegistry"/>
///     </para>
///
///     <para>
///         ⛔ This class may only be accessed from the engine's main thread.
///     </para>
///
///     <example>
///         <code>
///             var orchestrator = new EngineOrchestrator();
///             orchestrator.Initialize();
///         </code>
///     </example>
/// </remarks>
public sealed class EngineOrchestrator
{
}
```

### 🎯 Begründung

**Klassen** stellen häufig den Einstiegspunkt eines Systems dar.

Eine ausführliche **XML-Dokumentation** erleichtert Entwicklern sowie KI-Systemen das Verständnis der Verantwortung einer Klasse und

ihrer Beziehungen innerhalb der Engine.

---

## 🤝 Interfaces / 🏛️ Abstrakte Klassen / 🌍 Union

**Interfaces**, **abstrakte Klassen** und **Unions** definieren die Struktur und Verträge innerhalb der **TKingEngine**.

Sie besitzen keine oder nur eingeschränkte konkrete Implementierungen und dienen hauptsächlich dazu,

Systeme voneinander zu entkoppeln.

Während **Interfaces** eine reine Schnittstelle zwischen Komponenten darstellen,

können **abstrakte Klassen** gemeinsame Grundlogik bereitstellen.

**Unions** ermöglichen es, mehrere mögliche Zustände oder

Typen sicher innerhalb eines gemeinsamen Konzeptes abzubilden.

### 📜 Allgemeine Regeln

* Interfaces **MÜSSEN** ihre Verantwortung als Vertrag beschreiben.
    
* Interfaces **DÜRFEN NICHT** Implementierungsdetails einzelner Klassen dokumentieren.
    
* Abstrakte Klassen **MÜSSEN** erklären, welche gemeinsame Funktionalität sie bereitstellen.
    
* Implementierungsspezifische Details **MÜSSEN** in der konkreten Klasse dokumentiert werden.
    
* Konkrete Implementierungen **SOLLTEN** mit `<seealso>` verknüpft werden.
    
* Mehrere verwandte Interfaces **SOLLTEN** mit `<list>` dargestellt werden.
    
* Öffentliche Abstraktionen **SOLLTEN** Beispiele besitzen, wenn die korrekte Verwendung nicht offensichtlich ist.
    
* Thread-Einschränkungen **MÜSSEN** dokumentiert werden, sofern die Abstraktion eine Einschränkung besitzt.
    

---

### 🤝 Interfaces

**Interfaces** definieren einen Vertrag zwischen verschiedenen Teilen der **Engine**.

Sie beschreiben ausschließlich:

* Welche Funktionalität bereitgestellt wird.
    
* Welche Erwartungen eine Implementierung erfüllen muss.
    
* Welche Beziehung zwischen Komponenten besteht.
    

Ein **Interface** beschreibt **nicht**, wie eine **Funktion** intern umgesetzt wird.

#### 📜 Regeln

* Ein Interface **MUSS** eine `<summary>` besitzen.
    
* Ein Interface **MUSS** seine allgemeine Verantwortung beschreiben.
    
* Implementierungsdetails **DÜRFEN NICHT** innerhalb des Interfaces dokumentiert werden.
    
* Implementierende Klassen **SOLLTEN** über `<seealso>` verknüpft werden, falls diese für Entwickler relevant sind.
    
* Bei mehreren geerbten Interfaces **SOLLTE** `<list>` verwendet werden.
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     🤝 Defines the contract for an engine module.
/// </summary>
/// <remarks>
///     <para>
///         📄 Modules implement this interface to participate
///         in the official engine lifecycle.
///     </para>
///
///     <para>
///         📋 Implementations must provide all required lifecycle
///         phases:
///
///         <list type="bullet">
///             <item>
///                 <description>Create</description>
///             </item>
///             <item>
///                 <description>Activate</description>
///             </item>
///             <item>
///                 <description>Dispose</description>
///             </item>
///         </list>
///     </para>
///
///     <para>
///         🧱 Related implementations:
///         <see cref="RenderModule"/>, 
///         <see cref="WindowModule"/>
///     </para>
/// </remarks>
public interface IEngineModule
{
}
```

#### 🎯 Begründung

**Interfaces** sind zentrale Architekturpunkte einer **Engine**.

Eine gute Dokumentation erklärt daher nicht die technische Umsetzung,

sondern die Erwartung an **jede mögliche Implementierung**.

Dadurch können Entwickler und KI-Systeme erkennen,

welche Rolle ein **Interface** innerhalb der **Architektur** besitzt.

---

### 🏛️ Abstrakte Klassen

**Abstrakte Klassen** dienen als **gemeinsames Grundgerüst** für mehrere **Implementierungen**.

Im **Gegensatz** zu **Interfaces** können sie bereits gemeinsame **Zustände oder Logik** besitzen.

#### 📜 Regeln

* Eine abstrakte Klasse **MUSS** erklären, welche gemeinsame Verantwortung sie besitzt.
    
* Gemeinsame Logik **SOLLTE** dokumentiert werden.
    
* Ableitende Klassen **SOLLTEN** mit `<seealso>` referenziert werden.
    
* Abstrakte Methoden **MÜSSEN** ihre erwartete Aufgabe beschreiben.
    
* Eine abstrakte Klasse **MUSS** keine Thread-Information besitzen, wenn sie keine eigene Laufzeitlogik besitzt.
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     🏛️ Provides the common foundation for engine modules.
/// </summary>
/// <remarks>
///     <para>
///         📄 This base class contains shared functionality
///         required by multiple module implementations.
///     </para>
///
///     <para>
///         🧱 Derived classes:
///         <see cref="RenderModule"/>, 
///         <see cref="AudioModule"/>
///     </para>
/// </remarks>
public abstract class EngineModuleBase
{
}
```

#### 🎯 Begründung

**Abstrakte Klassen** verbinden **Architektur** und Implementierung.

Die **Dokumentation** muss deshalb deutlich machen,

welche **Verantwortung** die **Basisklasse** übernimmt und

welche **Aufgaben** weiterhin durch konkrete **Klassen** umgesetzt werden.

---

### 🌍 Union (C#15 Preview)

**Unions** repräsentieren **mehrere alternative Zustände** oder

**Typvarianten** innerhalb eines gemeinsamen **Konzeptes**.

Sie werden verwendet, wenn ein **Wert** unterschiedliche gültige **Zustände** oder

**Typen** besitzen kann.

#### 📜 Regeln

* Eine Union **MUSS** alle möglichen Varianten dokumentieren.
    
* Jede Variante **SOLLTE** kurz erklärt werden.
    
* Verwendungszwecke **SOLLTEN** mit `<example>` gezeigt werden, wenn mehrere Zustände möglich sind.
    
* Die Beziehung zwischen Union und enthaltenen Typen **SOLLTE** mit `<see>` dokumentiert werden.
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     🌍 Represents a value that can contain different resource states.
/// </summary>
/// <remarks>
///     <para>
///         📄 The union allows systems to handle multiple resource
///         representations through a single abstraction.
///     </para>
///
///     <para>
///         📋 Supported states:
///
///         <list type="bullet">
///             <item>
///                 <description><see cref="TextureHandle"/></description>
///             </item>
///
///             <item>
///                 <description><see cref="BufferHandle"/></description>
///             </item>
///         </list>
///     </para>
/// </remarks>
public readonly struct ResourceHandle
{
}
```

#### 🎯 Begründung

**Abstraktionen** bilden die Verbindung zwischen verschiedenen **Engine-Systemen**.

Eine klare **Dokumentation** verhindert,

dass **Implementierungen** falsch interpretiert werden und hilft dabei,

die **Architekturgrenzen der Engine** einzuhalten.

---

## 📋 Structs

**Structs** repräsentieren **kompakte Werttypen** innerhalb der **TKingEngine**.

Sie werden hauptsächlich für Datenstrukturen verwendet,

die einen eigenen **Wert** darstellen und ohne eigene **komplexe Lebenszyklusverwaltung** existieren können.

Typische **Einsatzbereiche** sind:

* mathematische Strukturen
    
* Handles und IDs
    
* Koordinaten
    
* Konfigurationswerte
    
* kleine Zustandscontainer
    

Im Gegensatz zu **Klassen** werden **Structs** als

**Werttypen** behandelt und besitzen **standardmäßig Wertsemantik**.

### 📜 Regeln

* Jede öffentliche Struct **MUSS** eine XML-Dokumentation besitzen.
    
* Eine Struct **MUSS** ihre Bedeutung und ihren Zweck beschreiben.
    
* Die Dokumentation **MUSS** erklären, welchen Wert oder Zustand die Struct repräsentiert.
    
* Implementierungsdetails der internen Speicherung **DÜRFEN NICHT** dokumentiert werden, sofern sie keine öffentliche Bedeutung besitzen.
    
* Felder und Properties einer Struct **SOLLTEN** dokumentiert werden, wenn ihre Bedeutung nicht eindeutig aus dem Namen hervorgeht.
    
* Mathematische oder technische Einschränkungen **MÜSSEN** dokumentiert werden.
    
* Eine Struct **SOLLTE** keine Thread-Information besitzen, sofern sie keine eigene Synchronisationslogik besitzt.
    

---

### 📋 Werttypen mit einfacher Bedeutung

Kleine **Structs**, deren Zweck direkt aus ihrem **Namen** hervorgeht,

benötigen meistens nur eine kurze **Definition**.

Typische Beispiele:

* IDs
    
* Handles
    
* einfache Datenwerte
    
* kleine Flags
    

#### 🧩 Beispiel

```csharp
/// <summary>📋 Represents a unique identifier for an engine module.</summary>
public readonly struct ModuleId
{
}
```

---

### 📋 Komplexe Datenstrukturen

**Structs** mit mehreren **Eigenschaften** oder

besonderer Bedeutung **SOLLTEN** eine ausführlichere Beschreibung verwenden.

Dabei können folgende XML-Tags sinnvoll sein:

* `<remarks>` für zusätzliche Informationen
    
* `<para>` zur Trennung verschiedener Themen
    
* `<list>` für mehrere Bestandteile
    
* `<see>` für verwandte Typen
    
* `<example>` für typische Verwendung
    

#### 🧩 Beispiel

```csharp
/// <summary>
///     📋 Represents a three-dimensional position inside the engine world.
/// </summary>
/// <remarks>
///     <para>
///         📄 The position uses floating-point coordinates
///         to represent values inside the world space.
///     </para>
///
///     <para>
///         📋 Components:
///
///         <list type="bullet">
///             <item>
///                 <description>X axis position.</description>
///             </item>
///
///             <item>
///                 <description>Y axis position.</description>
///             </item>
///
///             <item>
///                 <description>Z axis position.</description>
///             </item>
///         </list>
///     </para>
///
///     <example>
///         <code>
///             var position = new WorldPosition(10, 5, 20);
///         </code>
///     </example>
/// </remarks>
public readonly struct WorldPosition
{
}
```

---

### 📋 Mathematische Structs

**Mathematische Strukturen** besitzen häufig **spezielle Regeln** bezüglich **Einheiten**,

**Wertebereichen** oder **Berechnungen**.

Diese Informationen **SOLLTEN** dokumentiert werden,

wenn sie für die korrekte **Verwendung** relevant sind.

#### 🧩 Beispiel

```csharp
/// <summary>
///     📋 Represents a two-dimensional vector.
/// </summary>
/// <remarks>
///     <para>
///         📄 The vector stores a direction and magnitude
///         using X and Y components.
///     </para>
///
///     <para>
///         ⚠️ Values are interpreted as engine units
///         and are not automatically converted between systems.
///     </para>
///
///     <see cref="Vector3"/>
/// </remarks>
public readonly struct Vector2
{
}
```

### 🎯 Begründung

**Structs** sind häufig kleine Bausteine,

die von vielen Systemen verwendet werden.

Eine klare **Dokumentation** verhindert Missverständnisse darüber,

welche **Bedeutung ein Wert** besitzt und welche Annahmen bei seiner Verwendung gelten.

Da **Structs** meistens keine **komplexe Logik** besitzen,

sollte ihre Dokumentation kompakt bleiben und sich auf ihre **Bedeutung** konzentrieren.

Eine **übermäßige Beschreibung** der internen **Implementierung**

würde die **Dokumentation** unnötig vergrößern und keinen **zusätzlichen Nutzen** bieten.

---

## 🐣 Konstruktoren

**Konstruktoren** definieren die Erstellung und Initialisierung einer **Instanz**.

Sie beschreiben, welche **Voraussetzungen** für ein **gültiges Objekt** erfüllt sein müssen und

welche **Abhängigkeiten** oder **Anfangszustände** benötigt werden.

Ein **Konstruktor** dokumentiert daher hauptsächlich:

* benötigte Abhängigkeiten
    
* erforderliche Parameter
    
* Initialisierungsregeln
    
* mögliche Fehlerzustände
    

### 📜 Regeln

* Jeder öffentliche Konstruktor **MUSS** eine XML-Dokumentation besitzen.
    
* Die `<summary>` **MUSS** die Aufgabe der Initialisierung beschreiben.
    
* Konstruktor Parameter **MÜSSEN** mit `<param>` dokumentiert werden, wenn ihre Bedeutung nicht eindeutig aus dem Namen hervorgeht.
    
* Konstruktoren innerhalb generischer Typen MÜSSEN relevante Typparameter mit `<typeparam>` dokumentieren.
    
* Ungültige Parameterzustände **SOLLTEN** mit `<exception>` dokumentiert werden.
    
* Der Konstruktor **DARF NICHT** die komplette interne Initialisierungsreihenfolge erklären.
    
* Abhängigkeiten zu anderen Systemen **SOLLTEN** mit `<see>` referenziert werden, wenn dies die Architektur verständlicher macht.
    

### 🧩 Beispiel

```csharp
/// <summary>
///     🐣 Creates a new rendering backend instance.
/// </summary>
/// <remarks>
///     <para>
///         📄 The constructor initializes the backend
///         with the required graphics dependencies.
///     </para>
///
///     <para>
///         🧱 The backend remains inactive until it is
///         activated by the engine lifecycle.
///     </para>
/// </remarks>
/// <param name="device">
///     📒 Graphics device context used for resource creation.
/// </param>
/// <param name="logger">
///     🖨️ Logger used for diagnostic output.
/// </param>
/// <exception cref="ArgumentNullException">
///     💥 Thrown when a required dependency is null.
/// </exception>
public RenderBackend(
    DeviceContext device,
    ILogger logger)
{
}
```

### 🎯 Begründung

**Konstruktoren** sind der Einstiegspunkt einer Instanz.

Eine klare **Dokumentation** verhindert,

dass **Entwickler Objekte** in einem ungültigen **Zustand** erzeugen oder

notwendige **Abhängigkeiten** falsch verwenden.

Die **Dokumentation** beschreibt deshalb die Anforderungen an die Erstellung,

nicht die technische Umsetzung.

---

## ⚙️ Methoden

**Methoden** repräsentieren **Aktionen** oder **Berechnungen** innerhalb eines **Programmelements**.

Ihre **XML-Dokumentation** beschreibt:

* welche Aufgabe die **Methode** erfüllt
    
* welche Eingaben benötigt werden
    
* welches Ergebnis entsteht
    
* welche besonderen Bedingungen gelten
    

Die **Dokumentation** einer **Methode** sollte den **Zweck der Operation** erklären und

nicht den **internen Algorithmus** wiederholen.

### 📜 Regeln

* Jede öffentliche Methode **MUSS** eine XML-Dokumentation besitzen.
    
* Die `<summary>` **MUSS** die ausgeführte Aufgabe kurz beschreiben.
    
* Komplexe Methoden **SOLLTEN** eine ausführliche Beschreibung mit `<remarks>` besitzen.
    
* Parameter **MÜSSEN** mit `<param>` dokumentiert werden, wenn ihre Bedeutung nicht eindeutig ist.
    
* Rückgabewerte **MÜSSEN** mit `<returns>` dokumentiert werden, wenn die Methode einen Wert zurückgibt.
    
* Ausnahmen **SOLLTEN** mit `<exception>` dokumentiert werden.
    
* Referenzen zu anderen Systemen **SOLLTEN** mit `<see>` oder `<seealso>` angegeben werden.
    
* Beispiele **SOLLTEN** mit `<example>` dokumentiert werden, wenn die korrekte Nutzung nicht offensichtlich ist.
    
* Methodenbeschreibungen **DÜRFEN NICHT** ausschließlich den Methodennamen wiederholen.
    
* Methoden **SOLLTEN** Seiteneffekte dokumentieren, wenn sie Zustände verändern.
    

### 🧩 Einfache Methode

**Kurze Methoden** benötigen häufig nur eine Summary.

```csharp
/// <summary>
///     🔄 Updates the current engine state.
/// </summary>
public void Update()
{
}
```

---

### 🧩 Komplexe Methode

**Methoden** mit **mehreren Parametern**, **Rückgabewerten** oder

**Seiteneffekten** **SOLLTEN** ausführlicher dokumentiert werden.

```csharp
/// <summary>
///     🔍 Resolves an engine service by its registered type.
/// </summary>
/// <remarks>
///     <para>
///         📄 Searches the service registry and returns
///         the matching implementation.
///     </para>
///
///     <para>
///         ⚠️ The service must be registered before
///         this method can resolve it.
///     </para>
///
///     <example>
///         <code>
///             var renderer = resolver.Resolve&lt;IRenderer&gt;();
///         </code>
///     </example>
/// </remarks>
/// <typeparam name="T">
///     The requested service type.
/// </typeparam>
/// <returns>
///     🧭 The registered service implementation.
/// </returns>
/// <exception cref="InvalidOperationException">
///     💥 Thrown when no matching service exists.
/// </exception>
public T Resolve<T>()
{
}
```

### 🎯 Begründung

**Methoden** bilden die aktiven Vorgänge eines Systems.

Eine gute **XML-Dokumentation** macht klar,

welche **Verantwortung eine Methode** besitzt und welche **Erwartungen** an ihre **Verwendung** bestehen.

Besonders bei **Engine-Systemen** mit vielen **Modulen**, **Abhängigkeiten** und

**Datenflüssen** hilft diese **Dokumentation** dabei, **Fehlverwendung** zu vermeiden.

Die **XML-Dokumentation** beschreibt deshalb die **öffentliche Bedeutung**

einer **Methode** und nicht ihren internen Ablauf.

---
