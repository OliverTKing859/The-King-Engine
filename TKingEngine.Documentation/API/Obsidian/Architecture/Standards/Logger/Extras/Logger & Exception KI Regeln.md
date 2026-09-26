---
Datum: 25.08.2026
Siehe auch:
  - "[[Logger & Exception Architektur]]"
  - "[[Logger & Exception Formatierung]]"
tags:
  - AI
  - Exception
  - Logger
  - Rules
---

# 🤖 Logger & Exception KI Regeln

Diese Regeln definieren, wie **KI-Systeme** innerhalb der **TKingEngine** mit Logging und Exceptions umgehen müssen.

Die Regeln dienen dazu, dass automatisch erzeugter oder veränderter Code die bestehende Fehler- und Diagnosearchitektur der Engine nicht verändert oder umgeht.

Die KI **MUSS** zwischen drei unterschiedlichen Verantwortlichkeiten unterscheiden:

```text
Exception
    ↓
Fehlerzustand

Logger
    ↓
Diagnose / Sichtbarkeit

try/catch
    ↓
Fehlerbehandlung / Recovery
````

---

# 🧭 Grundregeln

* Die KI **DARF NICHT** automatisch Logging hinzufügen, nur weil eine Exception existiert.
    
* Die KI **DARF NICHT** automatisch `try/catch` hinzufügen, nur weil eine Methode eine Exception auslösen kann.
    
* Die KI **DARF NICHT** Exceptions ausschließlich zum Erzeugen eines Logeintrags verwenden.
    
* Die KI **MUSS** prüfen, ob eine Ebene tatsächlich sinnvoll auf eine Exception reagieren kann.
    
* Kann eine Ebene nichts Sinnvolles mit einer Exception anfangen, **MUSS** die Exception grundsätzlich weitergereicht werden.
    
* Die KI **MUSS** zwischen `Warn`, `Error` und `Fatal` unterscheiden.
    
* Die KI **DARF NICHT** jeden Fehler automatisch als `Fatal` behandeln.
    
* Die KI **DARF NICHT** normalen Kontrollfluss über Exceptions implementieren.
    

---

# 📝 Logging-Regeln

Die KI muss vor jedem neuen Logeintrag prüfen:

> **„Besitzt diese Information einen diagnostischen oder betrieblichen Mehrwert?“**

Wenn die Antwort **Nein** lautet, darf kein Logeintrag erzeugt werden.

### `Trace`

Die KI darf `Trace` verwenden für:

* extrem detaillierte interne Abläufe
    
* gezielte Diagnose
    
* hochauflösende Zustandsinformationen
    

Die KI **DARF NICHT** `Trace` für gewöhnliche Laufzeitinformationen verwenden.

### `Debug`

Die KI darf `Debug` verwenden für:

* Initialisierung
    
* Shutdown
    
* wichtige interne Zustandsänderungen
    
* technische Lifecycle-Informationen
    
* Entwicklerdiagnose
    

### `Info`

Die KI darf `Info` verwenden für:

* wichtige normale Laufzeitereignisse
    
* Engine-Start
    
* Engine-Shutdown
    
* wichtige Systementscheidungen
    
* relevante Konfigurationsentscheidungen
    

Interne Kleinigkeiten dürfen **NICHT** als `Info` geloggt werden.

### `Warn`

Die KI **MUSS** `Warn` verwenden, wenn:

```text
Unerwarteter Zustand
        ↓
System kann sinnvoll weiterarbeiten
        ↓
Warnung
```

Ein sinnvoller Fallback kann zusammen mit `Warn` verwendet werden.

`Warn` darf **NICHT** für tatsächliche nicht behandelte Fehler verwendet werden.

### `Error`

Die KI **SOLL** `Error` verwenden, wenn:

```text
Konkrete Operation fehlgeschlagen
        ↓
Übergeordnetes System kann weiterarbeiten
```

Ein vorhandener Fallback kann anschließend ausgeführt werden.

`Error` bedeutet **nicht automatisch**, dass die Engine beendet werden muss.

### `Fatal`

Die KI **DARF** `Fatal` nur verwenden, wenn:

```text
Fundamentales Subsystem fehlgeschlagen
        ↓
Sinnvolle Weiterverarbeitung nicht möglich
```

`Fatal` muss sparsam eingesetzt werden und sollte vorzugsweise an einer übergeordneten System- oder Lifecycle-Grenze entstehen.

---

# 💥 Exception-Regeln

Die KI muss eine Exception als **Fehlerzustand** und nicht als Logeintrag betrachten.

Eine Exception ist gerechtfertigt, wenn eine Operation ihren definierten Vertrag nicht erfüllen kann.

### Die KI darf Exceptions verwenden für:

* ungültige Argumente
    
* fehlende erforderliche Dependencies
    
* ungültige Objektzustände
    
* nicht erfüllbare Operationsbedingungen
    
* tatsächlich außergewöhnliche Systemzustände
    

### Die KI darf Exceptions nicht verwenden für:

* normalen Kontrollfluss
    
* gewöhnliche Zustandsabfragen
    
* erwartete Alternativen
    
* ausschließliches Logging
    
* einfache boolesche Entscheidungen
    

---

# 🧱 Constructor Validation

Wenn eine Dependency zwingend erforderlich ist, muss die KI diese Dependency vor ihrer Verwendung validieren.

Bevorzugt wird die standardisierte .NET-Validierung:

```csharp
ArgumentNullException.ThrowIfNull(logger);
```

Die KI soll nicht unnötig eigene `if`-Prüfungen erzeugen, wenn die standardisierte .NET-Variante ausreichend ist.

---

# 🛑 THROW-Regeln

Vor jedem `throw` muss die KI prüfen:

> **„Kann die aktuelle Operation unter diesen Bedingungen ihre definierte Aufgabe noch erfüllen?“**

Wenn **Nein**, kann eine Exception gerechtfertigt sein.

Wenn **Ja**, soll keine Exception ausschließlich zur Steuerung des Programmablaufs verwendet werden.

Die Exception muss möglichst genau den Fehlerzustand ausdrücken.

---

# 🪤 TRY/CATCH-Regeln

Die wichtigste Regel lautet:

> **Catch nur dort, wo tatsächlich etwas mit der Exception angefangen werden kann.**

Die KI darf keinen `try/catch`-Block hinzufügen, nur um mögliche Exceptions abzusichern.

### Sinnvoll

```text
Operation
    ↓
Exception
    ↓
Catch
    ↓
Recovery möglich
    ↓
Recovery
```

### Nicht sinnvoll

```text
Operation
    ↓
Exception
    ↓
Catch
    ↓
Kein Umgang möglich
    ↓
throw
```

In diesem Fall soll die Exception grundsätzlich weitergereicht werden.

---

# 🚫 CATCH → LOG → THROW

Die KI **SOLL** folgendes Muster vermeiden:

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

Es darf nur verwendet werden, wenn die aktuelle Ebene bewusst eine relevante Exception Boundary darstellt und das zusätzliche Logging einen tatsächlichen diagnostischen Mehrwert besitzt.

Die KI darf dieses Muster nicht automatisch erzeugen.

---

# 🏗️ Exception Boundaries

Die KI soll Exceptions möglichst weit nach oben weiterreichen, bis eine Ebene erreicht wird, die den notwendigen Systemkontext besitzt.

```text
Low-Level Implementation
        ↓
Module / Manager
        ↓
Lifecycle / System Boundary
        ↓
Recovery oder Error / Fatal
```

Eine Low-Level-Komponente soll nicht selbst entscheiden, dass ein Fehler für die gesamte Engine `Fatal` ist, wenn sie diesen Systemkontext nicht besitzt.

Die KI muss deshalb zwischen:

```text
Operation fehlgeschlagen
```

und:

```text
System kann nicht weiterarbeiten
```

unterscheiden.

---

# 🧠 ERROR vs. FATAL

Die KI muss vor der Auswahl des Log-Levels folgende Frage stellen:

> **„Kann das übergeordnete System ohne diese Funktion noch sinnvoll weiterarbeiten?“**

### Wenn Ja:

```text
Error
```

### Wenn Nein:

```text
Fatal
```

Eine Exception allein bestimmt **nicht**, ob `Error` oder `Fatal` verwendet wird.

---

# 🔄 Recovery

Wenn eine konkrete Recovery-Strategie existiert, darf die KI eine Exception abfangen.

Beispielsweise:

```text
Exception
    ↓
Catch
    ↓
Logger.Error
    ↓
Fallback
    ↓
Weiterarbeiten
```

Die Recovery muss tatsächlich etwas bewirken.

Ein `catch`, der lediglich einen Logeintrag erzeugt und anschließend erneut wirft, ist keine Recovery.

---

# 🖨️ Logging-Konsistenz

Wenn eine Klasse bereits Logging verwendet, muss die KI den bestehenden:

* `LogCategory`
    
* `LogContext`
    
* Logger
    
* Logging-Stil
    

weiterverwenden.

Die KI darf nicht ohne architektonischen Grund einen zweiten Logger oder ein alternatives Logging-System einführen.

Neue Logging-Infrastruktur darf nur geschaffen werden, wenn dies ausdrücklich Teil der Aufgabe ist.

---

# 🧩 Bestehende Architektur respektieren

Die KI darf bei Änderungen an bestehendem Code:

* keine Logging-Level ohne Grund verändern,
    
* keine Exceptions durch Logs ersetzen,
    
* keine Logs durch Exceptions ersetzen,
    
* keine bestehenden Exception Boundaries ohne Grund verschieben,
    
* keine `try/catch`-Blöcke ohne Recovery hinzufügen,
    
* keine `Fatal`-Meldungen aus gewöhnlichen Fehlern erzeugen.
    

Wenn die bestehende Architektur bereits eine geeignete Lösung besitzt, muss diese bevorzugt weiterverwendet werden.

---

# 🚦 Entscheidungslogik

Vor dem Hinzufügen oder Ändern von Logging und Exceptions soll die KI folgende Reihenfolge prüfen:

```text
1. Ist der Zustand normal?
        │
        └── Ja → Kein Log / keine Exception

2. Ist die Information diagnostisch relevant?
        │
        ├── Detail → Trace
        ├── Entwicklerrelevant → Debug
        └── Betriebsrelevant → Info

3. Ist etwas ungewöhnlich?
        │
        └── Ja → Warn

4. Ist eine konkrete Operation fehlgeschlagen?
        │
        └── Ja → Error

5. Kann das System grundsätzlich nicht mehr sinnvoll arbeiten?
        │
        └── Ja → Fatal

6. Kann die aktuelle Ebene sinnvoll reagieren?
        │
        ├── Ja → try/catch + Recovery
        └── Nein → Exception weiterreichen
```

---

# 🎯 Oberste KI-Regel

Die KI muss immer zwischen **Fehlerzustand**, **Diagnose** und **Fehlerbehandlung** unterscheiden.

```text
Exception
    ↓
Was ist fehlgeschlagen?

Logger
    ↓
Wie relevant ist es?

try/catch
    ↓
Kann ich etwas dagegen tun?

Recovery
    ↓
Kann das System weiterarbeiten?

Error / Fatal
    ↓
Wie schwerwiegend ist die Auswirkung?
```

Die zentrale Regel lautet:

> **Nicht jede Exception wird geloggt. Nicht jeder Fehler benötigt einen Catch. Nicht jeder Logeintrag benötigt eine Exception.**

Die KI soll vorhandene Architektur bevorzugen und nur dann neue Fehler- oder Diagnosemechanismen einführen, wenn sie für die konkrete Aufgabe tatsächlich erforderlich sind.
