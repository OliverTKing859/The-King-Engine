---
Datum: 18.08.2026
tags:
  - Logger
  - Exception
  - Architecture
  - Code
---

# 🧱 Logger & Exception Architektur

Die **TKingEngine** verwendet Logging und Exceptions für unterschiedliche Aufgaben.

Logging dient der **Beobachtung und Diagnose** des Laufzeitverhaltens.  
Exceptions dienen der **Signalisierung außergewöhnlicher Zustände**, bei denen eine Operation ihren vorgesehenen Ablauf nicht erfüllen kann.

Beide Mechanismen dürfen deshalb nicht miteinander gleichgesetzt werden.

Ein Fehler muss nicht automatisch geloggt werden und eine Exception muss nicht automatisch an der Stelle gefangen werden, an der sie entsteht.

Die grundlegende Architektur folgt dem Prinzip:

> **Exceptions beschreiben einen Fehlerzustand. Logging beschreibt dessen Bedeutung und Sichtbarkeit.**

---

## 🧭 Grundprinzip

Jede Stelle, an der Logging oder Exceptions eingesetzt werden könnten, sollte anhand weniger Fragen bewertet werden.

### 📜 Entscheidungsfragen

1. **Ist dies ein normaler Bestandteil des Programmlaufs?**
    
    * Kein Logging erforderlich.
        
2. **Ist die Information für die Entwicklung oder Diagnose interessant?**
    
    * `Debug`
        
3. **Ist eine extrem detaillierte Information für eine gezielte Fehleranalyse erforderlich?**
    
    * `Trace`
        
4. **Ist etwas ungewöhnlich, aber das System kann sinnvoll weiterarbeiten?**
    
    * `Warn`
        
5. **Ist eine konkrete Operation fehlgeschlagen, während das übergeordnete System weiterarbeiten kann?**
    
    * `Error`
        
6. **Kann die aktuelle Methode oder Klasse sinnvoll auf den Fehler reagieren oder einen Fallback verwenden?**
    
    * `try/catch` kann sinnvoll sein.
        
7. **Kann die aktuelle Ebene nichts Sinnvolles mit der Exception anfangen?**
    
    * Exception weiterreichen.
        
8. **Ist der Fehler für das betreffende Subsystem oder die Engine fundamental?**
    
    * `Fatal` an der geeigneten System- oder Lifecycle-Grenze.
        

---

## 📝 LOG LEVELS

Logging-Level beschreiben die **Bedeutung einer Information für die Diagnose und Beobachtung** der Engine.

Die sechs verwendeten Ebenen bilden eine zunehmende Wichtigkeit bzw. Kritikalität ab.

---

### 🔬 TRACE

`Trace` wird für extrem detaillierte Informationen über interne Abläufe verwendet.

#### 📜 Regeln

* `Trace` **SOLL** nur für detaillierte Diagnoseinformationen verwendet werden.
    
* `Trace` **DARF** in hochfrequenten Codepfaden nur bewusst eingesetzt werden.
    
* `Trace` **SOLLTE** nicht für normale Laufzeitinformationen verwendet werden.
    
* `Trace` **KANN** insbesondere während der Fehlersuche aktiviert werden.
    
* `Trace` **SOLLTE** keine wesentlichen Seiteneffekte verursachen.
    

#### 🧩 Referenz

```csharp
logger.Trace(
    LogCategory,
    LogContext,
    "Processing input event"
);
```

Typische Einsatzbereiche sind:

* interne Verarbeitungsschritte
    
* Event-Verarbeitung
    
* detaillierte Lifecycle-Abläufe
    
* Ressourcenoperationen
    
* Debugging komplexer Zustandsänderungen
    

#### 🎯 Begründung

`Trace` kann eine sehr hohe Anzahl an Meldungen erzeugen.  
Deshalb soll diese Ebene nur Informationen enthalten, die bei einer detaillierten technischen Untersuchung tatsächlich hilfreich sind.

---

### 🐞 DEBUG

`Debug` beschreibt Informationen, die für Entwickler relevant sind, aber keinen Fehler darstellen.

#### 📜 Regeln

* `Debug` **SOLL** für relevante interne Zustandsänderungen verwendet werden.
    
* Erfolgreiche Initialisierung und Freigabe **KANN** mit `Debug` dokumentiert werden.
    
* Hochfrequente Ereignisse **SOLLTEN NICHT** ohne konkreten Diagnosezweck geloggt werden.
    
* `Debug` **SOLLTE** für Informationen verwendet werden, die beim Debugging einen Mehrwert besitzen.
    

#### 🧩 Referenz

```csharp
logger.Debug(
    LogCategory,
    LogContext,
    "InputManager initialized"
);
```

Typische Einsatzbereiche:

* Initialisierung
    
* Shutdown
    
* Erstellung wichtiger Ressourcen
    
* erkannte Konfigurationen
    
* Lifecycle-Übergänge
    
* interne Zustandsänderungen
    

#### 🎯 Begründung

`Debug` ermöglicht es Entwicklern, den normalen technischen Ablauf der Engine nachzuvollziehen, ohne den normalen Logbetrieb mit hochfrequenten Detailinformationen zu überladen.

---

### ℹ️ INFO

`Info` beschreibt relevante Informationen über den normalen Lauf der Engine.

#### 📜 Regeln

* `Info` **SOLL** für wichtige normale Laufzeitereignisse verwendet werden.
    
* `Info` **SOLLTE** Informationen enthalten, die auch außerhalb einer aktiven Fehlersuche relevant sind.
    
* Interne Kleinigkeiten **SOLLTEN NICHT** als `Info` geloggt werden.
    

#### 🧩 Referenz

```csharp
logger.Info(
    LogCategory,
    LogContext,
    "Engine started successfully"
);
```

Typische Einsatzbereiche:

* Engine-Start
    
* Engine-Shutdown
    
* Laden eines Spiels
    
* wichtige Systemzustände
    
* Auswahl einer Grafik-API
    
* wichtige Konfigurationsentscheidungen
    

#### 🎯 Begründung

`Info` bildet den normalen, relevanten Lauf der Engine ab.  
Ein Benutzer oder Entwickler soll anhand dieser Ebene grundsätzlich nachvollziehen können, was die Engine macht, ohne interne Details sehen zu müssen.

---

### ⚠️ WARN

`Warn` beschreibt einen ungewöhnlichen oder nicht optimalen Zustand, bei dem das System jedoch sinnvoll weiterarbeiten kann.

#### 📜 Regeln

* `Warn` **MUSS** verwendet werden, wenn ein Zustand unerwartet oder problematisch ist, aber kein unmittelbarer Abbruch erforderlich ist.
    
* Ein sinnvoller Fallback **KANN** zusammen mit `Warn` verwendet werden.
    
* `Warn` **DARF NICHT** für tatsächliche nicht behandelte Fehler verwendet werden.
    
* Ein `Warn` **SOLLTE** möglichst erklären, welche Konsequenz aus dem ungewöhnlichen Zustand entsteht.
    

#### 🧩 Referenz

```csharp
logger.Warn(
    LogCategory,
    LogContext,
    "VSync is unavailable. Continuing without VSync."
);
```

Typischer Ablauf:

```text
Ungewöhnlicher Zustand
        ↓
Recovery / Fallback möglich
        ↓
System läuft weiter
        ↓
WARN
```

#### 🎯 Begründung

`Warn` unterscheidet Situationen, die nicht ideal sind, aber keine tatsächliche Fehlfunktion des Systems darstellen.

---

### ❌ ERROR

`Error` beschreibt eine fehlgeschlagene Operation, bei der das übergeordnete System weiterhin sinnvoll arbeiten kann.

#### 📜 Regeln

* `Error` **SOLL** verwendet werden, wenn eine konkrete Operation fehlgeschlagen ist.
    
* `Error` **SOLLTE** nur verwendet werden, wenn die Fehlfunktion tatsächlich relevant ist.
    
* Wenn ein sinnvoller Fallback vorhanden ist, **KANN** anschließend weitergearbeitet werden.
    
* Ein `Error` bedeutet nicht automatisch, dass die gesamte Engine beendet werden muss.
    

#### 🧩 Referenz

```text
Texture loading
        ↓
Loading failed
        ↓
Fallback texture available
        ↓
Engine continues
        ↓
ERROR
```

#### 🎯 Begründung

`Error` signalisiert eine tatsächliche Fehlfunktion, ohne automatisch zu behaupten, dass das gesamte System nicht mehr funktionsfähig ist.

---

### ☠️ FATAL

`Fatal` beschreibt einen fundamentalen Fehler, durch den das betreffende System oder die Engine nicht mehr sinnvoll weiterarbeiten kann.

#### 📜 Regeln

* `Fatal` **SOLL** sparsam verwendet werden.
    
* `Fatal` **MUSS** auf Fehler beschränkt werden, die einen fundamentalen Systemzustand betreffen.
    
* `Fatal` **SOLLTE** vorzugsweise an einer übergeordneten System- oder Lifecycle-Grenze verwendet werden.
    
* Eine fehlgeschlagene Initialisierung eines zwingend erforderlichen Subsystems **KANN** `Fatal` darstellen.
    

#### 🧩 Referenz

```text
Vulkan initialization
        ↓
Vulkan instance creation failed
        ↓
Graphics subsystem unavailable
        ↓
Engine cannot start
        ↓
FATAL
```

#### 🎯 Begründung

`Fatal` soll eindeutig erkennen lassen, dass eine normale Weiterverarbeitung nicht mehr sinnvoll möglich ist.

---

# 💥 EXCEPTIONS

Exceptions werden verwendet, wenn eine Operation ihren definierten Vertrag oder vorgesehenen Ablauf nicht erfüllen kann.

Eine Exception ist **kein Logging-Mechanismus**.

#### 📜 Regeln

* Exceptions **MÜSSEN** einen tatsächlich außergewöhnlichen Zustand darstellen.
    
* Exceptions **SOLLTEN NICHT** für normale Kontrollflüsse verwendet werden.
    
* Exceptions **DÜRFEN NICHT** ausschließlich verwendet werden, um einen Logeintrag zu erzeugen.
    
* Eine Exception **SOLL** möglichst spezifisch ausdrücken, warum eine Operation nicht durchgeführt werden konnte.
    
* Exceptions **SOLLTEN** an eine Ebene weitergereicht werden, die tatsächlich mit dem Fehler umgehen kann.
    

---

## 🧱 Constructor Validation

Constructor-Parameter, die zwingend benötigt werden, dürfen unmittelbar validiert werden.

Dafür wird bevorzugt die standardisierte .NET-Validierung verwendet.

#### 🧩 Referenz

```csharp
public InputManager(
    ILogger             logger,
    IInputDeviceManager device,
    IInputState         state,
    IInputAnalyzer      analyzer,
    IInputRegistry      registry,
    IInputFacade        facade
    )
{
    ArgumentNullException.ThrowIfNull(logger);
    ArgumentNullException.ThrowIfNull(device);
    ArgumentNullException.ThrowIfNull(state);
    ArgumentNullException.ThrowIfNull(analyzer);
    ArgumentNullException.ThrowIfNull(registry);
    ArgumentNullException.ThrowIfNull(facade);

    this.logger   = logger;
    this.device   = device;
    this.state    = state;
    this.analyzer = analyzer;
    this.registry = registry;
    this.facade   = facade;
}
```

#### 🎯 Begründung

Eine benötigte Dependency ist eine **Voraussetzung der Klasse**.

Wenn diese nicht vorhanden ist, kann die Klasse nicht korrekt konstruiert werden.  
Das ist ein Vertragsfehler und kein Laufzeitereignis, das durch Logging behandelt werden muss.

---

# 🛑 THROW

`throw` wird verwendet, wenn die aktuelle Operation nicht korrekt fortgesetzt werden kann.

Vor dem Verwenden von `throw` sollte die Frage gestellt werden:

> **„Kann diese Methode unter diesen Bedingungen ihre definierte Aufgabe noch erfüllen?“**

Wenn die Antwort **Nein** lautet, kann eine Exception gerechtfertigt sein.

#### 🧩 Referenz

```csharp
if (!IsInitialized)
{
    throw new InvalidOperationException(
        "Input system has not been initialized."
    );
}
```

Hier beschreibt die Exception einen ungültigen Zustand des Objekts.

---

# 🪤 TRY / CATCH

`try/catch` wird nicht automatisch dort verwendet, wo eine Exception entstehen könnte.

Die entscheidende Frage lautet:

> **„Kann diese Ebene sinnvoll auf diese Exception reagieren?“**

### ❌ Kein sinnvoller Umgang

Wenn die aktuelle Klasse nichts mit der Exception anfangen kann, soll sie die Exception normalerweise nicht abfangen.

```csharp
public void Initialize()
{
    device.Initialize(state);
}
```

Wenn `device.Initialize()` eine Exception wirft, darf diese nach oben weitergegeben werden.

### ✅ Sinnvoller Umgang

Ein `catch` ist sinnvoll, wenn eine konkrete Recovery-Strategie existiert.

```csharp
try
{
    LoadTexture(path);
}
catch (TextureLoadException ex)
{
    logger.Error(
        LogCategory,
        LogContext,
        ex,
        "Failed to load texture. Using fallback texture."
    );

    UseFallbackTexture();
}
```

Hier kann die Klasse tatsächlich etwas mit dem Fehler anfangen.

---

# 🚫 CATCH → LOG → THROW

Das folgende Muster **SOLLTE NICHT ohne konkreten Grund verwendet werden**:

```csharp
try
{
    SomeOperation();
}
catch (Exception ex)
{
    logger.Error(
        LogCategory,
        LogContext,
        ex,
        "Operation failed."
    );

    throw;
}
```

Wenn die aktuelle Ebene keine Recovery durchführen kann, erzeugt dieses Muster häufig nur einen zusätzlichen Logeintrag.

Die Exception wird anschließend weitergereicht und möglicherweise an einer höheren Ebene erneut geloggt.

### ❌ Problematischer Ablauf

```text
Exception
    ↓
Low-Level Class
    ↓
Logger.Error
    ↓
throw
    ↓
Manager
    ↓
Logger.Error
    ↓
throw
    ↓
Engine
```

Dadurch kann derselbe Fehler mehrfach protokolliert werden.

---

# 🏗️ EXCEPTION BOUNDARIES

Exceptions sollten möglichst an einer Ebene behandelt werden, die den **Systemkontext** kennt.

Die typische Struktur der TKingEngine ist:

```text
Low-Level Implementation
        │
        │ Exception
        ▼
Module / Manager
        │
        │ Exception
        ▼
Lifecycle / System Boundary
        │
        ├── Recovery möglich
        │       └── Error + Recovery
        │
        └── Recovery nicht möglich
                └── Error / Fatal
```

Eine niedrige Implementierung kennt häufig nur:

> „Meine Operation ist fehlgeschlagen.“

Eine übergeordnete Lifecycle-Ebene kann dagegen beurteilen:

> „Kann das gesamte Input-System noch funktionieren?“

Dadurch kann erst auf dieser Ebene die richtige Bedeutung des Fehlers bestimmt werden.

---

# 🧠 ERROR ODER FATAL?

Die entscheidende Frage lautet:

> **„Kann das übergeordnete System ohne diese Funktion noch sinnvoll weiterarbeiten?“**

### `Error`

```text
Operation fehlgeschlagen
        ↓
Fallback / eingeschränkter Betrieb möglich
        ↓
System läuft weiter
```

### `Fatal`

```text
Fundamentales Subsystem fehlgeschlagen
        ↓
Kein sinnvoller Betrieb mehr möglich
        ↓
System muss beendet oder deaktiviert werden
```

Ein Fehler ist deshalb nicht automatisch `Fatal`, nur weil eine Exception aufgetreten ist.

---

# 🔄 RECOVERY

Eine Exception und ein `Error` können gemeinsam auftreten, wenn eine fehlgeschlagene Operation behandelt werden kann.

```text
Operation
    ↓
Exception
    ↓
Catch
    ↓
Recovery möglich?
    │
    ├── Ja
    │    ↓
    │  Logger.Error
    │    ↓
    │  Fallback / Recovery
    │    ↓
    │  Weiterarbeiten
    │
    └── Nein
         ↓
       Exception weiterreichen
         ↓
       geeignete Boundary
         ↓
       Error / Fatal
```

Die Recovery-Strategie ist dabei der entscheidende Grund, warum ein `catch` existiert.

---

# 🚦 ENTSCHEIDUNGSMATRIX

|Situation|Aktion|
|---|---|
|Normaler Ablauf|Kein Log|
|Detaillierte interne Diagnose|`Trace`|
|Relevante Entwicklerinformation|`Debug`|
|Relevantes normales Laufzeitereignis|`Info`|
|Ungewöhnlich, aber problemlos behandelbar|`Warn`|
|Konkrete Operation fehlgeschlagen, System läuft weiter|`Error`|
|Fundamentales System fehlgeschlagen|`Fatal`|
|Pflicht-Dependency ist `null`|`ArgumentNullException.ThrowIfNull()`|
|Ungültiger Objektzustand|passende Exception mit `throw`|
|Fehler kann hier sinnvoll behandelt werden|`try/catch`|
|Fehler kann hier nicht sinnvoll behandelt werden|Exception weiterreichen|
|Nur wegen Logging catchen|**Nicht empfohlen**|
|`catch → Error → throw` ohne Recovery|**Vermeiden**|

---

# 🎯 ARCHITEKTURPRINZIP

Die TKingEngine verwendet folgende Grundregel:

> **Nicht jede Exception wird geloggt. Nicht jeder Fehler benötigt einen Catch. Nicht jeder Logeintrag benötigt eine Exception.**

Die Verantwortung ist klar getrennt:

```text
Exception
    │
    └── Beschreibt:
        "Etwas kann nicht korrekt ausgeführt werden."

Logger
    │
    └── Beschreibt:
        "Wie relevant ist dieser Zustand für Diagnose und Betrieb?"

try/catch
    │
    └── Beschreibt:
        "Kann ich an dieser Stelle sinnvoll reagieren?"

throw
    │
    └── Beschreibt:
        "Die aktuelle Operation kann nicht fortgesetzt werden."

Error
    │
    └── Beschreibt:
        "Eine konkrete Funktion ist fehlgeschlagen."

Fatal
    │
    └── Beschreibt:
        "Das System kann nicht sinnvoll weiterarbeiten."
```

Damit bleibt die Fehlerbehandlung innerhalb der Engine **vorhersehbar, hierarchisch und frei von unnötigem Logging**.

Die wichtigste praktische Regel lautet:

> **Catch nur dort, wo du etwas mit der Exception anfangen kannst. Logge nur Informationen, die einen diagnostischen Wert besitzen. Wirf eine Exception nur dann, wenn der normale Vertragszustand der Operation nicht mehr erfüllt werden kann.**