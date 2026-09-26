Ja. Jetzt würde ich es **bewusst auf 8 Phasen begrenzen**. Mehr als das würde ich aktuell nicht festzurren, weil wir sonst anfangen, Implementierungsdetails vorherzusagen, die sich erst aus den vorherigen Phasen ergeben.

Und ich würde die Phasen anders schneiden als „Game Thread → Render Thread → Worker“. **Erst Foundation und Ownership, dann die einzelnen Ausführungsmodelle.** Dadurch kann OpenCode nach jeder Phase den tatsächlichen Codezustand erneut analysieren.

## TKE Threading — Gesamtplan

```text
PHASE 1
Architecture & Bestandsaufnahme
        ↓
PHASE 2
Threading Foundation & Ownership
        ↓
PHASE 3
Game Thread
        ↓
PHASE 4
Render Thread
        ↓
PHASE 5
Worker Pool / Background Work
        ↓
PHASE 6
Cross-Thread Communication & Module Migration
        ↓
PHASE 7
Lifecycle, Shutdown & Resource Lifetime
        ↓
PHASE 8
Validation, Stress Testing & Threading Audit
```

---

# Phase 1 — Architektur & Bestandsaufnahme

**Ziel:** Verstehen, was TKE heute tatsächlich macht und daraus den verbindlichen Threading-Blueprint ableiten.

Das hast du bereits durchgeführt.

### Untersuchung

- bestehende `Thread`-/`Task`-/`async`-Nutzung
    
- Hot Reload
    
- EngineLoop
    
- EngineLifecycle
    
- FrameContext
    
- Window / Platform
    
- Game / Composition
    
- Graphics
    
- Renderer
    
- EventBus
    
- RenderQueue
    
- Config
    
- Asset-System
    
- bestehende Synchronisation
    
- Ownership-Annahmen
    
- Lifecycle
    

### Ergebnis

Der Blueprint definiert:

- Thread-Rollen
    
- Ownership
    
- Thread-Affinitäten
    
- Kommunikationsgrenzen
    
- Synchronisationsbedarf
    
- Risiken
    
- Regeln `RULE-T01` bis `RULE-T15`
    

**Keine Implementierung.**

---

# Phase 2 — Threading Foundation & Ownership

Jetzt beginnt die eigentliche Implementierung.

**Ziel:**

Die grundlegende Threading-Infrastruktur schaffen, **ohne bereits die komplette Engine auf mehrere Threads umzustellen.**

Der wichtigste Grundsatz:

> **Ownership zuerst. Thread-Sicherheit nicht durch globale Locks erzwingen.**

### Aufgaben

OpenCode soll aus Phase 1 ableiten und implementieren:

- Threading-Kontext
    
- Thread-Identität / Thread-Affinität
    
- definierte Thread-Rollen
    
- Cancellation-Grundlage
    
- Thread-Lifecycle
    
- notwendige Work-/Command-Abstraktionen
    
- sichere Übergabepunkte
    
- benötigte Queues
    
- gegebenenfalls Snapshot-/Immutable-Mechanismen
    

Aber:

**Noch keine komplette Game-/Render-/Worker-Migration.**

### Besonders wichtig

Keine globale Lösung wie:

```csharp
lock (_engine)
```

oder:

```csharp
lock (_graphics)
```

als allgemeiner Schutzmechanismus.

Stattdessen:

```text
Owner
  ↓
State
  ↓
explizite Übergabe
  ↓
anderer Thread
```

### Ergebnis

Eine funktionierende Threading-Grundlage, auf die die folgenden Phasen aufbauen können.

---

# Phase 3 — Game Thread

**Ziel:**

Der Game Thread wird zum eindeutigen Owner des Game-/Simulation-Zustands.

### Verantwortlichkeiten

Unter anderem:

```text
Input
Game Logic
World State
Simulation
Game State
Config-Anwendung
Frame Preparation
Game Lifecycle
```

### Aufgaben

- aktuellen Runtime-Loop entsprechend migrieren
    
- Game Thread eindeutig definieren
    
- Game-State-Ownership etablieren
    
- Input in das Game-Thread-Modell integrieren
    
- Game-/World-State nicht mehr beliebig threadübergreifend verändern lassen
    
- `FrameContext` sinnvoll als Übergabepunkt verwenden
    
- Plattform-Events sauber an den Game-Kontext übergeben
    

### Wichtig

Der Game Thread soll **nicht** zum globalen Synchronisationspunkt werden.

Er soll Owner seines Zustands sein.

---

# Phase 4 — Render Thread

Jetzt kommt die eigentliche Trennung von Game und Rendering.

**Ziel:**

Rendering bekommt einen dedizierten Ausführungskontext.

```text
Game Thread
     │
     │ Render Commands / Render Data
     ▼
Render Thread
     │
     ▼
Graphics API
     │
     ▼
GPU
```

### Aufgaben

- Render Thread etablieren
    
- Renderer auf Render-Thread-Ownership umstellen
    
- Graphics State entsprechend zuordnen
    
- RenderQueue/Command-System entsprechend implementieren
    
- `GraphicsDevice`
    
- `GraphicsPresenter`
    
- Window-/Surface-Lifetime
    
- GPU Resource Creation/Destruction
    
- Command Recording
    
- Submit
    
- Present
    

entsprechend der in Phase 1/2 definierten Ownership migrieren.

### Wichtig

Nicht alles aus `TKE.Graphics` muss auf den Render Thread.

CPU-Arbeit wie:

```text
Asset Reading
Texture Decode
Mesh Generation
Shader Preparation
```

bleibt grundsätzlich vom eigentlichen GPU-/Render-Thread-Modell getrennt.

### Ziel

Der Game Thread darf Render-Arbeit **übergeben**, aber nicht einfach den Renderer-State direkt verändern.

---

# Phase 5 — Worker Pool / Background Work

Erst **jetzt** wird der Worker-Bereich richtig implementiert.

Warum erst jetzt?

Weil wir nun wissen:

- was Game gehört
    
- was Render gehört
    
- was zwischen beiden übertragen wird
    

Damit wissen wir auch, welche Arbeit tatsächlich parallelisiert werden darf.

### Worker-Kandidaten

Zum Beispiel:

```text
Asset Loading
File I/O
Texture Processing
Shader Compilation
Mesh Generation
Chunk Generation
World Generation
Noise
CPU-intensive Berechnungen
```

### Modell

```text
Game Thread
     │
     │ Work Request
     ▼
Worker Pool
     │
     │ Result
     ▼
Game Thread
```

oder gegebenenfalls:

```text
Worker
   │
   │ Render Resource Preparation
   ▼
Render Boundary
   │
   ▼
Render Thread
```

### Grundregel

Worker dürfen nicht einfach fremden Engine-State mutieren.

Statt:

```text
Worker → World State
```

bevorzugt:

```text
Worker
   ↓
Result / Snapshot / Data
   ↓
Owner
```

---

# Phase 6 — Cross-Thread Communication & Module Migration

Jetzt werden die bestehenden TKE-Module schrittweise in die Threading-Architektur integriert.

Das ist wahrscheinlich die **größte Phase**.

### Betroffene Bereiche

Unter anderem:

```text
TKE.Graphics
TKE.Composition
TKE.Core
TKE.Internal
TKE.Infrastructure
TKE.API
```

und die konkreten Module:

```text
Camera
Assets
Configuration
Graphics
Material
Mesh
Renderer
Shader
Texture
Time
Window
Input
```

### Für jedes Modul

OpenCode muss feststellen:

```text
Owner?
Thread?
Read Access?
Write Access?
Cross-Thread Data?
Communication?
Lifetime?
```

Dann entsprechend migrieren.

### Besonders wichtig

`EventBus` darf nicht einfach „thread-safe gemacht“ werden, nur damit alles funktioniert.

Stattdessen muss entschieden werden:

```text
Game Event
Render Event
Worker Event
Platform Event
```

und wie diese Grenzen miteinander kommunizieren.

Dasselbe gilt für:

- Config
    
- Window State
    
- Input
    
- RenderQueue
    
- Asset State
    
- Graphics State
    

---

# Phase 7 — Lifecycle, Shutdown & Resource Lifetime

Jetzt wird das gesamte Threading-Modell mit deinem Engine-Lifecycle verbunden.

Dein bestehendes Modell:

```text
Build
→ Config
→ Wire
→ Validate
→ Activate
→ Runtime
→ Dispose
```

wird dabei explizit thread-aware.

### Startup

Zum Beispiel konzeptionell:

```text
Build
   ↓
Config
   ↓
Wire
   ↓
Validate
   ↓
Create Threading Infrastructure
   ↓
Start required Threads
   ↓
Activate Modules
   ↓
Runtime
```

Die tatsächliche Reihenfolge muss aus TKE abgeleitet werden.

### Shutdown

Besonders wichtig:

```text
Stop accepting new work
        ↓
Signal cancellation
        ↓
Complete required work
        ↓
Stop Worker Pool
        ↓
Stop Render Thread
        ↓
Release GPU Resources
        ↓
Release Window / Platform
        ↓
Dispose Modules
        ↓
Dispose Engine
```

Auch hier: **nicht blind übernehmen**, sondern anhand der tatsächlichen Abhängigkeiten bestimmen.

### Ziel

Kein:

```text
Worker läuft noch
    ↓
Engine disposed
    ↓
Worker greift auf zerstörtes Objekt zu
```

und kein:

```text
Render Thread wartet auf Worker
Worker wartet auf Render
```

---

# Phase 8 — Validation, Stress Testing & Threading Audit

Jetzt wird nicht mehr primär Architektur gebaut.

Jetzt wird überprüft:

> **Ist die neue TKE-Threading-Architektur tatsächlich korrekt?**

### Tests

Unter anderem:

- Startup/Shutdown wiederholt ausführen
    
- schnelle Window-Änderungen
    
- Fullscreen ↔ Windowed
    
- Resize
    
- Config Hot Reload
    
- Asset Loading während Runtime
    
- Worker Cancellation
    
- Render Queue Belastung
    
- viele Work Items
    
- Engine Shutdown während Worker-Arbeit
    
- Engine Shutdown während Render-Arbeit
    
- schnelle Game/Render-Frames
    
- Ressourcen-Erstellung und -Freigabe
    
- Race-Condition-Suche
    
- Deadlock-Suche
    
- Lifetime-/Dispose-Suche
    

### Performance

Danach untersuchen:

- Game Thread Stalls
    
- Render Thread Stalls
    
- Worker Starvation
    
- Queue Backpressure
    
- unnötige Synchronisation
    
- unnötige Kopien
    
- Frame Pacing
    
- CPU-Auslastung
    
- GPU-Auslastung
    

### Finaler Audit

Für jedes relevante System:

```text
Owner
Thread
Read
Write
Communication
Lifetime
Synchronization
```

muss eindeutig sein.

---

# Das Entscheidende an den 8 Phasen

Ich würde die Grenze zwischen den Phasen **wirklich ernst nehmen**.

Nicht:

> „Phase 2 ist fertig, aber ich ändere schon mal Render Thread, weil es gerade praktisch ist.“

Sondern:

```text
Phase 1
Was haben wir?

        ↓

Phase 2
Welche Threading-Grundlagen brauchen wir?

        ↓

Phase 3
Wer besitzt Game State?

        ↓

Phase 4
Wer besitzt Render State?

        ↓

Phase 5
Was darf parallel arbeiten?

        ↓

Phase 6
Wie kommunizieren die Systeme?

        ↓

Phase 7
Wie lebt und stirbt das Ganze?

        ↓

Phase 8
Funktioniert es wirklich?
```

Das passt meiner Meinung nach **sehr gut zu der Architektur, die du seit Januar aufgebaut hast**. Und gerade weil du bereits `EngineLoop`, `EngineLifecycle`, `FrameContext` und die Modulgrenzen hast, müssen wir jetzt nicht anfangen, eine komplett neue Engine neben TKE zu bauen. Die bestehende Architektur bekommt eine **Thread-Ownership-Dimension**.

**Ich würde deshalb jetzt Phase 2 als nächsten OpenCode-Prompt ausformulieren — mit der wichtigen Vorgabe, dass OpenCode vor jeder Änderung den Phase-1-Blueprint gegen den aktuellen Code prüft und keine Architekturentscheidungen erfindet, die dort nicht begründet sind.**

# **Phase 9 — Complete Threading Runtime Analysis**

Diese Phase repariert **nichts**.

Sie untersucht die fertige Threading-Implementierung und beantwortet für **jede relevante Stelle**:

```
Thread
Owner
Input
Output
Read
Write
Lifetime
Synchronization
Queue
Blocking
Affinity
```

Dabei wird zwischen drei Dingen unterschieden:

```
ARCHITEKTUR
Was soll passieren?

IMPLEMENTIERUNG
Was wurde tatsächlich gebaut?

RUNTIME
Was passiert tatsächlich beim Ausführen?
```

Gerade deine aktuellen Beobachtungen sind dafür perfekt.

Beispielsweise:

```
Architektur:
Game Thread + Render Thread + Platform Thread

Implementierung:
ThreadRole.Game + ThreadRole.Render vorhanden

Runtime:
Visual Studio zeigt keinen Game-/Render-Thread
```

Das ist genau die Art von Differenz, die wir finden wollen.

---

# Danach Phase 10 — Threading Problem Resolution

Erst **nach** der Analyse.

Dann nehmen wir beispielsweise:

```
❌ Engine beendet sich sofort
❌ Game Thread läuft nicht
❌ Render Thread läuft nicht
❌ Input erreicht Game nicht
❌ Window Title wird nicht aktualisiert
❌ Platform/Render Boundary funktioniert nicht
```

und verfolgen jeweils:

```
Symptom
   ↓
Call Path
   ↓
Ownership
   ↓
Thread
   ↓
Boundary
   ↓
Lifetime
   ↓
Root Cause
   ↓
gezielter Fix
```

Nicht:

```
Problem
 ↓
lock(...)
 ↓
Problem verschwunden
```

😄

---

# **Phase 11 — Threading Verification & Architecture Lock**

Nachdem die Probleme behoben sind:

```
Visual Studio Threads
        ↓
TKE Platform Thread
TKE Game Thread
TKE Render Thread
TKE Worker 01...
```

und wir prüfen erneut:

- Wer läuft wo?
- Wer besitzt welchen State?
- Welche Daten überqueren Threads?
- Welche Queues werden benutzt?
- Wo wird gewartet?
- Wo darf niemals gewartet werden?
- Wie funktioniert Shutdown?
- Was passiert bei Resize?
- Was passiert bei Fullscreen?
- Was passiert bei Hot Reload?
- Was passiert bei Worker Cancellation?

Dann wird daraus dein **wirklich gültiges TKE Threading-Modell**.