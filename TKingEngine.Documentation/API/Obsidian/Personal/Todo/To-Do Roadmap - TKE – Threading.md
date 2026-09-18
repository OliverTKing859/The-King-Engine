
## 🧵 TKE — Multithreading-Plan

### Phase 1 — Architektur & Bestandsaufnahme

Ziel:

- aktuellen TKE-Code analysieren
    
- vorhandene Threading-/Task-Nutzung finden
    
- Thread-Rollen definieren
    
- Ownership und Verantwortlichkeiten festlegen
    
- noch **keinen oder möglichst wenig Code ändern**
    

**Ergebnis:** verbindlicher Blueprint für TKE Threading.

---

### Phase 2 — `TKE.Core.Threading` Grundstruktur

Einführung der fundamentalen Strukturen:

```text
TKE.Core
└── Threading
    ├── Engine Thread
    ├── Render Thread
    └── Worker Threads
```

Noch keine komplexe Job-Verteilung.

**Ziel:** TKE kennt seine Thread-Rollen.

---

### Phase 3 — Engine Thread

Den Engine Thread sauber definieren.

Verantwortung:

```text
Engine Thread
├── Engine Runtime
├── Module Runtime
├── Input
├── Update
├── FixedUpdate
└── Game Logic
```

Wichtig:

- Ownership
    
- Lifecycle
    
- Thread-Affinity
    
- Fehlerbehandlung
    
- Shutdown
    

---

### Phase 4 — Render Thread

Jetzt kommt der interessante Teil.

```text
Engine Thread
       │
       │ Render Work
       ▼
Render Thread
       │
       ▼
Renderer
       │
       ▼
Graphics Backend
```

Dabei müssen wir besonders klären:

- Wer erstellt den Render Thread?
    
- Wer besitzt Renderer/Graphics-Ressourcen?
    
- Wie kommunizieren Engine und Render Thread?
    
- Was darf der Render Thread anfassen?
    
- Was darf der Engine Thread anfassen?
    
- Wie funktionieren mehrere Windows?
    
- Wie funktioniert Resize?
    
- Wie funktioniert Shutdown?
    

**Noch keine unnötige Optimierung. Erst korrektes Ownership-Modell.**

---

### Phase 5 — Worker-Infrastruktur

Jetzt:

```text
WorkerPool
├── Worker 1
├── Worker 2
├── Worker 3
└── ...
```

Mit:

- Worker Lifecycle
    
- Queue
    
- Thread Start/Stop
    
- Cancellation
    
- Exception Handling
    
- kontrolliertem Shutdown
    

Noch nicht das komplette Job-System.

---

### Phase 6 — Job System

Erst jetzt abstrahieren wir die Arbeit:

```text
Job
JobHandle
JobQueue
JobPriority
JobDependencies
```

Beispielsweise:

```text
GenerateChunk
      ↓
GenerateMesh
      ↓
UploadMesh
```

Dabei sollte die Architektur bereits auf spätere Voxel- und Asset-Systeme vorbereitet sein.

---

### Phase 7 — Thread Communication & Synchronisation

Jetzt die Kommunikationswerkzeuge.

Zum Beispiel:

```text
Engine → Render
Engine → Workers
Workers → Engine
Workers → Render
```

Dazu:

- Concurrent Queues
    
- Message Passing
    
- atomare Zustände
    
- Synchronisation
    
- Locks nur dort, wo tatsächlich notwendig
    
- Race-Condition-Prävention
    
- Thread-safe Ownership
    

Hier würde ich auch festlegen, **welche Daten zwischen Threads übertragen werden dürfen**.

---

### Phase 8 — Render Data / Frame Data

Jetzt können wir die eigentliche Render-Kommunikation sauber machen:

```text
Engine State
     ↓
Render Snapshot / Render Commands
     ↓
Render Thread
     ↓
GPU
```

Hier können wir anschließend auch Double-/Triple-Buffering der CPU-seitigen Renderdaten vorbereiten.

---

### Phase 9 — Module Integration

Jetzt werden die bestehenden Module angeschlossen:

```text
Window
Input
Graphics
Renderer
Assets
...
```

Jedes Modul bekommt eine klare Antwort auf:

> **Auf welchem Thread darf dieses System laufen?**

Beispielsweise:

```text
Window     → Engine
Input      → Engine
Graphics   → Render
Renderer   → Render
Assets     → Worker
World      → Engine + Worker
```

Natürlich abhängig von der konkreten Implementierung.

---

### Phase 10 — Threading Diagnostics

Für eine Engine sehr wichtig:

```text
Thread Name
Thread ID
Thread State
Job Duration
Queue Length
Worker Utilization
```

und Debug-Checks wie:

```csharp
AssertRenderThread();
AssertEngineThread();
```

Damit bekommst du später bei TKE sehr schnell heraus:

> „Warum zum Teufel wird diese Vulkan-Ressource gerade vom Worker angefasst?“ 😄

---

### Phase 11 — Performance & Scheduling

Erst **jetzt** optimieren.

- Worker-Anzahl
    
- Queue-Strategie
    
- Job-Batching
    
- Work Stealing
    
- Prioritäten
    
- Job Granularity
    
- Contention
    
- CPU-Auslastung
    
- Render/Engine Synchronisation
    

Hier können wir dann auch deine späteren **Voxel-Workloads** als echte Belastungstests verwenden.

---

### Phase 12 — Threading Abschlussprüfung

Zum Abschluss:

- Architektur prüfen
    
- Ownership prüfen
    
- Lifecycle prüfen
    
- Shutdown prüfen
    
- Race Conditions suchen
    
- Deadlock-Risiken prüfen
    
- bestehende Module prüfen
    
- Dokumentation erstellen
    
- Blueprint/Todo für spätere Erweiterungen
    

Danach ist **Multithreading abgeschlossen**.

---

# Danach: Engine-Initialisierung

Und dann würde ich tatsächlich zu deinem nächsten großen Block gehen:

```text
Multithreading
      ↓
Engine Initialization
      ↓
Bootstrap
      ↓
Composition Root
      ↓
Module Construction
      ↓
Registration
      ↓
Wiring
      ↓
Validation
      ↓
Activation
      ↓
Runtime
```

Das ist eine gute Reihenfolge, weil die Engine-Initialisierung dann bereits weiß, **welche Core-Infrastruktur sie überhaupt initialisieren muss**.

---

## 🎯 Damit würde ich insgesamt arbeiten

```text
PHASE 1   Architektur / Analyse
PHASE 2   Threading Core
PHASE 3   Engine Thread
PHASE 4   Render Thread
PHASE 5   Worker Infrastructure
PHASE 6   Job System
PHASE 7   Synchronisation
PHASE 8   Render Data
PHASE 9   Module Integration
PHASE 10  Diagnostics
PHASE 11  Performance
PHASE 12  Abschluss

              ↓

        ENGINE INITIALIZATION
```

**Ich würde Phase 1 besonders ernst nehmen.** Da können wir Opencode zuerst den bestehenden TKE-Code untersuchen lassen und daraus einen konkreten Blueprint erzeugen. Dann arbeiten wir Phase für Phase und lassen Opencode nach jeder Phase testen, statt ihm zwölf Phasen auf einmal hinzuknallen.

Wenn du möchtest, können wir jetzt direkt mit **Phase 1** anfangen und ich formuliere dir den fertigen Opencode-Prompt.