---
Datum: 25.08.2026
Siehe auch:
  - "[[Logger & Exception Architektur]]"
  - "[[Logger & Exception KI Regeln]]"
tags:
  - Code
  - Exception
  - Formatting
  - Logger
---

# 📝 Logger & Exception Formatierung

Die **TKingEngine** verwendet eine einheitliche Formatierung für Logging und Exception-Behandlung.

Die Formatierung soll nicht nur ästhetisch einheitlich sein, sondern auch die Struktur und Absicht des Codes unmittelbar erkennbar machen.

Logging-Aufrufe und Exception-Behandlungen sollen deshalb innerhalb des Quellcodes klar voneinander und vom umgebenden Programmablauf getrennt sein.

---

## 🖨️ Logging

Logging-Aufrufe verwenden die für den jeweiligen Logger vorgesehenen Parameter in einer konsistenten Reihenfolge.

Grundsätzlich werden dabei mindestens folgende Informationen berücksichtigt:

* `LogCategory`
    
* `LogContext`
    
* Nachricht
    

Wenn eine Exception mitgeloggt wird, wird die Exception zusätzlich an der vorgesehenen Position übergeben.

### 📜 Regeln

* Logging-Aufrufe **MÜSSEN** `LogCategory` und `LogContext` verwenden, sofern der Logger diese benötigt.
    
* Die Reihenfolge der Logger-Parameter **MUSS** innerhalb der Engine konsistent bleiben.
    
* Lange Logging-Aufrufe **MÜSSEN** über mehrere Zeilen formatiert werden.
    
* Zusammengehörige Logger-Aufrufe **SOLLTEN** visuell einheitlich aufgebaut sein.
    
* Die Log-Nachricht **MUSS** den tatsächlichen Zustand oder das Ereignis beschreiben.
    
* Logging-Aufrufe **DÜRFEN NICHT** ausschließlich die Information eines Methodennamens wiederholen.
    

### 🧩 Standard

```csharp
logger.Debug(
    LogCategory,
    LogContext,
    "InputManager initialized"
);
````

### 🧩 Mit Exception

```csharp
logger.Error(
    LogCategory,
    LogContext,
    ex,
    "Failed to load texture. Using fallback texture."
);
```

---

## 🗂️ LogCategory und LogContext

`LogCategory` und `LogContext` dienen dazu, einen Logeintrag innerhalb der Engine eindeutig einzuordnen.

### 📜 Regeln

* Eine Klasse **SOLLTE** einen eindeutigen Logging-Kontext besitzen, wenn sie Logging verwendet.
    
* `LogCategory` **SOLL** das übergeordnete technische Gebiet beschreiben.
    
* `LogContext` **SOLL** den konkreten Ursprung innerhalb dieses Gebietes beschreiben.
    
* Werte von `LogCategory` und `LogContext` **SOLLTEN** nicht bei jedem Logaufruf neu erzeugt werden.
    
* Wiederverwendete Werte **SOLLTEN** als Klassenfelder definiert werden.
    

### 🧩 Referenz

```csharp
private static readonly LogCategory LogCategory = LogCategory.Core;
private static readonly string      LogContext  = "Orchestrator";
```

---

# 💥 Exceptions

Exception-Code soll die eigentliche Fehlerbedingung unmittelbar erkennen lassen.

Eine Exception wird nicht mit unnötigem Logging oder zusätzlicher Kontrolllogik vermischt.

---

## 🧱 Constructor Validation

Erforderliche Dependencies werden möglichst direkt am Anfang des Constructors validiert.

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

### 📜 Regeln

* Pflicht-Dependencies **MÜSSEN** vor ihrer Verwendung validiert werden.
    
* Für `null`-Prüfungen **SOLL** die standardisierte .NET-Validierung verwendet werden.
    
* Validierungen **SOLLTEN** vor der eigentlichen Initialisierung erfolgen.
    
* Zwischen Validierung und anschließender Zuweisung **SOLLTE** eine klare visuelle Trennung bestehen, wenn dies die Lesbarkeit verbessert.
    

---

# 🛑 THROW

Ein `throw` wird unmittelbar an der Stelle platziert, an der erkannt wird, dass die Operation nicht fortgesetzt werden kann.

```csharp
if (!IsInitialized)
{
    throw new InvalidOperationException(
        "Input system has not been initialized."
    );
}
```

### 📜 Regeln

* Die Bedingung, die den Fehler verursacht, **SOLL** unmittelbar vor dem `throw` erkennbar sein.
    
* Lange Exception-Konstruktoren **MÜSSEN** über mehrere Zeilen formatiert werden.
    
* Die Exception-Nachricht **MUSS** den relevanten ungültigen Zustand beschreiben.
    
* Exception-Nachrichten **SOLLTEN** keine unnötigen Implementierungsdetails enthalten.
    

---

# 🪤 TRY / CATCH

`try/catch` wird strukturell so formatiert, dass der eigentliche Operationsbereich und die Fehlerbehandlung klar voneinander getrennt sind.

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

### 📜 Regeln

* `try` **MUSS** nur den Code umfassen, für den die Exception tatsächlich behandelt werden soll.
    
* Ein `try`-Block **SOLLTE** nicht unnötig große Bereiche umfassen.
    
* Jeder `catch`-Block **MUSS** eine erkennbare Behandlungsstrategie besitzen.
    
* Logging und Recovery **SOLLTEN** innerhalb desselben `catch`-Blocks logisch zusammenstehen.
    
* Ein `catch` ohne tatsächliche Reaktion **SOLLTE** vermieden werden.
    
* Mehrere `catch`-Blöcke **SOLLTEN** nach ihrer Spezifität geordnet werden.
    

---

# 🚫 CATCH → LOG → THROW

Ein Catch-Block, der ausschließlich loggt und anschließend die Exception erneut wirft, soll vermieden werden.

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

Dieses Muster ist nur dann gerechtfertigt, wenn das Logging an dieser Stelle einen tatsächlichen diagnostischen Mehrwert besitzt und bewusst Teil der Exception Boundary ist.

Ohne diesen Grund soll die Exception weitergereicht werden.

---

# 📐 Allgemeine Formatierungsregeln

### Parameter

Kurze Parameterlisten können kompakt geschrieben werden.

```csharp
public void Update(float deltaTime)
{
}
```

Längere Parameterlisten werden untereinander formatiert.

```csharp
public InputManager(
    ILogger             logger,
    IInputDeviceManager device,
    IInputState         state,
    IInputAnalyzer      analyzer
    )
{
}
```

### Einrückung

* Mehrzeilige Logger-Aufrufe **MÜSSEN** konsistent eingerückt werden.
    
* Mehrzeilige Exception-Aufrufe **MÜSSEN** konsistent eingerückt werden.
    
* Der Inhalt von `try`, `catch` und `finally` **MUSS** entsprechend der normalen Code-Einrückung eingerückt werden.
    
* Zusammengehörige Anweisungen **SOLLTEN** visuell als Einheit erkennbar sein.
    

### Leerzeilen

Leerzeilen werden verwendet, um unterschiedliche logische Operationen voneinander zu trennen.

```csharp
ArgumentNullException.ThrowIfNull(logger);
ArgumentNullException.ThrowIfNull(device);

this.logger = logger;
this.device = device;
```

Validierung und Initialisierung werden dadurch als zwei unterschiedliche Schritte sichtbar.

---

# 🎯 Ziel

Die Formatierung von Logger- und Exception-Code soll drei Dinge unmittelbar erkennen lassen:

```text
Was ist passiert?
        ↓
Warum ist es relevant?
        ↓
Was passiert anschließend?
```

Dadurch bleibt Fehler- und Diagnosecode auch in komplexen Systemen schnell lesbar.
